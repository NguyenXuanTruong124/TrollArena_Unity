using System;
using System.Text;
using TMPro;
using TrollArena.Client.Scene;
using TrollArena.Shared.Room;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI.Room
{
    public class LobbyUI : MonoBehaviour
    {
        [Header("Room Info")]
        [SerializeField] private TMP_Text roomIdText;
        [SerializeField] private TMP_Text roomStateText;
        [SerializeField] private TMP_Text playersText;
        [SerializeField] private Button readyButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private Button changeModeButton;
        [SerializeField] TMP_Dropdown gameModeDropdown;

        private RoomClientController roomClientController;

        private void OnEnable()
        {
            if (RoomClientController.Instance == null) return;
            roomClientController = RoomClientController.Instance;
            roomClientController.RoomStateChanged += HandleRoomStateChanged;
            roomClientController.RoomLeft += HandleRoomLeft;
            roomClientController.MatchStarting += HandleMatchStarting;

            if (roomClientController.CurrentRoomState != null)
            {
                HandleRoomStateChanged(
                    roomClientController.CurrentRoomState
                );
            }

            Debug.Log("[LOBBY UI] Initialized.");
            readyButton.onClick.AddListener(HandleReadyClicked);
            startButton.onClick.AddListener(HandleStartClicked);
            leaveButton.onClick.AddListener(HandleLeaveClicked);
            changeModeButton.onClick.AddListener(HandleChangeModeClicked);

        }

        private void OnDisable()
        {
            readyButton.onClick.RemoveListener(HandleReadyClicked);
            startButton.onClick.RemoveListener(HandleStartClicked);
            leaveButton.onClick.RemoveListener(HandleLeaveClicked);
            changeModeButton.onClick.RemoveListener(HandleChangeModeClicked);
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= HandleRoomStateChanged;
                roomClientController.RoomLeft -= HandleRoomLeft;
                roomClientController.MatchStarting -= HandleMatchStarting;
            }
        }

        private void HandleRoomStateChanged(
            RoomStateSnapshot snapshot)
        {
            if (snapshot == null)
                return;

            roomIdText.text =
                $"ROOM: {snapshot.RoomId}";

            switch (snapshot.GameMode)
            {
                case GameMode.FFA:
                    gameModeDropdown.SetValueWithoutNotify(0);
                    break;

                case GameMode.TEAM_2V2:
                    gameModeDropdown.SetValueWithoutNotify(1);
                    break;
            }

            roomStateText.text =
                $"STATE: {snapshot.RoomState}";

            UpdatePlayers(snapshot);
        }

        private void UpdatePlayers(
            RoomStateSnapshot snapshot)
        {
            StringBuilder builder = new StringBuilder();

            builder.AppendLine(
                $"PLAYERS {snapshot.Players.Length}/4"
            );

            if(!roomClientController.TryGetLocalClientId(out ulong clientId))
            {
                return;
            }

            foreach (RoomPlayerSnapshot player in snapshot.Players)
            {
                builder.Append(player.PlayerId);

                if (player.ClientId == snapshot.HostClientId)
                {
                    builder.Append("  [HOST]");
                }

                if (player.ClientId == clientId)
                {
                    builder.Append("  [YOU]");
                }

                builder.Append(
                    player.IsReady
                        ? "  READY"
                        : "  NOT READY"
                );

                if(snapshot.GameMode == GameMode.TEAM_2V2)
                {
                    builder.Append(player.PlayerTeam);
                }

                builder.AppendLine();
            }

            playersText.text = builder.ToString();
        }

        

        private void HandleReadyClicked()
        {
            if (roomClientController == null)
                return;

            roomClientController.ToggleReady();
        }

        private void HandleStartClicked()
        {
            if (roomClientController == null)
                return;

            roomClientController.StartGame();
        }

        private void HandleLeaveClicked()
        {
            if(roomClientController == null) return;
            roomClientController.LeaveRoom();
        }

        private void HandleChangeModeClicked()
        {
            if (roomClientController == null) return;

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
                        $"[LOBBY UI] Invalid game mode. " +
                        $"DropdownValue={gameModeDropdown.value}"
                    );
                    return;
            }

            roomClientController.ChangeGameMode(gameMode);
        }

        private void HandleRoomLeft()
        {
            Debug.Log("[LOBBY UI] Room left. Returning to room menu.");

            ClientSceneManager.Instance.ShowRoomMenu();
        }

        private void HandleMatchStarting()
        {
            //ClientSceneManager.Instance.ShowGameplay();
            ClientSceneManager.Instance.ShowTestScene();
        }
    }
}