using System;
using System.Net.Sockets;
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
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyButtonText;
        [SerializeField] private Button leaveButton;

        [Header("Change game mode")]
        [SerializeField] private GameObject changeGameModeCanvas;
        [SerializeField] private Button changeMode;
        [SerializeField] private Button confirmModeButton;
        [SerializeField] private Button cancelModeButton;
        [SerializeField] private Button ffaModeButton;
        [SerializeField] private Button team2V2ModeButton;
        [SerializeField] private GameObject ffaSelectedVisual;
        [SerializeField] private GameObject team2V2SelectedVisual;

        [SerializeField] private CanvasGroup lobbyCanvasGroup;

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
                HandleRoomStateChanged(roomClientController.CurrentRoomState);
            }
            changeMode.onClick.AddListener(HandleOpenChangeMode);
            confirmModeButton.onClick.AddListener(HandleConfirmChangeMode);
            cancelModeButton.onClick.AddListener(HandleCancelChangeMode);
            readyButton.onClick.AddListener(HandleReadyClicked);
            startButton.onClick.AddListener(HandleStartClicked);
            ffaModeButton.onClick.AddListener(SelectFFA);
            team2V2ModeButton.onClick.AddListener(Select2V2);
            leaveButton.onClick.AddListener(HandleLeaveClicked);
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
            ffaModeButton.onClick.RemoveListener (SelectFFA);
            team2V2ModeButton.onClick.RemoveListener(Select2V2);
            readyButton.onClick.RemoveListener(HandleReadyClicked);
            leaveButton.onClick.RemoveListener(HandleLeaveClicked);
        }

        private void HandleRoomStateChanged(
            RoomStateSnapshot snapshot)
        {
            if (snapshot == null)
                return;

            roomIdText.text =$"ROOM CODE: {snapshot.RoomId}";

            gameModeText.text = snapshot.GameMode switch
            {
                GameMode.FFA => "MODE: FFA",
                GameMode.TEAM_2V2 => "MODE: 2 VS 2", _ => snapshot.GameMode.ToString()
            };
            if (roomClientController.TryGetLocalClientId(out ulong localClientId))
            {
                bool isHost = localClientId == snapshot.HostClientId;
                Debug.Log(
        $"[LOBBY UI] " +
        $"Local={localClientId}, " +
        $"Host={snapshot.HostClientId}, " +
        $"IsHost={isHost}"
    );
                changeMode.gameObject.SetActive(isHost);
                startButton.gameObject.SetActive(isHost);
                readyButton.gameObject.SetActive(!isHost);
                Debug.Log(
       $"[LOBBY UI] " +
       $"Start={startButton.gameObject.activeSelf}, " +
       $"Ready={readyButton.gameObject.activeSelf}"
   );
            }
            foreach (RoomPlayerSnapshot player in snapshot.Players) 
            {
                if (player.ClientId != localClientId) continue;
                readyButtonText.text = player.IsReady ? "CANCEL READY" : "READY";
                break;
            }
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
            lobbyCanvasGroup.interactable = true;
            lobbyCanvasGroup.blocksRaycasts = true;
            lobbyCanvasGroup.alpha = 1f;
        }

        private void HandleRoomLeft()
        {
            Debug.Log("[LOBBY UI] Room left. Returning to room menu.");

            ClientSceneManager.Instance.ShowRoomMenu();
        }

        private void HandleMatchStarting()
        {
            ClientSceneManager.Instance.ShowGameplay();
           // ClientSceneManager.Instance.ShowTestScene();
        }

        private void HandleOpenChangeMode()
        {
            changeGameModeCanvas.SetActive(true);
            ffaSelectedVisual.SetActive(true);
            team2V2SelectedVisual.SetActive(false);
            lobbyCanvasGroup.interactable = false;
            lobbyCanvasGroup.blocksRaycasts = false;
            lobbyCanvasGroup.alpha = 0.5f;
        }

        private void HandleCancelChangeMode()
        {
            changeGameModeCanvas.SetActive(false);
            lobbyCanvasGroup.interactable = true;
            lobbyCanvasGroup.blocksRaycasts = true;
            lobbyCanvasGroup.alpha = 1f;
        }

        public void SelectFFA()
        {
            selectedGameMode = GameMode.FFA;
            ffaSelectedVisual.SetActive(true);
            team2V2SelectedVisual.SetActive(false);
        }

        public void Select2V2()
        {
            selectedGameMode = GameMode.TEAM_2V2;
            ffaSelectedVisual.SetActive(false);
            team2V2SelectedVisual.SetActive(true);
        }
    }
}