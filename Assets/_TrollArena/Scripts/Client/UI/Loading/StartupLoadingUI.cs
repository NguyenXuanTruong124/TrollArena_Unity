using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI.Loading
{
    [RequireComponent(typeof(CanvasGroup))]
    public class StartupLoadingUI : MonoBehaviour
    {
        public static StartupLoadingUI Instance { get; private set; }

        [Header("UI Elements")]
        [Tooltip("Thanh fill màu xanh (Image Type = Filled, Horizontal)")]
        [SerializeField] private Image progressBarFill;

        [Header("Configuration")]
        [Tooltip("Thời gian hiển thị màn hình loading lúc khởi động (giây)")]
        [SerializeField] private float displayDuration = 2.0f;

        [Tooltip("Thời gian hiệu ứng Fade Out mờ dần")]
        [SerializeField] private float fadeOutDuration = 0.4f;

        [Tooltip("Chỉ hiện loading 1 lần duy nhất khi vừa khởi động game")]
        [SerializeField] private bool showOnlyOncePerSession = true;

        private static bool hasShownStartupLoading = false;
        private CanvasGroup canvasGroup;
        private Coroutine loadingCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // Nếu đã từng chạy loading trong phiên này (ví dụ từ trận đấu hoặc Lobby quay lại Menu)
            if (showOnlyOncePerSession && hasShownStartupLoading)
            {
                gameObject.SetActive(false);
                return;
            }

            // Đảm bảo ban đầu hiển thị che phủ và nhận tương tác
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;

            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = 0f;
            }
        }

        private void Start()
        {
            if (showOnlyOncePerSession && hasShownStartupLoading)
            {
                return;
            }

            hasShownStartupLoading = true;
            loadingCoroutine = StartCoroutine(LoadingRoutine());
        }

        private IEnumerator LoadingRoutine()
        {
            float elapsed = 0f;

            while (elapsed < displayDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / displayDuration);

                if (progressBarFill != null)
                {
                    progressBarFill.fillAmount = progress;
                }

                yield return null;
            }

            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = 1f;
            }

            yield return new WaitForSecondsRealtime(0.15f);

            // Chạy hiệu ứng Fade Out mờ dần
            yield return FadeOutRoutine();

            // Tắt hoàn toàn panel loading
            gameObject.SetActive(false);
        }

        private IEnumerator FadeOutRoutine()
        {
            if (canvasGroup != null)
            {
                float timer = 0f;
                while (timer < fadeOutDuration)
                {
                    timer += Time.unscaledDeltaTime;
                    canvasGroup.alpha = Mathf.Lerp(1f, 0f, timer / fadeOutDuration);
                    yield return null;
                }

                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        public static void ResetSessionState()
        {
            hasShownStartupLoading = false;
        }
    }
}
