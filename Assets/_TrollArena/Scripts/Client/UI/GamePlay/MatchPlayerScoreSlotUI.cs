using TMPro;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class MatchPlayerScoreSlotUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text clientIdText;
        [SerializeField] private TMP_Text scoreText;

        public void SetRankText(int rank)
        {
            if (rankText == null) return;
            rankText.text = rank.ToString();
        }

        public void SetClientIdText(ulong clientId)
        {
            if (clientIdText == null) return;
            clientIdText.text = clientId.ToString();
        }

        public void SetScoreText(int score)
        {
            if (scoreText == null) return;
            scoreText.text = score.ToString();
        }

        public void SetResult(
            ulong clientId,
            int score,
            int rank)
        {
            SetClientIdText(clientId);
            SetScoreText(score);
            SetRankText(rank);
        }
        public void Clear()
        {
            if (clientIdText != null)
                clientIdText.text = string.Empty;

            if (scoreText != null)
                scoreText.text = string.Empty;

            gameObject.SetActive(false);
        }
    }
}