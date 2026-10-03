using System;
using TrollArena.Client.Player;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Player;
using UnityEngine;

namespace TrollArena.Client.Gift
{
    public class ClientGiftPickupTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            Debug.Log($"[GIFT CLIENT] Trigger entered: {other.name}");
            NetworkPlayer player = other.GetComponentInParent<NetworkPlayer>();

            if (player == null)
            {
                Debug.Log(
                    $"[GIFT] No NetworkPlayer found. " +
                    $"Collider={other.name}"
                );
                return;
            }

            Debug.Log(
                $"[GIFT] Player detected: {player.name}"
            );
            ClientPlayerSetup clientPlayerSetup = other.GetComponentInParent<ClientPlayerSetup>();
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
