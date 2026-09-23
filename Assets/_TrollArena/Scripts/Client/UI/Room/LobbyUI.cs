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
        [SerializeField] private TMP_Text gameModeText;

        [Header("Player Slots")]
        [SerializeField] private LobbyPlayerSlotUI[] playerSlots;

        [Header("Button")]
        [SerializeField] private Button startButton;
        //[SerializeField] private Button leaveButton;

        [Header("Change game mode")]
        [SerializeField] private GameObject changeGameModeCanvas;
        [SerializeField] private Button changeMode;
        [SerializeField] private Button confirmModeButton;
        [SerializeField] private Button cancelModeButton;
        private GameMode selectedGameMode;

        private RoomClientController roomClientController;

        private void OnEnable()
        {
            changeGameModeCanvas.SetActive(false);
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
            changeMode.onClick.AddListener(HandleOpenChangeMode);
            confirmModeButton.onClick.AddListener(HandleConfirmChangeMode);
            cancelModeButton.onClick.AddListener(HandleCancelChangeMode);

            Debug.Log("[LOBBY UI] Initialized.");
            startButton.onClick.AddListener(HandleStartClicked);

        }

        private void OnDisable()
        {
            startButton.onClick.RemoveListener(HandleStartClicked);
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= HandleRoomStateChanged;
                roomClientController.RoomLeft -= HandleRoomLeft;
                roomClientController.MatchStarting -= HandleMatchStarting;
            }
            changeMode.onClick.RemoveListener(HandleOpenChangeMode);
            confirmModeButton.onClick.RemoveListener(HandleConfirmChangeMode);
            cancelModeButton.onClick.RemoveListener(HandleCancelChangeMode);
        }

        private void HandleRoomStateChanged(
            RoomStateSnapshot snapshot)
        {
            if (snapshot == null)
                return;

            roomIdText.text =$"ROOM CODE: {snapshot.RoomId}";

            gameModeText.text = snapshot.GameMode switch
            {
                GameMode.FFA => "FFA",
                GameMode.TEAM_2V2 => "2 VS 2", _ => snapshot.GameMode.ToString()
            };
            UpdatePlayers(snapshot);
        }

        private void UpdatePlayers(
            RoomStateSnapshot snapshot)
        {
            if (!roomClientController.TryGetLocalClientId(out ulong localClientId))
            {
                return;
            }
            foreach (LobbyPlayerSlotUI slot in playerSlots)
            {
                slot.Clear();
            }
            for (int i = 0; i < snapshot.Players.Length && i < playerSlots.Length; i++)
            {
                RoomPlayerSnapshot player = snapshot.Players[i];

                bool isHost = player.ClientId == snapshot.HostClientId;

                bool isLocalPlayer = player.ClientId == localClientId;

                playerSlots[i].SetPlayer(
                    player.PlayerId,
                    player.IsReady,
                    isHost,
                    isLocalPlayer
                );
            }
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

        private void HandleConfirmChangeMode()
        {
            if (roomClientController == null) return;
            roomClientController.ChangeGameMode(selectedGameMode);
            changeGameModeCanvas.SetActive(false);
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

        private void HandleOpenChangeMode()
        {
            changeGameModeCanvas.SetActive(true);
        }

        private void HandleCancelChangeMode()
        {
            changeGameModeCanvas.SetActive(false);
        }

        public void SelectFFA()
        {
            selectedGameMode = GameMode.FFA;
        }

        public void Select2V2()
        {
            selectedGameMode = GameMode.TEAM_2V2;
        }
    }
}