using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TrollArena.Client.Auth;
using TrollArena.Client.UI.Common;
using TrollArena.Client.UI.Loading;

namespace TrollArena.Client.UI.Login
{
    /// <summary>
    /// Kiểm tra phiên bản Client với Backend khi mở màn hình Menu/Login.
    /// - Nếu có bản cập nhật bắt buộc (isMandatoryUpdate = true): hiện Notification_Popup khóa cứng màn hình,
    ///   người chơi chỉ có thể tắt game và tải bản mới từ website.
    /// - Nếu có bản cập nhật tùy chọn (isMandatoryUpdate = false): hiện thông báo nhẹ rồi tự ẩn.
    /// - Nếu mất mạng hoặc Backend chưa có bản Active nào: bỏ qua (fail-open) để không chặn quá trình dev/test.
    /// </summary>
    public class ClientVersionChecker : MonoBehaviour
    {
        [Header("Version Check Settings")]
        [Tooltip("Bật/tắt hoàn toàn tính năng kiểm tra phiên bản")]
        [SerializeField] private bool enableVersionCheck = true;

        [Tooltip("Tắt (false) khi đang dev trong Unity Editor để không bị chặn; bật (true) khi muốn test popup ngay trong Editor")]
        [SerializeField] private bool checkInUnityEditor = false;

        [Header("API Configuration")]
        [Tooltip("Tự động tìm AuthApiClient trong Scene nếu để trống để dùng chung BaseUrl")]
        [SerializeField] private AuthApiClient authApiClient;

        [SerializeField] private string componentName = "client";
        [SerializeField] private string platformName = "windows";
        [SerializeField] private int requestTimeoutSeconds = 10;

        [Serializable]
        private class VersionCheckResponse
        {
            public bool hasUpdate;
            public string currentVersion;
            public string latestVersion;
            public bool isMandatoryUpdate;
            public string downloadUrl;
            public string releaseNotes;
            public string message;
        }

        private void Start()
        {
            if (!enableVersionCheck)
            {
                return;
            }

#if UNITY_EDITOR
            if (!checkInUnityEditor)
            {
                Debug.Log("[VERSION-CHECK] Skipped in Unity Editor (enable 'Check In Unity Editor' in Inspector to test).");
                return;
            }
#endif

            StartCoroutine(CheckClientVersionRoutine());
        }

        private IEnumerator CheckClientVersionRoutine()
        {
            if (authApiClient == null)
            {
                authApiClient = FindFirstObjectByType<AuthApiClient>(FindObjectsInactive.Include);
            }

            if (authApiClient == null || string.IsNullOrWhiteSpace(authApiClient.BaseUrl))
            {
                Debug.LogWarning("[VERSION-CHECK] AuthApiClient or BaseUrl not found. Skipping version check.");
                yield break;
            }

            string baseUrl = authApiClient.BaseUrl.TrimEnd('/');
            string currentVersion = string.IsNullOrWhiteSpace(Application.version) ? "0.0.0" : Application.version.Trim();
            string url =
                $"{baseUrl}/api/app-versions/check-update" +
                $"?component={UnityWebRequest.EscapeURL(componentName)}" +
                $"&platform={UnityWebRequest.EscapeURL(platformName)}" +
                $"&currentVersion={UnityWebRequest.EscapeURL(currentVersion)}";

            using var request = UnityWebRequest.Get(url);
            request.timeout = Mathf.Max(3, requestTimeoutSeconds);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[VERSION-CHECK] Failed to check update ({request.responseCode}): {request.error}");
                yield break;
            }

            string rawJson = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                yield break;
            }

            VersionCheckResponse response;
            try
            {
                response = JsonUtility.FromJson<VersionCheckResponse>(rawJson);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VERSION-CHECK] Failed to parse response JSON: {ex.Message}");
                yield break;
            }

            if (response == null || !response.hasUpdate || !response.isMandatoryUpdate)
            {
                Debug.Log($"[VERSION-CHECK] No mandatory update required for client v{currentVersion}.");
                yield break;
            }

            string latestLabel = string.IsNullOrWhiteSpace(response.latestVersion)
                ? "a new version"
                : $"v{response.latestVersion.Trim()}";

            // Đợi màn hình StartupLoadingPanel kết thúc rồi mới hiện thông báo trên màn hình Login
            while (StartupLoadingUI.Instance != null && StartupLoadingUI.Instance.gameObject.activeInHierarchy)
            {
                yield return null;
            }

            Debug.LogWarning($"[VERSION-CHECK] Mandatory update required: v{currentVersion} -> {latestLabel}");
            NotificationPopupUI.ShowPersistentBlocking(
                $"Update required ({latestLabel})!\nPlease close the game and download the latest version from our website.",
                new Color(0.76f, 0.08f, 0.08f, 1f)
            );
        }
    }
}
