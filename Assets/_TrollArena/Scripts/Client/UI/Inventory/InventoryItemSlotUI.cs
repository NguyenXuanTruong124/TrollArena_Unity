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

        [Tooltip("Nút màu vàng để trang bị (Kéo Button_Equip vào đây)")]
        [SerializeField] private Button equipButton;

        private ShopItemData itemData;
        private Action<InventoryItemSlotUI> onSelectedCallback;
        private Action<InventoryItemSlotUI> onEquipCallback;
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

            if (equipButton != null)
            {
                equipButton.onClick.AddListener(HandleEquipClick);
            }
        }

        private void OnDestroy()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleClick);
            }

            if (equipButton != null)
            {
                equipButton.onClick.RemoveListener(HandleEquipClick);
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

            if (equipButton == null)
            {
                var equipObj = (transform.Find("Button_Equip") ?? transform.Find("Button_Equid") ?? transform.Find("EquipButton"))?.gameObject;
                if (equipObj != null)
                {
                    equipButton = equipObj.GetComponent<Button>();
                    if (equipButton == null)
                    {
                        equipButton = equipObj.AddComponent<Button>();
                    }
                }
            }

            // Đưa nút màu vàng lên lớp hiển thị trên cùng để không bị HighLigh_Boder che mất tia click
            if (equipButton != null)
            {
                equipButton.transform.SetAsLastSibling();

                var equipGraphic = equipButton.GetComponent<Graphic>();
                if (equipGraphic != null)
                {
                    equipGraphic.raycastTarget = true;
                }
            }

            // Các khung viền chỉ có chức năng hiển thị trang trí, tắt raycastTarget để không chặn click chuột vào nút vàng
            if (highlightBorder != null)
            {
                var hlGraphic = highlightBorder.GetComponent<Graphic>();
                if (hlGraphic != null) hlGraphic.raycastTarget = false;
            }

            if (normalBorder != null)
            {
                var normalGraphic = normalBorder.GetComponent<Graphic>();
                if (normalGraphic != null) normalGraphic.raycastTarget = false;
            }
        }

        /// <summary>
        /// Khởi tạo dữ liệu khi ô này CHỨA VẬT PHẨM ĐÃ SỞ HỮU
        /// </summary>
        public void SetupItem(
            ShopItemData data,
            bool equipped,
            bool isSelected,
            Action<InventoryItemSlotUI> onSelected,
            Action<InventoryItemSlotUI> onEquip = null)
        {
            AutoFindReferences();

            itemData = data;
            isEquipped = equipped;
            isEmptySlot = false;
            onSelectedCallback = onSelected;
            onEquipCallback = onEquip;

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

            // Cập nhật trạng thái hiển thị của nút màu vàng Button_Equip
            UpdateEquipButtonVisibility();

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
            onEquipCallback = null;

            // Ẩn icon, ẩn viền sáng, ẩn nút trang bị
            if (iconImage != null) iconImage.gameObject.SetActive(false);
            if (highlightBorder != null) highlightBorder.SetActive(false);
            if (equipButton != null) equipButton.gameObject.SetActive(false);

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
            UpdateEquipButtonVisibility();
        }

        /// <summary>
        /// Bật/tắt nút màu vàng:
        /// - Đang mặc (isEquipped == true) -> ẨN
        /// - Chưa mặc (isEquipped == false) -> HIỆN
        /// - Ô trống / ô khóa -> ẨN
        /// </summary>
        private void UpdateEquipButtonVisibility()
        {
            if (equipButton != null)
            {
                bool shouldShow = !isEmptySlot && itemData != null && !isEquipped;
                equipButton.gameObject.SetActive(shouldShow);
                equipButton.interactable = shouldShow;
            }
        }

        /// <summary>
        /// Bật/tắt khung viền highlight khi người chơi click chọn
        /// </summary>
        public void SetSelected(bool isSelected)
        {
            if (highlightBorder != null)
            {
                highlightBorder.SetActive(isSelected && !isEmptySlot);

                // Luôn đảm bảo khung viền sáng không chặn click vào nút màu vàng
                var hlGraphic = highlightBorder.GetComponent<Graphic>();
                if (hlGraphic != null) hlGraphic.raycastTarget = false;
            }

            // Đảm bảo nút Button_Equip luôn nằm phía trước
            if (equipButton != null && equipButton.gameObject.activeSelf)
            {
                equipButton.transform.SetAsLastSibling();
            }
        }

        private void HandleClick()
        {
            if (!isEmptySlot)
            {
                onSelectedCallback?.Invoke(this);
            }
        }

        private void HandleEquipClick()
        {
            if (!isEmptySlot)
            {
                // Khi bấm nút trang bị, đồng thời chọn ô này (cập nhật viền sáng và 3D preview)
                onSelectedCallback?.Invoke(this);

                // Nếu chưa trang bị thì gọi hàm trang bị
                if (!isEquipped)
                {
                    onEquipCallback?.Invoke(this);
                }
            }
        }
    }
}

