using TMPro;
using TrollArena.Client.Scene;
using TrollArena.Shared.Room;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI.Room
{
    public class RoomMenuUI : MonoBehaviour
    {
        [Header("Create Room")]
        [SerializeField] private TMP_Dropdown gameModeDropdown;
        [SerializeField] private Button createRoomButton;

        [Header("Join Room")]
        [SerializeField] private TMP_InputField roomIdInput;
        [SerializeField] private Button joinRoomButton;

        private RoomClientController roomClientController;

        private void OnEnable()
        {
            if (RoomClientController.Instance == null) return;
            roomClientController = RoomClientController.Instance;
            createRoomButton.onClick.AddListener(HandleCreateRoomClicked);
            joinRoomButton.onClick.AddListener(HandleJoinRoomClicked);
            roomClientController.RoomEntered += HandleRoomEntered;
        }

        private void OnDisable()
        {
            createRoomButton.onClick.RemoveListener(HandleCreateRoomClicked);
            joinRoomButton.onClick.RemoveListener(HandleJoinRoomClicked);
            if (roomClientController != null)
            {
                roomClientController.RoomEntered -= HandleRoomEntered;
            }
        }

        private void HandleCreateRoomClicked()
        {
            GameMode gameMode;

            switch (gameModeDropdown.value)
            {
                case 0:
                    gameMode = GameMode.FFA;
                    break;

                case 1:
                    gameMode = GameMode.TEAM_2V2;
                    break;

                default:
                    Debug.LogWarning(
                        $"[ROOM MENU UI] Invalid game mode. " +
                        $"DropdownValue={gameModeDropdown.value}"
                    );
                    return;
            }

            Debug.Log(
                $"[ROOM MENU UI] Creating room. " +
                $"GameMode={gameMode}"
            );

            roomClientController.CreateRoom(gameMode);
        }

        private void HandleJoinRoomClicked()
        {
            string roomId = roomIdInput.text.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(roomId))
            {
                Debug.LogWarning(
                    "[ROOM MENU UI] Room ID is empty."
                );
                return;
            }

            Debug.Log(
                $"[ROOM MENU UI] Joining room. " +
                $"RoomId={roomId}"
            );

            roomClientController.JoinRoom(roomId);
        }

        private void HandleRoomEntered(string roomId)
        {
            ClientSceneManager.Instance.ShowLobby();
        }
    }
}