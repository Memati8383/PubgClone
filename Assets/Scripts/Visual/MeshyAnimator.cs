using UnityEngine;

namespace PubgClone
{
    /// <summary>Meshy character: only walk and run cycles exist on its rig, so the rest of the states are held poses.</summary>
    public class MeshyAnimator : MonoBehaviour
    {
        private Animator _anim;
        private PlayerMotor _motor;
        private PlayerNet _net;
        private string _current;
        private Quaternion _baseRot;

        private void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            _motor = GetComponentInParent<PlayerMotor>();
            _net = GetComponentInParent<PlayerNet>();
            _baseRot = transform.localRotation;
        }

        private void Update()
        {
            if (_anim == null || _motor == null) return;

            byte deploy = _net != null ? _net.Deploy.Value : PlayerFlight.ModeGround;
            bool alive = _net == null || _net.IsAlive;

            if (!alive)
            {
                _anim.speed = 0f;
                transform.localRotation = _baseRot * Quaternion.Euler(-84f, 0f, 0f);
                return;
            }
            transform.localRotation = _baseRot;

            if (deploy != PlayerFlight.ModeGround)
            {
                // Havada yurume/koşma oynamaz: animasyonu durdur, son pozu tut.
                _anim.speed = 0f;
                return;
            }

            if (!_motor.IsMoving)
            {
                // Idle klipi yok: yurume klibini notr karede dondur (A-pose gorunmesin).
                if (_current != "idle")
                {
                    _current = "idle";
                    _anim.Play("walk", 0, 0f);
                    _anim.Update(0.18f);
                    _anim.speed = 0f;
                }
                return;
            }

            string want = _motor.IsMoving && _motor.IsSprinting ? "run" : "walk";

            _anim.speed = 1f;
            if (want != _current || _current == "idle")
            {
                _current = want;
                _anim.speed = 1f;
                _anim.Play(want, 0, 0f);
            }
        }
    }
}
