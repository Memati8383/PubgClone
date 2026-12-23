using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Server-side bot. Four states: fall, patrol, loot, fight. No NavMesh — the island is open
    /// and the CharacterController slides off geometry, so steering straight at a waypoint plus a
    /// short stuck timer is enough for a prototype.
    /// </summary>
    public class BotBrain : MonoBehaviour
    {
        private enum State { Falling, Patrol, Loot, Fight }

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
        private float _thinkTimer;
        private float _strafePhase;
        private float _airTime;
        private bool _recovered;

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
        }

        private void Update()
        {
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
                if (_motor.IsGrounded) { _state = State.Patrol; _retargetTimer = 0f; }
                return;
            }

            _enemy = FindEnemy();
            if (_enemy != null) { _state = State.Fight; return; }

            var zone = ZoneController.Instance;
            if (zone != null && zone.IsOutside(transform.position, 12f))
            {
                _state = State.Patrol;
                _target = zone.PullInside(transform.position, 20f);
                _retargetTimer = 6f;
                return;
            }

            if (_state == State.Fight) _state = State.Patrol;
        }

        private PlayerNet FindEnemy()
        {
            var director = MatchDirector.Instance;
            if (director == null) return null;
            PlayerNet best = null;
            float bestDist = 58f * 58f;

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
                if (to.sqrMagnitude > 0.01f)
                {
                    float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), dt * 6f);
                    _motor.Yaw = yaw;
                }

                // Keep a little distance and strafe so bots are not statues.
                float dist = to.magnitude;
                Vector2 move = dist > 22f ? new Vector2(0f, 1f) : dist < 8f ? new Vector2(0f, -1f) : new Vector2(Mathf.Sin(Time.time * 2f + _strafePhase), 0f);
                _motor.TickBot(move, false, dt);

                _fireTimer -= dt;
                if (_fireTimer <= 0f) FireAt(_enemy);
                return;
            }

            if (_state == State.Falling)
            {
                _motor.TickBot(Vector2.zero, false, dt);
                return;
            }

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

            _fireTimer = 60f / Mathf.Max(1f, def.Rpm) * Random.Range(1.0f, 1.8f);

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
            _inv.ConsumeAmmoServerRpc();

            GameAudio.Ensure();
            if (GameAudio.Instance != null) GameAudio.Instance.PlayGunshot(eye, 0.7f, weaponId);
        }
    }
}
