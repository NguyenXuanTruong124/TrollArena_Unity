
using System.Collections.Generic;
using TrollArena.Client.Audio;
using TrollArena.Shared.Gift;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class CarryHUDController : MonoBehaviour
    {
        [Header("6 Carry Slots")]
        [SerializeField] private CarrySlotUI[] slots;

        // Mỗi GiftId tương ứng một slot riêng.
        private readonly Dictionary<int, int> slotByGiftId = new();

        private readonly Dictionary<int, ScoringGiftType>
            previousGifts = new();

        private bool hasReceivedSnapshot;

        private void OnEnable()
        {
            GiftNetworkBridge.CarrySnapshotReceived +=
                OnCarrySnapshotReceived;
        }

        private void OnDisable()
        {
            GiftNetworkBridge.CarrySnapshotReceived -=
                OnCarrySnapshotReceived;
        }

        private void OnCarrySnapshotReceived(
            PlayerCarrySnapshot snapshot)
        {
            NetworkManager manager = NetworkManager.Singleton;

            if (manager == null || !manager.IsClient)
                return;

            if (snapshot.ClientId != manager.LocalClientId)
                return;

            if (slots == null || slots.Length == 0)
                return;

            Dictionary<int, ScoringGiftType> currentGifts =
                new();

            for (int i = 0; i < snapshot.Count; i++)
            {
                CarriedGiftSnapshot gift =
                    snapshot.CarriedGiftSnapshots[i];

                currentGifts[gift.GiftId] = gift.GiftType;
            }

            // Xóa mapping của những Gift đã Deposit/Drop.
            List<int> removedGiftIds = new();

            foreach (var pair in slotByGiftId)
            {
                if (!currentGifts.ContainsKey(pair.Key))
                    removedGiftIds.Add(pair.Key);
            }

            foreach (int giftId in removedGiftIds)
                slotByGiftId.Remove(giftId);

            // Giữ nguyên vị trí các Gift còn lại.
            HashSet<int> occupiedSlots = new(
                slotByGiftId.Values
            );

            foreach (var pair in currentGifts)
            {
                int giftId = pair.Key;

                if (slotByGiftId.ContainsKey(giftId))
                    continue;

                int emptySlot = FindEmptySlot(occupiedSlots);

                if (emptySlot < 0)
                {
                    Debug.LogWarning(
                        "[CARRY HUD] No empty slot for GiftId=" +
                        giftId
                    );
                    continue;
                }

                slotByGiftId[giftId] = emptySlot;
                occupiedSlots.Add(emptySlot);
            }

            // Reset 6 ô trước khi cập nhật.
            foreach (CarrySlotUI slot in slots)
            {
                if (slot != null)
                {
                    slot.SetData(
                        ScoringGiftType.NONE,
                        0,
                        null
                    );
                }
            }

            // Hiển thị mỗi Gift trên một ô.
            foreach (var pair in currentGifts)
            {
                int giftId = pair.Key;
                ScoringGiftType giftType = pair.Value;

                if (!slotByGiftId.TryGetValue(
                        giftId, out int slotIndex))
                    continue;

                if (slots[slotIndex] == null)
                    continue;

                Sprite sprite =
                    PickupIconDatabase.Instance != null
                    ? PickupIconDatabase.Instance.GetGiftIcon(
                        giftType)
                    : null;

                // Quantity = 1 cho mỗi Gift.
                slots[slotIndex].SetData(
                    giftType,
                    1,
                    sprite
                );

                // Animation chỉ chạy khi vừa nhặt Gift mới.
                if (hasReceivedSnapshot &&
                    !previousGifts.ContainsKey(giftId))
                {
                    if (sprite != null)
                    {
                        PickupFlyAnimationUI.Instance?.Play(
                            sprite,
                            slots[slotIndex].IconTarget
                        );
                    }

                    AudioManager.Instance?.PlayGiftPickup();
                }
            }

            previousGifts.Clear();

            foreach (var pair in currentGifts)
                previousGifts[pair.Key] = pair.Value;

            hasReceivedSnapshot = true;
        }

        private int FindEmptySlot(HashSet<int> occupiedSlots)
        {
            int maxSlots = Mathf.Min(slots.Length, 6);

            for (int i = 0; i < maxSlots; i++)
            {
                if (slots[i] == null)
                    continue;

                if (!occupiedSlots.Contains(i))
                    return i;
            }

            return -1;
        }
    }
}
