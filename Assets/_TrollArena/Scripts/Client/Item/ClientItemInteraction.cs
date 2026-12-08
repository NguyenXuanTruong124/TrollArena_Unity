using TrollArena.Client.Chat;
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

        private bool ownerBound;
        private bool reconnectSuspended;
        public bool ReconnectOwnerReady => IsSpawned && IsOwner && ownerBound && inputActions != null;
        private bool InputBlocked => reconnectSuspended || (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false);
        public bool PrepareReconnectOwner()
        {
            reconnectSuspended = true;
            nearbyItem = null; PickupPromptUI.Instance?.Hide(this);
            GetComponent<TrollArena.Client.Player.ClientPlayerAnimator>()?.CancelPickup();
            BindOwner();
            return ReconnectOwnerReady;
        }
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
            nearbyItem = null; PickupPromptUI.Instance?.Hide(this);
            GetComponent<TrollArena.Client.Player.ClientPlayerAnimator>()?.CancelPickup();
        }
        public override void OnNetworkSpawn() { base.OnNetworkSpawn(); BindOwner(); }
        public override void OnGainedOwnership() { base.OnGainedOwnership(); BindOwner(); }
        public override void OnLostOwnership() { CleanupOwner(); base.OnLostOwnership(); }

        private void Update()
        {
            if (!IsOwner || !IsSpawned || InputBlocked || !ownerBound)
                return;
            if (ClientChatInputLock.IsInputBlocked)
            {
                if (nearbyItem != null)
                {
                    nearbyItem = null;
                    PickupPromptUI.Instance?.Hide(this);
                }

                return;
            }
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

        public override void OnNetworkDespawn() { CleanupOwner(); base.OnNetworkDespawn(); }

        private void OnDestroy()
        {
            CleanupOwner();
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