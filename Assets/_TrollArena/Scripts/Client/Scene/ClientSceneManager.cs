using System.Collections;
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

            AsyncOperation op = SceneManager.LoadSceneAsync(
                ROOM_MENU_SCENE,
                LoadSceneMode.Additive
            );

            op.completed += _ =>
            {
                isLoadingRoomMenu = false;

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
            };

            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                SceneManager.UnloadSceneAsync(LOBBY_SCENE);
            }
            else if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            {
                SceneManager.UnloadSceneAsync(GAMEPLAY_SCENE);
            }

            CleanupOrphanedGameplayObjects();
        }

        public void ShowLobby()
        {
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

                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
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
                yield return SceneManager.UnloadSceneAsync(ROOM_MENU_SCENE);
            }

            if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(GAMEPLAY_SCENE);
            }

            CleanupOrphanedGameplayObjects();

            isLoadingLobby = false;
        }

        private bool isLoadingGameplay;

        public void ShowGameplay()
        {
            if (isLoadingGameplay)
            {
                return;
            }

            StartCoroutine(ShowGameplayRoutine());
        }

        private IEnumerator ShowGameplayRoutine()
        {
            isLoadingGameplay = true;

            UnityEngine.SceneManagement.Scene gameplayScene = SceneManager.GetSceneByName(GAMEPLAY_SCENE);
            if (!gameplayScene.isLoaded)
            {
                Debug.Log($"[CLIENT SCENE] Loading {GAMEPLAY_SCENE}.");

                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
                    GAMEPLAY_SCENE,
                    LoadSceneMode.Additive
                );

                if (loadOperation != null)
                {
                    yield return loadOperation;
                }

                gameplayScene = SceneManager.GetSceneByName(GAMEPLAY_SCENE);
            }
            else
            {
                Debug.LogWarning($"[CLIENT SCENE] {GAMEPLAY_SCENE} is already loaded. Ensuring Menu/Lobby scenes are unloaded.");
            }

            if (gameplayScene.isLoaded)
            {
                SceneManager.SetActiveScene(gameplayScene);
            }

            // Luôn dỡ sạch cả Lobby và RoomMenu (không dùng else if để tránh kẹt UI RoomMenu đè lên Gameplay)
            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(LOBBY_SCENE);
            }

            if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ROOM_MENU_SCENE);
            }

            isLoadingGameplay = false;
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
    }
}
