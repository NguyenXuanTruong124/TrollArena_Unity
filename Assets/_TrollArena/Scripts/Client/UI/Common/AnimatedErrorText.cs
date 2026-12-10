using System.Collections;
using UnityEngine;
using TMPro;

namespace TrollArena.Client.UI.Common
{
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

        public void UpdateOriginalPosition()
        {
            if (rectTransform != null)
            {
                originalAnchoredPosition = rectTransform.anchoredPosition;
                originalScale = rectTransform.localScale != Vector3.zero ? rectTransform.localScale : Vector3.one;
            }
        }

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

        public void Clear()
        {
            if (activeAnimationCoroutine != null)
            {
                StopCoroutine(activeAnimationCoroutine);
                activeAnimationCoroutine = null;
            }

            HideImmediately();
        }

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
            Vector3 startScale = originalScale * 0.6f;
            Vector3 peakScale = originalScale * bouncePeakScale;
            Vector2 startPos = originalAnchoredPosition - new Vector2(0f, popYOffset);

            rectTransform.localScale = startScale;
            rectTransform.anchoredPosition = startPos;
            canvasGroup.alpha = 0f;

            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);

                canvasGroup.alpha = Mathf.Lerp(0f, 1f, t * 1.5f);

                rectTransform.anchoredPosition = Vector2.Lerp(startPos, originalAnchoredPosition, EaseOutQuad(t));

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

            yield return new WaitForSecondsRealtime(displayDuration);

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

    public static class AnimatedErrorTextExtensions
    {
        public static void ShowAnimatedError(this TMP_Text tmp, string message, Color? customColor = null)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            bool hasPopup = NotificationPopupUI.Instance != null;

            if (hasPopup)
            {
                if (tmp != null)
                {
                    tmp.text = "";
                    if (tmp.TryGetComponent<AnimatedErrorText>(out var anim))
                    {
                        anim.Clear();
                    }
                }

                NotificationPopupUI.Show(message, customColor);
            }
            else
            {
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
