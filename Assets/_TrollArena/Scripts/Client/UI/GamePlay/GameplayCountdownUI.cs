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
        private bool isInitialized;
        private bool isFinished;
        private bool hasPlayedCountdown;

        public bool CanShowMatchTimer { get; private set; }

        private void OnEnable()
        {
            isInitialized = false;
            isFinished = false;
            hasPlayedCountdown = false;
            CanShowMatchTimer = false;
            matchStartTime = 0;
        }

        private bool TryInitializeCountdown()
        {
            roomClientController = RoomClientController.Instance;
            networkTimeProvider = NetworkTimeProvider.Instance;

            if (roomClientController == null || networkTimeProvider == null) return false;
            if (countdownText == null) return false;

            RoomStateSnapshot room = roomClientController.CurrentRoomState;

            if (room == null || string.IsNullOrEmpty(room.MatchSessionId)) return false;
            if (!networkTimeProvider.TryGetCurrentServerTime(out double currentServerTime)) return false;

            if (room.RoomState == RoomState.IN_MATCH)
            {
                SkipCountdown();
                return true;
            }

            if (room.RoomState != RoomState.STARTING) return false;
            if (!roomClientController.TryGetMatchStartTime(out matchStartTime)) return false;
            if (matchStartTime <= 0 || double.IsNaN(matchStartTime) || double.IsInfinity(matchStartTime)) return false;

            isInitialized = true;

            countdownText.gameObject.SetActive(true);

            if (playerPanel != null)
            {
                playerPanel.SetActive(false);
            }

            if (gameplayMapController != null)
            {
                gameplayMapController.SetMapVisible(false);
            }

            return true;
        }

        private void Update()
        {
            if (isFinished) return;

            if (!isInitialized && !TryInitializeCountdown()) return;
            if (isFinished) return;

            if (!networkTimeProvider.TryGetCurrentServerTime(out double currentServerTime)) return;

            double remainingTime = matchStartTime - currentServerTime;

            if (remainingTime > 0)
            {
                if (!hasPlayedCountdown)
                {
                    hasPlayedCountdown = true;
                    AudioManager.Instance?.PlayCountdown();
                }

                countdownText.text = Mathf.CeilToInt((float)remainingTime).ToString();
                return;
            }

            FinishCountdown();
        }

        private void FinishCountdown()
        {
            isFinished = true;
            countdownText.text = "GO";

            ShowGameplay();

            StartCoroutine(HideCountdownAfterDelay());
        }

        private void SkipCountdown()
        {
            isInitialized = true;
            isFinished = true;

            countdownText.gameObject.SetActive(true);

            ShowGameplay();

            CanShowMatchTimer = true;

            gameObject.SetActive(false);
        }

        private void ShowGameplay()
        {
            if (playerPanel != null)
            {
                playerPanel.SetActive(true);
            }

            if (gameplayMapController != null)
            {
                gameplayMapController.SetMapVisible(true);
            }
        }

        private IEnumerator HideCountdownAfterDelay()
        {
            yield return new WaitForSecondsRealtime(1f);

            CanShowMatchTimer = true;

            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
        }
    }
}