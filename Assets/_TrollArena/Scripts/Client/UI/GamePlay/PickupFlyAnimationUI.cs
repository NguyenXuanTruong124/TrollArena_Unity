using System.Collections;
using TrollArena.Shared.Gift;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class PickupFlyAnimationUI : MonoBehaviour
    {
        public static PickupFlyAnimationUI Instance { get; private set; }

        [Header("References")]
        [SerializeField] private RectTransform animationLayer;
        [SerializeField] private Image flyingIconPrefab;
        [SerializeField] private RectTransform carryTarget;
        [SerializeField] private RectTransform inventoryTarget;

        [Header("Animation")]
        [SerializeField] private float popDuration = 0.2f;
        [SerializeField] private float holdDuration = 0.3f;
        [SerializeField] private float flyDuration = 0.45f;
        [SerializeField] private float startSize = 130f;
        [SerializeField] private float endSize = 40f;
        [SerializeField] private float arcHeight = 100f;
        [SerializeField] private CarryHUDAnimationTarget carryHUD;

        private Canvas rootCanvas;

        private void Awake()
        {
            Instance = this;

            if (animationLayer == null)
                animationLayer = transform as RectTransform;

            rootCanvas = animationLayer.GetComponentInParent<Canvas>();
        }

        public void PlayGift(Sprite sprite)
        {
            Play(sprite, carryTarget);
        }

        public void PlayItem(Sprite sprite)
        {
            Play(sprite, inventoryTarget);
        }

        public void Play(Sprite sprite, RectTransform target)
        {
            if (sprite == null ||
                target == null ||
                flyingIconPrefab == null ||
                animationLayer == null)
            {
                Debug.LogWarning("[PICKUP FLY] Missing reference.");
                return;
            }

            StartCoroutine(Animate(sprite, target));
        }

        private IEnumerator Animate(Sprite sprite, RectTransform target)
        {
            Image icon = Instantiate(
                flyingIconPrefab,
                animationLayer
            );

            icon.gameObject.SetActive(true);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            RectTransform rect = icon.rectTransform;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.one * startSize;
            rect.localScale = Vector3.zero;

            // Phase 1: Pop in
            float elapsed = 0f;

            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, popDuration));
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                rect.localScale = Vector3.one * (eased * 1.1f);

                yield return null;
            }

            rect.localScale = Vector3.one;

            // Phase 2: Hold
            if (holdDuration > 0f)
                yield return new WaitForSecondsRealtime(holdDuration);

            // Phase 3: Fly
            Vector2 start = rect.anchoredPosition;
            elapsed = 0f;

            while (elapsed < flyDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, flyDuration));
                float eased = t * t * (3f - 2f * t);

                Vector2 end = GetTargetPosition(target);

                Vector2 position = Vector2.Lerp(start, end, eased);

                // Arc trajectory
                position.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

                rect.anchoredPosition = position;

                float size = Mathf.Lerp(startSize, endSize, eased);
                rect.sizeDelta = Vector2.one * size;

                yield return null;
            }

            Destroy(icon.gameObject);
        }

        private Vector2 GetTargetPosition(RectTransform target)
        {
            Canvas targetCanvas = target.GetComponentInParent<Canvas>();

            UnityEngine.Camera targetCamera = null;

            if (targetCanvas != null &&
                targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                targetCamera = targetCanvas.worldCamera;
            }

            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(
                targetCamera,
                target.position
            );

            UnityEngine.Camera animationCamera = null;

            if (rootCanvas != null &&
                rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                animationCamera = rootCanvas.worldCamera;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                animationLayer,
                screenPoint,
                animationCamera,
                out Vector2 localPoint
            );

            return localPoint;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PlayGift(ScoringGiftType giftType, Sprite sprite)
        {
            if (carryHUD == null)
                return;

            RectTransform target = carryHUD.FindTarget(giftType);

            if (target == null)
                return;

            Play(sprite, target);
        }
    }
}