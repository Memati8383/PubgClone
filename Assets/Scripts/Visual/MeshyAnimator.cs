using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Meshy soldier driven by the blend-tree controller (CharacterCh15Blend). Every frame it
    /// writes the locomotion parameters; the Animator blends idle / walk / run / sprint by speed
    /// and direction, and switches stance, jump and death states through its own transitions.
    /// </summary>
    public class MeshyAnimator : MonoBehaviour
    {
        private Animator _anim;
        private PlayerMotor _motor;
        private PlayerNet _net;
        private CharacterController _cc;
        private bool _blendParams;

        private void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            _motor = GetComponentInParent<PlayerMotor>();
            _net = GetComponentInParent<PlayerNet>();
            _cc = GetComponentInParent<CharacterController>();

            // Older controller assets have no parameters; stay quiet instead of logging every frame.
            if (_anim != null && _anim.parameters != null)
            {
                for (int i = 0; i < _anim.parameters.Length; i++)
                {
                    if (_anim.parameters[i].name == "MoveZ") { _blendParams = true; break; }
                }
            }
        }

        private void Update()
        {
            if (_anim == null || _motor == null || !_blendParams) return;

            bool dead = _net != null && !_net.IsAlive;
            bool airborne = _net != null && _net.Deploy.Value != PlayerFlight.ModeGround;
            bool armed = _net != null && _net.Inventory != null && _net.Inventory.ActiveWeaponId != ItemIds.None;
            bool crouching = _motor.IsCrouching || _motor.IsProne;

            // Local velocity in the body frame: forward = +Z, right = +X. Normalising by walk
            // speed makes 1.0 the run ring and 1.6 the sprint ring of the 2D blend tree.
            Vector3 velocity = _cc != null ? _cc.velocity : Vector3.zero;
            Vector3 local = transform.InverseTransformDirection(velocity);
            local.y = 0f;

            float speed = Mathf.Clamp01(local.magnitude / PlayerMotor.WalkSpeed);
            float moveX = Mathf.Clamp(local.x / PlayerMotor.WalkSpeed, -1.8f, 1.8f);
            float moveZ = Mathf.Clamp(local.z / PlayerMotor.WalkSpeed, -1.8f, 1.8f);
            if (speed < 0.04f) { moveX = 0f; moveZ = 0f; speed = 0f; }

            _anim.SetFloat("MoveX", moveX);
            _anim.SetFloat("MoveZ", moveZ);
            _anim.SetFloat("Speed", speed);
            _anim.SetBool("Armed", armed);
            _anim.SetBool("Crouching", crouching);
            _anim.SetBool("Airborne", airborne);
            _anim.SetBool("Dead", dead);
        }
    }
}
