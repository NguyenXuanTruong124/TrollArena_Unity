using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrollArena.Client.UI.Shop.Data;
using TrollArena.Client.Auth;
using TrollArena.Cosmetics.ReinyV1;
using TrollArena.Client.Network;

namespace TrollArena.Client.UI.Shop
{
    /// <summary>
    /// Điều khiển toàn bộ màn hình Shop (Cửa hàng) và Túi đồ (Inventory).
    /// </summary>
    public class ShopUIController : MonoBehaviour
    {
        [Header("Catalog & References")]
        [Tooltip("Danh mục tổng hợp tất cả vật phẩm")]
        [SerializeField] private ShopCatalog catalog;

        [Tooltip("Catalog skin có sẵn của Reiny (có thể kéo ReinySkinCatalog vào dùng luôn)")]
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
        [Tooltip("Vùng chứa lưới 8 ô (GridLayoutGroup)")]
        [SerializeField] private Transform gridContainer;

        [Tooltip("Prefab của 1 ô vật phẩm")]
        [SerializeField] private ShopItemSlotUI slotPrefab;

        [Header("Preview Details (Khung bên phải)")]
        [Tooltip("Text hiển thị tên skin/item đang chọn")]
        [SerializeField] private TextMeshProUGUI previewItemNameText;

        [Tooltip("Nút hành động chính (MUA / ĐÃ CÓ / TRANG BỊ)")]
        [SerializeField] private Button actionButton;

        [Tooltip("Text trên nút hành động chính")]
        [SerializeField] private TextMeshProUGUI actionButtonText;

        [Header("Header Currencies")]
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI gemsText;
        [SerializeField] private Button closeButton;

        [Header("Category Tabs")]
        [SerializeField] private Button characterTabButton;
        [SerializeField] private Button accessoryTabButton;
        [SerializeField] private Button emoteTabButton;

        [Header("Sprites")]
        [SerializeField] private Sprite coinIconSprite;
        [SerializeField] private Sprite gemIconSprite;

        // Runtime states
        private ShopItemCategory currentCategory = ShopItemCategory.Character;
        private List<ShopItemSlotUI> spawnedSlots = new List<ShopItemSlotUI>();
        private ShopItemSlotUI currentlySelectedSlot;
        private HashSet<string> ownedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Events
        public event Action<ShopItemData> OnPurchaseRequested;
        public event Action<ShopItemData> OnEquipRequested;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseShop);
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

            // Mặc định luôn sở hữu skin gốc
            ownedItemIds.Add("reiny_default");
        }

        private void OnEnable()
        {
            UpdateUserCurrencies();
            RefreshShopView();

            if (AuthManager.Instance != null && AuthManager.Instance.IsLoggedIn)
            {
                StartCoroutine(ApiClient.FetchMyInventory(
                    ownedList =>
                    {
                        SetOwnedItems(ownedList);
                    },
                    err =>
                    {
                        Debug.LogWarning($"[SHOP] Không thể tải kho đồ từ server: {err}");
                    }
                ));
            }
        }

        /// <summary>
        /// Cập nhật hiển thị số dư Coins & Gems từ AuthManager
        /// </summary>
        public void UpdateUserCurrencies()
        {
            if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
            {
                var user = AuthManager.Instance.CurrentUser;
                var wallet = user.ActiveWallet;
                if (coinsText != null) coinsText.text = (wallet != null ? wallet.coins : 0).ToString("N0");
                if (gemsText != null) gemsText.text = (wallet != null ? wallet.gems : 0).ToString("N0");
            }
            else
            {
                // Giá trị demo nếu chưa login
                if (coinsText != null) coinsText.text = "12,450";
                if (gemsText != null) gemsText.text = "250";
            }
        }

        /// <summary>
        /// Cập nhật danh sách các Item ID mà người chơi đã sở hữu từ Backend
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

            RefreshShopView();
        }

        /// <summary>
        /// Chuyển đổi tab danh mục (Character, Accessory, Emote)
        /// </summary>
        public void SwitchCategory(ShopItemCategory category)
        {
            currentCategory = category;
            RefreshShopView();
        }

        /// <summary>
        /// Làm mới toàn bộ lưới vật phẩm theo danh mục hiện tại
        /// </summary>
        public void RefreshShopView()
        {
            List<ShopItemData> items = new List<ShopItemData>();

            if (catalog != null)
            {
                items = catalog.GetItemsByCategory(currentCategory);
            }
            else if (reinySkinCatalog != null && currentCategory == ShopItemCategory.Character)
            {
                // Tự động chuyển đổi các skin trong ReinySkinCatalog thành ShopItemData
                foreach (var skin in reinySkinCatalog.Skins)
                {
                    if (skin == null) continue;
                    var item = ScriptableObject.CreateInstance<ShopItemData>();
                    int mockPrice = string.Equals(skin.SkinId, "reiny_default", StringComparison.OrdinalIgnoreCase) ? 0 : 700;
                    item.InitializeFromSkin(skin, mockPrice, ShopCurrencyType.Gems);
                    items.Add(item);
                }
            }

            if (items.Count == 0 && catalog == null && reinySkinCatalog == null)
            {
                Debug.LogWarning("[SHOP] Chưa gán ShopCatalog hoặc ReinySkinCatalog vào ShopUIController.");
                return;
            }

            // Tái sử dụng hoặc sinh slot mới
            int count = items.Count;
            for (int i = 0; i < count; i++)
            {
                ShopItemSlotUI slot;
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

                var itemData = items[i];
                bool isOwned = itemData.IsDefaultOwned || ownedItemIds.Contains(itemData.ItemId);
                bool isSelected = (i == 0); // Mặc định chọn ô đầu tiên

                slot.Setup(
                    itemData,
                    isOwned,
                    isSelected,
                    OnSlotClicked,
                    coinIconSprite,
                    gemIconSprite
                );

                if (isSelected)
                {
                    currentlySelectedSlot = slot;
                    UpdatePreviewDetails(slot.ItemData, isOwned);
                }
            }

            // Ẩn các slot dư thừa
            for (int i = count; i < spawnedSlots.Count; i++)
            {
                spawnedSlots[i].gameObject.SetActive(false);
            }
        }

        private void OnSlotClicked(ShopItemSlotUI clickedSlot)
        {
            if (clickedSlot == null) return;

            // Bỏ chọn ô cũ
            if (currentlySelectedSlot != null)
            {
                currentlySelectedSlot.SetSelected(false);
            }

            // Chọn ô mới
            currentlySelectedSlot = clickedSlot;
            currentlySelectedSlot.SetSelected(true);

            // Cập nhật thông tin và 3D Preview
            UpdatePreviewDetails(clickedSlot.ItemData, clickedSlot.IsOwned);
        }

        private void UpdatePreviewDetails(ShopItemData itemData, bool isOwned)
        {
            if (itemData == null) return;

            // 1. Cập nhật tên skin
            if (previewItemNameText != null)
            {
                previewItemNameText.text = itemData.DisplayName;
            }

            // 2. Cập nhật 3D Preview Model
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

            // 3. Cập nhật nút bấm hành động (BUY / EQUIP / EQUIPPED)
            if (actionButton != null && actionButtonText != null)
            {
                if (isOwned)
                {
                    bool isEquipped = false;
                    if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
                    {
                        isEquipped = string.Equals(AuthManager.Instance.CurrentUser.avatar, itemData.ItemId, StringComparison.OrdinalIgnoreCase);
                    }

                    if (isEquipped)
                    {
                        actionButtonText.text = "EQUIPPED";
                        actionButton.interactable = false;
                    }
                    else
                    {
                        actionButtonText.text = "EQUIP";
                        actionButton.interactable = true;
                    }
                }
                else
                {
                    string currency = itemData.CurrencyType == ShopCurrencyType.Coins ? "COINS" : "GEMS";
                    actionButtonText.text = $"BUY ({itemData.Price:N0} {currency})";
                    actionButton.interactable = true;
                }
            }
        }

        private void HandleActionButtonClick()
        {
            if (currentlySelectedSlot == null || currentlySelectedSlot.ItemData == null) return;

            var item = currentlySelectedSlot.ItemData;
            bool isOwned = currentlySelectedSlot.IsOwned;

            if (isOwned)
            {
                // Trang bị (Equip)
                if (actionButtonText != null) actionButtonText.text = "EQUIPPING...";
                actionButton.interactable = false;

                StartCoroutine(ApiClient.EquipItem(
                    item.ItemId,
                    () =>
                    {
                        Debug.Log($"[SHOP] Đã trang bị thành công: {item.DisplayName}");
                        if (actionButtonText != null) actionButtonText.text = "EQUIPPED";
                        actionButton.interactable = false;
                        OnEquipRequested?.Invoke(item);
                    },
                    err =>
                    {
                        Debug.LogError($"[SHOP] Lỗi trang bị: {err}");
                        if (actionButtonText != null) actionButtonText.text = "EQUIP";
                        actionButton.interactable = true;
                    }
                ));
            }
            else
            {
                // Mua (Purchase)
                if (actionButtonText != null) actionButtonText.text = "BUYING...";
                actionButton.interactable = false;

                StartCoroutine(ApiClient.PurchaseItem(
                    item.ItemId,
                    res =>
                    {
                        Debug.Log($"[SHOP] Mua thành công món: {item.DisplayName}!");
                        ownedItemIds.Add(item.ItemId);
                        currentlySelectedSlot.UpdateOwnershipState(true);
                        UpdateUserCurrencies();
                        UpdatePreviewDetails(item, true);
                        OnPurchaseRequested?.Invoke(item);
                    },
                    err =>
                    {
                        Debug.LogError($"[SHOP] Mua thất bại: {err}");
                        string currency = item.CurrencyType == ShopCurrencyType.Coins ? "COINS" : "GEMS";
                        if (actionButtonText != null) actionButtonText.text = $"BUY ({item.Price:N0} {currency})";
                        actionButton.interactable = true;
                    }
                ));
            }
        }

        public void CloseShop()
        {
            gameObject.SetActive(false);
        }
    }
}
