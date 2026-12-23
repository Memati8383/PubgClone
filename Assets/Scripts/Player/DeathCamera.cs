using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Local-player death camera: once the local body dies on the ground, Camera.main is moved
    /// 4 m behind the last attacker and aimed at them. No attacker -> look at the zone centre.
    /// </summary>
    public class DeathCamera : MonoBehaviour
    {
        private const float KillerBackDistance = 4f;
        private const float KillerCamHeight = 2.1f;
        private const float KillerFocusHeight = 1.35f;
        private const float FallbackHeight = 7f;
        private const float FallbackBack = 4f;

        private PlayerNet _net;
        private PlayerCamera _cam;
        private PlayerNet _killer;
        private bool _wasAlive = true;
        private bool _active;

        private void Awake()
        {
            _net = GetComponent<PlayerNet>();
            _cam = GetComponent<PlayerCamera>();
        }

        private void LateUpdate()
        {
            if (_net == null || _net.IsBot.Value || !_net.IsOwner) return;

            if (_net.IsAlive)
            {
                _wasAlive = true;
                _active = false;
                _killer = null;
                return;
            }

            if (_net.Deploy.Value != PlayerFlight.ModeGround) return;

            if (_wasAlive)
            {
                _wasAlive = false;
                _active = true;
                _killer = ResolveKiller();
            }
            if (!_active) return;

            Camera cam = Camera.main;
            if (cam == null && _cam != null) cam = _cam.Cam;
            if (cam == null) return;

            if (_killer != null && _killer != _net)
            {
                Transform kt = _killer.transform;
                Vector3 forward = kt.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
                forward.Normalize();

                Vector3 focus = kt.position + Vector3.up * KillerFocusHeight;
                Vector3 pos = kt.position - forward * KillerBackDistance + Vector3.up * KillerCamHeight;
                float ground = IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(pos.x, pos.z) : 0f;
                if (pos.y < ground + 0.6f) pos.y = ground + 0.6f;

                Vector3 look = focus - pos;
                if (look.sqrMagnitude < 0.0001f) look = Vector3.forward;
                cam.transform.position = pos;
                cam.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                return;
            }

            ZoneController zone = ZoneController.Instance;
            Vector3 center = zone != null ? zone.Center.Value : Vector3.zero;
            Vector3 anchor = transform.position + Vector3.up * FallbackHeight;
            Vector3 toCenter = center - anchor;
            toCenter.y = 0f;
            if (toCenter.sqrMagnitude < 0.0001f) toCenter = Vector3.forward;

            Vector3 camPos = anchor - toCenter.normalized * FallbackBack;
            Vector3 target = center + Vector3.up * 1.5f;
            Vector3 dir = target - camPos;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        private PlayerNet ResolveKiller()
        {
            MatchDirector director = MatchDirector.Instance;
            if (director == null) return null;
            int attackerId = _net.LastAttacker.Value;
            PlayerNet attacker = director.Find(attackerId);
            if (attacker == null || attacker == _net) return null;
            return attacker;
        }
    }
}
