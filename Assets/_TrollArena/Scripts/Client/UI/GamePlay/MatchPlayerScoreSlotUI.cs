using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Profile;

namespace TrollArena.Client.UI
{
    public class MatchPlayerScoreSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text clientIdText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private Image avatarImage;
        [SerializeField] private AvatarDatabaseSO avatarDatabase;

        private void Awake()
        {
            AutoFindComponents();
        }

        private void Reset()
        {
            AutoFindComponents();
        }

        private void AutoFindComponents()
        {
            if (nameText == null)
            {
                Transform foundName = transform.Find("Name");
                if (foundName != null) nameText = foundName.GetComponent<TMP_Text>();
                else if (clientIdText != null) nameText = clientIdText;
            }

            if (avatarImage == null)
            {
                Transform foundAva = transform.Find("Avatar");
                if (foundAva != null) avatarImage = foundAva.GetComponent<Image>();
            }

            if (scoreText == null)
            {
                Transform foundScore = transform.Find("Score");
                if (foundScore != null) scoreText = foundScore.GetComponent<TMP_Text>();
            }

            if (rankText == null)
            {
                Transform foundRank = transform.Find("number_01");
                if (foundRank == null) foundRank = transform.Find("Rank");
                if (foundRank != null) rankText = foundRank.GetComponent<TMP_Text>();
            }
        }

        public void SetPlayerInfo(string playerName, string avatarId)
        {
            AutoFindComponents();

            if (nameText != null)
            {
                nameText.text = !string.IsNullOrEmpty(playerName) ? playerName : "Player";
            }
            else if (clientIdText != null)
            {
                clientIdText.text = !string.IsNullOrEmpty(playerName) ? playerName : "Player";
            }

            if (avatarImage != null)
            {
                AvatarDatabaseSO db = avatarDatabase != null ? avatarDatabase : AvatarDatabaseSO.Instance;
                if (db != null)
                {
                    Sprite s = db.GetAvatarSprite(avatarId, AvatarType.Circle);
                    if (s != null)
                    {
                        avatarImage.sprite = s;
                        avatarImage.gameObject.SetActive(true);
                    }
                }
            }
        }

        public void SetRankText(int rank)
        {
            if (rankText == null) return;
            rankText.text = rank.ToString();
        }

        public void SetClientIdText(ulong clientId)
        {
            if (clientIdText != null && clientIdText != nameText)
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
            if (clientIdText != null && clientIdText != nameText)
                clientIdText.text = string.Empty;

            if (nameText != null)
                nameText.text = string.Empty;

            if (scoreText != null)
                scoreText.text = string.Empty;

            gameObject.SetActive(false);
        }
    }
}