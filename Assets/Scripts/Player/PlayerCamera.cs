using UnityEngine;
using UnityEngine.InputSystem;

namespace PubgClone
{
    /// <summary>
    /// Third/first person camera rig. Yaw and pitch are shared by both modes, so switching
    /// never moves where the gun points.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        public const float TppDistance = 3.1f;
        public const float TppShoulder = 0.62f;
        public const float BaseFov = 68f;
        public const float AdsFov = 44f;
        public const float MinPitch = -78f;
        public const float MaxPitch = 78f;

        public Camera Cam { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool FirstPerson { get; private set; }
        public bool IsAiming { get; set; }
        public float AdsFovOverride = -1f;
        public float Lean { get; private set; }

        private float _distance = TppDistance;
        private float _fov = BaseFov;
        private Quaternion _gyroPrev;
        private bool _gyroHasPrev;

        public float YawDeg => Yaw;
        public float PitchDeg => Pitch;
        public Quaternion AimRotation => Quaternion.Euler(Pitch, Yaw, 0f);

        public void Bind(Camera cam)
        {
            Cam = cam;
            // Scene camera shipped with a 900 m far clip, which cut the sea off before the horizon.
            if (cam != null && cam.farClipPlane < 28000f) cam.farClipPlane = 30000f;
        }

        public void SetYaw(float yaw) => Yaw = yaw;

        /// <summary>Recoil impulse straight into the aim, so recovery is a real mouse/touch pull.</summary>
        public void Kick(float pitchUp, float yawRight)
        {
            Pitch = Mathf.Clamp(Pitch - pitchUp, MinPitch, MaxPitch);
            Yaw += yawRight;
        }

        public void ToggleView()
        {
            FirstPerson = !FirstPerson;
            _distance = FirstPerson ? 0f : TppDistance;
        }

        /// <summary>Called once per frame for the local player only.</summary>
        public void Tick(float dt, PlayerMotor motor)
        {
            Vector2 look = InputHub.Look;
            float leanTarget = 0f;
            if (InputHub.LeanLeftHeld) leanTarget = -1f;
            else if (InputHub.LeanRightHeld) leanTarget = 1f;
            Lean = Mathf.MoveTowards(Lean, leanTarget, 6f * dt);

            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, MinPitch, MaxPitch);

            // Real gyro aim: AttitudeSensor delta feeds the same yaw/pitch the mouse and touch
            // pad write to. Null on desktop and on devices without the sensor, so it is a no-op.
            if (InputHub.GyroEnabled)
            {
                AttitudeSensor att = AttitudeSensor.current;
                if (att != null)
                {
                    if (!att.enabled) InputSystem.EnableDevice(att);
                    Quaternion cur = att.attitude.ReadValue();
                    if (_gyroHasPrev)
                    {
                        Quaternion step = Quaternion.Inverse(_gyroPrev) * cur;
                        Vector3 euler = step.eulerAngles;
                        float dy = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.y), -10f, 10f);
                        float dp = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), -10f, 10f);
                        Yaw += dy * 1.2f;
                        Pitch = Mathf.Clamp(Pitch - dp * 1.2f, MinPitch, MaxPitch);
                    }
                    _gyroPrev = cur;
                    _gyroHasPrev = true;
                }
                else
                {
                    _gyroHasPrev = false;
                }
            }
            else
            {
                _gyroHasPrev = false;
            }

            Yaw = Mathf.Repeat(Yaw + 180f, 360f) - 180f;

            if (InputHub.SwitchViewPressed && !IsAiming) ToggleView();

            Apply(motor);
        }

        public void Apply(PlayerMotor motor)
        {
            if (CinematicIntro.BlockCamera) return;
            if (Cam == null || motor == null) return;

            float eye = motor.EyeHeight;
            Vector3 pivot = transform.position + Vector3.up * eye;
            Quaternion aim = Quaternion.Euler(Pitch, Yaw, 0f);

            float targetFov = IsAiming ? (AdsFovOverride > 0f ? AdsFovOverride : AdsFov) : BaseFov;
            _fov = Mathf.Lerp(_fov, targetFov, 0.18f);
            Cam.fieldOfView = _fov;

            if (FirstPerson)
            {
                Vector3 local = new Vector3(Lean * 0.12f, 0f, 0.08f);
                Cam.transform.position = pivot + aim * local;
                Cam.transform.rotation = aim * Quaternion.Euler(0f, 0f, -Lean * 6f);
                return;
            }

            float target = IsAiming ? 1.5f : TppDistance;
            _distance = Mathf.Lerp(_distance, target, 0.16f);

            Vector3 shoulder = new Vector3(TppShoulder * (1f - Mathf.Abs(Lean) * 0.5f) + Lean * 0.35f, 0.12f, 0f);
            Vector3 origin = pivot + aim * shoulder;

            Vector3 back = -(aim * Vector3.forward);
            float allowed = _distance;
            if (Physics.SphereCast(origin, 0.22f, back, out RaycastHit hit, _distance, GameInfo.MaskWorld, QueryTriggerInteraction.Ignore))
            {
                allowed = Mathf.Max(0.35f, hit.distance - 0.06f);
            }

            Vector3 camPos = origin + back * allowed;
            Cam.transform.position = camPos;
            Cam.transform.rotation = aim * Quaternion.Euler(0f, 0f, -Lean * 8f);
        }

        /// <summary>Where a bullet leaves from, in world space, matching the crosshair line.</summary>
        public Vector3 AimOrigin(PlayerMotor motor)
        {
            Vector3 pivot = transform.position + Vector3.up * (motor != null ? motor.EyeHeight : 1.6f);
            if (Cam == null) return pivot;
            return FirstPerson ? Cam.transform.position + Cam.transform.forward * 0.25f : Cam.transform.position + Cam.transform.forward * 0.4f;
        }
    }
}
