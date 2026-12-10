using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Plays 8-direction PixelLab animations from Resources.
    /// Preferred: one sheet per animation, Assets/Resources/Characters/{Key}/{anim}.png (see LoadSheet).
    /// Also supported: Assets/Resources/Characters/{Key}/{anim}/{direction}/frame_000.png ...
    /// anim = idle | walk | attack | hurt | death, direction = south, south-east, east, north-east,
    /// north, north-west, west, south-west. Optional: {Key}/rotations/{direction}.png as idle poses.
    /// If nothing is found the game keeps using the placeholder shape.
    /// </summary>
    public class DirectionalAnimator
    {
        public static readonly string[] Dirs = { "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east" };
        static readonly string[] AnimNames = { "idle", "walk", "run", "runattack", "attack", "hurt", "death" };
        static readonly Dictionary<string, Dictionary<string, Sprite[][]>> cache = new Dictionary<string, Dictionary<string, Sprite[][]>>();

        readonly SpriteRenderer sr;
        Dictionary<string, Sprite[][]> anims;
        string key, cur;
        int dir = 6;                 // south
        float t, fps = 10f;
        bool loop = true;

        public bool HasArt => anims != null && anims.Count > 0;
        public bool Finished { get; private set; }
        public string Current => cur;

        public DirectionalAnimator(SpriteRenderer sr) { this.sr = sr; }

        /// <summary>Fill the shared cache for a key without needing a renderer.</summary>
        public static void Preload(string key)
        {
            if (cache.ContainsKey(key)) return;
            new DirectionalAnimator(null).Load(key);
        }

        public bool Load(string newKey)
        {
            if (key == newKey) return HasArt;
            key = newKey;
            if (!cache.TryGetValue(newKey, out anims))
            {
                anims = new Dictionary<string, Sprite[][]>();
                foreach (var a in AnimNames)
                {
                    var sheet = LoadSheet(newKey, a);
                    if (sheet != null) { anims[a] = sheet; continue; }
                    var perDir = new Sprite[8][];
                    int found = 0;
                    for (int d = 0; d < 8; d++)
                    {
                        perDir[d] = Resources.LoadAll<Sprite>($"Characters/{newKey}/{a}/{Dirs[d]}").OrderBy(s => s.name).ToArray();
                        if (perDir[d].Length > 0) found++;
                    }
                    if (found > 0) { FillMissing(perDir); anims[a] = perDir; }
                }
                if (!anims.ContainsKey("idle"))
                {
                    var rot = new Sprite[8][];
                    int found = 0;
                    for (int d = 0; d < 8; d++)
                    {
                        var s = Resources.Load<Sprite>($"Characters/{newKey}/rotations/{Dirs[d]}");
                        rot[d] = s != null ? new[] { s } : new Sprite[0];
                        if (s != null) found++;
                    }
                    if (found > 0) { FillMissing(rot); anims["idle"] = rot; }
                }
                cache[newKey] = anims;
            }
            cur = null;
            if (HasArt) Play("idle", Vector2.zero, true);
            return HasArt;
        }

        /// <summary>
        /// Sheet format (made from the PixelLab export): Resources/Characters/{Key}/{anim}.png,
        /// 8 rows top-to-bottom in Dirs order (east, north-east, north, north-west, west, south-west, south, south-east),
        /// square frames left-to-right.
        /// </summary>
        static Sprite[][] LoadSheet(string key, string anim)
        {
            var tex = Resources.Load<Texture2D>($"Characters/{key}/{anim}");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            float fh = tex.height / 8f;
            if (fh < 1f) return null;
            // Frames are square in the source sheet. If Unity resized the texture on import
            // (non power-of-two), fall back to the known frame counts so the grid still lines up.
            int cols = Mathf.RoundToInt(tex.width / fh);
            bool square = Mathf.Abs(cols * fh - tex.width) < 0.5f && tex.height % 8 == 0;
            if (!square)
            {
                cols = anim == "idle" ? 1 : (anim == "walk" || anim == "run") ? 8 : 9;
                Debug.LogWarning($"[BEACH PARTY SWARM] {key}/{anim}.png was resized on import ({tex.width}x{tex.height}). " +
                                 "Use menu BEACH PARTY SWARM > Fix Art Import for crisp pixels.");
            }
            cols = Mathf.Max(1, cols);
            float fw = tex.width / (float)cols;
            var perDir = new Sprite[8][];
            for (int d = 0; d < 8; d++)
            {
                perDir[d] = new Sprite[cols];
                for (int c = 0; c < cols; c++)
                {
                    var r = new Rect(Mathf.Round(c * fw), Mathf.Round(tex.height - (d + 1) * fh), Mathf.Floor(fw), Mathf.Floor(fh));
                    var sp = Sprite.Create(tex, r, new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
                    sp.name = $"{key}_{anim}_{Dirs[d]}_{c:00}";
                    perDir[d][c] = sp;
                }
            }
            return perDir;
        }

        /// <summary>Missing directions borrow the nearest direction that exists.</summary>
        static void FillMissing(Sprite[][] perDir)
        {
            for (int d = 0; d < 8; d++)
            {
                if (perDir[d].Length > 0) continue;
                for (int k = 1; k <= 4; k++)
                {
                    var a = perDir[(d + k) % 8];
                    var b = perDir[(d - k + 8) % 8];
                    if (a.Length > 0) { perDir[d] = a; break; }
                    if (b.Length > 0) { perDir[d] = b; break; }
                }
            }
        }

        public bool Has(string anim) => anims != null && anims.ContainsKey(anim);

        /// <summary>
        /// Scale so the character's BASE pose (idle/rotation canvas) is worldHeight tall.
        /// Animation frames use a bigger canvas (room for swings), but every sprite shares
        /// 64 pixels-per-unit, so the character keeps the same size in every animation.
        /// </summary>
        public void SetHeight(Transform body, float worldHeight)
        {
            Sprite reference = null;
            if (anims.TryGetValue("idle", out var idle)) reference = idle.FirstOrDefault(f => f.Length > 0)?[0];
            if (reference == null) reference = anims.Values.First().First(f => f.Length > 0)[0];
            float h = reference.rect.height / reference.pixelsPerUnit;
            body.localScale = Vector3.one * (worldHeight / Mathf.Max(0.01f, h));
        }

        public void Play(string anim, Vector2 face, bool loopAnim, float framesPerSecond = 10f)
        {
            if (!HasArt) return;
            if (!anims.ContainsKey(anim)) anim = anims.ContainsKey("walk") && anim != "idle" ? "walk" : (anims.ContainsKey("idle") ? "idle" : anims.Keys.First());
            if (face.sqrMagnitude > 0.0001f) dir = DirIndex(face);
            if (anim != cur) { cur = anim; t = 0f; Finished = false; }
            loop = loopAnim;
            fps = framesPerSecond;
        }

        /// <summary>Show one exact frame of an animation and freeze there (e.g. a charge pose held mid-dash).</summary>
        public void Hold(string anim, Vector2 face, int frame)
        {
            if (!HasArt || !anims.ContainsKey(anim)) return;
            if (face.sqrMagnitude > 0.0001f) dir = DirIndex(face);
            cur = anim; loop = false; Finished = false;
            var frames = anims[anim][dir];
            if (frames.Length == 0) return;
            int i = Mathf.Clamp(frame, 0, frames.Length - 1);
            t = i / Mathf.Max(1f, fps);
            if (sr != null) sr.sprite = frames[i];
        }

        /// <summary>Restart the current animation from frame 0 (e.g. a new attack swing).</summary>
        public void Restart() { t = 0f; Finished = false; }

        public void Update(float dt)
        {
            if (!HasArt || cur == null) return;
            var frames = anims[cur][dir];
            if (frames.Length == 0) return;
            t += dt;
            int i = Mathf.FloorToInt(t * fps);
            if (loop) i %= frames.Length;
            else if (i >= frames.Length - 1) { i = frames.Length - 1; Finished = true; }
            if (sr != null) sr.sprite = frames[i];
        }

        public static int DirIndex(Vector2 v)
        {
            float deg = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            int i = Mathf.RoundToInt(deg / 45f);
            return ((i % 8) + 8) % 8;
        }
    }
}
