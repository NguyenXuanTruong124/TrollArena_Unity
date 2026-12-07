using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.UI.Common;

namespace TrollArena.Client.UI.Register
{
    public class RegisterUI : MonoBehaviour
    {
        [Header("Input Fields")]
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_InputField emailInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private TMP_InputField displayNameInput;

        [Header("Controls")]
        [SerializeField] private Toggle ruleTickBox;
        [SerializeField] private Button createAccountButton;
        [SerializeField] private Button haveAccountButton; // text_haveAccount ("Already have account?")
        [SerializeField] private GameObject haveAccountObject;

        [Header("Terms Agreement / TickBox")]
        [Tooltip("Kéo GameObject con 'UnTick' (hình ô trống) vào đây")]
        [SerializeField] private GameObject unTickVisual;
        [Tooltip("Kéo GameObject 'TickBox' vào đây")]
        [SerializeField] private GameObject tickBoxObject;
        [SerializeField] private bool isAgreed = true;
        private Button tickButton;

        [Header("Status & Error")]
        [SerializeField] private TMP_Text errorText;

        [Header("Panels")]
        [SerializeField] private GameObject registerPanel;
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private GameObject verificationPanel;

        [Header("Dependencies")]
        [SerializeField] private VerificationUI verificationUI;

        private AuthManager subscribedAuthManager;

        private void Awake()
        {
            ClearInputs();
        }

        private void OnEnable()
        {
            RectTransform rt = GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = Vector2.zero;

            isAgreed = true;
            UpdateTickVisual();
        }

        private void Start()
        {
            ClearInputs();
            SetupTickBox();

            if (createAccountButton != null)
            {
                createAccountButton.onClick.AddListener(HandleCreateAccountClicked);
            }

            // Tự động thêm Button component nếu người dùng kéo GameObject TextMeshPro
            if (haveAccountButton == null && haveAccountObject != null)
            {
                haveAccountButton = haveAccountObject.GetComponent<Button>();
                if (haveAccountButton == null)
                {
                    haveAccountButton = haveAccountObject.AddComponent<Button>();
                }
            }

            if (haveAccountButton != null)
            {
                haveAccountButton.onClick.AddListener(HandleBackToLoginClicked);
            }

            subscribedAuthManager = AuthManager.Instance;
            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnRegisterSuccess += HandleRegisterSuccess;
                subscribedAuthManager.OnRegisterFailed += HandleRegisterFailed;
            }

            if (errorText != null)
                errorText.ClearAnimatedError();
        }

        private void SetupTickBox()
        {
            // Tự động tìm GameObject 'UnTick' nếu chưa gán
            if (unTickVisual == null)
            {
                Transform foundUnTick = transform.Find("Table/Table_White/rule/TickBox/UnTick");
                if (foundUnTick != null) unTickVisual = foundUnTick.gameObject;
            }

            // Tự động tìm GameObject 'TickBox' nếu chưa gán
            if (tickBoxObject == null)
            {
                if (unTickVisual != null && unTickVisual.transform.parent != null)
                {
                    tickBoxObject = unTickVisual.transform.parent.gameObject;
                }
                else
                {
                    Transform foundTickBox = transform.Find("Table/Table_White/rule/TickBox");
                    if (foundTickBox != null) tickBoxObject = foundTickBox.gameObject;
                }
            }

            // Nếu TickBox dùng component Toggle sẵn của Unity
            if (ruleTickBox == null && tickBoxObject != null)
            {
                ruleTickBox = tickBoxObject.GetComponent<Toggle>();
            }

            if (ruleTickBox != null)
            {
                ruleTickBox.isOn = true;
                ruleTickBox.onValueChanged.RemoveListener(OnToggleValueChanged);
                ruleTickBox.onValueChanged.AddListener(OnToggleValueChanged);

                isAgreed = ruleTickBox.isOn;
                UpdateTickVisual();
                return;
            }

            // Nếu không dùng Toggle mà là click thuần
            if (tickBoxObject != null)
            {
                tickButton = tickBoxObject.GetComponent<Button>();
                if (tickButton == null) tickButton = tickBoxObject.AddComponent<Button>();

                if (tickButton != null)
                {
                    tickButton.onClick.RemoveListener(ToggleAgreement);
                    tickButton.onClick.AddListener(ToggleAgreement);
                }
            }

            isAgreed = true;
            UpdateTickVisual();
        }

        private void OnToggleValueChanged(bool isOn)
        {
            isAgreed = isOn;
            UpdateTickVisual();
        }

        public void ToggleAgreement()
        {
            isAgreed = !isAgreed;
            if (ruleTickBox != null)
            {
                ruleTickBox.isOn = isAgreed;
            }
            UpdateTickVisual();
        }

        private void UpdateTickVisual()
        {
            // Mặc định ban đầu isAgreed = true: UnTick tắt (false) -> hiện ô có dấu tích
            // Khi click vào isAgreed = false (untick): UnTick bật (true) -> che đi, hiện ô trống
            // Click lần nữa isAgreed = true: UnTick tắt (false) -> hiện lại ô có tích
            if (unTickVisual != null)
            {
                unTickVisual.SetActive(!isAgreed);
            }
        }

        private void OnDestroy()
        {
            if (createAccountButton != null)
            {
                createAccountButton.onClick.RemoveListener(HandleCreateAccountClicked);
            }

            if (haveAccountButton != null)
            {
                haveAccountButton.onClick.RemoveListener(HandleBackToLoginClicked);
            }

            if (ruleTickBox != null)
            {
                ruleTickBox.onValueChanged.RemoveListener(OnToggleValueChanged);
            }

            if (tickButton != null)
            {
                tickButton.onClick.RemoveListener(ToggleAgreement);
            }

            if (subscribedAuthManager != null)
            {
                subscribedAuthManager.OnRegisterSuccess -= HandleRegisterSuccess;
                subscribedAuthManager.OnRegisterFailed -= HandleRegisterFailed;
            }
        }

        public void ClearInputs()
        {
            if (usernameInput != null) usernameInput.text = "";
            if (emailInput != null) emailInput.text = "";
            if (displayNameInput != null) displayNameInput.text = "";
            if (passwordInput != null)
            {
                passwordInput.text = "";
                passwordInput.contentType = TMP_InputField.ContentType.Password;
                passwordInput.ForceLabelUpdate();
            }
            if (errorText != null) errorText.ClearAnimatedError();

            isAgreed = true;
            UpdateTickVisual();
        }

        private void HandleCreateAccountClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (AuthManager.Instance == null)
            {
                ShowError("Service is temporarily unavailable. Please restart the game.");
                return;
            }

            if (AuthManager.Instance.IsRegistering)
                return;

            string username = usernameInput != null ? usernameInput.text.Trim() : "";
            string email = emailInput != null ? emailInput.text.Trim() : "";
            string password = passwordInput != null ? passwordInput.text : "";
            string displayName = displayNameInput != null ? displayNameInput.text.Trim() : "";

            if (string.IsNullOrWhiteSpace(username))
            {
                ShowError("Please enter your username.");
                return;
            }

            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
            {
                ShowError("Please enter a valid email address.");
                return;
            }

            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                ShowError("Password must be at least 6 characters.");
                return;
            }

            bool agreed = (ruleTickBox != null) ? ruleTickBox.isOn : isAgreed;
            if (!agreed)
            {
                ShowError("Please agree to the Terms of Service and Privacy Policy.");
                return;
            }

            if (errorText != null)
                errorText.ClearAnimatedError();

            Debug.Log($"[REGISTER UI] Gửi yêu cầu đăng ký: {username} ({email})");
            AuthManager.Instance.Register(username, email, password, displayName);
        }

        private void HandleRegisterSuccess(RegisterResponse response)
        {
            Debug.Log($"[REGISTER UI] Đăng ký bước 1 thành công: {response.message}");

            // Chuyển sang màn hình xác thực OTP (VerificationPanel)
            if (registerPanel != null)
                registerPanel.SetActive(false);

            if (verificationPanel != null)
                verificationPanel.SetActive(true);

            // Truyền thông tin email và username sang VerificationUI
            if (verificationUI != null)
            {
                string targetEmail = !string.IsNullOrEmpty(response.email) ? response.email : emailInput?.text.Trim();
                string targetUser = usernameInput != null ? usernameInput.text.Trim() : "";
                verificationUI.OpenVerification(targetEmail, targetUser);
            }
        }

        private void HandleRegisterFailed(string error)
        {
            ShowError(error);
        }

        public void HandleBackToLoginClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (registerPanel != null)
                registerPanel.SetActive(false);

            if (loginPanel != null)
                loginPanel.SetActive(true);

            if (errorText != null)
                errorText.ClearAnimatedError();
        }

        private void ShowError(string message)
        {
            if (errorText != null)
            {
                errorText.ShowAnimatedError(message);
            }
            Debug.LogWarning($"[REGISTER UI] {message}");
        }
    }
}
