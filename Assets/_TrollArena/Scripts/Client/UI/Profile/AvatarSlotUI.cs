using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Profile;

namespace TrollArena.Client.UI.Profile
{
    public class AvatarSlotUI : MonoBehaviour
    {
        [Tooltip("Ảnh hiển thị avatar trong ô chọn")]
        [SerializeField] private Image iconImage;

        [Tooltip("Viền hoặc hiệu ứng hiển thị khi ô này được chọn (HighLight)")]
        [SerializeField] private GameObject selectedHighlight;

        [Tooltip("Dấu tick hiển thị khi ô này được chọn (Icon_Tick)")]
        [SerializeField] private GameObject selectedTick;

        [Tooltip("Nút bấm chọn ô này")]
        [SerializeField] private Button selectButton;

        private AvatarItem currentItem;
        private Action<AvatarItem> onSelectedCallback;
        private Coroutine pulseCoroutine;
        private CanvasGroup highlightCanvasGroup;
        private Image highlightImage;

        public string AvatarId => currentItem != null ? currentItem.avatarId : "";

        private void Awake()
        {
            AutoFindComponents();
        }

        private void Reset()
        {
            AutoFindComponents();
        }

        private void OnDisable()
        {
            StopHighlightPulse();
        }

        private void AutoFindComponents()
        {
            if (iconImage == null)
            {
                Transform foundIcon = transform.Find("Icon");
                if (foundIcon == null) foundIcon = transform.Find("Avatar");
                if (foundIcon != null) iconImage = foundIcon.GetComponent<Image>();
                else iconImage = GetComponent<Image>();
            }

            if (selectedHighlight == null)
            {
                Transform foundHL = transform.Find("HighLight");
                if (foundHL == null) foundHL = transform.Find("Highlight");
                if (foundHL == null) foundHL = transform.Find("Selected");
                if (foundHL == null) foundHL = transform.Find("Border_Selected");
                if (foundHL != null) selectedHighlight = foundHL.gameObject;
            }

            if (selectedTick == null)
            {
                Transform foundTick = transform.Find("Icon_Tick");
                if (foundTick == null) foundTick = transform.Find("Icon_tick");
                if (foundTick == null) foundTick = transform.Find("Tick");
                if (foundTick != null) selectedTick = foundTick.gameObject;
            }

            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
                if (selectButton == null)
                {
                    selectButton = gameObject.AddComponent<Button>();
                }
            }
        }

        public void Setup(AvatarItem item, bool isSelected, Action<AvatarItem> onSelected)
        {
            AutoFindComponents();
            currentItem = item;
            onSelectedCallback = onSelected;

            if (iconImage != null && item != null)
            {
                iconImage.sprite = item.GetSprite(AvatarType.Framed);
                iconImage.preserveAspect = true;
            }

            SetSelected(isSelected);

            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
                if (selectButton == null) selectButton = gameObject.AddComponent<Button>();
            }

            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleClicked);
                selectButton.onClick.AddListener(HandleClicked);
            }
        }

        public void SetSelected(bool selected)
        {
            if (selectedHighlight != null)
            {
                selectedHighlight.SetActive(selected);
                if (selected)
                {
                    StartHighlightPulse();
                }
                else
                {
                    StopHighlightPulse();
                }
            }

            if (selectedTick != null)
            {
                selectedTick.SetActive(selected);
            }
        }

        private void StartHighlightPulse()
        {
            StopHighlightPulse();
            if (selectedHighlight == null) return;

            highlightCanvasGroup = selectedHighlight.GetComponent<CanvasGroup>();
            if (highlightCanvasGroup == null)
            {
                highlightImage = selectedHighlight.GetComponent<Image>();
            }

            if (gameObject.activeInHierarchy)
            {
                pulseCoroutine = StartCoroutine(HighlightPulseRoutine());
            }
        }

        private void StopHighlightPulse()
        {
            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
                pulseCoroutine = null;
            }

            SetHighlightAlpha(1f);
        }

        private IEnumerator HighlightPulseRoutine()
        {
            float duration = 0.7f;
            float minAlpha = 0.2f;
            float maxAlpha = 1.0f;

            while (true)
            {
                // Fade out
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                    SetHighlightAlpha(Mathf.Lerp(maxAlpha, minAlpha, t));
                    yield return null;
                }

                // Fade in
                elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                    SetHighlightAlpha(Mathf.Lerp(minAlpha, maxAlpha, t));
                    yield return null;
                }
            }
        }

        private void SetHighlightAlpha(float alpha)
        {
            if (highlightCanvasGroup != null)
            {
                highlightCanvasGroup.alpha = alpha;
            }
            else if (highlightImage != null)
            {
                Color c = highlightImage.color;
                c.a = alpha;
                highlightImage.color = c;
            }
        }

        private void HandleClicked()
        {
            if (currentItem != null)
            {
                onSelectedCallback?.Invoke(currentItem);
            }
        }
    }
}
