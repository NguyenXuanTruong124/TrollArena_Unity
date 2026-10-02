using TrollArena.Shared.Item;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Item
{
    public class ClientItemInteraction : NetworkBehaviour
    {
        [SerializeField]
        private float detectionRadius = 2.5f;

        private TrollArenaInputActions inputActions;

        private NetworkPlayerItemInteraction
            itemInteraction;

        private void Awake()
        {
            inputActions =
                new TrollArenaInputActions();

            itemInteraction =
                GetComponent<NetworkPlayerItemInteraction>();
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

            if (!inputActions.Player.Interact
                    .WasPressedThisFrame())
            {
                return;
            }

            TryPickupNearestItem();
        }

        private void TryPickupNearestItem()
        {
            Collider[] hits =
                Physics.OverlapSphere(
                    transform.position,
                    detectionRadius
                );

            NetworkWorldItem nearestItem = null;
            float nearestDistance = float.MaxValue;

            foreach (Collider hit in hits)
            {
                NetworkWorldItem item =
                    hit.GetComponentInParent<NetworkWorldItem>();

                if (item == null)
                    continue;

                if (!item.IsSpawned)
                    continue;

                float distance =
                    Vector3.Distance(
                        transform.position,
                        item.transform.position
                    );

                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearestItem = item;
            }

            if (nearestItem == null)
                return;

            itemInteraction.TryPickupItemRpc(
                nearestItem.NetworkObject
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