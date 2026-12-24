using UnityEngine;
using UnityEngine.InputSystem;

namespace PubgClone
{
    /// <summary>
    /// One input surface for every device. Mobile HUD widgets write the virtual sticks and
    /// buttons straight into here; keyboard, mouse and gamepad are polled in the same place.
    /// The player never touches a device API directly.
    /// </summary>
    public static class InputHub
    {
        public static Vector2 Move;          // x = strafe, y = forward. Magnitude clamped to 1.
        public static Vector2 Look;          // degrees this frame, already scaled by sensitivity.

        public static bool FireHeld;
        public static bool AdsHeld;
        public static bool SprintHeld;
        public static bool CrouchHeld;
        public static bool LeanLeftHeld;
        public static bool LeanRightHeld;

        public static bool FirePressed;
        private static bool _interactUsed;

        /// <summary>
        /// One interact press, one consumer. Airdrop, revive, vehicle and loot all ask; the first
        /// caller in the frame wins and the rest get false, so standing next to a crate and a car
        /// does not open both.
        /// </summary>
        public static bool ConsumeInteract()
        {
            if (_interactUsed || !InteractPressed) return false;
            _interactUsed = true;
            return true;
        }

        public static bool JumpPressed;
        public static bool ReloadPressed;
        public static bool InteractPressed;
        public static bool SwitchViewPressed;
        public static bool HealPressed;
        public static bool DropPressed;
        public static bool PronePressed;
        public static bool GrenadePressed;

        private const string SensKey = "pubg.sens";
        private const string GyroKey = "pubg.gyro";
        private const float DefaultSensitivity = 1.0f;
        private const float MinSensitivity = 0.2f;
        private const float MaxSensitivity = 3.0f;

        public static float Sensitivity = DefaultSensitivity;
        public static bool GyroEnabled;

        static InputHub()
        {
            Load();
        }

        /// <summary>Restores saved sensitivity and gyro flag. Idempotent; safe to call again.</summary>
        public static void Load()
        {
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensKey, DefaultSensitivity), MinSensitivity, MaxSensitivity);
            GyroEnabled = PlayerPrefs.GetInt(GyroKey, 0) != 0;
        }

        /// <summary>Persists sensitivity and gyro flag to PlayerPrefs.</summary>
        public static void Save()
        {
            PlayerPrefs.SetFloat(SensKey, Sensitivity);
            PlayerPrefs.SetInt(GyroKey, GyroEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        // Virtual stick and button state written by the HUD; cleared every poll.
        private static Vector2 _stick;
        private static Vector2 _lookDelta;
        // 0 Fire, 1 Ads, 2 Sprint, 3 Crouch, 4 Jump, 5 Reload, 6 Interact, 7 SwitchView,
        // 8 Prone (tap), 9 LeanLeft, 10 LeanRight, 11 Grenade (tap)
        private const int ActionCount = 12;
        private static readonly bool[] _held = new bool[ActionCount];
        private static readonly bool[] _pressed = new bool[ActionCount];

        public static void SetStick(Vector2 value) => _stick = value;

        /// <summary>Touch look-pad delta in pixels; scaled by Sensitivity at poll time.</summary>
        public static void AddLook(Vector2 delta) => _lookDelta += delta * (0.12f * Sensitivity);

        public static void SetHeld(int action, bool down) => _held[action] = down;
        public static void Press(int action) => _pressed[action] = true;

        private static bool _healQueued;
        /// <summary>Queue a heal for the next Poll (survives the poll reset).</summary>
        public static void RequestHeal() => _healQueued = true;

        public static void Reset()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            FireHeld = AdsHeld = SprintHeld = CrouchHeld = LeanLeftHeld = LeanRightHeld = false;
            FirePressed = JumpPressed = ReloadPressed = InteractPressed = SwitchViewPressed = HealPressed = DropPressed = PronePressed = GrenadePressed = false;
            _stick = Vector2.zero;
            for (int i = 0; i < _held.Length; i++) { _held[i] = false; _pressed[i] = false; }
        }

        /// <summary>Call once per frame before the player ticks.</summary>
        public static void Poll()
        {
            Vector2 move = _stick;
            Vector2 look = Vector2.zero;

            bool fireHeld = _held[0], adsHeld = _held[1], sprintHeld = _held[2], crouchHeld = _held[3];
            bool mobileFire = _pressed[0];
            bool jumpPressed = _pressed[4], reloadPressed = _pressed[5], interactPressed = _pressed[6];
            bool viewPressed = _pressed[7], pronePressed = _pressed[8], grenadePressed = _pressed[11];
            bool leanLeft = _held[9], leanRight = _held[10];
            bool firePressed = false, healPressed = _healQueued, dropPressed = false;
            _healQueued = false;

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                if (x != 0f || y != 0f) move = new Vector2(x, y);
                if (kb.spaceKey.wasPressedThisFrame) jumpPressed = true;
                if (kb.rKey.wasPressedThisFrame) reloadPressed = true;
                if (kb.fKey.wasPressedThisFrame) interactPressed = true;
                if (kb.vKey.wasPressedThisFrame) viewPressed = true;
                if (kb.hKey.wasPressedThisFrame) healPressed = true;
                if (kb.gKey.wasPressedThisFrame) dropPressed = true;
                sprintHeld |= kb.leftShiftKey.isPressed;
                crouchHeld |= kb.cKey.isPressed;
                if (kb.zKey.wasPressedThisFrame) pronePressed = true;
                if (kb.digit4Key.wasPressedThisFrame) grenadePressed = true;
                leanLeft |= kb.qKey.isPressed;
                leanRight |= kb.eKey.isPressed;
            }

            if (mouse != null)
            {
                if (mouse.leftButton.isPressed) fireHeld = true;
                if (mouse.leftButton.wasPressedThisFrame) firePressed = true;
                if (mouse.rightButton.isPressed) adsHeld = true;
                Vector2 delta = mouse.delta.ReadValue();
                look += delta * (0.12f * Sensitivity);
            }

            // Touch look arrives through the HUD look-pad, which adds into AddLook().
            look += _lookDelta;
            _lookDelta = Vector2.zero;

            Move = Vector2.ClampMagnitude(move, 1f);
            Look = look;

            FireHeld = fireHeld;
            AdsHeld = adsHeld;
            SprintHeld = sprintHeld;
            CrouchHeld = crouchHeld;
            LeanLeftHeld = leanLeft;
            LeanRightHeld = leanRight;

            FirePressed = firePressed || mobileFire;
            JumpPressed = jumpPressed;
            ReloadPressed = reloadPressed;
            InteractPressed = interactPressed;
            _interactUsed = false;
            SwitchViewPressed = viewPressed;
            HealPressed = healPressed;
            DropPressed = dropPressed;
            PronePressed = pronePressed;
            GrenadePressed = grenadePressed;

            for (int i = 0; i < _pressed.Length; i++) _pressed[i] = false;
        }

    }
}
