using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Character animation driver. State names match the Animator states that ArtWiring builds
    /// from the Pro Rifle Pack / Pistol Locomotion Pack; missing states are skipped, so a rig
    /// with fewer clips still runs.
    /// </summary>
    public class LocomotionAnimator : MonoBehaviour
    {
        private Animator _anim;
        private PlayerMotor _motor;
        private PlayerNet _net;
        private string _current;
        private bool _dead;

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
            if (want == _current) return;
            _current = want;
            _anim.Play(want, 0, 0f);
        }

        private string Pick()
        {
            if (_net != null && !_net.IsAlive)
            {
                if (_dead) return "death from front";
                _dead = true;
                return "death from front";
            }

            if (_net != null && _net.Deploy.Value != PlayerFlight.ModeGround) return "jump loop";

            if (_motor.IsProne) return _motor.IsMoving ? "walk crouching forward" : "idle crouching";
            if (_motor.IsCrouching) return _motor.IsMoving ? "walk crouching forward" : "idle crouching";
            if (_motor.IsSprinting) return "sprint forward";
            if (_motor.IsMoving) return _motor.IsAds ? "walk forward" : "run forward";
            return _motor.IsAds ? "idle aiming" : "idle";
        }
    }
}
