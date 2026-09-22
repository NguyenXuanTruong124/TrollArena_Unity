using System;
using TrollArena.Client.Player;
using TrollArena.Shared.Gift;
using UnityEngine;

namespace TrollArena.Client.Gift
{
    public class ClientGiftPickupTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            Debug.Log($"[GIFT CLIENT] Trigger entered: {other.name}");
            if (!other.CompareTag("Player"))
            {
                Debug.Log("Khong co tag player");
                return;
            }
            ClientPlayerSetup clientPlayerSetup =
    other.GetComponentInParent<ClientPlayerSetup>();
            if (clientPlayerSetup == null)
            {
                Debug.Log("Client player setup null");
                return;
            }

            if (!clientPlayerSetup.IsOwner)
            {
                return;
            }

            if (GiftNetworkBridgeProvider.GiftNetworkBridge == null)
            {
                Debug.Log("Gift network bridge null");
                return;
            }
            NetworkScoringGift networkScoringGift = GetComponent<NetworkScoringGift>();
            if (networkScoringGift == null)
            {
                Debug.Log("Network scoring gift null");
                return;
            }
            if (networkScoringGift.GiftInstanceId.Value <= 0)
            {
                Debug.Log("Instance Id invalid");
                return; 
            }
            GiftNetworkBridgeProvider.GiftNetworkBridge.PickupGiftRequestRpc(networkScoringGift.GiftInstanceId.Value);

        }
    }
}
