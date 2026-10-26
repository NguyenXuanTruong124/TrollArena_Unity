using System;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Profile;

namespace TrollArena.Client.UI.Profile
{
    public class AvatarSlotUI : MonoBehaviour
    {
        [Tooltip("Ảnh hiển thị avatar trong ô chọn")]
        [SerializeField] private Image iconImage;

        [Tooltip("Viền hoặc hiệu ứng hiển thị khi ô này được chọn")]
        [SerializeField] private GameObject selectedHighlight;

        [Tooltip("Nút bấm chọn ô này")]
        [SerializeField] private Button selectButton;

        private AvatarItem currentItem;
        private Action<AvatarItem> onSelectedCallback;

        public string AvatarId => currentItem != null ? currentItem.avatarId : "";

        private void Awake()
        {
            if (iconImage == null)
            {
                Transform foundIcon = transform.Find("Icon");
                if (foundIcon == null) foundIcon = transform.Find("Avatar");
                if (foundIcon != null) iconImage = foundIcon.GetComponent<Image>();
                else iconImage = GetComponent<Image>();
            }

            if (selectedHighlight == null)
            {
                Transform foundHL = transform.Find("Highlight");
                if (foundHL == null) foundHL = transform.Find("Selected");
                if (foundHL == null) foundHL = transform.Find("Border_Selected");
                if (foundHL != null) selectedHighlight = foundHL.gameObject;
            }

            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
                if (selectButton == null)
                {
                    selectButton = gameObject.AddComponent<Button>();
                }
            }
        }

        private void Reset()
        {
            if (iconImage == null) iconImage = GetComponentInChildren<Image>();
            if (selectButton == null) selectButton = GetComponent<Button>();
        }

        public void Setup(AvatarItem item, bool isSelected, Action<AvatarItem> onSelected)
        {
            currentItem = item;
            onSelectedCallback = onSelected;

            if (iconImage != null && item != null)
            {
                iconImage.sprite = item.GetSprite(AvatarType.Square);
            }

            SetSelected(isSelected);

            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
                if (selectButton == null) selectButton = gameObject.AddComponent<Button>();
            }

            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleClicked);
                selectButton.onClick.AddListener(HandleClicked);
            }
        }

        public void SetSelected(bool selected)
        {
            if (selectedHighlight != null)
            {
                selectedHighlight.SetActive(selected);
            }
        }

        private void HandleClicked()
        {
            if (currentItem != null)
            {
                onSelectedCallback?.Invoke(currentItem);
            }
        }
    }
}
