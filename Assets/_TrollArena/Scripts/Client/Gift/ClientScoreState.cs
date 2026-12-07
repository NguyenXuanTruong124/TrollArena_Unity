using System;
using System.Collections.Generic;
using TrollArena.Client.Audio;
using TrollArena.Client.Network;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Player;
using TrollArena.Shared.Room;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Gift
{
    public class ClientScoreState : MonoBehaviour
    {
        private Dictionary<ulong, int> carriedScore = new();
        public Dictionary<ulong, int> CarriedScore => carriedScore;
        Dictionary<PlayerTeam, int> teamScores = new();
        public Dictionary<PlayerTeam, int> TeamScores => teamScores;
        public event Action<Dictionary<ulong, int>> ScoreChanged;
        public event Action<Dictionary<PlayerTeam, int>> TeamScoreChanged;

        private string replayOperation;
        private ulong replayRevision;
        public bool ReconnectReady { get; private set; }
        private string lastScorePresentationBlock;
        public bool ApplyReconnectSnapshot(ReconnectResult result)
        {
            string key = result.MatchSessionId + ":" + result.RequestId + ":" + result.ConnectionGeneration;
            if (key == replayOperation && result.SynchronizationRevision < replayRevision) return false;
            if (key == replayOperation && result.SynchronizationRevision == replayRevision) return true;
            if (result.ScoreClientIds == null || result.Scores == null || result.ScoreClientIds.Length != result.Scores.Length) return false;
            var replacement = new Dictionary<ulong, int>();
            for (int i = 0; i < result.Scores.Length; i++)
                if (!replacement.TryAdd(result.ScoreClientIds[i], result.Scores[i])) return false;
            // Live reliable updates received after the room-channel baseline supersede that baseline.
            foreach (var id in result.ScoreClientIds)
                if (GiftNetworkBridge.TryGetScoreAfter(id, result.SynchronizationRevision, out int current))
                    replacement[id] = current;
            int teamA = GiftNetworkBridge.TryGetTeamScoreAfter(PlayerTeam.TEAM_A, result.SynchronizationRevision, out int a) ? a : result.TeamAScore;
            int teamB = GiftNetworkBridge.TryGetTeamScoreAfter(PlayerTeam.TEAM_B, result.SynchronizationRevision, out int b) ? b : result.TeamBScore;
            carriedScore.Clear();
            foreach (var pair in replacement) carriedScore.Add(pair.Key, pair.Value);
            teamScores.Clear();
            if (result.GameMode == TrollArena.Shared.Room.GameMode.TEAM_2V2)
            {
                teamScores[PlayerTeam.TEAM_A] = teamA;
                teamScores[PlayerTeam.TEAM_B] = teamB;
            }
            replayOperation = key; replayRevision = result.SynchronizationRevision;
            ReconnectReady = false;
            return true;
        }
        public void RebindScoreIdentity(ulong oldClientId, ulong newClientId)
        {
            if (oldClientId == newClientId) return;
            if (GiftNetworkBridge.TryGetScoreAfter(newClientId, 0, out int current)) carriedScore[newClientId] = current;
            else if (!carriedScore.ContainsKey(newClientId) && carriedScore.TryGetValue(oldClientId, out int previous))
                carriedScore[newClientId] = previous;
            carriedScore.Remove(oldClientId);
        }
        public bool RefreshReconnectPresentation()
        {
            ReconnectReady = false;

            var room = TrollArena.Shared.Room
                .RoomClientController.Instance?.CurrentRoomState;

            var hud = FindFirstObjectByType<
                TrollArena.Client.UI.MatchScoreUI>();

            string reason = room == null
                ? "RoomStateMissing"
                : hud == null
                    ? "MatchScoreUIMissing"
                    : null;

            if (reason != null)
            {
                if (lastScorePresentationBlock != reason)
                {
                    lastScorePresentationBlock = reason;

                    Debug.LogWarning(
                        $"[RECONNECT-SCORE][BLOCKED] {reason}"
                    );
                }

                return false;
            }

            lastScorePresentationBlock = null;

            return ReconnectReady = hud.RefreshReconnectScores(
                room,
                carriedScore,
                teamScores
            );
        }
        private void OnEnable()
        {
            GiftNetworkBridge.ScoreUpdated += UpdateScore;
            GiftNetworkBridge.TeamScoreUpdated += UpdateTeamScore;
        }

        private void OnDisable()
        {
            GiftNetworkBridge.ScoreUpdated -= UpdateScore;
            GiftNetworkBridge.TeamScoreUpdated -= UpdateTeamScore;
        }

        private void UpdateScore(PlayerScoreSnapshot playerScoreSnapshot)
        {
            if (playerScoreSnapshot == null) return;
            ulong clientId = playerScoreSnapshot.ClientId;
            var roster = RoomClientController.Instance?.CurrentRoomState?.Players;
            if (roster != null && !System.Array.Exists(roster, player => player != null && player.ClientId == clientId)) return;
            int newScore = playerScoreSnapshot.TotalScore;
            bool hasPreviousScore = carriedScore.TryGetValue(clientId, out int previousScore);
            carriedScore[clientId] = newScore;
            if (NetworkManager.Singleton != null &&
        clientId == NetworkManager.Singleton.LocalClientId &&
        !(ClientReconnectManager.Instance?.InputSuspended ?? false) &&
        hasPreviousScore &&
        newScore > previousScore)
            {
                AudioManager.Instance?.PlayGiftDeposit();
            }
            ScoreChanged?.Invoke(carriedScore);
        }

        private void UpdateTeamScore(TeamScoreSnapshot teamScoreSnapshot)
        {
            if(teamScoreSnapshot.Team == PlayerTeam.NONE) return;
            if (teamScores.ContainsKey(teamScoreSnapshot.Team))
            {
                teamScores[teamScoreSnapshot.Team] = teamScoreSnapshot.Score;
            } else
            {
                teamScores.Add(teamScoreSnapshot.Team, teamScoreSnapshot.Score);
            }
            TeamScoreChanged?.Invoke(teamScores);
        }
    }
}
