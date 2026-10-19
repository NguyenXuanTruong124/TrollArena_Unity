using UnityEngine;
using UnityEngine.UI;

namespace Capstone.Gameplay.UI
{
    /// <summary>
    /// World-space name tag above a character. Built in code with the same
    /// placeholder theme as the screen HUD.
    ///
    /// Attach to the player root; it finds PlayerState for the name and colour,
    /// so assigning a different player index later recolours it automatically.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerNameTag : MonoBehaviour
    {
        [Tooltip("Height above the character's feet. Reiny is ~1.90 m incl. antlers.")]
        [SerializeField] private float heightAboveFeet = 2.35f;
        [SerializeField] private float worldScale = 0.0042f;
        [Tooltip("Hide the tag when the camera is closer than this (it blocks the view).")]
        [SerializeField] private float hideBelowDistance = 2.2f;
        [SerializeField] private float fadeOutDistance = 38f;

        private Transform _cam;
        private CanvasGroup _group;
        private RectTransform _root;
        private Text _label;
        private Image _plate, _pointer;
        private PlayerState _state;

        private void Start()
        {
            _state = GetComponent<PlayerState>();
            _cam = Camera.main != null ? Camera.main.transform : null;
            Build();
        }

        private void Build()
        {
            var go = new GameObject("NameTag_Canvas", typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, heightAboveFeet, 0f);
            go.layer = LayerMask.NameToLayer("UI");

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            _group = go.GetComponent<CanvasGroup>();

            _root = (RectTransform)go.transform;
            _root.sizeDelta = new Vector2(260f, 56f);
            _root.localScale = Vector3.one * worldScale;

            Color pc = _state != null ? _state.PlayerColor : HudTheme.PlayerColors[0];

            // plate
            var plateGO = new GameObject("Plate", typeof(Image));
            plateGO.transform.SetParent(_root, false);
            var prt = (RectTransform)plateGO.transform;
            prt.anchorMin = new Vector2(0f, 0f); prt.anchorMax = new Vector2(1f, 1f);
            prt.offsetMin = new Vector2(0f, 12f); prt.offsetMax = Vector2.zero;
            _plate = plateGO.GetComponent<Image>();
            _plate.sprite = HudTheme.Panel;
            _plate.type = Image.Type.Sliced;
            _plate.color = new Color(pc.r * 0.55f, pc.g * 0.55f, pc.b * 0.55f, 0.90f);
            _plate.raycastTarget = false;

            // thin colour bar — strong identity without a saturated slab
            var barGO = new GameObject("ColorBar", typeof(Image));
            barGO.transform.SetParent(prt, false);
            var brt = (RectTransform)barGO.transform;
            brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.offsetMin = new Vector2(5f, -5f); brt.offsetMax = new Vector2(-5f, 0f);
            var bar = barGO.GetComponent<Image>();
            bar.sprite = HudTheme.PanelSharp; bar.type = Image.Type.Sliced;
            bar.color = pc; bar.raycastTarget = false;

            // small downward pointer
            var pointGO = new GameObject("Pointer", typeof(Image));
            pointGO.transform.SetParent(_root, false);
            var portt = (RectTransform)pointGO.transform;
            portt.anchorMin = portt.anchorMax = new Vector2(0.5f, 0f);
            portt.pivot = new Vector2(0.5f, 1f);
            portt.anchoredPosition = new Vector2(0f, 14f);
            portt.sizeDelta = new Vector2(16f, 16f);
            portt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _pointer = pointGO.GetComponent<Image>();
            _pointer.sprite = HudTheme.PanelSharp; _pointer.type = Image.Type.Sliced;
            _pointer.color = _plate.color; _pointer.raycastTarget = false;

            _label = new GameObject("Name", typeof(Text)).GetComponent<Text>();
            _label.transform.SetParent(prt, false);
            var lrt = (RectTransform)_label.transform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 2f); lrt.offsetMax = new Vector2(-8f, -6f);
            _label.font = HudTheme.Font;
            _label.fontSize = 28;
            _label.fontStyle = FontStyle.Bold;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = HudTheme.Ivory;
            _label.raycastTarget = false;
            _label.horizontalOverflow = HorizontalWrapMode.Overflow;
            _label.verticalOverflow = VerticalWrapMode.Overflow;
            _label.text = _state != null ? _state.DisplayName : name;
            HudArt.ApplyTag(_root, _plate, _state != null ? _state.PlayerIndex : 0);
        }

        private void LateUpdate()
        {
            if (_cam == null)
            {
                if (Camera.main == null) return;
                _cam = Camera.main.transform;
            }
            // billboard
            _root.forward = (_root.position - _cam.position).normalized;

            float d = Vector3.Distance(_root.position, _cam.position);
            float a = 1f;
            if (d < hideBelowDistance) a = 0f;
            else if (d > fadeOutDistance) a = 0f;
            else if (d > fadeOutDistance - 8f) a = 1f - (d - (fadeOutDistance - 8f)) / 8f;
            _group.alpha = a;
        }
    }
}
