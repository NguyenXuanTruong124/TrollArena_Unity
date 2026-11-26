using UnityEngine;
using UnityEngine.UI;

namespace Capstone.Gameplay.UI
{
    /// <summary>Display only. The game owns health, damage, healing and respawn.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class HealthBarView : MonoBehaviour
    {
        [Header("UI preview only - replaced when SetHealth receives game data")]
        [SerializeField] private bool previewMode = true;
        [SerializeField, Min(1)] private float previewMaximum = 100f;
        [SerializeField, Min(0)] private float previewCurrent = 100f;
        private float lastPreviewCurrent = -1, lastPreviewMaximum = -1;
        private Image fill;
        private Text value;
        public bool HasData { get; private set; }
        public float Normalized { get; private set; }
        public bool IsPreview { get; private set; }

        private void Awake()
        {
            Build();
            if (previewMode) ApplyPreview(); else SetUnavailable();
        }

        private void Update()
        {
            if (previewMode && (!IsPreview || previewCurrent != lastPreviewCurrent || previewMaximum != lastPreviewMaximum))
                ApplyPreview();
            else if (!previewMode && IsPreview) SetUnavailable();
        }

        private void ApplyPreview()
        {
            float maximum = float.IsNaN(previewMaximum) || float.IsInfinity(previewMaximum) ? 100f : Mathf.Max(1, previewMaximum);
            float current = float.IsNaN(previewCurrent) || float.IsInfinity(previewCurrent) ? maximum : Mathf.Clamp(previewCurrent, 0, maximum);
            RenderHealth(current, maximum);
            IsPreview = true; HasData = false;
            lastPreviewCurrent = previewCurrent; lastPreviewMaximum = previewMaximum;
        }

        [ContextMenu("Preview/Full health")]
        public void PreviewFull() { previewMode = true; previewMaximum = 100; previewCurrent = 100; if(fill != null) ApplyPreview(); }
        [ContextMenu("Preview/Half health")]
        public void PreviewHalf() { previewMode = true; previewMaximum = 100; previewCurrent = 50; if(fill != null) ApplyPreview(); }
        [ContextMenu("Preview/Empty health")]
        public void PreviewEmpty() { previewMode = true; previewMaximum = 100; previewCurrent = 0; if(fill != null) ApplyPreview(); }

        public static HealthBarView Create(Transform parent)
        {
            var go = new GameObject("Health", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.AddComponent<HealthBarView>();
        }

        private static void Rect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
        }

        private Text Label(string name, string text, float x, float y, float w, float h, int size, TextAnchor align)
        {
            var t = new GameObject(name, typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(transform, false);
            Rect(t.rectTransform, x, y, w, h);
            t.font = HudTheme.Font; t.fontSize = size; t.fontStyle = FontStyle.Bold;
            t.text = text; t.color = HudTheme.Ivory; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.12f,.07f,.03f,.9f); shadow.effectDistance = new Vector2(1.5f,-1.5f);
            return t;
        }

        private void Build()
        {
            var rt = (RectTransform)transform;
            Rect(rt, 28, 236, 352.8f, 54);
            var frame = gameObject.AddComponent<Image>();
            frame.sprite = Resources.Load<Sprite>("HudArtV1/StaminaFrame");
            frame.raycastTarget = false;
            if (frame.sprite != null) frame.SetNativeSize();
            var header = new GameObject("HeaderBacking", typeof(Image)).GetComponent<Image>();
            header.transform.SetParent(transform, false);
            Rect(header.rectTransform, 0, -30, 352.8f, 30);
            header.sprite = HudTheme.Panel; header.type = Image.Type.Sliced;
            header.color = new Color(.16f,.10f,.075f,.90f); header.raycastTarget = false;
            Label("HealthLabel", "HEALTH", 4, -28, 150, 28, 23, TextAnchor.MiddleLeft);
            value = Label("HealthValue", "-- / --", 156, -28, 192, 28, 23, TextAnchor.MiddleRight);
            value.resizeTextForBestFit = true; value.resizeTextMinSize = 16; value.resizeTextMaxSize = 23;

            fill = new GameObject("Fill", typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(transform, false);
            fill.sprite = Resources.Load<Sprite>("HudArtV1/StaminaFill");
            Rect(fill.rectTransform, 36, 20, 297, 18);
            if (fill.sprite != null) fill.SetNativeSize();
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0; fill.raycastTarget = false;

            // Cover the original lightning symbol with a heart badge; reuse the frame art.
            var badge = new GameObject("HeartBadge", typeof(Image)).GetComponent<Image>();
            badge.transform.SetParent(transform, false);
            Rect(badge.rectTransform, 0, 9, 36, 36);
            badge.sprite = HudTheme.Circle; badge.color = new Color(.32f,.075f,.065f,1);
            badge.raycastTarget = false;
            var heart = Label("Heart", "\u2665", 0, 8, 36, 36, 30, TextAnchor.MiddleCenter);
            heart.color = new Color(1,.86f,.81f,1);
        }

        public void SetHealth(float current, float maximum)
        {
            previewMode = false; IsPreview = false;
            if (float.IsNaN(current) || float.IsInfinity(current) ||
                float.IsNaN(maximum) || float.IsInfinity(maximum) || maximum <= 0)
            { SetUnavailable(); return; }
            HasData = true;
            RenderHealth(current, maximum);
        }

        private void RenderHealth(float current, float maximum)
        {
            float clamped = Mathf.Clamp(current, 0, maximum);
            Normalized = clamped / maximum;
            fill.fillAmount = Normalized;
            fill.color = new Color(.90f,.22f,.24f,1);
            value.text = clamped.ToString("0") + " / " + maximum.ToString("0");
        }

        public void SetUnavailable()
        {
            previewMode = false; IsPreview = false;
            HasData = false; Normalized = 0;
            fill.fillAmount = 0; value.text = "-- / --";
        }
    }
}
