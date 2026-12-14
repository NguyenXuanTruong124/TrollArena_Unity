using TrollArena.Client.Scene;
using TrollArena.Shared.Network;
using TrollArena.Client.Auth;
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

        [Header("Connection Payload")]
        [SerializeField] private string playerId = "Player123";
        [SerializeField] private string clientVersion = "1.0.0";
        [SerializeField] private string protocolVersion = "1.3.0";

        private NetworkManager networkManager;
        private UnityTransport unityTransport;
        private string intendedRoomId;
        private string intendedMatchSessionId;
        private bool intendedAutomaticReconnect;
        public string LastConnectionRejectReason { get; private set; }

        [SerializeField] private ClientSceneManager clientSceneManager;

        private void Start()
        {
            ClientReconnectManager.DiagnosticEvent("CLIENT_BUILD", $"Protocol=1.3.0 | MVID={typeof(ClientMultiplayerBootstrap).Assembly.ManifestModule.ModuleVersionId} | Assembly={typeof(ClientMultiplayerBootstrap).Assembly.Location} | AutomaticGate={ClientReconnectManager.AutomaticReconnectEnabled} | ReconnectImplementation={typeof(ClientReconnectManager).FullName} | ProductVersion={Application.version}");
            networkManager = NetworkManager.Singleton;

            if (networkManager == null)
            {
                Debug.LogError("[CLIENT] NetworkManager.Singleton not found.");
                return;
            }

            unityTransport = networkManager.GetComponent<UnityTransport>();

            if (unityTransport == null)
            {
                Debug.LogError("[CLIENT] UnityTransport component not found.");
                return;
            }

            ConfigureTransport();
            RegisterCallbacks();
            var reconnect = ClientReconnectManager.Instance;
            if (reconnect == null) reconnect = new GameObject("ClientReconnectManager").AddComponent<ClientReconnectManager>();
            reconnect.Initialize(this);

            Debug.Log(
                $"[CLIENT] Multiplayer bootstrap ready. " +
                $"Target={serverAddress}:{serverPort}"
            );

            if (clientSceneManager == null)
            {
                Debug.LogError("[CLIENT] ClientSceneManager is null.");
                return;
            }

            if (reconnect.Context != null &&
                (reconnect.State == ClientReconnectState.Disconnected ||
                 reconnect.State == ClientReconnectState.Reconnecting ||
                 reconnect.State == ClientReconnectState.WaitingToRetry ||
                 reconnect.State == ClientReconnectState.Synchronizing ||
                 reconnect.State == ClientReconnectState.ConnectedAndRestored))
            {
                Debug.Log(
                    "[RECONNECT-SCENE] Bootstrap skipped ShowRoomMenu"
                );

                return;
            }

            clientSceneManager.ShowRoomMenu();
        }

        private void ConfigureTransport()
        {
            unityTransport.SetConnectionData(
                serverAddress,
                (ushort)serverPort
            );

            Debug.Log(
                $"[CLIENT] Transport configured to connect to " +
                $"{serverAddress}:{serverPort}"
            );
        }
        private RoomRelayAdapter relayAdapter;
        public bool SetServerEndpoint(string address, int port, string relayTicket = null)
        {
            if (networkManager == null || unityTransport == null)
            {
                Debug.LogError("[CLIENT] Bootstrap not initialized.");
                return false;
            }

            if (networkManager.IsListening)
            {
                Debug.LogWarning(
                    "[CLIENT] Cannot change endpoint while connected."
                );
                return false;
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                Debug.LogError("[CLIENT] Server address is empty.");
                return false;
            }

            if (port < 1 || port > 65535)
            {
                Debug.LogError($"[CLIENT] Invalid server port: {port}");
                return false;
            }

            relayAdapter?.Dispose();
            relayAdapter = null;
            if (!string.IsNullOrEmpty(relayTicket))
            {
                try
                {
                    var key = System.Convert.FromBase64String(relayTicket);
                    if (key.Length != 32) return false;
                    relayAdapter = new RoomRelayAdapter(address, port, key);
                    address = "127.0.0.1";
                    port = relayAdapter.LocalPort;
                }
                catch (System.Exception) { return false; }
            }
            else if (address.Trim() == "147.185.221.217")
            {
                if (port == 7777) port = 38062;
                else if (port == 7778) port = 38063;
            }
            serverAddress = address.Trim();
            serverPort = port;

            ConfigureTransport();

            Debug.Log(
                $"[CLIENT] Server endpoint updated: {serverAddress}:{serverPort}"
            );

            return true;
        }
        public void Connect()
        {
            LastConnectionRejectReason = null;
            if (AuthManager.Instance == null ||
                !AuthManager.Instance.IsLoggedIn)
            {
                Debug.LogWarning(
                    "[CLIENT] Cannot connect: User is not logged in."
                );
                return;
            }

            if (networkManager == null)
            {
                Debug.LogError(
                    "[CLIENT] Cannot connect: NetworkManager is null."
                );
                return;
            }

            if (networkManager.IsClient || networkManager.IsServer)
            {
                Debug.LogWarning(
                    "[CLIENT] NetworkManager is already running."
                );
                return;
            }

            ConfigureTransport();

            networkManager.NetworkConfig.ConnectionData =
                BuildConnectionPayload();

            Debug.Log(
                $"[CLIENT] Connecting to {serverAddress}:{serverPort}..."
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
            string activeUserId = "";
            string activePlayerId = playerId;
            string activeAvatarId = "avatar_01";
            if (AuthManager.Instance != null && AuthManager.Instance.CurrentUser != null)
            {
                var user = AuthManager.Instance.CurrentUser;
                activeUserId = user.id ?? "";
                activePlayerId = !string.IsNullOrWhiteSpace(user.displayName)
                    ? user.displayName
                    : (!string.IsNullOrWhiteSpace(user.username) ? user.username : user.id);

                if (!string.IsNullOrEmpty(user.equippedSkin) && user.equippedSkin != "reiny_default")
                {
                    activeAvatarId = user.equippedSkin;
                }
                else if (!string.IsNullOrEmpty(user.avatar))
                {
                    activeAvatarId = user.avatar;
                }
            }

            ConnectionPayload payload = new ConnectionPayload
            {
                userId = activeUserId,
                accessToken = AuthManager.Instance?.AccessToken,
                playerId = activePlayerId,
                avatarId = activeAvatarId,
                clientVersion = clientVersion,
                protocolVersion = "1.3.0",
                roomId = intendedRoomId,
                matchSessionId = intendedMatchSessionId,
                automaticReconnect = intendedAutomaticReconnect
            };

            string json = JsonUtility.ToJson(payload);

            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
            Debug.Log($"[CLIENT AUTH] Approval payload bytes={bytes.Length}");
            return bytes;
        }

        private void OnClientConnected(ulong clientId)
        {
            Debug.Log(
                $"[CLIENT] Connected successfully. ClientId={clientId}"
            );
        }

        private void OnClientDisconnected(ulong clientId)
        {
            string reason = networkManager != null ? networkManager.DisconnectReason : "Unknown";
            bool manualPermanentRejection = !intendedAutomaticReconnect && reason == "PermanentlyRemoved";
            bool connectionRejected = networkManager != null && !networkManager.IsConnectedClient && !string.IsNullOrWhiteSpace(reason);

            if (networkManager != null && clientId != networkManager.LocalClientId && !connectionRejected)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(reason))
            {
                LastConnectionRejectReason = reason;
            }
            relayAdapter?.Dispose();
            relayAdapter = null;

            if (networkManager != null && (networkManager.IsClient || networkManager.IsServer))
            {
                networkManager.Shutdown();
            }
            if (manualPermanentRejection)
            {
                return;
            }
            ClientReconnectManager.Instance?.UnexpectedDisconnect();
        }

        private void RegisterCallbacks()
        {
            networkManager.OnClientConnectedCallback += OnClientConnected;
            networkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        private void OnDestroy()
        {
            relayAdapter?.Dispose();
            if (networkManager == null)
                return;

            networkManager.OnClientConnectedCallback -= OnClientConnected;
            networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        }
        public void SetConnectionIntent(string roomId, string matchSessionId = null, bool automaticReconnect = false)
        {
            intendedRoomId = roomId?.Trim().ToUpperInvariant();
            intendedMatchSessionId = matchSessionId;
            intendedAutomaticReconnect = automaticReconnect;
        }
    }
}
