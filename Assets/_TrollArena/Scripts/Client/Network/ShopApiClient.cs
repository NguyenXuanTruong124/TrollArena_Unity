using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TrollArena.Client.Auth;

namespace TrollArena.Client.Network
{
    [Serializable]
    public class PurchaseRequest
    {
        public string itemId;
    }

    [Serializable]
    public class EquipRequest
    {
        public string itemId;
    }

    [Serializable]
    public class PurchaseResponse
    {
        public string message;
        public WalletData wallet;
    }

    [Serializable]
    public class InventoryItemInfo
    {
        public string id;
        public string name;
        public string item_type;
    }

    [Serializable]
    public class UserInventoryRecord
    {
        public string id;
        public string item_id;
        public bool is_equipped;
        public InventoryItemInfo items;
    }

    [Serializable]
    public class InventoryResponseWrapper
    {
        public List<UserInventoryRecord> items = new List<UserInventoryRecord>();
    }

    [Serializable]
    public class ShopErrorResponse
    {
        public string message;
        public int statusCode;
    }

    [Serializable]
    public class ShopBackendItem
    {
        public string id;
        public string name;
        public string item_type;
        public int price;
        public string currency_type;
        public bool is_active;
    }

    [Serializable]
    public class ShopItemsResponseWrapper
    {
        public int total;
        public List<ShopBackendItem> data = new List<ShopBackendItem>();
    }

    /// <summary>
    /// API Client kết nối các chức năng Shop và Inventory với NestJS Backend.
    /// Có tích hợp In-Memory Cache (RAM) để mở Shop và Inventory tức thì 0ms không độ trễ.
    /// </summary>
    public class ShopApiClient : MonoBehaviour
    {
        public static ShopApiClient Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<ShopApiClient>();
                    if (instance == null)
                    {
                        var go = new GameObject("ShopApiClient");
                        instance = go.AddComponent<ShopApiClient>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
            private set => instance = value;
        }
        private static ShopApiClient instance;

        [SerializeField] private string baseUrl = "http://localhost:3000";

        // ==========================================
        // STATIC CACHE TRONG BỘ NHỚ RAM
        // ==========================================
        public static List<ShopBackendItem> CachedShopItems { get; private set; } = new List<ShopBackendItem>();
        public static Dictionary<string, ShopBackendItem> CachedShopItemsMap { get; private set; } = new Dictionary<string, ShopBackendItem>(StringComparer.OrdinalIgnoreCase);
        public static HashSet<string> CachedOwnedItemIds { get; private set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static bool IsShopItemsLoaded { get; private set; } = false;
        public static bool IsInventoryLoaded { get; private set; } = false;
        public static bool IsPreloading { get; private set; } = false;

        public static event Action OnShopDataLoaded;
        public static event Action OnInventoryDataLoaded;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnLoginSuccess += HandleLoginPreload;
                AuthManager.Instance.OnLogout += HandleLogout;
            }
        }

        private void OnDestroy()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnLoginSuccess -= HandleLoginPreload;
                AuthManager.Instance.OnLogout -= HandleLogout;
            }
        }

        private void HandleLoginPreload(UserData user)
        {
            PreloadAll();
        }

        private void HandleLogout()
        {
            CachedOwnedItemIds.Clear();
            IsInventoryLoaded = false;
        }

        /// <summary>
        /// Tải ngầm toàn bộ dữ liệu Shop và Kho đồ vào RAM ngay khi đăng nhập
        /// </summary>
        public void PreloadAll(Action onComplete = null)
        {
            if (IsPreloading) return;
            StartCoroutine(PreloadRoutine(onComplete));
        }

        private IEnumerator PreloadRoutine(Action onComplete)
        {
            IsPreloading = true;
            Debug.Log("[SHOP-CACHE] 🚀 Bắt đầu tải ngầm Shop & Kho đồ vào RAM...");

            // 1. Tải danh mục shop & giá tiền
            yield return FetchShopItems(null, null);

            // 2. Tải kho đồ người chơi (nếu đã đăng nhập)
            if (AuthManager.Instance != null && AuthManager.Instance.IsLoggedIn)
            {
                yield return FetchMyInventory(null, null);
            }

            IsPreloading = false;
            Debug.Log($"[SHOP-CACHE] ✅ Đã nạp sẵn RAM: {CachedShopItems.Count} item shop, {CachedOwnedItemIds.Count} món sở hữu.");
            onComplete?.Invoke();
        }

        private string ExtractErrorMessage(UnityWebRequest request)
        {
            if (request == null) return "Something went wrong. Please try again.";
            string body = request.downloadHandler?.text;
            Debug.LogWarning($"[SHOP-API] HTTP {request.responseCode}: {request.error} | {body}");

            if (request.responseCode == 0 || string.IsNullOrWhiteSpace(body))
            {
                return "Unable to connect to the server. Please check your internet connection and try again.";
            }

            if (request.responseCode == 401 && body.Contains("SESSION_TERMINATED"))
            {
                Auth.AuthManager.Instance?.NotifySessionTerminated();
                return "Your account has been logged in from another device!";
            }

            if (request.responseCode >= 500)
            {
                return "Could not complete the request. Please try again later.";
            }

            try
            {
                var errObj = JsonUtility.FromJson<ShopErrorResponse>(body);
                if (errObj != null && !string.IsNullOrEmpty(errObj.message))
                {
                    return errObj.message;
                }
            }
            catch { }

            return request.responseCode switch
            {
                401 => "Your session has expired. Please log in again.",
                403 => "You do not have permission to perform this action.",
                404 => "Item not found.",
                _ => "Could not complete the request. Please try again."
            };
        }

        private string GetEffectiveBaseUrl()
        {
            if (AuthManager.Instance != null && AuthManager.Instance.ApiClient != null &&
                !string.IsNullOrEmpty(AuthManager.Instance.ApiClient.BaseUrl))
            {
                return AuthManager.Instance.ApiClient.BaseUrl;
            }
            return !string.IsNullOrEmpty(baseUrl) ? baseUrl : "http://localhost:3000";
        }

        private string GetAccessToken()
        {
            return AuthManager.Instance != null ? AuthManager.Instance.AccessToken : "";
        }

        /// <summary>
        /// Lấy toàn bộ danh sách item đã sở hữu của người chơi từ DB
        /// </summary>
        public IEnumerator FetchMyInventory(Action<List<string>> onSuccess, Action<string> onError)
        {
            string token = GetAccessToken();
            if (string.IsNullOrEmpty(token))
            {
                onError?.Invoke("Please log in to continue.");
                yield break;
            }

            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/inventory";

            using var request = UnityWebRequest.Get(url);
            request.SetRequestHeader("Authorization", $"Bearer {token}");
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[SHOP-API] FetchMyInventory failed ({request.responseCode}): {request.error}");
                onError?.Invoke("Unable to load inventory. Please try again.");
                yield break;
            }

            List<string> ownedIds = new List<string>();
            string equippedSkinId = null;

            try
            {
                string rawJson = request.downloadHandler.text;
                // Unity JsonUtility không parse mảng root trực tiếp nên bọc lại
                string wrappedJson = "{\"items\":" + rawJson + "}";
                InventoryResponseWrapper wrapper = JsonUtility.FromJson<InventoryResponseWrapper>(wrappedJson);

                if (wrapper != null && wrapper.items != null)
                {
                    foreach (var record in wrapper.items)
                    {
                        if (record != null)
                        {
                            string itmName = record.items != null ? record.items.name : null;
                            if (!string.IsNullOrEmpty(itmName))
                            {
                                ownedIds.Add(itmName);
                            }
                            if (!string.IsNullOrEmpty(record.item_id))
                            {
                                ownedIds.Add(record.item_id);
                            }

                            // Đọc trạng thái is_equipped từ Database Backend
                            if (record.is_equipped)
                            {
                                if (!string.IsNullOrEmpty(itmName) && (itmName.StartsWith("reiny_") || itmName.ToLower().Contains("skin")))
                                {
                                    if (string.IsNullOrEmpty(equippedSkinId))
                                    {
                                        equippedSkinId = itmName;
                                    }
                                }
                                else if (!string.IsNullOrEmpty(record.item_id) && string.IsNullOrEmpty(equippedSkinId))
                                {
                                    equippedSkinId = record.item_id;
                                }
                            }
                        }
                    }
                }

                if (!string.IsNullOrEmpty(equippedSkinId) && AuthManager.Instance?.CurrentUser != null)
                {
                    AuthManager.Instance.CurrentUser.equippedSkin = equippedSkinId;
                    Debug.Log($"[SHOP-API] 🛡️ Đồng bộ skin đang trang bị từ Database: {equippedSkinId}");
                }

                // Cập nhật Static Cache trong RAM
                CachedOwnedItemIds.Clear();
                CachedOwnedItemIds.Add("reiny_default");
                foreach (var id in ownedIds)
                {
                    CachedOwnedItemIds.Add(id);
                }
                IsInventoryLoaded = true;
                OnInventoryDataLoaded?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SHOP-API] Parse inventory response error: {ex.Message}");
            }

            onSuccess?.Invoke(ownedIds);
        }

        /// <summary>
        /// Lấy toàn bộ danh mục vật phẩm trong Shop từ Backend
        /// </summary>
        public IEnumerator FetchShopItems(Action<List<ShopBackendItem>> onSuccess, Action<string> onError)
        {
            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/items?limit=100";

            using var request = UnityWebRequest.Get(url);
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[SHOP-API] FetchShopItems failed ({request.responseCode}): {request.error}");
                onError?.Invoke("Unable to load shop items. Please try again.");
                yield break;
            }

            try
            {
                string rawJson = request.downloadHandler.text;
                var wrapper = JsonUtility.FromJson<ShopItemsResponseWrapper>(rawJson);
                var itemsList = wrapper != null ? wrapper.data : new List<ShopBackendItem>();

                // Cập nhật Static Cache trong RAM
                CachedShopItems = itemsList ?? new List<ShopBackendItem>();
                CachedShopItemsMap.Clear();
                foreach (var item in CachedShopItems)
                {
                    if (item != null)
                    {
                        if (!string.IsNullOrEmpty(item.name)) CachedShopItemsMap[item.name] = item;
                        if (!string.IsNullOrEmpty(item.id)) CachedShopItemsMap[item.id] = item;
                    }
                }
                IsShopItemsLoaded = true;
                OnShopDataLoaded?.Invoke();

                onSuccess?.Invoke(itemsList);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SHOP-API] Parse shop items error: {ex.Message}");
                onError?.Invoke("Unable to load shop items. Please try again.");
            }
        }

        /// <summary>
        /// Mua vật phẩm trong Shop bằng Coins hoặc Gems
        /// </summary>
        public IEnumerator PurchaseItem(string itemId, Action<PurchaseResponse> onSuccess, Action<string> onError)
        {
            string token = GetAccessToken();
            if (string.IsNullOrEmpty(token))
            {
                onError?.Invoke("Please log in to make a purchase.");
                yield break;
            }

            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/shop/purchase";
            string bodyJson = JsonUtility.ToJson(new PurchaseRequest { itemId = itemId });

            using var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(bodyJson));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {token}");
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            PurchaseResponse res = null;
            try
            {
                res = JsonUtility.FromJson<PurchaseResponse>(request.downloadHandler.text);
                if (res != null && res.wallet != null && AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
                {
                    var activeWallet = AuthManager.Instance.CurrentUser.ActiveWallet;
                    if (activeWallet != null)
                    {
                        activeWallet.coins = res.wallet.coins;
                        activeWallet.gems = res.wallet.gems;
                    }
                }

                // Cập nhật ngay món vừa mua vào Cache trong RAM
                CachedOwnedItemIds.Add(itemId);
                OnInventoryDataLoaded?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SHOP-API] Parse purchase response error: {ex.Message}");
            }

            onSuccess?.Invoke(res);
        }

        /// <summary>
        /// Trang bị vật phẩm (skin/avatar) trong kho đồ
        /// </summary>
        public IEnumerator EquipItem(string itemId, Action onSuccess, Action<string> onError)
        {
            string token = GetAccessToken();
            if (string.IsNullOrEmpty(token))
            {
                onError?.Invoke("Please log in to continue.");
                yield break;
            }

            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/inventory/equip";
            string bodyJson = JsonUtility.ToJson(new EquipRequest { itemId = itemId });

            using var request = new UnityWebRequest(url, "PATCH");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(bodyJson));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {token}");
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(ExtractErrorMessage(request));
                yield break;
            }

            onSuccess?.Invoke();
        }
    }
}
