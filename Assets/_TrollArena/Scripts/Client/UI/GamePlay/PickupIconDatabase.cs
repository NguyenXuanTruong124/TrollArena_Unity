using System;
using System.Collections.Generic;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Item;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class PickupIconDatabase : MonoBehaviour
    {
        public static PickupIconDatabase Instance { get; private set; }

        [Serializable]
        public struct GiftIconEntry
        {
            public ScoringGiftType giftType;
            public Sprite sprite;
        }

        [Header("Gift Icons")]
        [SerializeField]
        private List<GiftIconEntry> giftIcons = new();
        [Serializable]
        public struct ItemIconEntry
        {
            public ItemType itemType;
            public Sprite sprite;
        }

        [Header("Item Icons")]
        [SerializeField]
        private List<ItemIconEntry> itemIcons = new();

        private Dictionary<ScoringGiftType, Sprite> giftIconLookup;

        private void Awake()
        {
            Instance = this;

            giftIconLookup = new Dictionary<ScoringGiftType, Sprite>();

            foreach (GiftIconEntry entry in giftIcons)
            {
                giftIconLookup[entry.giftType] = entry.sprite;
            }
        }

        public Sprite GetGiftIcon(ScoringGiftType giftType)
        {
            return giftIconLookup.TryGetValue(giftType, out Sprite sprite)
                ? sprite
                : null;
        }

        public Sprite GetItemIcon(ItemType itemType)
        {
            foreach (ItemIconEntry entry in itemIcons)
            {
                if (entry.itemType == itemType)
                    return entry.sprite;
            }

            return null;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}