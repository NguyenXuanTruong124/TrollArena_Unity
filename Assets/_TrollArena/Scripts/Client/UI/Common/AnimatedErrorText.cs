using System.Collections;
using UnityEngine;
using TMPro;

namespace TrollArena.Client.UI.Common
{
    /// <summary>
    /// Component hiệu ứng thông báo lỗi:
    /// Nảy lên đàn hồi (Pop/Bounce) -> Giữ nguyên để người chơi đọc -> Mờ dần êm dịu rồi biến mất.
    /// Có thể gắn trực tiếp vào bất kỳ Text_Error (TextMeshPro) nào trong game.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class AnimatedErrorText : MonoBehaviour
    {
        [Header("Animation Settings")]
        [Tooltip("Thời gian nảy lên ban đầu (giây)")]
        [SerializeField] private float popDuration = 0.22f;

        [Tooltip("Thời gian hiển thị rõ nét trên màn hình (giây)")]
        [SerializeField] private float displayDuration = 2.5f;

        [Tooltip("Thời gian mờ dần và biến mất (giây)")]
        [SerializeField] private float fadeDuration = 0.45f;

        [Tooltip("Độ phóng to tối đa khi nảy đàn hồi (Scale Bounce: 1.15 = to hơn 15%)")]
        [SerializeField] private float bouncePeakScale = 1.15f;

        [Tooltip("Khoảng cách nảy/nhích nhẹ theo trục Y khi xuất hiện (pixel)")]
        [SerializeField] private float popYOffset = 15f;

        [Tooltip("Khoảng cách trôi nhẹ lên theo trục Y khi mờ dần (pixel)")]
        [SerializeField] private float fadeFloatYOffset = 8f;

        [Header("Color Settings (Tùy chọn)")]
        [Tooltip("Ghi đè màu chữ khi báo lỗi (nếu bật)")]
        [SerializeField] private bool overrideColor = false;
        [SerializeField] private Color errorColor = new Color(1f, 0.25f, 0.2f, 1f);

        private TMP_Text targetText;
        private RectTransform rectTransform;
        private CanvasGroup canvasGroup;
        private Vector3 originalScale = Vector3.one;
        private Vector2 originalAnchoredPosition;
        private Coroutine activeAnimationCoroutine;
        private bool isInitialized = false;

        private void Awake()
        {
            InitComponents();
            HideImmediately();
        }

        private void OnEnable()
        {
            InitComponents();
            if (activeAnimationCoroutine == null)
            {
                HideImmediately();
            }
        }

        public void InitComponents()
        {
            if (isInitialized) return;

            if (targetText == null) targetText = GetComponent<TMP_Text>();
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

            // Tự động thêm CanvasGroup nếu chưa có để quản lý độ mờ (alpha) mượt mà
            if (!TryGetComponent<CanvasGroup>(out canvasGroup))
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            if (rectTransform != null)
            {
                originalScale = rectTransform.localScale != Vector3.zero ? rectTransform.localScale : Vector3.one;
                originalAnchoredPosition = rectTransform.anchoredPosition;
            }
            else
            {
                originalScale = transform.localScale != Vector3.zero ? transform.localScale : Vector3.one;
            }

            isInitialized = true;
        }

        private void OnDisable()
        {
            if (activeAnimationCoroutine != null)
            {
                StopCoroutine(activeAnimationCoroutine);
                activeAnimationCoroutine = null;
            }
            ResetTransform();
        }

        /// <summary>
        /// Cập nhật lại vị trí gốc nếu bạn di chuyển text
        /// </summary>
        public void UpdateOriginalPosition()
        {
            if (rectTransform != null)
            {
                originalAnchoredPosition = rectTransform.anchoredPosition;
                originalScale = rectTransform.localScale != Vector3.zero ? rectTransform.localScale : Vector3.one;
            }
        }

        /// <summary>
        /// Hiển thị thông báo lỗi với hiệu ứng nảy lên đàn hồi và tự mờ dần biến mất
        /// </summary>
        public void Show(string message, Color? customColor = null)
        {
            if (string.IsNullOrEmpty(message))
            {
                Clear();
                return;
            }

            InitComponents();

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (targetText != null)
            {
                targetText.text = message;

                if (customColor.HasValue)
                {
                    targetText.color = customColor.Value;
                }
                else if (overrideColor)
                {
                    targetText.color = errorColor;
                }
            }

            if (activeAnimationCoroutine != null)
            {
                StopCoroutine(activeAnimationCoroutine);
                activeAnimationCoroutine = null;
                ResetTransform();
            }

            activeAnimationCoroutine = StartCoroutine(AnimateRoutine());
        }

        /// <summary>
        /// Ẩn thông báo lỗi ngay lập tức và dừng animation
        /// </summary>
        public void Clear()
        {
            if (activeAnimationCoroutine != null)
            {
                StopCoroutine(activeAnimationCoroutine);
                activeAnimationCoroutine = null;
            }

            HideImmediately();
        }

        /// <summary>
        /// Ẩn hoàn toàn chữ (alpha = 0)
        /// </summary>
        public void HideImmediately()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            ResetTransform();
        }

        private void ResetTransform()
        {
            if (rectTransform != null && isInitialized)
            {
                rectTransform.localScale = originalScale;
                rectTransform.anchoredPosition = originalAnchoredPosition;
            }
        }

        private IEnumerator AnimateRoutine()
        {
            // Trạng thái bắt đầu: thu nhỏ nhẹ (0.6x), nhích xuống dưới một chút
            Vector3 startScale = originalScale * 0.6f;
            Vector3 peakScale = originalScale * bouncePeakScale;
            Vector2 startPos = originalAnchoredPosition - new Vector2(0f, popYOffset);

            rectTransform.localScale = startScale;
            rectTransform.anchoredPosition = startPos;
            canvasGroup.alpha = 0f;

            // --- GIAI ĐOẠN 1: NẢY LÊN ĐÀN HỒI (POP / BOUNCE IN) ---
            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);

                // Alpha từ 0 -> 1 nhanh
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, t * 1.5f);

                // Vị trí trượt từ startPos lên vị trí gốc
                rectTransform.anchoredPosition = Vector2.Lerp(startPos, originalAnchoredPosition, EaseOutQuad(t));

                // Scale nảy qua peakScale rồi đàn hồi về originalScale
                if (t < 0.65f)
                {
                    float subT = t / 0.65f;
                    rectTransform.localScale = Vector3.Lerp(startScale, peakScale, EaseOutQuad(subT));
                }
                else
                {
                    float subT = (t - 0.65f) / 0.35f;
                    rectTransform.localScale = Vector3.Lerp(peakScale, originalScale, EaseInOutQuad(subT));
                }

                yield return null;
            }

            rectTransform.localScale = originalScale;
            rectTransform.anchoredPosition = originalAnchoredPosition;
            canvasGroup.alpha = 1f;

            // --- GIAI ĐOẠN 2: GIỮ NGUYÊN ĐỂ NGƯỜI CHƠI ĐỌC THÔNG BÁO ---
            yield return new WaitForSecondsRealtime(displayDuration);

            // --- GIAI ĐOẠN 3: TỪ TỪ MỜ DẦN VÀ TRÔI NHẸ LÊN ---
            elapsed = 0f;
            Vector2 fadeEndPos = originalAnchoredPosition + new Vector2(0f, fadeFloatYOffset);

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);

                canvasGroup.alpha = Mathf.Lerp(1f, 0f, EaseInQuad(t));
                rectTransform.anchoredPosition = Vector2.Lerp(originalAnchoredPosition, fadeEndPos, t);

                yield return null;
            }

            canvasGroup.alpha = 0f;
            rectTransform.anchoredPosition = originalAnchoredPosition;
            activeAnimationCoroutine = null;
        }

        private float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);
        private float EaseInQuad(float t) => t * t;
        private float EaseInOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    }

    /// <summary>
    /// Extension method tiện ích cho TMP_Text:
    /// Cho phép gọi errorText.ShowAnimatedError("Lỗi...") ở bất kỳ đâu trong code!
    /// </summary>
    public static class AnimatedErrorTextExtensions
    {
        public static void ShowAnimatedError(this TMP_Text tmp, string message, Color? customColor = null)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            // Kiểm tra xem trong Scene đã có NotificationPopupUI hoạt động chưa
            bool hasPopup = NotificationPopupUI.Instance != null;

            if (hasPopup)
            {
                // Khi đã có Popup khung gỗ xịn sò ở giữa màn hình:
                // Ẩn/xóa text_error cũ ở màn hình login/panel để KHÔNG bị hiển thị trùng lặp 2 nơi!
                if (tmp != null)
                {
                    tmp.text = "";
                    if (tmp.TryGetComponent<AnimatedErrorText>(out var anim))
                    {
                        anim.Clear();
                    }
                }

                // Hiển thị duy nhất trên NotificationPopupUI
                NotificationPopupUI.Show(message, customColor);
            }
            else
            {
                // Fallback: Nếu Scene chưa có Popup thì hiển thị trên TMP_Text cũ như trước
                if (tmp != null)
                {
                    if (tmp.TryGetComponent<AnimatedErrorText>(out var anim))
                    {
                        anim.Show(message, customColor);
                    }
                    else
                    {
                        var added = tmp.gameObject.AddComponent<AnimatedErrorText>();
                        added.Show(message, customColor);
                    }
                }
            }
        }

        public static void ClearAnimatedError(this TMP_Text tmp)
        {
            if (tmp == null) return;

            if (tmp.TryGetComponent<AnimatedErrorText>(out var anim))
            {
                anim.Clear();
            }
            else
            {
                tmp.text = "";
            }
        }
    }
}
