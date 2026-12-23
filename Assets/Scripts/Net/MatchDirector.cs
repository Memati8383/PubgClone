using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Match life cycle: world build, loot roll, player and bot spawn, death bookkeeping and the
    /// final result. Server owns everything; clients read NetworkVariables and react.
    /// </summary>
    public class MatchDirector : NetworkBehaviour
    {
        public static MatchDirector Instance { get; private set; }

        public NetworkVariable<int> ModeValue = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> AliveCount = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> SeedValue = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> MatchLive = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> MatchOver = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Seconds since the match went live; server-incremented, read by the results screen.</summary>
        public NetworkVariable<float> MatchSeconds = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public readonly List<PlayerNet> Players = new List<PlayerNet>();
        public PlayerNet LocalPlayer { get; private set; }
        public TeamMode Mode => (TeamMode)Mathf.Clamp(ModeValue.Value, 1, 4);

        public GameObject PlayerPrefab;
        public int desiredBots;

        private readonly Dictionary<int, PlayerNet> _byId = new Dictionary<int, PlayerNet>();

        private void Update()
        {
            if (!IsServer) return;
            if (MatchLive.Value) MatchSeconds.Value += Time.deltaTime;
        }

        private void Awake()
        {
            Instance = this;
            Players.Clear();
            _byId.Clear();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
            {
                // Clients build the same island from the same seed; without this the client
                // spawns a player over an empty void and falls forever.
                MatchLive.OnValueChanged += OnMatchLiveChangedClient;
                if (MatchLive.Value) OnMatchLiveChangedClient(false, true);
                return;
            }
            // Host path: the scene object spawns as soon as StartHost() lands, so the match
            // starts from here. A frame of slack lets the transport and scene objects settle.
            Invoke(nameof(StartMatchFromBootstrap), 0.25f);
        }

        private void OnMatchLiveChangedClient(bool previous, bool live)
        {
            if (!live || IsServer) return;
            BuildWorldLocal(SeedValue.Value);
            StartCoroutine(PlaceLocalPlayerOnGround());
        }

        /// <summary>Deterministic world build. Same seed, same island, same crates — no payload.</summary>
        private void BuildWorldLocal(int seed)
        {
            var island = IslandGenerator.Instance != null
                ? IslandGenerator.Instance
                : new GameObject("Island").AddComponent<IslandGenerator>();
            island.Generate(seed);

            if (LootSpawner.Instance == null)
            {
                new GameObject("LootSpawner").AddComponent<LootSpawner>();
            }
            LootSpawner.Instance.SpawnAll(seed, island.LootSpots);
        }

        private System.Collections.IEnumerator PlaceLocalPlayerOnGround()
        {
            float t = 0f;
            while (t < 6f && LocalPlayer == null) { t += Time.unscaledDeltaTime; yield return null; }
            if (LocalPlayer == null || LocalPlayer.Motor == null) yield break;

            Vector3 p = LocalPlayer.transform.position;
            float ground = IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(p.x, p.z) : 0f;
            if (p.y < ground - 1f)
            {
                LocalPlayer.Motor.Teleport(new Vector3(p.x, ground + 1.6f, p.z), LocalPlayer.Motor.Yaw);
            }
        }

        private void StartMatchFromBootstrap()
        {
            if (!IsServer || MatchLive.Value) return;
            TeamMode mode = NetBootstrap.Instance != null ? NetBootstrap.Instance.SelectedMode : TeamMode.Solo;
            int seed = NetBootstrap.Instance != null ? NetBootstrap.Instance.CurrentSeed : 12345;
            BeginMatchServer(mode, seed);

            if (LocalPlayer == null)
            {
                SpawnHumanServer(NetworkManager.LocalClientId);
            }

            int humans = NetworkManager.ConnectedClientsIds.Count;
            SpawnBotsServer(Mathf.Max(0, GameInfo.MaxPlayers - humans), mode);
        }

        public override void OnNetworkDespawn()
        {
            MatchLive.OnValueChanged -= OnMatchLiveChangedClient;
        }

        public void RegisterLocalPlayer(PlayerNet p)
        {
            LocalPlayer = p;
        }

        public void RegisterPlayer(PlayerNet p)
        {
            if (!Players.Contains(p)) Players.Add(p);
            _byId[(int)p.OwnerClientId] = p;
            if (IsServer) AliveCount.Value = CountAlive();
        }

        public void UnregisterPlayer(PlayerNet p)
        {
            Players.Remove(p);
            if (_byId.TryGetValue((int)p.OwnerClientId, out var cur) && cur == p) _byId.Remove((int)p.OwnerClientId);
            if (LocalPlayer == p) LocalPlayer = null;
            if (IsServer) AliveCount.Value = CountAlive();
        }

        public PlayerNet Find(int instigatorId)
        {
            if (_byId.TryGetValue(instigatorId, out var p)) return p;
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i] != null && Players[i].NetId == instigatorId) return Players[i];
            }
            return null;
        }

        private int CountAlive()
        {
            int n = 0;
            for (int i = 0; i < Players.Count; i++) if (Players[i] != null && Players[i].IsAlive) n++;
            return n;
        }

        // ---- Server-side match flow ------------------------------------------------------

        public void BeginMatchServer(TeamMode mode, int seed)
        {
            if (!IsServer) return;

            ModeValue.Value = (int)mode;
            SeedValue.Value = seed;
            MatchOver.Value = false;
            MatchSeconds.Value = 0f;
            LootSpawner.ClearTaken();

            var island = IslandGenerator.Instance != null
                ? IslandGenerator.Instance
                : new GameObject("Island").AddComponent<IslandGenerator>();

            island.Generate(seed);

            if (LootSpawner.Instance == null)
            {
                new GameObject("LootSpawner").AddComponent<LootSpawner>();
            }
            LootSpawner.Instance.SpawnAll(seed, island.LootSpots);

            if (FlightController.Instance != null) FlightController.Instance.BeginServer(seed);

            MatchLive.Value = true;
            AliveCount.Value = CountAlive();
        }

        /// <summary>Spawns a human player object for a client that just joined.</summary>
        public PlayerNet SpawnHumanServer(ulong clientId)
        {
            if (!IsServer || PlayerPrefab == null) return null;
            Vector3 pos = NextSpawnPoint();
            var go = Instantiate(PlayerPrefab, pos, Quaternion.identity);
            var pnet = go.GetComponent<PlayerNet>();
            // Nameplate is read by the kill feed in ReportDeath; write it before Spawn so the
            // first spawn snapshot already carries the name.
            string humanName = NetBootstrap.Instance != null ? NetBootstrap.Instance.PlayerName : null;
            if (string.IsNullOrEmpty(humanName)) humanName = "Player";
            pnet.Nameplate.Value = humanName;
            var no = go.GetComponent<NetworkObject>();
            no.SpawnAsPlayerObject(clientId, true);
            return pnet;
        }

        public void SpawnBotsServer(int count, TeamMode mode)
        {
            if (!IsServer || PlayerPrefab == null) return;
            int teamSize = (int)mode;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = NextSpawnPoint();
                var go = Instantiate(PlayerPrefab, pos, Quaternion.identity);
                var no = go.GetComponent<NetworkObject>();
                var pnet = go.GetComponent<PlayerNet>();
                // Set before Spawn: server-spawned objects are owned by the host, so a bot that
                // spawned unmarked would register itself as the local player on OnNetworkSpawn.
                pnet.IsBot.Value = true;
                pnet.TeamId.Value = teamSize > 1 ? 100 + (i / teamSize) * teamSize + 1 : 0;
                pnet.Nameplate.Value = "Bot-" + (i + 1);
                no.Spawn(true);
                var brain = go.GetComponent<BotBrain>();
                if (brain != null) brain.InitServer(pnet);
                RegisterPlayer(pnet);
            }
        }

        private int _spawnCursor;

        /// <summary>Where a body starts: in the plane while the flight is live, on a spawn point otherwise.</summary>
        private Vector3 NextSpawnPoint()
        {
            var flight = FlightController.Instance;
            if (flight != null && flight.Active.Value)
            {
                return flight.RiderPosition(_spawnCursor++);
            }

            var island = IslandGenerator.Instance;
            if (island == null || island.SpawnPoints == null || island.SpawnPoints.Count == 0)
            {
                return new Vector3(Random.Range(-40f, 40f), 60f, Random.Range(-40f, 40f));
            }
            Vector3 p = island.SpawnPoints[_spawnCursor % island.SpawnPoints.Count];
            _spawnCursor++;
            return p;
        }

        public void ReportDeath(PlayerNet victim, int instigatorId)
        {
            if (!IsServer) return;
            var killer = Find(instigatorId);
            if (killer != null && killer != victim) killer.Kills.Value++;

            string victimName = victim.Nameplate.Value.ToString();
            if (string.IsNullOrEmpty(victimName)) victimName = victim.IsBot.Value ? "Bot" : "Oyuncu";
            string killerName = killer != null ? killer.Nameplate.Value.ToString() : "Zone";
            if (string.IsNullOrEmpty(killerName)) killerName = "Zone";
            NotifyDeathClientRpc(killerName + " -> " + victimName);

            AliveCount.Value = CountAlive();
            if (AliveCount.Value <= 1)
            {
                MatchOver.Value = true;
                MatchLive.Value = false;
            }
        }

        [ClientRpc]
        private void NotifyDeathClientRpc(string line)
        {
            HudSignals.Feed(0, line);
        }

        // ---- Owner-side helpers ----------------------------------------------------------
    }
}
