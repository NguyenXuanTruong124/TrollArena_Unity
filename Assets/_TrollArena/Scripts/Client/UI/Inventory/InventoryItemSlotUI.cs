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

        [Tooltip("Khung viền highlight khi ô này được chọn để xem (Kéo HighLigh_Boder vào đây)")]
        [SerializeField] private GameObject highlightBorder;

        [Tooltip("Khung viền thể hiện vật phẩm đang được trang bị (Kéo HighLigh_Equiped vào đây)")]
        [SerializeField] private GameObject equippedBorder;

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
        private bool isSelected;
        private bool isEmptySlot;

        public ShopItemData ItemData => itemData;
        public bool IsEquipped => isEquipped;
        public bool IsSelected => isSelected;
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

            if (equippedBorder == null)
            {
                equippedBorder = (transform.Find("HighLigh_Equiped") ??
                                  transform.Find("Highlight_Equipped") ??
                                  transform.Find("HighLigh_Equip") ??
                                  transform.Find("Highlight_Equip") ??
                                  transform.Find("Equipped_Border") ??
                                  transform.Find("Equip_Border") ??
                                  transform.Find("Equipped"))?.gameObject;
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

            // Các khung viền chỉ có chức năng hiển thị trang trí, tắt raycastTarget để click luôn xuyên qua đến nút chọn/trang bị
            if (highlightBorder != null)
            {
                var hlGraphic = highlightBorder.GetComponent<Graphic>();
                if (hlGraphic != null) hlGraphic.raycastTarget = false;
            }

            if (equippedBorder != null)
            {
                var eqGraphic = equippedBorder.GetComponent<Graphic>();
                if (eqGraphic != null) eqGraphic.raycastTarget = false;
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
            this.isSelected = isSelected;
            isEmptySlot = false;
            onSelectedCallback = onSelected;
            onEquipCallback = onEquip;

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

            // Cập nhật toàn bộ visual (Boder, HighLigh_Equiped, HighLigh_Boder, Button_Equip)
            UpdateVisuals();
        }

        /// <summary>
        /// Khởi tạo khi ô này là Ô TRỐNG hoặc Ô KHÓA (không có đồ)
        /// </summary>
        public void SetupEmpty(bool isBlocked = true)
        {
            AutoFindReferences();

            itemData = null;
            isEquipped = false;
            isSelected = false;
            isEmptySlot = true;
            onSelectedCallback = null;
            onEquipCallback = null;

            UpdateVisuals();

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
            UpdateVisuals();
        }

        /// <summary>
        /// Bật/tắt khung viền highlight khi người chơi click chọn
        /// </summary>
        public void SetSelected(bool selected)
        {
            isSelected = selected;
            UpdateVisuals();
        }

        /// <summary>
        /// Đồng bộ hiển thị các lớp UI trên ô vật phẩm:
        /// 1. HighLigh_Equiped: Bật khi vật phẩm ĐANG ĐƯỢC TRANG BỊ (isEquipped == true)
        /// 2. HighLigh_Boder: Bật khi người chơi CLICK CHỌN ô này để xem (isSelected == true)
        /// 3. Button_Equip: Hiện CÙNG LÚC với HighLigh_Boder khi ô này được CHỌN và CHƯA được trang bị
        /// 4. Các ô không được chọn: Chỉ hiển thị Icon và Boder (kèm HighLigh_Equiped nếu đang mặc)
        /// </summary>
        private void UpdateVisuals()
        {
            if (isEmptySlot)
            {
                if (iconImage != null) iconImage.gameObject.SetActive(false);
                if (highlightBorder != null) highlightBorder.SetActive(false);
                if (equippedBorder != null) equippedBorder.SetActive(false);
                if (equipButton != null) equipButton.gameObject.SetActive(false);
                return;
            }

            // Bật viền thường, tắt viền block
            if (normalBorder != null) normalBorder.SetActive(true);
            if (blockBorder != null) blockBorder.SetActive(false);

            // 1. Khung đang trang bị (HighLigh_Equiped)
            if (equippedBorder != null)
            {
                equippedBorder.SetActive(isEquipped);
            }

            // 2. Khung viền khi được chọn xem (HighLigh_Boder)
            if (highlightBorder != null)
            {
                highlightBorder.SetActive(isSelected);
            }

            // 3. Nút bấm Trang bị (Button_Equip):
            // Chỉ hiện CÙNG LÚC khi ô được CHỌN (isSelected) VÀ CHƯA TRANG BỊ (!isEquipped)
            if (equipButton != null)
            {
                bool shouldShowEquip = isSelected && !isEquipped && itemData != null;
                equipButton.gameObject.SetActive(shouldShowEquip);
                equipButton.interactable = shouldShowEquip;

                if (shouldShowEquip)
                {
                    equipButton.transform.SetAsLastSibling();
                }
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
