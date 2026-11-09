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
            }

            // Tự tìm InAction_button nếu chưa kéo trong Inspector
            if (inActionButton == null && actionButton != null)
            {
                var t = actionButton.transform.Find("InAction_button") ?? actionButton.transform.Find("InActionButton");
                if (t != null) inActionButton = t.gameObject;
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

            // 1. Đồng bộ model 3D theo trang phục đang mặc thực tế của người chơi
            ApplyEquippedSkinToPreview();

            // 2. Làm mới giao diện theo các đồ đã sở hữu
            RefreshInventoryView();

            // 3. Tải danh sách vật phẩm người chơi sở hữu từ Backend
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

            string currentAvatar = AuthManager.Instance?.CurrentUser?.avatar;
            if (string.IsNullOrEmpty(currentAvatar) || currentAvatar == "reiny_default" || currentAvatar == "avatar_01")
            {
                stage.ResetToDefaultSkin();
            }
            else
            {
                stage.SetSkinById(currentAvatar, reinySkinCatalog);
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
        }

        /// <summary>
        /// Chuyển tab danh mục (Character, Accessory, Emote)
        /// </summary>
        public void SwitchCategory(ShopItemCategory category)
        {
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
                allItems = catalog.GetItemsByCategory(currentCategory);
            }
            else if (currentCategory == ShopItemCategory.Character)
            {
                // Chỉ thêm skin gốc Reiny Default nếu có ảnh đại diện (defaultSkinThumbnail)
                if (defaultSkinThumbnail != null)
                {
                    var defaultItem = ScriptableObject.CreateInstance<ShopItemData>();
                    defaultItem.InitializeDefaultSkin(defaultSkinThumbnail);
                    allItems.Add(defaultItem);
                }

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
                var itm = ownedItems[j];
                bool isEquipped = isDefaultAvatar
                    ? (itm.ItemId == "reiny_default")
                    : string.Equals(currentAvatar, itm.ItemId, StringComparison.OrdinalIgnoreCase);

                if (isEquipped)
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
                    bool isEquipped = isDefaultAvatar
                        ? (itemData.ItemId == "reiny_default")
                        : string.Equals(currentAvatar, itemData.ItemId, StringComparison.OrdinalIgnoreCase);

                    bool isSelected = (i == defaultSelectedIndex);

                    slot.SetupItem(
                        itemData,
                        isEquipped,
                        isSelected,
                        OnSlotClicked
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

            // Bỏ chọn ô cũ
            if (currentlySelectedSlot != null)
            {
                currentlySelectedSlot.SetSelected(false);
            }

            // Chọn ô mới
            currentlySelectedSlot = clickedSlot;
            currentlySelectedSlot.SetSelected(true);

            // Kiểm tra trạng thái đang mặc
            string currentAvatar = AuthManager.Instance?.CurrentUser?.avatar;
            bool isDefaultAvatar = string.IsNullOrEmpty(currentAvatar) || currentAvatar == "reiny_default" || currentAvatar == "avatar_01";
            bool isEquipped = isDefaultAvatar
                ? (clickedSlot.ItemData.ItemId == "reiny_default")
                : string.Equals(currentAvatar, clickedSlot.ItemData.ItemId, StringComparison.OrdinalIgnoreCase);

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

            // 3. Trạng thái nút bấm: Nút đỏ (EQUIP) vs Nút xám (EQUIPPED)
            if (actionButton != null && actionButtonText != null)
            {
                actionButton.gameObject.SetActive(true);

                if (isEquipped)
                {
                    // Đang trang bị món này: Bật nút xám InAction_button, khóa nút, chữ EQUIPPED
                    if (inActionButton != null) inActionButton.SetActive(true);
                    actionButton.interactable = false;
                    actionButtonText.text = "EQUIPPED";
                }
                else
                {
                    // Chưa trang bị: Ẩn nút xám, hiện nút đỏ ActionButton để người chơi bấm EQUIP
                    if (inActionButton != null) inActionButton.SetActive(false);
                    actionButton.interactable = true;
                    actionButtonText.text = "EQUIP";
                }
            }
        }

        private void HandleActionButtonClick()
        {
            if (currentlySelectedSlot == null || currentlySelectedSlot.ItemData == null) return;

            var item = currentlySelectedSlot.ItemData;

            // Trang bị vật phẩm
            if (actionButton != null) actionButton.interactable = false;
            if (actionButtonText != null) actionButtonText.text = "EQUIPPING...";

            StartCoroutine(ApiClient.EquipItem(
                item.ItemId,
                () =>
                {
                    Debug.Log($"[INVENTORY] Đã trang bị thành công: {item.DisplayName}");

                    // Cập nhật ngay avatar vào CurrentUser local
                    if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
                    {
                        AuthManager.Instance.CurrentUser.avatar = item.ItemId;
                    }

                    UpdatePreviewDetails(item, true);
                    OnEquipRequested?.Invoke(item);

                    // Làm mới lại trạng thái trang bị của các ô
                    RefreshSlotEquippedStates();
                },
                err =>
                {
                    Debug.LogError($"[INVENTORY] Lỗi trang bị: {err}");
                    if (actionButton != null) actionButton.interactable = true;
                    if (actionButtonText != null) actionButtonText.text = "EQUIP";
                }
            ));
        }

        private void RefreshSlotEquippedStates()
        {
            string currentAvatar = AuthManager.Instance?.CurrentUser?.avatar;
            bool isDefaultAvatar = string.IsNullOrEmpty(currentAvatar) || currentAvatar == "reiny_default" || currentAvatar == "avatar_01";

            foreach (var slot in spawnedSlots)
            {
                if (slot != null && slot.gameObject.activeSelf && slot.ItemData != null)
                {
                    bool equipped = isDefaultAvatar
                        ? (slot.ItemData.ItemId == "reiny_default")
                        : string.Equals(currentAvatar, slot.ItemData.ItemId, StringComparison.OrdinalIgnoreCase);

                    slot.SetEquipped(equipped);
                }
            }
        }

        public void CloseInventory()
        {
            gameObject.SetActive(false);
        }
    }
}

