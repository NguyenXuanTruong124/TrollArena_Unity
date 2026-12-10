using TrollArena.Client.Chat;
using TrollArena.Client.Combat;
using TrollArena.Client.Player;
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
        private ClientPlayerAnimator playerAnimator;
        private bool isWaitingBombRelease;
        private Vector3 pendingBombAimPoint;
        private bool isWaitingPlaceItem;
        private Vector3 pendingPlaceAimPoint;
        private ItemType pendingPlaceItem;
        private ClientItemPlacementPreview placementPreview;

        public bool IsPlacingItem => isWaitingPlaceItem;
        public Vector3 PlacementAimPoint => pendingPlaceAimPoint;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();
            itemUse = GetComponent<NetworkPlayerItemUse>();
            inventory = GetComponent<NetworkPlayerInventory>();
            aimController = GetComponent<ClientAimController>();
            playerState = GetComponent<NetworkPlayerState>();
            playerAnimator = GetComponent<ClientPlayerAnimator>();
        }


        private bool ownerBound;
        private bool reconnectSuspended;
        private bool InputBlocked => reconnectSuspended || (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false);
        public bool ReconnectOwnerReady => IsOwner && IsSpawned && ownerBound && itemUse != null && inventory != null && playerState != null && playerAnimator != null;
        public bool PrepareReconnectOwner()
        {
            reconnectSuspended = true; BindOwner();
            HandleAliveChanged(true, false); inputActions.Player.Disable();
            return ReconnectOwnerReady;
        }
        public void ResumeReconnectInput() { reconnectSuspended = false; if (ReconnectOwnerReady && !InputBlocked) inputActions.Player.Enable(); }
        public override void OnNetworkSpawn() { base.OnNetworkSpawn(); BindOwner(); }
        public override void OnGainedOwnership() { base.OnGainedOwnership(); BindOwner(); }
        public override void OnLostOwnership() { CleanupOwner(); base.OnLostOwnership(); }
        private void BindOwner()
        {
            if (ownerBound) return;

            if (!IsOwner || !IsSpawned)
                return;
            placementPreview = GetComponent<ClientItemPlacementPreview>();
            if (placementPreview == null)
                placementPreview = gameObject.AddComponent<ClientItemPlacementPreview>();
            if(itemUse != null)
            {
                itemUse.LocalBombCookEnded += OnBombCookEnded;
            }
            if (playerAnimator != null)
            {
                playerAnimator.BombReleaseReached += HandleBombRelease;
                playerAnimator.PlaceItemReached += HandlePlaceItem;
            }
            isCookingBomb = false;

            ownerBound = true;
            if (InputBlocked) inputActions.Player.Disable(); else inputActions.Player.Enable();
            if (playerState != null)
            {
                playerState.IsAlive.OnValueChanged += HandleAliveChanged;

                HandleAliveChanged(true, playerState.IsAlive.Value);
            }
        }
        private void HandleAliveChanged(bool previous, bool current)
        {
            if (current) return;

            isCookingBomb = false;
            isWaitingBombRelease = false;
            isWaitingPlaceItem = false;

            pendingBombAimPoint = default;
            pendingPlaceAimPoint = default;
            pendingPlaceItem = default;

            placementPreview?.Hide();

            playerAnimator?.CancelBombThrow();
            playerAnimator?.OnPlaceFinished();
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned || InputBlocked || !ownerBound)
                return;
            if (ClientChatInputLock.IsInputBlocked)
            {
                if (isCookingBomb && itemUse != null)
                {
                    CancelBombCook();
                }

                return;
            }

            if (playerState != null && (!playerState.IsAlive.Value || playerState.IsStunned.Value))
            {
                return;
            }

            HandleUsePressed();
            HandleUseReleased();
        }


        private void HandleUsePressed()
        {
            if (!inputActions.Player.UseItem.WasPressedThisFrame()) return;

            if (itemUse == null || inventory == null) return;
            if (isWaitingPlaceItem || isWaitingBombRelease) return;
            ItemType equippedItem = inventory.GetEquippedItem();
            if (equippedItem == ItemType.BoxingGlove)
            {
                Debug.Log("[GLOVE CLIENT] Sending use item RPC.");

                itemUse.UseEquippedItemRpc(transform.position);
                return;
            }

            if (aimController == null) return;
            Vector3 aimPoint = aimController.GetAimPoint();
            if (isWaitingPlaceItem || isWaitingBombRelease)
                return;

            if (equippedItem == ItemType.Trap ||
                equippedItem == ItemType.Banana)
            {
                if (playerAnimator == null ||
                    !playerAnimator.PlayPlaceItem())
                    return;

                pendingPlaceItem = equippedItem;
                pendingPlaceAimPoint = aimPoint;
                isWaitingPlaceItem = true;

                return;
            }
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
            if (!inputActions.Player.UseItem.WasReleasedThisFrame()) return;

            if (!isCookingBomb || isWaitingBombRelease) return;
            if (aimController == null || itemUse == null) return;

            isCookingBomb = false;

            pendingBombAimPoint = aimController.GetAimPoint();
            if (playerAnimator == null)
            {
                itemUse.ThrowBombRpc(pendingBombAimPoint);
                return;
            }

            isWaitingBombRelease = true;

            playerAnimator.PlayThrowBomb();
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
            if (isWaitingBombRelease)
            {
                isWaitingBombRelease = false;
                playerAnimator?.CancelBombThrow();
            }
        }

        public override void OnNetworkDespawn() { CleanupOwner(); base.OnNetworkDespawn(); }
        private void CleanupOwner()
        {
            ownerBound = false;
            HandleAliveChanged(true, false);
            if (playerState != null)
            {
                playerState.IsAlive.OnValueChanged -= HandleAliveChanged;
            }
            if (placementPreview != null)
                placementPreview.Hide();
            inputActions?.Player.Disable();
            if(itemUse != null)
            {
                itemUse.LocalBombCookEnded -= OnBombCookEnded;
            }
            if (playerAnimator != null)
            {
                playerAnimator.BombReleaseReached -= HandleBombRelease;
                playerAnimator.PlaceItemReached -= HandlePlaceItem;
            }
            isCookingBomb = false;
            isWaitingBombRelease = false;
            isWaitingPlaceItem = false;
        }
        private void HandleBombRelease()
        {
            if (!IsOwner || !IsSpawned || InputBlocked || !ownerBound || !isWaitingBombRelease)
                return;

            isWaitingBombRelease = false;
            if (playerState != null && !playerState.IsAlive.Value) return;
            if (itemUse == null)
                return;

            itemUse.ThrowBombRpc(pendingBombAimPoint);
        }
        private void HandlePlaceItem()
        {
            if (!IsOwner || !IsSpawned || InputBlocked || !ownerBound || !isWaitingPlaceItem)
                return;

            isWaitingPlaceItem = false;
            if (playerState != null && !playerState.IsAlive.Value) return;
            if (itemUse == null || inventory == null) return;

            if (inventory.GetEquippedItem() != pendingPlaceItem) return;

            itemUse.UseEquippedItemRpc(pendingPlaceAimPoint);
        }
        private void OnDestroy()
        {
            CleanupOwner();
            inputActions?.Dispose();
        }
    }
}
