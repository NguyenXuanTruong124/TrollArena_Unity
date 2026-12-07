using TrollArena.Client.Player;
using TrollArena.Shared.Item;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class ClientCrosshairController : MonoBehaviour
    {
        [SerializeField] private GameObject crosshair;

        private NetworkPlayerInventory inventory;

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
            bool shouldShowCrosshair = equippedItem != ItemType.BoxingGlove;

            crosshair.SetActive(shouldShowCrosshair);
        }
    }
}