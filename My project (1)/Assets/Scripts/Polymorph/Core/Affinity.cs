using UnityEngine;

namespace Polymorph
{
    /// <summary>The three element colours. Every enemy is weak to exactly one.</summary>
    public enum Affinity { Blade, Arcane, Ranger }

    public static class Aff
    {
        public static readonly Affinity[] All = { Affinity.Blade, Affinity.Arcane, Affinity.Ranger };

        // Tuned so the three also differ in BRIGHTNESS (dark / mid / light) and stay readable
        // for colour-blind players and in greyscale. Shapes (SpriteFactory.Glyph) carry the rest.
        // Palettes (Settings.Palette): 0 default, 1 Okabe-Ito colour-blind safe, 2 high contrast.
        public static readonly string[] PaletteNames = { "DEFAULT", "COLOUR-BLIND", "HIGH CONTRAST" };
        static readonly Color[][] Palettes =
        {
            new[] { Hex("#ff6a3d"), Hex("#9a5cf5"), Hex("#8dffa0") },   // vermilion (mid) / violet (dark) / mint (light)
            new[] { Hex("#e69f00"), Hex("#cc79a7"), Hex("#56b4e9") },   // Okabe-Ito orange / reddish purple / sky blue
            new[] { Hex("#ff3b30"), Hex("#5b2cff"), Hex("#f5ff5a") },   // red / deep blue-violet / yellow (big brightness gaps)
        };

        public static Color Col(Affinity a)
        {
            var p = Palettes[Mathf.Clamp(Settings.Palette, 0, Palettes.Length - 1)];
            return p[Mathf.Clamp((int)a, 0, 2)];
        }

        public static string Name(Affinity a) => a.ToString();

        /// <summary>Suffix used for art folders: Chaser_R / Chaser_P / Chaser_G.</summary>
        public static string Suffix(Affinity a)
        {
            switch (a)
            {
                case Affinity.Blade: return "R";
                case Affinity.Arcane: return "P";
                default: return "G";
            }
        }

        public static Affinity Random() => All[UnityEngine.Random.Range(0, All.Length)];

        public static Affinity RandomExcept(Affinity x)
        {
            Affinity r;
            do { r = Random(); } while (r == x);
            return r;
        }

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }
    }

    /// <summary>The prototype was tuned in pixels (900x600). 50 px = 1 Unity unit.</summary>
    public static class U
    {
        public const float PX = 50f;
        public static float P(float px) => px / PX;

        public static Vector2 Rotate(Vector2 v, float rad)
        {
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public static Vector2 Perp(Vector2 v) => new Vector2(-v.y, v.x);
        public static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x);
        public static Vector2 Dir(float rad) => new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        public static Vector2 RandomDir() => Dir(UnityEngine.Random.Range(0f, Mathf.PI * 2f));
    }
}
