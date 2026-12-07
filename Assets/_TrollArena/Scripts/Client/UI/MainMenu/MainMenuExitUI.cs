
using TrollArena.Client.Audio;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TrollArena.Client.UI.MainMenu
{
    public class MainMenuExitUI : MonoBehaviour
    {
        [SerializeField] private Button exitButton;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private GameObject confirmPopup;

        private void Awake()
        {
            if (confirmPopup != null)
                confirmPopup.SetActive(false);
        }

        private void OnEnable()
        {
            exitButton.onClick.AddListener(ShowPopup);
            confirmButton.onClick.AddListener(ConfirmExit);
            cancelButton.onClick.AddListener(HidePopup);
        }

        private void OnDisable()
        {
            exitButton.onClick.RemoveListener(ShowPopup);
            confirmButton.onClick.RemoveListener(ConfirmExit);
            cancelButton.onClick.RemoveListener(HidePopup);
        }

        private void ShowPopup()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (confirmPopup != null)
            {
                confirmPopup.SetActive(true);
                confirmPopup.transform.SetAsLastSibling();
            }
        }

        private void HidePopup()
        {
            AudioManager.Instance?.PlayButtonClick();
            confirmPopup.SetActive(false);
        }

        private void ConfirmExit()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }

#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
