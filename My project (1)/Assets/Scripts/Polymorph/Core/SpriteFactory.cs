using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>Generates simple placeholder shapes at runtime so the game runs with zero art.</summary>
    public static class SpriteFactory
    {
        const int S = 64;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Material unlit;
        static bool triedUnlit;

        public static Sprite Circle => Get("circle", (x, y) => Dist(x, y) <= 1f ? 1f : 0f);
        public static Sprite Square => Get("square", (x, y) => 1f);
        /// <summary>Pixel-stepped radial glow (5 alpha bands) for auras.</summary>
        public static Sprite SoftGlow => Get("softglow", (x, y) =>
        {
            float d = Dist(x, y);
            if (d >= 1f) return 0f;
            float a = Mathf.Pow(1f - d, 1.4f);
            return Mathf.Ceil(a * 5f) / 5f;
        });
        public static Sprite Ring => Get("ring", (x, y) => { float d = Dist(x, y); return d <= 1f && d >= 0.86f ? 1f : 0f; });
        public static Sprite DashedRing => Get("dashring", (x, y) =>
        {
            float d = Dist(x, y);
            if (d > 1f || d < 0.9f) return 0f;
            float a = Mathf.Atan2(y, x) + Mathf.PI;
            return Mathf.FloorToInt(a / (Mathf.PI * 2f) * 24f) % 2 == 0 ? 1f : 0f;
        });
        public static Sprite Hexagon => Get("hex", (x, y) => Polygon(x, y, 6) ? 1f : 0f);
        public static Sprite Diamond => Get("diamond", (x, y) => Mathf.Abs(x) + Mathf.Abs(y) <= 1f ? 1f : 0f);
        /// <summary>Arrow head pointing right (+x), used by Shooter.</summary>
        public static Sprite Arrow => Get("arrow", (x, y) =>
        {
            // triangle (1,0) (-1,1) (-1,-1) with a notch at the back
            if (x < -1f || x > 1f) return 0f;
            float half = (1f - x) / 2f;
            if (Mathf.Abs(y) > half) return 0f;
            if (x < -0.4f && Mathf.Abs(y) < (-0.4f - x) * 1.5f) return 0f;
            return 1f;
        });
        /// <summary>Square with a dark core, used by Tank.</summary>
        public static Sprite CoreSquare => Get("coresq", (x, y) => 1f, (x, y) => Mathf.Abs(x) < 0.4f && Mathf.Abs(y) < 0.4f);
        public static Sprite CoreHex => Get("corehex", (x, y) => Polygon(x, y, 6) ? 1f : 0f, (x, y) => Dist(x, y) < 0.45f);
        /// <summary>Pie slice of +-60 degrees around +x (centre pivot), used by the Blade slash.</summary>
        public static Sprite Wedge => Get("wedge", (x, y) =>
        {
            float d = Dist(x, y);
            if (d > 1f) return 0f;
            float a = Mathf.Abs(Mathf.Atan2(y, x));
            return x > 0f && a < 1.05f ? Mathf.Lerp(0.35f, 1f, d) : 0f;
        });

        // ---------- affinity glyphs: shape per form so colour is never the only cue ----------
        // Blade = triangle (blade tip), Arcane = 4-point star, Ranger = arrow head.
        static float GlyphShape(Affinity a, float x, float y)
        {
            switch (a)
            {
                case Affinity.Blade:
                    if (y < -0.72f || y > 0.92f) return 0f;
                    return Mathf.Abs(x) <= 0.95f * (0.92f - y) / 1.64f ? 1f : 0f;
                case Affinity.Arcane:
                    return Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)) <= 1.12f && Mathf.Abs(x) <= 0.95f && Mathf.Abs(y) <= 0.95f ? 1f : 0f;
                default:
                    // arrow pointing right: head + shaft (very different silhouette from the triangle)
                    if (x >= 0.05f && x <= 0.95f && Mathf.Abs(y) <= 0.85f * (0.95f - x) / 0.9f) return 1f;
                    if (x >= -0.9f && x < 0.1f && Mathf.Abs(y) <= 0.26f) return 1f;
                    return 0f;
            }
        }

        /// <summary>Coloured shape icon for an affinity with a dark outline (reads on sand, water and panels).</summary>
        public static Sprite Glyph(Affinity a)
        {
            var col = Aff.Col(a);
            string key = "glyph_" + a + "_" + ColorUtility.ToHtmlStringRGB(col);
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            var outline = new Color(0.04f, 0.1f, 0.13f, 1f);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                    bool outer = GlyphShape(a, x, y) > 0f;
                    bool inner = GlyphShape(a, x / 0.72f, y / 0.72f) > 0f;
                    Color c = inner ? col : outer ? outline : new Color(0, 0, 0, 0);
                    if (inner && y > 0.35f * 0.72f && GlyphShape(a, x / 0.72f, (y + 0.12f) / 0.72f) <= 0f) c = Color.Lerp(col, Color.white, 0.45f);   // top highlight
                    px[j * S + i] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
            s.name = key;
            cache[key] = s;
            return s;
        }

        static float Dist(float x, float y) => Mathf.Sqrt(x * x + y * y);

        static bool Polygon(float x, float y, int n)
        {
            float a = Mathf.Atan2(y, x);
            float seg = Mathf.PI * 2f / n;
            float local = Mathf.Repeat(a, seg) - seg / 2f;
            float r = Mathf.Cos(seg / 2f) / Mathf.Cos(local);
            return Dist(x, y) <= r;
        }

        delegate float Shape(float x, float y);
        delegate bool Mask(float x, float y);

        static Sprite Get(string key, Shape shape, Mask darkCore = null)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = (i + 0.5f) / S * 2f - 1f;
                    float y = (j + 0.5f) / S * 2f - 1f;
                    float a = shape(x, y);
                    var c = new Color(1f, 1f, 1f, a);
                    if (a > 0f && darkCore != null && darkCore(x, y)) c = new Color(0.03f, 0.03f, 0.05f, 1f);
                    px[j * S + i] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
            s.name = key;
            cache[key] = s;
            return s;
        }

        /// <summary>Grid background matching the prototype (36 px cells).</summary>
        public static Sprite Grid(int w, int h)
        {
            if (cache.TryGetValue("grid", out var s) && s != null) return s;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var bg = Aff.Hex("#07080c");
            var line = Aff.Hex("#11141d");
            var edge = Aff.Hex("#232838");
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = (x % 36 == 0 || y % 36 == 0) ? line : bg;
                    if (x < 2 || y < 2 || x >= w - 2 || y >= h - 2) c = edge;
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), U.PX);
            cache["grid"] = s;
            return s;
        }

        /// <summary>URP 2D: use the unlit sprite shader so neon colours stay bright without 2D lights.</summary>
        public static void ApplyMaterial(SpriteRenderer r)
        {
            if (!triedUnlit)
            {
                triedUnlit = true;
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                if (sh != null) unlit = new Material(sh);
            }
            if (unlit != null) r.sharedMaterial = unlit;
        }
    }
}
