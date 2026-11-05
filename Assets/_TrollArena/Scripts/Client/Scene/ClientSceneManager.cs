using System.Collections;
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
        }

        public void ShowLobby()
        {
            if (isLoadingLobby)
                return;
            StartCoroutine(ShowLobbyRoutine());
            //if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            //{
            //    Debug.LogWarning(
            //        $"[CLIENT SCENE] {LOBBY_SCENE} is already loaded."
            //    );
            //    return;
            //}

            //Debug.Log(
            //    $"[CLIENT SCENE] Loading {LOBBY_SCENE}."
            //);

            //SceneManager.LoadSceneAsync(
            //    LOBBY_SCENE,
            //    LoadSceneMode.Additive
            //);
            //if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
            //{
            //    SceneManager.UnloadSceneAsync(ROOM_MENU_SCENE);
            //}
            //if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            //{
            //    SceneManager.UnloadSceneAsync(GAMEPLAY_SCENE);
            //}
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

            if (SceneManager.GetSceneByName(ROOM_MENU_SCENE).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ROOM_MENU_SCENE);
            }

            if (SceneManager.GetSceneByName(GAMEPLAY_SCENE).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(GAMEPLAY_SCENE);
            }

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

            SceneManager.LoadSceneAsync(
                GAMEPLAY_SCENE,
                LoadSceneMode.Additive
            );

            if (SceneManager.GetSceneByName(LOBBY_SCENE).isLoaded)
            {
                SceneManager.UnloadSceneAsync(LOBBY_SCENE);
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
    }
}
