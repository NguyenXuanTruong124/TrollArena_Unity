using TrollArena.Shared.Gift;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Gift
{
    [RequireComponent(typeof(GiftNetworkBridge))]
    public class ClientGiftNetworkBridgeRegistrar : NetworkBehaviour
    {
        private GiftNetworkBridge giftNetworkBridge;

        private void Awake()
        {
            giftNetworkBridge = GetComponent<GiftNetworkBridge>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            GiftNetworkBridgeProvider.Register(giftNetworkBridge);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            GiftNetworkBridgeProvider.Unregister(giftNetworkBridge);
        }
    }
}
