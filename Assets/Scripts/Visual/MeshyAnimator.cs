using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Meshy soldier driven by the Mixamo pack clips retargeted through the humanoid avatar.
    /// State names match the Animator states ArtWiring builds on MeshyCharacter.controller.
    /// </summary>
    public class MeshyAnimator : MonoBehaviour
    {
        private Animator _anim;
        private PlayerMotor _motor;
        private PlayerNet _net;
        private string _current;
        private bool _dead;
        private float _deadAt;

        private void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            _motor = GetComponentInParent<PlayerMotor>();
            _net = GetComponentInParent<PlayerNet>();
        }

        private void Update()
        {
            if (_anim == null || _motor == null) return;

            if (_net != null && !_net.IsAlive)
            {
                if (!_dead)
                {
                    _dead = true;
                    _deadAt = Time.time;
                    _current = "death from front";
                    _anim.speed = 1f;
                    _anim.Play(_current, 0, 0f);
                }
                else if (_anim.speed > 0f)
                {
                    float len = _anim.GetCurrentAnimatorStateInfo(0).length;
                    if (len > 0.01f && Time.time - _deadAt >= len) _anim.speed = 0f;   // hold the final frame
                }
                return;
            }
            _dead = false;

            string want = Pick();
            if (want == _current)
            {
                // Clips ship with wrapMode Default (hold last frame). Restart the loop by hand
                // so a long idle/walk never freezes on its final pose.
                var si = _anim.GetCurrentAnimatorStateInfo(0);
                if (si.normalizedTime >= 1f && !_anim.IsInTransition(0))
                    _anim.Play(_current, 0, 0f);
                return;
            }
            _current = want;
            _anim.speed = 1f;
            _anim.Play(want, 0, 0f);
        }

        private string Pick()
        {
            // Havada yer adimi klipi oynamaz: ziplama dongusu.
            if (_net != null && _net.Deploy.Value != PlayerFlight.ModeGround) return "jump loop";

            bool armed = _net != null && _net.Inventory != null && _net.Inventory.ActiveWeaponId != ItemIds.None;
            if (!armed)
            {
                // Empty hands: relaxed idle/walk/run set from the Breathing Idle / Walking / Running clips.
                if (_motor.IsSprinting && _motor.IsMoving) return "unarmed running";
                if (_motor.IsMoving) return _motor.IsCrouching || _motor.IsProne ? "unarmed walking" : "unarmed walking";
                if (_motor.IsCrouching || _motor.IsProne) return "idle crouching";
                return "unarmed breathing idle";
            }

            if (_motor.IsProne) return _motor.IsMoving ? "walk crouching forward" : "idle crouching";
            if (_motor.IsCrouching) return _motor.IsMoving ? "walk crouching forward" : "idle crouching";
            if (_motor.IsSprinting) return "sprint forward";
            if (_motor.IsMoving) return _motor.IsAds ? "walk forward" : "run forward";
            return _motor.IsAds ? "idle aiming" : "idle";
        }
    }
}
