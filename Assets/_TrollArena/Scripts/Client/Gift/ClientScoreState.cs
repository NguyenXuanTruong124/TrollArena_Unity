using System;
using System.Collections.Generic;
using TrollArena.Client.Audio;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Player;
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
            int newScore = playerScoreSnapshot.TotalScore;
            bool hasPreviousScore = carriedScore.TryGetValue(clientId, out int previousScore);
            carriedScore[clientId] = newScore;
            if (NetworkManager.Singleton != null &&
        clientId == NetworkManager.Singleton.LocalClientId &&
        hasPreviousScore &&
        newScore > previousScore)
            {
                AudioManager.Instance?.PlayGiftDeposit();
            }
            //if (carriedScore.ContainsKey(playerScoreSnapshot.ClientId))
            //{
            //    carriedScore[playerScoreSnapshot.ClientId] = playerScoreSnapshot.TotalScore;
            //}
            //else
            //{
            //    carriedScore.TryAdd(playerScoreSnapshot.ClientId, playerScoreSnapshot.TotalScore);
            //}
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
