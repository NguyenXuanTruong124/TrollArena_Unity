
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

        //private readonly Dictionary<int, int> slotByGiftId = new();

        private readonly Dictionary<int, ScoringGiftType> previousGifts = new();

        private bool hasReceivedSnapshot;
        private bool silentReplay;
        private string replayOperation;
        private ulong replayRevision;
        public PlayerCarrySnapshot SelectReconnectSnapshot(PlayerCarrySnapshot baseline, ulong baselineRevision) => GiftNetworkBridge.TryGetCarryAfter(baseline.ClientId, baselineRevision, out PlayerCarrySnapshot current) ? current : baseline;
        public bool ReconnectReady { get; private set; }
        public bool ApplyReconnectSnapshot(TrollArena.Shared.Room.ReconnectResult result, PlayerCarrySnapshot snapshot)
        {
            string key = result.MatchSessionId + ":" + result.RequestId + ":" + result.ConnectionGeneration;
            if (replayOperation == key && result.SynchronizationRevision < replayRevision) return false;
            if (replayOperation == key && result.SynchronizationRevision == replayRevision) return ReconnectReady;
            ReconnectReady = false;
            snapshot = SelectReconnectSnapshot(snapshot, result.SynchronizationRevision);
            if (slots == null || slots.Length < Mathf.Min(snapshot.Count, 6)) return false;
            foreach (var slot in slots) if (slot == null) return false;
            silentReplay = true;
            try { OnCarrySnapshotReceived(snapshot); }
            finally { silentReplay = false; }
            replayOperation = key; replayRevision = result.SynchronizationRevision;
            return ReconnectReady = hasReceivedSnapshot && previousGifts.Count == snapshot.Count;
        }

        private void OnEnable()
        {
            GiftNetworkBridge.CarrySnapshotReceived += OnCarrySnapshotReceived;
        }

        private void OnDisable()
        {
            GiftNetworkBridge.CarrySnapshotReceived -= OnCarrySnapshotReceived;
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

            Dictionary<int, ScoringGiftType> currentGifts = new();

            for (int i = 0; i < snapshot.Count; i++)
            {
                CarriedGiftSnapshot gift = snapshot.CarriedGiftSnapshots[i];

                currentGifts[gift.GiftId] = gift.GiftType;
            }

            // Xóa mapping của những Gift đã Deposit/Drop.
            //List<int> removedGiftIds = new();

            //foreach (var pair in slotByGiftId)
            //{
            //    if (!currentGifts.ContainsKey(pair.Key))
            //        removedGiftIds.Add(pair.Key);
            //}

            //foreach (int giftId in removedGiftIds)
            //    slotByGiftId.Remove(giftId);

            //// Giữ nguyên vị trí các Gift còn lại.
            //HashSet<int> occupiedSlots = new(
            //    slotByGiftId.Values
            //);

            //foreach (var pair in currentGifts)
            //{
            //    int giftId = pair.Key;

            //    if (slotByGiftId.ContainsKey(giftId))
            //        continue;

            //    int emptySlot = FindEmptySlot(occupiedSlots);

            //    if (emptySlot < 0)
            //    {
            //        Debug.LogWarning(
            //            "[CARRY HUD] No empty slot for GiftId=" +
            //            giftId
            //        );
            //        continue;
            //    }

            //    slotByGiftId[giftId] = emptySlot;
            //    occupiedSlots.Add(emptySlot);
            //}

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
            //foreach (var pair in currentGifts)
            //{
            //    int giftId = pair.Key;
            //    ScoringGiftType giftType = pair.Value;

            //    if (!slotByGiftId.TryGetValue(
            //            giftId, out int slotIndex))
            //        continue;
            int giftCount = Mathf.Min(snapshot.Count, Mathf.Min(slots.Length, 6));

            for (int slotIndex = 0; slotIndex < giftCount; slotIndex++)
            {
                CarriedGiftSnapshot gift =
                    snapshot.CarriedGiftSnapshots[slotIndex];

                int giftId = gift.GiftId;
                ScoringGiftType giftType = gift.GiftType;

                if (slots[slotIndex] == null)
                    continue;

                Sprite sprite = PickupIconDatabase.Instance != null ? PickupIconDatabase.Instance.GetGiftIcon(giftType) : null;

                slots[slotIndex].SetData(giftType, 1, sprite);
                if (hasReceivedSnapshot && !silentReplay && !(TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false) && !previousGifts.ContainsKey(giftId))
                {
                    if (sprite != null)
                    {
                        PickupFlyAnimationUI.Instance?.Play(sprite, slots[slotIndex].IconTarget);
                    }

                    AudioManager.Instance?.PlayGiftPickup();
                }
            }

            previousGifts.Clear();

            foreach (var pair in currentGifts)
                previousGifts[pair.Key] = pair.Value;

            hasReceivedSnapshot = true;
        }

        //private int FindEmptySlot(HashSet<int> occupiedSlots)
        //{
        //    int maxSlots = Mathf.Min(slots.Length, 6);

        //    for (int i = 0; i < maxSlots; i++)
        //    {
        //        if (slots[i] == null)
        //            continue;

        //        if (!occupiedSlots.Contains(i))
        //            return i;
        //    }

        //    return -1;
        //}
    }
}
