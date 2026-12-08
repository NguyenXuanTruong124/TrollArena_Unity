using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrollArena.Client.Network;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;

namespace TrollArena.Client.UI.MatchHistory
{
    /// <summary>
    /// Điều khiển riêng biệt màn hình Chi tiết trận đấu (MATCH DETAILS)
    /// </summary>
    public class MatchDetailsUIController : MonoBehaviour
    {
        public static MatchDetailsUIController Instance { get; private set; }

        [Header("Top Summary References (Header_Columns)")]
        [Tooltip("Ảnh hiển thị chế độ chơi (Kéo ImageMode vào đây)")]
        [SerializeField] private Image modeImage;

        [Tooltip("Ảnh hiển thị kết quả WIN / LOSE (Kéo Image_result vào đây)")]
        [SerializeField] private Image resultImage;

        [Tooltip("Ảnh hiển thị thứ hạng của bản thân (Kéo Image_Rank vào đây)")]
        [SerializeField] private Image rankImage;

        [Tooltip("Text điểm số đạt được (Kéo Score_Text vào đây)")]
        [SerializeField] private TextMeshProUGUI scoreText;

        [Tooltip("Text ngày thi đấu (Kéo Text_Date/Text (TMP) vào đây)")]
        [SerializeField] private TextMeshProUGUI dateText;

        [Tooltip("Tên map từ bản ghi trận đấu")]
        [SerializeField] private TextMeshProUGUI mapText;
        [SerializeField] private TextMeshProUGUI rankText;

        [Header("Grid & Rows Container")]
        [Tooltip("Vùng chứa các dòng người chơi (Kéo GridContainer vào đây)")]
        [SerializeField] private Transform gridContainer;

        [Tooltip("Prefab của 1 dòng người chơi (Kéo MatchPlayerDetailRow prefab vào đây)")]
        [SerializeField] private MatchPlayerDetailRowUI playerRowPrefab;

        [Header("Navigation Buttons")]
        [Tooltip("Nút mũi tên quay lại bảng lịch sử (Kéo Button_back vào đây)")]
        [SerializeField] private Button backButton;

        [Tooltip("Nút đóng popup (X - nếu có)")]
        [SerializeField] private Button closeButton;

        [Header("Mode Sprites")]
        [Tooltip("Ảnh FFA: 05_History_FFA")]
        [SerializeField] private Sprite ffaSprite;

        [Tooltip("Ảnh 2v2: 06_History_2v2")]
        [SerializeField] private Sprite twoVsTwoSprite;

        [Header("Result Sprites")]
        [Tooltip("Ảnh WIN: 07_History_Win")]
        [SerializeField] private Sprite winSprite;

        [Tooltip("Ảnh LOSE: 08_History_Lose")]
        [SerializeField] private Sprite loseSprite;

        [Header("Rank Sprites (#1 -> #4)")]
        [Tooltip("Ảnh #1: 23_Details_1st")]
        [SerializeField] private Sprite rank1Sprite;

        [Tooltip("Ảnh #2: 24_Details_2nd")]
        [SerializeField] private Sprite rank2Sprite;

        [Tooltip("Ảnh #3: 25_Details_3rd")]
        [SerializeField] private Sprite rank3Sprite;

        [Tooltip("Ảnh #4: 26_Details_4th")]
        [SerializeField] private Sprite rank4Sprite;

        public Sprite FFASprite => ffaSprite;
        public Sprite TwoVsTwoSprite => twoVsTwoSprite;
        public Sprite WinSprite => winSprite;
        public Sprite LoseSprite => loseSprite;
        public Sprite Rank1Sprite => rank1Sprite;
        public Sprite Rank2Sprite => rank2Sprite;
        public Sprite Rank3Sprite => rank3Sprite;
        public Sprite Rank4Sprite => rank4Sprite;

        private readonly List<MatchPlayerDetailRowUI> spawnedPlayerRows = new();
        private Action onBackCallback;
        private bool isOpening;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureButtonsAndRaycasts();

            // Cấu hình VerticalLayoutGroup: Không kéo dãn khoảng cách các dòng người chơi, xếp sát nhau từ trên xuống
            if (gridContainer != null && gridContainer.TryGetComponent<VerticalLayoutGroup>(out var vlg))
            {
                vlg.childForceExpandHeight = false;
                vlg.childAlignment = TextAnchor.UpperCenter;
            }

            if (gridContainer != null)
            {
                var existing = gridContainer.GetComponentsInChildren<MatchPlayerDetailRowUI>(true);
                foreach (var r in existing)
                {
                    if (r != null && !spawnedPlayerRows.Contains(r))
                    {
                        spawnedPlayerRows.Add(r);
                        r.gameObject.SetActive(false);
                    }
                }
            }

            // Mặc định ẩn khi mới vào game (chỉ ẩn nếu không phải đang được mở bởi Open())
            if (!isOpening)
            {
                gameObject.SetActive(false);
            }
        }

        private void EnsureButtonsAndRaycasts()
        {
            // 1. Tự động tìm Button_back nếu chưa gán trong Inspector
            if (backButton == null)
            {
                backButton = transform.Find("table/Button_back")?.GetComponent<Button>()
                          ?? transform.Find("Button_back")?.GetComponent<Button>()
                          ?? GetComponentInChildren<Button>(true);
            }

            if (backButton != null)
            {
                backButton.onClick.RemoveListener(HandleBackClicked);
                backButton.onClick.AddListener(HandleBackClicked);
            }

            // 2. Tự động tìm Button_close nếu có
            if (closeButton == null)
            {
                closeButton = transform.Find("table/Button_Close")?.GetComponent<Button>()
                           ?? transform.Find("Button_Close")?.GetComponent<Button>()
                           ?? transform.Find("table/Button_close")?.GetComponent<Button>();
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            // 3. Tắt RaycastTarget trên các ảnh trang trí (đặc biệt là 'background' hàng rào tuyết) để không chặn click vào Button_back
            Transform bgTransform = transform.Find("background");
            if (bgTransform != null && bgTransform.TryGetComponent<Image>(out var bgImage))
            {
                bgImage.raycastTarget = false;
            }

            Transform titleTransform = transform.Find("title");
            if (titleTransform != null && titleTransform.TryGetComponent<Image>(out var titleImg))
            {
                titleImg.raycastTarget = false;
            }
        }

        /// <summary>
        /// Mở bảng xem chi tiết trận đấu
        /// </summary>
        public void Open(MatchRecordData match, Action onBack = null)
        {
            AudioManager.Instance?.PlayPanelOpen();
            isOpening = true;
            onBackCallback = onBack;
            gameObject.SetActive(true);
            isOpening = false;

            if (TryGetComponent<RectTransform>(out var panelRect))
                panelRect.anchoredPosition = Vector2.zero;

            EnsureButtonsAndRaycasts();

            if (match == null) return;

            // 1. Cập nhật thanh tóm tắt phía trên (Header_Columns)
            bool is2v2 = string.Equals(match.gameMode, "2V2", StringComparison.OrdinalIgnoreCase);

            if (modeImage != null)
            {
                modeImage.sprite = is2v2 ? twoVsTwoSprite : ffaSprite;
            }

            if (resultImage != null)
            {
                resultImage.sprite = match.IsWin ? winSprite : loseSprite;
            }

            if (rankImage != null)
            {
                rankImage.sprite = match.MyRank switch
                {
                    1 => rank1Sprite,
                    2 => rank2Sprite,
                    3 => rank3Sprite,
                    _ => rank4Sprite
                };
            }

            if (scoreText != null) scoreText.text = match.MyScore.ToString();
            if (dateText != null) dateText.text = match.FormattedDate;
            if (mapText != null) mapText.text = "MAP: " + match.MapDisplayName;
            if (rankText != null)
            {
                rankText.text = "#" + match.MyRank;
                if (rankImage != null) rankImage.enabled = false;
            }

            // 2. Cập nhật danh sách người chơi (GridContainer)
            string currentUserId = AuthManager.Instance?.CurrentUser?.id ?? "";
            var players = new List<MatchPlayerRecordData>(match.players ?? new List<MatchPlayerRecordData>());
            if (is2v2)
            {
                // Gom 2 người đội thắng (#1) lên trên, 2 người đội thua (#2) xuống dưới; luôn giữ đồng đội đứng liền nhau
                players.Sort((a, b) =>
                {
                    int rankA = a.rank > 0 ? a.rank : 99;
                    int rankB = b.rank > 0 ? b.rank : 99;
                    int rankCompare = rankA.CompareTo(rankB);
                    if (rankCompare != 0) return rankCompare;

                    int teamOrderA = GetTeamSortOrder(a.team);
                    int teamOrderB = GetTeamSortOrder(b.team);
                    int teamCompare = teamOrderA.CompareTo(teamOrderB);
                    if (teamCompare != 0) return teamCompare;

                    return b.score.CompareTo(a.score);
                });
            }
            else
            {
                players.Sort((a, b) => (a.rank > 0 ? a.rank : 99).CompareTo(b.rank > 0 ? b.rank : 99));
            }
            int playerCount = players.Count;

            for (int i = 0; i < playerCount; i++)
            {
                MatchPlayerDetailRowUI row;
                if (i < spawnedPlayerRows.Count)
                {
                    row = spawnedPlayerRows[i];
                    row.gameObject.SetActive(true);
                }
                else
                {
                    if (playerRowPrefab == null || gridContainer == null) break;
                    row = Instantiate(playerRowPrefab, gridContainer);
                    spawnedPlayerRows.Add(row);
                }

                var p = players[i];
                bool isSelf = string.Equals(p.userId, currentUserId, StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(p.displayName, "YOU", StringComparison.OrdinalIgnoreCase);

                row.transform.SetSiblingIndex(i);
                row.Setup(p, isSelf, is2v2);
            }

            // Ẩn các dòng thừa nếu danh sách ít hơn
            for (int i = playerCount; i < spawnedPlayerRows.Count; i++)
            {
                spawnedPlayerRows[i].gameObject.SetActive(false);
            }
        }

        private void HandleBackClicked()
        {
            AudioManager.Instance?.PlayPanelClose();
            gameObject.SetActive(false);

            if (onBackCallback != null)
            {
                onBackCallback.Invoke();
            }
            else if (MatchHistoryUIController.Instance != null)
            {
                MatchHistoryUIController.Instance.gameObject.SetActive(true);
            }
            else
            {
                var historyController = FindFirstObjectByType<MatchHistoryUIController>(FindObjectsInactive.Include);
                if (historyController != null)
                {
                    historyController.gameObject.SetActive(true);
                }
            }
        }

        public void Close()
        {
            if (gameObject.activeSelf)
            {
                AudioManager.Instance?.PlayPanelClose();
            }
            gameObject.SetActive(false);
        }

        private static int GetTeamSortOrder(string team)
        {
            if (string.IsNullOrEmpty(team)) return 99;
            string normalized = team.Trim().ToLowerInvariant();
            if (normalized == "red" || normalized == "team_a") return 0;
            if (normalized == "blue" || normalized == "team_b") return 1;
            return 99;
        }
    }
}

