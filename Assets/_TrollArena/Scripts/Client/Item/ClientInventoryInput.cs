using TrollArena.Shared.Item;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Item
{
    [RequireComponent(typeof(NetworkPlayerInventory))]
    public class ClientInventoryInput : NetworkBehaviour
    {
        private TrollArenaInputActions inputActions;
        private NetworkPlayerState playerState;
        private NetworkPlayerItemUse itemUse;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();
            itemUse = GetComponent<NetworkPlayerItemUse>();
            playerState = GetComponent<NetworkPlayerState>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
                return;

            inputActions.Player.Enable();

            Debug.Log(
                $"[INVENTORY INPUT] Enabled. Owner={OwnerClientId}"
            );
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned)
                return;
            if (playerState != null &&playerState.IsStunned.Value)
            {
                return;
            }
            if (inputActions.Player.EquipSlotQ.WasPressedThisFrame())
            {
                RequestEquipSlot(NetworkPlayerInventory.SlotQ);
            }

            if (inputActions.Player.EquipSlotE.WasPressedThisFrame())
            {
                RequestEquipSlot(NetworkPlayerInventory.SlotE);
            }
        }

        private void RequestEquipSlot(int slot)
        {
            if (itemUse == null)
            {
                Debug.LogWarning(
                    "[INVENTORY INPUT] " +
                    "NetworkPlayerItemUse not found."
                );

                return;
            }

            itemUse.ToggleEquipSlotWithBombCancelRpc(
                slot
            );
        }


        public override void OnNetworkDespawn()
        {
            if (IsOwner)
                inputActions.Player.Disable();

            base.OnNetworkDespawn();
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}