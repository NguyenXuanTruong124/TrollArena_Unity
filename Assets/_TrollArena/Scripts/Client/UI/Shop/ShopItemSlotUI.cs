using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrollArena.Client.UI.Shop.Data;

namespace TrollArena.Client.UI.Shop
{
    /// <summary>
    /// Điều khiển một ô vật phẩm (Card Slot) trong danh sách Shop hoặc Túi đồ.
    /// </summary>
    public class ShopItemSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Ảnh hiển thị icon vật phẩm")]
        [SerializeField] private Image iconImage;

        [Tooltip("Text tên vật phẩm")]
        [SerializeField] private TextMeshProUGUI nameText;

        [Tooltip("Text giá bán")]
        [SerializeField] private TextMeshProUGUI priceText;

        [Tooltip("Icon loại tiền tệ (Coin hoặc Gem)")]
        [SerializeField] private Image currencyIcon;

        [Tooltip("Cụm hiển thị giá tiền (ẩn đi khi đã sở hữu)")]
        [SerializeField] private GameObject priceContainer;

        [Tooltip("Nhãn hiển thị trạng thái ĐÃ SỞ HỮU (OWNED)")]
        [SerializeField] private GameObject ownedBadge;

        [Tooltip("Khung viền highlight khi ô này đang được chọn (Kéo GameObject Highlight vào đây)")]
        [SerializeField] private GameObject selectedHighlight;

        [Tooltip("Nút bấm chọn ô này")]
        [SerializeField] private Button selectButton;

        [Header("Currency Sprites (Tùy chọn)")]
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite gemSprite;

        private ShopItemData itemData;
        private Action<ShopItemSlotUI> onSelectedCallback;
        private bool isOwned;

        public ShopItemData ItemData => itemData;
        public bool IsOwned => isOwned;

        private void Awake()
        {
            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
            }

            if (selectButton != null)
            {
                selectButton.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleClick);
            }
        }

        /// <summary>
        /// Khởi tạo dữ liệu cho ô vật phẩm
        /// </summary>
        public void Setup(
            ShopItemData data,
            bool owned,
            bool isSelected,
            Action<ShopItemSlotUI> onSelected,
            Sprite defaultCoinSprite = null,
            Sprite defaultGemSprite = null)
        {
            itemData = data;
            isOwned = owned;
            onSelectedCallback = onSelected;

            if (coinSprite == null && defaultCoinSprite != null) coinSprite = defaultCoinSprite;
            if (gemSprite == null && defaultGemSprite != null) gemSprite = defaultGemSprite;

            if (itemData != null)
            {
                Sprite displaySprite = itemData.ShopThumbnail;
                if (iconImage != null && displaySprite != null)
                {
                    iconImage.sprite = displaySprite;
                    iconImage.enabled = true;
                }

                if (nameText != null)
                {
                    nameText.text = itemData.DisplayName;
                }

                if (priceText != null)
                {
                    priceText.text = itemData.Price.ToString("N0");
                }

                if (currencyIcon != null)
                {
                    if (itemData.CurrencyType == ShopCurrencyType.Coins && coinSprite != null)
                    {
                        currencyIcon.sprite = coinSprite;
                    }
                    else if (itemData.CurrencyType == ShopCurrencyType.Gems && gemSprite != null)
                    {
                        currencyIcon.sprite = gemSprite;
                    }
                }
            }

            // Hiển thị trạng thái OWNED hoặc Giá tiền
            UpdateOwnershipState(isOwned);
            SetSelected(isSelected);
        }

        /// <summary>
        /// Cập nhật hiển thị đã sở hữu hay chưa
        /// </summary>
        public void UpdateOwnershipState(bool owned)
        {
            isOwned = owned;

            if (ownedBadge != null)
            {
                ownedBadge.SetActive(isOwned);
            }

            if (priceContainer != null)
            {
                priceContainer.SetActive(!isOwned);
            }
        }

        /// <summary>
        /// Bật/tắt khung viền highlight khi được click chọn
        /// </summary>
        public void SetSelected(bool isSelected)
        {
            if (selectedHighlight == null)
            {
                var t = transform.Find("Highlight") ?? transform.Find("HighLigh");
                if (t != null) selectedHighlight = t.gameObject;
            }

            if (selectedHighlight != null)
            {
                selectedHighlight.SetActive(isSelected);
            }
        }

        private void HandleClick()
        {
            onSelectedCallback?.Invoke(this);
        }
    }
}
