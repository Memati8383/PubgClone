using UnityEngine;

namespace PubgClone
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        public const float WalkSpeed = 4.4f;
        public const float SprintSpeed = 6.3f;
        public const float CrouchSpeed = 2.3f;
        public const float ProneSpeed = 1.3f;
        public const float AdsSpeed = 3.0f;
        public const float JumpHeight = 1.15f;
        public const float Gravity = -19f;

        private CharacterController _cc;
        private PlayerNet _net;
        private int _footstepMode = -1;   // -1 unknown, 0 timer, 1 animation events
        private float _verticalVelocity;
        private float _stepTimer;
        private float _lastGroundedTime = -10f;

        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public bool IsMoving => _cc != null && _cc.velocity.sqrMagnitude > 0.6f;
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsProne { get; private set; }
        public bool IsAds { get; set; }
        public float Yaw { get; set; }

        // Stance heights for the controller + camera.
        public float EyeHeight => IsProne ? 0.45f : IsCrouching ? 1.05f : 1.62f;
        public float StanceHeight => IsProne ? 0.7f : IsCrouching ? 1.2f : 1.8f;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _net = GetComponent<PlayerNet>();
            _cc.height = 1.8f;
            _cc.radius = 0.32f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.stepOffset = 0.35f;
            _cc.slopeLimit = 50f;
        }

        public void Tick(float dt)
        {
            if (_cc == null) return;
            if (!_cc.enabled) return;

            Vector2 move = InputHub.Move;

            if (InputHub.PronePressed)
            {
                IsProne = !IsProne;
            }

            IsCrouching = InputHub.CrouchHeld && !IsProne;

            IsSprinting = InputHub.SprintHeld && move.y > 0.5f && !IsCrouching && !IsProne && !IsAds;

            FaceMoveDirection(move, dt);
            Step(move, dt, InputHub.JumpPressed);
        }

        /// <summary>
        /// Body turns toward the direction it is actually travelling; aiming keeps the body on
        /// the camera yaw. Without this the character moon-walks sideways/backwards facing forward.
        /// </summary>
        private void FaceMoveDirection(Vector2 move, float dt)
        {
            float targetYaw;
            if (!IsAds && move.sqrMagnitude > 0.04f)
            {
                Vector3 wish = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(move.x, 0f, move.y);
                targetYaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
            }
            else
            {
                targetYaw = Yaw;
            }

            float current = transform.eulerAngles.y;
            float next = Mathf.MoveTowardsAngle(current, targetYaw, 720f * dt);
            transform.rotation = Quaternion.Euler(0f, next, 0f);
        }

        /// <summary>Bot drive path: no input hub, same locomotion rules.</summary>
        public void TickBot(Vector2 move, bool sprint, float dt)
        {
            IsProne = false;
            IsCrouching = false;
            IsSprinting = sprint && move.y > 0.5f;
            Step(move, dt, false);
        }

        private void Step(Vector2 move, float dt, bool jump)
        {

            float height = StanceHeight;
            if (Mathf.Abs(_cc.height - height) > 0.01f)
            {
                _cc.height = Mathf.MoveTowards(_cc.height, height, 4f * dt);
                _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
            }

            float speed = WalkSpeed;
            if (IsProne) speed = ProneSpeed;
            else if (IsCrouching) speed = CrouchSpeed;
            else if (IsAds) speed = AdsSpeed;
            else if (IsSprinting) speed = SprintSpeed;

            Quaternion rot = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 wish = rot * new Vector3(move.x, 0f, move.y);
            Vector3 planar = wish * speed;

            // Water: float at the surface and swim slower instead of sinking to the sea floor.
            if (IslandGenerator.Instance != null)
            {
                float groundY = IslandGenerator.Instance.SampleHeight(transform.position.x, transform.position.z);
                if (groundY < IslandGenerator.SeaLevel - 0.5f && transform.position.y < IslandGenerator.SeaLevel + 0.15f)
                {
                    float surface = IslandGenerator.SeaLevel - 0.5f;
                    float dy = Mathf.Clamp((surface - transform.position.y) * 5f, -3f, 3f);
                    _verticalVelocity = 0f;
                    _cc.Move((planar * 0.55f + Vector3.up * dy) * dt);
                    return;
                }
            }

            if (_cc.isGrounded) _lastGroundedTime = Time.time;

            // Coyote time: on uneven terrain isGrounded drops for a frame while walking a slope,
            // and a jump press on that frame used to be swallowed.
            bool groundedNow = _cc.isGrounded || (Time.time - _lastGroundedTime) < 0.12f;

            if (_cc.isGrounded)
            {
                _verticalVelocity = -2f;
            }
            if (groundedNow && jump && !IsProne && !IsCrouching)
            {
                _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
            }
            else if (!_cc.isGrounded)
            {
                _verticalVelocity += Gravity * dt;
            }
            Vector3 velocity = planar + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * dt);

            // Footsteps: the Ch15 rig fires OnFootstepEvent from the blend clips; other rigs
            // keep the timer cadence.
            if (_footstepMode < 0) _footstepMode = GetComponentInChildren<MeshyAnimator>() != null ? 1 : 0;
            if (_footstepMode == 0)
            {
                if (_cc.isGrounded && planar.sqrMagnitude > 0.5f)
                {
                    _stepTimer -= dt * (speed / WalkSpeed);
                    if (_stepTimer <= 0f)
                    {
                        _stepTimer = IsSprinting ? 0.32f : 0.5f;
                        EmitFootstep();
                    }
                }
                else
                {
                    _stepTimer = Mathf.Min(_stepTimer, 0.2f);
                }
            }
        }

        /// <summary>One footstep: local audio for the owner, RPC for every other peer.</summary>
        public void EmitFootstep()
        {
            if (_cc == null || !_cc.isGrounded) return;
            if (_net != null && _net.IsSpawned && (!_net.IsAlive || _net.Deploy.Value != PlayerFlight.ModeGround)) return;

            bool loud = !IsCrouching && !IsProne;
            float footVol = loud ? 0.5f : 0.16f;
            int surface = SurfaceUnder();

            bool localOwner = _net == null || (_net.IsOwner && !_net.IsBot.Value);
            if (localOwner)
            {
                GameAudio.Ensure();
                if (GameAudio.Instance != null)
                    GameAudio.Instance.PlayFootstep(transform.position, footVol, surface);
            }
            if (_net != null) _net.NotifyFootstep(transform.position, footVol, surface);
        }

        /// <summary>0 dirt, 1 grass, 2 concrete, 3 wood — read off whatever the controller is standing on.</summary>
        private int SurfaceUnder()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1.2f, GameInfo.MaskWorld, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is TerrainCollider) return (Mathf.PerlinNoise(transform.position.x * 0.05f, transform.position.z * 0.05f) > 0.55f) ? 1 : 0;
                return 2;
            }
            return 0;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            _cc.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Yaw = yaw;
            _verticalVelocity = 0f;
            _cc.enabled = true;
        }
    }
}
