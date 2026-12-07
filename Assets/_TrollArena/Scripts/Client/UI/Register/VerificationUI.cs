using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.UI.Login;
using TrollArena.Client.UI.Common;

namespace TrollArena.Client.UI.Register
{
    public class VerificationUI : MonoBehaviour
    {
        [Header("Header Info")]
        [SerializeField] private TMP_Text descriptionText; // "We've sent a 6-digit code to example@gmail.com"
        [Tooltip("Màu chữ hiển thị email (chọn trực tiếp bằng bảng màu trên Inspector)")]
        [SerializeField] private Color emailTextColor = new Color(0.08f, 0.45f, 0.95f, 1f);

        [Header("OTP Inputs & Display")]
        [Tooltip("Gán 6 TextMeshProUGUI của Text_01 đến Text_06 để hiển thị 6 số")]
        [SerializeField] private TMP_Text[] digitTexts = new TMP_Text[6];

        [Tooltip("Tùy chọn: InputField ẩn hoặc đè lên để người chơi click gõ số (nếu có)")]
        [SerializeField] private TMP_InputField otpInputField;

        [Header("Action Buttons")]
        [SerializeField] private Button verifyButton;
        [SerializeField] private Button resendButton;           // text_resentCode
        [SerializeField] private GameObject resendButtonObject; // Fallback nếu user kéo trực tiếp GameObject TextMeshPro
        [SerializeField] private Button backButton;             // Button_back

        [Header("Status & Error")]
        [SerializeField] private TMP_Text errorText;

        [Header("Panels & References")]
        [SerializeField] private GameObject verificationPanel;
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private GameObject registerPanel;
        [SerializeField] private LoginUI loginUI;

        private AuthManager subscribedAuthManager;
        private string currentEmail = "";
        private string currentUsername = "";
        private string currentOtp = "";

        private float resendCooldown = 0f;
        private string originalResendButtonText = "Didn't receive the code? Resend";
        private TMP_Text resendButtonLabel;

        private void Awake()
        {
            if (otpInputField == null)
            {
                otpInputField = GetComponentInChildren<TMP_InputField>();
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

            if (otpInputField != null)
            {
                otpInputField.characterLimit = 6;
                otpInputField.contentType = TMP_InputField.ContentType.IntegerNumber;
                otpInputField.onValueChanged.RemoveListener(OnOtpInputValueChanged);
                otpInputField.onValueChanged.AddListener(OnOtpInputValueChanged);
            }

            subscribedAuthManager = AuthManager.Instance;
            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnVerifyOtpSuccess += HandleVerifySuccess;
                subscribedAuthManager.OnVerifyOtpFailed += HandleVerifyFailed;
                subscribedAuthManager.OnResendOtpSuccess += HandleResendSuccess;
                subscribedAuthManager.OnResendOtpFailed += HandleResendFailed;
            }

            ClearOtpDisplay();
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

            if (otpInputField != null)
            {
                otpInputField.onValueChanged.RemoveListener(OnOtpInputValueChanged);
            }

            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnVerifyOtpSuccess -= HandleVerifySuccess;
                subscribedAuthManager.OnVerifyOtpFailed -= HandleVerifyFailed;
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

            // Hỗ trợ gõ trực tiếp qua New Input System (khi chưa focus vào InputField riêng)
            if (gameObject.activeInHierarchy && (otpInputField == null || !otpInputField.isFocused))
            {
                HandleNewInputSystemKeyboard();
            }
        }

        private void HandleNewInputSystemKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // Kiểm tra các phím số (hàng phím số trên và Numpad)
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
                    if (otpInputField != null) otpInputField.text = currentOtp;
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
                if (otpInputField != null) otpInputField.text = currentOtp;
            }
        }

        public void OpenVerification(string email, string username)
        {
            currentEmail = email;
            currentUsername = username;
            currentOtp = "";

            if (descriptionText != null)
            {
                string hexColor = ColorUtility.ToHtmlStringRGB(emailTextColor);
                descriptionText.text = $"We've sent a 6-digit code to\n<color=#{hexColor}>{currentEmail}</color>";
            }

            if (errorText != null)
                errorText.ClearAnimatedError();

            ClearOtpDisplay();

            // Khởi động đếm ngược 60 giây gửi lại mã
            resendCooldown = 60f;
            if (resendButton != null) resendButton.interactable = false;

            if (otpInputField != null)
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

        private void ClearOtpDisplay()
        {
            currentOtp = "";
            for (int i = 0; i < 6; i++)
            {
                if (digitTexts != null && i < digitTexts.Length && digitTexts[i] != null)
                {
                    digitTexts[i].text = "";
                }
            }
            if (otpInputField != null)
            {
                otpInputField.text = "";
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

            if (AuthManager.Instance.IsVerifyingOtp)
                return;

            if (string.IsNullOrWhiteSpace(currentEmail))
            {
                ShowError("Registration email not found. Please go back and try again.");
                return;
            }

            if (currentOtp.Length != 6)
            {
                ShowError("Enter all six digits of the verification code.");
                return;
            }

            if (errorText != null)
                errorText.ClearAnimatedError();

            Debug.Log($"[VERIFICATION UI] Xác thực OTP cho {currentEmail}: {currentOtp}");
            AuthManager.Instance.VerifyOtp(currentEmail, currentOtp);
        }

        private void HandleVerifySuccess(VerifyOtpResponse response)
        {
            Debug.Log($"[VERIFICATION UI] Xác thực OTP thành công: {response.message}");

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
                errorText.ShowAnimatedError("Registration successful. Returning to the login screen...", Color.green);
            }

            yield return new WaitForSeconds(1.2f);

            GoToLoginImmediately();
        }

        private void GoToLoginImmediately()
        {
            // Quay về màn hình Login theo đúng yêu cầu
            if (verificationPanel != null)
                verificationPanel.SetActive(false);

            if (loginPanel != null)
            {
                RectTransform rt = loginPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                loginPanel.SetActive(true);
            }

            if (loginUI != null)
            {
                loginUI.ShowLoginPanel(currentUsername);
            }

            ClearOtpDisplay();
            if (errorText != null)
            {
                errorText.ClearAnimatedError();
            }
        }

        private void HandleVerifyFailed(string error)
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
                ShowError("Registration email not found. Please go back and try again.");
                return;
            }

            Debug.Log($"[VERIFICATION UI] Yêu cầu gửi lại OTP cho {currentEmail}");
            AuthManager.Instance.ResendOtp(currentEmail, "register");
        }

        private void HandleResendSuccess(ResendOtpResponse response)
        {
            Debug.Log($"[VERIFICATION UI] Đã gửi lại mã OTP: {response.message}");

            if (errorText != null)
            {
                errorText.ShowAnimatedError("A new verification code has been sent to your email.", Color.cyan);
            }

            // Đặt lại thời gian đếm ngược 60 giây
            resendCooldown = 60f;
            if (resendButton != null) resendButton.interactable = false;

            ClearOtpDisplay();
        }

        private void HandleResendFailed(string error)
        {
            ShowError(error);
        }

        private void HandleBackClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (verificationPanel != null)
                verificationPanel.SetActive(false);

            if (registerPanel != null)
                registerPanel.SetActive(true);

            ClearOtpDisplay();
        }

        private void ShowError(string message)
        {
            if (errorText != null)
            {
                errorText.ShowAnimatedError(message, Color.red);
            }
            Debug.LogWarning($"[VERIFICATION UI] {message}");
        }
    }
}
