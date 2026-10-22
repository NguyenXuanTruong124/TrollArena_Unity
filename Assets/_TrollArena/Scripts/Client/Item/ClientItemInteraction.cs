using TrollArena.Shared.Item;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Item
{
    public class ClientItemInteraction : NetworkBehaviour
    {
        [SerializeField]
        private float detectionRadius = 2.5f;

        private TrollArenaInputActions inputActions;
        private NetworkWorldItem nearbyItem;
        private NetworkPlayerPickupController pickupController;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();

            pickupController = GetComponent<NetworkPlayerPickupController>();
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
            UpdateNearbyItem();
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

            if (nearestItem == null || pickupController == null)
                return;

            pickupController.BeginItemPickupRpc(
                nearestItem.NetworkObject
            );
        }

        public override void OnNetworkDespawn()
        {
            PickupPromptUI.Instance?.Hide(this);
            nearbyItem = null;
            if (IsOwner) inputActions.Player.Disable();

            base.OnNetworkDespawn();
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }

        private void UpdateNearbyItem()
        {
            Collider[] hits = Physics.OverlapSphere(
                transform.position,
                detectionRadius
            );

            NetworkWorldItem nearest = null;
            float nearestDistance = float.MaxValue;

            foreach (Collider hit in hits)
            {
                NetworkWorldItem item =
                    hit.GetComponentInParent<NetworkWorldItem>();

                if (item == null || !item.IsSpawned)
                    continue;

                float distance = Vector3.Distance(
                    transform.position,
                    item.transform.position
                );

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = item;
                }
            }

            if (nearbyItem == nearest)
                return;

            if (nearbyItem != null)
                PickupPromptUI.Instance?.Hide(this);

            nearbyItem = nearest;

            if (nearbyItem != null)
                PickupPromptUI.Instance?.Show(this);
        }
    }
}