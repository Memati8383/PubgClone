using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Session entry point: anonymous sign-in, Relay allocation, Lobby record and the two
    /// connection paths (Relay for phones, direct IP for editor testing).
    /// </summary>
    public class NetBootstrap : MonoBehaviour
    {
        public static NetBootstrap Instance { get; private set; }

        public NetworkManager Manager;
        public UnityTransport Transport;
        public string JoinCode { get; private set; }
        public string LobbyId { get; private set; }
        public string Status { get; private set; } = "";
        public bool Busy { get; private set; }
        public TeamMode SelectedMode = TeamMode.Solo;
        public string PlayerName = "Player";

        public static event Action<string> StatusChanged;
        public static event Action<string> JoinCodeChanged;

        private void Awake()
        {
            Instance = this;
            if (Manager == null) Manager = GetComponent<NetworkManager>();
            if (Transport == null) Transport = GetComponent<UnityTransport>();
            if (Manager != null)
            {
                Manager.OnClientConnectedCallback += OnClientConnected;
                Manager.OnClientDisconnectCallback += OnClientDisconnected;
            }
        }

        private void OnDestroy()
        {
            if (Manager != null)
            {
                Manager.OnClientConnectedCallback -= OnClientConnected;
                Manager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }

        private void SetStatus(string s)
        {
            Status = s;
            StatusChanged?.Invoke(s);
        }

        private async Task<bool> EnsureSignedIn()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }
                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }
                return true;
            }
            catch (Exception e)
            {
                SetStatus("Giris basarisiz: " + e.Message);
                return false;
            }
        }

        // ---- Host ---------------------------------------------------------------------

        /// <summary>Relay host: allocates a relay slot, publishes a lobby, starts the server.</summary>
        public async Task<bool> HostRelayAsync(TeamMode mode, int maxPlayers)
        {
            if (Busy || Manager == null) return false;
            Busy = true;
            SetStatus("Sunucu aciliyor...");

            try
            {
                if (!await EnsureSignedIn()) return false;

                SelectedMode = mode;
                _seed = UnityEngine.Random.Range(1, 999999);
                int maxConnections = Mathf.Clamp(maxPlayers - 1, 1, GameInfo.MaxPlayers - 1);
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
                JoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                var data = new RelayServerData(
                    allocation.RelayServer.IpV4,
                    (ushort)allocation.RelayServer.Port,
                    allocation.AllocationIdBytes,
                    allocation.ConnectionData,
                    allocation.ConnectionData,
                    allocation.Key,
                    false);

                Transport.SetRelayServerData(data);
                Manager.StartHost();

                JoinCodeChanged?.Invoke(JoinCode);
                await CreateLobbyRecordAsync(mode, maxPlayers);
                SetStatus("Oda acik. Kod: " + JoinCode);
                return true;
            }
            catch (Exception e)
            {
                SetStatus("Host hatasi: " + e.Message);
                return false;
            }
            finally
            {
                Busy = false;
            }
        }

        private async Task CreateLobbyRecordAsync(TeamMode mode, int maxPlayers)
        {
            try
            {
                var options = new CreateLobbyOptions
                {
                    IsPrivate = false,
                    Data = new Dictionary<string, DataObject>
                    {
                        { "code", new DataObject(DataObject.VisibilityOptions.Public, JoinCode) },
                        { "mode", new DataObject(DataObject.VisibilityOptions.Public, ((int)mode).ToString()) }
                    }
                };
                string lobbyName = PlayerName + "'s room";
                Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, Mathf.Clamp(maxPlayers, 2, GameInfo.MaxPlayers), options);
                LobbyId = lobby.Id;
            }
            catch (Exception e)
            {
                // Lobby is a convenience layer; a Relay allocation alone is already joinable by code.
                Debug.LogWarning("[Net] Lobby kaydi yazilamadi: " + e.Message);
            }
        }

        // ---- Join ---------------------------------------------------------------------

        public async Task<bool> JoinRelayAsync(string joinCode)
        {
            if (Busy || Manager == null) return false;
            if (string.IsNullOrWhiteSpace(joinCode)) { SetStatus("Kod bos."); return false; }
            Busy = true;
            SetStatus("Baglaniliyor...");

            try
            {
                if (!await EnsureSignedIn()) return false;

                JoinAllocation join = await RelayService.Instance.JoinAllocationAsync(joinCode.Trim().ToUpperInvariant());
                var data = new RelayServerData(
                    join.RelayServer.IpV4,
                    (ushort)join.RelayServer.Port,
                    join.AllocationIdBytes,
                    join.ConnectionData,
                    join.HostConnectionData,
                    join.Key,
                    false);

                Transport.SetRelayServerData(data);
                Manager.StartClient();
                SetStatus("Sunucuya baglaniliyor...");
                return true;
            }
            catch (Exception e)
            {
                SetStatus("Katilma hatasi: " + e.Message);
                return false;
            }
            finally
            {
                Busy = false;
            }
        }

        // ---- Solo / direct -------------------------------------------------------------

        public void HostOffline(TeamMode mode)
        {
            SelectedMode = mode;
            _seed = UnityEngine.Random.Range(1, 999999);
            Transport.SetConnectionData("127.0.0.1", 7777, "127.0.0.1");
            Manager.StartHost();
            SetStatus("Yerel mac basladi.");
        }

        public void JoinDirect(string ip)
        {
            Transport.SetConnectionData(string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim(), 7777);
            Manager.StartClient();
            SetStatus("Baglaniliyor: " + ip);
        }

        // ---- Lobby list ----------------------------------------------------------------

        public async Task<List<Lobby>> QueryLobbiesAsync()
        {
            try
            {
                if (!await EnsureSignedIn()) return new List<Lobby>();
                var q = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions { Count = 20 });
                return q.Results;
            }
            catch (Exception e)
            {
                SetStatus("Oda listesi alinamadi: " + e.Message);
                return new List<Lobby>();
            }
        }

        // ---- Events -------------------------------------------------------------------

        /// <summary>Seed for the next match; the host picks it, clients follow the NetworkVariable.</summary>
        public int CurrentSeed => _seed;
        private int _seed = 12345;

        private void OnClientConnected(ulong clientId)
        {
            if (MatchDirector.Instance == null) return;
            var director = MatchDirector.Instance;

            // Remote humans get their body here; the host's own object is spawned by the director.
            if (Manager.IsServer && clientId != Manager.LocalClientId)
            {
                director.SpawnHumanServer(clientId);
            }
        }

        private int managerSeed() => _seed;

        private void OnClientDisconnected(ulong clientId)
        {
            if (Manager == null) return;
            if (!Manager.IsServer && clientId == Manager.LocalClientId)
            {
                SetStatus("Baglanti koptu.");
            }
        }

        public void Leave()
        {
            if (Manager == null) return;
            if (Manager.IsServer) Manager.Shutdown();
            else Manager.Shutdown();
            JoinCode = null;
        }
    }
}
