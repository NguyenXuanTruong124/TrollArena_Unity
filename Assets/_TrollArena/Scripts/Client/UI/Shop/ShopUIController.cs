using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrollArena.Client.UI.Shop.Data;
using TrollArena.Client.Auth;
using TrollArena.Cosmetics.ReinyV1;
using TrollArena.Client.Network;
using TrollArena.Client.Audio;
using TrollArena.Client.UI.Common;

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

        [Header("Action Buttons (Nút Đỏ vs Nút Xám)")]
        [Tooltip("Nút hành động chính (MUA - Nút đỏ ActionButton)")]
        [SerializeField] private Button actionButton;

        [Tooltip("Text trên nút hành động chính (ActionButtonText)")]
        [SerializeField] private TextMeshProUGUI actionButtonText;

        [Tooltip("Nút màu xám báo hiệu vật phẩm đã sở hữu không thể mua nữa (Kéo InAction_button vào đây)")]
        [SerializeField] private GameObject inActionButton;

        [Tooltip("Text hiển thị trên nút khi vật phẩm đã được sở hữu (mặc định: 'OWNED')")]
        [SerializeField] private string ownedButtonText = "OWNED";

        [Header("Top Up (Nạp Gems)")]
        [Tooltip("Nút dấu cộng (+) nạp Gems (Kéo Button_addGems vào đây)")]
        [SerializeField] private Button addGemsButton;

        [Tooltip("URL trang nạp tiền (có SSO ticket)")]
        [SerializeField] private string topUpUrl = "https://trollarena.kaelvercula.me/";

        private bool isRequestingTopUp = false;
        private Coroutine topUpPollingCoroutine;

        [Header("Header Currencies")]
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI gemsText;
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

        [Header("Sprites")]
        [SerializeField] private Sprite coinIconSprite;
        [SerializeField] private Sprite gemIconSprite;

        // Runtime states
        private ShopItemCategory currentCategory = ShopItemCategory.Character;
        private List<ShopItemSlotUI> spawnedSlots = new List<ShopItemSlotUI>();
        private ShopItemSlotUI currentlySelectedSlot;
        private HashSet<string> ownedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, ShopBackendItem> backendItemsMap = new Dictionary<string, ShopBackendItem>(StringComparer.OrdinalIgnoreCase);
        private bool isBackendLoaded = false;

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

            // Tự tìm addGemsButton nếu chưa kéo trong Inspector
            if (addGemsButton == null)
            {
                foreach (var b in GetComponentsInChildren<Button>(true))
                {
                    if (b.name.Equals("Button_addGems", StringComparison.OrdinalIgnoreCase) ||
                        b.name.IndexOf("addgems", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        addGemsButton = b;
                        break;
                    }
                }
            }

            if (addGemsButton != null)
            {
                addGemsButton.onClick.AddListener(HandleTopUpClicked);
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

        private void OnDestroy()
        {
            if (addGemsButton != null)
            {
                addGemsButton.onClick.RemoveListener(HandleTopUpClicked);
            }
        }

        private void OnEnable()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnProfileLoaded += HandleProfileUpdated;
                AuthManager.Instance.OnProfileUpdated += HandleProfileUpdated;
            }

            // ⚡ 1. NẠP NGAY DỮ LIỆU TỪ RAM (0ms tức thì, không bắt người chơi chờ mạng)
            if (ShopApiClient.IsShopItemsLoaded)
            {
                backendItemsMap.Clear();
                foreach (var pair in ShopApiClient.CachedShopItemsMap)
                {
                    backendItemsMap[pair.Key] = pair.Value;
                }
                isBackendLoaded = true;
            }

            if (ShopApiClient.IsInventoryLoaded)
            {
                ownedItemIds.Clear();
                ownedItemIds.Add("reiny_default");
                foreach (var id in ShopApiClient.CachedOwnedItemIds)
                {
                    ownedItemIds.Add(id);
                }
            }

            UpdateCategoryTabVisuals();
            UpdateUserCurrencies();
            RefreshShopView(); // Render ngay lập tức frame đầu tiên!

            // ⚡ 2. CHẠY NGẦM RE-VALIDATION (Tải ngầm đồng bộ tiếp từ server nếu có thay đổi)
            if (ApiClient != null)
            {
                // Tải thông tin danh mục, giá tiền và loại tiền (Coins/Gems) thực tế từ Backend
                StartCoroutine(ApiClient.FetchShopItems(
                    items =>
                    {
                        backendItemsMap.Clear();
                        if (items != null)
                        {
                            foreach (var item in items)
                            {
                                if (!string.IsNullOrEmpty(item.name)) backendItemsMap[item.name] = item;
                                if (!string.IsNullOrEmpty(item.id)) backendItemsMap[item.id] = item;
                            }
                        }
                        isBackendLoaded = true;
                        RefreshShopView();
                    },
                    err =>
                    {
                        Debug.LogWarning($"[SHOP] Không thể tải danh sách giá từ server: {err}");
                    }
                ));
            }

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

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnProfileLoaded -= HandleProfileUpdated;
                AuthManager.Instance.OnProfileUpdated -= HandleProfileUpdated;
            }

            if (topUpPollingCoroutine != null)
            {
                StopCoroutine(topUpPollingCoroutine);
                topUpPollingCoroutine = null;
            }
        }

        private void HandleProfileUpdated(UserData user)
        {
            UpdateUserCurrencies();
        }

        /// <summary>
        /// Xử lý bấm nút (+) nạp Gems: Lấy SSO ticket rồi mở trang Web nạp tiền, tự động cập nhật số dư ví
        /// </summary>
        public void HandleTopUpClicked()
        {
            AudioManager.Instance?.PlayButtonClick();

            if (string.IsNullOrEmpty(topUpUrl))
            {
                Debug.LogWarning("[SHOP UI] topUpUrl đang để trống!");
                return;
            }

            if (isRequestingTopUp) return;

            string targetUrl = topUpUrl.TrimEnd('/');
            if (!targetUrl.Contains("/topup") && !targetUrl.Contains("/nap-gems"))
            {
                targetUrl += "/topup";
            }

            if (AuthManager.Instance != null && AuthManager.Instance.IsLoggedIn)
            {
                isRequestingTopUp = true;
                Debug.Log("[SHOP UI] Đang lấy SSO ticket để tự động đăng nhập Web nạp tiền...");
                AuthManager.Instance.RequestSsoTicket(
                    ticket =>
                    {
                        isRequestingTopUp = false;
                        string separator = targetUrl.Contains("?") ? "&" : "?";
                        string fullUrl = $"{targetUrl}{separator}ticket={ticket}";
                        Debug.Log($"[SHOP UI] Mở trang nạp game kèm SSO ticket: {fullUrl}");
                        Application.OpenURL(fullUrl);
                        StartTopUpPolling();
                    },
                    error =>
                    {
                        isRequestingTopUp = false;
                        Debug.LogWarning($"[SHOP UI] Không lấy được SSO ticket ({error}), mở web ở chế độ thường.");
                        Application.OpenURL(targetUrl);
                        StartTopUpPolling();
                    }
                );
            }
            else
            {
                Debug.Log($"[SHOP UI] Chưa đăng nhập trong game, mở web ở chế độ thường: {targetUrl}");
                Application.OpenURL(targetUrl);
            }
        }

        private void StartTopUpPolling()
        {
            if (topUpPollingCoroutine != null)
            {
                StopCoroutine(topUpPollingCoroutine);
            }
            topUpPollingCoroutine = StartCoroutine(PollWalletAfterTopUpRoutine());
        }

        private IEnumerator PollWalletAfterTopUpRoutine()
        {
            int initialGems = AuthManager.Instance?.CurrentUser?.ActiveWallet?.gems ?? 0;
            Debug.Log($"[SHOP UI] Bắt đầu tự động kiểm tra số dư sau nạp tiền (Số Gems hiện tại: {initialGems})...");

            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForSecondsRealtime(3f);

                if (AuthManager.Instance == null || !AuthManager.Instance.IsLoggedIn)
                    yield break;

                AuthManager.Instance.LoadMyProfile();

                int currentGems = AuthManager.Instance?.CurrentUser?.ActiveWallet?.gems ?? 0;
                if (currentGems > initialGems)
                {
                    Debug.Log($"[SHOP UI] ✅ Đã nhận diện nạp tiền thành công! Gems tăng từ {initialGems} -> {currentGems}");
                    UpdateUserCurrencies();
                    topUpPollingCoroutine = null;
                    yield break;
                }
            }

            topUpPollingCoroutine = null;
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
            AudioManager.Instance?.PlayButtonClick();
            currentCategory = category;
            UpdateCategoryTabVisuals();
            RefreshShopView();
        }

        /// <summary>
        /// Cập nhật bật/tắt khung viền highlight của từng tab danh mục
        /// </summary>
        private void UpdateCategoryTabVisuals()
        {
            if (characterTabHighlight != null) characterTabHighlight.SetActive(currentCategory == ShopItemCategory.Character);
            if (accessoryTabHighlight != null) accessoryTabHighlight.SetActive(currentCategory == ShopItemCategory.Accessory);
            if (emoteTabHighlight != null) emoteTabHighlight.SetActive(currentCategory == ShopItemCategory.Emote);
        }

        /// <summary>
        /// Làm mới toàn bộ lưới vật phẩm theo danh mục hiện tại
        /// </summary>
        public void RefreshShopView()
        {
            List<ShopItemData> items = new List<ShopItemData>();

            if (catalog != null)
            {
                var catalogItems = catalog.GetItemsByCategory(currentCategory);
                foreach (var itm in catalogItems)
                {
                    if (itm == null) continue;

                    // Nếu backend đã tải dữ liệu, chỉ hiển thị vật phẩm đang bán (is_active)
                    if (isBackendLoaded)
                    {
                        if (!backendItemsMap.TryGetValue(itm.ItemId, out var beItem) &&
                            !backendItemsMap.TryGetValue(itm.DisplayName, out beItem))
                        {
                            // Backend đã ẩn hoặc không có vật phẩm này trong Shop
                            continue;
                        }

                        if (!beItem.is_active)
                        {
                            continue;
                        }

                        var curr = string.Equals(beItem.currency_type, "gems", StringComparison.OrdinalIgnoreCase)
                            ? ShopCurrencyType.Gems
                            : ShopCurrencyType.Coins;
                        itm.UpdatePriceAndCurrency(beItem.price, curr);
                    }
                    else if (backendItemsMap.TryGetValue(itm.ItemId, out var beItem))
                    {
                        var curr = string.Equals(beItem.currency_type, "gems", StringComparison.OrdinalIgnoreCase)
                            ? ShopCurrencyType.Gems
                            : ShopCurrencyType.Coins;
                        itm.UpdatePriceAndCurrency(beItem.price, curr);
                    }

                    items.Add(itm);
                }
            }
            else if (reinySkinCatalog != null && currentCategory == ShopItemCategory.Character)
            {
                // Tự động chuyển đổi các skin trong ReinySkinCatalog thành ShopItemData với giá và loại tiền chính xác từ Backend
                foreach (var skin in reinySkinCatalog.Skins)
                {
                    if (skin == null) continue;

                    int price = 0;
                    ShopCurrencyType currency = ShopCurrencyType.Coins;

                    if (isBackendLoaded)
                    {
                        // Khi đã kết nối Backend thành công: Chỉ hiển thị những skin đang được kích hoạt bán (is_active == true)
                        if (!backendItemsMap.TryGetValue(skin.SkinId, out var beItem) &&
                            !backendItemsMap.TryGetValue(skin.DisplayName, out beItem))
                        {
                            // Skin này không có trong Shop Backend hoặc đã bị Quản trị viên ẩn đi (is_active = false)
                            continue;
                        }

                        if (!beItem.is_active)
                        {
                            continue;
                        }

                        price = beItem.price;
                        currency = string.Equals(beItem.currency_type, "gems", StringComparison.OrdinalIgnoreCase)
                            ? ShopCurrencyType.Gems
                            : ShopCurrencyType.Coins;
                    }
                    else if (backendItemsMap.TryGetValue(skin.SkinId, out var beItem))
                    {
                        price = beItem.price;
                        currency = string.Equals(beItem.currency_type, "gems", StringComparison.OrdinalIgnoreCase)
                            ? ShopCurrencyType.Gems
                            : ShopCurrencyType.Coins;
                    }
                    else
                    {
                        // Fallback chỉ dùng khi hoàn toàn offline (chưa kết nối Backend)
                        switch (skin.SkinId)
                        {
                            case "reiny_forest":
                                price = 2500;
                                currency = ShopCurrencyType.Coins;
                                break;
                            case "reiny_ice":
                                price = 650;
                                currency = ShopCurrencyType.Gems;
                                break;
                            case "reiny_santa":
                                price = 700;
                                currency = ShopCurrencyType.Gems;
                                break;
                            default:
                                price = 0;
                                currency = ShopCurrencyType.Coins;
                                break;
                        }
                    }

                    var item = ScriptableObject.CreateInstance<ShopItemData>();
                    item.InitializeFromSkin(skin, price, currency);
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
            if (count == 0)
            {
                currentlySelectedSlot = null;
                if (actionButton != null) actionButton.gameObject.SetActive(false);
                if (previewItemNameText != null) previewItemNameText.text = "";
            }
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
                bool isSelected = (currentlySelectedSlot != null && currentlySelectedSlot.ItemData != null)
                    ? string.Equals(currentlySelectedSlot.ItemData.ItemId, itemData.ItemId, StringComparison.OrdinalIgnoreCase)
                    : (i == 0);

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
            AudioManager.Instance?.PlayButtonClick();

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

            // 3. Cập nhật trạng thái Nút Đỏ (ActionButton) vs Nút Xám (InAction_button)
            if (actionButton != null && actionButtonText != null)
            {
                if (isOwned)
                {
                    // ĐÃ SỞ HỮU:
                    // Bên Shop không cho trang bị -> Hiện nút xám InAction_button, khóa tương tác, hiển thị text OWNED
                    if (inActionButton != null) inActionButton.SetActive(true);
                    actionButton.interactable = false;
                    actionButtonText.text = !string.IsNullOrEmpty(ownedButtonText) ? ownedButtonText : "OWNED";
                }
                else
                {
                    // CHƯA SỞ HỮU:
                    // Ẩn nút xám, hiện nút đỏ ActionButton cho phép mua, text chỉ hiển thị số tiền cần để mua
                    if (inActionButton != null) inActionButton.SetActive(false);
                    actionButton.interactable = true;
                    string currency = itemData.CurrencyType == ShopCurrencyType.Coins ? "COINS" : "GEMS";
                    actionButtonText.text = itemData.Price == 0 ? "FREE" : $"{itemData.Price:N0} {currency}";
                }
            }
        }

        private void HandleActionButtonClick()
        {
            if (currentlySelectedSlot == null || currentlySelectedSlot.ItemData == null) return;

            var item = currentlySelectedSlot.ItemData;
            bool isOwned = currentlySelectedSlot.IsOwned;

            // Bên Shop không có tính năng trang bị -> nếu đã sở hữu thì không làm gì
            if (isOwned)
            {
                return;
            }

            // Mua (Purchase)
            AudioManager.Instance?.PlayButtonClick();
            actionButton.interactable = false;
            if (actionButtonText != null) actionButtonText.text = "BUYING...";

            StartCoroutine(ApiClient.PurchaseItem(
                item.ItemId,
                res =>
                {
                    Debug.Log($"[SHOP] Mua thành công món: {item.DisplayName}!");
                    AudioManager.Instance?.PlayShopPurchaseSuccess();
                    NotificationPopupUI.ShowSuccess($"Purchased {item.DisplayName} successfully!");
                    ownedItemIds.Add(item.ItemId);
                    currentlySelectedSlot.UpdateOwnershipState(true);
                    UpdateUserCurrencies();
                    UpdatePreviewDetails(item, true);
                    OnPurchaseRequested?.Invoke(item);

                    // Đồng bộ ngay sang Inventory để khi mở Túi đồ có sẵn vật phẩm mới mua
                    var invController = FindFirstObjectByType<TrollArena.Client.UI.Inventory.InventoryUIController>(FindObjectsInactive.Include);
                    if (invController != null)
                    {
                        invController.AddOwnedItem(item.ItemId);
                    }
                },
                err =>
                {
                    Debug.LogError($"[SHOP] Mua thất bại: {err}");
                    string displayErr = !string.IsNullOrWhiteSpace(err)
                        ? err
                        : "Could not complete the purchase. Check your inventory and balance.";
                    NotificationPopupUI.ShowError(displayErr);
                    actionButton.interactable = true;
                    string currency = item.CurrencyType == ShopCurrencyType.Coins ? "COINS" : "GEMS";
                    if (actionButtonText != null) actionButtonText.text = item.Price == 0 ? "FREE" : $"{item.Price:N0} {currency}";
                }
            ));
        }

        public void CloseShop()
        {
            AudioManager.Instance?.PlayButtonClick();
            gameObject.SetActive(false);
        }
    }
}
