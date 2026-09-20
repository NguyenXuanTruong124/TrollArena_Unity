using TMPro;
using TrollArena.Client.Network;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class MatchTimerUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text matchTimerText;
        private RoomClientController roomClientController;
        private NetworkTimeProvider networkTimeProvider;

        private double matchEndTime;

        private bool hasMatchEndTime;

        private void OnEnable()
        {
            if(RoomClientController.Instance == null) return;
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
        }

        private void OnDisable()
        {
            if (RoomClientController.Instance != null)
            {
                roomClientController.RoomStateChanged -= HandleRoomStateChanged;
            }
        }

        private void HandleRoomStateChanged(RoomStateSnapshot roomStateSnapshot)
        {
            if (roomStateSnapshot.MatchEndTime > 0)
            {
                matchEndTime = roomStateSnapshot.MatchEndTime;
                hasMatchEndTime= true;
            }
        }

        private void Update()
        {
            if (!hasMatchEndTime) return;
            if (!networkTimeProvider.TryGetCurrentServerTime(out double currentServerTime)) 
            {
                return;
            }
            double remainingTime = matchEndTime - currentServerTime;
            if(remainingTime > 0)
            {
                int seconds = Mathf.CeilToInt((float)remainingTime);
                int minutes = seconds / 60;
                int secondsLeft = seconds % 60;
                matchTimerText.text = $"{minutes:00}:{secondsLeft:00}";
            } else
            {
                matchTimerText.text = "00:00";
            }
        }
    }
}
