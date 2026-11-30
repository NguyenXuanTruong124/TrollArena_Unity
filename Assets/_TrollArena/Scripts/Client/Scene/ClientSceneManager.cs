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
            if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
            {
                Debug.LogWarning(
                    $"[CLIENT SCENE] {ROOM_MENU_SCENE} is already loaded."
                );
                return;
            }
            
            Debug.Log(
                $"[CLIENT SCENE] Loading {ROOM_MENU_SCENE}."
            );

            SceneManager.LoadSceneAsync(
                ROOM_MENU_SCENE,
                LoadSceneMode.Additive
            );
            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                SceneManager.UnloadSceneAsync(LOBBY_SCENE);
            } else if(SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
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

            UnityEngine.SceneManagement.Scene lobbyScene = SceneManager.GetSceneByName(LOBBY_SCENE);
            if (lobbyScene.isLoaded)
            {
                SceneManager.SetActiveScene(lobbyScene);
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

        public void ShowGameplay()
        {
            if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            {
                Debug.LogWarning(
                    $"[CLIENT SCENE] {GAMEPLAY_SCENE} is already loaded."
                );
                return;
            }

            Debug.Log(
                $"[CLIENT SCENE] Loading {GAMEPLAY_SCENE}."
            );

            StartCoroutine(ShowGameplayRoutine());
        }

        private IEnumerator ShowGameplayRoutine()
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
                GAMEPLAY_SCENE,
                LoadSceneMode.Additive
            );

            yield return loadOperation;

            UnityEngine.SceneManagement.Scene gameplayScene = SceneManager.GetSceneByName(GAMEPLAY_SCENE);
            if (gameplayScene.isLoaded)
            {
                SceneManager.SetActiveScene(gameplayScene);
            }

            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(LOBBY_SCENE);
            }
            else if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ROOM_MENU_SCENE);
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

                        // Nếu là item, pickup, gift, trap, bomb, floating text
                        if (nameLower.Contains("pickup") ||
                            nameLower.Contains("gift") ||
                            nameLower.Contains("trap") ||
                            nameLower.Contains("bomb") ||
                            nameLower.Contains("floating text") ||
                            nameLower.Contains("thunder") ||
                            nameLower.Contains("banana") ||
                            nameLower.Contains("glove") ||
                            nameLower.Contains("buff") ||
                            nameLower.Contains("vfx"))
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

                // 2. Tắt tất cả các NetworkWorldItem hoặc NetworkScoringGift còn sót lại trên toàn bộ Hierarchy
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
