using UnityEngine;
using UnityEngine.InputSystem;

namespace TrollArena.Shared.Room
{
    public class RoomClientController : MonoBehaviour
    {
        private TrollArenaInputActions inputActions;

        [SerializeField] private string testRoomId;

        private RoomNetworkBridge networkBridge;

        private RoomStateSnapshot currentRoomState;
        public RoomStateSnapshot CurrentRoomState => currentRoomState;

        private bool isReady = false;

        private NetworkRoomClient networkRoomClient;

        private void Awake()
        {
            Debug.Log("[ROOM CLIENT] Controller Awake.");
            inputActions = new TrollArenaInputActions();
        }

        private void OnEnable()
        {
            inputActions.Player.Enable();

            inputActions.Player.Room.performed += OnCreateRoomPerformed;
            inputActions.Player.JoinRoom.performed += OnJoinRoomPerformed;
            inputActions.Player.LeaveRoom.performed += OnLeaveRoomPerformed;
            inputActions.Player.Ready.performed += OnReadyPerformed;

            RoomNetworkBridge.BridgeSpawned += HandleBridgeSpawned;
            RoomNetworkBridge.BridgeDespawned += HandleBridgeDespawned;
            NetworkRoomClient.RoomLeft += HandleRoomLeft;
            NetworkRoomClient.NetworkRoomSpawned += HandleNetworkRoomSpawned;
            NetworkRoomClient.NetworkRoomDespawned += HandleNetworkRoomDespawned;
        }

        private void OnDisable()
        {
            inputActions.Player.Room.performed -= OnCreateRoomPerformed;
            inputActions.Player.JoinRoom.performed -= OnJoinRoomPerformed;
            inputActions.Player.LeaveRoom.performed -= OnLeaveRoomPerformed;
            inputActions.Player.Ready.performed -= OnReadyPerformed;
            inputActions.Player.Disable();

            RoomNetworkBridge.BridgeSpawned -= HandleBridgeSpawned;
            RoomNetworkBridge.BridgeDespawned -= HandleBridgeDespawned;
            NetworkRoomClient.RoomLeft -= HandleRoomLeft;
            NetworkRoomClient.NetworkRoomSpawned -= HandleNetworkRoomSpawned;
            NetworkRoomClient.NetworkRoomDespawned -= HandleNetworkRoomDespawned;
            if(networkBridge != null)
            {
                networkBridge.OnRoomStateChanged -= HandleRoomStateChanged;
            }
        }

        private void OnCreateRoomPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (networkRoomClient == null)
            {
                Debug.LogWarning(
                "[ROOM] Local NetworkRoomClient not found."
            );
                return;
            }
            if (!networkRoomClient.IsOwner) return;
            Debug.Log(
                    "[ROOM] Sending create room request."
                );
            networkRoomClient.CreateRoomRpc();
        }

        private void OnJoinRoomPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (networkRoomClient == null) 
            {
                Debug.LogWarning(
                    "[ROOM CLIENT] Local NetworkRoomClient not found."
                );
                return;
            }
            if(!networkRoomClient.IsOwner) return;
            Debug.Log(
                $"[ROOM CLIENT] Sending join request. " +
                $"RoomId={testRoomId}"
            );
            networkRoomClient.JoinRoomRpc(testRoomId);
        }

        private void OnLeaveRoomPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (networkRoomClient == null) 
            {
                Debug.LogWarning(
                    "[ROOM CLIENT] Local NetworkRoomClient not found."
                );
                return;
            }
            if(!networkRoomClient.IsOwner) return;
            Debug.Log(
                $"[ROOM CLIENT] Sending leave request. " +
                $"CurrentRoomId={networkRoomClient.CurrentRoomId}"
            );
            networkRoomClient.LeaveRoomRpc();
        }

        private void OnReadyPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (networkRoomClient == null)
            {
                Debug.LogWarning(
                    "[ROOM CLIENT] Local NetworkRoomClient not found."
                );
                return;
            }
            if (!networkRoomClient.IsOwner) return;
            Debug.Log(
                $"[STATE] Sending set ready request. " +
                $"CurrentRoomId={networkRoomClient.CurrentRoomId}"
            );
            isReady = !isReady;
            networkRoomClient.SetPlayerReadyRpc(isReady);
        }

        private void HandleRoomStateChanged(RoomStateSnapshot roomStateSnapshot)
        {
            currentRoomState = roomStateSnapshot;
            Debug.Log(
                $"[ROOM STATE] Result: " +
                $"CurrentRoomId={currentRoomState.RoomId} " +
                $"HostClientId={currentRoomState.HostClientId} " +
                $"NumberOfPlayers={currentRoomState.Players.Length}"
            );
        }

        private void HandleBridgeSpawned(RoomNetworkBridge roomNetworkBridge)
        {
            if(networkBridge != null) HandleBridgeDespawned(networkBridge);
            networkBridge = roomNetworkBridge;
            networkBridge.OnRoomStateChanged += HandleRoomStateChanged;
        }

        private void HandleBridgeDespawned(RoomNetworkBridge roomNetworkBridge)
        {
            if (networkBridge != roomNetworkBridge) return;
            networkBridge.OnRoomStateChanged -= HandleRoomStateChanged;
            networkBridge = null;
            currentRoomState = null;
        }

        private void HandleRoomLeft()
        {
            currentRoomState = null;
            isReady = false;
            Debug.Log(
                $"[PLAYER STATE] Result: " +
                $"IsReady={isReady} "
            );
        }

        private void HandleNetworkRoomSpawned(NetworkRoomClient networkRoomClient)
        {
            this.networkRoomClient = networkRoomClient;
            isReady = false;
            Debug.Log(
                $"[CLIENT CONTROLLER] OwnerClientId={networkRoomClient.OwnerClientId}");
        }

        private void HandleNetworkRoomDespawned(NetworkRoomClient networkRoomClient)
        {
            if(this.networkRoomClient != networkRoomClient) return;
            this.networkRoomClient = null;
            currentRoomState = null;
            isReady = false;
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}

