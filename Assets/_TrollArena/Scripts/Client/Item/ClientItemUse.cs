using TrollArena.Client.Combat;
using TrollArena.Shared.Item;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Item
{
    public class ClientItemUse : NetworkBehaviour
    {
        private TrollArenaInputActions inputActions;
        private NetworkPlayerItemUse itemUse;
        private NetworkPlayerInventory inventory;
        private ClientAimController aimController;
        private NetworkPlayerState playerState;
        private bool isCookingBomb;


        private void Awake()
        {
            inputActions = new TrollArenaInputActions();
            itemUse = GetComponent<NetworkPlayerItemUse>();
            inventory = GetComponent<NetworkPlayerInventory>();
            aimController = GetComponent<ClientAimController>();
            playerState = GetComponent<NetworkPlayerState>();
        }


        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
                return;
            if(itemUse != null)
            {
                itemUse.LocalBombCookEnded += OnBombCookEnded;
            }
            isCookingBomb = false;

            inputActions.Player.Enable();
        }


        private void Update()
        {
            if (!IsOwner || !IsSpawned)
                return;

            if (playerState != null &&
                playerState.IsStunned.Value)
            {
                return;
            }

            HandleUsePressed();
            HandleUseReleased();
        }


        private void HandleUsePressed()
        {
            if (!inputActions.Player.UseItem
                    .WasPressedThisFrame())
            {
                return;
            }

            if (aimController == null ||
                itemUse == null ||
                inventory == null)
            {
                return;
            }

            ItemType equippedItem =
                inventory.GetEquippedItem();

            Vector3 aimPoint =
                aimController.GetAimPoint();

            if (equippedItem == ItemType.Bomb)
            {
                if (isCookingBomb)
                    return;

                isCookingBomb = true;

                itemUse.StartBombCookRpc(
                    aimPoint
                );

                return;
            }

            itemUse.UseEquippedItemRpc(
                aimPoint
            );
        }


        private void HandleUseReleased()
        {
            if (!inputActions.Player.UseItem
                    .WasReleasedThisFrame())
            {
                return;
            }

            if (!isCookingBomb)
                return;

            isCookingBomb = false;

            if (aimController == null ||
                itemUse == null)
            {
                return;
            }

            Vector3 aimPoint =
                aimController.GetAimPoint();

            itemUse.ThrowBombRpc(
                aimPoint
            );
        }


        public void CancelBombCook()
        {
            if (!IsOwner)
                return;

            if (!isCookingBomb)
                return;

            isCookingBomb = false;

            itemUse.CancelBombCookRpc();
        }
        private void OnBombCookEnded()
        {
            isCookingBomb = false;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner)
            {
                inputActions.Player.Disable();
            }
            if(itemUse != null)
            {
                itemUse.LocalBombCookEnded -= OnBombCookEnded;
            }
            isCookingBomb = false;

            base.OnNetworkDespawn();
        }


        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}