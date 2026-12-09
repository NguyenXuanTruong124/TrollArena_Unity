using TrollArena.Shared.Gift;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class CarryHUDAnimationTarget : MonoBehaviour
    {
        [SerializeField] private CarrySlotUI[] slots;

        public RectTransform FindTarget(ScoringGiftType giftType)
        {
            foreach (CarrySlotUI slot in slots)
            {
                if (slot == null || slot.IsEmpty)
                    continue;

                if (slot.GiftType == giftType)
                    return slot.IconTarget;
            }

            foreach (CarrySlotUI slot in slots)
            {
                if (slot != null && slot.IsEmpty)
                    return slot.IconTarget;
            }

            return null;
        }

        public RectTransform GetTargetByIndex(int index)
        {
            if (slots == null || index < 0 || index >= slots.Length)
                return null;

            return slots[index] != null
                ? slots[index].IconTarget
                : null;
        }
    }
}