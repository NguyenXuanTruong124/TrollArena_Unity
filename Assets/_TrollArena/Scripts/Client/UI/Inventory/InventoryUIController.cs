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

        [Tooltip("Tổng số ô hiển thị cố định trên lưới (mặc định 8 ô, các ô trống sẽ hiện viền Boder_Block)")]
        [SerializeField] private int totalFixedSlots = 8;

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
            RefreshInventoryView();

            // Tải danh sách vật phẩm người chơi sở hữu từ Backend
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
            else if (reinySkinCatalog != null && currentCategory == ShopItemCategory.Character)
            {
                foreach (var skin in reinySkinCatalog.Skins)
                {
                    if (skin == null) continue;
                    var item = ScriptableObject.CreateInstance<ShopItemData>();
                    item.InitializeFromSkin(skin, 0, ShopCurrencyType.Gems);
                    allItems.Add(item);
                }
            }

            // Lọc ra các vật phẩm đã sở hữu
            List<ShopItemData> ownedItems = new List<ShopItemData>();
            foreach (var item in allItems)
            {
                if (item.IsDefaultOwned || ownedItemIds.Contains(item.ItemId))
                {
                    ownedItems.Add(item);
                }
            }

            // Tính số lượng ô cần hiển thị (tối thiểu totalFixedSlots hoặc theo số đồ đang có)
            int targetSlotCount = totalFixedSlots > 0 ? Mathf.Max(totalFixedSlots, ownedItems.Count) : ownedItems.Count;

            currentlySelectedSlot = null;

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
                    bool isEquipped = false;
                    if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
                    {
                        isEquipped = string.Equals(AuthManager.Instance.CurrentUser.avatar, itemData.ItemId, StringComparison.OrdinalIgnoreCase);
                    }

                    bool isSelected = (i == 0); // Mặc định chọn ô đầu tiên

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
            bool isEquipped = false;
            if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
            {
                isEquipped = string.Equals(AuthManager.Instance.CurrentUser.avatar, clickedSlot.ItemData.ItemId, StringComparison.OrdinalIgnoreCase);
            }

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

            // 2. 3D Preview Model
            CharacterPreviewStage stage = previewStage != null ? previewStage : CharacterPreviewStage.Instance;
            if (stage != null)
            {
                if (itemData.SkinDefinition != null)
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
            foreach (var slot in spawnedSlots)
            {
                if (slot != null && slot.gameObject.activeSelf && slot.ItemData != null)
                {
                    bool equipped = string.Equals(currentAvatar, slot.ItemData.ItemId, StringComparison.OrdinalIgnoreCase);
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

