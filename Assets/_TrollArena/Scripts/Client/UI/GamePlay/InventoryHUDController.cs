using TrollArena.Client.Audio;
using TrollArena.Shared.Item;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class InventoryHUDController : MonoBehaviour
    {
        [Header("Slot Icons")]
        [SerializeField] private Image slotQIcon;
        [SerializeField] private Image slotEIcon;

        private NetworkPlayerInventory inventory;

        private ItemType previousQ = ItemType.None;
        private ItemType previousE = ItemType.None;

        private void Update()
        {
            if (Keyboard.current != null &&
        Keyboard.current.digit3Key.wasPressedThisFrame)
            {
                Debug.Log("[ITEM HUD TEST] Key 3 pressed");
            }

            if (inventory == null)
            {
                Debug.LogWarning("[ITEM HUD] BLOCK 1 - Inventory is NULL");
                FindLocalInventory();
                return;
            }

            if (!inventory.IsSpawned || !inventory.IsOwner)
            {
                inventory = null;
                ClearUI();
                return;
            }

            ItemType currentQ = inventory.SlotQItem.Value;
            ItemType currentE = inventory.SlotEItem.Value;
            if (currentQ != previousQ || currentE != previousE)
            {
                Debug.Log(
                    $"[INVENTORY HUD] " +
                    $"Q: {previousQ} -> {currentQ} | " +
                    $"E: {previousE} -> {currentE}"
                );
            }
            if (currentQ != previousQ)
            {
                UpdateSlot(slotQIcon, currentQ);

                if (previousQ == ItemType.None &&
                    currentQ != ItemType.None)
                {
                    PlayPickupAnimation(currentQ, slotQIcon);
                }

                previousQ = currentQ;
            }

            if (currentE != previousE)
            {
                UpdateSlot(slotEIcon, currentE);

                if (previousE == ItemType.None &&
                    currentE != ItemType.None)
                {
                    PlayPickupAnimation(currentE, slotEIcon);
                }

                previousE = currentE;
            }
        }

        private void FindLocalInventory()
        {
            NetworkManager manager = NetworkManager.Singleton;

            if (manager == null || !manager.IsClient)
                return;

            NetworkPlayerInventory[] inventories =
                FindObjectsByType<NetworkPlayerInventory>(
                    FindObjectsSortMode.None
                );

            foreach (NetworkPlayerInventory candidate in inventories)
            {
                if (!candidate.IsSpawned)
                    continue;

                if (candidate.OwnerClientId != manager.LocalClientId)
                    continue;

                inventory = candidate;

                previousQ = inventory.SlotQItem.Value;
                previousE = inventory.SlotEItem.Value;

                UpdateSlot(slotQIcon, previousQ);
                UpdateSlot(slotEIcon, previousE);

                return;
            }
        }

        private void UpdateSlot(Image icon, ItemType itemType)
        {
            if (icon == null)
            {
                Debug.LogError("[ITEM HUD] Icon Image is NULL!");
                return;
            }

            Sprite sprite = null;

            if (itemType != ItemType.None &&
                PickupIconDatabase.Instance != null)
            {
                sprite = PickupIconDatabase.Instance.GetItemIcon(itemType);
            }
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;

            float scale = 1f;

            if (sprite != null)
            {
                scale = itemType switch
                {
                    ItemType.Banana => 0.5f,
                    ItemType.Magnet => 0.5f,
                    ItemType.Thunder => 0.5f,
                    ItemType.BoxingGlove => 0.5f,
                    _ => 1f
                };
            }

            icon.rectTransform.localScale =
                new Vector3(scale, scale, 1f);
        }

        private void PlayPickupAnimation(ItemType itemType, Image icon)
        {
            AudioManager.Instance?.PlayItemPickup();

            if (icon == null || PickupIconDatabase.Instance == null)
                return;

            Sprite sprite =
                PickupIconDatabase.Instance.GetItemIcon(itemType);

            if (sprite == null)
            {
                Debug.LogWarning(
                    $"[INVENTORY HUD] Missing sprite for {itemType}"
                );
                return;
            }
            PickupFlyAnimationUI.Instance?.Play(sprite, icon.rectTransform);
            Debug.Log(
                $"[INVENTORY HUD] Pickup animation: {itemType}"
            );
            if (Keyboard.current != null &&
    Keyboard.current.digit3Key.wasPressedThisFrame)
            {
                Sprite sprite1 = PickupIconDatabase.Instance
                    .GetItemIcon(ItemType.Bomb);

                PickupFlyAnimationUI.Instance?.Play(
                    sprite1,
                    slotQIcon.rectTransform
                );
            }
        }

        private void ClearUI()
        {
            previousQ = ItemType.None;
            previousE = ItemType.None;

            UpdateSlot(slotQIcon, ItemType.None);
            UpdateSlot(slotEIcon, ItemType.None);
        }
    }
}