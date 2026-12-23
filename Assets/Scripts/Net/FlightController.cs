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

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            Active.Value = false;
            Elapsed.Value = 0f;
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

            const float half = 680f;   // past the map edge on both ends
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
            if (!IsServer || !Active.Value) return;
            Elapsed.Value += Time.deltaTime;
            if (Elapsed.Value >= Duration.Value)
            {
                Active.Value = false;
                Elapsed.Value = Duration.Value;
            }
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
