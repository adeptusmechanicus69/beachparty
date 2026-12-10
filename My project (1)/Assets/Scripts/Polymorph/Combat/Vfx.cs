using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Loads PixelLab VFX strips from Resources/VFX/{name}.png.
    /// Each strip is one row of square frames (frame size = texture height).
    /// </summary>
    public static class VfxLib
    {
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        public static Sprite[] Frames(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (cache.TryGetValue(name, out var f)) return f;
            var tex = Resources.Load<Texture2D>("VFX/" + name);
            if (tex == null) { cache[name] = null; return null; }
            tex.filterMode = FilterMode.Point;
            int s = tex.height, n = Mathf.Max(1, tex.width / s);
            f = new Sprite[n];
            for (int i = 0; i < n; i++)
                f[i] = Sprite.Create(tex, new Rect(i * s, 0, s, s), new Vector2(0.5f, 0.5f), U.PX, 0, SpriteMeshType.FullRect);
            cache[name] = f;
            return f;
        }

        /// <summary>"crimson_red" / "violet_purple" / "toxic_green" for an affinity.</summary>
        public static string Col(Affinity a) =>
            a == Affinity.Blade ? "crimson_red" : a == Affinity.Arcane ? "violet_purple" : "toxic_green";
    }

    /// <summary>Plays a frame list on a SpriteRenderer.</summary>
    public class SpriteAnim : MonoBehaviour
    {
        Sprite[] frames;
        SpriteRenderer sr;
        float fps, t;
        bool loop;
        public bool Done { get; private set; }

        public static SpriteAnim Attach(SpriteRenderer sr, Sprite[] frames, float fps, bool loop)
        {
            var a = sr.GetComponent<SpriteAnim>();
            if (a == null) a = sr.gameObject.AddComponent<SpriteAnim>();
            a.sr = sr; a.frames = frames; a.fps = fps; a.loop = loop; a.t = 0f; a.Done = false;
            sr.sprite = frames[0];
            return a;
        }

        void Update()
        {
            if (frames == null || frames.Length == 0 || GameManager.I == null) return;
            if (GameManager.I.State == GameState.Paused || GameManager.I.State == GameState.Upgrade) return;
            t += Time.deltaTime;
            int i = Mathf.FloorToInt(t * fps);
            if (loop) i %= frames.Length;
            else if (i >= frames.Length) { i = frames.Length - 1; Done = true; }
            sr.sprite = frames[i];
        }
    }

    /// <summary>One-shot animated effect (hit sparks, explosions, rings...).</summary>
    public class Vfx : Entity
    {
        SpriteAnim anim;
        Entity follow;
        float maxLife;

        public Vfx Init(string name, Vector2 pos, float sizeWorld, float angleDeg, float fps, Entity followTarget = null)
        {
            var f = VfxLib.Frames(name);
            Pos = pos;
            follow = followTarget;
            if (f == null) { Dead = true; return this; }
            SetupVisual(f[0], Color.white, sizeWorld, 70);
            body.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            anim = SpriteAnim.Attach(sr, f, fps, false);
            sr.color = new Color(1f, 1f, 1f, Settings.VfxOpacity);
            maxLife = f.Length / fps + 0.1f;
            return this;
        }

        /// <summary>Draw on the ground under characters, faded (for big auras like the DJ bass pulse).</summary>
        public Vfx Under(float alpha = 0.55f)
        {
            if (sr != null)
            {
                sr.sortingOrder = -75;
                var c = sr.color; c.a *= alpha; sr.color = c;
            }
            return this;
        }

        public override void Tick(float dt, GameManager g)
        {
            if (follow != null && !follow.Dead) Pos = follow.Pos;
            maxLife -= dt;
            if (anim == null || anim.Done || maxLife <= 0f) Dead = true;
        }
    }
}

namespace Polymorph
{
    /// <summary>
    /// Glowing silhouette "afterimage" left behind a fast-moving sprite (boss dash trail).
    /// Uses the GUI/Text shader so the copy is a flat colour shape of the frame, then fades out.
    /// </summary>
    public class AfterImage : MonoBehaviour
    {
        static Material silhouette;
        SpriteRenderer r;
        float life, maxLife;
        Color col;

        public static void Spawn(SpriteRenderer src, Color color, float lifeSec, int orderOffset = -1)
        {
            if (src == null || src.sprite == null) return;
            if (silhouette == null)
            {
                var sh = Shader.Find("GUI/Text Shader");
                silhouette = sh != null ? new Material(sh) : null;
            }
            var go = new GameObject("AfterImage");
            var t = src.transform;
            go.transform.SetPositionAndRotation(t.position + new Vector3(0f, 0f, 0.01f), t.rotation);
            go.transform.localScale = t.lossyScale;
            var ai = go.AddComponent<AfterImage>();
            ai.r = go.AddComponent<SpriteRenderer>();
            if (silhouette != null) ai.r.sharedMaterial = silhouette; else SpriteFactory.ApplyMaterial(ai.r);
            ai.r.sprite = src.sprite;
            ai.r.flipX = src.flipX;
            ai.r.sortingOrder = src.sortingOrder + orderOffset;
            ai.col = color;
            ai.r.color = color;
            ai.life = ai.maxLife = lifeSec;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            float k = life / maxLife;
            var c = col; c.a = col.a * k * k;
            r.color = c;
        }
    }
}
