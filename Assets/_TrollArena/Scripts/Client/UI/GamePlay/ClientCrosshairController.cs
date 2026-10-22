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
            // Player chưa spawn
            if (LocalPlayerProvider.LocalPlayer == null)
            {
                crosshair.SetActive(false);
                return;
            }

            // Player vừa spawn -> lấy Inventory
            if (inventory == null)
            {
                inventory =
                    LocalPlayerProvider.LocalPlayer
                        .GetComponent<NetworkPlayerInventory>();

                if (inventory == null)
                {
                    crosshair.SetActive(false);
                    return;
                }
            }

            bool hasEquippedItem =
                inventory.EquippedSlot.Value !=
                NetworkPlayerInventory.NoSlotEquipped;

            crosshair.SetActive(hasEquippedItem);
        }
    }
}