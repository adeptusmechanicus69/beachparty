using UnityEngine;

namespace Polymorph
{
    /// <summary>Wobbles toward you. On death it splits into Minis of the OTHER two colours.</summary>
    public class Splitter : Enemy
    {
        float t;

        protected override string ArtName => "Splitter";
        protected override Sprite Shape => SpriteFactory.Diamond;

        public Splitter Init(Vector2 pos, int wave, Affinity aff)
        {
            InitEnemy(pos, aff, 17f, 40f + wave * 6f, 80f, 25f, 25);
            t = Random.Range(0f, 6f);
            return this;
        }

        protected override void Behave(float dt, GameManager g)
        {
            t += dt;
            var n = (g.Player.Pos - Pos).normalized;
            Vel = (n + U.Perp(n) * Mathf.Sin(t * 3f) * 0.8f).normalized * Speed;
            if (!hasArt) body.localScale = Vector3.one * Radius * 2f * (1f + Mathf.Sin(t * 6f) * 0.08f);
        }

        public override void OnDeath(GameManager g)
        {
            foreach (var a in Aff.All)
            {
                if (a == Affinity) continue;
                var o = U.RandomDir() * U.P(12f);
                g.SpawnEnemy<Mini>(Pos + o, a);
            }
        }
    }
}
