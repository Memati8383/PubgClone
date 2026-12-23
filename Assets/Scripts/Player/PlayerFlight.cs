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

        private PlayerNet _net;
        private PlayerMotor _motor;
        private CharacterController _cc;
        private float _vy;
        private Vector3 _horizontal;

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

            Vector3 pos = flight.RiderPosition((int)_net.OwnerClientId);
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
            bool overIsland = Mathf.Abs(pos.x) <= 470f && Mathf.Abs(pos.z) <= 470f && groundHere > 5f;

            if (mine)
            {
                if (InputHub.JumpPressed && overIsland) _net.RequestDeployServerRpc(ModeFreefall);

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
                    _net.RequestDeployServerRpc(ModeFreefall);
                }
            }
            else
            {
                // Bots drop at their own beat once the route is over land.
                float jumpAt = 0.15f + ((int)_net.OwnerClientId % 7) * 0.09f;
                if (overIsland && flight.Progress >= jumpAt)
                {
                    _net.RequestDeployServerRpc(ModeFreefall);
                }
            }
        }

        // ---- freefall / chute ----------------------------------------------------------

        private void TickAir(float dt, byte mode, bool mine, bool bot)
        {
            bool chute = mode == ModeChute;
            float terminal = chute ? ChuteFall : FreefallTerminal;
            float accel = chute ? 60f : 45f;
            _vy = Mathf.MoveTowards(_vy, -terminal, accel * dt);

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
                    wish = new Vector3(Mathf.Sin(Time.time * 0.7f + (int)_net.OwnerClientId), 0f, Mathf.Cos(Time.time * 0.9f + (int)_net.OwnerClientId));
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
                _net.RequestDeployServerRpc(ModeChute);
                return;
            }

            if (chute && _cc != null && _cc.isGrounded)
            {
                _net.RequestDeployServerRpc(ModeGround);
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
