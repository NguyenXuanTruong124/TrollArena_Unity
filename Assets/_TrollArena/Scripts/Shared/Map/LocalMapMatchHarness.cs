using System;
using System.Collections.Generic;
using TrollArena.Client.Map;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Player;
using TrollArena.Shared.Result;
using TrollArena.Shared.Room;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace TrollArena.Shared.Map
{
    /// <summary>
    /// Optional local-Host testing harness for validating Winter and Fire maps in FFA or 2v2
    /// without requiring the remote Dedicated Server.
    /// DISABLED by default in GamePlay.unity so production Dedicated Server client flows remain untouched.
    /// Enable via Inspector (enableLocalHostTest = true) or CLI argument (-localtest).
    /// </summary>
    public class LocalMapMatchHarness : MonoBehaviour
    {
        [Header("Activation (Disabled by default for Dedicated Server builds)")]
        [SerializeField] private bool enableLocalHostTest = false;
        [SerializeField] private GameMode testGameMode = GameMode.FFA;
        [SerializeField] private float matchDurationSeconds = 180f;

        [Header("Scene & Prefab References")]
        [SerializeField] private GameplayMapLoader mapLoader;
        [SerializeField] private ServerMapGiftSpawner giftSpawner;
        [SerializeField] private GiftNetworkBridge giftNetworkBridgePrefab;
        [SerializeField] private MatchResultNetworkBridge matchResultBridgePrefab;
        [SerializeField] private GameObject localTestPlayerPrefab;
        [SerializeField] private NetworkPrefabsList localTestPrefabsList;

        private NetworkManager temporaryNetworkManager;
        private GiftNetworkBridge spawnedGiftBridge;
        private MatchResultNetworkBridge spawnedResultBridge;
        private readonly Dictionary<ulong, int> clientSlotMap = new Dictionary<ulong, int>();
        private readonly Dictionary<ulong, PlayerTeam> clientTeamMap = new Dictionary<ulong, PlayerTeam>();
        private float matchRemainingSeconds;
        private bool matchActive;
        private bool matchEnded;

        public bool IsMatchActive => matchActive;
        public bool IsMatchEnded => matchEnded;
        public float MatchRemainingSeconds => matchRemainingSeconds;
        public GameMode ActiveGameMode => testGameMode;
        public ServerMapGiftSpawner GiftSpawner => giftSpawner;
        public GiftNetworkBridge SpawnedGiftBridge => spawnedGiftBridge;

        public void Configure(
            GameplayMapLoader loader,
            ServerMapGiftSpawner spawner,
            GiftNetworkBridge giftBridgePrefab,
            MatchResultNetworkBridge resultBridgePrefab,
            GameObject playerPrefab = null,
            NetworkPrefabsList prefabsList = null)
        {
            mapLoader = loader;
            giftSpawner = spawner;
            giftNetworkBridgePrefab = giftBridgePrefab;
            matchResultBridgePrefab = resultBridgePrefab;
            if (playerPrefab != null) localTestPlayerPrefab = playerPrefab;
            if (prefabsList != null) localTestPrefabsList = prefabsList;
        }

        private void Start()
        {
            if (enableLocalHostTest || HasCommandLineFlag("-localtest"))
            {
                if (HasCommandLineFlag("-mode=2v2"))
                    testGameMode = GameMode.TEAM_2V2;
                else if (HasCommandLineFlag("-mode=ffa"))
                    testGameMode = GameMode.FFA;

                StartLocalHostMatch(testGameMode);
            }
        }

        public bool StartLocalHostMatch(GameMode mode)
        {
            testGameMode = mode;

            if (mapLoader == null)
                mapLoader = GameplayMapLoader.Instance;

            if (mapLoader == null || mapLoader.ActiveMapMetadata == null)
            {
                if (mapLoader != null)
                    mapLoader.LoadConfiguredMap();
            }

            if (mapLoader == null || mapLoader.ActiveMapMetadata == null)
            {
                Debug.LogError("[LocalMapMatchHarness] Active map metadata is missing.");
                return false;
            }

            if (NetworkManager.Singleton == null)
            {
                EnsureLocalTestNetworkManager();
            }

            if (NetworkManager.Singleton == null)
            {
                Debug.LogError("[LocalMapMatchHarness] NetworkManager.Singleton is null.");
                return false;
            }

            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;

            if (!NetworkManager.Singleton.IsListening)
            {
                if (!NetworkManager.Singleton.StartHost())
                {
                    Debug.LogError("[LocalMapMatchHarness] Failed to start local Netcode Host.");
                    return false;
                }
            }

            if (giftNetworkBridgePrefab != null && spawnedGiftBridge == null)
            {
                spawnedGiftBridge = Instantiate(giftNetworkBridgePrefab);
                spawnedGiftBridge.NetworkObject.Spawn(true);
            }

            if (matchResultBridgePrefab != null && spawnedResultBridge == null)
            {
                spawnedResultBridge = Instantiate(matchResultBridgePrefab);
                spawnedResultBridge.NetworkObject.Spawn(true);
            }

            // Position already-connected Host player on spawn slot 0
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                AssignAndPositionPlayer(clientId);
            }

            if (giftSpawner != null)
            {
                giftSpawner.ServerStartForMap(mapLoader.ActiveMapMetadata, spawnedGiftBridge);
            }

            matchRemainingSeconds = matchDurationSeconds;
            matchActive = true;
            matchEnded = false;

            Debug.Log($"[LocalMapMatchHarness] Started local Host match | Map={mapLoader.ActiveMapId} | Mode={testGameMode}");
            return true;
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            AssignAndPositionPlayer(clientId);
        }

        private void AssignAndPositionPlayer(ulong clientId)
        {
            if (mapLoader == null || mapLoader.ActiveMapMetadata == null) return;

            if (!clientSlotMap.TryGetValue(clientId, out int slotIndex))
            {
                slotIndex = clientSlotMap.Count;
                clientSlotMap[clientId] = slotIndex;
            }

            PlayerTeam team = PlayerTeam.NONE;
            if (testGameMode == GameMode.TEAM_2V2)
            {
                team = (slotIndex % 2 == 0) ? PlayerTeam.TEAM_A : PlayerTeam.TEAM_B;
            }
            clientTeamMap[clientId] = team;
            giftSpawner?.RegisterPlayerTeam(clientId, team);

            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client) &&
                client.PlayerObject != null)
            {
                Transform spawn = mapLoader.ActiveMapMetadata.GetPlayerSpawn(slotIndex, team);
                TeleportPlayer(client.PlayerObject.gameObject, spawn.position, spawn.rotation);

                NetworkPlayerState state = client.PlayerObject.GetComponent<NetworkPlayerState>();
                if (state != null)
                {
                    state.IsAlive.Value = true;
                    state.ServerClearTemporaryEffects();
                }
            }
        }

        private void Update()
        {
            if (!matchActive || matchEnded) return;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            // Hazard fall recovery check for local host testing
            CheckPlayerFallRecovery();

            matchRemainingSeconds -= Time.deltaTime;
            if (matchRemainingSeconds <= 0f)
            {
                matchRemainingSeconds = 0f;
                EndLocalHostMatch();
            }
        }

        private void CheckPlayerFallRecovery()
        {
            if (mapLoader == null || mapLoader.ActiveMapMetadata == null) return;
            MapGameplayMetadata meta = mapLoader.ActiveMapMetadata;

            foreach (KeyValuePair<ulong, NetworkClient> kvp in NetworkManager.Singleton.ConnectedClients)
            {
                NetworkObject playerObj = kvp.Value.PlayerObject;
                if (playerObj == null) continue;

                if (meta.IsPointInHazard(playerObj.transform.position))
                {
                    int slot = clientSlotMap.TryGetValue(kvp.Key, out int s) ? s : 0;
                    PlayerTeam team = clientTeamMap.TryGetValue(kvp.Key, out PlayerTeam t) ? t : PlayerTeam.NONE;
                    Transform spawn = meta.GetPlayerSpawn(slot, team);
                    TeleportPlayer(playerObj.gameObject, spawn.position, spawn.rotation);
                }
            }
        }

        public MatchResultSnapshot EndLocalHostMatch()
        {
            matchActive = false;
            matchEnded = true;

            var results = new List<PlayerMatchResultSnapshot>();
            foreach (ulong clientId in clientSlotMap.Keys)
            {
                int score = giftSpawner != null ? giftSpawner.GetPlayerScore(clientId) : 0;
                PlayerTeam team = clientTeamMap.TryGetValue(clientId, out PlayerTeam t) ? t : PlayerTeam.NONE;
                results.Add(new PlayerMatchResultSnapshot(clientId, score, 1, $"Player_{clientId}", string.Empty, team));
            }

            results.Sort((a, b) => b.Score.CompareTo(a.Score));
            for (int i = 0; i < results.Count; i++)
            {
                PlayerMatchResultSnapshot r = results[i];
                results[i] = new PlayerMatchResultSnapshot(r.ClientId, r.Score, i + 1, r.PlayerId, r.AvatarId, r.PlayerTeam);
            }

            int teamAScore = giftSpawner != null ? giftSpawner.GetTeamScore(PlayerTeam.TEAM_A) : 0;
            int teamBScore = giftSpawner != null ? giftSpawner.GetTeamScore(PlayerTeam.TEAM_B) : 0;
            PlayerTeam winningTeam = PlayerTeam.NONE;
            if (testGameMode == GameMode.TEAM_2V2)
            {
                winningTeam = teamAScore >= teamBScore ? PlayerTeam.TEAM_A : PlayerTeam.TEAM_B;
            }

            var snapshot = new MatchResultSnapshot(testGameMode, results.ToArray(), teamAScore, teamBScore, winningTeam);

            if (spawnedResultBridge != null && spawnedResultBridge.IsSpawned)
            {
                foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
                {
                    spawnedResultBridge.SyncMatchResultRpc(snapshot, spawnedResultBridge.RpcTarget.Single(clientId, RpcTargetUse.Temp));
                }
            }

            Debug.Log($"[LocalMapMatchHarness] Match ended | Mode={testGameMode} | Players={results.Count} | TeamA={teamAScore} | TeamB={teamBScore}");
            return snapshot;
        }

        public void StopLocalHostMatch()
        {
            matchActive = false;
            giftSpawner?.ServerStopAndClear();

            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
                if (NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }
            }

            if (temporaryNetworkManager != null)
            {
                Destroy(temporaryNetworkManager.gameObject);
                temporaryNetworkManager = null;
            }

            spawnedGiftBridge = null;
            spawnedResultBridge = null;
            clientSlotMap.Clear();
            clientTeamMap.Clear();
        }

        private void EnsureLocalTestNetworkManager()
        {
            var nmObj = new GameObject("LocalTest_NetworkManager");
            var transport = nmObj.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", 7778);

            var nm = nmObj.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = localTestPlayerPrefab,
                EnableSceneManagement = false
            };

            if (localTestPrefabsList != null && localTestPrefabsList.PrefabList != null)
            {
                foreach (NetworkPrefab np in localTestPrefabsList.PrefabList)
                {
                    if (np != null && np.Prefab != null)
                        nm.NetworkConfig.Prefabs.Add(np);
                }
            }

            temporaryNetworkManager = nm;
            nm.SetSingleton();
            Debug.Log("[LocalMapMatchHarness] Created temporary LocalTest_NetworkManager for standalone GamePlay.unity host testing.");
        }

        private static void TeleportPlayer(GameObject playerObj, Vector3 position, Quaternion rotation)
        {
            CharacterController cc = playerObj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerObj.transform.SetPositionAndRotation(position, rotation);
            if (cc != null) cc.enabled = true;
        }

        private static bool HasCommandLineFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].Equals(flag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
