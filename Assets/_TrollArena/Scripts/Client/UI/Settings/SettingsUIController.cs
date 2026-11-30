using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TrollArena.Client.Audio;
using TrollArena.Client.Scene;
using TrollArena.Shared.Room;

namespace TrollArena.Client.UI.Settings
{
    /// <summary>
    /// Điều khiển bảng cài đặt Settings (Âm thanh BGM, SFX và Nút Leave Match)
    /// Hỗ trợ cả 2 Scene: Menu và GamePlay qua thiết lập Inspector
    /// </summary>
    public class SettingsUIController : MonoBehaviour
    {
        [Header("Scene Mode")]
        [Tooltip("Tích chọn [x] nếu script này nằm ở Scene GamePlay (bật ESC, mở con trỏ chuột và nút Leave Match)")]
        [SerializeField] private bool isInGame = false;

        [Header("Panel & Buttons")]
        [Tooltip("Kéo GameObject Setting_panel vào đây")]
        [SerializeField] private GameObject settingPanel;

        [Tooltip("Kéo nút mở setting (Setting_Button hoặc Button_Setting) vào đây")]
        [SerializeField] private Button openSettingButton;

        [Tooltip("Kéo nút đóng Button_Close (nút X) vào đây")]
        [SerializeField] private Button closeButton;

        [Header("BGM Volume Controls")]
        [Tooltip("Kéo Image BarFill của BGM vào đây (Image Type: Filled)")]
        [SerializeField] private Image bgmBarFill;

        [Tooltip("Kéo Boder_BG của BGM vào đây (khu vực bấm/kéo để chỉnh âm thanh)")]
        [SerializeField] private RectTransform bgmTouchArea;

        [Header("SFX Volume Controls")]
        [Tooltip("Kéo Image BarFill của SFX vào đây (Image Type: Filled)")]
        [SerializeField] private Image sfxBarFill;

        [Tooltip("Kéo Boder_BG của SFX vào đây (khu vực bấm/kéo để chỉnh âm thanh)")]
        [SerializeField] private RectTransform sfxTouchArea;

        [Header("InGame Only Controls")]
        [Tooltip("Kéo Button_LeaveMatch vào đây (ở Scene Menu để trống)")]
        [SerializeField] private Button leaveMatchButton;

        [Tooltip("Kéo InGameUI (có chứa GameCursorController) vào đây (ở Scene Menu để trống)")]
        [SerializeField] private GameCursorController cursorController;

        private void Awake()
        {
            if (isInGame)
            {
                if (cursorController == null)
                {
                    cursorController = FindFirstObjectByType<GameCursorController>();
                }
                if (cursorController != null)
                {
                    cursorController.RegisterSettings(this);
                }
            }

            SetupButtons();
            SetupTouchAreas();
        }

        private void Start()
        {
            // Ban đầu đóng bảng Setting lại
            if (settingPanel != null)
            {
                settingPanel.SetActive(false);
            }

            // Nếu ở Menu thì ẩn nút Leave Match đi (phòng trường hợp người dùng copy nguyên panel sang)
            if (!isInGame && leaveMatchButton != null)
            {
                leaveMatchButton.gameObject.SetActive(false);
            }

            UpdateVisuals();
        }

        private void OnEnable()
        {
            UpdateVisuals();
        }

        private void Update()
        {
            // Khi bảng Setting đang mở, bấm ESC sẽ đóng bảng lại
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseSetting();
            }
        }

        private void SetupButtons()
        {
            if (openSettingButton != null)
            {
                openSettingButton.onClick.RemoveListener(ToggleSetting);
                openSettingButton.onClick.AddListener(ToggleSetting);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseSetting);
                closeButton.onClick.AddListener(CloseSetting);
            }

            if (leaveMatchButton != null && isInGame)
            {
                leaveMatchButton.onClick.RemoveListener(HandleLeaveMatch);
                leaveMatchButton.onClick.AddListener(HandleLeaveMatch);
            }
        }

        private void SetupTouchAreas()
        {
            if (bgmTouchArea != null)
            {
                AttachDragger(bgmTouchArea.gameObject, OnBGMChanged);
            }
            if (bgmBarFill != null && bgmBarFill.rectTransform != bgmTouchArea)
            {
                AttachDragger(bgmBarFill.gameObject, OnBGMChanged);
            }

            if (sfxTouchArea != null)
            {
                AttachDragger(sfxTouchArea.gameObject, OnSFXChanged);
            }
            if (sfxBarFill != null && sfxBarFill.rectTransform != sfxTouchArea)
            {
                AttachDragger(sfxBarFill.gameObject, OnSFXChanged);
            }
        }

        private void AttachDragger(GameObject target, Action<float> callback)
        {
            if (target == null) return;
            var dragger = target.GetComponent<UIFilledBarDragger>();
            if (dragger == null)
            {
                dragger = target.AddComponent<UIFilledBarDragger>();
            }
            dragger.Init(callback);
        }

        public void OpenSetting()
        {
            if (settingPanel != null)
            {
                settingPanel.SetActive(true);
            }

            UpdateVisuals();

            // Mở khóa chuột trong GamePlay
            if (isInGame && cursorController != null)
            {
                cursorController.SetSettingsShowing(true);
            }
        }

        public void CloseSetting()
        {
            if (settingPanel != null)
            {
                settingPanel.SetActive(false);
            }

            // Khóa chuột lại trong GamePlay
            if (isInGame && cursorController != null)
            {
                cursorController.SetSettingsShowing(false);
            }
        }

        public void ToggleSetting()
        {
            bool isOpen = settingPanel != null && settingPanel.activeSelf;
            if (isOpen)
            {
                CloseSetting();
            }
            else
            {
                OpenSetting();
            }
        }

        private void OnBGMChanged(float normalizedValue)
        {
            normalizedValue = Mathf.Clamp01(normalizedValue);
            if (bgmBarFill != null)
            {
                bgmBarFill.fillAmount = normalizedValue;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.MusicVolume = normalizedValue;
            }
            else
            {
                PlayerPrefs.SetFloat("TrollArena_MusicVolume", normalizedValue);
                PlayerPrefs.Save();
            }
        }

        private void OnSFXChanged(float normalizedValue)
        {
            normalizedValue = Mathf.Clamp01(normalizedValue);
            if (sfxBarFill != null)
            {
                sfxBarFill.fillAmount = normalizedValue;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SFXVolume = normalizedValue;
            }
            else
            {
                PlayerPrefs.SetFloat("TrollArena_SFXVolume", normalizedValue);
                PlayerPrefs.Save();
            }
        }

        public void UpdateVisuals()
        {
            float musicVol = AudioManager.Instance != null
                ? AudioManager.Instance.MusicVolume
                : PlayerPrefs.GetFloat("TrollArena_MusicVolume", 0.5f);

            float sfxVol = AudioManager.Instance != null
                ? AudioManager.Instance.SFXVolume
                : PlayerPrefs.GetFloat("TrollArena_SFXVolume", 1f);

            if (bgmBarFill != null)
            {
                bgmBarFill.fillAmount = musicVol;
            }

            if (sfxBarFill != null)
            {
                sfxBarFill.fillAmount = sfxVol;
            }
        }

        private void HandleLeaveMatch()
        {
            Debug.Log("[SETTINGS] Người chơi bấm Leave Match. Đang thoát trận...");

            if (leaveMatchButton != null)
            {
                leaveMatchButton.interactable = false;
            }

            // Giải phóng khóa chuột trước khi chuyển scene
            if (cursorController != null)
            {
                cursorController.SetSettingsShowing(false);
                cursorController.UnlockCursor();
            }

            StartCoroutine(LeaveMatchRoutine());
        }

        private System.Collections.IEnumerator LeaveMatchRoutine()
        {
            bool hasLeft = false;
            Action onRoomLeft = () => { hasLeft = true; };

            if (RoomClientController.Instance != null)
            {
                RoomClientController.Instance.RoomLeft += onRoomLeft;
                RoomClientController.Instance.LeaveRoom();
            }

            float timer = 0f;
            while (!hasLeft && timer < 1.5f)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }

            if (RoomClientController.Instance != null)
            {
                RoomClientController.Instance.RoomLeft -= onRoomLeft;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMenuMusic();
            }

            // Nếu MatchResultUI đã xử lý RoomLeft và đang tải/đã tải RoomMenu thì không gọi đè nữa
            if (!UnityEngine.SceneManagement.SceneManager.GetSceneByName("RoomMenu").isLoaded)
            {
                ClientSceneManager.Instance?.ShowRoomMenu();
            }
        }

        private void OnDestroy()
        {
            if (openSettingButton != null) openSettingButton.onClick.RemoveListener(ToggleSetting);
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseSetting);
            if (leaveMatchButton != null) leaveMatchButton.onClick.RemoveListener(HandleLeaveMatch);
            if (cursorController != null) cursorController.RegisterSettings(null);
        }
    }

    /// <summary>
    /// Component phụ tự động bắt sự kiện Click và Kéo rê chuột trên thanh âm lượng
    /// </summary>
    public class UIFilledBarDragger : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private Action<float> onValueChanged;
        private RectTransform rectTransform;

        public void Init(Action<float> callback)
        {
            rectTransform = GetComponent<RectTransform>();
            onValueChanged = callback;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            CalculateAndTrigger(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            CalculateAndTrigger(eventData);
        }

        private void CalculateAndTrigger(PointerEventData eventData)
        {
            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }

            if (rectTransform != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                float normalized = Mathf.Clamp01((localPoint.x - rectTransform.rect.xMin) / rectTransform.rect.width);
                onValueChanged?.Invoke(normalized);
            }
        }
    }
}
