using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Capstone.Gameplay.UI
{
    /// <summary>
    /// Production-shaped HUD: Canvas + uGUI, CanvasScaler at 1920x1080, anchored
    /// so it survives aspect changes. Built in code because every sprite is still
    /// a procedural placeholder â€” swapping in final art means replacing the
    /// Sprite/Font references, not rewriting the layout.
    ///
    /// uGUI Text (not TMP): the project has zero TMP font assets, so TMP would
    /// render nothing. LegacyRuntime.ttf is guaranteed present.
    ///
    /// Layout (locked):
    ///   top-left   item slot, stamina bar directly beneath
    ///   top-centre match timer
    ///   top-right  four-player scoreboard
    ///   transient  pickup toast
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameHudCanvas : MonoBehaviour
    {
        private const int REF_W = 1920, REF_H = 1080;

        [Header("Demo rows (replaced by real players when multiplayer lands)")]
        [SerializeField] private string[] demoNames = { "Blitzen", "Comet", "Vixen" };
        [SerializeField] private int[] demoScores = { 0, 0, 0 };

        [Header("Pickup toast")]
        [SerializeField] private float toastHold = 1.2f;
        [SerializeField] private float toastFade = 0.6f;

        private Text _timerText;
        private Image _timerCap;
        private Image _itemIcon;
        private Text _itemLabel;
        private Image _staminaFill;
        private Image _staminaIcon;
        public HealthBarView HealthView { get; private set; }
        public OwnedItemSlotView ItemView { get; private set; }

        private sealed class Row
        {
            public Text Rank, Name, Score;
            public Image Chip, Bg;
            public PlayerState Bound;        // null => demo row
            public int DemoScore;
            public string DemoName;
        }
        private readonly List<Row> _rows = new List<Row>();

        private CanvasGroup _toastGroup;
        private Text _toastBig, _toastSmall;
        private float _toastAt = -999f;

        private void Start()
        {
            Build();
            if (MatchState.Instance != null)
            {
                MatchState.Instance.Collected += OnCollected;
                MatchState.Instance.ScoreChanged += OnScoreChanged;
            }
        }

        private void OnDestroy()
        {
            if (MatchState.Instance != null)
            {
                MatchState.Instance.Collected -= OnCollected;
                MatchState.Instance.ScoreChanged -= OnScoreChanged;
            }
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            var canvasGO = new GameObject("HUD_Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);
            canvasGO.layer = LayerMask.NameToLayer("UI");

            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.pixelPerfect = true;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REF_W, REF_H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;   // behaves on both wide and tall aspects

            var root = canvasGO.GetComponent<RectTransform>();
            BuildItemSlot(root);
            BuildStamina(root);
            BuildTimer(root);
            BuildScoreboard(root);
            BuildToast(root);
            HudArt.Apply(root);
            HealthView = HealthBarView.Create(root);
            ItemView = root.Find("ItemSlot").gameObject.AddComponent<OwnedItemSlotView>();
        }

        private static RectTransform Panel(RectTransform parent, string name, Vector2 anchor,
                                           Vector2 pivot, Vector2 pos, Vector2 size, Color col,
                                           Sprite sprite = null)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : HudTheme.Panel;
            img.type = Image.Type.Sliced;
            img.color = col;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>Thin ivory cap along the top edge â€” the map's snow motif, kept deliberately slim.</summary>
        private static void SnowCap(RectTransform parent, float height = 5f)
        {
            var go = new GameObject("SnowCap", typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(4f, -height);
            rt.offsetMax = new Vector2(-4f, 0f);
            var img = go.GetComponent<Image>();
            img.sprite = HudTheme.PanelSharp;
            img.type = Image.Type.Sliced;
            img.color = HudTheme.SnowCap;
            img.raycastTarget = false;
        }

        private static Text Label(RectTransform parent, string name, Vector2 aMin, Vector2 aMax,
                                  Vector2 offMin, Vector2 offMax, int size, TextAnchor align, Color col)
        {
            var go = new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            var t = go.GetComponent<Text>();
            t.font = HudTheme.Font;
            t.fontSize = size;
            t.alignment = align;
            t.color = col;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private void BuildTimer(RectTransform root)
        {
            var p = Panel(root, "Timer", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                          new Vector2(0f, -28f), new Vector2(230f, 72f), HudTheme.Wood);
            SnowCap(p);
            _timerCap = p.Find("SnowCap").GetComponent<Image>();

            // simple clock icon placeholder
            var icon = new GameObject("ClockIcon", typeof(Image));
            icon.transform.SetParent(p, false);
            var irt = (RectTransform)icon.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(16f, -3f);
            irt.sizeDelta = new Vector2(26f, 26f);
            var ii = icon.GetComponent<Image>();
            ii.sprite = HudTheme.Circle; ii.color = HudTheme.IcyBlue; ii.raycastTarget = false;

            _timerText = Label(p, "TimerText", Vector2.zero, Vector2.one,
                               new Vector2(48f, 0f), new Vector2(-12f, -6f), 34, TextAnchor.MiddleCenter, HudTheme.Ivory);
            _timerText.fontStyle = FontStyle.Bold;
        }

        private void BuildScoreboard(RectTransform root)
        {
            const float rowH = 40f, w = 290f;
            var p = Panel(root, "Scoreboard", new Vector2(1f, 1f), new Vector2(1f, 1f),
                          new Vector2(-28f, -28f), new Vector2(w, rowH * 4f + 16f), HudTheme.Wood);
            SnowCap(p);

            for (int i = 0; i < 4; i++)
            {
                var rowRT = Panel(p, "Row" + i, new Vector2(0f, 1f), new Vector2(0f, 1f),
                                  new Vector2(8f, -(10f + i * rowH)), new Vector2(w - 16f, rowH - 4f),
                                  i % 2 == 0 ? new Color(1, 1, 1, 0.045f) : new Color(1, 1, 1, 0.015f),
                                  HudTheme.PanelSharp);

                var r = new Row();
                r.Bg = rowRT.GetComponent<Image>();
                r.Rank = Label(rowRT, "Rank", new Vector2(0f, 0f), new Vector2(0f, 1f),
                               new Vector2(8f, 0f), new Vector2(-250f, 0f), 17, TextAnchor.MiddleLeft, HudTheme.IvoryDim);

                var chip = new GameObject("Chip", typeof(Image));
                chip.transform.SetParent(rowRT, false);
                var crt = (RectTransform)chip.transform;
                crt.anchorMin = crt.anchorMax = new Vector2(0f, 0.5f);
                crt.pivot = new Vector2(0f, 0.5f);
                crt.anchoredPosition = new Vector2(30f, 0f);
                crt.sizeDelta = new Vector2(20f, 20f);
                r.Chip = chip.GetComponent<Image>();
                r.Chip.sprite = HudTheme.Circle;
                r.Chip.color = HudTheme.PlayerColors[i];
                r.Chip.raycastTarget = false;

                r.Name = Label(rowRT, "Name", new Vector2(0f, 0f), new Vector2(1f, 1f),
                               new Vector2(58f, 0f), new Vector2(-62f, 0f), 17, TextAnchor.MiddleLeft, HudTheme.Ivory);
                r.Score = Label(rowRT, "Score", new Vector2(1f, 0f), new Vector2(1f, 1f),
                                new Vector2(-58f, 0f), new Vector2(-10f, 0f), 19, TextAnchor.MiddleRight, HudTheme.Ivory);
                r.Score.fontStyle = FontStyle.Bold;

                r.DemoName = i == 0 ? "You" : (i - 1 < demoNames.Length ? demoNames[i - 1] : "Player " + (i + 1));
                r.DemoScore = i == 0 ? 0 : (i - 1 < demoScores.Length ? demoScores[i - 1] : 0);
                _rows.Add(r);
            }
        }

        private void BuildItemSlot(RectTransform root)
        {
            var p = Panel(root, "ItemSlot", new Vector2(0f, 1f), new Vector2(0f, 1f),
                          new Vector2(18f, -18f), new Vector2(96f, 96f), HudTheme.Wood);
            SnowCap(p);

            var icon = new GameObject("ItemIcon", typeof(Image));
            icon.transform.SetParent(p, false);
            var irt = (RectTransform)icon.transform;
            irt.anchorMin = new Vector2(0f, 0f); irt.anchorMax = new Vector2(1f, 1f);
            irt.offsetMin = new Vector2(16f, 14f); irt.offsetMax = new Vector2(-16f, -18f);
            _itemIcon = icon.GetComponent<Image>();
            _itemIcon.sprite = HudTheme.PanelSharp;
            _itemIcon.type = Image.Type.Sliced;
            _itemIcon.color = new Color(1, 1, 1, 0f);     // hidden while empty
            _itemIcon.raycastTarget = false;

            // Label sits in the lower third and WRAPS â€” the slot is only 96px, so an
            // un-wrapped item name spills off-screen.
            _itemLabel = Label(p, "ItemLabel", new Vector2(0f, 0f), new Vector2(1f, 0.42f),
                               new Vector2(5f, 4f), new Vector2(-5f, 0f), 11, TextAnchor.LowerCenter, HudTheme.IvoryDim);
            _itemLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _itemLabel.verticalOverflow = VerticalWrapMode.Truncate;
            _itemLabel.text = "EMPTY";
        }

        private void BuildStamina(RectTransform root)
        {
            // directly below the item slot
            var p = Panel(root, "Stamina", new Vector2(0f, 1f), new Vector2(0f, 1f),
                          new Vector2(18f, -122f), new Vector2(196f, 30f), HudTheme.Wood);

            var icon = new GameObject("StaminaIcon", typeof(Image));
            icon.transform.SetParent(p, false);
            var irt = (RectTransform)icon.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(9f, 0f);
            irt.sizeDelta = new Vector2(14f, 14f);
            _staminaIcon = icon.GetComponent<Image>();
            _staminaIcon.sprite = HudTheme.Circle;
            _staminaIcon.color = HudTheme.IcyBlue;
            _staminaIcon.raycastTarget = false;

            var track = Panel(p, "Track", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                              new Vector2(29f, 0f), new Vector2(156f, 12f), HudTheme.StaminaTrack, HudTheme.PanelSharp);

            var fill = new GameObject("Fill", typeof(Image));
            fill.transform.SetParent(track, false);
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(1f, 1f);
            frt.offsetMin = new Vector2(2f, 2f); frt.offsetMax = new Vector2(-2f, -2f);
            _staminaFill = fill.GetComponent<Image>();
            _staminaFill.sprite = HudTheme.PanelSharp;
            _staminaFill.type = Image.Type.Filled;
            _staminaFill.fillMethod = Image.FillMethod.Horizontal;
            _staminaFill.fillOrigin = 0;
            _staminaFill.fillAmount = 1f;
            _staminaFill.color = HudTheme.StaminaFill;
            _staminaFill.raycastTarget = false;
        }

        private void BuildToast(RectTransform root)
        {
            // RectTransform must be explicit: CanvasGroup does not imply one the way Image/Text do.
            var go = new GameObject("PickupToast", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -170f);
            rt.sizeDelta = new Vector2(420f, 70f);
            _toastGroup = go.GetComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;

            _toastBig = Label(rt, "Delta", new Vector2(0f, 0.45f), new Vector2(1f, 1f),
                              Vector2.zero, Vector2.zero, 32, TextAnchor.MiddleCenter, HudTheme.WarmGold);
            _toastBig.fontStyle = FontStyle.Bold;
            _toastSmall = Label(rt, "Name", new Vector2(0f, 0f), new Vector2(1f, 0.45f),
                                Vector2.zero, Vector2.zero, 17, TextAnchor.UpperCenter, HudTheme.Ivory);
        }

        // ------------------------------------------------------------------ events

        private void OnCollected(PlayerState p, Collectible c)
        {
            if (p == null || !p.IsLocal || c == null) return;
            _toastBig.text = "+" + c.ScoreValue;
            _toastSmall.text = c.DisplayName;
            _toastAt = Time.time;

            // Pickup toast is independent of inventory. The game calls ItemView.SetOwnedItem
            // only after the reward has been resolved and accepted by the player inventory.

        }

        private void OnScoreChanged(PlayerState p, int delta, int total) { /* rows refresh in Update */ }

        /// <summary>
        /// Item names are long ("Mystery Christmas Box"); the slot is 96px.
        /// Drop a leading qualifier and keep the last two words.
        /// </summary>
        private static string ShortItemName(string full)
        {
            if (string.IsNullOrEmpty(full)) return "";
            var parts = full.Split(' ');
            if (parts.Length <= 2) return full;
            return parts[parts.Length - 2] + " " + parts[parts.Length - 1];
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            var match = MatchState.Instance;
            var local = match != null ? match.LocalPlayer : null;

            // timer
            if (match != null)
            {
                _timerText.text = MatchState.FormatTime(match.TimeRemaining);
                bool warn = match.IsRunning && match.TimeRemaining <= 30f;
                if (match.HasEnded)
                {
                    _timerText.text = "TIME UP";
                    _timerText.color = new Color(1f, .85f, .60f);
                    _timerCap.color = HudTheme.WarnRed;
                }
                else
                {
                    _timerText.color = warn ? new Color(1f, .85f, .60f) : HudTheme.Ivory;
                    _timerCap.color = warn ? HudTheme.WarnRed : HudTheme.SnowCap;
                }
            }

            // stamina
            if (local != null)
            {
                float n = local.StaminaNormalised;
                _staminaFill.fillAmount = n;
                bool low = local.IsExhausted || n < 0.25f;
                _staminaFill.color = low ? HudTheme.StaminaFillLow : HudTheme.StaminaFill;
                _staminaIcon.color = low ? HudTheme.StaminaFillLow : HudTheme.IcyBlue;
            }

            RefreshScoreboard(local);
            UpdateToast();
        }

        private void RefreshScoreboard(PlayerState local)
        {
            // Row 0 binds the real local player; rows 1-3 are demo placeholders until
            // multiplayer supplies real PlayerStates. Sorting already works for 4 real rows.
            var entries = new List<(string name, int score, int colorIdx, bool isLocal)>();
            for (int i = 0; i < _rows.Count; i++)
            {
                if (i == 0 && local != null) entries.Add((local.DisplayName, local.Score, local.PlayerIndex, true));
                else entries.Add((_rows[i].DemoName, _rows[i].DemoScore, i, false));
            }
            entries.Sort((a, b) => b.score.CompareTo(a.score));

            for (int i = 0; i < _rows.Count; i++)
            {
                var e = entries[i];
                _rows[i].Rank.text = (i + 1).ToString();
                _rows[i].Name.text = e.name;
                _rows[i].Score.text = e.score.ToString();
                _rows[i].Chip.color = HudTheme.PlayerColors[Mathf.Clamp(e.colorIdx, 0, 3)];
                _rows[i].Name.color = e.isLocal ? HudTheme.Ivory : HudTheme.IvoryDim;
                _rows[i].Bg.color = e.isLocal ? new Color(1, 1, 1, 0.075f)
                                              : (i % 2 == 0 ? new Color(1, 1, 1, 0.045f) : new Color(1, 1, 1, 0.015f));
                var art = HudArt.Get("Row" + Mathf.Clamp(e.colorIdx, 0, 3));
                if (art != null) { _rows[i].Bg.sprite = art; _rows[i].Bg.color = Color.white; _rows[i].Name.color = e.isLocal ? Color.white : HudTheme.Ivory; }
                if (HudArt.Get("Avatar") != null) _rows[i].Chip.color = Color.white;
            }
        }

        private void UpdateToast()
        {
            float age = Time.time - _toastAt;
            if (age < 0f || age > toastHold + toastFade) { _toastGroup.alpha = 0f; return; }
            _toastGroup.alpha = age <= toastHold ? 1f : 1f - (age - toastHold) / toastFade;
        }
    }
}
