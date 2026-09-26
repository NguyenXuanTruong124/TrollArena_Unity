using TrollArena.Client.Scene;
using TrollArena.Shared.Network;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrollArena.Client.Network
{
    public class ClientMultiplayerBootstrap : MonoBehaviour
    {
        [Header("Server Connection")]
        [SerializeField] private string serverAddress = "34.142.191.52";
        [SerializeField] private int serverPort = 7777;

        [Header("Coonection Payload")]
        [SerializeField] private string playerId = "Player123";
        [SerializeField] private string clientVersion = "2.0.0";
        [SerializeField] private string protocolVersion = "2.0.0";

        private NetworkManager networkManager;
        private UnityTransport unityTransport;

        [SerializeField] private ClientSceneManager clientSceneManager;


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
            RegisterCallbacks();
            Debug.Log(
                $"[CLIENT] Multiplayer bootstrap ready. " +
                $"Target={serverAddress}:{serverPort}"
            );
            Connect();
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
            networkManager.NetworkConfig.ConnectionData = BuildConnectionPayload();
            Debug.Log(
                $"[CLIENT] Connecting to " +
                $"{serverAddress}:{serverPort}..."
            );
            bool started = networkManager.StartClient();
            if (started)
            {
                Debug.Log("[CLIENT] Client started successfully.");

            }
            else
            {
                Debug.LogError("[CLIENT] Failed to start client.");
            }
        }

        private byte[] BuildConnectionPayload()
        {
            ConnectionPayload payload = new ConnectionPayload
            {
                playerId = playerId,
                clientVersion = clientVersion,
                protocolVersion = protocolVersion
            };
            string json = JsonUtility.ToJson(payload);
            return System.Text.Encoding.UTF8.GetBytes(json);
        }
        private void OnClientConnected(ulong clientId)
        {
            Debug.Log(
                $"[CLIENT] Connected successfully. " +
                $"ClientId={clientId}"
            );
            clientSceneManager.ShowRoomMenu();
        }

        private void OnClientDisconnected(ulong clientId)
        {
            string reason =
                networkManager.DisconnectReason;

            Debug.LogWarning(
                $"[CLIENT] Disconnected. " +
                $"ClientId={clientId}, " +
                $"Reason={reason}"
            );
        }

        private void RegisterCallbacks()
        {
            networkManager.OnClientConnectedCallback += OnClientConnected;
            networkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        private void OnDestroy()
        {
            if (networkManager == null)
                return;

            networkManager.OnClientConnectedCallback -=
                OnClientConnected;

            networkManager.OnClientDisconnectCallback -=
                OnClientDisconnected;
        }
    }
}
