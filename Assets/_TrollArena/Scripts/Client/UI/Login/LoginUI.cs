
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.Network;
using TrollArena.Client.UI.Common;

namespace TrollArena.Client.UI.Login
{
    public class LoginUI : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_InputField passwordInput;

        [Header("UI")]
        [SerializeField] private Button loginButton;
        [SerializeField] private TMP_Text loginButtonText;
        [SerializeField] private TMP_Text errorText;

        [Header("Panels")]
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private GameObject registerPanel;
        [SerializeField] private GameObject verificationPanel;
        [SerializeField] private GameObject roomMenuPanel;
        [SerializeField] private GameObject forgotPasswordPanel;
        [SerializeField] private GameObject verificationResetPasswordPanel;
        [SerializeField] private GameObject profilePanel;

        [Header("Switch To Register")]
        [SerializeField] private Button openRegisterButton;

        [Header("Switch To Forgot Password")]
        [SerializeField] private Button forgotPasswordButton;

        [Header("Password Visibility")]
        [SerializeField] private Button togglePasswordVisibilityButton;
        [SerializeField] private GameObject openEyeVisual;
        [SerializeField] private GameObject closeEyeVisual;
        [SerializeField] private Sprite openEyeSprite;
        [SerializeField] private Sprite closeEyeSprite;

        private Image mainEyeImage;
        private GameObject mainEyeGo;
        private AuthManager subscribedAuthManager;
        private bool isPasswordVisible = false;
        private Coroutine loginLoadingCoroutine;
        private string originalLoginButtonText = "LOG IN";

        private void Awake()
        {
            subscribedAuthManager = AuthManager.Instance;
            if (subscribedAuthManager != null)
            {
                // Đăng ký OnLogout ngay trong Awake để dù LoginPanel bị SetActive(false) khi từ Lobby/Gameplay quay về vẫn nhận được sự kiện đăng xuất
                subscribedAuthManager.OnLogout -= HandleLogout;
                subscribedAuthManager.OnLogout += HandleLogout;
            }

            bool alreadyLoggedIn = subscribedAuthManager != null && subscribedAuthManager.IsLoggedIn;

            // Nếu đã đăng nhập trước đó (ví dụ từ Lobby hoặc Gameplay trở về), hiển thị thẳng RoomMenuPanel
            if (loginPanel != null)
            {
                RectTransform rt = loginPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                loginPanel.SetActive(!alreadyLoggedIn);
            }
            if (registerPanel != null) registerPanel.SetActive(false);
            if (verificationPanel != null) verificationPanel.SetActive(false);
            if (roomMenuPanel != null) roomMenuPanel.SetActive(alreadyLoggedIn);
            if (forgotPasswordPanel != null) forgotPasswordPanel.SetActive(false);
            if (verificationResetPasswordPanel != null) verificationResetPasswordPanel.SetActive(false);

            if (profilePanel == null && transform.parent != null)
            {
                Transform foundProfile = transform.parent.Find("Profile_Panel");
                if (foundProfile != null) profilePanel = foundProfile.gameObject;
            }
            if (profilePanel != null) profilePanel.SetActive(false);

            HideRoomMenuSubPanels();

            // Xóa sạch text có sẵn để không bắt người chơi phải bấm xóa trước khi gõ
            ClearInputs();
        }

        private void Start()
        {
            ClearInputs();
            SetupPasswordToggle();

            subscribedAuthManager = AuthManager.Instance;
            bool alreadyLoggedIn = subscribedAuthManager != null && subscribedAuthManager.IsLoggedIn;

            if (loginPanel != null) loginPanel.SetActive(!alreadyLoggedIn);
            if (roomMenuPanel != null) roomMenuPanel.SetActive(alreadyLoggedIn);
            if (registerPanel != null) registerPanel.SetActive(false);
            if (verificationPanel != null) verificationPanel.SetActive(false);
            if (forgotPasswordPanel != null) forgotPasswordPanel.SetActive(false);
            if (verificationResetPasswordPanel != null) verificationResetPasswordPanel.SetActive(false);
            if (profilePanel != null) profilePanel.SetActive(false);

            HideRoomMenuSubPanels();

            if (loginButton != null)
            {
                loginButton.onClick.AddListener(HandleLoginClicked);
                if (loginButtonText == null)
                {
                    loginButtonText = loginButton.GetComponentInChildren<TMP_Text>();
                }
                if (loginButtonText != null)
                {
                    originalLoginButtonText = loginButtonText.text;
                }
            }
            else
            {
                Debug.LogError("[LOGIN UI] Login Button is null.");
            }

            if (openRegisterButton != null)
            {
                openRegisterButton.onClick.AddListener(HandleOpenRegisterClicked);
            }

            // Tự động tìm nút quên mật khẩu nếu chưa gán
            if (forgotPasswordButton == null)
            {
                Transform foundBtn = transform.Find("Table_Login/Buton_Forgetpassword");
                if (foundBtn == null) foundBtn = transform.Find("Table_Login/Button_Forgetpassword");
                if (foundBtn != null)
                {
                    forgotPasswordButton = foundBtn.GetComponent<Button>();
                    if (forgotPasswordButton == null) forgotPasswordButton = foundBtn.gameObject.AddComponent<Button>();
                }
            }

            if (forgotPasswordButton != null)
            {
                forgotPasswordButton.onClick.AddListener(HandleOpenForgotPasswordClicked);
            }

            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnLoginSuccess -= HandleLoginSuccess;
                subscribedAuthManager.OnLoginSuccess += HandleLoginSuccess;
                subscribedAuthManager.OnLoginFailed -= HandleLoginFailed;
                subscribedAuthManager.OnLoginFailed += HandleLoginFailed;
                subscribedAuthManager.OnLogout -= HandleLogout;
                subscribedAuthManager.OnLogout += HandleLogout;

                // Nếu đã đăng nhập trước đó (từ Lobby hoặc Gameplay quay về),
                // chỉ tải trước cache dữ liệu ngầm nếu cần, không kích hoạt popup và delay 1.2s
                if (alreadyLoggedIn)
                {
                    if (ShopApiClient.Instance != null)
                    {
                        ShopApiClient.Instance.PreloadAll();
                    }
                }
            }
            else
            {
                Debug.LogError("[LOGIN UI] AuthManager not found.");
            }

            if (errorText != null)
                errorText.ClearAnimatedError();
        }

        private void HandleOpenRegisterClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (registerPanel != null)
            {
                RectTransform rt = registerPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                registerPanel.SetActive(true);
            }

            if (loginPanel != null)
            {
                loginPanel.SetActive(false);
            }

            if (roomMenuPanel != null)
            {
                roomMenuPanel.SetActive(false);
            }
        }

        private void HandleOpenForgotPasswordClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (forgotPasswordPanel != null)
            {
                RectTransform rt = forgotPasswordPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                forgotPasswordPanel.SetActive(true);
            }

            if (loginPanel != null)
            {
                loginPanel.SetActive(false);
            }

            if (roomMenuPanel != null)
            {
                roomMenuPanel.SetActive(false);
            }
        }

        public void ShowLoginPanel(string prefillUsername = null)
        {
            StopLoginAnimation();

            if (loginPanel != null)
            {
                RectTransform rt = loginPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                loginPanel.SetActive(true);
            }
            if (registerPanel != null) registerPanel.SetActive(false);
            if (verificationPanel != null) verificationPanel.SetActive(false);
            if (roomMenuPanel != null) roomMenuPanel.SetActive(false);
            if (forgotPasswordPanel != null) forgotPasswordPanel.SetActive(false);
            if (verificationResetPasswordPanel != null) verificationResetPasswordPanel.SetActive(false);

            if (profilePanel != null) profilePanel.SetActive(false);
            HideRoomMenuSubPanels(includeSettings: true);

            if (errorText != null) errorText.ClearAnimatedError();
            if (!string.IsNullOrEmpty(prefillUsername) && usernameInput != null)
            {
                usernameInput.text = prefillUsername;
            }
        }

        private void HideRoomMenuSubPanels(bool includeSettings = false)
        {
            if (transform.parent == null) return;

            string[] subPanelNames =
            {
                "ShopPanel",
                "InventoryPanel",
                "CreateRoomPanel",
                "JoinRoomPanel",
                "JoinRoom_Panel",
                "MatchHistoryPanel",
                "MatchDetailsPanel",
                "Setting_panel",
                "HowtoplayPanel",
                "ChangeAvatarPanel",
                "ExitConfirmPopup"
            };

            foreach (string panelName in subPanelNames)
            {
                if (!includeSettings && (panelName == "Setting_panel" || panelName == "HowtoplayPanel"))
                    continue;

                Transform found = transform.parent.Find(panelName);
                if (found == null) continue;

                // Dừng & xóa sạch các ParticleSystem (ví dụ Glow_Particles trên nút chế độ CreateRoomPanel)
                foreach (var ps in found.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                found.gameObject.SetActive(false);
            }
        }

        private void ClearInputs()
        {
            if (usernameInput != null)
                usernameInput.text = "";

            if (passwordInput != null)
            {
                passwordInput.text = "";
                passwordInput.contentType = TMP_InputField.ContentType.Password;
                passwordInput.ForceLabelUpdate();
            }
        }

        private void SetupPasswordToggle()
        {
            // Chọn GameObject chính (ưu tiên openEyeVisual vì đã nằm đúng vị trí)
            mainEyeGo = openEyeVisual != null ? openEyeVisual : closeEyeVisual;
            if (mainEyeGo == null && togglePasswordVisibilityButton != null)
                mainEyeGo = togglePasswordVisibilityButton.gameObject;

            if (mainEyeGo == null)
                return;

            mainEyeImage = mainEyeGo.GetComponent<Image>();

            // Lấy sprite tự động nếu chưa gán
            if (openEyeSprite == null && openEyeVisual != null)
            {
                Image img = openEyeVisual.GetComponent<Image>();
                if (img != null) openEyeSprite = img.sprite;
            }

            if (closeEyeSprite == null && closeEyeVisual != null)
            {
                Image img = closeEyeVisual.GetComponent<Image>();
                if (img != null) closeEyeSprite = img.sprite;
            }

            // Gắn Button lên con mắt chính để click là ăn
            Button eyeBtn = mainEyeGo.GetComponent<Button>();
            if (eyeBtn == null) eyeBtn = mainEyeGo.AddComponent<Button>();
            eyeBtn.onClick.RemoveListener(TogglePasswordVisibility);
            eyeBtn.onClick.AddListener(TogglePasswordVisibility);

            if (togglePasswordVisibilityButton != null && togglePasswordVisibilityButton.gameObject != mainEyeGo)
            {
                togglePasswordVisibilityButton.onClick.RemoveListener(TogglePasswordVisibility);
                togglePasswordVisibilityButton.onClick.AddListener(TogglePasswordVisibility);
            }

            // Đảm bảo con mắt chính luôn bật và nổi lên trên cùng
            mainEyeGo.SetActive(true);
            mainEyeGo.transform.SetAsLastSibling();

            // Nếu closeEyeVisual là GameObject khác, ẩn nó đi vì ta đổi Sprite trực tiếp trên con mắt chính
            if (closeEyeVisual != null && closeEyeVisual != mainEyeGo)
            {
                closeEyeVisual.SetActive(false);
            }

            isPasswordVisible = false;
            UpdatePasswordVisibilityVisual();
        }

        public void TogglePasswordVisibility()
        {
            AudioManager.Instance?.PlayButtonClick();
            isPasswordVisible = !isPasswordVisible;

            if (passwordInput != null)
            {
                passwordInput.contentType = isPasswordVisible
                    ? TMP_InputField.ContentType.Standard
                    : TMP_InputField.ContentType.Password;

                passwordInput.ForceLabelUpdate();
            }

            UpdatePasswordVisibilityVisual();
        }

        private void UpdatePasswordVisibilityVisual()
        {
            if (mainEyeImage != null)
            {
                // Khi đang hiện mật khẩu (123456): hiện icon con mắt đóng / gạch chéo để người dùng bấm vào ẨN lại
                // Khi đang ẩn mật khẩu (******): hiện icon con mắt mở để người dùng bấm vào MỞ ra xem
                Sprite targetSprite = isPasswordVisible ? closeEyeSprite : openEyeSprite;
                if (targetSprite != null)
                {
                    mainEyeImage.sprite = targetSprite;
                }

                if (mainEyeGo != null)
                {
                    mainEyeGo.SetActive(true);
                    mainEyeGo.transform.SetAsLastSibling();
                }
            }
            else
            {
                // Fallback nếu không có Image component
                if (openEyeVisual != null) openEyeVisual.SetActive(!isPasswordVisible);
                if (closeEyeVisual != null) closeEyeVisual.SetActive(isPasswordVisible);
            }
        }

        private void OnDestroy()
        {
            StopLoginAnimation();

            if (loginButton != null)
            {
                loginButton.onClick.RemoveListener(HandleLoginClicked);
            }

            if (openRegisterButton != null)
            {
                openRegisterButton.onClick.RemoveListener(HandleOpenRegisterClicked);
            }

            if (forgotPasswordButton != null)
            {
                forgotPasswordButton.onClick.RemoveListener(HandleOpenForgotPasswordClicked);
            }

            if (togglePasswordVisibilityButton != null)
            {
                togglePasswordVisibilityButton.onClick.RemoveListener(TogglePasswordVisibility);
            }

            if (mainEyeGo != null)
            {
                Button btn = mainEyeGo.GetComponent<Button>();
                if (btn != null) btn.onClick.RemoveListener(TogglePasswordVisibility);
            }

            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnLoginSuccess -= HandleLoginSuccess;
                subscribedAuthManager.OnLoginFailed -= HandleLoginFailed;
                subscribedAuthManager.OnLogout -= HandleLogout;
            }
        }

        private void HandleLogout()
        {
            ShowLoginPanel();
        }

        private void HandleLoginClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            Debug.Log("[LOGIN UI] Login button clicked");

            if (AuthManager.Instance == null)
            {
                ShowError("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            if (usernameInput == null || passwordInput == null)
            {
                ShowError("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            if (AuthManager.Instance.IsLoggingIn)
                return;

            if (errorText != null)
                errorText.ClearAnimatedError();

            StartLoginAnimation();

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

            StopLoginAnimation();

            if (passwordInput != null)
                passwordInput.text = "";

            StartCoroutine(ShowSuccessAndTransitionRoutine(user));
        }

        private System.Collections.IEnumerator ShowSuccessAndTransitionRoutine(UserData user)
        {
            // 1. Hiển thị thông báo thành công trên Popup trước
            NotificationPopupUI.ShowSuccess("Login successful!");

            // ⚡ Kích hoạt tải ngầm toàn bộ dữ liệu Shop & Kho đồ vào RAM ngay trong lúc chờ 1.2s
            if (ShopApiClient.Instance != null)
            {
                ShopApiClient.Instance.PreloadAll();
            }

            if (loginButton != null)
                loginButton.interactable = false;

            // 2. Chờ 1.2 giây để người chơi nhìn rõ thông báo thành công
            yield return new WaitForSeconds(1.2f);

            if (loginButton != null)
                loginButton.interactable = true;

            if (roomMenuPanel == null || loginPanel == null)
            {
                Debug.LogError(
                    "[LOGIN UI] LoginPanel or RoomMenuPanel is null."
                );
                yield break;
            }

            // 3. Sau đó mới chuyển sang màn hình RoomMenu
            roomMenuPanel.SetActive(true);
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

            StopLoginAnimation();

            ShowError(error);
        }

        #region Login Loading Animation
        private void StartLoginAnimation()
        {
            StopLoginAnimation();
            loginLoadingCoroutine = StartCoroutine(AnimateLoginDotsRoutine());
        }

        private void StopLoginAnimation()
        {
            if (loginLoadingCoroutine != null)
            {
                StopCoroutine(loginLoadingCoroutine);
                loginLoadingCoroutine = null;
            }

            if (loginButtonText != null && !string.IsNullOrEmpty(originalLoginButtonText))
            {
                loginButtonText.text = originalLoginButtonText;
            }

            if (loginButton != null)
            {
                loginButton.interactable = true;
            }
        }

        private System.Collections.IEnumerator AnimateLoginDotsRoutine()
        {
            if (loginButton != null)
            {
                loginButton.interactable = false;
            }

            string[] frames = new string[] { "LOGGING IN .", "LOGGING IN . .", "LOGGING IN . . ." };
            int index = 0;

            while (true)
            {
                if (loginButtonText != null)
                {
                    loginButtonText.text = frames[index];
                }
                index = (index + 1) % frames.Length;
                yield return new WaitForSeconds(0.35f);
            }
        }
        #endregion

        private void ShowError(string message)
        {
            if (message != null && (message.Contains("currently in a match") || message.Contains("trận đấu")))
            {
                message = "This account is currently in a match. Please wait until it ends!";
                NotificationPopupUI.ShowError(message);
            }

            if (errorText != null)
            {
                errorText.ShowAnimatedError(message);
            }
            else
            {
                NotificationPopupUI.ShowError(message);
            }

            Debug.LogWarning($"[LOGIN UI] {message}");
        }
    }
}
