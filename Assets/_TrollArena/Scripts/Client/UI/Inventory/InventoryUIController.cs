using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrollArena.Client.UI.Shop;
using TrollArena.Client.UI.Shop.Data;
using TrollArena.Client.Auth;
using TrollArena.Cosmetics.ReinyV1;
using TrollArena.Client.Network;
using TrollArena.Client.Audio;
using TrollArena.Client.UI.Common;

namespace TrollArena.Client.UI.Inventory
{
    public class InventoryUIController : MonoBehaviour
    {
        [Header("Catalog & References")]
        [Tooltip("Danh mục tổng hợp tất cả vật phẩm")]
        [SerializeField] private ShopCatalog catalog;

        [Tooltip("Catalog skin có sẵn của Reiny (có thể kéo ReinySkinCatalog vào dùng)")]
        [SerializeField] private ReinySkinCatalog reinySkinCatalog;

        [Tooltip("Ảnh icon đại diện cho skin Reiny mặc định")]
        [SerializeField] private Sprite defaultSkinThumbnail;

        [Tooltip("Cụm 3D Character Preview ngoài Scene")]
        [SerializeField] private CharacterPreviewStage previewStage;

        [Header("Network")]
        [SerializeField] private ShopApiClient shopApiClient;

        private ShopApiClient ApiClient
        {
            get
            {
                if (shopApiClient != null) return shopApiClient;
                if (ShopApiClient.Instance != null) return ShopApiClient.Instance;
                shopApiClient = FindFirstObjectByType<ShopApiClient>();
                if (shopApiClient == null)
                {
                    shopApiClient = gameObject.AddComponent<ShopApiClient>();
                }
                return shopApiClient;
            }
        }

        [Header("Grid & Slot Settings")]
        [Tooltip("Vùng chứa lưới ô đồ (GridLayoutGroup bên trong GridContainer)")]
        [SerializeField] private Transform gridContainer;

        [Tooltip("Prefab của 1 ô túi đồ (Kéo Prefab ItemSlots vào đây)")]
        [SerializeField] private InventoryItemSlotUI slotPrefab;

        [Tooltip("Tổng số ô hiển thị cố định trên lưới (để 0 nếu chỉ muốn hiện các món đã sở hữu)")]
        [SerializeField] private int totalFixedSlots = 0;

        [Header("Preview Details (Khung bên phải)")]
        [Tooltip("Text hiển thị tên skin đang chọn")]
        [SerializeField] private TextMeshProUGUI previewItemNameText;

        [Header("Action Buttons (Nút Đỏ vs Nút Xám)")]
        [Tooltip("Nút hành động trang bị (Nút đỏ ActionButton / EquipButton)")]
        [SerializeField] private Button actionButton;

        [Tooltip("Text trên nút trang bị (ActionButtonText)")]
        [SerializeField] private TextMeshProUGUI actionButtonText;

        [Tooltip("Nút màu xám báo hiệu skin này ĐANG ĐƯỢC TRANG BỊ (Kéo InAction_button vào đây)")]
        [SerializeField] private GameObject inActionButton;

        [Header("Header")]
        [SerializeField] private Button closeButton;

        [Header("Category Tabs")]
        [SerializeField] private Button characterTabButton;
        [Tooltip("Khung viền / Nút highlight khi chọn Tab Character (Kéo HighLigh vào đây)")]
        [SerializeField] private GameObject characterTabHighlight;

        [SerializeField] private Button accessoryTabButton;
        [Tooltip("Khung viền / Nút highlight khi chọn Tab Accessory (Kéo HighLigh vào đây)")]
        [SerializeField] private GameObject accessoryTabHighlight;

        [SerializeField] private Button emoteTabButton;
        [Tooltip("Khung viền / Nút highlight khi chọn Tab Emote (Kéo HighLigh vào đây)")]
        [SerializeField] private GameObject emoteTabHighlight;

        private ShopItemCategory currentCategory = ShopItemCategory.Character;
        private List<InventoryItemSlotUI> spawnedSlots = new List<InventoryItemSlotUI>();
        private InventoryItemSlotUI currentlySelectedSlot;
        private HashSet<string> ownedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private ShopItemData runtimeDefaultSkinItem;

        public event Action<ShopItemData> OnEquipRequested;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseInventory);
            }

            if (characterTabButton != null)
            {
                characterTabButton.onClick.AddListener(() => SwitchCategory(ShopItemCategory.Character));
            }

            if (accessoryTabButton != null)
            {
                accessoryTabButton.onClick.AddListener(() => SwitchCategory(ShopItemCategory.Accessory));
            }

            if (emoteTabButton != null)
            {
                emoteTabButton.onClick.AddListener(() => SwitchCategory(ShopItemCategory.Emote));
            }

            if (actionButton != null)
            {
                actionButton.onClick.AddListener(HandleActionButtonClick);
                actionButton.gameObject.SetActive(false);
            }

            if (inActionButton == null && actionButton != null)
            {
                var t = actionButton.transform.Find("InAction_button") ?? actionButton.transform.Find("InActionButton");
                if (t != null) inActionButton = t.gameObject;
            }
            if (inActionButton != null)
            {
                inActionButton.SetActive(false);
            }

            if (characterTabHighlight == null && characterTabButton != null)
            {
                var t = characterTabButton.transform.Find("HighLigh") ?? characterTabButton.transform.Find("Highlight");
                if (t != null) characterTabHighlight = t.gameObject;
            }

            if (accessoryTabHighlight == null && accessoryTabButton != null)
            {
                var t = accessoryTabButton.transform.Find("HighLigh") ?? accessoryTabButton.transform.Find("Highlight");
                if (t != null) accessoryTabHighlight = t.gameObject;
            }

            if (emoteTabHighlight == null && emoteTabButton != null)
            {
                var t = emoteTabButton.transform.Find("HighLigh") ?? emoteTabButton.transform.Find("Highlight");
                if (t != null) emoteTabHighlight = t.gameObject;
            }

            if (previewStage != null)
            {
                var rotateHandler = GetComponentInChildren<CharacterRotateHandler>(true);
                if (rotateHandler != null)
                {
                    rotateHandler.SetPreviewStage(previewStage);
                }
            }

            ownedItemIds.Add("reiny_default");

            if (AuthManager.Instance == null || !AuthManager.Instance.IsLoggedIn)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            UpdateCategoryTabVisuals();

            if (ShopApiClient.IsInventoryLoaded)
            {
                ownedItemIds.Clear();
                ownedItemIds.Add("reiny_default");
                foreach (var id in ShopApiClient.CachedOwnedItemIds)
                {
                    ownedItemIds.Add(id);
                }
            }

            ApplyEquippedSkinToPreview();

            RefreshInventoryView();

            if (AuthManager.Instance != null && AuthManager.Instance.IsLoggedIn)
            {
                StartCoroutine(ApiClient.FetchMyInventory(
                    ownedList =>
                    {
                        SetOwnedItems(ownedList);
                    },
                    err =>
                    {
                        Debug.LogWarning($"[INVENTORY] Không thể tải kho đồ từ server: {err}");
                    }
                ));
            }
        }

        public void ApplyEquippedSkinToPreview()
        {
            CharacterPreviewStage stage = previewStage != null ? previewStage : CharacterPreviewStage.Instance;
            if (stage == null) return;

            string currentSkin = AuthManager.Instance?.CurrentUser?.equippedSkin;
            if (string.IsNullOrEmpty(currentSkin))
            {
                string av = AuthManager.Instance?.CurrentUser?.avatar;
                if (!string.IsNullOrEmpty(av) && !av.StartsWith("avatar_")) currentSkin = av;
            }

            if (string.IsNullOrEmpty(currentSkin) || currentSkin == "reiny_default" || currentSkin == "avatar_01")
            {
                stage.ResetToDefaultSkin();
            }
            else
            {
                stage.SetSkinById(currentSkin, reinySkinCatalog);
            }
        }

        public void AddOwnedItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            if (!ownedItemIds.Contains(itemId))
            {
                ownedItemIds.Add(itemId);
                RefreshInventoryView();
            }
        }

        public void SetOwnedItems(IEnumerable<string> itemIds)
        {
            ownedItemIds.Clear();
            ownedItemIds.Add("reiny_default");

            if (itemIds != null)
            {
                foreach (var id in itemIds)
                {
                    if (!string.IsNullOrEmpty(id))
                    {
                        ownedItemIds.Add(id);
                    }
                }
            }

            RefreshInventoryView();
            ApplyEquippedSkinToPreview();
        }

        public void SwitchCategory(ShopItemCategory category)
        {
            AudioManager.Instance?.PlayButtonClick();
            currentCategory = category;
            UpdateCategoryTabVisuals();
            RefreshInventoryView();
        }

        private void UpdateCategoryTabVisuals()
        {
            if (characterTabHighlight != null) characterTabHighlight.SetActive(currentCategory == ShopItemCategory.Character);
            if (accessoryTabHighlight != null) accessoryTabHighlight.SetActive(currentCategory == ShopItemCategory.Accessory);
            if (emoteTabHighlight != null) emoteTabHighlight.SetActive(currentCategory == ShopItemCategory.Emote);
        }

        public void RefreshInventoryView()
        {
            List<ShopItemData> allItems = new List<ShopItemData>();

            if (catalog != null)
            {
                allItems = new List<ShopItemData>(catalog.GetItemsByCategory(currentCategory));
            }
            else if (currentCategory == ShopItemCategory.Character)
            {
                if (reinySkinCatalog != null)
                {
                    foreach (var skin in reinySkinCatalog.Skins)
                    {
                        if (skin == null) continue;
                        var item = ScriptableObject.CreateInstance<ShopItemData>();
                        item.InitializeFromSkin(skin, 0, ShopCurrencyType.Gems);
                        allItems.Add(item);
                    }
                }
            }

            if (currentCategory == ShopItemCategory.Character)
            {
                bool hasDefaultSkin = false;
                for (int i = 0; i < allItems.Count; i++)
                {
                    if (allItems[i] != null &&
                        string.Equals(allItems[i].ItemId, "reiny_default", StringComparison.OrdinalIgnoreCase))
                    {
                        hasDefaultSkin = true;
                        break;
                    }
                }

                if (!hasDefaultSkin)
                {
                    if (runtimeDefaultSkinItem == null)
                    {
                        runtimeDefaultSkinItem = ScriptableObject.CreateInstance<ShopItemData>();
                        runtimeDefaultSkinItem.InitializeDefaultSkin(defaultSkinThumbnail);
                    }
                    allItems.Insert(0, runtimeDefaultSkinItem);
                }
            }

            List<ShopItemData> ownedItems = new List<ShopItemData>();
            foreach (var item in allItems)
            {
                if (item == null) continue;

                bool isOwned = item.IsDefaultOwned ||
                               ownedItemIds.Contains(item.ItemId) ||
                               (item.SkinDefinition != null && ownedItemIds.Contains(item.SkinDefinition.SkinId));

                if (isOwned)
                {
                    ownedItems.Add(item);
                }
            }

            int targetSlotCount = ownedItems.Count;

            currentlySelectedSlot = null;

            string currentAvatar = AuthManager.Instance?.CurrentUser?.avatar;
            bool isDefaultAvatar = string.IsNullOrEmpty(currentAvatar) || currentAvatar == "reiny_default" || currentAvatar == "avatar_01";

            int defaultSelectedIndex = 0;
            for (int j = 0; j < ownedItems.Count; j++)
            {
                if (IsItemEquipped(ownedItems[j]))
                {
                    defaultSelectedIndex = j;
                    break;
                }
            }

            for (int i = 0; i < targetSlotCount; i++)
            {
                InventoryItemSlotUI slot;
                if (i < spawnedSlots.Count)
                {
                    slot = spawnedSlots[i];
                    slot.gameObject.SetActive(true);
                }
                else
                {
                    if (slotPrefab == null || gridContainer == null) break;
                    slot = Instantiate(slotPrefab, gridContainer);
                    spawnedSlots.Add(slot);
                }

                if (i < ownedItems.Count)
                {
                    var itemData = ownedItems[i];
                    bool isEquipped = IsItemEquipped(itemData);
                    bool isSelected = (i == defaultSelectedIndex);

                    slot.SetupItem(
                        itemData,
                        isEquipped,
                        isSelected,
                        OnSlotClicked,
                        OnSlotEquipClicked
                    );

                    if (isSelected)
                    {
                        currentlySelectedSlot = slot;
                        UpdatePreviewDetails(itemData, isEquipped);
                    }
                }
                else
                {
                    slot.SetupEmpty(isBlocked: true);
                }
            }

            for (int i = targetSlotCount; i < spawnedSlots.Count; i++)
            {
                spawnedSlots[i].gameObject.SetActive(false);
            }

            if (ownedItems.Count == 0)
            {
                if (previewItemNameText != null) previewItemNameText.text = "";
                if (actionButton != null) actionButton.gameObject.SetActive(false);
                if (inActionButton != null) inActionButton.SetActive(false);
            }
        }

        private void OnSlotClicked(InventoryItemSlotUI clickedSlot)
        {
            if (clickedSlot == null || clickedSlot.ItemData == null) return;
            AudioManager.Instance?.PlayButtonClick();

            if (currentlySelectedSlot != null)
            {
                currentlySelectedSlot.SetSelected(false);
            }

            currentlySelectedSlot = clickedSlot;
            currentlySelectedSlot.SetSelected(true);

            bool isEquipped = IsItemEquipped(clickedSlot.ItemData);

            UpdatePreviewDetails(clickedSlot.ItemData, isEquipped);
        }

        private void UpdatePreviewDetails(ShopItemData itemData, bool isEquipped)
        {
            if (itemData == null) return;

            if (previewItemNameText != null)
            {
                previewItemNameText.text = itemData.DisplayName;
            }

            CharacterPreviewStage stage = previewStage != null ? previewStage : CharacterPreviewStage.Instance;
            if (stage != null)
            {
                if (itemData.ItemId == "reiny_default")
                {
                    stage.ResetToDefaultSkin();
                }
                else if (itemData.SkinDefinition != null)
                {
                    stage.SetSkin(itemData.SkinDefinition);
                }
                else if (itemData.Material != null)
                {
                    stage.SetMaterial(itemData.Material);
                }
            }

            if (actionButton != null)
            {
                actionButton.gameObject.SetActive(false);
            }
            if (inActionButton != null)
            {
                inActionButton.SetActive(false);
            }
        }

        private void OnSlotEquipClicked(InventoryItemSlotUI slot)
        {
            if (slot == null || slot.ItemData == null) return;
            if (slot.IsEquipped) return;

            AudioManager.Instance?.PlayEquipItem();

            var item = slot.ItemData;
            string previousSkin = AuthManager.Instance?.CurrentUser?.equippedSkin;

            if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
            {
                AuthManager.Instance.CurrentUser.equippedSkin = item.ItemId;
                AuthManager.Instance.CurrentUser.avatar = item.ItemId;
            }
            ApplyEquippedSkinToPreview();
            RefreshSlotEquippedStates();
            OnEquipRequested?.Invoke(item);

            Debug.Log($"[INVENTORY] ⚔️ Đang đồng bộ trang bị lên server: {item.DisplayName} ({item.ItemId})");

            StartCoroutine(ApiClient.EquipItem(
                item.ItemId,
                () =>
                {
                    Debug.Log($"[INVENTORY] ✅ Server đã xác nhận trang bị thành công: {item.DisplayName}");
                    NotificationPopupUI.ShowSuccess($"Equipped {item.DisplayName} successfully!");
                },
                err =>
                {
                    Debug.LogError($"[INVENTORY] ❌ Lỗi trang bị từ server: {err}");
                    string displayErr = !string.IsNullOrWhiteSpace(err)
                        ? err
                        : $"Failed to equip {item.DisplayName}. Please try again.";
                    NotificationPopupUI.ShowError(displayErr);
                    if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
                    {
                        AuthManager.Instance.CurrentUser.equippedSkin = previousSkin;
                        AuthManager.Instance.CurrentUser.avatar = previousSkin;
                    }
                    ApplyEquippedSkinToPreview();
                    RefreshSlotEquippedStates();
                }
            ));
        }

        private void HandleActionButtonClick()
        {
            if (currentlySelectedSlot == null || currentlySelectedSlot.ItemData == null) return;
            OnSlotEquipClicked(currentlySelectedSlot);
        }

        private void RefreshSlotEquippedStates()
        {
            foreach (var slot in spawnedSlots)
            {
                if (slot != null && slot.gameObject.activeSelf && slot.ItemData != null)
                {
                    bool equipped = IsItemEquipped(slot.ItemData);
                    slot.SetEquipped(equipped);
                }
            }
        }

        private bool IsItemEquipped(ShopItemData itemData)
        {
            if (itemData == null) return false;

            string currentSkin = AuthManager.Instance?.CurrentUser?.equippedSkin;

            if (string.IsNullOrEmpty(currentSkin))
            {
                string av = AuthManager.Instance?.CurrentUser?.avatar;
                if (!string.IsNullOrEmpty(av) && !av.StartsWith("avatar_"))
                {
                    currentSkin = av;
                }
            }

            bool isDefault = string.IsNullOrEmpty(currentSkin) || currentSkin == "reiny_default" || currentSkin == "avatar_01";

            if (isDefault)
            {
                return itemData.ItemId == "reiny_default";
            }

            if (string.Equals(currentSkin, itemData.ItemId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (itemData.SkinDefinition != null && string.Equals(currentSkin, itemData.SkinDefinition.SkinId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public void CloseInventory()
        {
            AudioManager.Instance?.PlayPanelClose();
            gameObject.SetActive(false);
        }
    }
}

