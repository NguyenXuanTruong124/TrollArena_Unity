using TrollArena.Client.Player;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrollArena.Client.Gift
{
    public class ClientGiftPickupTrigger : MonoBehaviour
    {
        private NetworkScoringGift gift;
        private ClientPlayerSetup localPlayer;
        private bool playerInRange;

        private void Awake()
        {
            gift = GetComponent<NetworkScoringGift>();
        }

        private void OnTriggerEnter(Collider other)
        {
            ClientPlayerSetup player =
                other.GetComponentInParent<ClientPlayerSetup>();

            if (player == null || !player.IsOwner)
                return;

            localPlayer = player;
            playerInRange = true;

            PickupPromptUI.Instance?.Show(this);
        }

        private void OnTriggerExit(Collider other)
        {
            ClientPlayerSetup player =
                other.GetComponentInParent<ClientPlayerSetup>();

            if (player == null || player != localPlayer)
                return;

            playerInRange = false;
            localPlayer = null;

            PickupPromptUI.Instance?.Hide(this);
        }

        private void Update()
        {
            if (!CanPickup)
                return;

            if (Keyboard.current == null ||
                !Keyboard.current.fKey.wasPressedThisFrame)
                return;

            NetworkPlayerPickupController pickup =
                localPlayer.GetComponent<NetworkPlayerPickupController>();

            if (pickup == null)
                return;

            pickup.BeginGiftPickupRpc(
                gift.GiftInstanceId.Value,
                gift.NetworkObject
            );
        }

        private void OnDisable()
        {
            PickupPromptUI.Instance?.Hide(this);
            localPlayer = null;
            playerInRange = false;
        }

        public bool CanPickup =>
            playerInRange &&
            localPlayer != null &&
            gift != null &&
            gift.IsSpawned &&
            gift.GiftInstanceId.Value > 0;
    }
}