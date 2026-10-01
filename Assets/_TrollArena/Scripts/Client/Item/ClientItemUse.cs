using TrollArena.Shared.Item;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Item
{
    public class ClientItemUse : NetworkBehaviour
    {
        private TrollArenaInputActions inputActions;

        private NetworkPlayerItemUse itemUse;

        private Transform mainCamera;

        private void Awake()
        {
            inputActions =
                new TrollArenaInputActions();

            itemUse =
                GetComponent<NetworkPlayerItemUse>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
                return;

            inputActions.Player.Enable();

            if (UnityEngine.Camera.main != null)
            {
                mainCamera =
                    UnityEngine.Camera.main.transform;
            }
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned)
                return;

            if (!inputActions.Player.UseItem
                    .WasPressedThisFrame())
            {
                return;
            }
            Debug.Log("[ITEM USE CLIENT] UseItem pressed");

            Vector3 aimDirection =
                mainCamera != null
                    ? mainCamera.forward
                    : transform.forward;
            Debug.Log(
        $"[ITEM USE CLIENT] Sending RPC. Aim={aimDirection}"
    );
            itemUse.UseEquippedItemRpc(
                aimDirection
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