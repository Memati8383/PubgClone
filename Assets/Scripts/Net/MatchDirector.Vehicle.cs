using Unity.Netcode;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Replicated state for the parked UAZ vehicles. The island dressing is deterministic, so both
    /// ends already have the same shell at the same index; only the one vehicle that is being driven
    /// needs state on the wire. The driver's client simulates its own car and streams position,
    /// yaw and fuel to the server, which is the single source of truth for everyone else.
    /// </summary>
    public partial class MatchDirector
    {
        /// <summary>Index of the vehicle someone is driving, -1 when all are parked.</summary>
        public NetworkVariable<int> VehicleIndex = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>NetId of the current driver, 0 when parked.</summary>
        public NetworkVariable<int> VehicleDriverNetId = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<Vector3> VehiclePos = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> VehicleYaw = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> VehicleFuel = new NetworkVariable<float>(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private void ResetVehicleServer()
        {
            if (!IsServer) return;
            VehicleIndex.Value = -1;
            VehicleDriverNetId.Value = 0;
            VehicleFuel.Value = 100f;
        }

        // ---- Server-side state writers ---------------------------------------------------

        public void SetVehicleEnterServer(int index, int driverNetId)
        {
            if (!IsServer) return;
            VehicleIndex.Value = index;
            VehicleDriverNetId.Value = driverNetId;
        }

        public void SetVehicleExitServer(int index)
        {
            if (!IsServer) return;
            if (VehicleIndex.Value != index) return;
            VehicleIndex.Value = -1;
            VehicleDriverNetId.Value = 0;
        }

        public void SetVehicleStateServer(int index, Vector3 pos, float yaw, float fuel)
        {
            if (!IsServer) return;
            if (VehicleIndex.Value != index) return;
            VehiclePos.Value = pos;
            VehicleYaw.Value = yaw;
            VehicleFuel.Value = fuel;
        }

        // ---- Client -> server requests ---------------------------------------------------

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void VehicleEnterServerRpc(int index, RpcParams rpcParams = default)
        {
            if (!IsServer) return;
            if (VehicleIndex.Value != -1) return;   // someone already sits in a car

            PlayerNet sender = FindPlayerByOwner(rpcParams.Receive.SenderClientId);
            if (sender != null && !sender.IsBot.Value && sender.IsAlive)
            {
                VehicleIndex.Value = index;
                VehicleDriverNetId.Value = sender.NetId;
            }
            else
            {
                // Host driving: the sender is the server, owner id 0 -> find the local human.
                PlayerNet local = LocalPlayer;
                if (local != null && local.IsAlive)
                {
                    VehicleIndex.Value = index;
                    VehicleDriverNetId.Value = local.NetId;
                }
            }
        }

        /// <summary>Only the client that owns the current driver body may move or exit the car.</summary>
        private bool IsVehicleDriverSender(int index, RpcParams rpcParams)
        {
            if (VehicleIndex.Value != index) return false;
            PlayerNet driver = Find(VehicleDriverNetId.Value);
            if (driver == null || driver.IsBot.Value) return false;
            return driver.OwnerClientId == rpcParams.Receive.SenderClientId;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void VehicleExitServerRpc(int index, RpcParams rpcParams = default)
        {
            if (!IsServer) return;
            if (!IsVehicleDriverSender(index, rpcParams)) return;
            VehicleIndex.Value = -1;
            VehicleDriverNetId.Value = 0;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void VehicleStateServerRpc(int index, Vector3 pos, float yaw, float fuel, RpcParams rpcParams = default)
        {
            if (!IsServer) return;
            if (!IsVehicleDriverSender(index, rpcParams)) return;
            VehiclePos.Value = pos;
            VehicleYaw.Value = yaw;
            VehicleFuel.Value = Mathf.Clamp(fuel, 0f, 100f);
        }
    }
}
