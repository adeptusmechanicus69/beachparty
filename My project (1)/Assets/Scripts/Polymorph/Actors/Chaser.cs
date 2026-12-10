using UnityEngine;

namespace Polymorph
{
    /// <summary>Runs straight at the player.</summary>
    public class Chaser : Enemy
    {
        protected override string ArtName => "Chaser";
        protected override Sprite Shape => SpriteFactory.Circle;

        public virtual Chaser Init(Vector2 pos, int wave, Affinity aff)
        {
            InitEnemy(pos, aff, 12f, 22f + wave * 4f, 112f + wave * 5f, 28f, 10);
            return this;
        }

        protected override void Behave(float dt, GameManager g)
        {
            Vel = (g.Player.Pos - Pos).normalized * Speed;
        }
    }
}
