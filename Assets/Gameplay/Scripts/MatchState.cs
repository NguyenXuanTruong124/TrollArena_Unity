using System;
using System.Collections.Generic;
using UnityEngine;

namespace Capstone.Gameplay
{
    /// <summary>
    /// Match-level state: timer and the registry of players.
    /// Deliberately split from PlayerState so per-player data stays per-player —
    /// that is the seam multiplayer will need later. This class owns nothing
    /// player-specific beyond the registry.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class MatchState : MonoBehaviour
    {
        public static MatchState Instance { get; private set; }

        [Header("Match")]
        [SerializeField] private float matchDuration = 180f;
        [SerializeField] private bool autoStart = true;

        public float TimeRemaining { get; private set; }
        public bool IsRunning { get; private set; }
        public bool HasEnded { get; private set; }

        private readonly List<PlayerState> _players = new List<PlayerState>();
        public IReadOnlyList<PlayerState> Players => _players;

        /// <summary>The player this client controls. Local-only for now; multiplayer will resolve ownership here.</summary>
        public PlayerState LocalPlayer { get; private set; }

        public event Action<PlayerState, int, int> ScoreChanged; // player, delta, newTotal
        public event Action<PlayerState, Collectible> Collected;
        public event Action MatchEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            TimeRemaining = matchDuration;
        }

        private void Start()
        {
            if (autoStart) StartMatch();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void StartMatch()
        {
            TimeRemaining = matchDuration;
            IsRunning = true;
            HasEnded = false;
        }

        public void RegisterPlayer(PlayerState p)
        {
            if (p == null || _players.Contains(p)) return;
            _players.Add(p);
            if (p.IsLocal && LocalPlayer == null) LocalPlayer = p;
        }

        public void UnregisterPlayer(PlayerState p)
        {
            _players.Remove(p);
            if (LocalPlayer == p) LocalPlayer = null;
        }

        /// <summary>Routed through the match so scoring stays authoritative in one place.</summary>
        public void ReportScore(PlayerState p, int delta, Collectible source)
        {
            if (p == null || HasEnded) return;
            int total = p.ApplyScoreDelta(delta);
            ScoreChanged?.Invoke(p, delta, total);
            if (source != null) Collected?.Invoke(p, source);
        }

        private void Update()
        {
            if (!IsRunning) return;
            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                IsRunning = false;
                HasEnded = true;
                MatchEnded?.Invoke();
            }
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int m = Mathf.FloorToInt(seconds / 60f);
            int s = Mathf.FloorToInt(seconds % 60f);
            return m.ToString("00") + ":" + s.ToString("00");
        }
    }
}
