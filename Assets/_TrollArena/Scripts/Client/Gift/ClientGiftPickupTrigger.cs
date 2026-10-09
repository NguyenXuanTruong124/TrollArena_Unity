using TrollArena.Client.Player;
using TrollArena.Shared.Gift;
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
            if (!playerInRange || localPlayer == null)
                return;

            if (gift == null ||
                !gift.IsSpawned ||
                gift.GiftInstanceId.Value <= 0)
                return;

            if (Keyboard.current == null ||
                !Keyboard.current.fKey.wasPressedThisFrame)
                return;

            if (GiftNetworkBridgeProvider.GiftNetworkBridge == null)
                return;
            Debug.Log(
    $"[GIFT PICKUP DEBUG] " +
    $"GiftId={gift.GiftInstanceId.Value} | " +
    $"GiftType={gift.GiftType.Value}"
);
            GiftNetworkBridgeProvider.GiftNetworkBridge
                .PickupGiftRequestRpc(gift.GiftInstanceId.Value);

            Debug.Log(
                $"[GIFT PICKUP] F pressed | GiftId={gift.GiftInstanceId.Value}"
            );
        }

        private void OnDisable()
        {
            PickupPromptUI.Instance?.Hide(this);
            playerInRange = false;
            localPlayer = null;
        }

        public bool CanPickup =>
            playerInRange &&
            localPlayer != null &&
            gift != null &&
            gift.IsSpawned;
    }
}