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
    /// </summary>
    public class ShopApiClient : MonoBehaviour
    {
        public static ShopApiClient Instance { get; private set; }

        [SerializeField] private string baseUrl = "http://localhost:3000";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private string ExtractErrorMessage(UnityWebRequest request)
        {
            if (request == null) return "Lỗi không xác định.";
            string body = request.downloadHandler?.text;
            if (string.IsNullOrWhiteSpace(body))
            {
                return $"Lỗi kết nối máy chủ (Mã: {request.responseCode})";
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

            return body;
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
                onError?.Invoke("Chưa đăng nhập tài khoản.");
                yield break;
            }

            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/inventory";

            using var request = UnityWebRequest.Get(url);
            request.SetRequestHeader("Authorization", $"Bearer {token}");
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke($"Lỗi tải kho đồ ({request.responseCode}): {request.error}");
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
                onError?.Invoke($"Lỗi tải danh mục shop ({request.responseCode}): {request.error}");
                yield break;
            }

            try
            {
                string rawJson = request.downloadHandler.text;
                var wrapper = JsonUtility.FromJson<ShopItemsResponseWrapper>(rawJson);
                onSuccess?.Invoke(wrapper != null ? wrapper.data : new List<ShopBackendItem>());
            }
            catch (Exception ex)
            {
                onError?.Invoke($"Parse shop items error: {ex.Message}");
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
                onError?.Invoke("Vui lòng đăng nhập để mua hàng.");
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
                onError?.Invoke("Chưa đăng nhập tài khoản.");
                yield break;
            }

            string url = $"{GetEffectiveBaseUrl().TrimEnd('/')}/api/inventory/equip";
            string bodyJson = JsonUtility.ToJson(new EquipRequest { itemId = itemId });

            using var request = new UnityWebRequest(url, "PATCH");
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

            if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
            {
                AuthManager.Instance.CurrentUser.equippedSkin = itemId;
                AuthManager.Instance.CurrentUser.avatar = itemId;
            }

            onSuccess?.Invoke();
        }
    }
}

