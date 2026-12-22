using TrollArena.Client.Player;
using TrollArena.Shared.Item;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class ClientCrosshairController : MonoBehaviour
    {
        [SerializeField] private GameObject crosshair;

        private NetworkPlayerInventory inventory;

        public bool ReconcileReconnectOwner(ClientPlayerSetup player)
        {
            if (!isActiveAndEnabled || crosshair == null || player == null || !player.IsOwner || !player.IsSpawned ||
                LocalPlayerProvider.LocalPlayer != player) return false;
            inventory = player.GetComponent<NetworkPlayerInventory>();
            if (inventory == null || !inventory.IsSpawned) return false;
            Update();
            bool expected = inventory.EquippedSlot.Value != NetworkPlayerInventory.NoSlotEquipped && ShouldShowCrosshair(inventory.GetEquippedItem());
            return crosshair.activeSelf == expected;
        }
        private void Start()
        {
            crosshair.SetActive(false);
        }

        private void Update()
        {
            if (LocalPlayerProvider.LocalPlayer == null)
            {
                crosshair.SetActive(false);
                return;
            }

            if (inventory == null)
            {
                inventory = LocalPlayerProvider.LocalPlayer.GetComponent<NetworkPlayerInventory>();

                if (inventory == null)
                {
                    crosshair.SetActive(false);
                    return;
                }
            }

            bool hasEquippedItem = inventory.EquippedSlot.Value != NetworkPlayerInventory.NoSlotEquipped;
            if (!hasEquippedItem)
            {
                crosshair.SetActive(false);
                return;
            }
            ItemType equippedItem = inventory.GetEquippedItem();
            bool shouldShowCrosshair = ShouldShowCrosshair(equippedItem);

            crosshair.SetActive(shouldShowCrosshair);
        }
        private static bool ShouldShowCrosshair(ItemType itemType)
        {
            return itemType != ItemType.BoxingGlove &&
                   itemType != ItemType.Banana &&
                   itemType != ItemType.Trap &&
                   itemType != ItemType.Thunder;
        }
    }
}