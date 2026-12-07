using System;
using System.Collections;
using UnityEngine;

namespace TrollArena.Client.Auth
{
    public class AuthManager : MonoBehaviour
    {
        public static AuthManager Instance { get; private set; }

        [Header("Dependencies")]
        [SerializeField] private AuthApiClient authApiClient;
        public AuthApiClient ApiClient => authApiClient;

        public UserData CurrentUser { get; private set; }
        public string AccessToken { get; private set; }
        public string RefreshToken { get; private set; }

        public bool IsLoggedIn =>
            CurrentUser != null &&
            !string.IsNullOrEmpty(AccessToken);

        public bool IsLoggingIn { get; private set; }
        public bool IsRegistering { get; private set; }
        public bool IsVerifyingOtp { get; private set; }
        public bool IsResendingOtp { get; private set; }
        public bool IsRequestingPasswordReset { get; private set; }
        public bool IsResettingPassword { get; private set; }
        public bool IsLoadingProfile { get; private set; }
        public bool IsUpdatingProfile { get; private set; }
        public bool IsRefreshingToken { get; private set; }
        private Coroutine autoRefreshCoroutine;
        private Coroutine sessionHeartbeatCoroutine;
        private bool isTerminatingSession = false;

        // Login events
        public event Action<UserData> OnLoginSuccess;
        public event Action<string> OnLoginFailed;
        public event Action OnLogout;

        // Profile events
        public event Action<UserData> OnProfileLoaded;
        public event Action<string> OnProfileLoadFailed;
        public event Action<UserData> OnProfileUpdated;
        public event Action<string> OnProfileUpdateFailed;

        // Register events
        public event Action<RegisterResponse> OnRegisterSuccess;
        public event Action<string> OnRegisterFailed;

        // Verify OTP events
        public event Action<VerifyOtpResponse> OnVerifyOtpSuccess;
        public event Action<string> OnVerifyOtpFailed;

        // Resend OTP events
        public event Action<ResendOtpResponse> OnResendOtpSuccess;
        public event Action<string> OnResendOtpFailed;

        // Password Reset events
        public event Action<RequestPasswordResetResponse> OnRequestPasswordResetSuccess;
        public event Action<string> OnRequestPasswordResetFailed;
        public event Action<ResetPasswordResponse> OnResetPasswordSuccess;
        public event Action<string> OnResetPasswordFailed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            DontDestroyOnLoad(gameObject);

            if (authApiClient == null)
                authApiClient = GetComponent<AuthApiClient>();
        }

        private float lastFocusRefreshTime = 0f;

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && IsLoggedIn && !string.IsNullOrEmpty(AccessToken))
            {
                // Khi người chơi quay lại cửa sổ game (từ trình duyệt nạp tiền, v.v.)
                // Tự động tải lại hồ sơ để cập nhật số dư Gems / Coins mới nhất
                if (Time.unscaledTime - lastFocusRefreshTime > 2f)
                {
                    lastFocusRefreshTime = Time.unscaledTime;
                    Debug.Log("[AUTH] Game được focus trở lại, tự động cập nhật số dư ví...");
                    LoadMyProfile();
                }
            }
        }


        #region Login
        public void Login(string username, string password)
        {
            if (IsLoggingIn)
                return;

            username = username?.Trim();

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password))
            {
                OnLoginFailed?.Invoke(
                    "Please enter your username and password."
                );
                return;
            }

            if (authApiClient == null)
            {
                OnLoginFailed?.Invoke(
                    "Service is temporarily unavailable. Please restart the game."
                );
                return;
            }

            StartCoroutine(LoginRoutine(username, password));
        }

        private IEnumerator LoginRoutine(
            string username,
            string password)
        {
            IsLoggingIn = true;

            yield return authApiClient.Login(
                username,
                password,
                HandleLoginSuccess,
                HandleLoginError
            );

            IsLoggingIn = false;
        }

        private void HandleLoginSuccess(LoginResponse response)
        {
            if (response == null ||
                response.user == null ||
                string.IsNullOrEmpty(response.accessToken))
            {
                HandleLoginError("Login failed. Please try again.");
                return;
            }

            CurrentUser = response.user;
            AccessToken = response.accessToken;
            RefreshToken = response.refreshToken;

            Debug.Log(
                $"[AUTH] Login successful: {CurrentUser.username}"
            );

            if (autoRefreshCoroutine != null)
            {
                StopCoroutine(autoRefreshCoroutine);
            }
            autoRefreshCoroutine = StartCoroutine(AutoRefreshLoop());

            StartSessionHeartbeat();

            OnLoginSuccess?.Invoke(CurrentUser);
        }

        private void HandleLoginError(string error)
        {
            Debug.LogWarning($"[AUTH] Login failed: {error}");

            OnLoginFailed?.Invoke(error);
        }
        #endregion

        #region Register
        public void Register(string username, string email, string password, string displayName)
        {
            if (IsRegistering)
                return;

            username = username?.Trim();
            email = email?.Trim();
            displayName = displayName?.Trim();

            if (string.IsNullOrWhiteSpace(username))
            {
                OnRegisterFailed?.Invoke("Please enter your username.");
                return;
            }

            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
            {
                OnRegisterFailed?.Invoke("Please enter a valid email address.");
                return;
            }

            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                OnRegisterFailed?.Invoke("Password must be at least 6 characters.");
                return;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = username;
            }

            if (authApiClient == null)
            {
                OnRegisterFailed?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(RegisterRoutine(new RegisterRequest
            {
                username = username,
                email = email,
                password = password,
                displayName = displayName
            }));
        }

        private IEnumerator RegisterRoutine(RegisterRequest data)
        {
            IsRegistering = true;

            yield return authApiClient.Register(
                data,
                res =>
                {
                    Debug.Log($"[AUTH] Register OTP sent to: {res.email}");
                    OnRegisterSuccess?.Invoke(res);
                },
                err =>
                {
                    Debug.LogWarning($"[AUTH] Register failed: {err}");
                    OnRegisterFailed?.Invoke(err);
                }
            );

            IsRegistering = false;
        }
        #endregion

        #region Verify OTP
        public void VerifyOtp(string email, string otp)
        {
            if (IsVerifyingOtp)
                return;

            email = email?.Trim();
            otp = otp?.Trim();

            if (string.IsNullOrWhiteSpace(email))
            {
                OnVerifyOtpFailed?.Invoke("Missing email address for verification.");
                return;
            }

            if (string.IsNullOrWhiteSpace(otp) || otp.Length != 6)
            {
                OnVerifyOtpFailed?.Invoke("Please enter the 6-digit OTP code.");
                return;
            }

            if (authApiClient == null)
            {
                OnVerifyOtpFailed?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(VerifyOtpRoutine(new VerifyOtpRequest
            {
                email = email,
                otp = otp
            }));
        }

        private IEnumerator VerifyOtpRoutine(VerifyOtpRequest data)
        {
            IsVerifyingOtp = true;

            yield return authApiClient.VerifyOtp(
                data,
                res =>
                {
                    Debug.Log($"[AUTH] OTP Verified successfully for: {res.user?.username}");
                    OnVerifyOtpSuccess?.Invoke(res);
                },
                err =>
                {
                    Debug.LogWarning($"[AUTH] Verify OTP failed: {err}");
                    OnVerifyOtpFailed?.Invoke(err);
                }
            );

            IsVerifyingOtp = false;
        }
        #endregion

        #region Resend OTP
        public void ResendOtp(string email, string type = "register")
        {
            if (IsResendingOtp)
                return;

            email = email?.Trim();

            if (string.IsNullOrWhiteSpace(email))
            {
                OnResendOtpFailed?.Invoke("Missing email address to resend OTP.");
                return;
            }

            if (authApiClient == null)
            {
                OnResendOtpFailed?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(ResendOtpRoutine(new ResendOtpRequest
            {
                email = email,
                type = type
            }));
        }

        private IEnumerator ResendOtpRoutine(ResendOtpRequest data)
        {
            IsResendingOtp = true;

            yield return authApiClient.ResendOtp(
                data,
                res =>
                {
                    Debug.Log($"[AUTH] Resent OTP successfully: {res.message}");
                    OnResendOtpSuccess?.Invoke(res);
                },
                err =>
                {
                    Debug.LogWarning($"[AUTH] Resend OTP failed: {err}");
                    OnResendOtpFailed?.Invoke(err);
                }
            );

            IsResendingOtp = false;
        }
        #endregion

        #region Password Reset
        public void RequestPasswordReset(string email)
        {
            if (IsRequestingPasswordReset)
                return;

            email = email?.Trim();

            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
            {
                OnRequestPasswordResetFailed?.Invoke("Please enter a valid email address.");
                return;
            }

            if (authApiClient == null)
            {
                OnRequestPasswordResetFailed?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(RequestPasswordResetRoutine(new RequestPasswordResetRequest
            {
                email = email
            }));
        }

        private IEnumerator RequestPasswordResetRoutine(RequestPasswordResetRequest data)
        {
            IsRequestingPasswordReset = true;

            yield return authApiClient.RequestPasswordReset(
                data,
                res =>
                {
                    Debug.Log($"[AUTH] Password reset OTP sent to: {res.email}");
                    OnRequestPasswordResetSuccess?.Invoke(res);
                },
                err =>
                {
                    Debug.LogWarning($"[AUTH] Request password reset failed: {err}");
                    OnRequestPasswordResetFailed?.Invoke(err);
                }
            );

            IsRequestingPasswordReset = false;
        }

        public void ResetPassword(string email, string otp, string newPassword)
        {
            if (IsResettingPassword)
                return;

            email = email?.Trim();
            otp = otp?.Trim();

            if (string.IsNullOrWhiteSpace(email))
            {
                OnResetPasswordFailed?.Invoke("Missing recovery email address.");
                return;
            }

            if (string.IsNullOrWhiteSpace(otp) || otp.Length != 6)
            {
                OnResetPasswordFailed?.Invoke("Please enter the 6-digit OTP code.");
                return;
            }

            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                OnResetPasswordFailed?.Invoke("New password must be at least 6 characters.");
                return;
            }

            if (authApiClient == null)
            {
                OnResetPasswordFailed?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(ResetPasswordRoutine(new ResetPasswordRequest
            {
                email = email,
                otp = otp,
                newPassword = newPassword
            }));
        }

        private IEnumerator ResetPasswordRoutine(ResetPasswordRequest data)
        {
            IsResettingPassword = true;

            yield return authApiClient.ResetPassword(
                data,
                res =>
                {
                    Debug.Log($"[AUTH] Reset password success: {res.message}");
                    OnResetPasswordSuccess?.Invoke(res);
                },
                err =>
                {
                    Debug.LogWarning($"[AUTH] Reset password failed: {err}");
                    OnResetPasswordFailed?.Invoke(err);
                }
            );

            IsResettingPassword = false;
        }
        #endregion

        #region Profile Management
        public void LoadMyProfile()
        {
            if (IsLoadingProfile)
                return;

            if (string.IsNullOrEmpty(AccessToken))
            {
                OnProfileLoadFailed?.Invoke("Please log in to continue.");
                return;
            }

            if (authApiClient == null)
            {
                OnProfileLoadFailed?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(LoadMyProfileRoutine());
        }

        private IEnumerator LoadMyProfileRoutine()
        {
            IsLoadingProfile = true;

            yield return authApiClient.GetMyProfile(
                AccessToken,
                responseUser =>
                {
                    IsLoadingProfile = false;
                    CurrentUser = responseUser;
                    Debug.Log($"[AUTH] Profile loaded for: {CurrentUser.username} (Gems: {CurrentUser.ActiveWallet?.gems}, Coins: {CurrentUser.ActiveWallet?.coins})");
                    OnProfileLoaded?.Invoke(CurrentUser);
                },
                error =>
                {
                    IsLoadingProfile = false;
                    Debug.LogWarning($"[AUTH] Load profile failed: {error}");
                    OnProfileLoadFailed?.Invoke(error);
                }
            );
        }

        public void UpdateProfile(string displayName, string email, string avatar)
        {
            if (IsUpdatingProfile)
                return;

            if (CurrentUser == null || string.IsNullOrEmpty(CurrentUser.id))
            {
                OnProfileUpdateFailed?.Invoke("Account information not found. Please log in again.");
                return;
            }

            if (string.IsNullOrEmpty(AccessToken))
            {
                OnProfileUpdateFailed?.Invoke("Please log in to continue.");
                return;
            }

            if (authApiClient == null)
            {
                OnProfileUpdateFailed?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(UpdateProfileRoutine(displayName, email, avatar));
        }

        private IEnumerator UpdateProfileRoutine(string displayName, string email, string avatar)
        {
            IsUpdatingProfile = true;

            var requestData = new UpdateProfileRequest
            {
                displayName = displayName,
                email = email,
                avatar = avatar
            };

            yield return authApiClient.UpdateProfile(
                CurrentUser.id,
                AccessToken,
                requestData,
                response =>
                {
                    IsUpdatingProfile = false;
                    if (response.user != null)
                    {
                        // Giữ lại wallet nếu response cập nhật không chứa wallet hoặc trả về 0 trong khi CurrentUser đang có tiền
                        var oldWallet = CurrentUser?.ActiveWallet;
                        bool responseHasWallet = (response.user.wallet != null && (response.user.wallet.coins > 0 || response.user.wallet.gems > 0)) ||
                                                 (response.user.wallets != null && (response.user.wallets.coins > 0 || response.user.wallets.gems > 0));

                        if (!responseHasWallet && oldWallet != null && (oldWallet.coins > 0 || oldWallet.gems > 0))
                        {
                            response.user.wallets = oldWallet;
                            response.user.wallet = oldWallet;
                        }

                        CurrentUser = response.user;
                    }
                    Debug.Log($"[AUTH] Profile updated: {response.message}");
                    OnProfileUpdated?.Invoke(CurrentUser);
                },
                error =>
                {
                    IsUpdatingProfile = false;
                    Debug.LogWarning($"[AUTH] Update profile failed: {error}");
                    OnProfileUpdateFailed?.Invoke(error);
                }
            );
        }
        #endregion

        public void ClearSession()
        {
            StopSessionHeartbeat();

            if (autoRefreshCoroutine != null)
            {
                StopCoroutine(autoRefreshCoroutine);
                autoRefreshCoroutine = null;
            }

            CurrentUser = null;
            AccessToken = null;
            RefreshToken = null;

            OnLogout?.Invoke();
        }

        public void NotifySessionTerminated()
        {
            if (isTerminatingSession) return;
            isTerminatingSession = true;

            Debug.LogWarning("[AUTH] ⚠️ Phiên làm việc đã bị hủy do tài khoản đăng nhập trên thiết bị khác!");

            StopSessionHeartbeat();

            if (autoRefreshCoroutine != null)
            {
                StopCoroutine(autoRefreshCoroutine);
                autoRefreshCoroutine = null;
            }

            // Xóa thông tin đăng nhập
            CurrentUser = null;
            AccessToken = null;
            RefreshToken = null;

            // Hiển thị thông báo, sau khi thông báo mờ đi thì tự động đưa về Login
            TrollArena.Client.UI.Common.NotificationPopupUI.ShowError(
                "Your account has been logged in from another device!",
                2.8f,
                onComplete: () =>
                {
                    isTerminatingSession = false;

                    // Nếu đang trong Lobby hoặc Gameplay -> Ngắt kết nối phòng & chuyển về RoomMenu
                    bool inLobby = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Lobby").isLoaded;
                    bool inGameplay = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Gameplay").isLoaded;
                    if (inLobby || inGameplay)
                    {
                        if (Unity.Netcode.NetworkManager.Singleton != null &&
                            Unity.Netcode.NetworkManager.Singleton.IsListening)
                        {
                            Unity.Netcode.NetworkManager.Singleton.Shutdown();
                        }

                        Scene.ClientSceneManager.Instance?.ShowRoomMenu();
                    }

                    // Kích hoạt OnLogout để chuyển về màn hình đăng nhập LoginPanel
                    OnLogout?.Invoke();
                }
            );
        }

        #region Session Heartbeat
        private void StartSessionHeartbeat()
        {
            isTerminatingSession = false;
            if (sessionHeartbeatCoroutine != null)
            {
                StopCoroutine(sessionHeartbeatCoroutine);
            }
            sessionHeartbeatCoroutine = StartCoroutine(SessionHeartbeatLoop());
        }

        private void StopSessionHeartbeat()
        {
            if (sessionHeartbeatCoroutine != null)
            {
                StopCoroutine(sessionHeartbeatCoroutine);
                sessionHeartbeatCoroutine = null;
            }
        }

        private IEnumerator SessionHeartbeatLoop()
        {
            // Kiểm tra định kỳ mỗi 1.5 giây để phát hiện ngay khi có thiết bị khác đăng nhập
            while (IsLoggedIn && !string.IsNullOrEmpty(AccessToken))
            {
                yield return new WaitForSecondsRealtime(1.5f);

                if (!IsLoggedIn || string.IsNullOrEmpty(AccessToken) || isTerminatingSession)
                    break;

                if (authApiClient == null) continue;

                yield return authApiClient.CheckSession(
                    AccessToken,
                    isValid => { },
                    error =>
                    {
                        if (error != null && error.Contains("SESSION_TERMINATED"))
                        {
                            NotifySessionTerminated();
                        }
                    }
                );
            }
        }
        #endregion

        #region Refresh Token
        public void TryRefreshToken(Action onDone = null, Action<string> onFailed = null)
        {
            if (IsRefreshingToken || string.IsNullOrEmpty(RefreshToken))
            {
                onFailed?.Invoke("Session expired. Please log in again.");
                return;
            }

            StartCoroutine(RefreshTokenRoutine(onDone, onFailed));
        }

        private IEnumerator RefreshTokenRoutine(Action onDone, Action<string> onFailed)
        {
            IsRefreshingToken = true;

            yield return authApiClient.RefreshToken(
                RefreshToken,
                response =>
                {
                    AccessToken = response.accessToken;
                    if (!string.IsNullOrEmpty(response.refreshToken))
                    {
                        RefreshToken = response.refreshToken;
                    }
                    Debug.Log("[AUTH] ✅ Làm mới AccessToken thành công!");
                    IsRefreshingToken = false;
                    onDone?.Invoke();
                },
                error =>
                {
                    Debug.LogWarning($"[AUTH] ❌ Làm mới AccessToken thất bại: {error}");
                    IsRefreshingToken = false;
                    onFailed?.Invoke(error);

                    if (error != null && error.Contains("SESSION_TERMINATED"))
                    {
                        NotifySessionTerminated();
                    }
                }
            );
        }

        private IEnumerator AutoRefreshLoop()
        {
            while (IsLoggedIn)
            {
                // AccessToken có hạn 60 phút trên Backend -> Cứ 25 phút (1500s) tự động làm mới ngầm một lần
                yield return new WaitForSecondsRealtime(25 * 60f);

                if (IsLoggedIn && !string.IsNullOrEmpty(RefreshToken))
                {
                    Debug.Log("[AUTH] Đang tự động làm mới token ngầm theo chu kỳ 25 phút...");
                    TryRefreshToken();
                }
            }
        }
        #endregion
    
        #region SSO
        public void RequestSsoTicket(Action<string> onSuccess, Action<string> onError)
        {
            if (!IsLoggedIn || string.IsNullOrEmpty(AccessToken))
            {
                onError?.Invoke("Please log in to continue.");
                return;
            }

            if (authApiClient == null)
            {
                onError?.Invoke("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            StartCoroutine(
                authApiClient.CreateSsoTicket(
                    AccessToken,
                    response => onSuccess?.Invoke(response.ticket),
                    error => onError?.Invoke(error)
                )
            );
        }
        #endregion

        #region Match State
        [Serializable]
        private class UserMatchStatePayload
        {
            public string[] userIds;
        }

        public void NotifyStartMatch()
        {
            if (CurrentUser == null || string.IsNullOrEmpty(CurrentUser.id)) return;
            StartCoroutine(SendMatchStateRoutine(true));
        }

        public void NotifyEndMatch()
        {
            if (CurrentUser == null || string.IsNullOrEmpty(CurrentUser.id)) return;
            StartCoroutine(SendMatchStateRoutine(false));
        }

        private IEnumerator SendMatchStateRoutine(bool inMatch)
        {
            if (CurrentUser == null || string.IsNullOrEmpty(CurrentUser.id)) yield break;

            string baseUrl = authApiClient != null ? authApiClient.BaseUrl : "http://localhost:3000";
            string endpoint = inMatch ? "/api/matches/start" : "/api/matches/clear";
            string url = $"{baseUrl.TrimEnd('/')}{endpoint}";

            var payload = new UserMatchStatePayload { userIds = new string[] { CurrentUser.id } };
            string json = JsonUtility.ToJson(payload);

            using var request = new UnityEngine.Networking.UnityWebRequest(url, "POST");
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(AccessToken))
            {
                request.SetRequestHeader("Authorization", $"Bearer {AccessToken}");
            }
            request.SetRequestHeader("x-server-token", "trollarena_secure_cleanup_token_2026");
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.Log($"[AUTH-MATCH] 🎮 Đã cập nhật trạng thái is_in_match = {inMatch} lên Server cho User {CurrentUser.username} ({CurrentUser.id})");
            }
            else
            {
                Debug.LogWarning($"[AUTH-MATCH] ⚠️ Cập nhật trạng thái is_in_match = {inMatch} thất bại: {request.error}");
            }
        }
        #endregion

    }
}
