using TrollArena.Client.Chat;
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

        private bool ownerBound;
        private bool reconnectSuspended;
        public bool ReconnectOwnerReady => IsSpawned && IsOwner && ownerBound && inputActions != null;
        private bool InputBlocked => reconnectSuspended || (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false);
        public bool PrepareReconnectOwner() { reconnectSuspended = true; BindOwner(); return ReconnectOwnerReady; }
        public void ResumeReconnectInput() { reconnectSuspended = false; BindOwner(); }
        private void BindOwner()
        {
            if (!IsOwner || !IsSpawned || inputActions == null) return;
            ownerBound = true;
            if (InputBlocked) inputActions.Player.Disable(); else inputActions.Player.Enable();
        }
        private void CleanupOwner()
        {
            ownerBound = false;
            inputActions?.Player.Disable();
        }
        public override void OnNetworkSpawn() { base.OnNetworkSpawn(); BindOwner(); }
        public override void OnGainedOwnership() { base.OnGainedOwnership(); BindOwner(); }
        public override void OnLostOwnership() { CleanupOwner(); base.OnLostOwnership(); }

        private void Update()
        {
            if (!IsOwner || !IsSpawned || InputBlocked || !ownerBound)
                return;
            if (ClientChatInputLock.IsInputBlocked) return;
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


        public override void OnNetworkDespawn() { CleanupOwner(); base.OnNetworkDespawn(); }

        private void OnDestroy()
        {
            CleanupOwner();
            inputActions?.Dispose();
        }
    }
}