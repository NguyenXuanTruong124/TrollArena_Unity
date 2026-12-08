using System.Collections;
using TrollArena.Client.Network;
using TrollArena.Shared.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrollArena.Client.Scene
{
    public class ClientSceneManager : MonoBehaviour
    {
        private static ClientSceneManager instance;
        private bool isLoadingLobby;
        private bool isLoadingRoomMenu;
        public static ClientSceneManager Instance => instance;
        private const string ROOM_MENU_SCENE = "RoomMenu";
        private const string LOBBY_SCENE = "Lobby";
        private const string GAMEPLAY_SCENE = "Gameplay";
        private const string TEST_SCENE = "TestScene";
        private int diagnosticNextRoute;
        private readonly System.Collections.Generic.Dictionary<int, string> diagnosticPending = new();
        private bool isLoadingGameplay;
        public string DiagnosticSceneState
        {
            get
            {
                string loaded = "";
                for (int i = 0; i < SceneManager.sceneCount; i++)
                { var scene = SceneManager.GetSceneAt(i); loaded += scene.name + ":" + scene.isLoaded + ","; }
                return $"Active={SceneManager.GetActiveScene().name} | Loaded={loaded} | Pending={string.Join(",", diagnosticPending.Values)} | LoadingLobby={isLoadingLobby} | LoadingMenu={isLoadingRoomMenu}";
            }
        }
        private void DiagnosticRoute(string detail) => TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent("SCENE_ROUTE", detail + " | " + DiagnosticSceneState);
        private AsyncOperation DiagnosticLoad(string scene, LoadSceneMode mode)
        {
            var operation = SceneManager.LoadSceneAsync(scene, mode);
            DiagnosticObserve(operation, "Load:" + scene);
            return operation;
        }
        private AsyncOperation DiagnosticUnload(string scene)
        {
            var operation = SceneManager.UnloadSceneAsync(scene);
            DiagnosticObserve(operation, "Unload:" + scene);
            return operation;
        }
        private void DiagnosticObserve(AsyncOperation operation, string description)
        {
            int id = ++diagnosticNextRoute;
            if (operation == null) { DiagnosticRoute($"Operation={id} | Request={description} | Phase=NullOperation"); return; }
            diagnosticPending[id] = description;
            DiagnosticRoute($"Operation={id} | Request={description} | Phase=Start");
            operation.completed += _ =>
            {
                diagnosticPending.Remove(id);
                DiagnosticRoute($"Operation={id} | Request={description} | Phase=Completed");
            };
        }

        private void Awake()
        {
            if(instance != null && instance != this)
            {
                Destroy(this);
                return;
            }
            instance = this;
        }

        public void ShowRoomMenu()
        {
            if (IsReconnectInProgress())
            {
                Debug.LogWarning(
                    "[RECONNECT-SCENE] ShowRoomMenu blocked during reconnect"
                );

                return;
            }
            DiagnosticRoute("Request=RoomMenu | Phase=RouteRequested");
            if (isLoadingRoomMenu || SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
            {
                Debug.LogWarning(
                    $"[CLIENT SCENE] {ROOM_MENU_SCENE} is already loading or loaded."
                );
                return;
            }

            isLoadingRoomMenu = true;

            Debug.Log(
                $"[CLIENT SCENE] Loading {ROOM_MENU_SCENE}."
            );

            AsyncOperation op = DiagnosticLoad(
                ROOM_MENU_SCENE,
                LoadSceneMode.Additive
            );

            op.completed += _ =>
            {
                isLoadingRoomMenu = false;
                if (IsReconnectInProgress())
                {
                    Debug.LogWarning(
                        "[RECONNECT-SCENE] Stale RoomMenu callback ignored"
                    );

                    return;
                }
                // Luôn giữ Bootstrap làm Active Scene để các đối tượng mạng không bị hủy khi nạp/dỡ Menu và Lobby
                UnityEngine.SceneManagement.Scene bootstrapScene = SceneManager.GetSceneByName("Bootstrap");
                if (bootstrapScene.isLoaded)
                {
                    SceneManager.SetActiveScene(bootstrapScene);
                }

                // Đảm bảo mở khóa chuột khi trở lại Menu
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                // Kích hoạt lại EventSystem nếu bị tắt trong quá trình chuyển cảnh
                var es = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);
                if (es != null && !es.gameObject.activeSelf)
                {
                    es.gameObject.SetActive(true);
                    es.enabled = true;
                }

                // Dọn dẹp triệt để các đối tượng 3D của trận đấu để không lọt vào màn hình Menu
                CleanupOrphanedGameplayObjects();
                DiagnosticRoute("Request=RoomMenu | Phase=RouteCompleted");
            };

            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                DiagnosticUnload(LOBBY_SCENE);
            }
            else if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            {
                DiagnosticUnload(GAMEPLAY_SCENE);
            }

            CleanupOrphanedGameplayObjects();
        }

        public void ShowLobby()
        {
            DiagnosticRoute("Request=Lobby | Phase=RouteRequested");
            if (isLoadingLobby)
                return;
            StartCoroutine(ShowLobbyRoutine());
        }

        private IEnumerator ShowLobbyRoutine()
        {
            isLoadingLobby = true;

            if (!SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                Debug.Log($"[CLIENT SCENE] Loading {LOBBY_SCENE}.");

                AsyncOperation loadOperation = DiagnosticLoad(
                    LOBBY_SCENE,
                    LoadSceneMode.Additive
                );

                yield return loadOperation;
            }

            UnityEngine.SceneManagement.Scene bootstrapScene = SceneManager.GetSceneByName("Bootstrap");
            if (bootstrapScene.isLoaded)
            {
                SceneManager.SetActiveScene(bootstrapScene);
            }
            else
            {
                UnityEngine.SceneManagement.Scene lobbyScene = SceneManager.GetSceneByName(LOBBY_SCENE);
                if (lobbyScene.isLoaded)
                {
                    SceneManager.SetActiveScene(lobbyScene);
                }
            }

            if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
            {
                yield return DiagnosticUnload(ROOM_MENU_SCENE);
            }

            if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            {
                yield return DiagnosticUnload(GAMEPLAY_SCENE);
            }

            CleanupOrphanedGameplayObjects();

            isLoadingLobby = false;
            DiagnosticRoute("Request=Lobby | Phase=RouteCompleted");
        }

        

        public void ShowGameplay()
        {
            DiagnosticRoute("Request=Gameplay | Phase=RouteRequested");
            if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            if (isLoadingGameplay)
            {
                return;
            }

            StartCoroutine(ShowGameplayRoutine());
        }

        //        private IEnumerator ShowGameplayRoutine()
        //        {
        //<<<<<<< HEAD
        //            AsyncOperation loadOperation = DiagnosticLoad(
        //                GAMEPLAY_SCENE,
        //                LoadSceneMode.Additive
        //            );

        //            yield return loadOperation;
        //=======
        //            isLoadingGameplay = true;
        //>>>>>>> develop

        //            UnityEngine.SceneManagement.Scene gameplayScene = SceneManager.GetSceneByName(GAMEPLAY_SCENE);
        //            if (!gameplayScene.isLoaded)
        //            {
        //                Debug.Log($"[CLIENT SCENE] Loading {GAMEPLAY_SCENE}.");

        //                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
        //                    GAMEPLAY_SCENE,
        //                    LoadSceneMode.Additive
        //                );

        //                if (loadOperation != null)
        //                {
        //                    yield return loadOperation;
        //                }

        //                gameplayScene = SceneManager.GetSceneByName(GAMEPLAY_SCENE);
        //            }
        //            else
        //            {
        //                Debug.LogWarning($"[CLIENT SCENE] {GAMEPLAY_SCENE} is already loaded. Ensuring Menu/Lobby scenes are unloaded.");
        //            }

        //            if (gameplayScene.isLoaded)
        //            {
        //                SceneManager.SetActiveScene(gameplayScene);
        //            }

        //            // Luôn dỡ sạch cả Lobby và RoomMenu (không dùng else if để tránh kẹt UI RoomMenu đè lên Gameplay)
        //            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
        //            {
        //                yield return DiagnosticUnload(LOBBY_SCENE);
        //            }

        //            if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
        //            {
        //                yield return DiagnosticUnload(ROOM_MENU_SCENE);
        //            }
        //<<<<<<< HEAD
        //            DiagnosticRoute("Request=Gameplay | Phase=RouteCompleted");
        //=======

        //            isLoadingGameplay = false;
        //>>>>>>> develop
        //        }
        private IEnumerator ShowGameplayRoutine()
        {
            isLoadingGameplay = true;

            try
            {
                UnityEngine.SceneManagement.Scene gameplayScene =
                    SceneManager.GetSceneByName(GAMEPLAY_SCENE);

                if (!gameplayScene.isLoaded)
                {
                    Debug.Log(
                        $"[CLIENT SCENE] Loading {GAMEPLAY_SCENE}."
                    );

                    AsyncOperation loadOperation = DiagnosticLoad(
                        GAMEPLAY_SCENE,
                        LoadSceneMode.Additive
                    );

                    if (loadOperation != null)
                    {
                        yield return loadOperation;
                    }

                    gameplayScene =
                        SceneManager.GetSceneByName(GAMEPLAY_SCENE);
                }
                else
                {
                    Debug.Log(
                        $"[CLIENT SCENE] {GAMEPLAY_SCENE} is already loaded."
                    );
                }

                if (!gameplayScene.isLoaded)
                {
                    Debug.LogError(
                        "[CLIENT SCENE] Failed to load Gameplay."
                    );

                    yield break;
                }

                SceneManager.SetActiveScene(gameplayScene);

                // Unload Lobby.
                if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
                {
                    yield return DiagnosticUnload(LOBBY_SCENE);
                }

                // Unload RoomMenu independently.
                if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
                {
                    yield return DiagnosticUnload(ROOM_MENU_SCENE);
                }

                DiagnosticRoute(
                    "Request=Gameplay | Phase=RouteCompleted"
                );
            }
            finally
            {
                isLoadingGameplay = false;
            }
        }

        public void ShowTestScene()
        {
            if (SceneManager.GetSceneByName(TEST_SCENE).isLoaded)
            {
                Debug.LogWarning(
                    $"[CLIENT SCENE] {TEST_SCENE} is already loaded."
                );
                return;
            }

            Debug.Log(
                $"[CLIENT SCENE] Loading {TEST_SCENE}."
            );

            SceneManager.LoadSceneAsync(
                TEST_SCENE,
                LoadSceneMode.Additive
            );

            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                SceneManager.UnloadSceneAsync(LOBBY_SCENE);
            }
        }

        public void CleanupOrphanedGameplayObjects()
        {
            if (IsReconnectInProgress())
            {
                Debug.LogWarning(
                    "[RECONNECT-SCENE] Gameplay cleanup skipped during reconnect"
                );

                return;
            }
            try
            {
                // 1. Quét scene Bootstrap và ẩn / hủy các object gameplay bị vương vãi
                UnityEngine.SceneManagement.Scene bootstrapScene = SceneManager.GetSceneByName("Bootstrap");
                if (bootstrapScene.isLoaded)
                {
                    GameObject[] rootObjects = bootstrapScene.GetRootGameObjects();
                    foreach (GameObject go in rootObjects)
                    {
                        if (go == null) continue;
                        if (go.GetComponent<CombatVfxNetwork>() != null)
                        {
                            Debug.Log(
                                $"[CLEANUP] Protected Combat VFX: {go.name}"
                            );

                            continue;
                        }
                        string nameLower = go.name.ToLower();

                        // Không động vào các component hệ thống của Bootstrap
                        if (nameLower.Contains("networkmanager") ||
                            nameLower.Contains("audiomanager") ||
                            nameLower.Contains("clientscenemanager") ||
                            nameLower.Contains("bootstrap") ||
                            nameLower.Contains("eventsystem") ||
                            nameLower.Contains("networktimeprovider") ||
                            nameLower.Contains("roomclientsystem") ||
                            nameLower.Contains("camera") ||
                            nameLower.Contains("light"))
                        {
                            continue;
                        }

                        // Nếu là item, pickup, gift, trap, bomb, floating text, player, shield, health, speedup
                        if (nameLower.Contains("pickup") ||
                            nameLower.Contains("gift") ||
                            nameLower.Contains("trap") ||
                            nameLower.Contains("bomb") ||
                            nameLower.Contains("floating text") ||
                            nameLower.Contains("thunder") ||
                            nameLower.Contains("banana") ||
                            nameLower.Contains("glove") ||
                            nameLower.Contains("buff") ||
                            nameLower.Contains("vfx") ||
                            nameLower.Contains("player") ||
                            nameLower.Contains("shield") ||
                            nameLower.Contains("health") ||
                            nameLower.Contains("speedup") ||
                            nameLower.Contains("icegun"))
                        {
                            Unity.Netcode.NetworkObject netObj = go.GetComponent<Unity.Netcode.NetworkObject>();
                            if (netObj != null && netObj.IsSpawned)
                            {
                                go.SetActive(false);
                            }
                            else
                            {
                                Destroy(go);
                            }
                        }
                    }
                }

                // 2. Tắt tất cả các NetworkPlayerState còn sót lại trên toàn bộ Hierarchy
                var allPlayers = FindObjectsByType<TrollArena.Shared.Player.NetworkPlayerState>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var p in allPlayers)
                {
                    if (p != null && p.gameObject != null)
                    {
                        p.gameObject.SetActive(false);
                    }
                }

                // 3. Tắt tất cả các NetworkWorldItem hoặc NetworkScoringGift còn sót lại trên toàn bộ Hierarchy
                var worldItems = FindObjectsByType<TrollArena.Shared.Item.NetworkWorldItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var item in worldItems)
                {
                    if (item != null && item.gameObject != null)
                    {
                        item.gameObject.SetActive(false);
                    }
                }

                var scoringGifts = FindObjectsByType<TrollArena.Shared.Gift.NetworkScoringGift>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var gift in scoringGifts)
                {
                    if (gift != null && gift.gameObject != null)
                    {
                        gift.gameObject.SetActive(false);
                    }
                }

                var traps = FindObjectsByType<TrollArena.Shared.Item.NetworkTrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var trap in traps)
                {
                    if (trap != null && trap.gameObject != null)
                    {
                        trap.gameObject.SetActive(false);
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[CLIENT SCENE] Cleanup error: {ex.Message}");
            }
        }
        private bool IsReconnectInProgress()
        {
            var reconnect = ClientReconnectManager.Instance;

            if (reconnect == null || reconnect.Context == null)
                return false;

            return reconnect.State == ClientReconnectState.Disconnected ||
                   reconnect.State == ClientReconnectState.Reconnecting ||
                   reconnect.State == ClientReconnectState.WaitingToRetry ||
                   reconnect.State == ClientReconnectState.Synchronizing;
        }
    }
}
