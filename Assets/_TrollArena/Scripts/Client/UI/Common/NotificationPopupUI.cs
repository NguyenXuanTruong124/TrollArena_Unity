using System.Collections;
using TrollArena.Client.Audio;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TrollArena.Client.UI.Common
{
    /// <summary>
    /// Popup thông báo toàn cục (Global Notification / Toast Popup)
    /// Sử dụng khung ảnh 40_Menu_PopUp làm background, hiển thị các thông báo:
    /// - Đăng nhập thành công / thất bại (sai pass, thiếu tài khoản)
    /// - Nhập sai mã OTP / Gửi lại OTP
    /// - Cập nhật thông tin hồ sơ (đổi tên, avatar) thành công / thất bại
    /// - Các lỗi API / hệ thống khác
    /// </summary>
    public class NotificationPopupUI : MonoBehaviour
    {
        public static NotificationPopupUI Instance { get; private set; }

        [Header("UI References")]
        [Tooltip("Text hiển thị nội dung thông báo (TextMeshPro)")]
        [SerializeField] private TMP_Text messageText;

        [Tooltip("CanvasGroup để chỉnh độ mờ dần và ẩn hiện")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("RectTransform của khung popup để làm hiệu ứng nảy")]
        [SerializeField] private RectTransform popupRect;

        [Tooltip("Ảnh nền khung popup (Kéo 40_Menu_PopUp vào đây)")]
        [SerializeField] private Image backgroundImage;

        [Header("Persistent Blocking Quit Button")]
        [Tooltip("Nút X (Button_Close) chỉ hiện khi thông báo bắt buộc cập nhật phiên bản — bấm vào sẽ tắt game")]
        [SerializeField] private Button quitGameButton;

        [Header("Animation Settings")]
        [Tooltip("Thời gian nảy lên khi xuất hiện (giây)")]
        [SerializeField] private float popDuration = 0.22f;

        [Tooltip("Thời gian hiển thị trên màn hình trước khi mờ (giây)")]
        [SerializeField] private float defaultDisplayDuration = 2.5f;

        [Tooltip("Thời gian mờ dần và biến mất (giây)")]
        [SerializeField] private float fadeDuration = 0.35f;

        [Tooltip("Khoảng cách trôi nhẹ lên trên khi biến mất (pixel)")]
        [SerializeField] private float fadeFloatY = 20f;

        [Header("High-Contrast Color Presets (Đậm nét trên nền kem gỗ)")]
        [Tooltip("Màu chữ báo lỗi (Đỏ thẫm Crimson - tương phản cao, cực kỳ rõ nét)")]
        [SerializeField] private Color errorTextColor = new Color(0.76f, 0.08f, 0.08f, 1f); // #C21414

        [Tooltip("Màu chữ báo thành công (Xanh lục bảo Emerald đậm)")]
        [SerializeField] private Color successTextColor = new Color(0.08f, 0.52f, 0.18f, 1f); // #14852E

        [Tooltip("Màu chữ thông tin / hướng dẫn (Nâu cà phê đậm sang trọng)")]
        [SerializeField] private Color infoTextColor = new Color(0.28f, 0.16f, 0.06f, 1f); // #47290F

        private Vector3 initialScale = Vector3.one;
        private Vector2 originalAnchoredPosition;
        private Coroutine activeAnimationCoroutine;
        private System.Action activeOnCompleteCallback;
        private bool isLockedPersistent = false;
        private GameObject blockingBackdrop;

        private void Awake()
        {
            // Luôn cập nhật Instance theo Scene hiện tại
            Instance = this;

            AutoFindReferences();

            if (popupRect != null)
            {
                originalAnchoredPosition = popupRect.anchoredPosition;
            }

            // Mặc định ẩn popup và nút tắt game khi khởi động
            if (quitGameButton != null)
            {
                quitGameButton.gameObject.SetActive(false);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (blockingBackdrop != null)
            {
                Destroy(blockingBackdrop);
                blockingBackdrop = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void AutoFindReferences()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            if (popupRect == null)
            {
                popupRect = GetComponent<RectTransform>();
            }

            if (messageText == null)
            {
                messageText = GetComponentInChildren<TMP_Text>(true);
            }

            // Tự tìm nút Button_Close con trong Notification_Popup nếu chưa kéo trong Inspector
            if (quitGameButton == null)
            {
                Transform closeTrans = transform.Find("Button_Close") ?? transform.Find("Close_Button") ?? transform.Find("CloseButton");
                if (closeTrans != null)
                {
                    quitGameButton = closeTrans.GetComponent<Button>();
                    if (quitGameButton == null)
                    {
                        quitGameButton = closeTrans.gameObject.AddComponent<Button>();
                    }
                }
            }

            if (backgroundImage == null)
            {
                backgroundImage = GetComponent<Image>();
                if (backgroundImage == null)
                {
                    Transform bgTrans = transform.Find("Popup_Image");
                    if (bgTrans != null) backgroundImage = bgTrans.GetComponent<Image>();
                }
            }

            // Tắt raycastTarget của ảnh nền để không chặn click chuột vào các nút bên dưới
            if (backgroundImage != null)
            {
                backgroundImage.raycastTarget = false;
            }
        }

        #region Static Helper Methods
        /// <summary>
        /// Hiển thị thông báo chung với màu tùy chọn (nếu để trống mặc định là màu Đỏ lỗi)
        /// </summary>
        public static void Show(string message, Color? textColor = null, float duration = 2.5f, System.Action onComplete = null)
        {
            EnsureInstance();
            if (Instance != null)
            {
                Color finalColor = textColor ?? Instance.errorTextColor;
                Instance.InternalShow(message, finalColor, duration, onComplete);
            }
            else
            {
                Debug.LogWarning($"[POPUP] Chưa tìm thấy NotificationPopupUI trong Scene: {message}");
                onComplete?.Invoke();
            }
        }

        /// <summary>
        /// Hiển thị thông báo LỖI (Màu đỏ thẫm nổi bật)
        /// </summary>
        public static void ShowError(string message, float duration = 2.8f, System.Action onComplete = null)
        {
            EnsureInstance();
            if (Instance != null)
            {
                Instance.InternalShow(message, Instance.errorTextColor, duration, onComplete);
            }
            else
            {
                Debug.LogWarning($"[POPUP] Chưa tìm thấy NotificationPopupUI trong Scene: {message}");
                onComplete?.Invoke();
            }
        }

        /// <summary>
        /// Hiển thị thông báo THÀNH CÔNG (Màu xanh lục bảo đậm)
        /// </summary>
        public static void ShowSuccess(string message, float duration = 2.5f, System.Action onComplete = null)
        {
            EnsureInstance();
            if (Instance != null)
            {
                Instance.InternalShow(message, Instance.successTextColor, duration, onComplete);
            }
        }

        /// <summary>
        /// Hiển thị thông báo THÔNG TIN / GỢI Ý (Màu nâu gỗ đậm)
        /// </summary>
        public static void ShowInfo(string message, float duration = 2.5f, System.Action onComplete = null)
        {
            EnsureInstance();
            if (Instance != null)
            {
                Instance.InternalShow(message, Instance.infoTextColor, duration, onComplete);
            }
        }

        /// <summary>
        /// Hiển thị thông báo khóa cứng màn hình (không tự ẩn, không thể tắt, chặn toàn bộ tương tác phía sau).
        /// Dùng cho các trường hợp bắt buộc cập nhật phiên bản mới.
        /// </summary>
        public static void ShowPersistentBlocking(string message, Color? textColor = null)
        {
            EnsureInstance();
            if (Instance != null)
            {
                Color finalColor = textColor ?? Instance.errorTextColor;
                Instance.InternalShowPersistentBlocking(message, finalColor);
            }
            else
            {
                Debug.LogWarning($"[POPUP] Chưa tìm thấy NotificationPopupUI trong Scene: {message}");
            }
        }

        private static void EnsureInstance()
        {
            if (Instance == null || Instance.gameObject == null)
            {
                Instance = FindFirstObjectByType<NotificationPopupUI>(FindObjectsInactive.Include);
            }
        }
        #endregion

        private void InternalShow(string message, Color? textColor, float duration, System.Action onComplete = null)
        {
            if (isLockedPersistent) return;
            if (string.IsNullOrWhiteSpace(message)) return;

            activeOnCompleteCallback = onComplete;
            AutoFindReferences();

            if (quitGameButton != null)
            {
                quitGameButton.gameObject.SetActive(false);
            }

            // Áp dụng màu sắc có độ tương phản cao trên nền kem
            Color resolvedColor = errorTextColor;
            if (textColor.HasValue)
            {
                Color c = textColor.Value;
                // Nếu là màu đỏ thuần -> chuẩn hóa sang màu đỏ thẫm
                if (c == Color.red || (c.r > 0.7f && c.g < 0.45f && c.b < 0.45f))
                {
                    resolvedColor = errorTextColor;
                }
                // Nếu là màu xanh lá -> chuẩn hóa sang màu xanh lục bảo đậm
                else if (c == Color.green || (c.g > 0.7f && c.r < 0.45f && c.b < 0.45f))
                {
                    resolvedColor = successTextColor;
                }
                // Nếu là màu cyan hoặc màu khác -> dùng nâu gỗ đậm
                else if (c == Color.cyan || (c.b > 0.7f && c.g > 0.7f && c.r < 0.45f))
                {
                    resolvedColor = infoTextColor;
                }
                else
                {
                    resolvedColor = c;
                }
            }

            // Đặt text và font style đậm
            if (messageText != null)
            {
                messageText.text = message.Trim();
                messageText.color = resolvedColor;
                messageText.fontStyle = FontStyles.Normal;
                messageText.raycastTarget = false;
            }

            // Luôn đưa Popup lên lớp trên cùng của Canvas để không bị các Panel khác che khuất
            transform.SetAsLastSibling();
            gameObject.SetActive(true);

            // Phát âm thanh thông báo: màu đỏ -> ErrorSound, màu xanh / thường -> SuccessSound
            if (resolvedColor == errorTextColor)
            {
                AudioManager.Instance?.PlayErrorSound();
            }
            else
            {
                AudioManager.Instance?.PlaySuccessSound();
            }

            if (activeAnimationCoroutine != null)
            {
                StopCoroutine(activeAnimationCoroutine);
            }

            activeAnimationCoroutine = StartCoroutine(AnimatePopupRoutine(duration > 0f ? duration : defaultDisplayDuration));
        }

        private IEnumerator AnimatePopupRoutine(float displayTime)
        {
            if (popupRect != null)
            {
                popupRect.anchoredPosition = originalAnchoredPosition;
            }

            // 1. GIAI ĐOẠN POP NẢY VÀO (Scale 0.7 -> 1.06 -> 1.0, Alpha 0 -> 1)
            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);

                // Hiệu ứng nảy đàn hồi (Overshoot bounce)
                float scaleFactor;
                if (t < 0.7f)
                {
                    scaleFactor = Mathf.Lerp(0.7f, 1.06f, t / 0.7f);
                }
                else
                {
                    scaleFactor = Mathf.Lerp(1.06f, 1.0f, (t - 0.7f) / 0.3f);
                }

                transform.localScale = initialScale * scaleFactor;
                if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(0f, 1f, t * 1.5f);

                yield return null;
            }

            transform.localScale = initialScale;
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            // 2. GIAI ĐOẠN GIỮ NGUYÊN ĐỂ NGƯỜI CHƠI ĐỌC
            yield return new WaitForSecondsRealtime(displayTime);

            // 3. GIAI ĐOẠN MỜ DẦN VÀ TRÔI NHẸ LÊN TRÊN
            elapsed = 0f;
            Vector2 startPos = originalAnchoredPosition;
            Vector2 targetPos = originalAnchoredPosition + new Vector2(0f, fadeFloatY);

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);

                if (canvasGroup != null)
                {
                    canvasGroup.alpha = Mathf.Lerp(1f, 0f, t * t);
                }

                if (popupRect != null)
                {
                    popupRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
                }

                yield return null;
            }

            // Hoàn tất: ẩn đi và trả lại vị trí ban đầu
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (popupRect != null) popupRect.anchoredPosition = originalAnchoredPosition;

            activeAnimationCoroutine = null;
            gameObject.SetActive(false);

            var cb = activeOnCompleteCallback;
            activeOnCompleteCallback = null;
            cb?.Invoke();
        }

        private void InternalShowPersistentBlocking(string message, Color textColor)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            isLockedPersistent = true;
            activeOnCompleteCallback = null;
            AutoFindReferences();

            if (messageText != null)
            {
                messageText.text = message.Trim();
                messageText.color = textColor;
                messageText.fontStyle = FontStyles.Normal;
                messageText.raycastTarget = false;
            }

            EnsureBlockingBackdrop();
            if (blockingBackdrop != null)
            {
                blockingBackdrop.SetActive(true);
                blockingBackdrop.transform.SetAsLastSibling();
            }

            transform.SetAsLastSibling();
            gameObject.SetActive(true);

            if (quitGameButton != null)
            {
                Image btnImg = quitGameButton.GetComponent<Image>();
                if (btnImg != null) btnImg.raycastTarget = true;

                quitGameButton.onClick.RemoveListener(HandleQuitGameClicked);
                quitGameButton.onClick.AddListener(HandleQuitGameClicked);
                quitGameButton.gameObject.SetActive(true);
                quitGameButton.transform.SetAsLastSibling();
            }

            AudioManager.Instance?.PlayErrorSound();

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            if (activeAnimationCoroutine != null)
            {
                StopCoroutine(activeAnimationCoroutine);
            }

            activeAnimationCoroutine = StartCoroutine(AnimatePopInOnlyRoutine());
        }

        private void EnsureBlockingBackdrop()
        {
            if (blockingBackdrop != null || transform.parent == null) return;

            blockingBackdrop = new GameObject("Notification_BlockingBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            blockingBackdrop.transform.SetParent(transform.parent, false);

            RectTransform rect = blockingBackdrop.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = blockingBackdrop.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.65f);
            img.raycastTarget = true;
        }

        private void HandleQuitGameClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            Debug.Log("[POPUP] Player clicked EXIT GAME on mandatory update popup.");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator AnimatePopInOnlyRoutine()
        {
            if (popupRect != null)
            {
                popupRect.anchoredPosition = originalAnchoredPosition;
            }

            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);

                float scaleFactor = t < 0.7f
                    ? Mathf.Lerp(0.7f, 1.06f, t / 0.7f)
                    : Mathf.Lerp(1.06f, 1.0f, (t - 0.7f) / 0.3f);

                transform.localScale = initialScale * scaleFactor;
                if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(0f, 1f, t * 1.5f);

                yield return null;
            }

            transform.localScale = initialScale;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            activeAnimationCoroutine = null;
        }
    }
}
