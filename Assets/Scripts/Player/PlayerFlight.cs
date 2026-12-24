using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// The three air states between spawn and boots on ground: riding the plane, freefall, chute.
    /// The owner drives its own body (position is owner-authoritative); the server only says
    /// which state each player is in, so a client cannot skip the fall.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerFlight : MonoBehaviour
    {
        public const byte ModePlane = 0;
        public const byte ModeFreefall = 1;
        public const byte ModeChute = 2;
        public const byte ModeGround = 3;

        public const float FreefallTerminal = 55f;
        public const float ChuteFall = 6f;
        public const float FreefallSteer = 9f;
        public const float ChuteSteer = 7f;
        public const float AutoChuteHeight = 85f;

        // Canopy glide model: the chute carries forward speed and turns with the stick.
        public const float ChuteGlideFast = 14f;
        public const float ChuteGlideMid = 9f;
        public const float ChuteGlideSlow = 4f;
        public const float ChuteTurnDeg = 80f;

        private PlayerNet _net;
        private PlayerMotor _motor;
        private CharacterController _cc;
        private float _vy;
        private Vector3 _horizontal;
        private float _glideSpeed;
        private Vector3 _glideDir;
        private byte _lastDeployRequest = 255;
        private float _deployCooldown;

        private void Awake()
        {
            _net = GetComponent<PlayerNet>();
            _motor = GetComponent<PlayerMotor>();
            _cc = GetComponent<CharacterController>();
        }

        private bool DrivesLocally => _net != null && _net.IsSpawned && _net.IsOwner && !_net.IsBot.Value;
        private bool DrivesAsBot => _net != null && _net.IsSpawned && _net.IsServer && _net.IsBot.Value;

        private void Update()
        {
            if (_net == null || !_net.IsSpawned) return;

            bool mine = DrivesLocally;
            bool bot = DrivesAsBot;
            if (!mine && !bot) return;

            byte mode = _net.Deploy.Value;

            if (mode == ModeGround)
            {
                if (_vy < -1f && mine)
                {
                    GameAudio.Ensure();
                    if (GameAudio.Instance != null) GameAudio.Instance.PlayLand(transform.position);
                }
                if (mine)
                {
                    GameAudio.Ensure();
                    if (GameAudio.Instance != null) GameAudio.Instance.SetPlaneVolume(0f);
                }
                _vy = 0f;
                _horizontal = Vector3.zero;
                return;
            }

            float dt = Time.deltaTime;
            if (mode == ModePlane) TickPlane(dt, mine);
            else TickAir(dt, mode, mine, bot);
        }

        // ---- plane ---------------------------------------------------------------------

        private void TickPlane(float dt, bool mine)
        {
            var flight = FlightController.Instance;
            if (flight == null) return;

            // NetId is unique per body; OwnerClientId is 0 for every bot, which stacked the
            // whole bot roster on seat 0.
            Vector3 pos = flight.RiderPosition(_net.NetId);
            SetPosition(pos, keepYaw: true);

            if (mine)
            {
                // Look where the plane is going, so the camera rides behind the tail.
                Vector3 dir = flight.End.Value - flight.Start.Value;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    _motor.Yaw = yaw;
                    var cam = GetComponent<PlayerCamera>();
                    if (cam != null) cam.SetYaw(yaw);
                }

                GameAudio.Ensure();
                if (GameAudio.Instance != null) GameAudio.Instance.SetPlaneVolume(0.55f);
            }

            // Jumping is only allowed over the island: deploying past the map edge drops a
            // player into empty water with nothing to land on.
            // Over land, not just inside the map bounds: a drop over the shallow sea lands a
            // bot in water with nothing to walk on.
            float groundHere = IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(pos.x, pos.z) : 10f;
            float dropBound = GameInfo.MapSizeMeters * 0.5f - 30f;
            bool overIsland = Mathf.Abs(pos.x) <= dropBound && Mathf.Abs(pos.z) <= dropBound && groundHere > 5f;

            if (mine)
            {
                if (InputHub.JumpPressed && overIsland) RequestDeploy(ModeFreefall);

                // Ucak hatti bitti ama oyuncu hala atlamadi: adanin uzerine birak, yoksa sonsuza kadar ucakta kalir.
                if (!flight.Active.Value)
                {
                    if (!overIsland)
                    {
                        Vector3 safe = new Vector3(0f, FlightController.PlaneAltitude, 0f);
                        if (IslandGenerator.Instance != null)
                        {
                            float c = IslandGenerator.Instance.SampleHeight(0f, 0f);
                            safe = new Vector3(0f, Mathf.Max(c + 120f, 60f), 0f);
                        }
                        SetPosition(safe, keepYaw: true);
                    }
                    RequestDeploy(ModeFreefall);
                }
            }
            else
            {
                // Bots drop at their own beat once the route is over land.
                float jumpAt = 0.15f + ((int)_net.NetId % 7) * 0.09f;
                if (overIsland && flight.Progress >= jumpAt)
                {
                    RequestDeploy(ModeFreefall);
                }
            }
        }

        // ---- freefall / chute ----------------------------------------------------------

        private void RequestDeploy(byte target)
        {
            if (Time.time < _deployCooldown) return;
            _deployCooldown = Time.time + 0.4f;
            _net.RequestDeployServerRpc(target);
        }

        private void TickAir(float dt, byte mode, bool mine, bool bot)
        {
            bool chute = mode == ModeChute;
            float accel = chute ? 60f : 45f;
            float terminal = chute ? ChuteFall : FreefallTerminal;
            _vy = Mathf.MoveTowards(_vy, -terminal, accel * dt);

            if (chute && mine)
            {
                // PUBG-style canopy: forward glide with momentum, stick turns the heading,
                // push forward to dive faster, pull back to brake and sink steeper.
                Vector2 move = InputHub.Move;
                if (_glideDir.sqrMagnitude < 0.01f)
                    _glideDir = Quaternion.Euler(0f, _motor.Yaw, 0f) * Vector3.forward;
                _glideDir = Quaternion.Euler(0f, move.x * ChuteTurnDeg * dt, 0f) * _glideDir;
                _glideDir.y = 0f;
                _glideDir.Normalize();

                float targetSpeed = move.y > 0.25f ? ChuteGlideFast : (move.y < -0.25f ? ChuteGlideSlow : ChuteGlideMid);
                _glideSpeed = Mathf.MoveTowards(_glideSpeed, targetSpeed, 14f * dt);

                _motor.Yaw = Mathf.Atan2(_glideDir.x, _glideDir.z) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, _motor.Yaw, 0f);

                float sink = Mathf.Lerp(7.6f, 5.2f, Mathf.InverseLerp(ChuteGlideSlow, ChuteGlideFast, _glideSpeed));
                _vy = Mathf.MoveTowards(_vy, -sink, 60f * dt);

                Vector3 glideVelocity = _glideDir * _glideSpeed + Vector3.up * _vy;
                if (_cc != null && _cc.enabled) _cc.Move(glideVelocity * dt);

                if (GameAudio.Instance != null) GameAudio.Instance.SetPlaneVolume(0f);
                float groundNow = IslandGenerator.Instance != null
                    ? IslandGenerator.Instance.SampleHeight(transform.position.x, transform.position.z)
                    : 0f;
                if (_cc != null && _cc.isGrounded && transform.position.y - groundNow < 1.5f)
                {
                    RequestDeploy(ModeGround);
                    _vy = 0f;
                    _horizontal = Vector3.zero;
                    _glideSpeed = 0f;
                }
                return;
            }

            Vector3 wish = Vector3.zero;
            if (mine)
            {
                Vector2 move = InputHub.Move;
                Quaternion yawRot = Quaternion.Euler(0f, _motor.Yaw, 0f);
                wish = yawRot * new Vector3(move.x, 0f, move.y);
            }
            else if (bot)
            {
                var zone = ZoneController.Instance;
                if (zone != null && zone.IsOutside(transform.position, 30f))
                {
                    Vector3 toCenter = zone.Center.Value - transform.position;
                    toCenter.y = 0f;
                    if (toCenter.sqrMagnitude > 1f) wish = toCenter.normalized;
                    _motor.Yaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                }
                else if (chute)
                {
                    wish = new Vector3(Mathf.Sin(Time.time * 0.7f + _net.NetId), 0f, Mathf.Cos(Time.time * 0.9f + _net.NetId));
                }
            }

            float steer = chute ? ChuteSteer : FreefallSteer;
            _horizontal = Vector3.MoveTowards(_horizontal, wish.normalized * Mathf.Min(1f, wish.magnitude) * steer, 30f * dt);

            Vector3 velocity = _horizontal + Vector3.up * _vy;
            if (_cc != null && _cc.enabled) _cc.Move(velocity * dt);

            float ground = IslandGenerator.Instance != null
                ? IslandGenerator.Instance.SampleHeight(transform.position.x, transform.position.z)
                : 0f;
            float aboveGround = transform.position.y - ground;

            if (mine)
            {
                GameAudio.Ensure();
                if (GameAudio.Instance != null) GameAudio.Instance.SetPlaneVolume(mode == ModeChute ? 0f : 0.25f);
            }

            if (!chute && aboveGround < AutoChuteHeight)
            {
                if (mine)
                {
                    GameAudio.Ensure();
                    if (GameAudio.Instance != null) GameAudio.Instance.PlayParachute(transform.position);
                }
                RequestDeploy(ModeChute);
                return;
            }

            if (chute && _cc != null && _cc.isGrounded)
            {
                RequestDeploy(ModeGround);
                _vy = 0f;
                _horizontal = Vector3.zero;
            }
        }

        private void SetPosition(Vector3 pos, bool keepYaw)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = pos;
            if (!keepYaw) transform.rotation = Quaternion.Euler(0f, _motor.Yaw, 0f);
            if (_cc != null) _cc.enabled = true;
        }
    }
}
