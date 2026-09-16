using UnityEngine;
using UnityEngine.InputSystem;

namespace TrollArena.Shared.Room
{
    public class RoomClientController : MonoBehaviour
    {
        private TrollArenaInputActions inputActions;

        [SerializeField] private string testRoomId;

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
        }

        private void OnDisable()
        {
            inputActions.Player.Room.performed -= OnCreateRoomPerformed;
            inputActions.Player.JoinRoom.performed -= OnJoinRoomPerformed;
            inputActions.Player.LeaveRoom.performed -= OnLeaveRoomPerformed;

            inputActions.Player.Disable();
        }

        private void OnCreateRoomPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            NetworkRoomClient[] roomClients = FindObjectsByType<NetworkRoomClient>(FindObjectsSortMode.None);

            foreach (NetworkRoomClient roomClient in roomClients)
            {
                if (!roomClient.IsOwner)
                    continue;

                Debug.Log(
                    "[ROOM] Sending create room request."
                );

                roomClient.CreateRoomRpc();

                return;
            }

            Debug.LogWarning(
                "[ROOM] Local NetworkRoomClient not found."
            );
        }

        private void OnJoinRoomPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            NetworkRoomClient[] roomClients = FindObjectsByType<NetworkRoomClient>(FindObjectsSortMode.None);
            foreach(NetworkRoomClient roomClient in roomClients)
            {
                if(!roomClient.IsOwner) continue;
                Debug.Log(
                    $"[ROOM CLIENT] Sending join request. " +
                    $"RoomId={testRoomId}"
                );
                roomClient.JoinRoomRpc(testRoomId);
                return;
            }
            Debug.LogWarning(
                "[ROOM CLIENT] Local NetworkRoomClient not found."
            );
        }

        private void OnLeaveRoomPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            NetworkRoomClient[] roomClients = FindObjectsByType<NetworkRoomClient>(FindObjectsSortMode.None);
            foreach(NetworkRoomClient roomClient in roomClients)
            {
                if(!roomClient.IsOwner) continue;
                Debug.Log(
                    $"[ROOM CLIENT] Sending leave request. " +
                    $"CurrentRoomId={roomClient.CurrentRoomId}"
                );
                roomClient.LeaveRoomRpc();
                return;
            }
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}

