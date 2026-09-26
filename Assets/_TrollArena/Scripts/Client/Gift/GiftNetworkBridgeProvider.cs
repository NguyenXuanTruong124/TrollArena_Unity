using TrollArena.Client.Player;
using TrollArena.Shared.Gift;
using Unity.VisualScripting;
using UnityEngine;

namespace TrollArena.Client.Gift
{
    public class GiftNetworkBridgeProvider : MonoBehaviour
    {
        public static GiftNetworkBridge GiftNetworkBridge;

        public static void Register(GiftNetworkBridge giftNetworkBridge)
        {
            GiftNetworkBridge = giftNetworkBridge;    
        }

        public static void Unregister(GiftNetworkBridge giftNetworkBridge)
        {
            if (GiftNetworkBridge == giftNetworkBridge)
            {
                GiftNetworkBridge = null;
            }
        }
    }
}
