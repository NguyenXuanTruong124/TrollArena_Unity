
using System.Collections;
using System.Collections.Generic;
using TrollArena.Client.Gift;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Player;
using TrollArena.Shared.Room;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class MatchScoreUI : MonoBehaviour
    {
        [Header("Score Slots")]
        [SerializeField] private MatchPlayerScoreSlotUI[] matchPlayerScoreSlotUIs;
        [SerializeField] private MatchTeamScoreSlotUI[] matchTeamScoreSlotUIs;

        [Header("Containers")]
        [SerializeField] private GameObject playerScoreContainer;
        [SerializeField] private GameObject teamScoreContainer;

        [Header("Score State")]
        [SerializeField] private ClientScoreState clientScoreState;

        private RoomClientController roomClientController;

        private readonly Dictionary<ulong, MatchPlayerScoreSlotUI> matchPlayers = new();
        private readonly Dictionary<PlayerTeam, MatchTeamScoreSlotUI> teamPlayers = new();

        private readonly Dictionary<ulong, int> playerScores = new();
        private readonly Dictionary<ulong, int> initialOrder = new();

        private bool initMap;
        [Header("Ranking Animation")]
        [SerializeField] private float firstSlotY = -15f;
        [SerializeField] private float slotHeight = 111f;
        [SerializeField] private float slotSpacing = 0f;
        [SerializeField] private float moveDuration = 0.4f;

        [SerializeField]
        private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private uint rankingEpoch;
        private uint teamRankingEpoch;
        private Coroutine rankingCoroutine;
        private Coroutine teamRankingCoroutine;

        private Vector2 teamFirstPosition;
        private Vector2 teamSecondPosition;

        private bool teamPositionsCached;
        private string lastReconnectScoreBlock;

        private void CancelReconnectRankingAnimations()
        {
            rankingEpoch++; teamRankingEpoch++;
            if (rankingCoroutine != null) StopCoroutine(rankingCoroutine);
            if (teamRankingCoroutine != null) StopCoroutine(teamRankingCoroutine);
            rankingCoroutine = teamRankingCoroutine = null;
        }
        private List<ulong> CurrentPlayerRanking()
        {
            var ranking = new List<ulong>(matchPlayers.Keys);
            ranking.Sort((a, b) => {
                int result = playerScores[b].CompareTo(playerScores[a]);
                return result != 0 ? result : initialOrder[a].CompareTo(initialOrder[b]);
            });
            return ranking;
        }
        public bool RefreshReconnectScores(RoomStateSnapshot room, Dictionary<ulong, int> scores,
            Dictionary<PlayerTeam, int> teams)
        {
            if (!isActiveAndEnabled)
                return ReconnectScoreBlocked("ScoreUIInactive");

            if (room?.Players == null)
                return ReconnectScoreBlocked("RoomPlayersMissing");

            if (scores == null || teams == null)
                return ReconnectScoreBlocked("ScoreDataMissing");

            if (playerScoreContainer == null)
                return ReconnectScoreBlocked("PlayerScoreContainerMissing");

            if (teamScoreContainer == null)
                return ReconnectScoreBlocked("TeamScoreContainerMissing");
            CancelReconnectRankingAnimations();
            if (room.GameMode == GameMode.FFA)
            {
                if (matchPlayerScoreSlotUIs == null)
                    return ReconnectScoreBlocked("PlayerSlotsMissing");

                if (room.Players.Length > matchPlayerScoreSlotUIs.Length)
                    return ReconnectScoreBlocked(
                        $"NotEnoughSlots Players={room.Players.Length}" +
                        $" Slots={matchPlayerScoreSlotUIs.Length}"
                    );

                var ids = new HashSet<ulong>();

                foreach (var member in room.Players)
                {
                    if (member == null)
                        return ReconnectScoreBlocked("RoomMemberNull");

                    if (string.IsNullOrEmpty(member.PlayerId))
                        return ReconnectScoreBlocked("PlayerIdMissing");

                    if (!ids.Add(member.ClientId))
                        return ReconnectScoreBlocked(
                            $"DuplicateClientId={member.ClientId}"
                        );
                }

                for (int i = 0; i < room.Players.Length; i++)
                {
                    var slot = matchPlayerScoreSlotUIs[i];

                    if (slot == null)
                        return ReconnectScoreBlocked($"SlotMissing Index={i}");

                    if (!slot.HasReconnectPresentation)
                        return ReconnectScoreBlocked(
                            $"SlotPresentationMissing Index={i} Name={slot.name}"
                        );

                    if (slot.GetComponent<RectTransform>() == null)
                        return ReconnectScoreBlocked(
                            $"SlotRectTransformMissing Index={i}"
                        );
                }
                var oldOrder = new Dictionary<string, int>();
                foreach (var pair in matchPlayers)
                    if (pair.Value != null && pair.Value.CurrentPlayerId != null && initialOrder.TryGetValue(pair.Key, out int order))
                        oldOrder[pair.Value.CurrentPlayerId] = order;
                InitializePlayerSlots(room);
                foreach (var member in room.Players)
                {
                    if (oldOrder.TryGetValue(member.PlayerId, out int order)) initialOrder[member.ClientId] = order;
                    playerScores[member.ClientId] = scores.TryGetValue(member.ClientId, out int score) ? score : 0;
                }
                var ranking = CurrentPlayerRanking();
                for (int i = 0; i < ranking.Count; i++)
                {
                    //var slot = matchPlayers[ranking[i]];
                    //slot.SetScoreText(playerScores[ranking[i]]); slot.SetRankText(i + 1);
                    ulong clientId = ranking[i];

                    var slot = matchPlayers[clientId];

                    int playerNumber = initialOrder[clientId] + 1;

                    slot.SetScoreText(playerScores[clientId]);
                    slot.SetRankText(playerNumber);
                    var rect = slot.GetComponent<RectTransform>();
                    rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, firstSlotY - i * (slotHeight + slotSpacing));
                    slot.transform.SetSiblingIndex(i);
                    if (slot.CurrentClientId != ranking[i])
                    {
                        return ReconnectScoreBlocked(
                            $"SlotClientIdMismatch Index={i}" +
                            $" Expected={ranking[i]}" +
                            $" Actual={slot.CurrentClientId}"
                        );
                    }

                    if (!slot.IsReconnectScoreReady(
                        playerScores[clientId], playerNumber))
                    {
                        return ReconnectScoreBlocked(
                            $"SlotScoreOrRankMismatch Index={i}" +
                            $" ExpectedScore={playerScores[clientId]}" +
                            $" ExpectedRank={playerNumber}"
                        );
                    }

                    float expectedY =
                        firstSlotY - i * (slotHeight + slotSpacing);

                    if (!Mathf.Approximately(
                        rect.anchoredPosition.y, expectedY))
                    {
                        return ReconnectScoreBlocked(
                            $"SlotPositionMismatch Index={i}" +
                            $" Expected={expectedY}" +
                            $" Actual={rect.anchoredPosition.y}"
                        );
                    }
                }
                initMap = true;

                if (matchPlayers.Count != room.Players.Length)
                    return ReconnectScoreBlocked("PlayerCountMismatch");

                if (rankingCoroutine != null)
                    return ReconnectScoreBlocked("RankingAnimationPending");

                if (lastReconnectScoreBlock != null)
                {
                    Debug.Log("[RECONNECT-SCORE][READY]");
                    lastReconnectScoreBlock = null;
                }

                return true;
            }
            if (room.GameMode != GameMode.TEAM_2V2 || matchTeamScoreSlotUIs == null || matchTeamScoreSlotUIs.Length < 2) return false;
            for (int i = 0; i < 2; i++)
                if (matchTeamScoreSlotUIs[i] == null || !matchTeamScoreSlotUIs[i].HasReconnectPresentation ||
                    matchTeamScoreSlotUIs[i].GetComponent<RectTransform>() == null) return false;
            InitializeTeamSlots(room);
            teams.TryGetValue(PlayerTeam.TEAM_A, out int a); teams.TryGetValue(PlayerTeam.TEAM_B, out int b);
            teamPlayers[PlayerTeam.TEAM_A].SetTeamScore(a); teamPlayers[PlayerTeam.TEAM_B].SetTeamScore(b);
            var rectA = teamPlayers[PlayerTeam.TEAM_A].GetComponent<RectTransform>();
            var rectB = teamPlayers[PlayerTeam.TEAM_B].GetComponent<RectTransform>();
            rectA.anchoredPosition = a >= b ? teamFirstPosition : teamSecondPosition;
            rectB.anchoredPosition = a >= b ? teamSecondPosition : teamFirstPosition;
            initMap = true;
            return teamPlayers.Count == 2 && teamRankingCoroutine == null &&
                teamPlayers[PlayerTeam.TEAM_A].IsReconnectScoreReady(PlayerTeam.TEAM_A, a) &&
                teamPlayers[PlayerTeam.TEAM_B].IsReconnectScoreReady(PlayerTeam.TEAM_B, b) &&
                rectA.anchoredPosition == (a >= b ? teamFirstPosition : teamSecondPosition) &&
                rectB.anchoredPosition == (a >= b ? teamSecondPosition : teamFirstPosition);
        }

        private void OnEnable()
        {
            if (clientScoreState == null)
            {
                clientScoreState = FindFirstObjectByType<ClientScoreState>();
            }

            if (clientScoreState != null)
            {
                clientScoreState.ScoreChanged -= MapPlayerScore;
                clientScoreState.ScoreChanged += MapPlayerScore;
                clientScoreState.TeamScoreChanged -= MapTeamScore;
                clientScoreState.TeamScoreChanged += MapTeamScore;
            }

            roomClientController = RoomClientController.Instance;

            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= MapPlayerSlot;
                roomClientController.RoomStateChanged += MapPlayerSlot;
                MapPlayerSlot(roomClientController.CurrentRoomState);
            }

            RequestInitialScoreSync();
        }

        private void Start()
        {
            RequestInitialScoreSync();
        }

        private void RequestInitialScoreSync()
        {
            if (clientScoreState == null)
            {
                clientScoreState = FindFirstObjectByType<ClientScoreState>();
                if (clientScoreState != null)
                {
                    clientScoreState.ScoreChanged -= MapPlayerScore;
                    clientScoreState.ScoreChanged += MapPlayerScore;
                    clientScoreState.TeamScoreChanged -= MapTeamScore;
                    clientScoreState.TeamScoreChanged += MapTeamScore;
                }
            }

            var bridge = FindFirstObjectByType<GiftNetworkBridge>();
            if (bridge != null && bridge.IsSpawned)
            {
                bridge.RequestScoreSyncRpc();
                Debug.Log("[SCORE UI] Requested initial score sync from server.");
            }
        }

        private void OnDisable()
        {
            CancelReconnectRankingAnimations();
            if (clientScoreState != null)
            {
                clientScoreState.ScoreChanged -= MapPlayerScore;
                clientScoreState.TeamScoreChanged -= MapTeamScore;
            }

            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= MapPlayerSlot;
            }
            if (rankingCoroutine != null)
            {
                StopCoroutine(rankingCoroutine);
                rankingCoroutine = null;
            }
            if (teamRankingCoroutine != null)
            {
                StopCoroutine(teamRankingCoroutine);
                teamRankingCoroutine = null;
            }
            initMap = false;

            matchPlayers.Clear();
            teamPlayers.Clear();
            playerScores.Clear();
            initialOrder.Clear();
        }

        private void MapPlayerSlot(RoomStateSnapshot roomStateSnapshot)
        {
            if (roomStateSnapshot == null || roomStateSnapshot.Players == null || roomStateSnapshot.Players.Length == 0)
                return;

            if (!initMap)
            {
                if (roomStateSnapshot.GameMode == GameMode.FFA)
                {
                    InitializePlayerSlots(roomStateSnapshot);
                }
                else if (roomStateSnapshot.GameMode == GameMode.TEAM_2V2)
                {
                    InitializeTeamSlots(roomStateSnapshot);
                }
                else
                {
                    return;
                }

                initMap = true;

                if (clientScoreState != null)
                {
                    if (roomStateSnapshot.GameMode == GameMode.FFA)
                    {
                        MapPlayerScore(clientScoreState.CarriedScore);
                    }
                    else if (roomStateSnapshot.GameMode == GameMode.TEAM_2V2)
                    {
                        MapTeamScore(clientScoreState.TeamScores);
                    }
                }
            }
            else
            {
                // Khi phòng đã khởi tạo bảng điểm nhưng có người chơi đổi ClientId (ví dụ Rejoin):
                // Cập nhật lại mapping ClientId theo PlayerId
                bool mappingChanged = false;
                if (roomStateSnapshot.GameMode == GameMode.FFA)
                {
                    foreach (RoomPlayerSnapshot playerSnapshot in roomStateSnapshot.Players)
                    {
                        ulong newClientId = playerSnapshot.ClientId;
                        string targetPlayerId = playerSnapshot.PlayerId;

                        // Tìm trong matchPlayers xem có slot nào ứng với PlayerId này
                        ulong oldClientIdKey = ulong.MaxValue;
                        MatchPlayerScoreSlotUI matchedSlot = null;

                        foreach (var kvp in matchPlayers)
                        {
                            if (kvp.Value != null && kvp.Value.CurrentPlayerId == targetPlayerId)
                            {
                                oldClientIdKey = kvp.Key;
                                matchedSlot = kvp.Value;
                                break;
                            }
                        }

                        if (matchedSlot != null && oldClientIdKey != newClientId)
                        {
                            clientScoreState?.RebindScoreIdentity(oldClientIdKey, newClientId);
                            matchPlayers.Remove(oldClientIdKey);
                            matchPlayers[newClientId] = matchedSlot;

                            if (playerScores.TryGetValue(oldClientIdKey, out int s))
                            {
                                playerScores.Remove(oldClientIdKey);
                                playerScores[newClientId] = s;
                            }
                            if (initialOrder.TryGetValue(oldClientIdKey, out int o))
                            {
                                initialOrder.Remove(oldClientIdKey);
                                initialOrder[newClientId] = o;
                            }

                            matchedSlot.SetClientIdText(newClientId);
                            ulong localClientId = GetLocalClientId();
                            matchedSlot.SetGlow(newClientId == localClientId);

                            Debug.Log($"[SCORE UI] Remapped player '{targetPlayerId}': ClientId {oldClientIdKey} -> {newClientId}");
                            mappingChanged = true;
                        }
                    }

                    if (mappingChanged && clientScoreState != null)
                    {
                        RequestInitialScoreSync();
                        MapPlayerScore(clientScoreState.CarriedScore);
                    }
                }
            }
        }

        private ulong GetLocalClientId()
        {
            if (roomClientController != null && roomClientController.TryGetLocalClientId(out ulong clientId))
            {
                return clientId;
            }
            if (Unity.Netcode.NetworkManager.Singleton != null)
            {
                return Unity.Netcode.NetworkManager.Singleton.LocalClientId;
            }
            return ulong.MaxValue;
        }

        private void InitializePlayerSlots(RoomStateSnapshot roomStateSnapshot)
        {
            playerScoreContainer.SetActive(true);
            teamScoreContainer.SetActive(false);

            matchPlayers.Clear();
            playerScores.Clear();
            initialOrder.Clear();

            ulong localClientId = GetLocalClientId();
            int index = 0;

            foreach (RoomPlayerSnapshot playerSnapshot in roomStateSnapshot.Players)
            {
                if (index >= matchPlayerScoreSlotUIs.Length)
                    break;

                ulong clientId = playerSnapshot.ClientId;
                MatchPlayerScoreSlotUI slot = matchPlayerScoreSlotUIs[index];

                matchPlayers.Add(clientId, slot);

                playerScores.Add(clientId, 0);
                initialOrder.Add(clientId, index);
                slot.gameObject.SetActive(true);
                slot.SetPlayerInfo(playerSnapshot.PlayerId, playerSnapshot.AvatarId);
                slot.SetClientIdText(clientId);
                slot.SetScoreText(0);
                slot.SetRankText(index + 1);
                slot.SetGlow(clientId == localClientId);
                
                RectTransform rect = slot.GetComponent<RectTransform>();

                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, firstSlotY - index * (slotHeight + slotSpacing));
                slot.transform.SetSiblingIndex(index);

                index++;
            }

            for (int i = index; i < matchPlayerScoreSlotUIs.Length; i++)
            {
                matchPlayerScoreSlotUIs[i].gameObject.SetActive(false);
            }
        }

        private void InitializeTeamSlots(RoomStateSnapshot roomStateSnapshot)
        {
            playerScoreContainer.SetActive(false);
            teamScoreContainer.SetActive(true);

            teamPlayers.Clear();
            MatchTeamScoreSlotUI teamASlot = matchTeamScoreSlotUIs[0];

            MatchTeamScoreSlotUI teamBSlot = matchTeamScoreSlotUIs[1];
            RectTransform rectA =
        teamASlot.GetComponent<RectTransform>();

            RectTransform rectB =
                teamBSlot.GetComponent<RectTransform>();

            if (!teamPositionsCached)
            {
                teamFirstPosition = rectA.anchoredPosition;
                teamSecondPosition = rectB.anchoredPosition;

                teamPositionsCached = true;
            }

            rectA.anchoredPosition = teamFirstPosition;
            rectB.anchoredPosition = teamSecondPosition;

            teamPlayers.Add(PlayerTeam.TEAM_A, teamASlot);
            teamPlayers.Add(PlayerTeam.TEAM_B, teamBSlot);

            teamASlot.SetTeamText(PlayerTeam.TEAM_A);
            teamASlot.SetTeamScore(0);

            teamBSlot.SetTeamText(PlayerTeam.TEAM_B);
            teamBSlot.SetTeamScore(0);

            // Bật Glow cho Team của Local Player
            ulong localClientId = GetLocalClientId();
            PlayerTeam localTeam = PlayerTeam.NONE;

            if (roomStateSnapshot != null && roomStateSnapshot.Players != null)
            {
                foreach (RoomPlayerSnapshot player in roomStateSnapshot.Players)
                {
                    if (player.ClientId == localClientId)
                    {
                        localTeam = player.PlayerTeam;
                        break;
                    }
                }
            }

            teamASlot.SetGlow(localTeam == PlayerTeam.TEAM_A);
            teamBSlot.SetGlow(localTeam == PlayerTeam.TEAM_B);
        }

        private void MapPlayerScore(Dictionary<ulong, int> scores)
        {
            if (scores == null || !initMap) return;

            foreach (var player in matchPlayers)
            {
                ulong clientId = player.Key;
                MatchPlayerScoreSlotUI slot = player.Value;

                int score = scores.TryGetValue(clientId, out int value)
                    ? value
                    : 0;

                playerScores[clientId] = score;

                slot.SetScoreText(score);
            }

            UpdatePlayerRanking();
        }

        private void UpdatePlayerRanking()
        {
            List<ulong> ranking = new(matchPlayers.Keys);

            ranking.Sort((a, b) =>
            {
                int result = playerScores[b].CompareTo(playerScores[a]);

                return result != 0
                    ? result
                    : initialOrder[a].CompareTo(initialOrder[b]);
            });

            // Dừng animation cũ để nhận thứ hạng mới.
            if (rankingCoroutine != null)
            {
                StopCoroutine(rankingCoroutine);
                rankingCoroutine = null;
            }

            rankingCoroutine = StartCoroutine(
                AnimateRanking(ranking, ++rankingEpoch)
            );
        }

        private void MapTeamScore(Dictionary<PlayerTeam, int> teamScores)
        {
            if (teamScores == null || teamScores.Count <= 0 || !initMap) return;
            foreach (var entry in teamPlayers)
            {
                PlayerTeam team = entry.Key;
                MatchTeamScoreSlotUI slot = entry.Value;

                int score = teamScores.TryGetValue(
                    team, out int value)
                    ? value
                    : 0;

                slot.SetTeamScore(score);
            }

            UpdateTeamRanking(teamScores);
        }
        private void UpdateTeamRanking(
    Dictionary<PlayerTeam, int> teamScores)
        {
            if (!teamPlayers.ContainsKey(PlayerTeam.TEAM_A) ||
                !teamPlayers.ContainsKey(PlayerTeam.TEAM_B))
            {
                return;
            }

            teamScores.TryGetValue(
                PlayerTeam.TEAM_A, out int scoreA);

            teamScores.TryGetValue(
                PlayerTeam.TEAM_B, out int scoreB);

            bool teamAFirst = scoreA >= scoreB;

            if (teamRankingCoroutine != null)
            {
                StopCoroutine(teamRankingCoroutine);
                teamRankingCoroutine = null;
            }

            teamRankingCoroutine = StartCoroutine(
                AnimateTeamRanking(teamAFirst, ++teamRankingEpoch)
            );
        }
        private IEnumerator AnimateTeamRanking(bool teamAFirst, uint epoch)
        {
            if (epoch != teamRankingEpoch) yield break;
            RectTransform rectA =
                teamPlayers[PlayerTeam.TEAM_A]
                .GetComponent<RectTransform>();

            RectTransform rectB =
                teamPlayers[PlayerTeam.TEAM_B]
                .GetComponent<RectTransform>();

            Vector2 startA = rectA.anchoredPosition;
            Vector2 startB = rectB.anchoredPosition;

            Vector2 targetA = teamAFirst
                ? teamFirstPosition
                : teamSecondPosition;

            Vector2 targetB = teamAFirst
                ? teamSecondPosition
                : teamFirstPosition;

            float elapsed = 0f;

            while (elapsed < moveDuration && epoch == teamRankingEpoch)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(
                    elapsed / moveDuration);

                float easedT = moveCurve.Evaluate(t);

                rectA.anchoredPosition = Vector2.Lerp(
                    startA, targetA, easedT);

                rectB.anchoredPosition = Vector2.Lerp(
                    startB, targetB, easedT);

                yield return null;
            }

            if (epoch != teamRankingEpoch) yield break;
            rectA.anchoredPosition = targetA;
            rectB.anchoredPosition = targetB;

            teamRankingCoroutine = null;
        }
        private IEnumerator AnimateRanking(List<ulong> ranking, uint epoch)
        {
            if (epoch != rankingEpoch) yield break;
            Dictionary<RectTransform, Vector2> startPositions = new();
            Dictionary<RectTransform, Vector2> targetPositions = new();

            float step = slotHeight + slotSpacing;

            for (int i = 0; i < ranking.Count; i++)
            {
                MatchPlayerScoreSlotUI slot = matchPlayers[ranking[i]];
                //slot.SetRankText(i + 1);
                RectTransform rect = slot.GetComponent<RectTransform>();

                startPositions[rect] = rect.anchoredPosition;

                // Hạng 1 nằm trên cùng, hạng sau nằm thấp dần.
                targetPositions[rect] = new Vector2(rect.anchoredPosition.x, firstSlotY - i * step);
            }

            float elapsed = 0f;

            while (elapsed < moveDuration && epoch == rankingEpoch)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / moveDuration);
                float easedT = moveCurve.Evaluate(t);

                foreach (var entry in targetPositions)
                {
                    RectTransform rect = entry.Key;

                    rect.anchoredPosition = Vector2.Lerp(
                        startPositions[rect],
                        entry.Value,
                        easedT
                    );
                }

                yield return null;
            }

            if (epoch != rankingEpoch) yield break;
            foreach (var entry in targetPositions)
            {
                entry.Key.anchoredPosition = entry.Value;
            }

            rankingCoroutine = null;
        }
        private bool ReconnectScoreBlocked(string reason)
        {
            if (lastReconnectScoreBlock != reason)
            {
                lastReconnectScoreBlock = reason;

                Debug.LogWarning(
                    $"[RECONNECT-SCORE][BLOCKED] {reason}"
                );
            }

            return false;
        }
    }
}
