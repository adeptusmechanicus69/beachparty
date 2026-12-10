using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Decorative beach props scattered deterministically per world chunk around the camera.
    /// Sprites come from Resources/Props:  big_*  = tall props (palm, umbrella, lounger...)
    ///                                      flat_* = ground decals (towel, starfish, shell...) drawn under everyone
    ///                                      anything else = small standing props.
    /// Names containing "ball" can be kicked by the player.
    /// </summary>
    public class PropField : MonoBehaviour
    {
        const float Chunk = 9f;          // world units per chunk
        const int Radius = 2;            // chunks kept around the camera

        class Prop { public Transform t; public SpriteRenderer sr; public bool flat, ball; public Vector2 vel; }

        readonly List<Sprite> big = new List<Sprite>(), small = new List<Sprite>(), flat = new List<Sprite>();
        readonly Dictionary<long, List<Prop>> chunks = new Dictionary<long, List<Prop>>();
        readonly List<long> drop = new List<long>();
        Transform root;
        int seed;

        void Awake()
        {
            foreach (var tex in Resources.LoadAll<Texture2D>("Props"))
            {
                tex.filterMode = FilterMode.Point;
                var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.06f), U.PX, 0, SpriteMeshType.FullRect);
                s.name = tex.name;
                string n = tex.name.ToLowerInvariant();
                if (n.StartsWith("big_")) big.Add(s);
                else if (n.StartsWith("flat_")) flat.Add(s);
                else small.Add(s);
            }
            root = new GameObject("Props").transform;
            Reseed();
        }

        public void Reseed()
        {
            seed = Random.Range(1, 1 << 20);
            foreach (var kv in chunks) foreach (var p in kv.Value) if (p.t) Destroy(p.t.gameObject);
            chunks.Clear();
        }

        static uint Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(s * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return h;
            }
        }

        void LateUpdate()
        {
            if (big.Count + small.Count + flat.Count == 0) return;
            var g = GameManager.I;
            if (g == null) return;
            Vector2 c = g.ViewCenter;
            int cx = Mathf.FloorToInt(c.x / Chunk), cy = Mathf.FloorToInt(c.y / Chunk);

            for (int x = cx - Radius; x <= cx + Radius; x++)
                for (int y = cy - Radius; y <= cy + Radius; y++)
                {
                    long key = ((long)x << 32) ^ (uint)y;
                    if (!chunks.ContainsKey(key)) chunks[key] = Build(x, y);
                }

            drop.Clear();
            foreach (var kv in chunks)
            {
                int x = (int)(kv.Key >> 32), y = (int)(uint)kv.Key;
                if (Mathf.Abs(x - cx) > Radius + 1 || Mathf.Abs(y - cy) > Radius + 1) drop.Add(kv.Key);
            }
            foreach (var k in drop) { foreach (var p in chunks[k]) if (p.t) Destroy(p.t.gameObject); chunks.Remove(k); }

            Vector2 pl = g.Player != null ? g.Player.Pos : new Vector2(9999, 9999);
            float dt = Time.deltaTime;
            Color mood = Color.Lerp(Color.white, Color.Lerp(g.MoodColor, new Color(0.35f, 0.3f, 0.45f), 0.45f), g.BossMood * 0.6f);
            foreach (var kv in chunks)
                foreach (var p in kv.Value)
                {
                    if (!p.t) continue;
                    if (p.ball)
                    {
                        Vector2 pos = p.t.position;
                        Vector2 d = pos - pl;
                        if (d.sqrMagnitude < 0.8f * 0.8f && d.sqrMagnitude > 0.0001f) p.vel = d.normalized * 9f;
                        pos += p.vel * dt;
                        p.vel *= Mathf.Exp(-2.2f * dt);
                        p.t.position = pos;
                        p.t.Rotate(0, 0, -p.vel.x * 120f * dt);
                    }
                    // props always draw under characters; big ones fade when someone stands on them
                    if (!p.flat)
                    {
                        var b = p.sr.bounds;
                        bool over = b.Contains(new Vector3(pl.x, pl.y, b.center.z));
                        var col = p.sr.color;
                        float a = Mathf.MoveTowards(col.a, over ? 0.45f : 1f, dt * 4f);
                        p.sr.color = new Color(mood.r, mood.g, mood.b, a);
                    }
                    else p.sr.color = mood;
                }
        }

        List<Prop> Build(int x, int y)
        {
            var list = new List<Prop>();
            uint h = Hash(x, y, seed);
            if (x == 0 && y == 0) return list;               // keep the spawn area clear
            int nBig = big.Count > 0 ? (int)(h % 3) : 0;               // 0-2
            int nSmall = small.Count > 0 ? 1 + (int)((h >> 4) % 3) : 0; // 1-3
            int nFlat = flat.Count > 0 ? (int)((h >> 8) % 3) : 0;       // 0-2
            var rng = new System.Random((int)h);
            for (int i = 0; i < nBig; i++) list.Add(Make(big, rng, x, y, 1.1f, false));
            for (int i = 0; i < nSmall; i++) list.Add(Make(small, rng, x, y, 0.7f, false));
            for (int i = 0; i < nFlat; i++) list.Add(Make(flat, rng, x, y, 0.7f, true));
            return list;
        }

        Prop Make(List<Sprite> set, System.Random rng, int cx, int cy, float scale, bool isFlat)
        {
            var s = set[rng.Next(set.Count)];
            var go = new GameObject(s.name);
            go.transform.SetParent(root, false);
            float px = (cx + 0.08f + (float)rng.NextDouble() * 0.84f) * Chunk;
            float py = (cy + 0.08f + (float)rng.NextDouble() * 0.84f) * Chunk;
            go.transform.position = new Vector3(px, py, 0.5f);
            var sr = go.AddComponent<SpriteRenderer>();
            SpriteFactory.ApplyMaterial(sr);
            sr.sprite = s;
            sr.flipX = rng.Next(2) == 0;
            go.transform.localScale = Vector3.one * scale;
            sr.sortingOrder = isFlat ? -90 : -80;
            return new Prop { t = go.transform, sr = sr, flat = isFlat, ball = s.name.ToLowerInvariant().Contains("ball") };
        }
    }
}
