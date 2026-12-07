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
        public string BaseUrl => baseUrl;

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
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<LoginResponse>(
                request.downloadHandler.text
            );

            if (response == null ||
                response.user == null ||
                string.IsNullOrEmpty(response.accessToken))
            {
                onError?.Invoke("Login failed. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator Register(
            RegisterRequest registerData,
            Action<RegisterResponse> onSuccess,
            Action<string> onError)
        {
            string json = JsonUtility.ToJson(registerData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/register",
                UnityWebRequest.kHttpVerbPOST
            );

            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(json)
            );

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<RegisterResponse>(
                request.downloadHandler.text
            );

            if (response == null)
            {
                onError?.Invoke("Could not complete registration. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator VerifyOtp(
            VerifyOtpRequest verifyData,
            Action<VerifyOtpResponse> onSuccess,
            Action<string> onError)
        {
            string json = JsonUtility.ToJson(verifyData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/verify-otp",
                UnityWebRequest.kHttpVerbPOST
            );

            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(json)
            );

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<VerifyOtpResponse>(
                request.downloadHandler.text
            );

            if (response == null)
            {
                onError?.Invoke("Could not verify the code. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator ResendOtp(
            ResendOtpRequest resendData,
            Action<ResendOtpResponse> onSuccess,
            Action<string> onError)
        {
            string json = JsonUtility.ToJson(resendData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/resend-otp",
                UnityWebRequest.kHttpVerbPOST
            );

            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(json)
            );

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<ResendOtpResponse>(
                request.downloadHandler.text
            );

            if (response == null)
            {
                onError?.Invoke("Could not resend verification code. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator RequestPasswordReset(
            RequestPasswordResetRequest requestData,
            Action<RequestPasswordResetResponse> onSuccess,
            Action<string> onError)
        {
            string json = JsonUtility.ToJson(requestData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/request-password-reset",
                UnityWebRequest.kHttpVerbPOST
            );

            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<RequestPasswordResetResponse>(
                request.downloadHandler.text
            );

            if (response == null)
            {
                onError?.Invoke("Could not send password reset request. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator ResetPassword(
            ResetPasswordRequest resetData,
            Action<ResetPasswordResponse> onSuccess,
            Action<string> onError)
        {
            string json = JsonUtility.ToJson(resetData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/reset-password",
                UnityWebRequest.kHttpVerbPOST
            );

            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<ResetPasswordResponse>(
                request.downloadHandler.text
            );

            if (response == null)
            {
                onError?.Invoke("Could not reset password. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator GetMyProfile(
            string accessToken,
            Action<UserData> onSuccess,
            Action<string> onError)
        {
            using var request = UnityWebRequest.Get(
                $"{baseUrl.TrimEnd('/')}/api/users/me"
            );

            if (!string.IsNullOrEmpty(accessToken))
            {
                request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            }
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var user = JsonUtility.FromJson<UserData>(
                request.downloadHandler.text
            );

            if (user != null)
            {
                if (user.wallet != null && (user.wallets == null || (user.wallets.coins == 0 && user.wallets.gems == 0 && (user.wallet.coins > 0 || user.wallet.gems > 0))))
                {
                    user.wallets = user.wallet;
                }
                else if (user.wallets != null && (user.wallet == null || (user.wallet.coins == 0 && user.wallet.gems == 0 && (user.wallets.coins > 0 || user.wallets.gems > 0))))
                {
                    user.wallet = user.wallets;
                }
            }

            if (user == null || string.IsNullOrEmpty(user.id))
            {
                onError?.Invoke("Could not load user profile. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(user);
        }

        public IEnumerator UpdateProfile(
            string userId,
            string accessToken,
            UpdateProfileRequest updateData,
            Action<UpdateProfileResponse> onSuccess,
            Action<string> onError)
        {
            string json = JsonUtility.ToJson(updateData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/users/{userId}",
                "PATCH"
            );

            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(json)
            );

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            if (!string.IsNullOrEmpty(accessToken))
            {
                request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            }

            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<UpdateProfileResponse>(
                request.downloadHandler.text
            );

            if (response == null || response.user == null)
            {
                onError?.Invoke("Could not update profile. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        private string ExtractErrorMessage(UnityWebRequest request)
        {
            if (request == null) return "Something went wrong. Please try again.";

            string body = request.downloadHandler?.text;
            Debug.LogWarning($"[AUTH-API] HTTP {request.responseCode}: {request.error} | {body}");

            if (request.responseCode == 0 || string.IsNullOrWhiteSpace(body))
            {
                return "Unable to connect to the server. Please check your internet connection and try again.";
            }

            if (request.responseCode == 401 && body.Contains("SESSION_TERMINATED"))
            {
                AuthManager.Instance?.NotifySessionTerminated();
                return "Your account has been logged in from another device!";
            }

            if (request.responseCode >= 500)
            {
                return "Something went wrong on the server. Please try again later.";
            }

            try
            {
                // NestJS exception: {"statusCode": 400, "message": "...", ...}
                int msgIndex = body.IndexOf("\"message\":", StringComparison.OrdinalIgnoreCase);
                if (msgIndex >= 0)
                {
                    string sub = body.Substring(msgIndex + 10).TrimStart();
                    if (sub.StartsWith("\""))
                    {
                        int endQuote = FindUnescapedQuote(sub, 1);
                        if (endQuote > 1)
                        {
                            string extracted = sub.Substring(1, endQuote - 1).Replace("\\\"", "\"").Replace("\\\\", "\\");
                            if (!string.IsNullOrWhiteSpace(extracted))
                            {
                                return extracted;
                            }
                        }
                    }
                    else if (sub.StartsWith("["))
                    {
                        int endBracket = sub.IndexOf(']');
                        if (endBracket > 1)
                        {
                            string arrayContent = sub.Substring(1, endBracket - 1);
                            string[] items = arrayContent.Split(',');
                            if (items.Length > 0)
                            {
                                string firstItem = items[0].Trim().Trim('\"').Replace("\\\"", "\"");
                                if (!string.IsNullOrWhiteSpace(firstItem))
                                {
                                    return firstItem;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Fallback to friendly error below
            }

            return request.responseCode switch
            {
                401 => "Your session has expired. Please log in again.",
                403 => "You do not have permission to perform this action.",
                404 => "Requested resource was not found.",
                _ => "Something went wrong. Please try again."
            };
        }

        private static int FindUnescapedQuote(string text, int startIndex)
        {
            for (int i = startIndex; i < text.Length; i++)
            {
                if (text[i] == '\"')
                {
                    int backslashCount = 0;
                    for (int j = i - 1; j >= startIndex && text[j] == '\\'; j--)
                    {
                        backslashCount++;
                    }
                    if (backslashCount % 2 == 0)
                    {
                        return i;
                    }
                }
            }
            return -1;
        }
    
        public IEnumerator RefreshToken(
            string refreshToken,
            Action<RefreshTokenResponse> onSuccess,
            Action<string> onError)
        {
            var requestData = new RefreshTokenRequest
            {
                refreshToken = refreshToken
            };

            string json = JsonUtility.ToJson(requestData);

            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/refresh-token",
                UnityWebRequest.kHttpVerbPOST
            );

            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(json)
            );

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<RefreshTokenResponse>(
                request.downloadHandler.text
            );

            if (response == null || string.IsNullOrEmpty(response.accessToken))
            {
                onError?.Invoke("Session expired. Please log in again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator CreateSsoTicket(
            string accessToken,
            Action<SsoTicketResponse> onSuccess,
            Action<string> onError)
        {
            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/sso-ticket",
                UnityWebRequest.kHttpVerbPOST
            );

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            var response = JsonUtility.FromJson<SsoTicketResponse>(
                request.downloadHandler.text
            );

            if (response == null || string.IsNullOrEmpty(response.ticket))
            {
                onError?.Invoke("Could not open top-up page. Please try again.");
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        public IEnumerator CheckSession(
            string accessToken,
            Action<bool> onSuccess,
            Action<string> onError)
        {
            using var request = new UnityWebRequest(
                $"{baseUrl.TrimEnd('/')}/api/auth/session-check",
                UnityWebRequest.kHttpVerbGET
            );

            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            request.timeout = 5;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            onSuccess?.Invoke(true);
        }
    }
}
