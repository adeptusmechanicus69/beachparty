using UnityEngine;

namespace Polymorph
{
    /// <summary>Slow, huge HP, hits hard.</summary>
    public class Tank : Enemy
    {
        protected override string ArtName => "Tank";
        protected override Sprite Shape => SpriteFactory.CoreSquare;
        protected override float ArtHeight => Radius * 2f * 1.9f;

        public Tank Init(Vector2 pos, int wave, Affinity aff)
        {
            InitEnemy(pos, aff, 22f, 110f + wave * 14f, 55f, 45f, 40);
            return this;
        }

        protected override void Behave(float dt, GameManager g)
        {
            Vel = (g.Player.Pos - Pos).normalized * Speed;
            if (!hasArt) body.Rotate(0f, 0f, 0.6f * Mathf.Rad2Deg * dt);
        }
    }
}
