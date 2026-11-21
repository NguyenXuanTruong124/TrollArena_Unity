using System.Collections.Generic;
using TrollArena.Client.Auth;
using TrollArena.Client.Gameplay;
using TrollArena.Client.Network;
using TrollArena.Client.Result;
using TrollArena.Client.Scene;
using TrollArena.Shared.Result;
using TrollArena.Shared.Room;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class MatchResultUI : MonoBehaviour
    {
        [SerializeField] private ClientMatchResultState clientMatchResultState;

        [Header("Panels")]
        [SerializeField] private GameObject endGamePanel;
        [SerializeField] private GameObject tableWinner;
        [SerializeField] private Image inGameBackground;
        [SerializeField] private GameObject endGameCanvas;
        [SerializeField] private GameObject inGameCanvas;

        [Header("Player Results")]
        [SerializeField] private MatchPlayerScoreSlotUI[] playerScoreSlots;
        [SerializeField] private MatchPlayerScoreSlotUI winnerSlot;

        [Header("Buttons")]
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        private RoomClientController roomClientController;
        [Header("Map Controller")]
        [SerializeField] private GameplayMapController gameplayMapController;
        [Header("Cursor")]
        [SerializeField] private GameCursorController gameCursorController;

        private readonly Dictionary<ulong, (string name, string avatarId)> playerCache = new();
        private bool hasSubmittedMatch = false;
        private bool hasReturnedToLobby;

        private void OnEnable()
        {
            if (clientMatchResultState != null)
            {
                clientMatchResultState.MatchResultChanged += HandleMatchResult;
            }
            if (clientMatchResultState != null && clientMatchResultState.HasMatchResult)
            {
                HandleMatchResult(clientMatchResultState.CurrentMatchResult);
            }
            roomClientController = RoomClientController.Instance;
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged += HandleRoomStateChanged;
                roomClientController.RoomLeft += HandleRoomLeft;
                roomClientController.ReturnToLobbyAccepted += HandleReturnToLobbyAccepted;
                if (roomClientController.CurrentRoomState != null)
                {
                    CachePlayers(roomClientController.CurrentRoomState);
                    HandleRoomStateChanged(roomClientController.CurrentRoomState);
                }
            }
            mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            lobbyButton.onClick.AddListener(HandleReturnToLobbyClicked);
            playAgainButton.onClick.AddListener(HandleReturnToLobbyClicked);
        }

        private void OnDisable()
        {
            if (clientMatchResultState != null)
            {
                clientMatchResultState.MatchResultChanged -= HandleMatchResult;
            }
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= HandleRoomStateChanged;
                roomClientController.RoomLeft -= HandleRoomLeft;
                roomClientController.ReturnToLobbyAccepted -= HandleReturnToLobbyAccepted;
            }
            mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
            lobbyButton.onClick.RemoveListener(HandleReturnToLobbyClicked);
            playAgainButton.onClick.RemoveListener(HandleReturnToLobbyClicked);
        }

        private void CachePlayers(RoomStateSnapshot snapshot)
        {
            if (snapshot?.Players == null) return;
            foreach (var p in snapshot.Players)
            {
                if (p != null)
                {
                    playerCache[p.ClientId] = (p.PlayerId, p.AvatarId);
                }
            }
        }

        private void GetPlayerDisplayInfo(ulong clientId, out string playerName, out string avatarId)
        {
            if (playerCache.TryGetValue(clientId, out var info))
            {
                playerName = info.name;
                avatarId = info.avatarId;
                return;
            }

            if (roomClientController != null && roomClientController.CurrentRoomState != null && roomClientController.CurrentRoomState.Players != null)
            {
                foreach (var p in roomClientController.CurrentRoomState.Players)
                {
                    if (p != null && p.ClientId == clientId)
                    {
                        playerName = p.PlayerId;
                        avatarId = p.AvatarId;
                        playerCache[clientId] = (playerName, avatarId);
                        return;
                    }
                }
            }

            if (NetworkManager.Singleton != null && 
                NetworkManager.Singleton.LocalClientId == clientId &&
                AuthManager.Instance != null && 
                AuthManager.Instance.CurrentUser != null)
            {
                playerName = AuthManager.Instance.CurrentUser.username;
                avatarId = AuthManager.Instance.CurrentUser.avatar;
                playerCache[clientId] = (playerName, avatarId);
                return;
            }

            playerName = "Player";
            avatarId = "avatar_01";
        }

        private void HandleMatchResult(MatchResultSnapshot snapshot)
        {
            Debug.Log(
                $"[RESULT UI] HandleMatchResult CALLED | " +
                $"Players={snapshot.PlayerMatchResultSnapshots?.Length ?? 0}"
            );
            endGamePanel.SetActive(true);
            gameCursorController?.SetResultShowing(true);
            RenderPlayerResults(snapshot);
            RenderWinner(snapshot);
            // THỐNG NHẤT AUTHORITATIVE: Duy nhất Game Server gửi kết quả và phát thưởng nguyên tử lên Backend.
            // Client chỉ hiển thị giao diện kết quả từ RPC Server, không gọi API cộng coin nữa.
        }

        private void RenderPlayerResults(MatchResultSnapshot snapshot)
        {
            PlayerMatchResultSnapshot[] results = snapshot.PlayerMatchResultSnapshots;
            Debug.Log(
        $"[RESULT UI] RenderPlayerResults | " +
        $"Results={results?.Length ?? 0} | " +
        $"Slots={playerScoreSlots?.Length ?? 0}"
    );
            if (results == null || playerScoreSlots == null) return;

            for (int i = 0; i < playerScoreSlots.Length; i++)
            {
                MatchPlayerScoreSlotUI slot = playerScoreSlots[i];

                if (slot == null) continue;

                if (i >= results.Length)
                {
                    slot.Clear();
                    continue;
                }

                PlayerMatchResultSnapshot result = results[i];

                slot.gameObject.SetActive(true);

                //GetPlayerDisplayInfo(result.ClientId, out string playerName, out string avatarId);
                string playerName = result.PlayerId;
                string avatarId = result.AvatarId;
                slot.SetPlayerInfo(playerName, avatarId);
                slot.SetResult(
                    result.ClientId,
                    result.Score,
                    result.Rank,
                    playerName,
                    avatarId
                );
            }
        }

        private void RenderWinner(MatchResultSnapshot snapshot)
        {
            if (winnerSlot == null) return;

            if (snapshot.CurrentGameMode == GameMode.FFA)
            {
                PlayerMatchResultSnapshot[] results = snapshot.PlayerMatchResultSnapshots;

                if (results == null || results.Length == 0)
                {
                    winnerSlot.Clear();
                    return;
                }

                PlayerMatchResultSnapshot winner = results[0];

                winnerSlot.gameObject.SetActive(true);

                //GetPlayerDisplayInfo(winner.ClientId, out string playerName, out string avatarId);
                string playerName = winner.PlayerId;
                string avatarId = winner.AvatarId;
                winnerSlot.SetPlayerInfo(playerName, avatarId);
                winnerSlot.SetResult(
                    winner.ClientId,
                    winner.Score,
                    winner.Rank,
                    playerName,
                    avatarId
                );

                return;
            }

            if (snapshot.CurrentGameMode == GameMode.TEAM_2V2)
            {
                winnerSlot.gameObject.SetActive(false);
            }
        }

        private void HandleRoomStateChanged(RoomStateSnapshot snapshot)
        {
            if (snapshot == null) return;

            switch (snapshot.RoomState)
            {
                case RoomState.IN_MATCH:
                    hasReturnedToLobby = false;
                    hasSubmittedMatch = false;
                    gameCursorController?.SetResultShowing(false);
                    if (inGameBackground != null)
                    {
                        inGameBackground.enabled = false;
                    }

                    if (endGameCanvas != null)
                    {
                        endGameCanvas.SetActive(false);
                    }

                    break;

                case RoomState.ENDED:
                    bool localPlayerReturned = false;
                    if (roomClientController != null &&
                roomClientController.TryGetLocalClientId(
                    out ulong localClientId) &&
                snapshot.Players != null)
                    {
                        foreach (RoomPlayerSnapshot player in snapshot.Players)
                        {
                            if (player != null &&
                                player.ClientId == localClientId)
                            {
                                localPlayerReturned =
                                    player.Phase == RoomPlayerPhase.IN_LOBBY;
                                break;
                            }
                        }
                    }

                    if (localPlayerReturned)
                        break;

                    // Ẩn đúng map đang được chọn.
                    if (gameplayMapController != null)
                    {
                        gameplayMapController.SetMapVisible(false);
                    }
                    else
                    {
                        Debug.LogError(
                            "[RESULT UI] GameplayMapController missing."
                        );
                    }

                    if (inGameCanvas != null)
                    {
                        inGameCanvas.SetActive(false);
                    }

                    if (endGameCanvas != null)
                    {
                        endGameCanvas.SetActive(true);
                    }

                    Debug.Log("[RESULT UI] Match ended. Map hidden.");
                    break;
                //if (roomClientController.TryGetLocalClientId(out ulong localClientId))
                //{
                //    foreach (RoomPlayerSnapshot player in snapshot.Players)
                //    {
                //        if (player.ClientId == localClientId)
                //        {
                //            localPlayerReturned =
                //                player.Phase == RoomPlayerPhase.IN_LOBBY;
                //            break;
                //        }
                //    }
                //}

                //if (localPlayerReturned)
                //    break;

                //if (endGameCanvas != null)
                //{
                //    map.SetActive(false);
                //    inGameCanvas.SetActive(false);
                //    endGameCanvas.SetActive(true);
                //}

                //break;
                case RoomState.LOBBY:
                    ClientSceneManager.Instance.ShowLobby();
                    break;
            }
        }

        private void HandleMainMenuClicked()
        {
            if (roomClientController == null)
                return;
            mainMenuButton.interactable = false;
            roomClientController.LeaveRoom();
        }

        private void HandleRoomLeft()
        {
            ClientSceneManager.Instance.ShowRoomMenu();
        }

        private void HandleReturnToLobbyClicked()
        {
            if (roomClientController == null || roomClientController.CurrentRoomState == null) return;

            if (roomClientController.CurrentRoomState.RoomState != RoomState.ENDED) return;

            lobbyButton.interactable = false;
            playAgainButton.interactable = false;

            roomClientController.ReturnToLobby();

            //ClientSceneManager.Instance.ShowLobby();
        }

        private void HandleReturnToLobbyAccepted()
        {
            Debug.Log("[PLAY AGAIN] Server accepted. Opening lobby.");
            hasReturnedToLobby = true;
            ClientSceneManager.Instance.ShowLobby();
        }
    }
}
