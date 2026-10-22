using UnityEngine;

namespace Capstone.Gameplay
{
    /// <summary>
    /// Generic pickup. Written once so the Notebook / Education Book / Winter
    /// Clothes Box can reuse it unchanged — only the prefab and the inspector
    /// values differ.
    ///
    /// Requires a trigger collider on the same GameObject.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Collectible : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "Mystery Christmas Box";
        [SerializeField] private int scoreValue = 25;

        [Header("Behaviour")]
        [Tooltip("Deactivate instead of Destroy so a respawner can reuse the instance later.")]
        [SerializeField] private bool deactivateOnPickup = true;
        [Tooltip("0 = no respawn. Seconds until the pickup reactivates.")]
        [SerializeField] private float respawnDelay = 0f;

        [Header("Temporary slice reward")]
        [Tooltip("Placeholder for the real buff/debuff table. Logs only for now.")]
        [SerializeField] private bool logTemporaryReward = true;

        public string DisplayName => displayName;
        public int ScoreValue => scoreValue;

        private Collider _trigger;
        private float _respawnAt = -1f;
        private bool _consumed;

        private void Awake()
        {
            _trigger = GetComponent<Collider>();
            if (_trigger == null)
                Debug.LogError("[Collectible] " + name + " has no Collider. Pickup cannot fire.", this);
            else if (!_trigger.isTrigger)
                Debug.LogWarning("[Collectible] " + name + " collider is not set to isTrigger.", this);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_consumed) return;

            // CharacterController sits on the player root; GetComponentInParent covers
            // the case where the trigger is entered by a child collider.
            var player = other.GetComponentInParent<PlayerState>();
            if (player == null) return;

            Collect(player);
        }

        private void Collect(PlayerState player)
        {
            _consumed = true;

            if (MatchState.Instance != null)
                MatchState.Instance.ReportScore(player, scoreValue, this);
            else
                Debug.LogWarning("[Collectible] No MatchState in scene; score not recorded.", this);

            player.NotePickup(displayName);

            if (logTemporaryReward)
                Debug.Log("[Collectible] " + player.DisplayName + " picked up '" + displayName +
                          "'  (+" + scoreValue + ")  — temporary slice reward; real buff/debuff table pending.");

            if (!deactivateOnPickup) return;

            if (respawnDelay > 0f)
            {
                // Keep the GameObject active so Update() still runs; hide it by
                // disabling the visuals and the trigger instead.
                _respawnAt = Time.time + respawnDelay;
                SetVisible(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void SetVisible(bool v)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = v;
            if (_trigger != null) _trigger.enabled = v;
        }

        private void Update()
        {
            if (_respawnAt > 0f && Time.time >= _respawnAt)
            {
                _respawnAt = -1f;
                _consumed = false;
                SetVisible(true);
            }
        }
    }
}
