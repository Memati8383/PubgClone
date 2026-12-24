using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Server-side bot. Five states: fall, patrol, loot, fight (retreat is a sub-mode of fight).
    /// No NavMesh — the island is open and the CharacterController slides off geometry, so steering
    /// straight at a waypoint plus a short stuck timer is enough for a prototype.
    /// </summary>
    public class BotBrain : MonoBehaviour
    {
        private enum State { Falling, Patrol, Loot, Fight }

        // --- tuning ---
        private const float EnemyRange = 70f;          // was 58 — bots see a bit further now
        private const float ReactionDelay = 0.6f;      // s, human-ish first-shot delay on a fresh target
        private const float FireRateScaleMin = 1.10f;  // extra multiplier on top of the weapon RPM
        private const float FireRateScaleMax = 1.75f;
        private const float LootSearchRadius = 30f;
        private const float LootTakeDist = 2f;
        private const float LootScanInterval = 1f;     // OverlapSphere once a second, never per frame
        private const float RetreatHealth = 35f;
        private const float RetreatSeconds = 3f;       // hold fire this long
        private const float RetreatResumeDist = 12f;   // stop backing off once this far from the enemy
        private const float RetreatCooldown = 5f;      // s after a retreat before another is allowed

        private PlayerNet _net;
        private PlayerMotor _motor;
        private PlayerInventory _inv;

        private State _state = State.Falling;
        private Vector3 _target;
        private float _retargetTimer;
        private float _fireTimer;
        private float _stuckTimer;
        private Vector3 _lastPos;
        private PlayerNet _enemy;
        private PlayerNet _lastEnemy;
        private float _thinkTimer;
        private float _strafePhase;
        private float _airTime;
        private bool _recovered;

        // Loot state
        private float _lootScanAt;
        private LootPickup _loot;
        private readonly HashSet<uint> _ignoredLoot = new HashSet<uint>();

        // Retreat state
        private float _retreatUntil;
        private float _nextRetreatAt;

        public void InitServer(PlayerNet net)
        {
            _net = net;
            _motor = GetComponent<PlayerMotor>();
            _inv = GetComponent<PlayerInventory>();

            ushort weapon = Items.WeaponPool[Random.Range(0, Items.WeaponPool.Length)];
            if (_inv.IsServer)
            {
                _inv.ApplyItemServer(weapon, 1);
                _inv.ApplyItemServer(weapon == ItemIds.Smg9 || weapon == ItemIds.Pistol92 ? ItemIds.Ammo9 : ItemIds.Ammo762, 120);
            }

            _retargetTimer = 0f;
            _state = State.Falling;
            _strafePhase = Random.Range(0f, 6.28f);
            _lootScanAt = 0f;
            _loot = null;
            _enemy = null;
            _lastEnemy = null;
            _retreatUntil = 0f;
            _nextRetreatAt = 0f;
            _ignoredLoot.Clear();
        }

        private void Update()
        {
            var md = MatchDirector.Instance;
            if (md != null && (md.MatchOver.Value || md.LobbyPhase.Value)) return;
            if (_net == null || !_net.IsServer) return;
            if (!_net.IsAlive) return;

            float dt = Time.deltaTime;

            if (_net.Deploy.Value != PlayerFlight.ModeGround)
            {
                return;   // PlayerFlight owns movement until boots are on the ground
            }

            if (_net.Down.Value)
            {
                _motor.TickBot(Vector2.zero, false, dt);
                return;
            }

            // Emniyet supabi: bot haritanin disina itildiyse veya bir geometriye sikistysa
            // sonsuza kadar dusmesin, zemine geri oturt.
            _airTime = _motor.IsGrounded ? 0f : _airTime + dt;
            if (_airTime > 4f && !_recovered)
            {
                _recovered = true;
                var island = IslandGenerator.Instance;
                float half = IslandGenerator.MapHalf - 20f;
                Vector3 p = transform.position;
                p.x = Mathf.Clamp(p.x, -half, half);
                p.z = Mathf.Clamp(p.z, -half, half);
                float h = island != null ? island.SampleHeight(p.x, p.z) : 0f;
                if (h < 5f)
                {
                    // Suya inen bot: adanin ortasina cek, orada zemin var.
                    p.x = Random.Range(-60f, 60f);
                    p.z = Random.Range(-60f, 60f);
                    h = island != null ? island.SampleHeight(p.x, p.z) : 10f;
                }
                p.y = h + 1.6f;
                _motor.Teleport(p, _motor.Yaw);
                _airTime = 0f;
                _recovered = false;
            }

            _thinkTimer -= dt;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = 0.35f;
                Think();
            }

            Act(dt);
        }

        private void Think()
        {
            if (_state == State.Falling && _motor != null)
            {
                if (_motor.IsGrounded) { _state = State.Patrol; _retargetTimer = 0f; _lootScanAt = 0f; }
                return;
            }

            EvaluateWeapon();

            _enemy = FindEnemy();
            if (_enemy != null)
            {
                // Insan gibi: yeni hedefe ilk atis hemen degil, kisa bir tepki gecikmesiyle.
                if (_lastEnemy != _enemy)
                {
                    _lastEnemy = _enemy;
                    _fireTimer = Mathf.Max(_fireTimer, ReactionDelay);
                }
                _state = State.Fight;
                return;
            }
            _lastEnemy = null;

            var zone = ZoneController.Instance;
            if (zone != null && zone.IsOutside(transform.position, 12f))
            {
                _state = State.Patrol;
                _target = zone.PullInside(transform.position, 20f);
                _retargetTimer = 6f;
                return;
            }

            // Loot: saniyede bir tarama, 30 m icindeki en yakin sandik hedef.
            if (Time.time >= _lootScanAt)
            {
                ScanLoot();
            }

            if (_loot != null)
            {
                _state = State.Loot;
                _target = _loot.transform.position;
                return;
            }

            if (_state == State.Fight || _state == State.Loot) _state = State.Patrol;
        }

        // ---- Loot ----

        private void ScanLoot()
        {
            _lootScanAt = Time.time + LootScanInterval;
            _loot = null;
            if (_inv == null) return;

            if (_ignoredLoot.Count > 64) _ignoredLoot.Clear();

            var hits = Physics.OverlapSphere(transform.position, LootSearchRadius, GameInfo.MaskLoot, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var pickup = hits[i].GetComponentInParent<LootPickup>();
                if (pickup == null) continue;
                if (LootSpawner.IsTaken(pickup.LootId)) continue;
                if (_ignoredLoot.Contains(pickup.LootId)) continue;
                float d = (pickup.transform.position - transform.position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    _loot = pickup;
                }
            }
        }

        /// <summary>Bot server-owned: itemi dogrudan uygular, sandigi alinmis isaretler ve kaldirir.</summary>
        private void TryTakeLoot()
        {
            if (_loot == null || _inv == null || !_inv.IsServer) return;

            if (LootSpawner.IsTaken(_loot.LootId))
            {
                _loot = null;
                _lootScanAt = Time.time + LootScanInterval;
                return;
            }

            bool applied = _inv.ApplyItemServer(_loot.ItemId, _loot.Amount);
            if (applied)
            {
                // Broadcast so the crate disappears on every client, not just on the host.
                uint takenId = _loot.LootId;
                var director = MatchDirector.Instance;
                if (director != null) director.LootTakenEverywhereRpc(takenId);
                else { LootSpawner.MarkTaken(takenId); Destroy(_loot.gameObject); }
            }
            else
            {
                // Envanter dolu (orn. iki silah slotu da dolu) — bu sandigi atla.
                _ignoredLoot.Add(_loot.LootId);
            }
            _loot = null;
            _lootScanAt = Time.time + LootScanInterval;
        }

        // ---- Weapon choice ----

        private static int WeaponRank(ushort id)
        {
            if (id == ItemIds.Bolt98) return 4;
            if (id == ItemIds.Ar47) return 3;
            if (id == ItemIds.Smg9) return 2;
            if (id == ItemIds.Pistol92) return 1;
            return 0;
        }

        /// <summary>Bitmis silahi birak, veya diger slottaki daha iyi silaha gec. Sadece server.</summary>
        private void EvaluateWeapon()
        {
            if (_inv == null || !_inv.IsServer) return;

            int slot = _inv.ActiveSlot.Value;
            ushort active = _inv.ActiveWeaponId;
            ushort other = slot == 0 ? _inv.Weapon1.Value : _inv.Weapon0.Value;
            if (other == ItemIds.None) return;

            var activeDef = Items.Get(active);
            var otherDef = Items.Get(other);
            if (otherDef == null) return;

            int activeMag = _inv.ActiveMag;
            int activeReserve = activeDef != null ? _inv.AmmoFor(activeDef.AmmoId) : 0;
            int otherMag = slot == 0 ? _inv.Mag1.Value : _inv.Mag0.Value;
            int otherReserve = _inv.AmmoFor(otherDef.AmmoId);

            bool activeDry = activeDef == null || (activeMag <= 0 && activeReserve <= 0);
            bool otherUsable = otherMag > 0 || otherReserve > 0;
            if (!otherUsable) return;

            if (activeDry || WeaponRank(other) > WeaponRank(active))
            {
                _inv.SwitchSlot();
            }
        }

        // ---- Targeting ----

        private PlayerNet FindEnemy()
        {
            var director = MatchDirector.Instance;
            if (director == null) return null;
            PlayerNet best = null;
            float bestDist = EnemyRange * EnemyRange;

            for (int i = 0; i < director.Players.Count; i++)
            {
                var p = director.Players[i];
                if (p == null || p == _net || !p.IsAlive) continue;
                if (!_net.IsEnemy(p)) continue;
                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d >= bestDist) continue;
                Vector3 eye = transform.position + Vector3.up * 1.5f;
                Vector3 to = (p.transform.position + Vector3.up * 1.1f) - eye;
                if (Physics.Raycast(eye, to.normalized, to.magnitude, GameInfo.MaskWorld, QueryTriggerInteraction.Ignore)) continue;
                bestDist = d;
                best = p;
            }
            return best;
        }

        private void Act(float dt)
        {
            _retargetTimer -= dt;

            if (_state == State.Fight && _enemy != null)
            {
                Vector3 to = _enemy.transform.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;

                if (to.sqrMagnitude > 0.01f)
                {
                    float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), dt * 6f);
                    _motor.Yaw = yaw;
                }

                // Geri cekilme: can 35 altinda ve dusman gorunurken 8-14 m uzaklas, 3 sn ates etme.
                if (_net.Health.Value < RetreatHealth && Time.time >= _nextRetreatAt)
                {
                    _retreatUntil = Time.time + RetreatSeconds;
                    _nextRetreatAt = _retreatUntil + RetreatCooldown;
                }
                bool retreating = Time.time < _retreatUntil;

                Vector2 move;
                if (retreating)
                {
                    // Geri geri: move negatif. Yeterince uzaklastiysa dur ve yan adim at.
                    move = dist < RetreatResumeDist ? new Vector2(0f, -1f) : new Vector2(Mathf.Sin(Time.time * 2f + _strafePhase), 0f);
                }
                else
                {
                    // Keep a little distance and strafe so bots are not statues.
                    move = dist > 22f ? new Vector2(0f, 1f) : dist < 8f ? new Vector2(0f, -1f) : new Vector2(Mathf.Sin(Time.time * 2f + _strafePhase), 0f);
                }
                _motor.TickBot(move, retreating, dt);

                if (!retreating)
                {
                    _fireTimer -= dt;
                    if (_fireTimer <= 0f) FireAt(_enemy);
                }
                return;
            }

            if (_state == State.Falling)
            {
                _motor.TickBot(Vector2.zero, false, dt);
                return;
            }

            if (_state == State.Loot && _loot != null)
            {
                Vector3 toLoot = _loot.transform.position - transform.position;
                toLoot.y = 0f;
                float lootDist = toLoot.magnitude;

                if (lootDist <= LootTakeDist)
                {
                    TryTakeLoot();
                    _motor.TickBot(Vector2.zero, false, dt);
                    _stuckTimer = 0f;
                    _lastPos = transform.position;
                    return;
                }

                if (lootDist > 0.01f)
                {
                    float lootYaw = Mathf.Atan2(toLoot.x, toLoot.z) * Mathf.Rad2Deg;
                    _motor.Yaw = Mathf.MoveTowardsAngle(_motor.Yaw, lootYaw, 220f * dt);
                    transform.rotation = Quaternion.Euler(0f, _motor.Yaw, 0f);
                }
                _motor.TickBot(new Vector2(0f, 1f), true, dt);

                // Sandiga giderken bir geometriye takildiysa o sandigi atla, digerine gec.
                if ((transform.position - _lastPos).sqrMagnitude < 0.04f)
                {
                    _stuckTimer += dt;
                    if (_stuckTimer > 1.5f)
                    {
                        _stuckTimer = 0f;
                        if (_loot != null) _ignoredLoot.Add(_loot.LootId);
                        _loot = null;
                        _lootScanAt = Time.time + LootScanInterval;
                        _state = State.Patrol;
                        _retargetTimer = 0f;
                    }
                }
                else
                {
                    _stuckTimer = 0f;
                }
                _lastPos = transform.position;
                return;
            }

            if (_state == State.Loot) _state = State.Patrol;

            if (_retargetTimer <= 0f || _target == Vector3.zero)
            {
                _retargetTimer = Random.Range(6f, 14f);
                var island = IslandGenerator.Instance;
                if (island != null && island.BotWaypoints != null && island.BotWaypoints.Count > 0)
                {
                    _target = island.BotWaypoints[Random.Range(0, island.BotWaypoints.Count)];
                }
                else
                {
                    _target = transform.position + new Vector3(Random.Range(-40f, 40f), 0f, Random.Range(-40f, 40f));
                }
            }

            Vector3 dir = _target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 2.5f)
            {
                _retargetTimer = 0f;
                _motor.TickBot(Vector2.zero, false, dt);
                return;
            }

            float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            _motor.Yaw = Mathf.MoveTowardsAngle(_motor.Yaw, targetYaw, 180f * dt);
            transform.rotation = Quaternion.Euler(0f, _motor.Yaw, 0f);
            _motor.TickBot(new Vector2(0f, 1f), true, dt);

            // Stuck check: pushed into a wall or a building corner, pick a new waypoint.
            if ((transform.position - _lastPos).sqrMagnitude < 0.04f)
            {
                _stuckTimer += dt;
                if (_stuckTimer > 1.5f) { _retargetTimer = 0f; _stuckTimer = 0f; }
            }
            else
            {
                _stuckTimer = 0f;
            }
            _lastPos = transform.position;
        }

        private void FireAt(PlayerNet target)
        {
            ushort weaponId = _inv.ActiveWeaponId;
            var def = Items.Get(weaponId);
            if (def == null)
            {
                _fireTimer = 1f;
                return;
            }

            // Ates hizi biraz yavaslatildi — insan gibi, tam RPM degil.
            _fireTimer = 60f / Mathf.Max(1f, def.Rpm) * Random.Range(FireRateScaleMin, FireRateScaleMax);

            if (_inv.ActiveMag <= 0)
            {
                _inv.ReloadServerRpc(def.MagSize);
                return;
            }

            Vector3 eye = transform.position + Vector3.up * 1.5f;
            Vector3 aim = (target.transform.position + Vector3.up * 1.15f - eye).normalized;
            float spread = def.SpreadDeg * 1.6f;
            aim = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f) * aim;

            ProjectileSystem.Ensure();
            if (ProjectileSystem.Instance != null)
            {
                ProjectileSystem.Instance.Fire(eye + aim * 0.5f, aim, def, _net, _net.NetId);
            }
            _net.NotifyGunshot(eye + aim * 0.5f, aim, weaponId);
            _inv.ConsumeAmmoServerRpc();

            GameAudio.Ensure();
            if (GameAudio.Instance != null) GameAudio.Instance.PlayGunshot(eye, 0.7f, weaponId);
        }
    }
}
