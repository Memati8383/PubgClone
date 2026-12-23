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

        public readonly List<PlayerNet> Players = new List<PlayerNet>();
        public PlayerNet LocalPlayer { get; private set; }
        public TeamMode Mode => (TeamMode)Mathf.Clamp(ModeValue.Value, 1, 4);

        public GameObject PlayerPrefab;
        public int desiredBots;

        private readonly Dictionary<int, PlayerNet> _byId = new Dictionary<int, PlayerNet>();

        private void Awake()
        {
            Instance = this;
            Players.Clear();
            _byId.Clear();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            // Host path: the scene object spawns as soon as StartHost() lands, so the match
            // starts from here. A frame of slack lets the transport and scene objects settle.
            Invoke(nameof(StartMatchFromBootstrap), 0.25f);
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

        public PlayerNet Find(int clientId)
        {
            return _byId.TryGetValue(clientId, out var p) ? p : null;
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

            MatchLive.Value = true;
            AliveCount.Value = CountAlive();
        }

        /// <summary>Spawns a human player object for a client that just joined.</summary>
        public PlayerNet SpawnHumanServer(ulong clientId)
        {
            if (!IsServer || PlayerPrefab == null) return null;
            Vector3 pos = NextSpawnPoint();
            var go = Instantiate(PlayerPrefab, pos, Quaternion.identity);
            var no = go.GetComponent<NetworkObject>();
            no.SpawnAsPlayerObject(clientId, true);
            return go.GetComponent<PlayerNet>();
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
                no.Spawn(true);
                var brain = go.GetComponent<BotBrain>();
                if (brain != null) brain.InitServer(pnet);
                RegisterPlayer(pnet);
            }
        }

        private int _spawnCursor;

        private Vector3 NextSpawnPoint()
        {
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
