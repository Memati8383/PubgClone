using Unity.Netcode;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// The drop plane. The server picks a line across the island and advances the clock; every
    /// client derives the same plane position from (Start, End, Elapsed), so nobody sends
    /// per-frame transform data for it.
    /// </summary>
    public class FlightController : NetworkBehaviour
    {
        public static FlightController Instance { get; private set; }

        public const float PlaneSpeed = 80f;          // m/s
        public const float PlaneAltitude = 190f;

        public NetworkVariable<bool> Active = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<Vector3> Start = new NetworkVariable<Vector3>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<Vector3> End = new NetworkVariable<Vector3>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> Elapsed = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> Duration = new NetworkVariable<float>(15f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private void Awake() => Instance = this;

        private Transform _planeRoot;
        private PlaneVisual _visual;

        public override void OnNetworkSpawn()
        {
            _planeRoot = new GameObject("PlaneRoot").transform;
            _visual = PlaneVisual.Create(_planeRoot);
            _planeRoot.gameObject.SetActive(false);

            if (!IsServer) return;
            Active.Value = false;
            Elapsed.Value = 0f;
        }

        public override void OnDestroy()
        {
            if (_planeRoot != null) Destroy(_planeRoot.gameObject);
        }

        private void UpdateVisual()
        {
            if (_planeRoot == null) return;
            bool show = Active.Value;
            if (_planeRoot.gameObject.activeSelf != show) _planeRoot.gameObject.SetActive(show);
            if (!show) return;

            Vector3 dir = End.Value - Start.Value;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            _planeRoot.position = CurrentPosition;
            _planeRoot.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        /// <summary>Where the k-th rider sits: trailing behind the tail, so the plane stays in view.</summary>
        public Vector3 RiderPosition(int index)
        {
            Vector3 forward = End.Value - Start.Value;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            float back = 24f + (index % 4) * 1.6f;
            float side = ((index % 7) - 3) * 1.1f;
            float up = 8.0f + (index % 3) * 0.9f;   // above the fuselage so the plane reads from above
            return CurrentPosition - forward * back + right * side + Vector3.up * up;
        }

        public void BeginServer(int seed)
        {
            if (!IsServer) return;

            var rng = new System.Random(seed * 31 + 7);
            float angle = (float)(rng.NextDouble() * Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);

            float lateral = ((float)rng.NextDouble() - 0.5f) * 320f;
            Vector3 center = side * lateral;

            float half = GameInfo.MapSizeMeters * 0.5f + 200f;   // a short stretch behind the map on both ends
            Vector3 a = center - dir * half;
            Vector3 b = center + dir * half;
            a.y = PlaneAltitude;
            b.y = PlaneAltitude;

            Start.Value = a;
            End.Value = b;
            Duration.Value = Vector3.Distance(a, b) / PlaneSpeed;
            Elapsed.Value = 0f;
            Active.Value = true;
        }

        private void Update()
        {
            if (IsServer && Active.Value)
            {
                Elapsed.Value += Time.deltaTime;
                if (Elapsed.Value >= Duration.Value)
                {
                    Active.Value = false;
                    Elapsed.Value = Duration.Value;
                }
            }
            UpdateVisual();
        }

        public Vector3 PositionAt(float seconds)
        {
            float t = Duration.Value > 0f ? Mathf.Clamp01(seconds / Duration.Value) : 1f;
            return Vector3.Lerp(Start.Value, End.Value, t);
        }

        public Vector3 CurrentPosition => PositionAt(Elapsed.Value);

        public float Progress => Duration.Value > 0f ? Mathf.Clamp01(Elapsed.Value / Duration.Value) : 1f;

        /// <summary>Deterministic seat offset so 20 bodies do not sit on the same pixel.</summary>
        public static Vector3 SeatOffset(int index)
        {
            float a = index * 137.5f * Mathf.Deg2Rad;
            float r = 1.2f + (index % 5) * 0.9f;
            return new Vector3(Mathf.Cos(a) * r, (index % 4) * 0.6f, Mathf.Sin(a) * r);
        }
    }
}
