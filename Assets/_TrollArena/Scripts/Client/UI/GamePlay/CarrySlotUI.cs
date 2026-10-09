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

        public RectTransform IconTarget => giftIcon.rectTransform;

        public ScoringGiftType GiftType { get; private set; }
            = ScoringGiftType.NONE;

        public int Quantity { get; private set; }

        public bool IsEmpty => Quantity == 0;

        public void SetData(
            ScoringGiftType giftType,
            int quantity,
            Sprite sprite)
        {
            GiftType = quantity > 0
                ? giftType
                : ScoringGiftType.NONE;

            Quantity = Mathf.Max(0, quantity);

            bool hasGift = Quantity > 0;

            giftIcon.sprite = hasGift ? sprite : null;
            giftIcon.enabled = hasGift && sprite != null;

            quantityText.text = hasGift
                ? $"x{Quantity}"
                : "";
        }
    }
}