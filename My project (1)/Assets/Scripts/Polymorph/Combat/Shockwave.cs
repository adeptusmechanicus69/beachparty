using UnityEngine;

namespace Polymorph
{
    /// <summary>Expanding ring used by Nova, Volley, form swaps and the boss.</summary>
    public class Shockwave : Entity
    {
        float maxR, life, dur;

        public Shockwave Init(Vector2 pos, float maxRadius, Color color, float duration)
        {
            Pos = pos; maxR = maxRadius; life = dur = duration;
            SetupVisual(SpriteFactory.Ring, color, 0.01f, 60);
            return this;
        }

        public override void Tick(float dt, GameManager g)
        {
            life -= dt;
            Radius = maxR * (1f - life / dur);
            body.localScale = Vector3.one * Mathf.Max(0.01f, Radius * 2f);
            var c = baseColor; c.a = Mathf.Max(0f, life / dur); sr.color = c;
            if (life <= 0f) Dead = true;
        }
    }
}
