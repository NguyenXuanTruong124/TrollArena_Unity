using System;
using TrollArena.Shared.Result;
using UnityEngine;

namespace TrollArena.Client.Result
{
    public class ClientMatchResultState : MonoBehaviour
    {
        private MatchResultSnapshot currentMatchResult;
        public MatchResultSnapshot CurrentMatchResult => currentMatchResult;

        private bool hasMatchResult;
        public bool HasMatchResult => hasMatchResult;

        public event Action<MatchResultSnapshot> MatchResultChanged;

        private void OnEnable()
        {
            MatchResultNetworkBridge.MatchResultReceived += UpdateMatchResult;
        }

        private void OnDisable()
        {
            MatchResultNetworkBridge.MatchResultReceived -= UpdateMatchResult;
        }

        private void UpdateMatchResult(MatchResultSnapshot snapshot)
        {
            currentMatchResult = snapshot;
            hasMatchResult = true;

            Debug.Log(
                $"[MATCH RESULT] Received | " +
                $"Mode={snapshot.CurrentGameMode} | " +
                $"Players={snapshot.PlayerMatchResultSnapshots?.Length ?? 0} | " +
                $"TeamA={snapshot.TeamAScore} | " +
                $"TeamB={snapshot.TeamBScore} | " +
                $"WinnerTeam={snapshot.WinningTeam}"
            );
            Debug.Log(
    $"[CLIENT RESULT STATE] Received | " +
    $"Players={snapshot.PlayerMatchResultSnapshots?.Length ?? 0}"
);
            MatchResultChanged?.Invoke(currentMatchResult);
        }

        public void Clear()
        {
            currentMatchResult = default;
            hasMatchResult = false;
        }
    }
}