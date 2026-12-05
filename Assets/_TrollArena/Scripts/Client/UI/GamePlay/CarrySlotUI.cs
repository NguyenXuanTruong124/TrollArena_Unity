
using TMPro;
using TrollArena.Shared.Gift;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class CarrySlotUI : MonoBehaviour
    {
        [SerializeField] private Image giftIcon;
        [SerializeField] private TMP_Text quantityText;

        public RectTransform IconTarget =>
            giftIcon != null ? giftIcon.rectTransform : null;

        public ScoringGiftType GiftType { get; private set; }
            = ScoringGiftType.NONE;

        public int Quantity { get; private set; }

        public bool IsEmpty => Quantity == 0;

        private void Awake()
        {
            SetData(ScoringGiftType.NONE, 0, null);
        }

        public void SetData(
            ScoringGiftType giftType,
            int quantity,
            Sprite sprite)
        {
            bool hasGift =
                quantity > 0 &&
                giftType != ScoringGiftType.NONE;

            GiftType = hasGift
                ? giftType
                : ScoringGiftType.NONE;

            // Mỗi slot chỉ chứa một Gift.
            Quantity = hasGift ? 1 : 0;

            if (giftIcon != null)
            {
                giftIcon.sprite = hasGift ? sprite : null;
                giftIcon.enabled = hasGift && sprite != null;
                giftIcon.preserveAspect = true;
            }

            // Không hiển thị x1.
            if (quantityText != null)
            {
                quantityText.text = "";
                quantityText.gameObject.SetActive(false);
            }
        }
    }
}
