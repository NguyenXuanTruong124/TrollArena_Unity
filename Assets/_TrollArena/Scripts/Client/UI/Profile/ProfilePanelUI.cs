using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Auth;
using TrollArena.Client.Profile;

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

        [Tooltip("Nút Lưu thay đổi (nếu có)")]
        [SerializeField] private Button saveButton;

        [Header("Status & Feedback")]
        [Tooltip("Text thông báo trạng thái hoặc lỗi (nếu có)")]
        [SerializeField] private TMP_Text statusText;

        [Header("Avatar Grid Picker")]
        [Tooltip("GameObject Avatar_Grid (để ẩn/hiện khi bấm nút Setting). Kéo Avatar_Grid vào đây")]
        [SerializeField] private GameObject avatarGridPanel;

        [Tooltip("Transform chứa các ô Avatar (GridLayoutGroup). Thường là chính Transform của Avatar_Grid")]
        [SerializeField] private Transform avatarGridContainer;

        [Tooltip("Prefab cho từng ô Avatar")]
        [SerializeField] private GameObject avatarSlotPrefab;

        private string currentSelectedAvatarId = "avatar_01";
        private List<AvatarSlotUI> spawnedSlots = new List<AvatarSlotUI>();

        private void Awake()
        {
            AutoFindComponents();

            // Mặc định ẩn Avatar_Grid khi khởi động
            if (avatarGridPanel != null) avatarGridPanel.SetActive(false);
            else if (avatarGridContainer != null) avatarGridContainer.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            AutoFindComponents();

            // Mặc định khi mở Profile_Panel: Avatar_Grid luôn ẨN trước
            if (avatarGridPanel != null)
            {
                avatarGridPanel.SetActive(false);
            }
            else if (avatarGridContainer != null)
            {
                avatarGridContainer.gameObject.SetActive(false);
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

            if (saveButton == null)
            {
                Transform foundSave = transform.Find("Table_Profile/Button_Save");
                if (foundSave == null) foundSave = transform.Find("Button_Save");
                if (foundSave != null) saveButton = foundSave.GetComponent<Button>();
            }

            if (avatarGridPanel == null)
            {
                Transform foundGrid = transform.Find("Table_Profile/Avatar_Grid");
                if (foundGrid == null) foundGrid = transform.Find("Table_Profile/AvatarGrid");
                if (foundGrid == null) foundGrid = transform.Find("Avatar_Grid");
                if (foundGrid == null) foundGrid = transform.Find("AvatarGrid");
                if (foundGrid != null)
                {
                    avatarGridPanel = foundGrid.gameObject;
                    if (avatarGridContainer == null) avatarGridContainer = foundGrid;
                }
            }
            else if (avatarGridContainer == null)
            {
                avatarGridContainer = avatarGridPanel.transform;
            }

            if (avatarDatabase == null)
            {
                avatarDatabase = AvatarDatabaseSO.Instance;
            }
        }

        private void SetupListeners()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(ClosePanel);
                closeButton.onClick.AddListener(ClosePanel);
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

            if (saveButton != null)
            {
                saveButton.onClick.RemoveListener(SaveProfile);
                saveButton.onClick.AddListener(SaveProfile);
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

        private void UpdateAvatarDisplay(string avatarId)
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
            // Bấm nút Setting (hình bánh răng) thì ẩn/hiện Avatar_Grid để chọn avatar
            GameObject gridGo = avatarGridPanel != null ? avatarGridPanel : (avatarGridContainer != null ? avatarGridContainer.gameObject : null);

            if (gridGo != null)
            {
                bool willOpen = !gridGo.activeSelf;
                gridGo.SetActive(willOpen);
                if (willOpen)
                {
                    PopulateAvatarGrid();
                }
                return;
            }

            // Fallback nếu không có Avatar_Grid: xoay vòng avatar
            CycleNextAvatar();
        }

        private void CycleNextAvatar()
        {
            AvatarDatabaseSO db = avatarDatabase != null ? avatarDatabase : AvatarDatabaseSO.Instance;
            if (db == null || db.Avatars.Count == 0) return;

            int currentIndex = -1;
            for (int i = 0; i < db.Avatars.Count; i++)
            {
                if (db.Avatars[i] != null && db.Avatars[i].avatarId == currentSelectedAvatarId)
                {
                    currentIndex = i;
                    break;
                }
            }

            int nextIndex = (currentIndex + 1) % db.Avatars.Count;
            if (db.Avatars[nextIndex] != null)
            {
                SelectAvatar(db.Avatars[nextIndex].avatarId);
            }
        }

        public void SelectAvatar(string avatarId)
        {
            currentSelectedAvatarId = avatarId;
            UpdateAvatarDisplay(currentSelectedAvatarId);

            // Cập nhật highlight trong grid
            for (int i = 0; i < spawnedSlots.Count; i++)
            {
                if (spawnedSlots[i] != null)
                {
                    spawnedSlots[i].SetSelected(spawnedSlots[i].AvatarId == currentSelectedAvatarId);
                }
            }

            // Tự động lưu lên server
            SaveProfile();
        }

        private void PopulateAvatarGrid()
        {
            if (avatarGridContainer == null) return;

            AvatarDatabaseSO db = avatarDatabase != null ? avatarDatabase : AvatarDatabaseSO.Instance;
            if (db == null) return;

            // Xóa các slot cũ
            foreach (Transform child in avatarGridContainer)
            {
                Destroy(child.gameObject);
            }
            spawnedSlots.Clear();

            for (int i = 0; i < db.Avatars.Count; i++)
            {
                var item = db.Avatars[i];
                if (item == null) continue;

                GameObject slotObj = null;
                if (avatarSlotPrefab != null)
                {
                    slotObj = Instantiate(avatarSlotPrefab, avatarGridContainer);
                }
                else
                {
                    // Fallback tạo nhanh nút bấm nếu chưa có prefab
                    slotObj = new GameObject($"Slot_{item.avatarId}", typeof(RectTransform), typeof(Image), typeof(Button));
                    slotObj.transform.SetParent(avatarGridContainer, false);
                    RectTransform rt = slotObj.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(100, 100);

                    // Child Icon
                    GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                    iconObj.transform.SetParent(slotObj.transform, false);
                    RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                    iconRt.anchorMin = Vector2.zero;
                    iconRt.anchorMax = Vector2.one;
                    iconRt.sizeDelta = Vector2.zero;
                    Image iconImg = iconObj.GetComponent<Image>();
                    iconImg.sprite = item.avatarSprite;
                    iconImg.preserveAspect = true;
                }

                AvatarSlotUI slotUI = slotObj.GetComponent<AvatarSlotUI>();
                if (slotUI == null) slotUI = slotObj.AddComponent<AvatarSlotUI>();

                bool isSelected = item.avatarId == currentSelectedAvatarId;
                slotUI.Setup(item, isSelected, selectedItem =>
                {
                    SelectAvatar(selectedItem.avatarId);
                });

                spawnedSlots.Add(slotUI);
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
                statusText.color = Color.green;
                statusText.text = msg;
            }
            Debug.Log($"[PROFILE PANEL] {msg}");
        }

        private void ShowError(string err)
        {
            if (statusText != null)
            {
                statusText.color = Color.red;
                statusText.text = err;
            }
            Debug.LogWarning($"[PROFILE PANEL] {err}");
        }

        public void ClosePanel()
        {
            gameObject.SetActive(false);
        }
    }
}
