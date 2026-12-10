using UnityEngine;

namespace Polymorph
{
    public class Particle : Entity
    {
        float life, maxLife;

        public Particle Init(Vector2 pos, Color color, float speedPx)
        {
            Pos = pos;
            Radius = U.P(Random.Range(1.5f, 3.5f));
            Vel = U.RandomDir() * U.P(Random.Range(speedPx * 0.25f, speedPx));
            life = maxLife = Random.Range(0.3f, 0.7f);
            SetupVisual(SpriteFactory.Square, color, Radius * 2f, 55);
            return this;
        }

        public override void Tick(float dt, GameManager g)
        {
            base.Tick(dt, g);
            Vel *= Mathf.Pow(0.92f, dt * 60f);
            life -= dt;
            var c = baseColor; c.a = Mathf.Max(0f, life / maxLife); sr.color = c;
            if (life <= 0f) Dead = true;
        }
    }
}
