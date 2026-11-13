using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TrollArena.Client.Auth;

namespace TrollArena.Client.Network
{
    [Serializable]
    public class ManagedRoomInfo
    {
        public string roomId;
        public string relayTicket;
        public string serverIp;
        public int port;
        public string status;
    }

    [Serializable]
    public class RoomApiError
    {
        public string message;
    }

    public class ServerManagerApi : MonoBehaviour
    {
        [Header("Server Manager HTTP API (NestJS)")]
        [Tooltip("Nếu bật, ServerManagerApi tự động đồng bộ lấy chung URL với AuthApiClient")]
        [SerializeField]
        private bool syncWithAuthApi = true;

        [SerializeField]
        private string baseUrl = "http://localhost:3000";

        [SerializeField]
        private float requestTimeout = 45f;

        public string GetEffectiveBaseUrl()
        {
            if (syncWithAuthApi)
            {
                if (AuthManager.Instance != null && AuthManager.Instance.ApiClient != null && !string.IsNullOrEmpty(AuthManager.Instance.ApiClient.BaseUrl))
                {
                    return AuthManager.Instance.ApiClient.BaseUrl;
                }
                var authClient = FindFirstObjectByType<AuthApiClient>();
                if (authClient != null && !string.IsNullOrEmpty(authClient.BaseUrl))
                {
                    return authClient.BaseUrl;
                }
            }
            return !string.IsNullOrEmpty(baseUrl) ? baseUrl : "http://localhost:3000";
        }

        public IEnumerator CreateRoom(
            Action<ManagedRoomInfo> onSuccess,
            Action<string> onError)
        {
            yield return RequestRoom(
                UnityWebRequest.kHttpVerbPOST,
                "/api/rooms",
                onSuccess,
                onError
            );
        }

        public IEnumerator GetRoom(
            string roomId,
            Action<ManagedRoomInfo> onSuccess,
            Action<string> onError)
        {
            string safeId = UnityWebRequest.EscapeURL(
                roomId.Trim().ToUpperInvariant()
            );

            yield return RequestRoom(
                UnityWebRequest.kHttpVerbGET,
                "/api/rooms/" + safeId,
                onSuccess,
                onError
            );
        }

        private IEnumerator RequestRoom(
            string method,
            string path,
            Action<ManagedRoomInfo> onSuccess,
            Action<string> onError)
        {
            string effectiveBaseUrl = GetEffectiveBaseUrl();
            string url = effectiveBaseUrl.TrimEnd('/') + path;

            Debug.Log($"[MANAGER API] Sending {method} to {url}");

            using (var request = new UnityWebRequest(url, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("X-TrollArena-Relay", "1");
                if (AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.AccessToken))
                    request.SetRequestHeader("Authorization", "Bearer " + AuthManager.Instance.AccessToken);
                request.timeout = Mathf.Max(
                    1,
                    Mathf.CeilToInt(requestTimeout)
                );

                if (method == UnityWebRequest.kHttpVerbPOST)
                {
                    request.uploadHandler = new UploadHandlerRaw(
                        Array.Empty<byte>()
                    );
                    request.SetRequestHeader(
                        "Content-Type",
                        "application/json"
                    );
                }

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    string message = request.error;
                    try
                    {
                        var failure = JsonUtility.FromJson<RoomApiError>(request.downloadHandler.text);
                        if (!string.IsNullOrWhiteSpace(failure?.message)) message = failure.message;
                    }
                    catch (Exception) { }
                    onError?.Invoke($"Room service HTTP {request.responseCode}: {message}");
                    yield break;
                }

                ManagedRoomInfo room;

                try
                {
                    room = JsonUtility.FromJson<ManagedRoomInfo>(
                        request.downloadHandler.text
                    );
                }
                catch (Exception ex)
                {
                    onError?.Invoke(
                        "Invalid Server Manager response: " + ex.Message
                    );
                    yield break;
                }

                if (room == null ||
                    string.IsNullOrWhiteSpace(room.roomId) ||
                    string.IsNullOrWhiteSpace(room.serverIp) ||
                    room.port < 1 ||
                    room.port > 65535)
                {
                    onError?.Invoke(
                        "Server Manager returned invalid room data."
                    );
                    yield break;
                }

                Debug.Log(
                    $"[MANAGER API] Room={room.roomId}, " +
                    $"Endpoint={room.serverIp}:{room.port}, " +
                    $"Status={room.status}"
                );

                onSuccess?.Invoke(room);
            }
        }
    }
}
