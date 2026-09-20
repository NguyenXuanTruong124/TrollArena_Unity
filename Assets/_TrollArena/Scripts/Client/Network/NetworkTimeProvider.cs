using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Network
{
    public class NetworkTimeProvider : MonoBehaviour
    {
        private static NetworkTimeProvider instance;
        public static NetworkTimeProvider Instance => instance;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        public bool TryGetCurrentServerTime(out double currentServerTime)
        {
            currentServerTime = 0;
            NetworkManager networkManager = NetworkManager.Singleton;
            if (networkManager == null) return false;
            currentServerTime = networkManager.ServerTime.Time;
            return true;
        }
    }
}
