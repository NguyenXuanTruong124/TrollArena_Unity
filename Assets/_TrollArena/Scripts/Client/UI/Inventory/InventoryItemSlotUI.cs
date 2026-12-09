using System;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.UI.Shop.Data;

namespace TrollArena.Client.UI.Inventory
{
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

            if (equipButton != null)
            {
                equipButton.transform.SetAsLastSibling();

                var equipGraphic = equipButton.GetComponent<Graphic>();
                if (equipGraphic != null)
                {
                    equipGraphic.raycastTarget = true;
                }
            }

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

            if (selectButton != null)
            {
                selectButton.interactable = true;
            }

            UpdateVisuals();
        }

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

            if (blockBorder != null) blockBorder.SetActive(isBlocked);
            if (normalBorder != null) normalBorder.SetActive(!isBlocked);

            if (selectButton != null)
            {
                selectButton.interactable = false;
            }
        }

        public void SetEquipped(bool equipped)
        {
            isEquipped = equipped;
            UpdateVisuals();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            UpdateVisuals();
        }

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

            if (normalBorder != null) normalBorder.SetActive(true);
            if (blockBorder != null) blockBorder.SetActive(false);

            if (equippedBorder != null)
            {
                equippedBorder.SetActive(isEquipped);
            }

            if (highlightBorder != null)
            {
                highlightBorder.SetActive(isSelected);
            }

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
                onSelectedCallback?.Invoke(this);

                if (!isEquipped)
                {
                    onEquipCallback?.Invoke(this);
                }
            }
        }
    }
}
