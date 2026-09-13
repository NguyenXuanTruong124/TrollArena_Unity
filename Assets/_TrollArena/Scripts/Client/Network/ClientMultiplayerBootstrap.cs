using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace TrollArena.Client.Network
{
    public class ClientMultiplayerBootstrap : MonoBehaviour
    {
        [Header("Server Connection")]
        [SerializeField] private string serverAddress = "127.0.0.1";
        [SerializeField] private int serverPort = 7777;

        private NetworkManager networkManager;
        private UnityTransport unityTransport;


        void Start()
        {
            networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                Debug.LogError("[CLIENT] NetworkManager.Singleton not found.");
                return;
            }
            unityTransport = networkManager.GetComponent<UnityTransport>();
            if (unityTransport == null)
            {
                Debug.LogError("[CLIENT] UnityTransport component not found on NetworkManager.");
                return;
            }
            ConfigureTransport();
            Debug.Log(
                $"[CLIENT] Multiplayer bootstrap ready. " +
                $"Target={serverAddress}:{serverPort}"
            );
        }

        private void ConfigureTransport()
        {
            unityTransport.SetConnectionData(serverAddress, (ushort)serverPort);
            Debug.Log($"[CLIENT] Transport configured to connect to {serverAddress}:{serverPort}");
        }

        public void Connect()
        {
            if (networkManager == null)
            {
                Debug.LogError("[CLIENT] Cannot connect: NetworkManager is null.");
                return;
            }
            if(networkManager.IsClient || networkManager.IsServer)
            {
                Debug.LogWarning("[CLIENT] NetworkManager is already running.");
                return;
            }
            bool started = networkManager.StartClient();
            if(started)
            {
                Debug.Log("[CLIENT] Client started successfully.");
            }
            else
            {
                Debug.LogError("[CLIENT] Failed to start client.");
            }
        }
    }
}
