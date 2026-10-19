using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TrollArena.Client.Auth
{
    public class AuthApiClient : MonoBehaviour
    {
        [SerializeField]
        private string baseUrl = "http://localhost:3000";

        public IEnumerator Login(
            string username,
            string password,
            Action<LoginResponse> onSuccess,
            Action<string> onError)
        {
            var loginData = new LoginRequest
            {
                username = username,
                password = password
            };

            string json = JsonUtility.ToJson(loginData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/login",
                UnityWebRequest.kHttpVerbPOST
            );

            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(json)
            );

            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(
                    $"HTTP {request.responseCode}: " +
                    request.downloadHandler.text
                );
                yield break;
            }

            var response = JsonUtility.FromJson<LoginResponse>(
                request.downloadHandler.text
            );

            if (response == null ||
                response.user == null ||
                string.IsNullOrEmpty(response.accessToken))
            {
                onError?.Invoke("Invalid login response.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }
    }
}