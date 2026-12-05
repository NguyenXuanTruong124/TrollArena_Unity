using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Scene;
using TrollArena.Client.UI.Common;
using TrollArena.Shared.Room;
using UnityEngine;
using UnityEngine.Networking;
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
        [SerializeField] private Button unReadyButton;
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

        [Header("Change Map")]
        [SerializeField] private GameObject changeMapCanvas;

        [SerializeField] private Button currentMapButton;
        [SerializeField] private Image currentMapImage;

        [SerializeField] private Sprite winterMapSprite;
        [SerializeField] private Sprite arenaMapSprite;
        [SerializeField] private Button winterMapButton;
        [SerializeField] private Button arenaMapButton;
        [SerializeField] private Button cancelMapButton;

        [Header("Lobby Background")]
        [SerializeField] private Image lobbyBackgroundImage;
        [SerializeField] private Sprite winterBgSprite;
        [SerializeField] private Sprite arenaBgSprite;


        [SerializeField] private CanvasGroup lobbyCanvasGroup;

        private GameMode selectedGameMode;
        private RoomClientController roomClientController;

        private void OnEnable()
        {
            changeGameModeCanvas.SetActive(false);
            changeMapCanvas.SetActive(false);
            StartCoroutine(FetchActiveMapsRoutine());
            if (RoomClientController.Instance == null) return;
            roomClientController = RoomClientController.Instance;
            AudioManager.Instance?.PlayLobbyMusic();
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
            if (unReadyButton != null) unReadyButton.onClick.AddListener(HandleReadyClicked);
            startButton.onClick.AddListener(HandleStartClicked);
            ffaModeButton.onClick.AddListener(SelectFFA);
            team2V2ModeButton.onClick.AddListener(Select2V2);
            leaveButton.onClick.AddListener(HandleLeaveClicked);
            currentMapButton.onClick.AddListener(HandleOpenChangeMap);
            winterMapButton.onClick.AddListener(SelectWinterMap);
            arenaMapButton.onClick.AddListener(SelectArenaMap);
            cancelMapButton.onClick.AddListener(HandleCancelChangeMap);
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
            if (unReadyButton != null) unReadyButton.onClick.RemoveListener(HandleReadyClicked);
            leaveButton.onClick.RemoveListener(HandleLeaveClicked);
            currentMapButton.onClick.RemoveListener(HandleOpenChangeMap);
            winterMapButton.onClick.RemoveListener(SelectWinterMap);
            arenaMapButton.onClick.RemoveListener(SelectArenaMap);
            cancelMapButton.onClick.RemoveListener(HandleCancelChangeMap);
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
            if (!roomClientController.TryGetLocalClientId(out ulong localClientId)) return;
            bool isHost = localClientId == snapshot.HostClientId;
            bool roomIsLobby = snapshot.RoomState == RoomState.LOBBY;
            currentMapImage.sprite = snapshot.SelectedMapId switch
            {
                MapId.Winter => winterMapSprite,
                MapId.Arena => arenaMapSprite,
                _ => winterMapSprite
            };
            if (lobbyBackgroundImage != null)
            {
                Sprite targetBg = snapshot.SelectedMapId switch
                {
                    MapId.Winter => winterBgSprite,
                    MapId.Arena => arenaBgSprite,
                    _ => winterBgSprite
                };
                if (targetBg != null)
                {
                    lobbyBackgroundImage.sprite = targetBg;
                }
            }
            currentMapButton.interactable = isHost && roomIsLobby;
            changeMode.gameObject.SetActive(isHost);
            startButton.gameObject.SetActive(isHost);
            startButton.interactable = isHost && roomIsLobby;
            changeMode.interactable = isHost && (snapshot.RoomState == RoomState.LOBBY || snapshot.RoomState == RoomState.ENDED);

            if (isHost)
            {
                readyButton.gameObject.SetActive(false);
                if (unReadyButton != null) unReadyButton.gameObject.SetActive(false);
            }
            else
            {
                bool isLocalReady = false;
                if (snapshot.Players != null)
                {
                    foreach (RoomPlayerSnapshot player in snapshot.Players)
                    {
                        if (player != null && player.ClientId == localClientId)
                        {
                            isLocalReady = player.IsReady;
                            break;
                        }
                    }
                }

                readyButton.gameObject.SetActive(!isLocalReady);
                readyButton.interactable = roomIsLobby;

                if (unReadyButton != null)
                {
                    unReadyButton.gameObject.SetActive(isLocalReady);
                    unReadyButton.interactable = roomIsLobby;
                }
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
                if (slot != null)
                {
                    slot.Clear();
                }
            }
            for (int i = 0; i < snapshot.Players.Length && i < playerSlots.Length; i++)
            {
                if (playerSlots[i] == null) continue;

                RoomPlayerSnapshot player = snapshot.Players[i];

                bool isHost = player.ClientId == snapshot.HostClientId;
                
                bool isLocalPlayer = player.ClientId == localClientId;

                string avatarId = !string.IsNullOrEmpty(player.AvatarId)
                    ? player.AvatarId
                    : (isLocalPlayer ? (TrollArena.Client.Auth.AuthManager.Instance?.CurrentUser?.equippedSkin ?? TrollArena.Client.Auth.AuthManager.Instance?.CurrentUser?.avatar) : "avatar_01");

                playerSlots[i].SetPlayer(
                    player.PlayerId,
                    player.IsReady,
                    isHost,
                    isLocalPlayer,
                    avatarId
                );
                if (player.Phase == RoomPlayerPhase.VIEWING_RESULT)
                {
                    playerSlots[i].SetStatus("VIEWING RESULT");
                }
                else
                {
                    playerSlots[i].SetStatus(
                        player.IsReady ? "READY" : "WAITING"
                    );
                }
            }
        }
        private void HandleReadyClicked()
        {
            if (roomClientController == null)
                return;
            AudioManager.Instance?.PlayPlayerReady();
            roomClientController.ToggleReady();
        }

        private void HandleStartClicked()
        {
            if (roomClientController == null)
                return;

            RoomStateSnapshot snapshot = roomClientController.CurrentRoomState;
            if (snapshot != null)
            {
                int playerCount = snapshot.Players != null ? snapshot.Players.Length : 0;

                if (snapshot.GameMode == GameMode.TEAM_2V2 && playerCount < 4)
                {
                    NotificationPopupUI.ShowError("2vs2 mode requires 4 players to start!");
                    return;
                }

                if (snapshot.GameMode == GameMode.FFA && playerCount < 2)
                {
                    NotificationPopupUI.ShowError("At least 2 players are required to start the match!");
                    return;
                }

                if (snapshot.Players != null)
                {
                    foreach (RoomPlayerSnapshot player in snapshot.Players)
                    {
                        if (player == null) continue;

                        if (player.Phase == RoomPlayerPhase.VIEWING_RESULT)
                        {
                            NotificationPopupUI.ShowError("Waiting for all players to return to the lobby.");
                            return;
                        }

                        if (player.ClientId != snapshot.HostClientId && !player.IsReady)
                        {
                            NotificationPopupUI.ShowError("All players must be ready to start the match!");
                            return;
                        }
                    }
                }
            }

            AudioManager.Instance?.PlayButtonClick();
            roomClientController.StartGame();
        }

        private void HandleLeaveClicked()
        {
            if(roomClientController == null) return;
            AudioManager.Instance?.PlayButtonClick();
            roomClientController.LeaveRoom();
        }

        private void HandleConfirmChangeMode()
        {
            if (roomClientController == null) return;
            AudioManager.Instance?.PlayButtonClick();
            roomClientController.ChangeGameMode(selectedGameMode);
            changeGameModeCanvas.SetActive(false);
            lobbyCanvasGroup.interactable = true;
            lobbyCanvasGroup.blocksRaycasts = true;
            lobbyCanvasGroup.alpha = 1f;
        }

        private void HandleRoomLeft()
        {
            Debug.Log("[LOBBY UI] Room left. Returning to room menu.");

            TrollArena.Client.Auth.AuthManager.Instance?.NotifyEndMatch();

            ClientSceneManager.Instance.ShowRoomMenu();
        }

        private void HandleMatchStarting()
        {
            AudioManager.Instance?.PlayGameplayMusic();
            ClientSceneManager.Instance.ShowGameplay();

            // Đánh dấu người chơi đang ở trong trận đấu để chặn thiết bị khác đăng nhập
            TrollArena.Client.Auth.AuthManager.Instance?.NotifyStartMatch();
        }

        private void HandleOpenChangeMode()
        {
            AudioManager.Instance?.PlayButtonClick();
            changeGameModeCanvas.SetActive(true);

            GameMode currentMode = roomClientController != null && roomClientController.CurrentRoomState != null
                ? roomClientController.CurrentRoomState.GameMode
                : GameMode.FFA;

            selectedGameMode = currentMode;
            bool isFFA = currentMode == GameMode.FFA;
            ffaSelectedVisual.SetActive(isFFA);
            team2V2SelectedVisual.SetActive(!isFFA);

            lobbyCanvasGroup.interactable = false;
            lobbyCanvasGroup.blocksRaycasts = false;
            lobbyCanvasGroup.alpha = 0.5f;
        }

        private void HandleCancelChangeMode()
        {
            AudioManager.Instance?.PlayButtonClick();
            changeGameModeCanvas.SetActive(false);
            lobbyCanvasGroup.interactable = true;
            lobbyCanvasGroup.blocksRaycasts = true;
            lobbyCanvasGroup.alpha = 1f;
        }

        public void SelectFFA()
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedGameMode = GameMode.FFA;
            ffaSelectedVisual.SetActive(true);
            team2V2SelectedVisual.SetActive(false);
        }

        public void Select2V2()
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedGameMode = GameMode.TEAM_2V2;
            ffaSelectedVisual.SetActive(false);
            team2V2SelectedVisual.SetActive(true);
        }


        private void HandleOpenChangeMap()
        {
            if (roomClientController == null)
                return;

            RoomStateSnapshot snapshot =
                roomClientController.CurrentRoomState;

            if (snapshot == null ||
                snapshot.RoomState != RoomState.LOBBY)
                return;

            if (!roomClientController.TryGetLocalClientId(
                out ulong localClientId))
                return;

            if (snapshot.HostClientId != localClientId)
                return;

            AudioManager.Instance?.PlayButtonClick();

            changeMapCanvas.SetActive(true);
            SetLobbyInteraction(false);
            StartCoroutine(FetchActiveMapsRoutine());
        }

        private void SelectWinterMap()
        {
            ChangeMapImmediately(MapId.Winter);
        }

        private void SelectArenaMap()
        {
            ChangeMapImmediately(MapId.Arena);
        }

        private void ChangeMapImmediately(MapId mapId)
        {
            if (roomClientController == null)
                return;

            AudioManager.Instance?.PlayButtonClick();
            roomClientController.ChangeMap(mapId);

            CloseChangeMap();
        }

        private void HandleCancelChangeMap()
        {
            AudioManager.Instance?.PlayButtonClick();
            CloseChangeMap();
        }

        private void CloseChangeMap()
        {
            changeMapCanvas.SetActive(false);
            SetLobbyInteraction(true);
        }
        private void SetLobbyInteraction(bool enabled)
        {
            if (lobbyCanvasGroup == null)
                return;

            lobbyCanvasGroup.interactable = enabled;
            lobbyCanvasGroup.blocksRaycasts = enabled;
            lobbyCanvasGroup.alpha = enabled ? 1f : 0.5f;
        }

        [Serializable]
        private class ActiveMapItemDto
        {
            public int id;
            public string code;
            public string name;
        }

        [Serializable]
        private class ActiveMapsResponseWrapper
        {
            public ActiveMapItemDto[] items;
        }

        private IEnumerator FetchActiveMapsRoutine()
        {
            string baseUrl = "http://localhost:3000";
            if (TrollArena.Client.Auth.AuthManager.Instance != null &&
                TrollArena.Client.Auth.AuthManager.Instance.ApiClient != null &&
                !string.IsNullOrEmpty(TrollArena.Client.Auth.AuthManager.Instance.ApiClient.BaseUrl))
            {
                baseUrl = TrollArena.Client.Auth.AuthManager.Instance.ApiClient.BaseUrl;
            }

            string url = $"{baseUrl.TrimEnd('/')}/api/maps";

            using UnityWebRequest request = UnityWebRequest.Get(url);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string rawJson = request.downloadHandler.text;
                    string wrappedJson = "{\"items\":" + rawJson + "}";
                    ActiveMapsResponseWrapper wrapper = JsonUtility.FromJson<ActiveMapsResponseWrapper>(wrappedJson);

                    if (wrapper != null && wrapper.items != null)
                    {
                        bool hasWinter = false;
                        bool hasArena = false;

                        foreach (var m in wrapper.items)
                        {
                            if (m.id == (int)MapId.Winter || string.Equals(m.code, "WINTER", StringComparison.OrdinalIgnoreCase))
                            {
                                hasWinter = true;
                            }
                            if (m.id == (int)MapId.Arena || string.Equals(m.code, "ARENA", StringComparison.OrdinalIgnoreCase))
                            {
                                hasArena = true;
                            }
                        }

                        if (winterMapButton != null)
                        {
                            winterMapButton.gameObject.SetActive(hasWinter);
                        }

                        if (arenaMapButton != null)
                        {
                            arenaMapButton.gameObject.SetActive(hasArena);
                        }

                        Debug.Log($"[LOBBY] Fetched active maps successfully. Winter={hasWinter}, Arena={hasArena}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LOBBY] Parse active maps failed: {ex.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"[LOBBY] Failed to fetch active maps from {url}: {request.error}");
            }
        }

    }
}