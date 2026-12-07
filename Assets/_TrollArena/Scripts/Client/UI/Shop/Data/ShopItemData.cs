using System;
using System.Collections.Generic;
using UnityEngine;
using TrollArena.Cosmetics.ReinyV1;

namespace TrollArena.Client.UI.Shop.Data
{
    public enum ShopItemCategory
    {
        Character,
        Accessory,
        Emote,
        Featured
    }

    public enum ShopCurrencyType
    {
        Coins,
        Gems
    }

    /// <summary>
    /// Định nghĩa dữ liệu một món hàng trong Shop hoặc Túi đồ.
    /// Có thể tạo nhanh bằng chuột phải: Create > Troll Arena > Shop > Shop Item Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NewShopItem", menuName = "Troll Arena/Shop/Shop Item Data", order = 1)]
    public class ShopItemData : ScriptableObject
    {
        [Header("Basic Information")]
        [Tooltip("Mã định danh duy nhất (khớp với Database BE và SkinCatalog)")]
        [SerializeField] private string itemId = "reiny_default";

        [Tooltip("Tên hiển thị lên UI")]
        [SerializeField] private string displayName = "Reiny";

        [Tooltip("Phân loại vật phẩm")]
        [SerializeField] private ShopItemCategory category = ShopItemCategory.Character;

        [Tooltip("Ảnh đại diện icon hiển thị trong Túi đồ (Inventory)")]
        [SerializeField] private Sprite thumbnail;

        [Tooltip("Ảnh đại diện icon hiển thị riêng trong Shop (nếu để trống sẽ tự lấy Thumbnail)")]
        [SerializeField] private Sprite shopThumbnail;

        [Header("Pricing")]
        [Tooltip("Loại tiền thanh toán")]
        [SerializeField] private ShopCurrencyType currencyType = ShopCurrencyType.Coins;

        [Tooltip("Giá bán (0 nếu miễn phí/mặc định)")]
        [SerializeField] private int price = 1000;

        [Tooltip("Nếu tích chọn, người chơi mặc định đã sở hữu")]
        [SerializeField] private bool isDefaultOwned = false;

        [Header("3D Visual & Assets")]
        [Tooltip("File Skin Definition tương ứng (nếu là skin của Reiny)")]
        [SerializeField] private ReinySkinDefinition skinDefinition;

        [Tooltip("Material của skin (nếu không dùng ReinySkinDefinition)")]
        [SerializeField] private Material material;

        [Tooltip("Prefab hiển thị preview (dành cho Accessory hoặc pet)")]
        [SerializeField] private GameObject previewPrefab;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public ShopItemCategory Category => category;
        public Sprite Thumbnail => thumbnail != null ? thumbnail : (skinDefinition != null ? skinDefinition.Thumbnail : null);
        public Sprite ShopThumbnail => shopThumbnail != null ? shopThumbnail : (skinDefinition != null && skinDefinition.ShopThumbnail != null ? skinDefinition.ShopThumbnail : Thumbnail);
        public ShopCurrencyType CurrencyType => currencyType;
        public int Price => price;
        public bool IsDefaultOwned => isDefaultOwned;
        public ReinySkinDefinition SkinDefinition => skinDefinition;
        public Material Material => material != null ? material : (skinDefinition != null ? skinDefinition.Material : null);
        public GameObject PreviewPrefab => previewPrefab;

        public void InitializeFromSkin(ReinySkinDefinition skin, int itemPrice = 700, ShopCurrencyType currency = ShopCurrencyType.Gems)
        {
            if (skin == null) return;
            itemId = skin.SkinId;
            displayName = skin.DisplayName;
            thumbnail = skin.Thumbnail;
            shopThumbnail = skin.ShopThumbnail;
            skinDefinition = skin;
            price = itemPrice;
            currencyType = currency;
            category = ShopItemCategory.Character;
            isDefaultOwned = string.Equals(skin.SkinId, "reiny_default", StringComparison.OrdinalIgnoreCase);
        }

        public void InitializeDefaultSkin(Sprite defaultThumb = null)
        {
            itemId = "reiny_default";
            displayName = "Reiny";
            thumbnail = defaultThumb;
            skinDefinition = null;
            material = null;
            price = 0;
            currencyType = ShopCurrencyType.Coins;
            category = ShopItemCategory.Character;
            isDefaultOwned = true;
        }

        public void UpdatePriceAndCurrency(int newPrice, ShopCurrencyType newCurrency)
        {
            price = newPrice;
            currencyType = newCurrency;
        }
    }
}
