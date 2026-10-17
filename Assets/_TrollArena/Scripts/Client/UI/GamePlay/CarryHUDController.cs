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

        private readonly Dictionary<int, ScoringGiftType> previousGifts = new();
        private readonly Dictionary<ScoringGiftType, int> slotByType = new();

        private bool hasReceivedSnapshot;

        private void OnEnable()
        {
            GiftNetworkBridge.CarrySnapshotReceived += OnCarrySnapshotReceived;
            Debug.Log("[CARRY HUD] Subscribed to snapshot event");
        }

        private void OnDisable()
        {
            GiftNetworkBridge.CarrySnapshotReceived -= OnCarrySnapshotReceived;
        }

        private void OnCarrySnapshotReceived(PlayerCarrySnapshot snapshot)
        {
            NetworkManager networkManager = NetworkManager.Singleton;

            if (networkManager == null || !networkManager.IsClient)
                return;
            if (snapshot.ClientId != networkManager.LocalClientId)
                return;
            Dictionary<ScoringGiftType, int> quantities = new();
            Dictionary<int, ScoringGiftType> currentGifts = new();

            for (int i = 0; i < snapshot.Count; i++)
            {
                CarriedGiftSnapshot gift = snapshot.CarriedGiftSnapshots[i];
                currentGifts[gift.GiftId] = gift.GiftType;

                if (!quantities.ContainsKey(gift.GiftType))
                    quantities[gift.GiftType] = 0;

                quantities[gift.GiftType]++;
            }

            Dictionary<ScoringGiftType, int> newSlotByType = new();
            HashSet<int> occupiedSlots = new();

            foreach (var pair in slotByType)
            {
                if (!quantities.ContainsKey(pair.Key))
                    continue;

                newSlotByType[pair.Key] = pair.Value;
                occupiedSlots.Add(pair.Value);
            }

            foreach (var pair in quantities)
            {
                if (newSlotByType.ContainsKey(pair.Key))
                    continue;

                for (int i = 0; i < slots.Length; i++)
                {
                    if (occupiedSlots.Contains(i))
                        continue;

                    newSlotByType[pair.Key] = i;
                    occupiedSlots.Add(i);
                    break;
                }
            }
            if (hasReceivedSnapshot)
            {
                foreach (var pair in currentGifts)
                {
                    if (previousGifts.ContainsKey(pair.Key))
                        continue;

                    ScoringGiftType giftType = pair.Value;

                    if (!newSlotByType.TryGetValue(giftType, out int slotIndex))
                        continue;

                    Sprite sprite = PickupIconDatabase.Instance != null
                        ? PickupIconDatabase.Instance.GetGiftIcon(giftType)
                        : null;

                    RectTransform target = slots[slotIndex].IconTarget;

                    PickupFlyAnimationUI.Instance?.Play(sprite, target);
                    AudioManager.Instance?.PlayGiftPickup();
                }
            }
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].SetData(ScoringGiftType.NONE, 0, null);
            }

            foreach (var pair in quantities)
            {
                if (!newSlotByType.TryGetValue(pair.Key, out int index))
                    continue;

                Sprite sprite = PickupIconDatabase.Instance != null
                    ? PickupIconDatabase.Instance.GetGiftIcon(pair.Key)
                    : null;

                slots[index].SetData(pair.Key, pair.Value, sprite);
            }

            slotByType.Clear();

            foreach (var pair in newSlotByType)
                slotByType[pair.Key] = pair.Value;

            previousGifts.Clear();

            foreach (var pair in currentGifts)
                previousGifts[pair.Key] = pair.Value;

            hasReceivedSnapshot = true;
        }
    }
}