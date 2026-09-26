using TrollArena.Client.Player;
using UnityEngine;

namespace TrollArena.Client.Gift
{
    public class ClientDepositTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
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
            GiftNetworkBridgeProvider.GiftNetworkBridge.DepositGiftRequestRpc();
        }
    }
}
