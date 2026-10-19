
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Auth;
using TrollArena.Client.Network;

namespace TrollArena.Client.UI.Login
{
    public class LoginUI : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_InputField passwordInput;

        [Header("UI")]
        [SerializeField] private Button loginButton;
        [SerializeField] private TMP_Text errorText;

        [Header("Panels")]
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private GameObject roomMenuPanel;

        private AuthManager subscribedAuthManager;

        private void Start()
        {
            if (loginButton != null)
            {
                loginButton.onClick.AddListener(HandleLoginClicked);
            }
            else
            {
                Debug.LogError("[LOGIN UI] Login Button is null.");
            }

            subscribedAuthManager = AuthManager.Instance;

            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnLoginSuccess += HandleLoginSuccess;
                subscribedAuthManager.OnLoginFailed += HandleLoginFailed;

                // Nếu đã đăng nhập trước đó
                if (subscribedAuthManager.IsLoggedIn)
                {
                    HandleLoginSuccess(subscribedAuthManager.CurrentUser);
                }
            }
            else
            {
                Debug.LogError("[LOGIN UI] AuthManager not found.");
            }

            if (errorText != null)
                errorText.text = "";
        }

        private void OnDestroy()
        {
            if (loginButton != null)
            {
                loginButton.onClick.RemoveListener(HandleLoginClicked);
            }

            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnLoginSuccess -= HandleLoginSuccess;
                subscribedAuthManager.OnLoginFailed -= HandleLoginFailed;
            }
        }

        private void HandleLoginClicked()
        {
            Debug.Log("[LOGIN UI] Login button clicked");

            if (AuthManager.Instance == null)
            {
                ShowError("AuthManager chưa được khởi tạo.");
                return;
            }

            if (usernameInput == null || passwordInput == null)
            {
                ShowError("Username hoặc Password Input chưa được gán.");
                return;
            }

            if (AuthManager.Instance.IsLoggingIn)
                return;

            if (errorText != null)
                errorText.text = "";

            AuthManager.Instance.Login(
                usernameInput.text,
                passwordInput.text
            );
        }

        private void HandleLoginSuccess(UserData user)
        {
            Debug.Log(
                $"[LOGIN UI] Login successful. Welcome {user.displayName}"
            );

            if (passwordInput != null)
                passwordInput.text = "";

            // Tự động kết nối Game Server ngay khi Login thành công
            ClientMultiplayerBootstrap bootstrap = FindFirstObjectByType<ClientMultiplayerBootstrap>();
            if (bootstrap != null)
            {
                bootstrap.Connect();
            }

            if (roomMenuPanel == null || loginPanel == null)
            {
                Debug.LogError(
                    "[LOGIN UI] LoginPanel or RoomMenuPanel is null."
                );
                return;
            }

            // Hiển thị màn hình Create Room / Join Room
            roomMenuPanel.SetActive(true);

            // Ẩn màn hình Login
            loginPanel.SetActive(false);

            Debug.Log(
                "[LOGIN UI] Switched to RoomMenuPanel successfully."
            );
        }

        private void HandleLoginFailed(string error)
        {
            Debug.LogWarning(
                $"[LOGIN UI] Login failed: {error}"
            );

            ShowError(error);
        }

        private void ShowError(string message)
        {
            if (errorText != null)
            {
                errorText.text = message;
            }

            Debug.LogWarning($"[LOGIN UI] {message}");
        }
    }
}
