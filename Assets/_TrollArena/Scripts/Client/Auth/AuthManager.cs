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

        public UserData CurrentUser { get; private set; }
        public string AccessToken { get; private set; }
        public string RefreshToken { get; private set; }

        public bool IsLoggedIn =>
            CurrentUser != null &&
            !string.IsNullOrEmpty(AccessToken);

        public bool IsLoggingIn { get; private set; }

        public event Action<UserData> OnLoginSuccess;
        public event Action<string> OnLoginFailed;
        public event Action OnLogout;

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

        public void Login(string username, string password)
        {
            if (IsLoggingIn)
                return;

            username = username?.Trim();

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password))
            {
                OnLoginFailed?.Invoke(
                    "Vui lòng nhập tài khoản và mật khẩu."
                );
                return;
            }

            if (authApiClient == null)
            {
                OnLoginFailed?.Invoke(
                    "AuthApiClient chưa được cấu hình."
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
                HandleLoginError("Dữ liệu đăng nhập không hợp lệ.");
                return;
            }

            CurrentUser = response.user;
            AccessToken = response.accessToken;
            RefreshToken = response.refreshToken;

            Debug.Log(
                $"[AUTH] Login successful: {CurrentUser.username}"
            );

            OnLoginSuccess?.Invoke(CurrentUser);
        }

        private void HandleLoginError(string error)
        {
            Debug.LogWarning($"[AUTH] Login failed: {error}");

            OnLoginFailed?.Invoke(error);
        }

        public void ClearSession()
        {
            CurrentUser = null;
            AccessToken = null;
            RefreshToken = null;

            OnLogout?.Invoke();
        }
    }
}