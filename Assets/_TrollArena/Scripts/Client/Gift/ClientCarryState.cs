using System;
using System.Collections.Generic;
using TrollArena.Shared.Gift;
using UnityEngine;

namespace TrollArena.Client.Gift
{
    public class ClientCarryState : MonoBehaviour
    {
        private PlayerCarrySnapshot snapshot;
        public int Count => snapshot.Count;
        public CarriedGiftSnapshot[] CarriedGiftSnapshots => snapshot.CarriedGiftSnapshots;

        public event Action CarryStateChanged;
        private void OnEnable()
        {
            GiftNetworkBridge.CarrySnapshotReceived += ApplySnapShot;
        }

        private void OnDisable()
        {
            GiftNetworkBridge.CarrySnapshotReceived -= ApplySnapShot;
        }

        public void ApplySnapShot(PlayerCarrySnapshot snapshot)
        {
            this.snapshot = snapshot;
            CarryStateChanged?.Invoke();
        }
    }
}
