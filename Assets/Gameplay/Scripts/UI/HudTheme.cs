using UnityEngine;

namespace Capstone.Gameplay.UI
{
    /// <summary>
    /// HUD palette + procedurally generated placeholder sprites.
    ///
    /// Colours are sampled from the SHIPPED map, not from the old HUD concept:
    ///   snow 0.73/0.76/0.78 · village wood 0.17/0.135/0.105 · christmas red 0.52/0.11/0.09
    ///   lake ice 0.42/0.63/0.72 · lamp gold 0.62/0.38/0.14
    ///
    /// Treatment is deliberately matte: flat fills, one thin border, thin snow caps,
    /// no gradients, no gloss, no bevels. Every sprite here is a PLACEHOLDER —
    /// final art is listed in FINAL_ASSET_NEEDS.md.
    /// </summary>
    public static class HudTheme
    {
        // --- panel / surface ---
        public static readonly Color Wood       = new Color(0.205f, 0.158f, 0.128f, 0.88f); // muted warm wood
        public static readonly Color WoodLight  = new Color(0.300f, 0.238f, 0.190f, 0.95f); // border / row stripe
        public static readonly Color SnowCap    = new Color(0.925f, 0.935f, 0.930f, 0.97f); // thin ivory cap
        public static readonly Color Ivory      = new Color(0.955f, 0.935f, 0.885f, 1.000f); // text
        public static readonly Color IvoryDim   = new Color(0.955f, 0.935f, 0.885f, 0.55f);

        // --- accents (restrained) ---
        public static readonly Color IcyBlue    = new Color(0.520f, 0.700f, 0.780f, 1f);
        public static readonly Color WarmGold   = new Color(0.780f, 0.620f, 0.320f, 1f);
        public static readonly Color WarnRed    = new Color(0.780f, 0.280f, 0.220f, 1f);

        // --- stamina ---
        public static readonly Color StaminaFill     = new Color(0.520f, 0.730f, 0.760f, 1f);
        public static readonly Color StaminaFillLow  = new Color(0.800f, 0.450f, 0.280f, 1f);
        public static readonly Color StaminaTrack    = new Color(0.120f, 0.110f, 0.105f, 0.85f);

        // --- four player colours, muted on purpose (map is already colourful) ---
        public static readonly Color[] PlayerColors =
        {
            new Color(0.760f, 0.260f, 0.240f, 1f), // P1 red
            new Color(0.320f, 0.540f, 0.740f, 1f), // P2 blue
            new Color(0.360f, 0.600f, 0.380f, 1f), // P3 green
            new Color(0.800f, 0.660f, 0.300f, 1f)  // P4 gold
        };
        public static readonly string[] PlayerColorNames = { "Red", "Blue", "Green", "Gold" };

        private static Sprite _panel, _panelSharp, _solid, _circle;

        public static Font Font
        {
            get
            {
                var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (f == null) f = Font.CreateDynamicFontFromOSFont("Segoe UI", 16);
                return f;
            }
        }

        /// <summary>Rounded 9-sliced panel. Flat fill + 1px lighter border. No gradient.</summary>
        public static Sprite Panel
        {
            get
            {
                if (_panel == null) _panel = BuildRounded(32, 9, true);
                return _panel;
            }
        }

        /// <summary>Slightly squarer panel for rows / bars.</summary>
        public static Sprite PanelSharp
        {
            get
            {
                if (_panelSharp == null) _panelSharp = BuildRounded(24, 4, true);
                return _panelSharp;
            }
        }

        public static Sprite Solid
        {
            get
            {
                if (_solid == null)
                {
                    var t = NewTex(4, 4);
                    for (int i = 0; i < 16; i++) t.SetPixel(i % 4, i / 4, Color.white);
                    t.Apply();
                    _solid = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f, 0,
                                           SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
                }
                return _solid;
            }
        }

        /// <summary>Simple filled circle — stands in for the clock face and avatar chips.</summary>
        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    int s = 48; var t = NewTex(s, s);
                    float r = s * 0.5f - 1f, c = (s - 1) * 0.5f;
                    for (int y = 0; y < s; y++)
                        for (int x = 0; x < s; x++)
                        {
                            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                            float a = Mathf.Clamp01(r - d);           // 1px feather, no glow
                            t.SetPixel(x, y, new Color(1, 1, 1, a));
                        }
                    t.Apply();
                    _circle = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
                }
                return _circle;
            }
        }

        private static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.hideFlags = HideFlags.HideAndDontSave;
            return t;
        }

        private static Sprite BuildRounded(int size, int radius, bool border)
        {
            var t = NewTex(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = CornerDistance(x, y, size, radius);
                    float inside = Mathf.Clamp01(radius - d + 0.5f);  // antialiased edge
                    if (d < 0f) inside = 1f;                          // straight sections

                    // 1px lighter rim, nothing thicker — avoids the plastic border look
                    bool rim = inside > 0.05f && inside < 1f ||
                               x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    Color c = border && rim ? Color.white : Color.white;
                    c.a = inside;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            int b = radius + 1;
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                 SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>Negative inside the straight sections; otherwise distance from the corner arc centre.</summary>
        private static float CornerDistance(int x, int y, int size, int r)
        {
            float cx = x < r ? r : (x > size - 1 - r ? size - 1 - r : x);
            float cy = y < r ? r : (y > size - 1 - r ? size - 1 - r : y);
            if (cx == x && cy == y) return -1f;
            return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
        }
    }
}
