using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Network;
using TrollArena.Client.Audio;

namespace TrollArena.Client.UI.MatchHistory
{
    /// <summary>
    /// Điều khiển riêng bảng Lịch sử đấu (MATCH HISTORY) và liên kết với MatchDetailsUIController
    /// </summary>
    public class MatchHistoryUIController : MonoBehaviour
    {
        public static MatchHistoryUIController Instance { get; private set; }

        [Header("Match History Panel Settings")]
        [Tooltip("Panel gốc của màn hình Match History (MatchHistoryPanel)")]
        [SerializeField] private GameObject matchHistoryPanel;

        [Tooltip("Vùng chứa các dòng lịch sử đấu (HistoryRowsContainer)")]
        [SerializeField] private Transform historyRowsContainer;

        [Tooltip("Prefab của 1 dòng lịch sử đấu (MatchHistoryRow)")]
        [SerializeField] private MatchHistoryRowUI historyRowPrefab;

        [Tooltip("Nút chuyển trang trước (<)")]
        [SerializeField] private Button prevPageButton;

        [Tooltip("Nút chuyển trang sau (>)")]
        [SerializeField] private Button nextPageButton;

        [Tooltip("Ba chấm chỉ báo: trang đầu, các trang giữa, trang cuối. Các ảnh dư sẽ được ẩn.")]
        [SerializeField] private Image[] pageDotImages;

        [Header("Page Dot Sprites")]
        [Tooltip("Ảnh chấm vàng khi đang ở trang đó: 10_History_Page_On")]
        [SerializeField] private Sprite pageDotOnSprite;

        [Tooltip("Ảnh chấm rỗng khi không ở trang đó: 09_History_Page_Off")]
        [SerializeField] private Sprite pageDotOffSprite;

        [Tooltip("Nút đóng bảng lịch sử (X)")]
        [SerializeField] private Button closeHistoryButton;

        [Header("Linked Details Controller")]
        [Tooltip("Kéo MatchDetailsPanel có gắn component MatchDetailsUIController vào đây")]
        [SerializeField] private MatchDetailsUIController detailsController;

        [Header("Network")]
        [SerializeField] private MatchApiClient matchApiClient;

        // Runtime states
        private int currentPage = 1;
        private int totalPages = 1;
        private const int itemsPerPage = 6;
        private readonly List<MatchHistoryRowUI> spawnedHistoryRows = new();

        private MatchApiClient ApiClient
        {
            get
            {
                if (matchApiClient != null) return matchApiClient;
                if (MatchApiClient.Instance != null) return MatchApiClient.Instance;
                matchApiClient = FindFirstObjectByType<MatchApiClient>();
                if (matchApiClient == null)
                {
                    matchApiClient = gameObject.AddComponent<MatchApiClient>();
                }
                return matchApiClient;
            }
        }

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

            SetupButtons();

            // Cấu hình VerticalLayoutGroup: Không kéo dãn khoảng cách khi trang không đủ 6 dòng, xếp từ trên xuống
            if (historyRowsContainer != null && historyRowsContainer.TryGetComponent<VerticalLayoutGroup>(out var vlg))
            {
                vlg.childForceExpandHeight = false;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.spacing = 20f;
            }

            if (historyRowsContainer != null)
            {
                var existing = historyRowsContainer.GetComponentsInChildren<MatchHistoryRowUI>(true);
                foreach (var r in existing)
                {
                    if (r != null && !spawnedHistoryRows.Contains(r))
                    {
                        spawnedHistoryRows.Add(r);
                        r.gameObject.SetActive(false);
                    }
                }
            }

            if (matchHistoryPanel == null) matchHistoryPanel = gameObject;
            matchHistoryPanel.SetActive(false);
        }

        private void Start()
        {
            UpdatePaginationVisuals();
        }

        private void SetupButtons()
        {
            if (closeHistoryButton != null)
            {
                closeHistoryButton.onClick.AddListener(Close);
            }

            if (prevPageButton != null)
            {
                prevPageButton.onClick.AddListener(HandlePrevPage);
            }

            if (nextPageButton != null)
            {
                nextPageButton.onClick.AddListener(HandleNextPage);
            }

            // Resolve the target at click time because the last page can change.
            if (pageDotImages != null)
            {
                for (int i = 0; i < pageDotImages.Length; i++)
                {
                    int dotIndex = i;
                    if (pageDotImages[i] != null)
                    {
                        var btn = pageDotImages[i].GetComponent<Button>();
                        if (btn == null)
                        {
                            btn = pageDotImages[i].gameObject.AddComponent<Button>();
                        }
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() =>
                        {
                            int targetPage = GetPageForDot(dotIndex);
                            if (currentPage != targetPage && targetPage <= totalPages)
                            {
                                AudioManager.Instance?.PlayButtonClick();
                                LoadHistoryPage(targetPage);
                            }
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Mở bảng Lịch sử đấu (MATCH HISTORY) từ Menu hoặc Profile
        /// </summary>
        public void OpenMatchHistory()
        {
            AudioManager.Instance?.PlayButtonClick();

            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (matchHistoryPanel != null) matchHistoryPanel.SetActive(true);
            if (matchHistoryPanel != null && matchHistoryPanel.TryGetComponent<RectTransform>(out var panelRect))
                panelRect.anchoredPosition = Vector2.zero;
            if (detailsController != null) detailsController.Close();

            currentPage = 1;
            LoadHistoryPage(currentPage);
        }

        public void LoadHistoryPage(int page)
        {
            currentPage = Mathf.Max(1, page);

            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(true);
            }

            if (!isActiveAndEnabled)
            {
                Debug.LogWarning("[MATCH-UI] Cannot load history while MatchHistoryUIController is inactive.");
                return;
            }

            StartCoroutine(ApiClient.FetchMatchHistory(
                currentPage,
                itemsPerPage,
                onSuccess: (response) =>
                {
                    totalPages = response != null && response.totalPages > 0 ? response.totalPages : 1;
                    int count = response?.data != null ? response.data.Count : 0;
                    Debug.Log($"[MATCH-UI] Đã tải thành công {count} trận đấu thực tế từ server (Trang {currentPage}/{totalPages}).");
                    RefreshHistoryView(response?.data);
                    UpdatePaginationVisuals();
                },
                onError: (err) =>
                {
                    Debug.LogWarning($"[MATCH-UI] Không thể tải lịch sử: {err}");
                    RefreshHistoryView(new List<MatchRecordData>());
                    totalPages = 1;
                    UpdatePaginationVisuals();
                }
            ));
        }

        private void RefreshHistoryView(List<MatchRecordData> matches)
        {
            if (historyRowsContainer == null || historyRowPrefab == null) return;

            // Đảm bảo luôn sắp xếp trận mới nhất lên đầu theo endTime / startTime
            if (matches != null && matches.Count > 1)
            {
                matches.Sort((a, b) =>
                {
                    DateTime timeA = DateTime.MinValue;
                    DateTime timeB = DateTime.MinValue;
                    if (!string.IsNullOrEmpty(a.endTime)) DateTime.TryParse(a.endTime, out timeA);
                    else if (!string.IsNullOrEmpty(a.startTime)) DateTime.TryParse(a.startTime, out timeA);

                    if (!string.IsNullOrEmpty(b.endTime)) DateTime.TryParse(b.endTime, out timeB);
                    else if (!string.IsNullOrEmpty(b.startTime)) DateTime.TryParse(b.startTime, out timeB);

                    return timeB.CompareTo(timeA); // Giảm dần: Trận mới nhất luôn đứng đầu
                });
            }

            int count = matches?.Count ?? 0;

            for (int i = 0; i < count; i++)
            {
                MatchHistoryRowUI row;
                if (i < spawnedHistoryRows.Count)
                {
                    row = spawnedHistoryRows[i];
                    row.gameObject.SetActive(true);
                }
                else
                {
                    row = Instantiate(historyRowPrefab, historyRowsContainer);
                    spawnedHistoryRows.Add(row);
                }

                // Cố định thứ tự hiển thị trong VerticalLayoutGroup đúng theo index i
                row.transform.SetSiblingIndex(i);
                row.Setup(matches[i], OnMatchRowClicked);
            }

            for (int i = count; i < spawnedHistoryRows.Count; i++)
            {
                spawnedHistoryRows[i].gameObject.SetActive(false);
            }
        }

        private void OnMatchRowClicked(MatchRecordData matchData)
        {
            AudioManager.Instance?.PlayButtonClick();

            // Tự tìm detailsController nếu chưa kéo trong Inspector
            if (detailsController == null)
            {
                detailsController = FindFirstObjectByType<MatchDetailsUIController>(FindObjectsInactive.Include);
            }

            if (detailsController != null)
            {
                // Ẩn bảng History và mở bảng Details
                if (matchHistoryPanel != null) matchHistoryPanel.SetActive(false);

                detailsController.Open(matchData, onBack: () =>
                {
                    // Khi người chơi bấm nút Back (<) bên Details -> Mở lại bảng History
                    if (matchHistoryPanel != null) matchHistoryPanel.SetActive(true);
                });
            }
            else
            {
                Debug.LogWarning("[MATCH-UI] Chưa gán MatchDetailsUIController vào MatchHistoryUIController!");
            }
        }

        private void HandlePrevPage()
        {
            if (currentPage > 1)
            {
                AudioManager.Instance?.PlayButtonClick();
                LoadHistoryPage(currentPage - 1);
            }
        }

        private void HandleNextPage()
        {
            if (currentPage < totalPages)
            {
                AudioManager.Instance?.PlayButtonClick();
                LoadHistoryPage(currentPage + 1);
            }
        }

        private void UpdatePaginationVisuals()
        {
            totalPages = Mathf.Max(1, totalPages);
            currentPage = Mathf.Clamp(currentPage, 1, totalPages);
            if (prevPageButton != null) prevPageButton.interactable = currentPage > 1;
            if (nextPageButton != null) nextPageButton.interactable = currentPage < totalPages;

            if (pageDotImages != null && pageDotImages.Length > 0)
            {
                int maxDots = pageDotImages.Length;
                int visibleDots = Mathf.Clamp(totalPages, 1, maxDots);

                int selectedDot;
                if (totalPages <= visibleDots)
                {
                    selectedDot = currentPage - 1;
                }
                else if (currentPage == 1)
                {
                    selectedDot = 0;
                }
                else if (currentPage == totalPages)
                {
                    selectedDot = visibleDots - 1;
                }
                else
                {
                    float progress = (float)(currentPage - 1) / Mathf.Max(1, totalPages - 1);
                    selectedDot = Mathf.Clamp(Mathf.RoundToInt(progress * (visibleDots - 1)), 1, visibleDots - 2);
                }

                Transform dotsParent = null;
                foreach (var dot in pageDotImages)
                {
                    if (dot != null)
                    {
                        dotsParent = dot.transform.parent;
                        break;
                    }
                }

                bool hasLayoutGroup = dotsParent != null && dotsParent.GetComponent<LayoutGroup>() != null;

                for (int i = 0; i < pageDotImages.Length; i++)
                {
                    if (pageDotImages[i] != null)
                    {
                        bool isVisible = i < visibleDots;
                        pageDotImages[i].gameObject.SetActive(isVisible);
                        if (!isVisible) continue;

                        // Nếu không có LayoutGroup thì căn giữa theo trung điểm giữa nút < và >
                        if (!hasLayoutGroup && prevPageButton != null && nextPageButton != null)
                        {
                            var prevRt = prevPageButton.GetComponent<RectTransform>();
                            var nextRt = nextPageButton.GetComponent<RectTransform>();
                            if (prevRt != null && nextRt != null)
                            {
                                float center = (prevRt.anchoredPosition.x + nextRt.anchoredPosition.x) * 0.5f;
                                float offsetIndex = i - (visibleDots - 1) * 0.5f;
                                var position = pageDotImages[i].rectTransform.anchoredPosition;
                                pageDotImages[i].rectTransform.anchoredPosition = new Vector2(center + offsetIndex * 46f, position.y);
                            }
                        }

                        bool isCurrent = i == selectedDot;
                        var button = pageDotImages[i].GetComponent<Button>();
                        if (button != null)
                            button.interactable = !isCurrent && totalPages > 1;

                        // 1. Nếu chấm có các object con (như hightligt_1), bật/tắt đúng theo trang đang chọn
                        for (int c = 0; c < pageDotImages[i].transform.childCount; c++)
                        {
                            pageDotImages[i].transform.GetChild(c).gameObject.SetActive(isCurrent);
                        }

                        // 2. Nếu có gán Sprite On (10_History_Page_On) và Off (09_History_Page_Off) thì đổi sprite
                        if (pageDotOnSprite != null && pageDotOffSprite != null)
                        {
                            pageDotImages[i].sprite = isCurrent ? pageDotOnSprite : pageDotOffSprite;
                        }

                        // Giữ màu trắng gốc của ảnh để không bị nhuộm vàng lệch màu
                        pageDotImages[i].color = Color.white;
                        pageDotImages[i].transform.localScale = isCurrent ? Vector3.one * 1.15f : Vector3.one;
                    }
                }

                // Ép LayoutGroup tính lại ngay để các chấm đang hiển thị luôn nằm chính giữa tuyệt đối
                if (hasLayoutGroup && dotsParent is RectTransform dotsParentRect && dotsParent.gameObject.activeInHierarchy)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(dotsParentRect);
                }
            }
        }

        private int GetPageForDot(int index)
        {
            int maxDots = pageDotImages != null && pageDotImages.Length > 0 ? pageDotImages.Length : 4;
            int visibleDots = Mathf.Clamp(totalPages, 1, maxDots);

            if (totalPages <= visibleDots)
            {
                return Mathf.Clamp(index + 1, 1, totalPages);
            }

            if (index <= 0) return 1;
            if (index >= visibleDots - 1) return totalPages;

            float ratio = (float)index / Mathf.Max(1, visibleDots - 1);
            return Mathf.Clamp(Mathf.RoundToInt(ratio * (totalPages - 1)) + 1, 2, totalPages - 1);
        }

        public void Close()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (matchHistoryPanel != null) matchHistoryPanel.SetActive(false);
            if (detailsController != null) detailsController.Close();
        }
    }
}
