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
    /// <summary>
    /// Điều khiển toàn bộ màn hình Túi đồ (Inventory).
    /// Chỉ hiển thị các vật phẩm người chơi ĐÃ SỞ HỮU, cho phép xem trước 3D và Trang bị (Equip).
    /// </summary>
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

        // Runtime states
        private ShopItemCategory currentCategory = ShopItemCategory.Character;
        private List<InventoryItemSlotUI> spawnedSlots = new List<InventoryItemSlotUI>();
        private InventoryItemSlotUI currentlySelectedSlot;
        private HashSet<string> ownedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private ShopItemData runtimeDefaultSkinItem;

        // Events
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
                // Ẩn nút trang bị dưới 3D preview theo thiết kế mới (dùng nút vàng Button_Equip trên slot)
                actionButton.gameObject.SetActive(false);
            }

            // Tự tìm InAction_button nếu chưa kéo trong Inspector
            if (inActionButton == null && actionButton != null)
            {
                var t = actionButton.transform.Find("InAction_button") ?? actionButton.transform.Find("InActionButton");
                if (t != null) inActionButton = t.gameObject;
            }
            if (inActionButton != null)
            {
                inActionButton.SetActive(false);
            }

            // Tự tìm Tab Highlights nếu chưa kéo trong Inspector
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

            // Tự động liên kết previewStage với CharacterRotateHandler trên Model3D nếu có
            if (previewStage != null)
            {
                var rotateHandler = GetComponentInChildren<CharacterRotateHandler>(true);
                if (rotateHandler != null)
                {
                    rotateHandler.SetPreviewStage(previewStage);
                }
            }

            // Mặc định luôn sở hữu skin gốc
            ownedItemIds.Add("reiny_default");

            // Tự động ẩn panel khi khởi động game
            if (AuthManager.Instance == null || !AuthManager.Instance.IsLoggedIn)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            UpdateCategoryTabVisuals();

            // ⚡ 1. NẠP NGAY KHO ĐỒ TỪ RAM (0ms tức thì, không đợi mạng)
            if (ShopApiClient.IsInventoryLoaded)
            {
                ownedItemIds.Clear();
                ownedItemIds.Add("reiny_default");
                foreach (var id in ShopApiClient.CachedOwnedItemIds)
                {
                    ownedItemIds.Add(id);
                }
            }

            // 2. Đồng bộ model 3D theo trang phục đang mặc thực tế của người chơi
            ApplyEquippedSkinToPreview();

            // 3. Làm mới giao diện theo các đồ đã sở hữu
            RefreshInventoryView();

            // ⚡ 4. Tải ngầm đồng bộ tiếp từ Backend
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

        /// <summary>
        /// Áp dụng ngay skin đang mặc của người chơi lên Preview Stage của Inventory
        /// </summary>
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

        /// <summary>
        /// Nhận thông báo vừa mua đồ mới thành công từ Shop
        /// </summary>
        public void AddOwnedItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            if (!ownedItemIds.Contains(itemId))
            {
                ownedItemIds.Add(itemId);
                RefreshInventoryView();
            }
        }

        /// <summary>
        /// Cập nhật danh sách Item ID đã sở hữu từ Backend
        /// </summary>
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

        /// <summary>
        /// Chuyển tab danh mục (Character, Accessory, Emote)
        /// </summary>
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

        /// <summary>
        /// Làm mới danh sách ô trong túi đồ: CHỈ HIỂN THỊ ĐỒ ĐÃ SỞ HỮU
        /// </summary>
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

            // Luôn đảm bảo skin nhân vật mặc định (reiny_default) xuất hiện ở đầu tab Character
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

            // Lọc ra các vật phẩm đã sở hữu (CHỈ CÁC VẬT PHẨM ĐÃ MUA HOẶC MẶC ĐỊNH SỞ HỮU)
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

            // CHỈ hiển thị đúng số lượng vật phẩm người chơi sở hữu (hoàn toàn bỏ các ô khóa / Boder_Block)
            int targetSlotCount = ownedItems.Count;

            currentlySelectedSlot = null;

            // Xác định skin đang mặc hiện tại
            string currentAvatar = AuthManager.Instance?.CurrentUser?.avatar;
            bool isDefaultAvatar = string.IsNullOrEmpty(currentAvatar) || currentAvatar == "reiny_default" || currentAvatar == "avatar_01";

            // Tìm vị trí của item đang được mặc để chọn ưu tiên (focus mặc định)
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
                    // Ô trống / Ô khóa
                    slot.SetupEmpty(isBlocked: true);
                }
            }

            // Ẩn các slot dư
            for (int i = targetSlotCount; i < spawnedSlots.Count; i++)
            {
                spawnedSlots[i].gameObject.SetActive(false);
            }

            // Nếu không có đồ nào trong danh mục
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

            // Bỏ chọn ô cũ
            if (currentlySelectedSlot != null)
            {
                currentlySelectedSlot.SetSelected(false);
            }

            // Chọn ô mới
            currentlySelectedSlot = clickedSlot;
            currentlySelectedSlot.SetSelected(true);

            // Kiểm tra trạng thái đang mặc
            bool isEquipped = IsItemEquipped(clickedSlot.ItemData);

            UpdatePreviewDetails(clickedSlot.ItemData, isEquipped);
        }

        private void UpdatePreviewDetails(ShopItemData itemData, bool isEquipped)
        {
            if (itemData == null) return;

            // 1. Tên skin
            if (previewItemNameText != null)
            {
                previewItemNameText.text = itemData.DisplayName;
            }

            // 2. 3D Preview Model (Chỉ tác động lên Preview Stage của Inventory)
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

            // 3. Ẩn nút bấm dưới mô hình 3D (Đã chuyển sang nút màu vàng Button_Equip trên từng ô)
            if (actionButton != null)
            {
                actionButton.gameObject.SetActive(false);
            }
            if (inActionButton != null)
            {
                inActionButton.SetActive(false);
            }
        }

        /// <summary>
        /// Xử lý khi người chơi bấm nút màu vàng Button_Equip trên chính ô vật phẩm
        /// </summary>
        private void OnSlotEquipClicked(InventoryItemSlotUI slot)
        {
            if (slot == null || slot.ItemData == null) return;
            if (slot.IsEquipped) return;

            AudioManager.Instance?.PlayEquipItem();

            var item = slot.ItemData;
            string previousSkin = AuthManager.Instance?.CurrentUser?.equippedSkin;

            // ⚡ OPTIMISTIC UI UPDATE: Cập nhật giao diện 0ms tức thì, không bắt người chơi đợi mạng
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
                    // Rollback lại trạng thái cũ nếu server từ chối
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

        /// <summary>
        /// Kiểm tra một vật phẩm có đang được trang bị bởi người chơi hay không
        /// </summary>
        private bool IsItemEquipped(ShopItemData itemData)
        {
            if (itemData == null) return false;

            // 1. Ưu tiên kiểm tra từ equippedSkin (lấy trực tiếp từ Database user_inventory.is_equipped)
            string currentSkin = AuthManager.Instance?.CurrentUser?.equippedSkin;

            // 2. Fallback: Nếu equippedSkin chưa có, thử lấy từ CurrentUser.avatar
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

