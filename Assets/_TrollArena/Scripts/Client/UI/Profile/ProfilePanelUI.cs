using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.Profile;
using TrollArena.Client.UI.MatchHistory;
using TrollArena.Client.UI.Common;

namespace TrollArena.Client.UI.Profile
{
    public class ProfilePanelUI : MonoBehaviour
    {
        [Header("Avatar & Database")]
        [Tooltip("Ảnh hiển thị Avatar người chơi (Table_Avatar/Avatar)")]
        [SerializeField] private Image avatarImage;

        [Tooltip("Nút bấm đổi Avatar (Table_Avatar/Setting)")]
        [SerializeField] private Button changeAvatarButton;

        [Tooltip("ScriptableObject chứa danh sách Avatar")]
        [SerializeField] private AvatarDatabaseSO avatarDatabase;

        [Header("Name & Email Inputs")]
        [Tooltip("Ô nhập tên hiển thị (Table_Name/InputField)")]
        [SerializeField] private TMP_InputField nameInputField;

        [Tooltip("Text tên hiển thị nếu dùng TMP_Text (Table_Name/Text)")]
        [SerializeField] private TMP_Text nameText;

        [Tooltip("Nút hình cây bút để đổi tên (Table_Name/Button)")]
        [SerializeField] private Button renameButton;

        [Tooltip("Ô nhập Email (Table_Email/InputField)")]
        [SerializeField] private TMP_InputField emailInputField;

        [Tooltip("Text email nếu dùng TMP_Text (Table_Email/Text)")]
        [SerializeField] private TMP_Text emailText;

        [Header("Action Buttons & Navigation")]
        [Tooltip("Nút đóng popup (Button_Close)")]
        [SerializeField] private Button closeButton;

        [Header("Match History")]
        [Tooltip("Nút mở bảng Lịch sử đấu (Match History) trong Profile")]
        [SerializeField] private Button matchHistoryButton;

        [Header("Status & Feedback")]
        [Tooltip("Text thông báo trạng thái hoặc lỗi (nếu có)")]
        [SerializeField] private TMP_Text statusText;

        [Header("Change Avatar Panel")]
        [Tooltip("Panel chọn avatar riêng biệt (ChangeAvatarPanel). Kéo ChangeAvatarPanel vào đây")]
        [SerializeField] private ChangeAvatarPanelUI changeAvatarPanelUI;
        [SerializeField] private GameObject changeAvatarPanel;

        private string currentSelectedAvatarId = "avatar_01";

        private void Awake()
        {
            AutoFindComponents();

            // Mặc định ẩn ChangeAvatarPanel khi khởi động
            if (changeAvatarPanel != null) changeAvatarPanel.SetActive(false);
            else if (changeAvatarPanelUI != null) changeAvatarPanelUI.Close();
        }

        private void OnEnable()
        {
            AutoFindComponents();

            // Mặc định khi mở Profile_Panel: ChangeAvatarPanel luôn ẨN trước
            if (changeAvatarPanel != null)
            {
                changeAvatarPanel.SetActive(false);
            }
            else if (changeAvatarPanelUI != null)
            {
                changeAvatarPanelUI.Close();
            }

            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnProfileLoaded += HandleProfileLoaded;
                AuthManager.Instance.OnProfileUpdated += HandleProfileUpdated;
                AuthManager.Instance.OnProfileUpdateFailed += HandleProfileUpdateFailed;

                // Tải thông tin mới nhất từ Server khi mở Panel
                AuthManager.Instance.LoadMyProfile();
            }

            // Hiển thị dữ liệu hiện tại ngay lập tức
            UpdateUIFromCurrentUser();
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnProfileLoaded -= HandleProfileLoaded;
                AuthManager.Instance.OnProfileUpdated -= HandleProfileUpdated;
                AuthManager.Instance.OnProfileUpdateFailed -= HandleProfileUpdateFailed;
            }
        }

        private void Start()
        {
            SetupListeners();
            UpdateUIFromCurrentUser();

            // Khi mới vào game chưa đăng nhập -> Đảm bảo ẩn Profile_Panel
            if (AuthManager.Instance == null || !AuthManager.Instance.IsLoggedIn)
            {
                gameObject.SetActive(false);
            }
        }

        private void AutoFindComponents()
        {
            if (closeButton == null)
            {
                Transform foundClose = transform.Find("Button_Close");
                if (foundClose != null) closeButton = foundClose.GetComponent<Button>();
            }

            if (avatarImage == null)
            {
                Transform foundAva = transform.Find("Table_Profile/Table_Avatar/Avatar");
                if (foundAva == null) foundAva = transform.Find("Table_Avatar/Avatar");
                if (foundAva != null) avatarImage = foundAva.GetComponent<Image>();
            }

            if (changeAvatarButton == null)
            {
                Transform foundSetting = transform.Find("Table_Profile/Table_Avatar/Setting");
                if (foundSetting == null) foundSetting = transform.Find("Table_Profile/Table_Avatar");
                if (foundSetting != null) changeAvatarButton = foundSetting.GetComponent<Button>();
            }

            if (nameInputField == null)
            {
                Transform foundName = transform.Find("Table_Profile/Table_Name");
                if (foundName != null) nameInputField = foundName.GetComponentInChildren<TMP_InputField>();
            }

            if (nameText == null && nameInputField == null)
            {
                Transform foundName = transform.Find("Table_Profile/Table_Name");
                if (foundName != null) nameText = foundName.GetComponentInChildren<TMP_Text>();
            }

            if (renameButton == null)
            {
                Transform foundName = transform.Find("Table_Profile/Table_Name");
                if (foundName != null) renameButton = foundName.GetComponentInChildren<Button>();
            }

            if (emailInputField == null)
            {
                Transform foundEmail = transform.Find("Table_Profile/Table_Email");
                if (foundEmail != null) emailInputField = foundEmail.GetComponentInChildren<TMP_InputField>();
            }

            if (emailText == null && emailInputField == null)
            {
                Transform foundEmail = transform.Find("Table_Profile/Table_Email");
                if (foundEmail != null) emailText = foundEmail.GetComponentInChildren<TMP_Text>();
            }

            if (changeAvatarPanelUI == null && changeAvatarPanel == null)
            {
                Transform foundCAP = null;
                if (transform.root != null) foundCAP = transform.root.Find("Canvas/ChangeAvatarPanel");
                if (foundCAP == null && transform.parent != null) foundCAP = transform.parent.Find("ChangeAvatarPanel");
                if (foundCAP == null)
                {
                    GameObject go = GameObject.Find("ChangeAvatarPanel");
                    if (go != null) foundCAP = go.transform;
                }

                if (foundCAP != null)
                {
                    changeAvatarPanel = foundCAP.gameObject;
                    changeAvatarPanelUI = foundCAP.GetComponent<ChangeAvatarPanelUI>();
                    if (changeAvatarPanelUI == null)
                    {
                        changeAvatarPanelUI = foundCAP.gameObject.AddComponent<ChangeAvatarPanelUI>();
                    }
                }
            }

            if (avatarDatabase == null)
            {
                avatarDatabase = AvatarDatabaseSO.Instance;
            }

            if (matchHistoryButton == null)
            {
                Transform foundHistory = transform.Find("Table_Profile/Button_MatchHistory") ??
                                         transform.Find("Button_MatchHistory") ??
                                         transform.Find("Table_Profile/MatchHistory");
                if (foundHistory != null) matchHistoryButton = foundHistory.GetComponent<Button>();
            }
        }

        private void SetupListeners()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(ClosePanel);
                closeButton.onClick.AddListener(ClosePanel);
            }

            if (matchHistoryButton != null)
            {
                matchHistoryButton.onClick.RemoveListener(HandleMatchHistoryClicked);
                matchHistoryButton.onClick.AddListener(HandleMatchHistoryClicked);
            }

            if (changeAvatarButton != null)
            {
                changeAvatarButton.onClick.RemoveListener(HandleChangeAvatarClicked);
                changeAvatarButton.onClick.AddListener(HandleChangeAvatarClicked);
            }

            if (renameButton != null)
            {
                renameButton.onClick.RemoveListener(HandleRenameClicked);
                renameButton.onClick.AddListener(HandleRenameClicked);
            }

            if (nameInputField != null)
            {
                nameInputField.onEndEdit.RemoveListener(OnNameEndEdit);
                nameInputField.onEndEdit.AddListener(OnNameEndEdit);
            }

            // Email là Read-Only nên không lắng nghe onEndEdit
        }

        public void UpdateUIFromCurrentUser()
        {
            var user = AuthManager.Instance?.CurrentUser;
            if (user == null) return;

            string displayName = !string.IsNullOrWhiteSpace(user.displayName) ? user.displayName : user.username;

            if (nameInputField != null)
            {
                nameInputField.text = displayName;
            }
            if (nameText != null)
            {
                nameText.text = displayName;
            }

            if (emailInputField != null)
            {
                emailInputField.text = user.email ?? "";
                emailInputField.interactable = false; // KHÓA EMAIL: Không cho phép người dùng sửa
            }
            if (emailText != null)
            {
                emailText.text = !string.IsNullOrEmpty(user.email) ? user.email : "Chưa liên kết email";
            }

            currentSelectedAvatarId = !string.IsNullOrEmpty(user.avatar) ? user.avatar : "avatar_01";
            UpdateAvatarDisplay(currentSelectedAvatarId);

            if (statusText != null)
                statusText.text = "";
        }

        public void UpdateAvatarDisplay(string avatarId)
        {
            if (avatarImage != null)
            {
                AvatarDatabaseSO db = avatarDatabase != null ? avatarDatabase : AvatarDatabaseSO.Instance;
                if (db != null)
                {
                    avatarImage.sprite = db.GetAvatarSprite(avatarId, AvatarType.Square);
                }
            }
        }

        private void HandleRenameClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (nameInputField != null)
            {
                string currentEnteredName = nameInputField.text.Trim();
                var user = AuthManager.Instance?.CurrentUser;
                string currentSavedName = user != null ? (!string.IsNullOrWhiteSpace(user.displayName) ? user.displayName : user.username) : "";

                // Flow: Nếu người dùng đã nhập tên mới vào ô -> Bấm button Edit là LƯU LUÔN!
                if (!string.IsNullOrEmpty(currentEnteredName) && currentEnteredName != currentSavedName)
                {
                    SaveProfile();
                    nameInputField.DeactivateInputField();
                    return;
                }

                // Nếu chưa nhập tên khác -> Kích hoạt ô nhập để người dùng gõ
                nameInputField.interactable = true;
                nameInputField.Select();
                nameInputField.ActivateInputField();
            }
        }

        private void OnNameEndEdit(string newName)
        {
            newName = newName?.Trim();
            if (string.IsNullOrEmpty(newName)) return;

            var user = AuthManager.Instance?.CurrentUser;
            if (user != null && newName != user.displayName)
            {
                SaveProfile();
            }
        }

        private void HandleChangeAvatarClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (changeAvatarPanelUI == null && changeAvatarPanel != null)
            {
                changeAvatarPanelUI = changeAvatarPanel.GetComponent<ChangeAvatarPanelUI>();
                if (changeAvatarPanelUI == null)
                {
                    changeAvatarPanelUI = changeAvatarPanel.AddComponent<ChangeAvatarPanelUI>();
                }
            }

            if (changeAvatarPanelUI == null)
            {
                AutoFindComponents();
            }

            // Mở panel ChangeAvatarPanel riêng biệt
            if (changeAvatarPanelUI != null)
            {
                // Tạm thời ẩn Profile_Panel để không bị đè lên ChangeAvatarPanel
                gameObject.SetActive(false);

                changeAvatarPanelUI.Open(
                    currentSelectedAvatarId,
                    onSaved: (newAvatarId) =>
                    {
                        currentSelectedAvatarId = newAvatarId;
                    },
                    onCancelled: () =>
                    {
                    },
                    onClosed: () =>
                    {
                        // Khi ChangeAvatarPanel đóng (dù Lưu hay Hủy): Hiện lại Profile_Panel
                        gameObject.SetActive(true);
                        UpdateAvatarDisplay(currentSelectedAvatarId);
                    }
                );
                return;
            }

            if (changeAvatarPanel != null)
            {
                gameObject.SetActive(false);
                changeAvatarPanel.SetActive(true);
            }
        }

        public void SaveProfile()
        {
            if (AuthManager.Instance == null) return;

            string newName = nameInputField != null ? nameInputField.text.Trim() : (nameText != null ? nameText.text.Trim() : "");

            if (string.IsNullOrEmpty(newName))
            {
                ShowError("Tên hiển thị không được để trống.");
                return;
            }

            // Email giữ nguyên của người chơi hiện tại (không cho sửa email)
            string currentEmail = AuthManager.Instance?.CurrentUser?.email;

            ShowStatus("Đang lưu thay đổi...");
            AuthManager.Instance.UpdateProfile(newName, currentEmail, currentSelectedAvatarId);
        }

        private void HandleProfileLoaded(UserData user)
        {
            UpdateUIFromCurrentUser();
        }

        private void HandleProfileUpdated(UserData user)
        {
            UpdateUIFromCurrentUser();
            ShowStatus("Cập nhật hồ sơ thành công!");
        }

        private void HandleProfileUpdateFailed(string error)
        {
            ShowError(error);
        }

        private void ShowStatus(string msg)
        {
            if (statusText != null)
            {
                statusText.ShowAnimatedError(msg, Color.green);
            }
            Debug.Log($"[PROFILE PANEL] {msg}");
        }

        private void ShowError(string err)
        {
            if (statusText != null)
            {
                statusText.ShowAnimatedError(err, Color.red);
            }
            Debug.LogWarning($"[PROFILE PANEL] {err}");
        }

        private void HandleMatchHistoryClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (MatchHistoryUIController.Instance != null)
            {
                MatchHistoryUIController.Instance.OpenMatchHistory();
            }
            else
            {
                var ctrl = FindFirstObjectByType<MatchHistoryUIController>(FindObjectsInactive.Include);
                if (ctrl != null)
                {
                    ctrl.OpenMatchHistory();
                }
                else
                {
                    Debug.LogWarning("[PROFILE] Chưa có MatchHistoryUIController trong Scene!");
                }
            }
        }

        public void ClosePanel()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (changeAvatarPanelUI != null) changeAvatarPanelUI.Close();
            else if (changeAvatarPanel != null) changeAvatarPanel.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
