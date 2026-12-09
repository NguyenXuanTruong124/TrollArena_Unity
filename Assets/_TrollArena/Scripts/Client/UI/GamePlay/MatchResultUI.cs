using System.Collections.Generic;
using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.Gameplay;
using TrollArena.Client.Network;
using TrollArena.Client.Result;
using TrollArena.Client.Scene;
using TrollArena.Shared.Player;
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
        [SerializeField] private GameObject tablePlayerScoreFFA;
        [SerializeField] private GameObject tablePlayerScore2v2;
        [SerializeField] private Image inGameBackground;
        [SerializeField] private GameObject endGameCanvas;
        [SerializeField] private GameObject inGameCanvas;

        [Header("Player Results (FFA)")]
        [SerializeField] private MatchPlayerScoreSlotUI[] playerScoreSlots;
        [SerializeField] private MatchPlayerScoreSlotUI winnerSlot;

        [Header("Player Results (2v2)")]
        [Tooltip("2 slot màu Đỏ bên trái cho Team A")]
        [SerializeField] private MatchPlayerScoreSlotUI[] teamAScoreSlots;

        [Tooltip("2 slot màu Xanh bên phải cho Team B")]
        [SerializeField] private MatchPlayerScoreSlotUI[] teamBScoreSlots;

        [Header("Winner Table Styling")]
        [Tooltip("Image nền của Table_Winner (tự lấy từ Table_Winner nếu để trống)")]
        [SerializeField] private Image tableWinnerBackground;

        [Tooltip("30_Winner_Red (Team A / FFA Player 1)")]
        [SerializeField] private Sprite winnerRedSprite;

        [Tooltip("31_Winner_Blue (Team B / FFA Player 2)")]
        [SerializeField] private Sprite winnerBlueSprite;

        [Tooltip("32_Winner_Green (FFA Player 3)")]
        [SerializeField] private Sprite winnerGreenSprite;

        [Tooltip("33_Winner_Yellow (FFA Player 4 / Hòa)")]
        [SerializeField] private Sprite winnerYellowSprite;

        [Header("2v2 Team Winner Avatars")]
        [Tooltip("53_Avatar_TeamA")]
        [SerializeField] private Sprite teamAAvatarSprite;

        [Tooltip("54_Avatar_TeamB")]
        [SerializeField] private Sprite teamBAvatarSprite;

        [Header("Buttons")]
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Coin Reward")]
        [SerializeField] private GameObject coinRewardBanner;
        [SerializeField] private TextMeshProUGUI coinRewardText;
        [SerializeField] private MatchApiClient matchApiClient;

        private MatchApiClient ApiClient => matchApiClient != null ? matchApiClient : (matchApiClient = FindFirstObjectByType<MatchApiClient>());

        private RoomClientController roomClientController;
        [Header("Map Controller")]
        [SerializeField] private GameplayMapController gameplayMapController;
        [Header("Cursor")]
        [SerializeField] private GameCursorController gameCursorController;

        private readonly Dictionary<ulong, (string name, string avatarId)> playerCache = new();
        private readonly Dictionary<ulong, int> playerColorIndexByClient = new();
        private readonly Dictionary<string, int> playerColorIndexById = new();
        private bool hasSubmittedMatch = false;
        private bool hasReturnedToLobby;
        private bool hasPlayedResultAudio;

        private void OnEnable()
        {
            hasPlayedResultAudio = false;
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
                    CachePlayerColorIndices(roomClientController.CurrentRoomState);
                    HandleRoomStateChanged(roomClientController.CurrentRoomState);
                }
            }
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            if (lobbyButton != null) lobbyButton.onClick.AddListener(HandleReturnToLobbyClicked);
            if (playAgainButton != null) playAgainButton.onClick.AddListener(HandleReturnToLobbyClicked);

            EnsureCoinRewardReferences();
            if (ApiClient != null)
            {
                StartCoroutine(ApiClient.FetchRewardsConfig());
            }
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
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
            if (lobbyButton != null) lobbyButton.onClick.RemoveListener(HandleReturnToLobbyClicked);
            if (playAgainButton != null) playAgainButton.onClick.RemoveListener(HandleReturnToLobbyClicked);

            if (hasPlayedResultAudio)
            {
                AudioManager.Instance?.StopAllResultAudio();
                hasPlayedResultAudio = false;
            }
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

            // 1. Chuyển Canvas_EndGame sang ScreenSpaceOverlay để không phụ thuộc vào Camera map
            if (endGameCanvas != null)
            {
                Canvas canvas = endGameCanvas.GetComponent<Canvas>();
                if (canvas != null)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 999;
                }
                endGameCanvas.SetActive(true);
            }

            // 2. Ẩn giao diện Gameplay HUD
            if (inGameCanvas != null)
            {
                inGameCanvas.SetActive(false);
            }

            //// 3. GIỮ NGUYÊN map (Winter_Map) để giữ không gian 3D và ánh sáng, không tắt map!
            //if (map != null)
            //{
            //    map.SetActive(true);
            //}

            // 4. Kích hoạt Panel kết quả
            if (endGamePanel != null)
            {
                endGamePanel.SetActive(true);
            }

            // 5. Bật con trỏ chuột để thao tác với nút bấm
            gameCursorController?.SetResultShowing(true);

            // 6. Phát nhạc kết quả trận đấu (Win + Firework hoặc Lose)
            PlayResultAudio(snapshot);

            try
            {
                RenderPlayerResults(snapshot);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[RESULT UI] RenderPlayerResults error: {ex}");
            }

            try
            {
                RenderWinner(snapshot);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[RESULT UI] RenderWinner error: {ex}");
            }

            try
            {
                RenderCoinReward(snapshot);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[RESULT UI] RenderCoinReward error: {ex}");
            }
        }

        private void RenderPlayerResults(MatchResultSnapshot snapshot)
        {
            PlayerMatchResultSnapshot[] results = snapshot.PlayerMatchResultSnapshots;
            Debug.Log(
                $"[RESULT UI] RenderPlayerResults | Mode={snapshot.CurrentGameMode} | " +
                $"Results={results?.Length ?? 0} | " +
                $"FFASlots={playerScoreSlots?.Length ?? 0}"
            );
            if (results == null) return;

            bool is2v2 = snapshot.CurrentGameMode == GameMode.TEAM_2V2;

            if (tablePlayerScoreFFA != null) tablePlayerScoreFFA.SetActive(!is2v2);
            if (tablePlayerScore2v2 != null) tablePlayerScore2v2.SetActive(is2v2);

            if (is2v2)
            {
                List<PlayerMatchResultSnapshot> teamAResults = new();
                List<PlayerMatchResultSnapshot> teamBResults = new();

                foreach (var r in results)
                {
                    if (r.PlayerTeam == PlayerTeam.TEAM_A)
                    {
                        teamAResults.Add(r);
                    }
                    else if (r.PlayerTeam == PlayerTeam.TEAM_B)
                    {
                        teamBResults.Add(r);
                    }
                }

                RenderTeamSlots(teamAScoreSlots, teamAResults, snapshot.TeamAScore);
                RenderTeamSlots(teamBScoreSlots, teamBResults, snapshot.TeamBScore);
                return;
            }

            if (playerScoreSlots == null) return;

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
                slot.ApplyEndGameResultStyle(result.Score, false);
            }
        }

        private void RenderTeamSlots(
            MatchPlayerScoreSlotUI[] slots,
            List<PlayerMatchResultSnapshot> members,
            int teamTotalScore)
        {
            if (slots == null) return;

            for (int i = 0; i < slots.Length; i++)
            {
                MatchPlayerScoreSlotUI slot = slots[i];
                if (slot == null) continue;

                if (i >= members.Count)
                {
                    slot.Clear();
                    continue;
                }

                PlayerMatchResultSnapshot member = members[i];
                slot.gameObject.SetActive(true);
                slot.SetPlayerInfo(member.PlayerId, member.AvatarId);
                slot.SetResult(
                    member.ClientId,
                    teamTotalScore,
                    member.Rank,
                    member.PlayerId,
                    member.AvatarId
                );
                slot.ApplyEndGameResultStyle(teamTotalScore, true);
            }
        }

        private void ApplyWinnerBoardSprite(Sprite targetSprite)
        {
            Image bg = tableWinnerBackground != null
                ? tableWinnerBackground
                : (tableWinner != null ? tableWinner.GetComponent<Image>() : null);

            if (bg != null && targetSprite != null)
            {
                bg.sprite = targetSprite;
            }
        }

        private Sprite GetWinnerSpriteByIndex(int colorIndex)
        {
            return colorIndex switch
            {
                0 => winnerRedSprite,
                1 => winnerBlueSprite,
                2 => winnerGreenSprite,
                _ => winnerYellowSprite
            };
        }

        private int ResolvePlayerColorIndex(PlayerMatchResultSnapshot player)
        {
            if (playerColorIndexByClient.TryGetValue(player.ClientId, out int idx))
            {
                return idx;
            }

            if (!string.IsNullOrEmpty(player.PlayerId) &&
                playerColorIndexById.TryGetValue(player.PlayerId, out int idxById))
            {
                return idxById;
            }

            // Fallback: đọc trực tiếp từ CurrentRoomState nếu chưa kịp cache
            var roomState = roomClientController != null ? roomClientController.CurrentRoomState : null;
            if (roomState != null && roomState.Players != null)
            {
                for (int i = 0; i < roomState.Players.Length; i++)
                {
                    var rp = roomState.Players[i];
                    if (rp != null && (rp.ClientId == player.ClientId ||
                        (!string.IsNullOrEmpty(player.PlayerId) && rp.PlayerId == player.PlayerId)))
                    {
                        return i;
                    }
                }
            }

            return 0;
        }

        private void RenderWinner(MatchResultSnapshot snapshot)
        {
            if (snapshot.CurrentGameMode == GameMode.FFA)
            {
                if (tableWinner != null)
                {
                    tableWinner.SetActive(true);
                }

                if (winnerSlot == null)
                {
                    Debug.LogWarning("[RESULT UI] winnerSlot is null in MatchResultUI!");
                    return;
                }

                PlayerMatchResultSnapshot[] results = snapshot.PlayerMatchResultSnapshots;

                if (results == null || results.Length == 0)
                {
                    winnerSlot.Clear();
                    return;
                }

                PlayerMatchResultSnapshot winner = results[0];

                int colorIndex = ResolvePlayerColorIndex(winner);
                ApplyWinnerBoardSprite(GetWinnerSpriteByIndex(colorIndex));

                winnerSlot.gameObject.SetActive(true);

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
                Debug.Log($"[RESULT UI] RenderWinner SUCCESS | Winner={playerName} | Score={winner.Score} | ColorIndex={colorIndex}");
                return;
            }

            if (snapshot.CurrentGameMode == GameMode.TEAM_2V2)
            {
                if (tableWinner != null)
                {
                    tableWinner.SetActive(true);
                }

                Sprite winnerBoardSprite = snapshot.WinningTeam switch
                {
                    PlayerTeam.TEAM_A => winnerRedSprite,
                    PlayerTeam.TEAM_B => winnerBlueSprite,
                    _ => winnerYellowSprite
                };
                ApplyWinnerBoardSprite(winnerBoardSprite);

                Sprite winnerTeamAvatar = snapshot.WinningTeam switch
                {
                    PlayerTeam.TEAM_A => teamAAvatarSprite,
                    PlayerTeam.TEAM_B => teamBAvatarSprite,
                    _ => null
                };

                if (winnerSlot != null)
                {
                    winnerSlot.gameObject.SetActive(true);

                    winnerSlot.SetTeamWinner(
                        snapshot.WinningTeam,
                        winnerTeamAvatar
                    );
                }

                Debug.Log(
                    $"[TEAM WINNER] " +
                    $"Winner={snapshot.WinningTeam} | " +
                    $"TeamA={snapshot.TeamAScore} | " +
                    $"TeamB={snapshot.TeamBScore}"
                );
            }
        }

        private void CachePlayerColorIndices(RoomStateSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Players == null || snapshot.Players.Length == 0)
                return;

            playerColorIndexByClient.Clear();
            playerColorIndexById.Clear();

            for (int i = 0; i < snapshot.Players.Length; i++)
            {
                var p = snapshot.Players[i];
                if (p == null) continue;

                playerColorIndexByClient[p.ClientId] = i;
                if (!string.IsNullOrEmpty(p.PlayerId))
                {
                    playerColorIndexById[p.PlayerId] = i;
                }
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
                    CachePlayerColorIndices(snapshot);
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
                case RoomState.LOBBY:
                    ClientSceneManager.Instance.ShowLobby();
                    break;
            }
        }

        private void HandleMainMenuClicked()
        {
            AudioManager.Instance?.StopAllResultAudio();
            hasPlayedResultAudio = false;
            AudioManager.Instance?.PlayButtonClick();
            if (roomClientController == null)
                return;
            if (mainMenuButton != null) mainMenuButton.interactable = false;
            roomClientController.LeaveRoom();
        }

        private void HandleRoomLeft()
        {
            AudioManager.Instance?.StopAllResultAudio();
            hasPlayedResultAudio = false;
            ClientSceneManager.Instance.ShowRoomMenu();
        }

        private void HandleReturnToLobbyClicked()
        {
            AudioManager.Instance?.StopAllResultAudio();
            hasPlayedResultAudio = false;
            AudioManager.Instance?.PlayButtonClick();
            if (roomClientController == null) return;

            if (lobbyButton != null) lobbyButton.interactable = false;
            if (playAgainButton != null) playAgainButton.interactable = false;

            roomClientController.ReturnToLobby();
        }

        private void PlayResultAudio(MatchResultSnapshot snapshot)
        {
            if (hasPlayedResultAudio)
                return;

            hasPlayedResultAudio = true;

            ulong localClientId = 0;
            if (roomClientController != null && roomClientController.TryGetLocalClientId(out ulong cid))
            {
                localClientId = cid;
            }
            else if (NetworkManager.Singleton != null)
            {
                localClientId = NetworkManager.Singleton.LocalClientId;
            }

            bool isWinner = false;
            if (snapshot.PlayerMatchResultSnapshots != null)
            {
                foreach (var p in snapshot.PlayerMatchResultSnapshots)
                {
                    if (p.ClientId == localClientId)
                    {
                        if (snapshot.CurrentGameMode == GameMode.TEAM_2V2)
                        {
                            isWinner = snapshot.WinningTeam != PlayerTeam.NONE && p.PlayerTeam == snapshot.WinningTeam;
                        }
                        else
                        {
                            isWinner = p.Rank == 1;
                        }
                        break;
                    }
                }
            }

            if (isWinner)
            {
                AudioManager.Instance?.PlayWinMusic();
                AudioManager.Instance?.PlayFirework();
            }
            else
            {
                AudioManager.Instance?.PlayLoseMusic();
            }
        }

        private void HandleReturnToLobbyAccepted()
        {
            Debug.Log("[PLAY AGAIN] Server accepted. Opening lobby.");
            hasReturnedToLobby = true;
            ClientSceneManager.Instance.ShowLobby();
        }

        private void EnsureCoinRewardReferences()
        {
            if (coinRewardBanner == null && endGamePanel != null)
            {
                Transform bannerTrans = endGamePanel.transform.Find("reward-coin")
                    ?? transform.Find("Canvas_EndGame/Panel/reward-coin")
                    ?? transform.Find("Panel/reward-coin");
                if (bannerTrans != null)
                {
                    coinRewardBanner = bannerTrans.gameObject;
                }
            }

            if (coinRewardBanner != null && coinRewardText == null)
            {
                coinRewardText = coinRewardBanner.GetComponentInChildren<TextMeshProUGUI>(true);
            }
        }

        private void RenderCoinReward(MatchResultSnapshot snapshot)
        {
            EnsureCoinRewardReferences();

            if (coinRewardBanner == null || coinRewardText == null)
            {
                Debug.LogWarning("[RESULT UI] coinRewardBanner hoặc coinRewardText chưa được gán.");
                return;
            }

            ulong localClientId = 0;
            if (roomClientController != null && roomClientController.TryGetLocalClientId(out ulong cid))
            {
                localClientId = cid;
            }
            else if (NetworkManager.Singleton != null)
            {
                localClientId = NetworkManager.Singleton.LocalClientId;
            }

            int myRank = 4;
            if (snapshot.PlayerMatchResultSnapshots != null)
            {
                foreach (var p in snapshot.PlayerMatchResultSnapshots)
                {
                    if (p.ClientId == localClientId)
                    {
                        myRank = p.Rank;
                        break;
                    }
                }
            }

            var config = ApiClient != null && ApiClient.CachedRewardsConfig != null
                ? ApiClient.CachedRewardsConfig
                : new MatchRewardsConfigDto();

            int rewardCoins;
            if (snapshot.CurrentGameMode == GameMode.TEAM_2V2)
            {
                if (snapshot.WinningTeam == PlayerTeam.NONE)
                {
                    rewardCoins = config.twoVsTwoDraw;
                }
                else
                {
                    rewardCoins = myRank == 1 ? config.twoVsTwoWin : config.twoVsTwoLose;
                }
            }
            else
            {
                rewardCoins = myRank switch
                {
                    1 => config.rank1,
                    2 => config.rank2,
                    3 => config.rank3,
                    _ => config.rankDefault
                };
            }

            coinRewardText.text = $"+{rewardCoins}";
            coinRewardBanner.SetActive(true);

            Debug.Log($"[RESULT UI] Đã hiển thị thưởng coin cho LocalClientId={localClientId} (Rank #{myRank}): +{rewardCoins} coin (Nguồn .env Backend)");
        }
    }
}
