
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Network;

namespace TrollArena.Client.UI
{
    public class ReconnectUIController : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject overlay;

        [Header("Texts")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text attemptText;

        [Header("Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button returnMenuButton;

        [Header("Countdown Colors")]
        [SerializeField]
        private Color normalColor =
            new Color32(255, 241, 214, 255);

        [SerializeField]
        private Color warningColor =
            new Color32(255, 100, 100, 255);

        private void Awake()
        {
            overlay.SetActive(false);

            retryButton.onClick.AddListener(OnRetryClicked);
            returnMenuButton.onClick.AddListener(OnReturnMenuClicked);
        }

        private void Update()
        {
            var manager = ClientReconnectManager.Instance;

            bool visible =
                manager != null &&
                manager.IsReconnectUIVisible;

            if (overlay.activeSelf != visible)
            {
                overlay.SetActive(visible);
            }

            if (!visible)
                return;

            UpdateTitle(manager);
            UpdateCountdown(manager);
            UpdateStatus(manager);
            UpdateButtons(manager);
        }

        private void UpdateTitle(ClientReconnectManager manager)
        {
            titleText.text = manager.IsAutomaticReconnecting
                ? "CONNECTION LOST"
                : "REJOINING MATCH";
        }

        private void UpdateCountdown(ClientReconnectManager manager)
        {
            int seconds = Mathf.CeilToInt(
                manager.RemainingSeconds
            );

            int minutes = seconds / 60;
            int remaining = seconds % 60;

            countdownText.text =
                $"{minutes:00}:{remaining:00}";

            countdownText.color = seconds <= 10
                ? warningColor
                : normalColor;
        }

        private void UpdateStatus(ClientReconnectManager manager)
        {
            switch (manager.State)
            {
                case ClientReconnectState.Disconnected:
                    statusText.text =
                        "Connection interrupted...";
                    break;

                case ClientReconnectState.Reconnecting:
                    statusText.text =
                        "Connecting to server...";
                    break;

                case ClientReconnectState.WaitingToRetry:
                    int retrySeconds = Mathf.CeilToInt(
                        manager.RetryRemainingSeconds
                    );

                    statusText.text =
                        $"Retrying in {retrySeconds}s...";
                    break;

                case ClientReconnectState.Synchronizing:
                    statusText.text =
                        "Restoring your character...";
                    break;

                default:
                    statusText.text = "Please wait...";
                    break;
            }

            attemptText.gameObject.SetActive(
                manager.IsAutomaticReconnecting
            );

            attemptText.text =
                $"Attempt {Mathf.Max(1, manager.CurrentAttempt)}";
        }

        private void UpdateButtons(ClientReconnectManager manager)
        {
            retryButton.interactable = manager.CanRetryNow;
            returnMenuButton.interactable = true;
        }

        private void OnRetryClicked()
        {
            ClientReconnectManager.Instance?.RetryNow();
        }

        private void OnReturnMenuClicked()
        {
            ClientReconnectManager.Instance?.ReturnToMenu();
        }

        private void OnDestroy()
        {
            if (retryButton != null)
                retryButton.onClick.RemoveListener(OnRetryClicked);

            if (returnMenuButton != null)
                returnMenuButton.onClick.RemoveListener(
                    OnReturnMenuClicked
                );
        }
    }
}
