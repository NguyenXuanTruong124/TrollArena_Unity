using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrollArena.Client.UI.Shop.Data
{
    /// <summary>
    /// Danh mục tổng hợp chứa tất cả các vật phẩm trong Shop/Túi đồ.
    /// Tạo bằng: Create > Troll Arena > Shop Catalog.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopCatalog", menuName = "Troll Arena/Shop/Shop Catalog", order = 2)]
    public class ShopCatalog : ScriptableObject
    {
        [SerializeField] private List<ShopItemData> allItems = new List<ShopItemData>();

        public IReadOnlyList<ShopItemData> AllItems => allItems;

        public List<ShopItemData> GetItemsByCategory(ShopItemCategory category)
        {
            List<ShopItemData> filtered = new List<ShopItemData>();
            foreach (var item in allItems)
            {
                if (item != null && item.Category == category)
                {
                    filtered.Add(item);
                }
            }
            return filtered;
        }

        public ShopItemData FindById(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;

            foreach (var item in allItems)
            {
                if (item != null && string.Equals(item.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }
            return null;
        }

#if UNITY_EDITOR
        public void SetItems(List<ShopItemData> items)
        {
            allItems = items;
        }
#endif
    }
}

