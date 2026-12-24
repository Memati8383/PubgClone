using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Network identity for one combatant (human or bot). Health, armour and down state live
    /// here and are server-written; clients read them and send damage requests.
    /// </summary>
    public class PlayerNet : NetworkBehaviour
    {
        public const float MaxHealth = 100f;
        public const float DownBleedPerSecond = 4f;

        public NetworkVariable<float> Health = new NetworkVariable<float>(MaxHealth, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> Down = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> TeamId = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<FixedString32Bytes> Nameplate = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<ArmorTier> HelmetTier = new NetworkVariable<ArmorTier>(ArmorTier.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<ArmorTier> VestTier = new NetworkVariable<ArmorTier>(ArmorTier.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> HelmetDur = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> VestDur = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Kills = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> IsBot = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Last server-side instigator id; read by the local death camera to find the killer.</summary>
        public NetworkVariable<int> LastAttacker = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>0 plane, 1 freefall, 2 chute, 3 ground. Server writes, owner drives the body.</summary>
        public NetworkVariable<byte> Deploy = new NetworkVariable<byte>(PlayerFlight.ModePlane, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public PlayerMotor Motor { get; private set; }
        public PlayerCamera Cam { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public WeaponController Weapon { get; private set; }

        public bool IsAlive => Health.Value > 0f;
        public bool IsLocalOwner => IsOwner;

        /// <summary>Stable per-object id. OwnerClientId is 0 for every bot, so it cannot tell them apart.</summary>
        public int NetId => (int)NetworkObjectId;
        public bool IsFirstPerson => Cam != null && Cam.FirstPerson;

        private float _lastDamageTime;
        private bool _effectsBound;
        private ushort _lastDamageWeaponId;
        private float _healLeft;
        private float _healRate;

        /// <summary>Server: a heal can start when alive, not downed, not already healing and not full.</summary>
        public bool CanHealServer => IsServer && IsAlive && !Down.Value && _healLeft <= 0f && Health.Value < MaxHealth;

        /// <summary>Server: spread amount over the item's HealSeconds instead of a flat instant bump.</summary>
        public void StartHealServer(float amount, float seconds)
        {
            if (!IsServer || !CanHealServer) return;
            float dur = Mathf.Max(0.01f, seconds);
            _healLeft = dur;
            _healRate = amount / dur;
        }

        private void Awake()
        {
            Motor = GetComponent<PlayerMotor>();
            Cam = GetComponent<PlayerCamera>();
            Inventory = GetComponent<PlayerInventory>();
            Weapon = GetComponent<WeaponController>();

            // Hitboxes are prefab children; the prefab cannot hold a reference to its own
            // PlayerNet, so the owner is wired here on every instance.
            var boxes = GetComponentsInChildren<Hitbox>(true);
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i].Bind(this, boxes[i].Zone);
            }

            if (GetComponent<DeathCamera>() == null) gameObject.AddComponent<DeathCamera>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Health.Value = MaxHealth;
            }
            MatchDirector.Instance?.RegisterPlayer(this);

            // Bots are spawned by the host, so IsOwner is true for them too — only a real
            // client-owned body may claim the local player slot.
            if (IsLocalOwner && !IsBot.Value)
            {
                if (Cam != null && Cam.Cam == null)
                {
                    Cam.Bind(Camera.main);
                }
                MatchDirector.Instance?.RegisterLocalPlayer(this);
            }
        }

        public override void OnNetworkDespawn()
        {
            Debug.Log("[Net] despawn " + name + " owner=" + OwnerClientId + " isOwner=" + IsOwner + " bot=" + IsBot.Value + " server=" + IsServer);
            MatchDirector.Instance?.UnregisterPlayer(this);
        }

        private float _lastSeenHealth = MaxHealth;

        private void Update()
        {
            // Local damage direction fed to the HUD arrow.
            if (IsLocalOwner && !IsBot.Value)
            {
                float hp = Health.Value;
                if (hp < _lastSeenHealth - 0.01f)
                {
                    var d = MatchDirector.Instance;
                    var attacker = d != null ? d.Find(LastAttacker.Value) : null;
                    if (attacker != null && attacker != this)
                    {
                        Vector3 to = attacker.transform.position - transform.position;
                        to.y = 0f;
                        float worldAngle = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                        float camYaw = Cam != null ? Cam.YawDeg : transform.eulerAngles.y;
                        HudSignals.Damage(Mathf.DeltaAngle(camYaw, worldAngle));
                    }
                    else
                    {
                        HudSignals.Damage(float.NaN);   // zone / unknown source
                    }
                }
                _lastSeenHealth = hp;
            }

            if (IsOwner && !IsBot.Value && IsAlive && InputHub.GrenadePressed)
            {
                Vector3 dir = Cam != null ? Cam.AimRotation * Vector3.forward : transform.forward;
                Vector3 origin = Cam != null && Cam.Cam != null && Cam.FirstPerson
                    ? Cam.Cam.transform.position + dir * 0.35f
                    : transform.position + Vector3.up * (Motor != null ? Motor.EyeHeight : 1.6f) + dir * 0.45f;
                RequestThrowServerRpc(origin, dir);
            }

            if (!IsServer) return;
            if (_healLeft > 0f)
            {
                if (Down.Value || !IsAlive) _healLeft = 0f;
                else
                {
                    float step = Mathf.Min(_healLeft, Time.deltaTime);
                    _healLeft -= step;
                    Health.Value = Mathf.Min(MaxHealth, Health.Value + _healRate * step);
                }
            }
            if (Down.Value && Health.Value > 0f)
            {
                float bleed = Health.Value - DownBleedPerSecond * Time.deltaTime;
                if (bleed <= 0f) DieServer(-1);
                else Health.Value = bleed;
            }
        }

        /// <summary>Client-side entry point after a local projectile resolves a hit.</summary>
        public void RequestDamage(in DamageInfo info)
        {
            if (IsServer)
            {
                ApplyDamageServer(info);
            }
            else
            {
                TakeDamageServerRpc(info.Amount, info.Zone, info.InstigatorId, info.Point, info.Direction, info.WeaponId);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void TakeDamageServerRpc(float amount, HitZone zone, int instigatorId, Vector3 point, Vector3 direction, ushort weaponId, RpcParams rpcParams = default)
        {
            if (!IsServer) return;

            // A client may only report damage caused by the body it owns holding a weapon it owns.
            // Zone ticks and bot shots go through ApplyDamageServer directly on the server, never here.
            if (instigatorId <= 0) return;
            var director = MatchDirector.Instance;
            var shooter = director != null ? director.Find(instigatorId) : null;
            if (shooter == null || shooter.IsBot.Value) return;
            if (shooter.OwnerClientId != rpcParams.Receive.SenderClientId) return;

            // No friendly fire: a teammate is not a legal target in Duo/Squad.
            if (shooter != this && !shooter.IsEnemy(this)) return;

            // Client only reports real bullets. Grenades and zone ticks are resolved on the
            // server directly; weaponId None is not a legal client-side damage source.
            if (weaponId == ItemIds.None || weaponId == ItemIds.Grenade) return;
            var wdef = Items.Get(weaponId);
            if (wdef == null || wdef.Kind != ItemKind.Weapon) return;
            if (!shooter.IsAlive || shooter.Inventory == null) return;
            if (weaponId != shooter.Inventory.Weapon0.Value && weaponId != shooter.Inventory.Weapon1.Value) return;

            // A shooter cannot land more hits than the weapon's fire rate allows.
            if (Time.time - _lastRpcHitTime < 0.045f) return;
            _lastRpcHitTime = Time.time;

            // Trust the item table and the hit zone, never the float the client sent.
            float expected = wdef.Damage * DamageRules.ZoneMultiplier(zone);
            ApplyDamageServer(new DamageInfo(expected, instigatorId, zone, point, direction, weaponId));
        }

        private float _lastRpcHitTime = -1f;

        public void ApplyDamageServer(in DamageInfo info)
        {
            if (!IsServer) return;
            if (!IsAlive) return;

            LastAttacker.Value = info.InstigatorId;
            _lastDamageWeaponId = info.WeaponId;

            float raw = info.Amount;

            // Server-side sanity: a hit may never exceed a weapon's real damage envelope.
            float cap = 55f;
            if (info.WeaponId == ItemIds.Grenade)
            {
                cap = GrenadeSim.MaxDamageServer;   // frag peak sits at 120, not at the fallback cap
            }
            else if (info.WeaponId != 0)
            {
                var wdef = Items.Get(info.WeaponId);
                if (wdef != null && wdef.Kind == ItemKind.Weapon) cap = wdef.Damage * (info.Zone == HitZone.Head ? 2.6f : 1.4f);
            }
            if (raw < 0f) raw = 0f;
            if (raw > cap) raw = cap;

            float toHealth = raw;

            if (info.Zone == HitZone.Head && HelmetTier.Value != ArmorTier.None && HelmetDur.Value > 0f)
            {
                float absorb = DamageRules.ArmorAbsorption(HelmetTier.Value, true);
                toHealth = raw * (1f - absorb);
                HelmetDur.Value -= raw * DamageRules.ArmorWearPerDamage;
                if (HelmetDur.Value <= 0f) { HelmetDur.Value = 0f; HelmetTier.Value = ArmorTier.None; }
            }
            else if (info.Zone == HitZone.Torso && VestTier.Value != ArmorTier.None && VestDur.Value > 0f)
            {
                float absorb = DamageRules.ArmorAbsorption(VestTier.Value, false);
                toHealth = raw * (1f - absorb);
                VestDur.Value -= raw * DamageRules.ArmorWearPerDamage;
                if (VestDur.Value <= 0f) { VestDur.Value = 0f; VestTier.Value = ArmorTier.None; }
            }

            float next = Health.Value - toHealth;
            _lastDamageTime = Time.time;

            if (next <= 0f)
            {
                bool teamMode = MatchDirector.Instance != null && MatchDirector.Instance.Mode != TeamMode.Solo;
                if (teamMode && !Down.Value)
                {
                    Down.Value = true;
                    Health.Value = 12f;
                }
                else
                {
                    Health.Value = 0f;
                    DieServer(info.InstigatorId);
                }
            }
            else
            {
                Health.Value = next;
            }

            HitFeedbackClientRpc(info.Point, info.Zone);
        }

        [ClientRpc]
        private void HitFeedbackClientRpc(Vector3 point, HitZone zone)
        {
            GameAudio.Ensure();
            if (GameAudio.Instance == null) return;
            GameAudio.Instance.PlayHit(point);
            if (zone == HitZone.Head) GameAudio.Instance.PlayHeadshot(point);
            if (IsOwner && !IsBot.Value) GameAudio.Instance.PlayHitmarker();
        }

        private void DieServer(int instigatorId)
        {
            Down.Value = false;
            Health.Value = 0f;
            GameAudio.Ensure();
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.PlayBodyFall(transform.position);
                var killer = MatchDirector.Instance != null ? MatchDirector.Instance.Find(instigatorId) : null;
                if (killer != null && killer.IsOwner && !killer.IsBot.Value) GameAudio.Instance.PlayKillConfirm();
            }
            MatchDirector.Instance?.ReportDeath(this, instigatorId, _lastDamageWeaponId);
            if (Inventory != null) Inventory.DropAllServer();
        }

        /// <summary>Deployment request. Only forward transitions are accepted, so the fall cannot be skipped.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestThrowServerRpc(Vector3 origin, Vector3 direction)
        {
            if (!IsServer || !IsAlive) return;
            if (Inventory == null || Inventory.Grenades.Value <= 0) return;
            Inventory.Grenades.Value--;
            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;

            // The client only chooses the direction. The origin comes from the server's copy of
            // the body, so a spoofed RPC cannot teleport a frag next to an enemy.
            float eye = Motor != null ? Motor.EyeHeight : 1.6f;
            Vector3 serverOrigin = transform.position + Vector3.up * eye + dir * 0.45f;
            ThrowGrenadeRpc(serverOrigin, dir);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Everyone)]
        public void ThrowGrenadeRpc(Vector3 origin, Vector3 direction)
        {
            GrenadeSim.Spawn(origin, direction, NetId);
            var anim = GetComponentInChildren<MeshyAnimator>();
            if (anim != null) anim.TriggerThrow();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestDeployServerRpc(byte target)
        {
            if (!IsServer || !IsAlive) return;
            byte cur = Deploy.Value;
            if (cur == PlayerFlight.ModePlane && target == PlayerFlight.ModeFreefall) Deploy.Value = PlayerFlight.ModeFreefall;
            else if (cur == PlayerFlight.ModeFreefall && target == PlayerFlight.ModeChute) Deploy.Value = PlayerFlight.ModeChute;
            else if (cur == PlayerFlight.ModeChute && target == PlayerFlight.ModeGround) Deploy.Value = PlayerFlight.ModeGround;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ReviveServerRpc()
        {
            if (!Down.Value) return;
            // Some living teammate must be standing within 3 m to perform the revive.
            var md = MatchDirector.Instance;
            bool hasHelper = false;
            if (md != null)
            {
                for (int i = 0; i < md.Players.Count; i++)
                {
                    var p = md.Players[i];
                    if (p == null || p == this || !p.IsAlive) continue;
                    if (p.TeamId.Value != TeamId.Value) continue;
                    if ((p.transform.position - transform.position).sqrMagnitude <= 9f) { hasHelper = true; break; }
                }
            }
            if (!hasHelper) return;
            Down.Value = false;
            Health.Value = 45f;
        }

        public void HealServer(float amount)
        {
            if (!IsServer || !IsAlive || Down.Value) return;
            Health.Value = Mathf.Min(MaxHealth, Health.Value + amount);
        }

        /// <summary>Broadcasts a gunshot origin to every client through the server. Clients forward to the server first.</summary>
        public void NotifyGunshot(Vector3 origin, Vector3 dir, ushort weaponId)
        {
            if (NetworkManager.Singleton == null) return;
            if (IsServer) GunshotRpc(origin, dir, weaponId);
            else GunshotServerRpc(origin, dir, weaponId);
        }

        /// <summary>Broadcasts a footstep so other clients hear it. Local audio stays in PlayerMotor.</summary>
        public void NotifyFootstep(Vector3 pos, float volume, int surface)
        {
            if (NetworkManager.Singleton == null) return;
            if (IsServer) FootstepRpc(pos, volume, surface);
            else FootstepServerRpc(pos, volume, surface);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void FootstepServerRpc(Vector3 pos, float volume, int surface)
        {
            if (!IsServer) return;
            FootstepRpc(pos, volume, surface);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Everyone)]
        public void FootstepRpc(Vector3 pos, float volume, int surface)
        {
            MatchDirector director = MatchDirector.Instance;
            if (director != null && director.LocalPlayer == this) return;   // owner already plays locally
            GameAudio.Ensure();
            if (GameAudio.Instance != null) GameAudio.Instance.PlayFootstep(pos, Mathf.Clamp(volume, 0f, 0.5f), surface);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void GunshotServerRpc(Vector3 origin, Vector3 dir, ushort weaponId)
        {
            if (!IsServer) return;
            GunshotRpc(origin, dir, weaponId);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Everyone)]
        public void GunshotRpc(Vector3 origin, Vector3 dir, ushort weaponId)
        {
            MatchDirector director = MatchDirector.Instance;
            PlayerNet local = director != null ? director.LocalPlayer : null;
            Vector3 listenerPos;
            if (local != null) listenerPos = local.transform.position;
            else if (Camera.main != null) listenerPos = Camera.main.transform.position;
            else return;

            // The shooter's own process already played the shot in WeaponController. Everyone
            // else needs both layers: real 3D gunfire inside 120 m and the dull far shot beyond.
            if (local == this) return;
            GameAudio.Ensure();
            if (GameAudio.Instance == null) return;

            float sqr = (listenerPos - origin).sqrMagnitude;
            if (sqr <= 120f * 120f) GameAudio.Instance.PlayGunshot(origin, 0.9f, weaponId);
            else GameAudio.Instance.PlayDistantGunshot(origin);
        }

        public bool IsEnemy(PlayerNet other)
        {
            if (other == null || other == this) return false;
            return TeamId.Value != other.TeamId.Value || TeamId.Value == 0;
        }
    }
}
