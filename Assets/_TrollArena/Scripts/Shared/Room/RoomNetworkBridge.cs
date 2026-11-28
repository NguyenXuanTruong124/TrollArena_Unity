using System;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Shared.Room
{
    public class RoomNetworkBridge : NetworkBehaviour
    {
        public event Action<RoomStateSnapshot> OnRoomStateChanged;
        public static event Action<RoomNetworkBridge> BridgeSpawned;
        public static event Action<RoomNetworkBridge> BridgeDespawned;
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        public void RoomStateUpdatedRpc(
            RoomStateSnapshot stateSnapshot,
            RpcParams rpcParams = default)
        {
            Debug.Log(
                $"RoomID={stateSnapshot.RoomId} " +
                $"HostClientId={stateSnapshot.HostClientId} "
            );
            foreach (RoomPlayerSnapshot roomPlayerSnapshot in stateSnapshot.Players)
            {
                Debug.Log(
                $"RoomID={stateSnapshot.RoomId} " +
                $"GameMode={stateSnapshot.GameMode}" +
                $"HostClientId={stateSnapshot.HostClientId} " +
                $"ClientId={roomPlayerSnapshot.ClientId} " +
                $"PlayerId={roomPlayerSnapshot.PlayerId} " +
                $"IsReady={roomPlayerSnapshot.IsReady} " +
                $"MatchStartTime={stateSnapshot.MatchStartTime} " +
                $"MatchEndTime={stateSnapshot.MatchEndTime}"
            );
            }
            OnRoomStateChanged?.Invoke(stateSnapshot);
        }
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!IsClient) return;
            BridgeSpawned?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            if (!IsClient) return;
            BridgeDespawned?.Invoke(this);
        }
    }
}
