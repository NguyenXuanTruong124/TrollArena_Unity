using System;
using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Chat;
using TrollArena.Client.Scene;
using TrollArena.Shared.Room;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

        [Tooltip("Kéo Boder_BG hoặc Touch Area của BGM vào đây (khu vực bấm/kéo để chỉnh âm thanh)")]
        [SerializeField] private RectTransform bgmTouchArea;

        [Tooltip("Kéo đầu nút tròn (Handle) của BGM vào đây")]
        [SerializeField] private RectTransform bgmHandle;

        [Header("SFX Volume Controls")]
        [Tooltip("Kéo Image BarFill của SFX vào đây (Image Type: Filled)")]
        [SerializeField] private Image sfxBarFill;

        [Tooltip("Kéo Boder_BG hoặc Touch Area của SFX vào đây (khu vực bấm/kéo để chỉnh âm thanh)")]
        [SerializeField] private RectTransform sfxTouchArea;

        [Tooltip("Kéo đầu nút tròn (Handle) của SFX vào đây")]
        [SerializeField] private RectTransform sfxHandle;

        [Header("Handle Visual Settings")]
        [Tooltip("Khoảng đệm 2 đầu (px) để đầu nút không nhô quá mép thanh ở mốc 0% và 100%")]
        [SerializeField] private float handleHorizontalPadding = 0f;

        [Tooltip("Tỉ lệ phóng to nhẹ của đầu nút khi đang nhấn giữ kéo (1 = không phóng to)")]
        [SerializeField] private float handleDragScale = 1.15f;

        [Header("InGame Only Controls")]
        [Tooltip("Kéo Button_LeaveMatch vào đây (ở Scene Menu để trống)")]
        [SerializeField] private Button leaveMatchButton;

        [Tooltip("Kéo InGameUI (có chứa GameCursorController) vào đây (ở Scene Menu để trống)")]
        [SerializeField] private GameCursorController cursorController;

        [Tooltip("Text hiển thị mã phòng hiện tại trong trận (tự tìm Room_Code nếu để trống)")]
        [SerializeField] private TMP_Text roomCodeText;

        private bool roomCodeStyled;

        private Vector3 bgmHandleBaseScale = Vector3.one;
        private Vector3 sfxHandleBaseScale = Vector3.one;
        public bool IsSettingsShowing => settingPanel != null && settingPanel.activeSelf;
        private void Awake()
        {
            if (bgmHandle != null && bgmHandle.localScale != Vector3.zero)
            {
                bgmHandleBaseScale = bgmHandle.localScale;
            }
            if (sfxHandle != null && sfxHandle.localScale != Vector3.zero)
            {
                sfxHandleBaseScale = sfxHandle.localScale;
            }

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

        private void OnDisable()
        {
            ResetHandleScales();
        }

        private void Update()
        {
            // Khi bảng Setting đang mở, bấm ESC sẽ đóng bảng lại
            if (ClientChatInputLock.IsInputBlocked) return;
            if (settingPanel == null || !settingPanel.activeSelf) return;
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
            RectTransform bgmRef = bgmBarFill != null ? bgmBarFill.rectTransform : bgmTouchArea;
            if (bgmTouchArea != null)
            {
                AttachDragger(bgmTouchArea.gameObject, OnBGMChanged, bgmRef, OnBGMDragStateChanged);
            }
            if (bgmBarFill != null && bgmBarFill.rectTransform != bgmTouchArea)
            {
                AttachDragger(bgmBarFill.gameObject, OnBGMChanged, bgmRef, OnBGMDragStateChanged);
            }
            if (bgmHandle != null && bgmHandle != bgmTouchArea && (bgmBarFill == null || bgmHandle != bgmBarFill.rectTransform))
            {
                AttachDragger(bgmHandle.gameObject, OnBGMChanged, bgmRef, OnBGMDragStateChanged);
            }

            RectTransform sfxRef = sfxBarFill != null ? sfxBarFill.rectTransform : sfxTouchArea;
            if (sfxTouchArea != null)
            {
                AttachDragger(sfxTouchArea.gameObject, OnSFXChanged, sfxRef, OnSFXDragStateChanged);
            }
            if (sfxBarFill != null && sfxBarFill.rectTransform != sfxTouchArea)
            {
                AttachDragger(sfxBarFill.gameObject, OnSFXChanged, sfxRef, OnSFXDragStateChanged);
            }
            if (sfxHandle != null && sfxHandle != sfxTouchArea && (sfxBarFill == null || sfxHandle != sfxBarFill.rectTransform))
            {
                AttachDragger(sfxHandle.gameObject, OnSFXChanged, sfxRef, OnSFXDragStateChanged);
            }
        }

        private void AttachDragger(GameObject target, Action<float> callback, RectTransform referenceRect, Action<bool> dragStateCallback)
        {
            if (target == null) return;
            var dragger = target.GetComponent<UIFilledBarDragger>();
            if (dragger == null)
            {
                dragger = target.AddComponent<UIFilledBarDragger>();
            }
            dragger.Init(callback, referenceRect, dragStateCallback);
        }

        public void OpenSetting()
        {
            if (ClientChatInputLock.IsInputBlocked) return;
            AudioManager.Instance?.PlayPanelOpen();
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
            AudioManager.Instance?.PlayPanelClose();
            ResetHandleScales();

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
            UpdateHandlePosition(bgmHandle, bgmBarFill, bgmTouchArea, normalizedValue);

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
            UpdateHandlePosition(sfxHandle, sfxBarFill, sfxTouchArea, normalizedValue);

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

        private void OnBGMDragStateChanged(bool isDragging)
        {
            SetHandleDragVisual(bgmHandle, bgmHandleBaseScale, isDragging);
        }

        private void OnSFXDragStateChanged(bool isDragging)
        {
            SetHandleDragVisual(sfxHandle, sfxHandleBaseScale, isDragging);
        }

        private void SetHandleDragVisual(RectTransform handle, Vector3 baseScale, bool isDragging)
        {
            if (handle == null) return;
            float scaleMultiplier = isDragging ? Mathf.Max(0.1f, handleDragScale) : 1f;
            handle.localScale = baseScale * scaleMultiplier;
        }

        private void ResetHandleScales()
        {
            if (bgmHandle != null) bgmHandle.localScale = bgmHandleBaseScale;
            if (sfxHandle != null) sfxHandle.localScale = sfxHandleBaseScale;
        }

        private void UpdateHandlePosition(RectTransform handle, Image barFill, RectTransform fallbackArea, float normalizedValue)
        {
            if (handle == null) return;

            RectTransform referenceRect = barFill != null ? barFill.rectTransform : fallbackArea;
            if (referenceRect == null) return;

            Rect rect = referenceRect.rect;
            float maxPadding = Mathf.Max(0f, rect.width * 0.5f);

            // Tự động tính bán kính nút tròn trong hệ tọa độ của thanh trượt để nút không nhô ra ngoài ở mốc 0% và 100%
            float autoHalfHandleWidth = 0f;
            float refScaleX = Mathf.Abs(referenceRect.lossyScale.x);
            if (refScaleX > 0.0001f)
            {
                float handleWorldWidth = handle.rect.width * Mathf.Abs(handle.lossyScale.x);
                autoHalfHandleWidth = (handleWorldWidth / refScaleX) * 0.32f;
            }

            float effectivePadding = handleHorizontalPadding > 0f ? handleHorizontalPadding : autoHalfHandleWidth;
            float padding = Mathf.Clamp(effectivePadding, 0f, maxPadding);

            float localX = Mathf.Lerp(rect.xMin + padding, rect.xMax - padding, Mathf.Clamp01(normalizedValue));
            Vector3 worldPos = referenceRect.TransformPoint(new Vector3(localX, rect.center.y, 0f));

            // Chỉ cập nhật trục X theo thanh trượt, giữ nguyên độ cao Y mà bạn đã căn sẵn trong Scene
            if (handle.parent != null)
            {
                Vector3 targetLocalPos = handle.parent.InverseTransformPoint(worldPos);
                Vector3 currentLocalPos = handle.localPosition;
                handle.localPosition = new Vector3(targetLocalPos.x, currentLocalPos.y, currentLocalPos.z);
            }
            else
            {
                Vector3 currentPos = handle.position;
                handle.position = new Vector3(worldPos.x, currentPos.y, currentPos.z);
            }
        }

        public void UpdateVisuals()
        {
            if (gameObject.activeInHierarchy)
            {
                Canvas.ForceUpdateCanvases();
            }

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
            UpdateHandlePosition(bgmHandle, bgmBarFill, bgmTouchArea, musicVol);

            if (sfxBarFill != null)
            {
                sfxBarFill.fillAmount = sfxVol;
            }
            UpdateHandlePosition(sfxHandle, sfxBarFill, sfxTouchArea, sfxVol);

            UpdateRoomCodeVisual();
        }

        private void ResolveAndStyleRoomCodeText()
        {
            if (roomCodeText == null)
            {
                Transform root = settingPanel != null ? settingPanel.transform : transform;
                Transform found = root.Find("Table/Room_Code") ?? root.Find("Room_Code");
                if (found != null)
                {
                    roomCodeText = found.GetComponent<TMP_Text>();
                }
            }

            if (roomCodeText == null || roomCodeStyled)
                return;

            // Tự động đồng bộ font theo các chữ BGM / SFX / Title trong bảng Settings
            Transform searchRoot = settingPanel != null ? settingPanel.transform : transform;
            foreach (var candidate in searchRoot.GetComponentsInChildren<TMP_Text>(true))
            {
                if (candidate == null || candidate == roomCodeText || candidate.font == null)
                    continue;

                if (!candidate.font.name.Contains("LiberationSans"))
                {
                    roomCodeText.font = candidate.font;
                    break;
                }
            }

            roomCodeText.fontStyle = FontStyles.Bold;
            roomCodeText.alignment = TextAlignmentOptions.Center;
            roomCodeText.textWrappingMode = TextWrappingModes.NoWrap;
            roomCodeText.overflowMode = TextOverflowModes.Overflow;
            roomCodeText.enableAutoSizing = true;
            roomCodeText.fontSizeMin = 22f;
            roomCodeText.fontSizeMax = 34f;
            roomCodeText.color = Color.white;
            roomCodeStyled = true;
        }

        private void UpdateRoomCodeVisual()
        {
            ResolveAndStyleRoomCodeText();
            if (roomCodeText == null)
                return;

            if (!isInGame)
            {
                roomCodeText.gameObject.SetActive(false);
                return;
            }

            string roomId = RoomClientController.Instance?.CurrentRoomState?.RoomId;
            if (!string.IsNullOrWhiteSpace(roomId))
            {
                roomCodeText.gameObject.SetActive(true);
                roomCodeText.text = $"ROOM CODE: <color=#FFD476>{roomId.Trim().ToUpperInvariant()}</color>";
            }
            else
            {
                roomCodeText.gameObject.SetActive(false);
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
    public class UIFilledBarDragger : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private Action<float> onValueChanged;
        private Action<bool> onDragStateChanged;
        private RectTransform referenceRect;

        public void Init(Action<float> callback, RectTransform reference = null, Action<bool> dragStateCallback = null)
        {
            referenceRect = reference != null ? reference : GetComponent<RectTransform>();
            onValueChanged = callback;
            onDragStateChanged = dragStateCallback;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            onDragStateChanged?.Invoke(true);
            CalculateAndTrigger(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            CalculateAndTrigger(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            onDragStateChanged?.Invoke(false);
        }

        private void OnDisable()
        {
            onDragStateChanged?.Invoke(false);
        }

        private void CalculateAndTrigger(PointerEventData eventData)
        {
            if (referenceRect == null)
            {
                referenceRect = GetComponent<RectTransform>();
            }

            if (referenceRect != null && referenceRect.rect.width > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                referenceRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                float normalized = Mathf.Clamp01((localPoint.x - referenceRect.rect.xMin) / referenceRect.rect.width);
                onValueChanged?.Invoke(normalized);
            }
        }
    }
}
