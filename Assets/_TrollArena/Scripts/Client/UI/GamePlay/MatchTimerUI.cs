using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Network;
using TrollArena.Shared.Network;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class MatchTimerUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI matchTimerText;
        [SerializeField] private GameplayCountdownUI countdownUI;

        private RoomClientController roomClientController;
        private NetworkTimeProvider networkTimeProvider;

        private double matchEndTime;
        private bool hasMatchEndTime;
        private int lastTickSecond = -1;

        private void OnEnable()
        {
            lastTickSecond = -1;
            hasMatchEndTime = false;
            matchEndTime = 0;

            BindDependencies();
        }

        private void BindDependencies()
        {
            if (roomClientController != RoomClientController.Instance)
            {
                if (roomClientController != null)
                {
                    roomClientController.RoomStateChanged -= HandleRoomStateChanged;
                }

                roomClientController = RoomClientController.Instance;

                if (roomClientController != null)
                {
                    roomClientController.RoomStateChanged += HandleRoomStateChanged;
                }

                hasMatchEndTime = false;
                matchEndTime = 0;
            }

            networkTimeProvider = NetworkTimeProvider.Instance;

            if (roomClientController == null) return;

            if (roomClientController.TryGetMatchEndTime(out double endTime))
            {
                matchEndTime = endTime;
                hasMatchEndTime = true;
            }
        }

        private void OnDisable()
        {
            lastTickSecond = -1;
            hasMatchEndTime = false;

            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= HandleRoomStateChanged;
            }

            roomClientController = null;
            networkTimeProvider = null;
        }

        private void HandleRoomStateChanged(RoomStateSnapshot roomStateSnapshot)
        {
            matchEndTime = roomStateSnapshot != null ? roomStateSnapshot.MatchEndTime : 0;
            hasMatchEndTime = matchEndTime > 0;
        }

        private void Update()
        {
            if (countdownUI == null || !countdownUI.CanShowMatchTimer) return;

            BindDependencies();

            if (!hasMatchEndTime || networkTimeProvider == null) return;
            if (roomClientController == null) return;

            RoomStateSnapshot room = roomClientController.CurrentRoomState;

            if (room == null) return;
            if (room.RoomState != RoomState.IN_MATCH && room.RoomState != RoomState.ENDED) return;

            if (!networkTimeProvider.TryGetCurrentServerTime(out double currentServerTime)) return;

            double remainingTime = matchEndTime - currentServerTime;

            if (matchTimerText != null && !matchTimerText.gameObject.activeSelf)
            {
                matchTimerText.gameObject.SetActive(true);
            }

            if (remainingTime > 0)
            {
                int seconds = Mathf.CeilToInt((float)remainingTime);
                int minutes = seconds / 60;
                int secondsLeft = seconds % 60;

                if (matchTimerText != null)
                {
                    matchTimerText.text = $"{minutes:00}:{secondsLeft:00}";
                }

                if (seconds <= 10 && seconds != lastTickSecond)
                {
                    lastTickSecond = seconds;
                    AudioManager.Instance?.PlayTimerTick();
                }
            }
            else
            {
                if (matchTimerText != null)
                {
                    matchTimerText.text = "00:00";
                }
            }
        }
    }
}