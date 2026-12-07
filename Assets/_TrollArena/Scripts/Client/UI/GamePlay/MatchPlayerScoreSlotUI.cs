using TMPro;
using TrollArena.Client.Profile;
using TrollArena.Shared.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class MatchPlayerScoreSlotUI : MonoBehaviour
    {
        [Header("Player Display")]
        [Tooltip("Text hiển thị tên người chơi (Name hoặc Name_01)")]
        [SerializeField] private TMP_Text nameText;

        [Tooltip("Image hiển thị avatar người chơi (Avatar hoặc chính Image của Slot)")]
        [SerializeField] private Image avatarImage;

        [Header("Match Stats")]
        [Tooltip("Text hiển thị thứ hạng (number_01 hoặc Rank)")]
        [SerializeField] private TMP_Text rankText;

        [Tooltip("Text hiển thị điểm số (Score)")]
        [SerializeField] private TMP_Text scoreText;

        [Header("Database")]
        [Tooltip("ScriptableObject AvatarDatabase (nếu để trống script tự nạp từ Resources)")]
        [SerializeField] private AvatarDatabaseSO avatarDatabase;

        [Header("Glow")]
        [Tooltip("GameObject Glow phát sáng khi slot này thuộc về chính người chơi (Local Player)")]
        [SerializeField] private GameObject playerGlow;

        [HideInInspector]
        [SerializeField] private TMP_Text clientIdText;
        private Color defaultNameColor = Color.white;
        private bool nameColorCached;

        //public bool HasReconnectPresentation => scoreText != null && rankText != null;
        public bool HasReconnectPresentation
        {
            get
            {
                AutoFindComponents();

                return scoreText != null;
            }
        }
        public bool IsReconnectScoreReady(int score, int rank)
        {
            if (!HasReconnectPresentation)
                return false;

            if (scoreText.text != score.ToString())
                return false;

            if (rankText != null &&
                rankText.text != rank.ToString())
                return false;

            return true;
        }
        public string CurrentPlayerId { get; private set; }
        public ulong CurrentClientId { get; private set; }

        private static readonly Color TeamAColor = new Color32(207, 29, 38, 255);

        private static readonly Color TeamBColor = new Color32(0, 88, 239, 255);

        private void Awake()
        {
            AutoFindComponents();
            CacheDefaultNameColor();
        }

        private void Reset()
        {
            AutoFindComponents();
        }

        private void AutoFindComponents()
        {
            if (nameText == null)
            {
                // Nếu scene cũ đã kéo Name_01 vào clientIdText, tận dụng luôn
                if (clientIdText != null)
                {
                    nameText = clientIdText;
                }
                else
                {
                    Transform foundName = transform.Find("Name");
                    if (foundName == null) foundName = transform.Find("Name_01");
                    if (foundName == null)
                    {
                        foreach (Transform child in transform)
                        {
                            if (child.name.ToLower().Contains("name"))
                            {
                                foundName = child;
                                break;
                            }
                        }
                    }
                    if (foundName != null) nameText = foundName.GetComponent<TMP_Text>();
                }
            }

            if (avatarImage == null)
            {
                Transform foundAva = transform.Find("Avatar");
                if (foundAva != null) avatarImage = foundAva.GetComponent<Image>();
                else avatarImage = GetComponent<Image>(); // Trên Avatar_01, chính nó là Image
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

            if (playerGlow == null)
            {
                foreach (Transform child in transform)
                {
                    if (child.name.ToLower().Contains("glow"))
                    {
                        playerGlow = child.gameObject;
                        break;
                    }
                }
            }
        }

        public void SetGlow(bool isLocalPlayer)
        {
            AutoFindComponents();
            if (playerGlow != null)
            {
                playerGlow.SetActive(isLocalPlayer);
            }
        }

        public void SetPlayerInfo(string playerName, string avatarId)
        {
            CurrentPlayerId = playerName;
            AutoFindComponents();
            CacheDefaultNameColor();
            if (nameText != null)
            {
                nameText.text = !string.IsNullOrEmpty(playerName) ? playerName : "Player";
                nameText.color = defaultNameColor;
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
                        avatarImage.preserveAspect = true;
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
            CurrentClientId = clientId;
            if (clientIdText != null && clientIdText != nameText)
                clientIdText.text = clientId.ToString();
        }

        public void SetScoreText(int score)
        {
            if (scoreText == null) return;
            scoreText.text = score.ToString();
        }

        public void ApplyEndGameResultStyle(int score, bool is2v2)
        {
            AutoFindComponents();

            if (nameText != null)
            {
                nameText.fontStyle = FontStyles.Bold;
                nameText.enableAutoSizing = true;
                nameText.fontSizeMin = 18f;
                nameText.fontSizeMax = 26f;
                nameText.textWrappingMode = TextWrappingModes.NoWrap;
                nameText.overflowMode = TextOverflowModes.Ellipsis;
                nameText.alignment = TextAlignmentOptions.Center;
                nameText.color = is2v2
                    ? Color.white
                    : new Color32(75, 40, 16, 255); // Nâu đậm rõ nét trên nền kem FFA
            }

            if (scoreText != null)
            {
                scoreText.text = $"{score:N0} pts";
                scoreText.fontStyle = FontStyles.Bold;
                scoreText.enableAutoSizing = true;
                scoreText.fontSizeMin = 16f;
                scoreText.fontSizeMax = 22f;
                scoreText.textWrappingMode = TextWrappingModes.NoWrap;
                scoreText.overflowMode = TextOverflowModes.Ellipsis;
                scoreText.alignment = TextAlignmentOptions.Center;
                scoreText.color = is2v2
                    ? new Color32(255, 244, 196, 255) // Vàng kem sáng nổi bật trên nền Đỏ/Xanh 2vs2
                    : new Color32(138, 66, 12, 255);  // Nâu cam đậm phân tách rõ với tên trên nền kem FFA
            }
        }

        public void SetResult(
            ulong clientId,
            int score,
            int rank,
            string playerName = null,
            string avatarId = null)
        {
            SetClientIdText(clientId);
            SetScoreText(score);
            SetRankText(rank);
            if (!string.IsNullOrEmpty(playerName) || !string.IsNullOrEmpty(avatarId))
            {
                SetPlayerInfo(playerName, avatarId);
            }
        }
        public void SetTeamWinner(PlayerTeam team, Sprite teamAvatarSprite = null)
        {
            AutoFindComponents();
            CacheDefaultNameColor();

            if (avatarImage != null)
            {
                if (teamAvatarSprite != null)
                {
                    avatarImage.sprite = teamAvatarSprite;
                    avatarImage.preserveAspect = true;
                    avatarImage.gameObject.SetActive(true);
                }
                else if (avatarImage.gameObject != gameObject)
                {
                    avatarImage.gameObject.SetActive(false);
                }
            }

            if (nameText == null)
                return;

            nameText.color = Color.white;

            switch (team)
            {
                case PlayerTeam.TEAM_A:
                    nameText.text = "TEAM A";
                    break;

                case PlayerTeam.TEAM_B:
                    nameText.text = "TEAM B";
                    break;

                default:
                    nameText.text = "DRAW";
                    break;
            }
        }
        private void CacheDefaultNameColor()
        {
            if (nameColorCached || nameText == null)
                return;

            defaultNameColor = nameText.color;
            nameColorCached = true;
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