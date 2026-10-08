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
        private NetworkPlayerInventory inventory;
        private NetworkPlayerState playerState;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();
            inventory = GetComponent<NetworkPlayerInventory>();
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
                Debug.Log("[INVENTORY INPUT] Q pressed");

                inventory.ToggleEquipSlotRpc(
                    NetworkPlayerInventory.SlotQ
                );
            }

            if (inputActions.Player.EquipSlotE.WasPressedThisFrame())
            {
                Debug.Log("[INVENTORY INPUT] E pressed");

                inventory.ToggleEquipSlotRpc(
                    NetworkPlayerInventory.SlotE
                );
            }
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