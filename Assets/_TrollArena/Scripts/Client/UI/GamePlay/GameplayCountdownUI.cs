
using System.Collections;
using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Gameplay;
using TrollArena.Client.Network;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class GameplayCountdownUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private GameObject playerPanel;

        [Header("Map Controller")]
        [SerializeField] private GameplayMapController gameplayMapController;

        private RoomClientController roomClientController;
        private NetworkTimeProvider networkTimeProvider;

        private double matchStartTime;
        private bool isFinished;
        private bool hasPlayedCountdown;

        private void OnEnable()
        {
            roomClientController = RoomClientController.Instance;
            networkTimeProvider = NetworkTimeProvider.Instance;

            if (roomClientController == null ||
                networkTimeProvider == null)
            {
                Debug.LogError(
                    "[COUNTDOWN] Missing RoomClientController or NetworkTimeProvider."
                );
                return;
            }

            if (!roomClientController.TryGetMatchStartTime(out matchStartTime))
            {
                Debug.LogError("[COUNTDOWN] MatchStartTime unavailable.");
                return;
            }

            isFinished = false;
            hasPlayedCountdown = false;

            if (playerPanel != null)
                playerPanel.SetActive(false);

            if (gameplayMapController != null)
                gameplayMapController.SetMapVisible(false);
        }

        private void Update()
        {
            if (isFinished ||
                roomClientController == null ||
                networkTimeProvider == null)
                return;

            if (!networkTimeProvider.TryGetCurrentServerTime(
                    out double currentServerTime))
                return;

            double remainingTime = matchStartTime - currentServerTime;

            if (remainingTime > 0)
            {
                if (!hasPlayedCountdown)
                {
                    hasPlayedCountdown = true;
                    AudioManager.Instance?.PlayCountdown();
                }

                countdownText.text =
                    Mathf.CeilToInt((float)remainingTime).ToString();

                return;
            }

            isFinished = true;
            countdownText.text = "GO";

            if (playerPanel != null)
                playerPanel.SetActive(true);

            if (gameplayMapController != null)
                gameplayMapController.SetMapVisible(true);

            StartCoroutine(HideCountdownAfterDelay());
        }

        private IEnumerator HideCountdownAfterDelay()
        {
            yield return new WaitForSeconds(1f);
            gameObject.SetActive(false);
        }
    }
}
