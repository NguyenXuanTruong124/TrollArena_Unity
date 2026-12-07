using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.UI.Login;
using TrollArena.Client.UI.Common;

namespace TrollArena.Client.UI.ForgotPassword
{
    public class ResetPasswordVerificationUI : MonoBehaviour
    {
        [Header("Header Info")]
        [SerializeField] private TMP_Text descriptionText; // "We've sent a 6-digit code to..."
        [Tooltip("Màu chữ hiển thị email (chọn trực tiếp bằng bảng màu trên Inspector)")]
        [SerializeField] private Color emailTextColor = new Color(0.08f, 0.45f, 0.95f, 1f);

        [Header("OTP Inputs & Display")]
        [Tooltip("Gán 6 TextMeshProUGUI của Text_01 đến Text_06 để hiển thị 6 số")]
        [SerializeField] private TMP_Text[] digitTexts = new TMP_Text[6];

        [Tooltip("Tùy chọn: Để trống (None) nếu không có InputField riêng cho OTP")]
        [SerializeField] private TMP_InputField otpInputField;

        [Header("New Password Input")]
        [SerializeField] private TMP_InputField newPasswordInput;

        [Header("Password Visibility")]
        [SerializeField] private Button togglePasswordVisibilityButton;
        [SerializeField] private GameObject openEyeVisual;
        [SerializeField] private GameObject closeEyeVisual;
        [SerializeField] private Sprite openEyeSprite;
        [SerializeField] private Sprite closeEyeSprite;

        private Image mainEyeImage;
        private GameObject mainEyeGo;
        private bool isPasswordVisible = false;

        [Header("Action Buttons")]
        [SerializeField] private Button verifyButton;           // Button_Verify
        [SerializeField] private Button resendButton;           // Button_resentCode / text_resentCode
        [SerializeField] private GameObject resendButtonObject; // Fallback nếu user kéo trực tiếp GameObject TextMeshPro
        [SerializeField] private Button backButton;             // Button_back

        [Header("Status & Error")]
        [SerializeField] private TMP_Text errorText;

        [Header("Panels & References")]
        [SerializeField] private GameObject verificationResetPasswordPanel;
        [SerializeField] private GameObject forgotPasswordPanel;
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private LoginUI loginUI;

        private AuthManager subscribedAuthManager;
        private string currentEmail = "";
        private string currentOtp = "";

        private float resendCooldown = 0f;
        private string originalResendButtonText = "Didn't receive the code? Resend";
        private TMP_Text resendButtonLabel;

        private void OnValidate()
        {
            // Tránh việc inspector vô tình gán newPasswordInput vào ô otpInputField
            if (otpInputField != null && newPasswordInput != null && otpInputField == newPasswordInput)
            {
                otpInputField = null;
            }
        }

        private void Awake()
        {
            if (newPasswordInput == null)
            {
                Transform foundInput = transform.Find("Table/table_white/NewPassword/NewPassword_Input");
                if (foundInput != null) newPasswordInput = foundInput.GetComponent<TMP_InputField>();
            }

            // Nếu otpInputField bị trỏ nhầm vào newPasswordInput thì tách ra
            if (otpInputField != null && newPasswordInput != null && otpInputField == newPasswordInput)
            {
                otpInputField = null;
            }

            if (resendButton == null && resendButtonObject != null)
            {
                resendButton = resendButtonObject.GetComponent<Button>();
                if (resendButton == null)
                {
                    resendButton = resendButtonObject.AddComponent<Button>();
                }
            }

            if (resendButton != null)
            {
                resendButtonLabel = resendButton.GetComponentInChildren<TMP_Text>();
                if (resendButtonLabel != null)
                {
                    originalResendButtonText = resendButtonLabel.text;
                }
            }
        }

        private void OnEnable()
        {
            RectTransform rt = GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = Vector2.zero;
        }

        private void Start()
        {
            // Tự động tìm Button_Verify
            if (verifyButton == null)
            {
                Transform foundBtn = transform.Find("Table/table_white/Button_Verify");
                if (foundBtn != null) verifyButton = foundBtn.GetComponent<Button>();
            }

            // Tự động tìm Button_back
            if (backButton == null)
            {
                Transform foundBtn = transform.Find("Table/table_white/Button_back");
                if (foundBtn != null) backButton = foundBtn.GetComponent<Button>();
            }

            // Tự động tìm resend button
            if (resendButton == null)
            {
                Transform foundResend = transform.Find("Table/table_white/Button_resentCode");
                if (foundResend == null) foundResend = transform.Find("Table/table_white/text_resentCode");
                if (foundResend != null)
                {
                    resendButton = foundResend.GetComponent<Button>();
                    if (resendButton == null) resendButton = foundResend.gameObject.AddComponent<Button>();
                }
            }

            // Tự động tìm newPasswordInput
            if (newPasswordInput == null)
            {
                Transform foundInput = transform.Find("Table/table_white/NewPassword/NewPassword_Input");
                if (foundInput != null) newPasswordInput = foundInput.GetComponent<TMP_InputField>();
            }

            if (otpInputField != null && newPasswordInput != null && otpInputField == newPasswordInput)
            {
                otpInputField = null;
            }

            if (verifyButton != null)
            {
                verifyButton.onClick.AddListener(HandleVerifyClicked);
            }

            if (resendButton != null)
            {
                resendButton.onClick.AddListener(HandleResendClicked);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBackClicked);
            }

            if (otpInputField != null && otpInputField != newPasswordInput)
            {
                otpInputField.characterLimit = 6;
                otpInputField.contentType = TMP_InputField.ContentType.IntegerNumber;
                otpInputField.onValueChanged.RemoveListener(OnOtpInputValueChanged);
                otpInputField.onValueChanged.AddListener(OnOtpInputValueChanged);
            }

            if (newPasswordInput != null)
            {
                newPasswordInput.contentType = TMP_InputField.ContentType.Password;
                newPasswordInput.ForceLabelUpdate();
            }

            SetupPasswordToggle();
            SetupDigitBoxClickHandlers();

            subscribedAuthManager = AuthManager.Instance;
            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnResetPasswordSuccess += HandleResetSuccess;
                subscribedAuthManager.OnResetPasswordFailed += HandleResetFailed;
                subscribedAuthManager.OnResendOtpSuccess += HandleResendSuccess;
                subscribedAuthManager.OnResendOtpFailed += HandleResendFailed;
            }

            ClearInputs();
        }

        private void SetupDigitBoxClickHandlers()
        {
            if (digitTexts == null) return;
            for (int i = 0; i < digitTexts.Length; i++)
            {
                if (digitTexts[i] == null) continue;

                GameObject targetObj = (digitTexts[i].transform.parent != null && digitTexts[i].transform.parent != transform)
                    ? digitTexts[i].transform.parent.gameObject
                    : digitTexts[i].gameObject;

                Button btn = targetObj.GetComponent<Button>();
                if (btn == null)
                {
                    btn = targetObj.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                }
                btn.onClick.RemoveListener(OnOtpDigitBoxClicked);
                btn.onClick.AddListener(OnOtpDigitBoxClicked);
            }
        }

        private void OnOtpDigitBoxClicked()
        {
            // Bỏ focus ô New Password để quay lại nhận phím cho OTP
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            if (newPasswordInput != null)
            {
                newPasswordInput.DeactivateInputField();
            }
        }

        private void OnDestroy()
        {
            if (verifyButton != null)
            {
                verifyButton.onClick.RemoveListener(HandleVerifyClicked);
            }

            if (resendButton != null)
            {
                resendButton.onClick.RemoveListener(HandleResendClicked);
            }

            if (backButton != null)
            {
                backButton.onClick.RemoveListener(HandleBackClicked);
            }

            if (otpInputField != null && otpInputField != newPasswordInput)
            {
                otpInputField.onValueChanged.RemoveListener(OnOtpInputValueChanged);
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
                subscribedAuthManager.OnResetPasswordSuccess -= HandleResetSuccess;
                subscribedAuthManager.OnResetPasswordFailed -= HandleResetFailed;
                subscribedAuthManager.OnResendOtpSuccess -= HandleResendSuccess;
                subscribedAuthManager.OnResendOtpFailed -= HandleResendFailed;
            }
        }

        private void Update()
        {
            // Cập nhật bộ đếm thời gian gửi lại mã OTP
            if (resendCooldown > 0f)
            {
                resendCooldown -= Time.deltaTime;
                if (resendCooldown < 0f) resendCooldown = 0f;

                if (resendButton != null)
                {
                    resendButton.interactable = (resendCooldown <= 0f);
                }

                if (resendButtonLabel != null)
                {
                    if (resendCooldown > 0f)
                    {
                        resendButtonLabel.text = $"Resend in {Mathf.CeilToInt(resendCooldown)}s";
                    }
                    else
                    {
                        resendButtonLabel.text = originalResendButtonText;
                    }
                }
            }

            // Nếu người chơi đang gõ ở ô New Password:
            var kb = Keyboard.current;
            if (newPasswordInput != null && newPasswordInput.isFocused)
            {
                // Bấm Tab hoặc Esc để bỏ chọn ô New Password và chuyển về gõ OTP
                if (kb != null && (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                {
                    if (EventSystem.current != null)
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }
                    newPasswordInput.DeactivateInputField();
                }
                return; // KHÔNG xử lý phím cho OTP khi đang gõ Password
            }

            // Hỗ trợ gõ trực tiếp qua New Input System (khi người chơi không đang gõ ô New Password)
            if (gameObject.activeInHierarchy && 
                (otpInputField == null || !otpInputField.isFocused))
            {
                HandleNewInputSystemKeyboard();
            }
        }

        private void HandleNewInputSystemKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) AddDigit('0');
            else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) AddDigit('1');
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) AddDigit('2');
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) AddDigit('3');
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) AddDigit('4');
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) AddDigit('5');
            else if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) AddDigit('6');
            else if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) AddDigit('7');
            else if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) AddDigit('8');
            else if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) AddDigit('9');
            else if (kb.backspaceKey.wasPressedThisFrame)
            {
                if (currentOtp.Length > 0)
                {
                    currentOtp = currentOtp.Substring(0, currentOtp.Length - 1);
                    UpdateDigitVisuals();
                    if (otpInputField != null && otpInputField != newPasswordInput) otpInputField.text = currentOtp;
                }
            }
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                HandleVerifyClicked();
            }
        }

        private void AddDigit(char c)
        {
            if (currentOtp.Length < 6)
            {
                currentOtp += c;
                UpdateDigitVisuals();
                if (otpInputField != null && otpInputField != newPasswordInput) otpInputField.text = currentOtp;
            }
        }

        public void OpenVerification(string email)
        {
            currentEmail = email;
            currentOtp = "";

            if (descriptionText != null)
            {
                string hexColor = ColorUtility.ToHtmlStringRGB(emailTextColor);
                descriptionText.text = $"We've sent a 6-digit code to\n<color=#{hexColor}>{currentEmail}</color>";
            }

            if (errorText != null)
                errorText.ClearAnimatedError();

            ClearInputs();

            // Khởi động đếm ngược 60 giây gửi lại mã
            resendCooldown = 60f;
            if (resendButton != null) resendButton.interactable = false;

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (otpInputField != null && otpInputField != newPasswordInput)
            {
                otpInputField.text = "";
                otpInputField.ActivateInputField();
            }
        }

        private void OnOtpInputValueChanged(string val)
        {
            currentOtp = val;
            if (currentOtp.Length > 6)
            {
                currentOtp = currentOtp.Substring(0, 6);
            }
            UpdateDigitVisuals();
        }

        private void UpdateDigitVisuals()
        {
            for (int i = 0; i < 6; i++)
            {
                if (digitTexts != null && i < digitTexts.Length && digitTexts[i] != null)
                {
                    if (i < currentOtp.Length)
                    {
                        digitTexts[i].text = currentOtp[i].ToString();
                    }
                    else
                    {
                        digitTexts[i].text = "";
                    }
                }
            }

            if (errorText != null)
                errorText.ClearAnimatedError();
        }

        public void ClearInputs()
        {
            currentOtp = "";
            for (int i = 0; i < 6; i++)
            {
                if (digitTexts != null && i < digitTexts.Length && digitTexts[i] != null)
                {
                    digitTexts[i].text = "";
                }
            }
            if (otpInputField != null && otpInputField != newPasswordInput) otpInputField.text = "";
            if (newPasswordInput != null)
            {
                newPasswordInput.text = "";
                newPasswordInput.contentType = TMP_InputField.ContentType.Password;
                newPasswordInput.ForceLabelUpdate();
            }
            isPasswordVisible = false;
            UpdatePasswordVisibilityVisual();

            if (errorText != null) errorText.ClearAnimatedError();
        }

        private void SetupPasswordToggle()
        {
            // Tự động tìm con mắt trong NewPassword nếu chưa gán thủ công
            if (openEyeVisual == null)
            {
                Transform foundOpen = transform.Find("Table/table_white/NewPassword/Open_Eye");
                if (foundOpen == null) foundOpen = transform.Find("Table/Table_White/NewPassword/Open_Eye");
                if (foundOpen == null) foundOpen = transform.Find("Table/NewPassword/Open_Eye");
                if (foundOpen != null) openEyeVisual = foundOpen.gameObject;
            }

            if (closeEyeVisual == null)
            {
                Transform foundClose = transform.Find("Table/table_white/NewPassword/Close_Eye");
                if (foundClose == null) foundClose = transform.Find("Table/Table_White/NewPassword/Close_Eye");
                if (foundClose == null) foundClose = transform.Find("Table/NewPassword/Close_Eye");
                if (foundClose != null) closeEyeVisual = foundClose.gameObject;
            }

            mainEyeGo = openEyeVisual != null ? openEyeVisual : closeEyeVisual;
            if (mainEyeGo == null && togglePasswordVisibilityButton != null)
                mainEyeGo = togglePasswordVisibilityButton.gameObject;

            if (mainEyeGo == null)
                return;

            mainEyeImage = mainEyeGo.GetComponent<Image>();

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

            Button eyeBtn = mainEyeGo.GetComponent<Button>();
            if (eyeBtn == null) eyeBtn = mainEyeGo.AddComponent<Button>();
            eyeBtn.onClick.RemoveListener(TogglePasswordVisibility);
            eyeBtn.onClick.AddListener(TogglePasswordVisibility);

            if (togglePasswordVisibilityButton != null && togglePasswordVisibilityButton.gameObject != mainEyeGo)
            {
                togglePasswordVisibilityButton.onClick.RemoveListener(TogglePasswordVisibility);
                togglePasswordVisibilityButton.onClick.AddListener(TogglePasswordVisibility);
            }

            mainEyeGo.SetActive(true);
            mainEyeGo.transform.SetAsLastSibling();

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

            if (newPasswordInput != null)
            {
                newPasswordInput.contentType = isPasswordVisible
                    ? TMP_InputField.ContentType.Standard
                    : TMP_InputField.ContentType.Password;

                newPasswordInput.ForceLabelUpdate();
            }

            UpdatePasswordVisibilityVisual();
        }

        private void UpdatePasswordVisibilityVisual()
        {
            if (mainEyeImage != null)
            {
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
                if (openEyeVisual != null) openEyeVisual.SetActive(!isPasswordVisible);
                if (closeEyeVisual != null) closeEyeVisual.SetActive(isPasswordVisible);
            }
        }

        private void HandleVerifyClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (AuthManager.Instance == null)
            {
                ShowError("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            if (AuthManager.Instance.IsResettingPassword)
                return;

            if (string.IsNullOrWhiteSpace(currentEmail))
            {
                ShowError("Recovery email not found.");
                return;
            }

            if (currentOtp.Length != 6)
            {
                ShowError("Please enter the 6-digit OTP code.");
                return;
            }

            string newPassword = newPasswordInput != null ? newPasswordInput.text : "";
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                ShowError("New password must be at least 6 characters.");
                return;
            }

            if (errorText != null)
                errorText.ClearAnimatedError();

            Debug.Log($"[RESET PASSWORD UI] Gửi xác nhận đặt lại mật khẩu cho: {currentEmail}");
            AuthManager.Instance.ResetPassword(currentEmail, currentOtp, newPassword);
        }

        private void HandleResetSuccess(ResetPasswordResponse response)
        {
            Debug.Log($"[RESET PASSWORD UI] Đặt lại mật khẩu thành công: {response.message}");

            if (AuthManager.Instance != null && gameObject.activeInHierarchy)
            {
                AuthManager.Instance.StartCoroutine(ShowSuccessAndGoToLoginRoutine(response.message));
            }
            else
            {
                GoToLoginImmediately();
            }
        }

        private IEnumerator ShowSuccessAndGoToLoginRoutine(string msg)
        {
            if (errorText != null)
            {
                errorText.ShowAnimatedError("Password reset successfully! Returning to login...", Color.green);
            }

            yield return new WaitForSeconds(1.5f);

            GoToLoginImmediately();
        }

        private void GoToLoginImmediately()
        {
            if (verificationResetPasswordPanel != null)
                verificationResetPasswordPanel.SetActive(false);

            if (loginPanel != null)
            {
                RectTransform rt = loginPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                loginPanel.SetActive(true);
            }

            if (loginUI != null)
            {
                loginUI.ShowLoginPanel();
            }

            ClearInputs();
            if (errorText != null)
            {
                errorText.ClearAnimatedError();
            }
        }

        private void HandleResetFailed(string error)
        {
            ShowError(error);
        }

        private void HandleResendClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (resendCooldown > 0f)
                return;

            if (AuthManager.Instance == null)
            {
                ShowError("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            if (string.IsNullOrWhiteSpace(currentEmail))
            {
                ShowError("Recovery email not found.");
                return;
            }

            Debug.Log($"[RESET PASSWORD UI] Yêu cầu gửi lại OTP đặt lại mật khẩu cho: {currentEmail}");
            AuthManager.Instance.ResendOtp(currentEmail, "reset_password");
        }

        private void HandleResendSuccess(ResendOtpResponse response)
        {
            Debug.Log($"[RESET PASSWORD UI] Đã gửi lại mã OTP: {response.message}");

            if (errorText != null)
            {
                errorText.ShowAnimatedError("A new OTP code has been sent to your email!", Color.cyan);
            }

            resendCooldown = 60f;
            if (resendButton != null) resendButton.interactable = false;

            currentOtp = "";
            UpdateDigitVisuals();
            if (otpInputField != null && otpInputField != newPasswordInput) otpInputField.text = "";
        }

        private void HandleResendFailed(string error)
        {
            ShowError(error);
        }

        private void HandleBackClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (verificationResetPasswordPanel != null)
                verificationResetPasswordPanel.SetActive(false);

            if (forgotPasswordPanel != null)
            {
                RectTransform rt = forgotPasswordPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                forgotPasswordPanel.SetActive(true);
            }

            ClearInputs();
        }

        private void ShowError(string message)
        {
            if (errorText != null)
            {
                errorText.ShowAnimatedError(message, Color.red);
            }
            Debug.LogWarning($"[RESET PASSWORD UI] {message}");
        }
    }
}
