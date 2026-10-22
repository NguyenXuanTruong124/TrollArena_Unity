using UnityEngine;

namespace Capstone.Gameplay
{
    /// <summary>
    /// Per-player data. Lives on the Reiny prefab instance.
    /// Score is mutated only through MatchState.ReportScore so there is a single
    /// authoritative path to swap for a networked one later.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerState : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "Reiny";
        [Tooltip("0-3. Drives the player colour family (Red / Blue / Green / Gold).")]
        [SerializeField, Range(0, 3)] private int playerIndex = 0;
        [Tooltip("Local-only prototype. Multiplayer will drive this from ownership.")]
        [SerializeField] private bool isLocal = true;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [Tooltip("Per second while sprinting. 20/s => ~5s of continuous sprint.")]
        [SerializeField] private float runDrainPerSecond = 20f;
        [Tooltip("Per second once regen starts. Deliberately slower than the drain.")]
        [SerializeField] private float regenPerSecond = 14f;
        [Tooltip("Quiet period after sprinting before regen begins.")]
        [SerializeField] private float regenDelay = 1.0f;
        [Tooltip("Stamina must climb back to this before sprint is allowed again.")]
        [SerializeField] private float resumeThreshold = 25f;

        public string DisplayName => displayName;
        public int PlayerIndex => playerIndex;
        public bool IsLocal => isLocal;
        public int Score { get; private set; }

        public float MaxStamina => maxStamina;
        public float Stamina { get; private set; }
        public float StaminaNormalised => maxStamina <= 0f ? 0f : Mathf.Clamp01(Stamina / maxStamina);
        /// <summary>False after a full depletion until stamina recovers past the resume threshold.</summary>
        public bool CanSprint { get; private set; } = true;
        public bool IsExhausted => !CanSprint;

        /// <summary>Last thing picked up — drives the HUD item slot and the pickup toast.</summary>
        public string LastPickupName { get; private set; } = "";
        public float LastPickupTime { get; private set; } = -999f;

        private float _regenAt;

        private void Awake()
        {
            Stamina = maxStamina;
        }

        private void Start()
        {
            if (MatchState.Instance != null) MatchState.Instance.RegisterPlayer(this);
        }

        private void OnDestroy()
        {
            if (MatchState.Instance != null) MatchState.Instance.UnregisterPlayer(this);
        }

        /// <summary>Called by MatchState only. Returns the new total.</summary>
        internal int ApplyScoreDelta(int delta)
        {
            Score += delta;
            if (Score < 0) Score = 0;
            return Score;
        }

        internal void NotePickup(string itemName)
        {
            LastPickupName = itemName;
            LastPickupTime = Time.time;
        }

        /// <summary>
        /// Drive from the movement controller each frame.
        /// Returns true if sprinting is actually permitted this frame.
        /// </summary>
        public bool TickStamina(bool wantsSprint, bool isMoving, float dt)
        {
            bool sprinting = wantsSprint && isMoving && CanSprint && Stamina > 0f;

            if (sprinting)
            {
                Stamina -= runDrainPerSecond * dt;
                _regenAt = Time.time + regenDelay;

                if (Stamina <= 0f)
                {
                    Stamina = 0f;
                    CanSprint = false;      // forced back to walk until recovered
                    sprinting = false;
                }
            }
            else if (Time.time >= _regenAt && Stamina < maxStamina)
            {
                Stamina = Mathf.Min(maxStamina, Stamina + regenPerSecond * dt);
                if (!CanSprint && Stamina >= resumeThreshold) CanSprint = true;
            }

            return sprinting;
        }

        public Color PlayerColor =>
            UI.HudTheme.PlayerColors[Mathf.Clamp(playerIndex, 0, UI.HudTheme.PlayerColors.Length - 1)];
    }
}
