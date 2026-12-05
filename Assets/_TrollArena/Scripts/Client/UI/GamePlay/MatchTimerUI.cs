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
        private RoomClientController roomClientController;
        private NetworkTimeProvider networkTimeProvider;
        private double matchEndTime;
        private bool hasMatchEndTime;
        private int lastTickSecond = -1;

        private void OnEnable()
        {
            Debug.Log($"[MATCH TIMER] ENABLE | Object={gameObject.name}");
            lastTickSecond = -1;
            if (RoomClientController.Instance == null) return;
            roomClientController = RoomClientController.Instance;
            if(NetworkTimeProvider.Instance == null) return;
            networkTimeProvider = NetworkTimeProvider.Instance;
            roomClientController.RoomStateChanged += HandleRoomStateChanged;
            if(!roomClientController.TryGetMatchEndTime(out double matchEndTime))
            {
                return;
            }
            this.matchEndTime = matchEndTime;
            hasMatchEndTime = true;
            if (matchTimerText != null && matchTimerText.gameObject != null)
            {
                matchTimerText.gameObject.SetActive(true);
            }
        }

        private void OnDisable()
        {
            Debug.Log($"[MATCH TIMER] DISABLE | Object={gameObject.name}");
            lastTickSecond = -1;
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= HandleRoomStateChanged;
            }
            if (matchTimerText != null && matchTimerText.gameObject != null)
            {
                matchTimerText.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            Debug.Log($"[MATCH TIMER] DESTROY | Object={gameObject.name}");
        }

        private void HandleRoomStateChanged(RoomStateSnapshot roomStateSnapshot)
        {
            if (roomStateSnapshot.MatchEndTime > 0)
            {
                matchEndTime = roomStateSnapshot.MatchEndTime;
                hasMatchEndTime = true;
            }
        }

        private void Update()
        {
            if (!hasMatchEndTime)
            {
                return;
            }

            if (networkTimeProvider == null)
            {
                return;
            }

            if (!networkTimeProvider.TryGetCurrentServerTime(
                out double currentServerTime))
            {
                return;
            }

            double remainingTime = matchEndTime - currentServerTime;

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
