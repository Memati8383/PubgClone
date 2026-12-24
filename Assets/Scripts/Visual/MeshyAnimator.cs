using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Meshy soldier driven by CharacterCh15Blend. Locomotion and aim states are blend trees
    /// (weapon type selects armed/aim/crouch/pistol/unarmed), jump is a trigger chain
    /// (JumpStart -> Jump up -> Jump loop, Land -> Jump down), turns and death variants fire
    /// from the body yaw and the hit direction.
    /// </summary>
    public class MeshyAnimator : MonoBehaviour
    {
        private Animator _anim;
        private PlayerMotor _motor;
        private PlayerNet _net;
        private CharacterController _cc;
        private bool _blendParams;

        private bool _airInit;
        private bool _wasAirborne;
        private bool _yawInit;
        private float _lastYaw;
        private float _turnCooldown;
        private bool _dead;
        private int _deathType;
        private Transform _spine;
        private WeaponController _weapon;
        private float _aimWeight;
        private float _nextFootstepAt;
        private bool _wasProne;
        private bool _proneInit;
        private float _lastHealth = PlayerNet.MaxHealth;
        private float _hitCooldown;

        private void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
            _motor = GetComponentInParent<PlayerMotor>();
            _net = GetComponentInParent<PlayerNet>();
            _cc = GetComponentInParent<CharacterController>();
            _weapon = GetComponentInParent<WeaponController>();
            if (_anim != null) _spine = _anim.GetBoneTransform(HumanBodyBones.Spine);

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
            ushort weaponId = _net != null && _net.Inventory != null ? _net.Inventory.ActiveWeaponId : ItemIds.None;
            int weaponType = weaponId == ItemIds.None ? 0 : (weaponId == ItemIds.Pistol92 ? 2 : 1);
            bool prone = _motor.IsProne;
            bool crouching = _motor.IsCrouching && !prone;
            bool aiming = _motor.IsAds && !prone;

            Vector3 velocity = _cc != null ? _cc.velocity : Vector3.zero;
            Vector3 local = transform.InverseTransformDirection(velocity);
            local.y = 0f;

            float speed = Mathf.Clamp01(local.magnitude / PlayerMotor.WalkSpeed);
            float moveX = Mathf.Clamp(local.x / PlayerMotor.WalkSpeed, -1.8f, 1.8f);
            float moveZ = Mathf.Clamp(local.z / PlayerMotor.WalkSpeed, -1.8f, 1.8f);
            if (speed < 0.04f) { moveX = 0f; moveZ = 0f; speed = 0f; }

            // ---- Death: pick the variant once on the alive -> dead edge ---------------------
            if (dead && !_dead)
            {
                _dead = true;
                _deathType = PickDeathType(crouching, prone);
            }
            else if (!dead)
            {
                _dead = false;
            }
            _anim.SetInteger("DeathType", _deathType);

            // ---- Prone enter/leave triggers ------------------------------------------------
            if (!_proneInit) { _proneInit = true; _wasProne = prone; }
            if (prone && !_wasProne) _anim.SetTrigger("GoProne");
            else if (!prone && _wasProne) _anim.SetTrigger("LeaveProne");
            _wasProne = prone;

            // ---- Hit reactions: health drop with a real attacker ---------------------------
            float hp = _net != null ? _net.Health.Value : PlayerNet.MaxHealth;
            if (_net != null && _net.IsAlive && _net.LastAttacker.Value > 0 && hp < _lastHealth - 0.5f && Time.time >= _hitCooldown)
            {
                float drop = _lastHealth - hp;
                _hitCooldown = Time.time + 0.45f;
                if (prone) _anim.SetTrigger("HitProne");
                else if (speed > 0.5f) _anim.SetTrigger("HitWalking");
                else if (drop >= 15f) _anim.SetTrigger("HitHeavy");
                else if (drop >= 6f) _anim.SetTrigger("HitMedium");
                else _anim.SetTrigger("HitShort");
            }
            _lastHealth = hp;

            _anim.SetBool("Prone", prone);
            _anim.SetBool("Reloading", _weapon != null && _weapon.IsReloading);
            _anim.SetBool("Firing", _weapon != null && _weapon.IsFiring);

            // ---- Jump triggers: ground -> air starts the jump-up, air -> ground lands ------
            if (!_airInit)
            {
                _airInit = true;
                _wasAirborne = airborne;
            }
            if (airborne && !_wasAirborne) _anim.SetTrigger("JumpStart");
            else if (!airborne && _wasAirborne) _anim.SetTrigger("Land");
            _wasAirborne = airborne;

            // Turn clips stay in the graph behind the TurnLeft/TurnRight triggers; the body
            // yaw here snaps to the camera so an automatic trigger only fought the locomotion
            // blend. Callers can fire SetTrigger("TurnLeft"/"TurnRight") when a turn state is wanted.

            _anim.SetFloat("MoveX", moveX);
            _anim.SetFloat("MoveZ", moveZ);
            _anim.SetFloat("Speed", speed);
            _anim.SetInteger("WeaponType", weaponType);
            _anim.SetBool("Crouching", crouching);
            _anim.SetBool("Aiming", aiming);
            _anim.SetBool("Dead", dead);
        }

        /// <summary>
        /// Aim offset: after the Animator evaluates the pose, the spine leans by camera pitch.
        /// Only the local owner aims; remote bodies stay on the animation pose.
        /// </summary>
        private void LateUpdate()
        {
            if (_anim == null || _spine == null) return;

            float targetWeight = 0f;
            float angle = 0f;
            if (_net != null && _net.IsAlive && _net.Cam != null && _net.IsOwner && !_net.IsBot.Value)
            {
                angle = Mathf.Clamp(_net.Cam.Pitch * 0.55f, -28f, 28f);
                targetWeight = _motor != null && _motor.IsAds ? 1f : 0.35f;
                if (_net.Deploy.Value != PlayerFlight.ModeGround) targetWeight = 0f;
            }

            _aimWeight = Mathf.MoveTowards(_aimWeight, targetWeight, Time.deltaTime * 6f);
            if (_aimWeight > 0.001f && Mathf.Abs(angle) > 0.01f)
            {
                _spine.localRotation = _spine.localRotation * Quaternion.Euler(angle * _aimWeight, 0f, 0f);
            }
        }

        /// <summary>Two-hand weapon hold: left hand IK snaps to the foregrip of the held weapon.</summary>
        private void OnAnimatorIK(int layerIndex)
        {
            if (_anim == null || _net == null) return;

            Transform weapon = _net.Weapon != null ? _net.Weapon.VisualTransform : null;
            bool firstPerson = _net.IsOwner && !_net.IsBot.Value && _net.Cam != null && _net.Cam.FirstPerson;
            bool ok = weapon != null && _net.IsAlive && _net.Deploy.Value == PlayerFlight.ModeGround && !firstPerson;

            if (!ok)
            {
                _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                _anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                _anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
                return;
            }

            Vector3 target = weapon.TransformPoint(new Vector3(0f, -0.03f, 0.17f));
            _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
            _anim.SetIKPosition(AvatarIKGoal.LeftHand, target);
            _anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);

            Vector3 elbow = _net.transform.position - _net.transform.right * 0.35f
                          + Vector3.up * 1.25f + _net.transform.forward * 0.15f;
            _anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0.6f);
            _anim.SetIKHintPosition(AvatarIKHint.LeftElbow, elbow);
        }

        /// <summary>Called by PlayerNet on every peer when the grenade leaves the hand.</summary>
        public void TriggerThrow()
        {
            if (_anim != null && _blendParams) _anim.SetTrigger("ThrowGrenade");
        }

        /// <summary>Animation event target on every walk/run/sprint/crouch/pistol clip.</summary>
        public void OnFootstepEvent()
        {
            if (_motor == null || _net == null || !_net.IsAlive) return;
            if (_net.Deploy.Value != PlayerFlight.ModeGround) return;
            if (Time.time < _nextFootstepAt) return;
            _nextFootstepAt = Time.time + 0.18f;
            _motor.EmitFootstep();
        }

        /// <summary>0 front, 1 right, 2 back, 3 crouching; 4/5 headshot states exist in the graph.</summary>
        private int PickDeathType(bool crouching, bool prone)
        {
            if (prone) return 6;
            if (crouching) return 3;
            int attackerId = _net != null ? _net.LastAttacker.Value : -1;
            var director = MatchDirector.Instance;
            var attacker = director != null ? director.Find(attackerId) : null;
            if (attacker == null || attacker == _net) return 0;

            Vector3 local = transform.InverseTransformDirection(attacker.transform.position - transform.position);
            local.y = 0f;
            if (local.sqrMagnitude < 0.0001f) return 0;

            if (local.z > Mathf.Abs(local.x)) return 0;       // attacker in front
            if (local.z < -Mathf.Abs(local.x)) return 2;       // attacker behind
            return 1;                                          // side
        }
    }
}
