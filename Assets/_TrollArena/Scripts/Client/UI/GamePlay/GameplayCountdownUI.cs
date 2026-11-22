using System.Collections;
using TMPro;
using TrollArena.Client.Network;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class GameplayCountdownUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text countdownText;
        private RoomClientController roomClientController;
        private NetworkTimeProvider networkTimeProvider;
        [SerializeField] private GameObject playerPanel;
        private double matchStartTime;
        private bool isFinished;
        [SerializeField] private GameObject map;
        private void OnEnable()
        {
            if (RoomClientController.Instance == null) return;
            roomClientController = RoomClientController.Instance;
            if (NetworkTimeProvider.Instance == null) return;
            networkTimeProvider = NetworkTimeProvider.Instance;
            if(!roomClientController.TryGetMatchStartTime(out double matchStartTime))
            {
                return;
            }
            this.matchStartTime = matchStartTime;
            isFinished = false;
            if (playerPanel != null) playerPanel.SetActive(false);
            if (map != null) map.SetActive(false);
        }

        private void Update()
        {
            if (isFinished || networkTimeProvider == null) return;
            bool tryGetServerTime = networkTimeProvider.TryGetCurrentServerTime(out double currentServerTime);
            if (!tryGetServerTime) return;
            double remainingTime = matchStartTime - currentServerTime;
            if (remainingTime > 0) 
            {
                if (countdownText != null)
                    countdownText.text = Mathf.Ceil((float)remainingTime).ToString();
            }
            if(remainingTime <= 0)
            {
                isFinished = true;
                if (countdownText != null)
                    countdownText.text = "GO";
                StartCoroutine(HideCountdownAfterDelay());
                if (playerPanel != null) playerPanel.SetActive(true);
                if (map != null) map.SetActive(true);
            }
        }

        private IEnumerator HideCountdownAfterDelay()
        {
            yield return new WaitForSeconds(1f);
            gameObject.SetActive(false);
        }

    }
}
