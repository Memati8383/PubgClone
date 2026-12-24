using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Match life cycle: world build, loot roll, player and bot spawn, death bookkeeping and the
    /// final result. Server owns everything; clients read NetworkVariables and react.
    /// </summary>
    [DefaultExecutionOrder(-90)]   // airdrop crate opens before revive, vehicle and loot on one Interact press
    public partial class MatchDirector : NetworkBehaviour
    {
        public static MatchDirector Instance { get; private set; }

        public NetworkVariable<int> ModeValue = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> AliveCount = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> SeedValue = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> MatchLive = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> MatchOver = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Seconds since the match went live; server-incremented, read by the results screen.</summary>
        public NetworkVariable<float> MatchSeconds = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<Vector3> AirdropPos = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> AirdropActive = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> LobbyPhase = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> LobbyCountdown = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> LobbyHumans = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public readonly List<PlayerNet> Players = new List<PlayerNet>();
        public PlayerNet LocalPlayer { get; private set; }
        public TeamMode Mode => (TeamMode)Mathf.Clamp(ModeValue.Value, 1, 4);

        public GameObject PlayerPrefab;
        public int desiredBots;

        private readonly Dictionary<int, PlayerNet> _byId = new Dictionary<int, PlayerNet>();

        private static readonly string[] BotNames =
        {
            "Kerem", "Deniz", "Baris", "Efe", "Mert", "Can", "Aylin", "Selin", "Kaan", "Ada",
            "Emre", "Bora", "Ege", "Ozan", "Yigit", "Sude", "Arda", "Melis", "Tolga", "Naz"
        };

        // ---- Airdrop ----------------------------------------------------------------
        private const float AirdropFirstDelay = 90f;
        private const float AirdropInterval = 120f;
        private const float AirdropFlightHeight = 20f;
        private const float AirdropDropSpeed = 4f;
        private const float AirdropInteractRange = 3f;
        private static readonly ushort[] AirdropItems = { ItemIds.Bolt98, ItemIds.Helmet3, ItemIds.Vest3 };

        private int _matchSeed;
        private float _matchSecondsLocal;
        private float _matchSecondsPushAt;
        private float _airdropTimer;
        private bool _airdropTaken;
        private bool _airdropFalling;
        private GameObject _airdropVisual;
        private Transform[] _smokePuffs;
        private float _smokeTimer;
        private static Material _smokeMaterial;

        private void Update()
        {
            if (IsServer)
            {
                if (LobbyPhase.Value) TickLobbyServer();
                else
                {
                    if (MatchLive.Value)
                    {
                        // Quantised write: the timer only needs 4 Hz on the wire, the HUD reads it to the second.
                        _matchSecondsLocal += Time.deltaTime;
                        if (_matchSecondsLocal >= _matchSecondsPushAt + 0.25f)
                        {
                            _matchSecondsPushAt = _matchSecondsLocal;
                            MatchSeconds.Value = _matchSecondsLocal;
                        }
                    }
                    TickAirdropServer();
                }
            }
            else if (MatchLive.Value && (!_clientWorldBuilt || _clientWorldSeed != SeedValue.Value))
            {
                EnsureClientWorld();   // late joiner / seed arrived after MatchLive
            }
            TickAirdropClient();
        }

        private void Awake()
        {
            Instance = this;
            Players.Clear();
            _byId.Clear();
        }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        private void OnLobbyPhaseChanged(bool previous, bool now)
        {
            if (previous && !now)
            {
                Vector3 staging = new Vector3(0f, 4f, -430f);
                CinematicIntro.Play(staging);
            }
        }

        public override void OnNetworkSpawn()
        {
            LobbyPhase.OnValueChanged += OnLobbyPhaseChanged;
            if (!IsServer)
            {
                // Clients build the same island from the same seed; without this the client
                // spawns a player over an empty void and falls forever.
                MatchLive.OnValueChanged += OnMatchLiveChangedClient;
                if (MatchLive.Value) OnMatchLiveChangedClient(false, true);
                return;
            }
            // A re-hosted session reuses this scene object: wipe every flag and list left over
            // from the previous match before the fresh match starts.
            MatchOver.Value = false;
            MatchLive.Value = false;
            MatchSeconds.Value = 0f;
            _matchSecondsLocal = 0f;
            _matchSecondsPushAt = 0f;
            AliveCount.Value = 0;
            Players.Clear();
            _byId.Clear();
            LocalPlayer = null;
            _airdropFalling = false;
            _airdropTaken = false;
            DestroyAirdropVisual();
            // Host path: the scene object spawns as soon as StartHost() lands, so the match
            // starts from here. A frame of slack lets the transport and scene objects settle.
            Invoke(nameof(StartMatchFromBootstrap), 0.25f);
        }

        private bool _clientWorldBuilt;
        private int _clientWorldSeed = -1;

        private void OnMatchLiveChangedClient(bool previous, bool live)
        {
            if (!live || IsServer) return;
            EnsureClientWorld();
        }

        private void EnsureClientWorld()
        {
            if (IsServer || !MatchLive.Value) return;
            int seed = SeedValue.Value;
            if (seed == 0) return;              // wait for the seed to replicate
            if (_clientWorldBuilt && _clientWorldSeed == seed) return;
            _clientWorldBuilt = true;
            _clientWorldSeed = seed;
            BuildWorldLocal(seed);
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
            LobbyPhase.OnValueChanged -= OnLobbyPhaseChanged;
            MatchLive.OnValueChanged -= OnMatchLiveChangedClient;
            CancelInvoke(nameof(StartMatchFromBootstrap));
            Players.Clear();
            _byId.Clear();
            LocalPlayer = null;
            _airdropFalling = false;
            _airdropTaken = false;
            DestroyAirdropVisual();
        }

        public void RegisterLocalPlayer(PlayerNet p)
        {
            LocalPlayer = p;
        }

        public void RegisterPlayer(PlayerNet p)
        {
            if (!Players.Contains(p)) Players.Add(p);
            _byId[p.NetId] = p;   // every bot shares OwnerClientId 0; NetId is unique
            if (IsServer) AliveCount.Value = CountAlive();
        }

        public void UnregisterPlayer(PlayerNet p)
        {
            Players.Remove(p);
            if (_byId.TryGetValue(p.NetId, out var cur) && cur == p) _byId.Remove(p.NetId);
            if (LocalPlayer == p) LocalPlayer = null;
            if (IsServer) AliveCount.Value = CountAlive();
            if (IsServer && MatchLive.Value) CheckMatchEndServer();
        }

        private void CheckMatchEndServer()
        {
            if (!MatchLive.Value || MatchOver.Value) return;
            if (CountAlive() <= 1)
            {
                MatchOver.Value = true;
                MatchLive.Value = false;
                ClearAirdropServer();
            }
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

        public PlayerNet FindByClient(ulong clientId)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (p != null && p.OwnerClientId == clientId && !p.IsBot.Value) return p;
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
            _matchSecondsLocal = 0f;
            _matchSecondsPushAt = 0f;
            _airdropTimer = AirdropFirstDelay;
            if (ZoneController.Instance != null) ZoneController.Instance.ResetForMatchServer();
            ResetVehicleServer();
            ClearAirdropServer();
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

            _matchSeed = seed;
            _humanSpawnCounter = 0;
            LobbyPhase.Value = true;
            LobbyCountdown.Value = 30f;
            LobbyHumans.Value = 0;

            MatchLive.Value = true;
            AliveCount.Value = CountAlive();
        }

        private void TickLobbyServer()
        {
            int connected = NetworkManager != null ? NetworkManager.ConnectedClientsIds.Count : 1;
            int humans = 0;
            for (int i = 0; i < Players.Count; i++)
                if (Players[i] != null && !Players[i].IsBot.Value) humans++;
            LobbyHumans.Value = connected;

            bool allHere = humans >= connected;
            if (!allHere)
            {
                LobbyCountdown.Value = 30f;    // still waiting for players
                return;
            }

            LobbyCountdown.Value = Mathf.Max(0f, LobbyCountdown.Value - Time.deltaTime);
            if (LobbyCountdown.Value <= 0f) EndLobbyServer();
        }

        /// <summary>Host-side "start now" button: skips the lobby countdown and launches the plane.</summary>
        public void StartLobbyNowServer()
        {
            if (!IsServer || !LobbyPhase.Value) return;
            EndLobbyServer();
        }

        private void EndLobbyServer()
        {
            if (!IsServer || !LobbyPhase.Value) return;
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i] != null) Players[i].Deploy.Value = PlayerFlight.ModePlane;
            }
            if (FlightController.Instance != null) FlightController.Instance.BeginServer(_matchSeed);
            LobbyPhase.Value = false;
        }

        /// <summary>Humans are counted in spawn order so Duo/Squad gives them real team ids.</summary>
        private int _humanSpawnCounter;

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

            // Team ids: humans get 1, 2, ... per squad; bots use the 100+ range so they never
            // join a human squad. Solo leaves everybody at 0 (free-for-all).
            TeamMode teamMode = Mode;
            int team = 0;
            if (teamMode != TeamMode.Solo)
            {
                int teamSize = (int)teamMode;
                team = 1 + (_humanSpawnCounter / teamSize);
            }
            pnet.TeamId.Value = team;
            _humanSpawnCounter++;

            var no = go.GetComponent<NetworkObject>();
            no.SpawnAsPlayerObject(clientId, true);
            if (LobbyPhase.Value) pnet.Deploy.Value = PlayerFlight.ModeGround;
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
                pnet.Nameplate.Value = BotNames[i % BotNames.Length];
                no.Spawn(true);
                if (LobbyPhase.Value) pnet.Deploy.Value = PlayerFlight.ModeGround;
                var brain = go.GetComponent<BotBrain>();
                if (brain != null) brain.InitServer(pnet);
                RegisterPlayer(pnet);
            }
        }

        private int _spawnCursor;

        /// <summary>Where a body starts: in the plane while the flight is live, on a spawn point otherwise.</summary>
        private Vector3 NextSpawnPoint()
        {
            if (LobbyPhase.Value && IslandGenerator.Instance != null && IslandGenerator.Instance.StagingPoints.Count > 0)
            {
                var sp = IslandGenerator.Instance.StagingPoints;
                Vector3 p0 = sp[_spawnCursor % sp.Count];
                _spawnCursor++;
                return p0;
            }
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

        public void ReportDeath(PlayerNet victim, int instigatorId, ushort weaponId = 0)
        {
            if (!IsServer) return;
            var killer = Find(instigatorId);
            if (killer != null && killer != victim) killer.Kills.Value++;

            string victimName = victim.Nameplate.Value.ToString();
            if (string.IsNullOrEmpty(victimName)) victimName = victim.IsBot.Value ? "Bot" : "Oyuncu";
            string killerName = killer != null ? killer.Nameplate.Value.ToString() : "Zone";
            if (string.IsNullOrEmpty(killerName)) killerName = "Zone";
            NotifyDeathClientRpc(killerName, victimName, weaponId);

            AliveCount.Value = CountAlive();
            if (AliveCount.Value <= 1)
            {
                MatchOver.Value = true;
                MatchLive.Value = false;
                ClearAirdropServer();
            }
        }

        [ClientRpc]
        private void NotifyDeathClientRpc(string killerName, string victimName, ushort weaponId)
        {
            string line = killerName + " -> " + victimName;
            if (weaponId != 0)
            {
                ItemDef def = Items.Get(weaponId);
                if (def != null && !string.IsNullOrEmpty(def.Name)) line += " [" + def.Name + "]";
            }
            HudSignals.Feed(0, line);
        }

        // ---- Airdrop: server timer, drop, open, client visual ---------------------------

        private void TickAirdropServer()
        {
            if (!MatchLive.Value) return;

            _airdropTimer -= Time.deltaTime;
            if (_airdropTimer <= 0f)
            {
                _airdropTimer += AirdropInterval;
                SpawnAirdropServer();
            }

            if (!AirdropActive.Value || !_airdropFalling) return;

            Vector3 p = AirdropPos.Value;
            p.y -= AirdropDropSpeed * Time.deltaTime;
            float ground = (IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(p.x, p.z) : 0f) + 0.6f;
            if (p.y <= ground)
            {
                p.y = ground;
                _airdropFalling = false;
            }
            AirdropPos.Value = p;
        }

        /// <summary>Test hook: drops a crate ~8 m beside the local player, already on the ground.</summary>
        public void ForceAirdropForShot()
        {
            if (!IsServer) return;
            PlayerNet lp = LocalPlayer;
            Vector3 origin = lp != null ? lp.transform.position : Vector3.zero;

            Vector3 forward = lp != null && lp.Cam != null
                ? Quaternion.Euler(0f, lp.Cam.Yaw, 0f) * Vector3.forward
                : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 dir = (right * 0.75f + forward * 1f).normalized;

            Vector3 pos = origin + dir * 8f;
            float ground = (IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(pos.x, pos.z) : 0f) + 0.6f;
            pos.y = ground;

            AirdropPos.Value = pos;
            _airdropTaken = false;
            _airdropFalling = false;
            AirdropActive.Value = true;
            _airdropTimer = AirdropInterval;
            EnsureAirdropVisual(pos);
            if (_airdropVisual != null) _airdropVisual.transform.position = pos;
            AirdropSpawnClientRpc(pos);
        }

        private void SpawnAirdropServer()
        {
            ZoneController zone = ZoneController.Instance;
            Vector3 center = zone != null ? zone.Center.Value : Vector3.zero;
            float radius = zone != null ? Mathf.Max(1f, zone.Radius.Value) : 150f;
            Vector2 off = Random.insideUnitCircle * (radius * 0.5f);
            float x = center.x + off.x;
            float z = center.z + off.y;
            float ground = IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(x, z) : 0f;

            AirdropPos.Value = new Vector3(x, ground + AirdropFlightHeight, z);
            _airdropTaken = false;
            _airdropFalling = true;
            AirdropActive.Value = true;
            AirdropSpawnClientRpc(AirdropPos.Value);
        }

        private void ClearAirdropServer()
        {
            _airdropFalling = false;
            _airdropTaken = false;
            if (!AirdropActive.Value) return;
            AirdropActive.Value = false;
            AirdropDespawnClientRpc();
        }

        private void OpenAirdropServer(PlayerNet player)
        {
            if (!IsServer || !AirdropActive.Value || _airdropTaken) return;
            if (_airdropFalling) return;   // crate must be on the ground before it can be opened
            if (player == null || !player.IsAlive || player.Inventory == null) return;
            if ((player.transform.position - AirdropPos.Value).sqrMagnitude > AirdropInteractRange * AirdropInteractRange) return;

            _airdropTaken = true;
            _airdropFalling = false;
            AirdropActive.Value = false;
            for (int i = 0; i < AirdropItems.Length; i++)
            {
                player.Inventory.ApplyItemServer(AirdropItems[i], 1);
            }
            AirdropDespawnClientRpc();
        }

        private PlayerNet FindPlayerByOwner(ulong clientId)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                PlayerNet p = Players[i];
                if (p != null && !p.IsBot.Value && p.OwnerClientId == clientId) return p;
            }
            return null;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void RequestAirdropOpenServerRpc(RpcParams rpcParams = default)
        {
            if (!IsServer) return;
            OpenAirdropServer(FindPlayerByOwner(rpcParams.Receive.SenderClientId));
        }

        /// <summary>Server-broadcast crate (death drop, swapped weapon). Every peer spawns the same id.</summary>
        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Everyone)]
        public void DropLootEverywhereRpc(uint lootId, ushort itemId, int amount, Vector3 position)
        {
            if (!IsServer) return;   // clients never author world loot
            LootSpawner.SpawnSynced(lootId, itemId, amount, position);
        }

        /// <summary>One loot id removed on every peer once the server accepts a pickup.</summary>
        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Everyone)]
        public void LootTakenEverywhereRpc(uint lootId)
        {
            if (!IsServer) return;
            LootSpawner.MarkTaken(lootId);
            LootSpawner.RemoveLocal(lootId);
        }

        [ClientRpc]
        private void AirdropSpawnClientRpc(Vector3 pos)
        {
            EnsureAirdropVisual(pos);
            HudSignals.Say("Hava indirimi dustu!");
        }

        [ClientRpc]
        private void AirdropDespawnClientRpc()
        {
            DestroyAirdropVisual();
        }

        private void TickAirdropClient()
        {
            if (!AirdropActive.Value)
            {
                if (_airdropVisual != null) DestroyAirdropVisual();
                return;
            }

            EnsureAirdropVisual(AirdropPos.Value);
            if (_airdropVisual != null)
            {
                _airdropVisual.transform.position = AirdropPos.Value;
                TickAirdropSmoke(Time.deltaTime);
            }

            PlayerNet lp = LocalPlayer;
            if (lp == null || !lp.IsAlive || lp.IsBot.Value) return;
            if ((lp.transform.position - AirdropPos.Value).sqrMagnitude > AirdropInteractRange * AirdropInteractRange) return;
            if (!InputHub.ConsumeInteract()) return;

            if (IsServer) OpenAirdropServer(lp);
            else RequestAirdropOpenServerRpc();
        }

        private void EnsureAirdropVisual(Vector3 pos)
        {
            if (_airdropVisual != null) return;

            _airdropVisual = new GameObject("AirdropCrate");
            _airdropVisual.transform.position = pos;
            _smokeTimer = 0f;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "AirdropBody";
            body.transform.SetParent(_airdropVisual.transform, false);
            body.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            Colorize(body, new Color(0.78f, 0.12f, 0.12f));
            RemoveCollider(body);

            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            band.name = "AirdropBand";
            band.transform.SetParent(_airdropVisual.transform, false);
            band.transform.localScale = new Vector3(1.26f, 0.34f, 1.26f);
            Colorize(band, Color.white);
            RemoveCollider(band);

            _smokePuffs = new Transform[3];
            Material smoke = GetSmokeMaterial();
            for (int i = 0; i < _smokePuffs.Length; i++)
            {
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = "Smoke" + i;
                puff.transform.SetParent(_airdropVisual.transform, false);
                float s = 0.34f - i * 0.06f;
                puff.transform.localScale = new Vector3(s, s, s);
                puff.transform.localPosition = new Vector3(0f, 1.0f + i * 0.45f, 0f);
                RemoveCollider(puff);
                Renderer r = puff.GetComponent<Renderer>();
                if (r != null && smoke != null) r.sharedMaterial = smoke;
                _smokePuffs[i] = puff.transform;
            }
        }

        private void DestroyAirdropVisual()
        {
            if (_airdropVisual != null) Destroy(_airdropVisual);
            _airdropVisual = null;
            _smokePuffs = null;
        }

        private void TickAirdropSmoke(float dt)
        {
            _smokeTimer += dt;
            if (_smokePuffs == null) return;
            for (int i = 0; i < _smokePuffs.Length; i++)
            {
                Transform t = _smokePuffs[i];
                if (t == null) continue;
                float phase = (_smokeTimer * 0.6f + i * 0.55f) % 2.4f;
                t.localPosition = new Vector3(Mathf.Sin(phase * 1.7f + i) * 0.12f, 0.9f + phase * 1.4f, 0f);
                float s = Mathf.Lerp(0.34f, 0.14f, phase / 2.4f);
                t.localScale = new Vector3(s, s, s);
            }
        }

        private static void Colorize(GameObject go, Color color)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = MaterialCache.Get(color);
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }

        private static Material GetSmokeMaterial()
        {
            if (_smokeMaterial != null) return _smokeMaterial;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null) return null;

            Material m = new Material(sh);
            Color c = new Color(0.9f, 0.15f, 0.15f, 0.38f);
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            _smokeMaterial = m;
            return _smokeMaterial;
        }

        // ---- Owner-side helpers ----------------------------------------------------------
    }
}
