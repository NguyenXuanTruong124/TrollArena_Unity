using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Audio;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TrollArena.Client.UI.Common
{
    public class HowToPlayUIController : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panelRoot;

        [Header("Buttons")]
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;

        [Header("Options")]
        [SerializeField] private bool closeOnEscape = true;

        private bool isInitialized;

        private void Awake()
        {
            InitializeIfNeeded();

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (openButton != null) openButton.onClick.RemoveListener(OpenPanel);
            if (closeButton != null) closeButton.onClick.RemoveListener(ClosePanel);
        }

        private void Update()
        {
            if (!closeOnEscape || panelRoot == null || !panelRoot.activeSelf)
                return;

            bool escapePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                escapePressed = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape))
                escapePressed = true;
#endif
            if (escapePressed)
            {
                ClosePanel();
            }
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;
            isInitialized = true;

            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            // Auto-find Button_tutorial under Canvas/RoomMenuPanel/Button_group if not assigned
            if (openButton == null && transform.parent != null)
            {
                Transform tutorialBtn = transform.parent.Find("RoomMenuPanel/Button_group/Button_tutorial");
                if (tutorialBtn != null)
                {
                    openButton = tutorialBtn.GetComponent<Button>();
                }
            }

            // Auto-find Close_Button inside HowtoplayPanel if not assigned
            if (closeButton == null)
            {
                foreach (Button btn in GetComponentsInChildren<Button>(true))
                {
                    if (btn.name == "Close_Button" || btn.name == "CloseButton")
                    {
                        closeButton = btn;
                        break;
                    }
                }
            }

            if (openButton != null)
            {
                openButton.onClick.RemoveListener(OpenPanel);
                openButton.onClick.AddListener(OpenPanel);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(ClosePanel);
                closeButton.onClick.AddListener(ClosePanel);
            }
        }

        public void OpenPanel()
        {
            InitializeIfNeeded();

            if (panelRoot == null) return;

            bool wasActive = panelRoot.activeSelf;
            panelRoot.SetActive(true);

            RectTransform rt = panelRoot.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = Vector2.zero;
            }

            panelRoot.transform.SetAsLastSibling();

            if (!wasActive)
            {
                AudioManager.Instance?.PlayPanelOpen();
            }
        }

        public void ClosePanel()
        {
            if (panelRoot == null || !panelRoot.activeSelf) return;

            panelRoot.SetActive(false);
            AudioManager.Instance?.PlayPanelClose();
        }

        public void TogglePanel()
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                ClosePanel();
            }
            else
            {
                OpenPanel();
            }
        }
    }
}
