using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.UI.Common;

namespace TrollArena.Client.UI.ForgotPassword
{
    public class ForgotPasswordUI : MonoBehaviour
    {
        [Header("Inputs")]
        [SerializeField] private TMP_InputField emailInput;

        [Header("Buttons")]
        [SerializeField] private Button sendOtpButton;      // Button_SendOTP
        [SerializeField] private Button backToLoginButton;  // Button_Back

        [Header("Status & Error")]
        [SerializeField] private TMP_Text errorText;

        [Header("Panels")]
        [SerializeField] private GameObject forgotPasswordPanel;
        [SerializeField] private GameObject verificationResetPasswordPanel;
        [SerializeField] private GameObject loginPanel;

        [Header("Dependencies")]
        [SerializeField] private ResetPasswordVerificationUI resetVerificationUI;

        private AuthManager subscribedAuthManager;

        private void Awake()
        {
            ClearInputs();
        }

        private void OnEnable()
        {
            RectTransform rt = GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = Vector2.zero;
        }

        private void Start()
        {
            ClearInputs();

            // Tự động tìm Button nếu chưa gán
            if (sendOtpButton == null)
            {
                Transform foundBtn = transform.Find("Table/Table_White/Button_SendOTP");
                if (foundBtn != null) sendOtpButton = foundBtn.GetComponent<Button>();
            }

            if (backToLoginButton == null)
            {
                Transform foundBtn = transform.Find("Table/Table_White/Button_Back");
                if (foundBtn != null) backToLoginButton = foundBtn.GetComponent<Button>();
            }

            if (emailInput == null)
            {
                Transform foundInput = transform.Find("Table/Table_White/Table_Email/Email_Input");
                if (foundInput != null) emailInput = foundInput.GetComponent<TMP_InputField>();
            }

            if (sendOtpButton != null)
            {
                sendOtpButton.onClick.AddListener(HandleSendOtpClicked);
            }

            if (backToLoginButton != null)
            {
                backToLoginButton.onClick.AddListener(HandleBackToLoginClicked);
            }

            subscribedAuthManager = AuthManager.Instance;
            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnRequestPasswordResetSuccess += HandleRequestSuccess;
                subscribedAuthManager.OnRequestPasswordResetFailed += HandleRequestFailed;
            }

            if (errorText != null)
                errorText.ClearAnimatedError();
        }

        private void OnDestroy()
        {
            if (sendOtpButton != null)
            {
                sendOtpButton.onClick.RemoveListener(HandleSendOtpClicked);
            }

            if (backToLoginButton != null)
            {
                backToLoginButton.onClick.RemoveListener(HandleBackToLoginClicked);
            }

            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnRequestPasswordResetSuccess -= HandleRequestSuccess;
                subscribedAuthManager.OnRequestPasswordResetFailed -= HandleRequestFailed;
            }
        }

        public void ClearInputs()
        {
            if (emailInput != null) emailInput.text = "";
            if (errorText != null) errorText.ClearAnimatedError();
        }

        private void HandleSendOtpClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (AuthManager.Instance == null)
            {
                ShowError("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            if (AuthManager.Instance.IsRequestingPasswordReset)
                return;

            string email = emailInput != null ? emailInput.text.Trim() : "";

            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
            {
                ShowError("Please enter a valid email address.");
                return;
            }

            if (errorText != null)
                errorText.ClearAnimatedError();

            Debug.Log($"[FORGOT PASSWORD UI] Gửi yêu cầu OTP đặt lại mật khẩu cho: {email}");
            AuthManager.Instance.RequestPasswordReset(email);
        }

        private void HandleRequestSuccess(RequestPasswordResetResponse response)
        {
            Debug.Log($"[FORGOT PASSWORD UI] Đã gửi mã OTP: {response.message}");

            // Chuyển sang màn hình xác thực OTP và nhập mật khẩu mới
            if (forgotPasswordPanel != null)
                forgotPasswordPanel.SetActive(false);

            if (verificationResetPasswordPanel != null)
            {
                RectTransform rt = verificationResetPasswordPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                verificationResetPasswordPanel.SetActive(true);
            }

            if (resetVerificationUI != null)
            {
                string targetEmail = !string.IsNullOrEmpty(response.email) ? response.email : emailInput?.text.Trim();
                resetVerificationUI.OpenVerification(targetEmail);
            }
        }

        private void HandleRequestFailed(string error)
        {
            ShowError(error);
        }

        public void HandleBackToLoginClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (forgotPasswordPanel != null)
                forgotPasswordPanel.SetActive(false);

            if (loginPanel != null)
            {
                RectTransform rt = loginPanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                loginPanel.SetActive(true);
            }

            if (errorText != null)
                errorText.ClearAnimatedError();
        }

        private void ShowError(string message)
        {
            if (errorText != null)
            {
                errorText.ShowAnimatedError(message, Color.red);
            }
            Debug.LogWarning($"[FORGOT PASSWORD UI] {message}");
        }
    }
}
