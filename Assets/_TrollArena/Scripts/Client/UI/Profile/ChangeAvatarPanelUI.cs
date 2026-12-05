using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.Profile;
using TrollArena.Shared.Room;

namespace TrollArena.Client.UI.Profile
{
    public class ChangeAvatarPanelUI : MonoBehaviour
    {
        [Header("Buttons")]
        [Tooltip("Nút Lưu thay đổi (table/Button_Save)")]
        [SerializeField] private Button saveButton;

        [Tooltip("Nút Hủy bỏ (table/Button_cancel)")]
        [SerializeField] private Button cancelButton;

        [Header("Grid & Template")]
        [Tooltip("Container chứa danh sách các ô Avatar (Avatar_Grid)")]
        [SerializeField] private Transform avatarGridContainer;

        [Tooltip("Prefab ô avatar (nếu để trống script tự tìm mẫu trong grid hoặc tải từ Prefabs/Avatar)")]
        [SerializeField] private GameObject avatarSlotPrefab;

        [Tooltip("Database chứa danh sách avatar (nếu để trống script tự nạp từ Resources)")]
        [SerializeField] private AvatarDatabaseSO avatarDatabase;

        private string originalAvatarId = "avatar_01";
        private string selectedAvatarId = "avatar_01";
        private readonly List<AvatarSlotUI> spawnedSlots = new();

        private Action<string> onSavedCallback;
        private Action onCancelledCallback;
        private Action onClosedCallback;

        public event Action<string> OnAvatarSaved;
        public event Action OnCancelled;
        public event Action OnClosed;

        private void Awake()
        {
            AutoFindComponents();
        }

        private void Reset()
        {
            AutoFindComponents();
        }

        private void Start()
        {
            SetupListeners();
        }

        private void AutoFindComponents()
        {
            if (saveButton == null)
            {
                Transform foundSave = transform.Find("table/Button_Save");
                if (foundSave == null) foundSave = transform.Find("table/Button_save");
                if (foundSave == null) foundSave = transform.Find("Button_Save");
                if (foundSave == null)
                {
                    foreach (var btn in GetComponentsInChildren<Button>(true))
                    {
                        if (btn.name.ToLower().Contains("save")) { foundSave = btn.transform; break; }
                    }
                }
                if (foundSave != null) saveButton = foundSave.GetComponent<Button>();
            }

            if (cancelButton == null)
            {
                Transform foundCancel = transform.Find("table/Button_cancel");
                if (foundCancel == null) foundCancel = transform.Find("table/Button_Cancel");
                if (foundCancel == null) foundCancel = transform.Find("Button_cancel");
                if (foundCancel == null) foundCancel = transform.Find("Button_Cancel");
                if (foundCancel == null)
                {
                    foreach (var btn in GetComponentsInChildren<Button>(true))
                    {
                        if (btn.name.ToLower().Contains("cancel")) { foundCancel = btn.transform; break; }
                    }
                }
                if (foundCancel != null) cancelButton = foundCancel.GetComponent<Button>();
            }

            if (avatarGridContainer == null)
            {
                Transform foundGrid = transform.Find("Avatar_Grid");
                if (foundGrid == null) foundGrid = transform.Find("table/Avatar_Grid");
                if (foundGrid == null) foundGrid = transform.Find("Grid");
                if (foundGrid != null) avatarGridContainer = foundGrid;
            }

            if (avatarSlotPrefab == null && avatarGridContainer != null)
            {
                // Nếu trong Avatar_Grid đã có sẵn GameObject Avatar mẫu
                Transform template = avatarGridContainer.Find("Avatar");
                if (template != null)
                {
                    avatarSlotPrefab = template.gameObject;
                }
            }

            if (avatarDatabase == null)
            {
                avatarDatabase = AvatarDatabaseSO.Instance;
            }
        }

        private void SetupListeners()
        {
            if (saveButton != null)
            {
                saveButton.onClick.RemoveListener(HandleSaveClicked);
                saveButton.onClick.AddListener(HandleSaveClicked);
            }

            if (cancelButton != null)
            {
                cancelButton.onClick.RemoveListener(HandleCancelClicked);
                cancelButton.onClick.AddListener(HandleCancelClicked);
            }
        }

        public void Open(string currentAvatarId, Action<string> onSaved = null, Action onCancelled = null, Action onClosed = null)
        {
            AutoFindComponents();
            SetupListeners();

            originalAvatarId = !string.IsNullOrEmpty(currentAvatarId) ? currentAvatarId : "avatar_01";
            selectedAvatarId = originalAvatarId;
            onSavedCallback = onSaved;
            onCancelledCallback = onCancelled;
            onClosedCallback = onClosed;

            RectTransform rt = GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = Vector2.zero;

            gameObject.SetActive(true);
            PopulateGrid();
        }

        private void PopulateGrid()
        {
            if (avatarGridContainer == null) return;

            AvatarDatabaseSO db = avatarDatabase != null ? avatarDatabase : AvatarDatabaseSO.Instance;
            if (db == null || db.Avatars == null) return;

            // Nếu avatarSlotPrefab là con của avatarGridContainer, giữ nó lại làm template ẩn
            GameObject template = null;
            if (avatarSlotPrefab != null && avatarSlotPrefab.transform.parent == avatarGridContainer)
            {
                template = avatarSlotPrefab;
                template.SetActive(false);
            }

            // Xóa các slot đã spawn trước đó (trừ template)
            for (int i = avatarGridContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = avatarGridContainer.GetChild(i);
                if (child.gameObject != template)
                {
                    Destroy(child.gameObject);
                }
            }
            spawnedSlots.Clear();

            // Sinh các slot
            for (int i = 0; i < db.Avatars.Count; i++)
            {
                AvatarItem item = db.Avatars[i];
                if (item == null) continue;

                GameObject slotObj = null;
                if (template != null)
                {
                    slotObj = Instantiate(template, avatarGridContainer);
                }
                else if (avatarSlotPrefab != null)
                {
                    slotObj = Instantiate(avatarSlotPrefab, avatarGridContainer);
                }
                else
                {
                    GameObject loadedPrefab = Resources.Load<GameObject>("Prefabs/Avatar");
                    if (loadedPrefab != null)
                    {
                        slotObj = Instantiate(loadedPrefab, avatarGridContainer);
                    }
                    else
                    {
                        slotObj = new GameObject($"Slot_{item.avatarId}", typeof(RectTransform), typeof(Image), typeof(Button));
                        slotObj.transform.SetParent(avatarGridContainer, false);
                        RectTransform r = slotObj.GetComponent<RectTransform>();
                        r.sizeDelta = new Vector2(120, 120);

                        GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                        iconGo.transform.SetParent(slotObj.transform, false);
                        RectTransform iconR = iconGo.GetComponent<RectTransform>();
                        iconR.anchorMin = Vector2.zero;
                        iconR.anchorMax = Vector2.one;
                        iconR.sizeDelta = Vector2.zero;
                    }
                }

                slotObj.SetActive(true);
                AvatarSlotUI slotUI = slotObj.GetComponent<AvatarSlotUI>();
                if (slotUI == null) slotUI = slotObj.AddComponent<AvatarSlotUI>();

                bool isSelected = (item.avatarId == selectedAvatarId);
                slotUI.Setup(item, isSelected, (clickedItem) =>
                {
                    SelectAvatar(clickedItem.avatarId);
                });

                spawnedSlots.Add(slotUI);
            }
        }

        public void SelectAvatar(string avatarId)
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedAvatarId = avatarId;

            for (int i = 0; i < spawnedSlots.Count; i++)
            {
                if (spawnedSlots[i] != null)
                {
                    spawnedSlots[i].SetSelected(spawnedSlots[i].AvatarId == selectedAvatarId);
                }
            }
        }

        private void HandleSaveClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (!string.IsNullOrEmpty(selectedAvatarId))
            {
                if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
                {
                    var user = AuthManager.Instance.CurrentUser;
                    string displayName = !string.IsNullOrWhiteSpace(user.displayName) ? user.displayName : user.username;
                    string email = user.email;
                    AuthManager.Instance.UpdateProfile(displayName, email, selectedAvatarId);
                }

                RoomClientController.Instance?.UpdateAvatar(selectedAvatarId);

                onSavedCallback?.Invoke(selectedAvatarId);
                OnAvatarSaved?.Invoke(selectedAvatarId);
            }

            Close();
        }

        private void HandleCancelClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedAvatarId = originalAvatarId;
            onCancelledCallback?.Invoke();
            OnCancelled?.Invoke();
            Close();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Action callback = onClosedCallback;
            onClosedCallback = null;
            callback?.Invoke();
            OnClosed?.Invoke();
        }
    }
}
