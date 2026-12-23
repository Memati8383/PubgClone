using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Drives the imported soldier clips from the motor state. No blend tree: the clips are
    /// discrete (idle/walk/run/crouch/prone), so a direct Play() switch is honest and cheap.
    /// </summary>
    public class SoldierAnimator : MonoBehaviour
    {
        private Animator _anim;
        private PlayerMotor _motor;
        private PlayerNet _net;
        private string _current;
        private float _lastPlayTime;

        private void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            _motor = GetComponentInParent<PlayerMotor>();
            _net = GetComponentInParent<PlayerNet>();
        }

        private void Update()
        {
            if (_anim == null || _motor == null) return;

            string want = Pick();
            if (want == _current && Time.time - _lastPlayTime < 0.5f) return;
            if (want == _current) return;

            _current = want;
            _lastPlayTime = Time.time;
            _anim.Play(want, 0, 0f);
        }

        private string Pick()
        {
            if (_net != null && !_net.IsAlive) return "simple death";

            // Havadayken yer adimi klipi oynamaz: serbest dusus ve parasut kendi klibi.
            if (_net != null && _net.Deploy.Value != PlayerFlight.ModeGround)
                return _net.Deploy.Value == PlayerFlight.ModeFreefall ? "jump" : "jump";
            if (_motor.IsProne) return _motor.IsMoving ? "pron walk" : "pron idle";
            if (_motor.IsCrouching) return _motor.IsMoving ? "walk crouch" : "crouch idle";
            if (_motor.IsSprinting) return "run";
            if (_motor.IsMoving) return "simple walk";
            return "idle simple";
        }
    }
}
