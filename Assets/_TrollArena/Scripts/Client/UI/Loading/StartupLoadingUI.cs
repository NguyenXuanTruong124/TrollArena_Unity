using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TrollArena.Client.UI.Loading
{
    public class StartupLoadingUI : MonoBehaviour
    {
        public static StartupLoadingUI Instance { get; private set; }

        [Header("Canvas & Groups")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Camera Support")]
        [Tooltip("Kéo LoadingCamera vào đây (nếu dùng Screen Space - Camera). Camera này sẽ tự động tắt khi nạp xong")]
        [SerializeField] private UnityEngine.Camera loadingCamera;

        [Header("Progress Elements")]
        [Tooltip("Thanh fill màu xanh (Image Type = Filled, Horizontal)")]
        [SerializeField] private Image progressFillImage;

        [Header("Configuration")]
        [Tooltip("Tên scene Menu / Đăng nhập cần nạp")]
        [SerializeField] private string targetSceneName = "RoomMenu";
        [Tooltip("Thời gian tối thiểu (giây) hiển thị màn hình loading")]
        [SerializeField] private float minDisplayDuration = 2.0f;
        [Tooltip("Thời gian hiệu ứng Fade Out mờ dần")]
        [SerializeField] private float fadeOutDuration = 0.5f;
        [Tooltip("Tự động kích hoạt khi bắt đầu")]
        [SerializeField] private bool autoStart = true;

        private bool isLoading = false;
        private float currentProgress = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (progressFillImage != null)
                progressFillImage.fillAmount = 0f;
        }

        private void Start()
        {
            if (autoStart)
            {
                StartLoading();
            }
        }

        public void StartLoading(Action onComplete = null)
        {
            if (isLoading) return;
            StartCoroutine(LoadingRoutine(onComplete));
        }

        private IEnumerator LoadingRoutine(Action onComplete)
        {
            isLoading = true;
            currentProgress = 0f;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
            }

            // Nếu scene target đã load từ trước thì chỉ cần chạy animation và đóng
            if (SceneManager.GetSceneByName(targetSceneName).isLoaded)
            {
                Debug.Log($"[STARTUP LOADING] Scene {targetSceneName} đã nạp sẵn.");
                yield return RunSmoothProgressRoutine();
                yield return FadeOutRoutine();
                isLoading = false;
                onComplete?.Invoke();
                yield break;
            }

            Debug.Log($"[STARTUP LOADING] 🚀 Bắt đầu nạp ngầm Scene: {targetSceneName}");
            AsyncOperation asyncOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Additive);
            asyncOp.allowSceneActivation = false;

            float elapsedTime = 0f;

            while (currentProgress < 1f)
            {
                elapsedTime += Time.unscaledDeltaTime;

                // asyncOp.progress dừng ở 0.9 cho đến khi allowSceneActivation = true
                float realSceneProgress = Mathf.Clamp01(asyncOp.progress / 0.9f);
                float timeProgress = Mathf.Clamp01(elapsedTime / minDisplayDuration);

                // Tiến trình mục tiêu dựa trên cả tiến độ nạp thực tế và thời gian tối thiểu
                float target = Mathf.Min(realSceneProgress, timeProgress);

                // Lerp mượt mà
                currentProgress = Mathf.MoveTowards(currentProgress, target, Time.unscaledDeltaTime * 1.5f);

                UpdateUI(currentProgress);

                // Khi cả thời gian và nạp ngầm đều đạt tối thiểu 100%
                if (elapsedTime >= minDisplayDuration && asyncOp.progress >= 0.9f)
                {
                    currentProgress = 1f;
                    UpdateUI(1f);
                    break;
                }

                yield return null;
            }

            // Kích hoạt nạp hoàn tất scene
            asyncOp.allowSceneActivation = true;
            while (!asyncOp.isDone)
            {
                yield return null;
            }

            // Đặt scene RoomMenu làm Active Scene để hệ thống phân giải ánh sáng và môi trường
            UnityEngine.SceneManagement.Scene loadedScene = SceneManager.GetSceneByName(targetSceneName);
            if (loadedScene.isLoaded)
            {
                SceneManager.SetActiveScene(loadedScene);
            }

            Debug.Log($"[STARTUP LOADING] ✅ Nạp thành công Scene: {targetSceneName}. Bắt đầu Fade Out.");

            yield return new WaitForSecondsRealtime(0.15f);

            // Chạy hiệu ứng mờ dần (Fade out)
            yield return FadeOutRoutine();

            isLoading = false;
            onComplete?.Invoke();
        }

        private IEnumerator RunSmoothProgressRoutine()
        {
            float elapsed = 0f;
            while (elapsed < minDisplayDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                currentProgress = Mathf.Clamp01(elapsed / minDisplayDuration);
                UpdateUI(currentProgress);
                yield return null;
            }
            UpdateUI(1f);
        }

        private void UpdateUI(float progress)
        {
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = progress;
            }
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
            }

            // Tắt LoadingCamera (nếu có) để nhường quyền hiển thị cho Camera của RoomMenu
            if (loadingCamera != null)
            {
                loadingCamera.gameObject.SetActive(false);
            }
            else
            {
                // Tự động tìm Camera trong scene Bootstrap để tắt an toàn
                var cameras = FindObjectsByType<UnityEngine.Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (var cam in cameras)
                {
                    if (cam != null && cam.gameObject != null && cam.gameObject.scene.name == "Bootstrap")
                    {
                        cam.gameObject.SetActive(false);
                    }
                }
            }

            gameObject.SetActive(false);
        }
    }
}
