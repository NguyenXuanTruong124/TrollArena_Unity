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
        private ClientAimController aimController;
        private NetworkPlayerState playerState;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();

            itemUse = GetComponent<NetworkPlayerItemUse>();

            aimController = GetComponent<ClientAimController>();
            playerState = GetComponent<NetworkPlayerState>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
                return;

            inputActions.Player.Enable();
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned)
                return;
            if (playerState != null && playerState.IsStunned.Value)
            {
                return;
            }
            if (!inputActions.Player.UseItem
                    .WasPressedThisFrame())
            {
                return;
            }

            if (aimController == null)
                return;

            Vector3 aimPoint =
                aimController.GetAimPoint();

            itemUse.UseEquippedItemRpc(
                aimPoint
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