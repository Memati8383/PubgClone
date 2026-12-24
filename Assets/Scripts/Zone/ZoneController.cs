using Unity.Netcode;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Five-phase blue zone. The server owns the timeline; every client reads the same radius and
    /// centre off the network variables and renders the wall themselves.
    /// </summary>
    public class ZoneController : NetworkBehaviour
    {
        public static ZoneController Instance { get; private set; }

        public const float StartRadius = 312f;
        public static readonly float[] PhaseRadii = { 180f, 90f, 42f, 19f, 5f };
        public static readonly float[] PhaseWait = { 45f, 40f, 35f, 30f, 25f };
        public static readonly float[] PhaseShrink = { 45f, 40f, 35f, 30f, 25f };
        public static readonly float[] PhaseDamage = { 0.6f, 1.4f, 3f, 6f, 10f };

        public NetworkVariable<Vector3> Center = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> Radius = new NetworkVariable<float>(StartRadius, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Phase = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> PhaseTimeLeft = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> Shrinking = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 _fromCenter;
        private float _fromRadius;
        private Vector3 _toCenter;
        private float _toRadius;
        private float _damageTimer;

        // The countdown lives on the server and is published at 4 Hz; writing a NetworkVariable
        // every frame put a timer float on the wire sixty times a second for no reader.
        private const float TimePushInterval = 0.25f;
        private float _phaseLeft;
        private float _publishedLeft;

        private void Awake() => Instance = this;

        public override void OnNetworkSpawn()
        {
            if (IsServer) InitServer();
        }

        private void InitServer()
        {
            ResetForMatchServer();
        }

        /// <summary>Wipes the previous match's zone and arms the pre-phase countdown.</summary>
        public void ResetForMatchServer()
        {
            if (!IsServer) return;
            Center.Value = Vector3.zero;
            Radius.Value = StartRadius;
            Phase.Value = -1;
            Shrinking.Value = false;
            _phaseLeft = 30f;
            PublishTime(force: true);
            _damageTimer = 0f;
        }

        /// <summary>Test hook: jumps the phase countdown to the given value on the server.</summary>
        public void ForcePhaseTimeServer(float seconds)
        {
            if (!IsServer) return;
            _phaseLeft = Mathf.Max(0f, seconds);
            PublishTime(force: true);
        }

        private void PublishTime(bool force = false)
        {
            if (!force && Mathf.Abs(_phaseLeft - _publishedLeft) < TimePushInterval) return;
            _publishedLeft = _phaseLeft;
            PhaseTimeLeft.Value = _phaseLeft;
        }

        private void Update()
        {
            if (!IsServer) return;
            // The countdown does not run during the lobby: boots on the ground before the blue wall moves.
            var director = MatchDirector.Instance;
            if (director != null && director.LobbyPhase.Value) return;

            _phaseLeft -= Time.deltaTime;

            if (Shrinking.Value)
            {
                float total = PhaseShrink[Mathf.Max(0, Phase.Value)];
                float t = total > 0f ? 1f - Mathf.Clamp01(_phaseLeft / total) : 1f;
                Radius.Value = Mathf.Lerp(_fromRadius, _toRadius, t);
                Center.Value = Vector3.Lerp(_fromCenter, _toCenter, t);
                if (_phaseLeft <= 0f)
                {
                    Shrinking.Value = false;
                    Radius.Value = _toRadius;
                    Center.Value = _toCenter;
                    _phaseLeft = PhaseWait[Mathf.Min(Phase.Value, PhaseWait.Length - 1)];
                }
            }
            else if (_phaseLeft <= 0f)
            {
                int next = Phase.Value + 1;
                if (next >= GameInfo.ZonePhaseCount)
                {
                    // Final circle: no more shrinking, but the zone keeps hurting. The old early
                    // return here skipped TickZoneDamage forever and froze the last 5 m ring.
                    _phaseLeft = 0f;
                }
                else
                {
                    StartShrink(next);
                }
            }
            else if (_phaseLeft < 0f)
            {
                _phaseLeft = 0f;
            }

            PublishTime();
            TickZoneDamage();
        }

        private void StartShrink(int next)
        {
            Phase.Value = next;
            _fromRadius = Radius.Value;
            _fromCenter = Center.Value;
            _toRadius = PhaseRadii[Mathf.Min(next, PhaseRadii.Length - 1)];

            // Next centre sits inside the current circle, biased away from the current centre so
            // matches keep moving instead of circling the same compound.
            float maxOffset = Mathf.Max(0f, _fromRadius - _toRadius) * 0.75f;
            Vector2 rnd = Random.insideUnitCircle * maxOffset;
            _toCenter = _fromCenter + new Vector3(rnd.x, 0f, rnd.y);
            _toCenter.y = 0f;

            Shrinking.Value = true;
            _phaseLeft = PhaseShrink[Mathf.Min(next, PhaseShrink.Length - 1)];
            PublishTime(force: true);
        }

        private void TickZoneDamage()
        {
            _damageTimer -= Time.deltaTime;
            if (_damageTimer > 0f) return;
            _damageTimer = 1f;

            int phase = Phase.Value;
            if (phase < 0) return;
            float dps = PhaseDamage[Mathf.Min(phase, PhaseDamage.Length - 1)];

            var spawns = MatchDirector.Instance != null ? MatchDirector.Instance.Players : null;
            if (spawns == null) return;

            for (int i = 0; i < spawns.Count; i++)
            {
                var p = spawns[i];
                if (p == null || !p.IsAlive) continue;
                float dist = Vector3.Distance(new Vector3(p.transform.position.x, 0f, p.transform.position.z),
                    new Vector3(Center.Value.x, 0f, Center.Value.z));
                if (dist > Radius.Value)
                {
                    p.ApplyDamageServer(new DamageInfo(dps, -1, HitZone.Torso, p.transform.position, Vector3.zero));
                }
            }
        }

        public bool IsOutside(Vector3 worldPos, float padding = 0f)
        {
            Vector3 flat = new Vector3(worldPos.x, 0f, worldPos.z);
            Vector3 c = new Vector3(Center.Value.x, 0f, Center.Value.z);
            return Vector3.Distance(flat, c) > Mathf.Max(1f, Radius.Value - padding);
        }

        /// <summary>Closest point inside the circle, used by bots to route back in.</summary>
        public Vector3 PullInside(Vector3 worldPos, float padding)
        {
            Vector3 c = new Vector3(Center.Value.x, 0f, Center.Value.z);
            Vector3 flat = new Vector3(worldPos.x, 0f, worldPos.z);
            Vector3 dir = flat - c;
            float allowed = Mathf.Max(1f, Radius.Value - padding);
            if (dir.magnitude <= allowed) return worldPos;
            Vector3 clamped = c + dir.normalized * allowed * 0.8f;
            return new Vector3(clamped.x, worldPos.y, clamped.z);
        }
    }
}
