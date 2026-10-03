using TrollArena.Shared.Item;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Item
{
    [RequireComponent(typeof(NetworkPlayerInventory))]
    public class ClientEquippedItemVisual : NetworkBehaviour
    {
        [Header("Item Visuals")]
        [SerializeField] private GameObject bombVisual;
        [SerializeField] private GameObject iceGunVisual;
        [SerializeField] private GameObject trapVisual;

        private NetworkPlayerInventory inventory;

        private void Awake()
        {
            inventory = GetComponent<NetworkPlayerInventory>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (inventory == null)
            {
                Debug.LogError(
                    "[ITEM VISUAL] NetworkPlayerInventory not found."
                );
                return;
            }

            inventory.EquippedSlot.OnValueChanged +=
                HandleEquippedSlotChanged;

            inventory.SlotQItem.OnValueChanged +=
                HandleItemChanged;

            inventory.SlotEItem.OnValueChanged +=
                HandleItemChanged;

            RefreshVisual();

            Debug.Log(
                $"[ITEM VISUAL] Initialized. " +
                $"Player={OwnerClientId}"
            );
        }

        private void HandleEquippedSlotChanged(
            int previous,
            int current)
        {
            Debug.Log(
                $"[ITEM VISUAL] EquippedSlot " +
                $"{previous} -> {current}"
            );

            RefreshVisual();
        }

        private void HandleItemChanged(
            ItemType previous,
            ItemType current)
        {
            Debug.Log(
                $"[ITEM VISUAL] Item changed " +
                $"{previous} -> {current}"
            );

            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (inventory == null)
                return;

            ItemType equipped =
                inventory.GetEquippedItem();

            Debug.Log(
                $"[ITEM VISUAL] Refresh. " +
                $"Slot={inventory.EquippedSlot.Value}, " +
                $"Q={inventory.SlotQItem.Value}, " +
                $"E={inventory.SlotEItem.Value}, " +
                $"Equipped={equipped}"
            );

            SetVisualActive(
                bombVisual,
                equipped == ItemType.Bomb
            );

            SetVisualActive(
                iceGunVisual,
                equipped == ItemType.IceGun
            );

            SetVisualActive(
                trapVisual,
                equipped == ItemType.Trap
            );
        }

        private void SetVisualActive(
            GameObject visual,
            bool active)
        {
            if (visual != null)
            {
                visual.SetActive(active);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (inventory != null)
            {
                inventory.EquippedSlot.OnValueChanged -=
                    HandleEquippedSlotChanged;

                inventory.SlotQItem.OnValueChanged -=
                    HandleItemChanged;

                inventory.SlotEItem.OnValueChanged -=
                    HandleItemChanged;
            }

            base.OnNetworkDespawn();
        }
    }
}