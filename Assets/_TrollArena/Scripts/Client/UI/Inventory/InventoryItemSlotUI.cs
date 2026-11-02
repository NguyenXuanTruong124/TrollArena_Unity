using System;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.UI.Shop.Data;

namespace TrollArena.Client.UI.Inventory
{
    /// <summary>
    /// Điều khiển một ô vật phẩm (ItemSlot) trong Túi đồ (Inventory).
    /// </summary>
    public class InventoryItemSlotUI : MonoBehaviour
    {
        [Header("UI References (Kéo thả từ ItemSlots)")]
        [Tooltip("Khung viền thường của ô vật phẩm (Kéo Boder vào đây)")]
        [SerializeField] private GameObject normalBorder;

        [Tooltip("Khung viền highlight khi ô này được chọn (Kéo HighLigh_Boder vào đây)")]
        [SerializeField] private GameObject highlightBorder;

        [Tooltip("Ảnh hiển thị icon vật phẩm (Kéo Icon vào đây)")]
        [SerializeField] private Image iconImage;

        [Tooltip("Khung viền khóa hoặc ô trống (Kéo Boder_Block vào đây)")]
        [SerializeField] private GameObject blockBorder;

        [Tooltip("Nút bấm chọn ô này (nếu để trống tự lấy Button trên chính GameObject)")]
        [SerializeField] private Button selectButton;

        private ShopItemData itemData;
        private Action<InventoryItemSlotUI> onSelectedCallback;
        private bool isEquipped;
        private bool isEmptySlot;

        public ShopItemData ItemData => itemData;
        public bool IsEquipped => isEquipped;
        public bool IsEmptySlot => isEmptySlot;

        private void Awake()
        {
            AutoFindReferences();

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
        /// Tự động tìm kiếm các GameObject con theo đúng tên nếu chưa kéo vào Inspector
        /// </summary>
        private void AutoFindReferences()
        {
            if (normalBorder == null)
            {
                normalBorder = (transform.Find("Boder") ?? transform.Find("Border"))?.gameObject;
            }

            if (highlightBorder == null)
            {
                highlightBorder = (transform.Find("HighLigh_Boder") ?? transform.Find("Highlight_Border") ?? transform.Find("HighLigh"))?.gameObject;
            }

            if (iconImage == null)
            {
                var iconObj = transform.Find("Icon");
                if (iconObj != null) iconImage = iconObj.GetComponent<Image>();
            }

            if (blockBorder == null)
            {
                blockBorder = (transform.Find("Boder_Block") ?? transform.Find("Border_Block") ?? transform.Find("Block"))?.gameObject;
            }

            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
            }
        }

        /// <summary>
        /// Khởi tạo dữ liệu khi ô này CHỨA VẬT PHẨM ĐÃ SỞ HỮU
        /// </summary>
        public void SetupItem(
            ShopItemData data,
            bool equipped,
            bool isSelected,
            Action<InventoryItemSlotUI> onSelected)
        {
            AutoFindReferences();

            itemData = data;
            isEquipped = equipped;
            isEmptySlot = false;
            onSelectedCallback = onSelected;

            // Bật viền thường, tắt viền block
            if (normalBorder != null) normalBorder.SetActive(true);
            if (blockBorder != null) blockBorder.SetActive(false);

            // Cập nhật Icon
            if (iconImage != null)
            {
                if (itemData != null && itemData.Thumbnail != null)
                {
                    iconImage.sprite = itemData.Thumbnail;
                    iconImage.gameObject.SetActive(true);
                    iconImage.enabled = true;
                }
                else
                {
                    iconImage.gameObject.SetActive(false);
                }
            }

            // Nút bấm chọn có thể click
            if (selectButton != null)
            {
                selectButton.interactable = true;
            }

            // Đặt trạng thái highlight
            SetSelected(isSelected);
        }

        /// <summary>
        /// Khởi tạo khi ô này là Ô TRỐNG hoặc Ô KHÓA (không có đồ)
        /// </summary>
        public void SetupEmpty(bool isBlocked = true)
        {
            AutoFindReferences();

            itemData = null;
            isEquipped = false;
            isEmptySlot = true;
            onSelectedCallback = null;

            // Ẩn icon, ẩn viền sáng
            if (iconImage != null) iconImage.gameObject.SetActive(false);
            if (highlightBorder != null) highlightBorder.SetActive(false);

            // Bật viền block nếu là ô khóa
            if (blockBorder != null) blockBorder.SetActive(isBlocked);
            if (normalBorder != null) normalBorder.SetActive(!isBlocked);

            // Không cho bấm
            if (selectButton != null)
            {
                selectButton.interactable = false;
            }
        }

        /// <summary>
        /// Cập nhật trạng thái đang mặc hay không
        /// </summary>
        public void SetEquipped(bool equipped)
        {
            isEquipped = equipped;
        }

        /// <summary>
        /// Bật/tắt khung viền highlight khi người chơi click chọn
        /// </summary>
        public void SetSelected(bool isSelected)
        {
            if (highlightBorder != null)
            {
                highlightBorder.SetActive(isSelected && !isEmptySlot);
            }
        }

        private void HandleClick()
        {
            if (!isEmptySlot)
            {
                onSelectedCallback?.Invoke(this);
            }
        }
    }
}

