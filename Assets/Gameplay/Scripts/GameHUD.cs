using UnityEngine;

namespace Capstone.Gameplay
{
    /// <summary>
    /// TEMPORARY vertical-slice HUD.
    ///
    /// Deliberately IMGUI: TextMeshPro has no font assets imported in this project
    /// and a Canvas/TMP HUD would render nothing. IMGUI has zero asset dependencies
    /// and is guaranteed to draw. This is scaffolding — the final HUD is a Canvas
    /// with real art and is recorded in FINAL_ASSET_NEEDS.md.
    ///
    /// Palette follows the established map direction:
    ///   warm red primary / icy blue secondary / warm ivory neutral.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameHUD : MonoBehaviour
    {
        [SerializeField] private bool show = true;
        [SerializeField] private float pickupFlashSeconds = 2.0f;

        // map palette
        private static readonly Color WarmRed = new Color(0.78f, 0.16f, 0.14f, 1f);
        private static readonly Color IcyBlue = new Color(0.42f, 0.63f, 0.72f, 1f);
        private static readonly Color Ivory = new Color(0.95f, 0.93f, 0.88f, 1f);
        private static readonly Color PanelBg = new Color(0.06f, 0.10f, 0.14f, 0.72f);

        private Texture2D _px;
        private GUIStyle _label, _big, _small;
        private bool _stylesReady;

        private void Awake()
        {
            _px = new Texture2D(1, 1);
            _px.SetPixel(0, 0, Color.white);
            _px.Apply();
            _px.hideFlags = HideFlags.HideAndDontSave;
        }

        private void OnDestroy()
        {
            if (_px != null) DestroyImmediate(_px);
        }

        private void BuildStyles()
        {
            _label = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            _stylesReady = true;
        }

        private void Box(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _px);
            GUI.color = prev;
        }

        private void Text(Rect r, string s, GUIStyle st, Color c)
        {
            Color prev = GUI.contentColor;
            GUI.contentColor = c;
            GUI.Label(r, s, st);
            GUI.contentColor = prev;
        }

        private void OnGUI()
        {
            if (!show) return;
            if (!_stylesReady) BuildStyles();

            float scale = Mathf.Clamp(Screen.width / 1600f, 0.65f, 1.4f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            var match = MatchState.Instance;
            var player = match != null ? match.LocalPlayer : null;

            // Virtual canvas size AFTER the GUI matrix scale. Must be derived from the
            // real screen, not a hardcoded reference, or panels land off-screen.
            float w = Screen.width / scale;
            float sh = Screen.height / scale;

            // ---- timer (top centre) ----
            Rect timerBox = new Rect(w * 0.5f - 95f, 14f, 190f, 56f);
            Box(timerBox, PanelBg);
            Box(new Rect(timerBox.x, timerBox.y, timerBox.width, 3f), IcyBlue);
            string t = match != null ? MatchState.FormatTime(match.TimeRemaining) : "--:--";
            Color timeCol = (match != null && match.TimeRemaining <= 15f && match.IsRunning) ? WarmRed : Ivory;
            Text(new Rect(timerBox.x, timerBox.y + 4f, timerBox.width, 30f), "TIME", _small, IcyBlue);
            Text(new Rect(timerBox.x + 12f, timerBox.y + 18f, timerBox.width, 36f), t, _big, timeCol);

            // ---- score (top left) ----
            Rect scoreBox = new Rect(16f, 14f, 230f, 56f);
            Box(scoreBox, PanelBg);
            Box(new Rect(scoreBox.x, scoreBox.y, scoreBox.width, 3f), WarmRed);
            Text(new Rect(scoreBox.x + 12f, scoreBox.y + 4f, scoreBox.width, 30f), "SCORE", _small, IcyBlue);
            string sc = player != null ? player.Score.ToString() : "0";
            Text(new Rect(scoreBox.x + 12f, scoreBox.y + 18f, scoreBox.width, 36f), sc, _big, Ivory);

            // ---- item / pickup slot (bottom left) ----
            Rect slot = new Rect(16f, sh - 108f, 300f, 76f);
            Box(slot, PanelBg);
            Box(new Rect(slot.x, slot.y, slot.width, 3f), WarmRed);
            Text(new Rect(slot.x + 12f, slot.y + 6f, slot.width, 26f), "LAST PICKUP", _small, IcyBlue);

            bool fresh = player != null && (Time.time - player.LastPickupTime) < pickupFlashSeconds;
            string item = (player != null && !string.IsNullOrEmpty(player.LastPickupName))
                            ? player.LastPickupName : "—";
            Text(new Rect(slot.x + 12f, slot.y + 30f, slot.width - 20f, 40f), item, _label,
                 fresh ? WarmRed : Ivory);

            // ---- match end banner ----
            if (match != null && match.HasEnded)
            {
                Rect banner = new Rect(w * 0.5f - 200f, sh * 0.42f, 400f, 92f);
                Box(banner, PanelBg);
                Box(new Rect(banner.x, banner.y, banner.width, 3f), WarmRed);
                Text(new Rect(banner.x, banner.y + 16f, banner.width, 40f), "   TIME UP", _big, WarmRed);
                Text(new Rect(banner.x, banner.y + 56f, banner.width, 30f),
                     "   Final score: " + sc, _label, Ivory);
            }

            // ---- controls hint ----
            Text(new Rect(16f, sh - 28f, 700f, 24f),
                 "WASD move   ·   Shift run   ·   Space jump   ·   Mouse look", _small, new Color(1f, 1f, 1f, 0.45f));

            GUI.matrix = Matrix4x4.identity;
        }
    }
}
