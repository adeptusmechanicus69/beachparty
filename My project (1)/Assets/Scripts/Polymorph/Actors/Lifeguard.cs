using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// LIFEGUARD: a tank wrapped in TWO shield layers of the two colours it is NOT.
    /// Break the outer layer with its colour, then the inner one with the next colour,
    /// then hit the body with the last one: you have to cycle through all three forms.
    /// </summary>
    public class Lifeguard : Enemy
    {
        // own PixelLab art (Lifeguard_R/P/G) when it is in the project, the Tank art until then
        static string artName;
        protected override string ArtName
        {
            get
            {
                if (artName == null) artName = Resources.Load<Texture2D>("Characters/Lifeguard_R/idle") != null ? "Lifeguard" : "Tank";
                return artName;
            }
        }
        protected override Sprite Shape => SpriteFactory.CoreSquare;
        protected override float ArtHeight => Radius * 2f * 2.0f;

        public Lifeguard Init(Vector2 pos, int wave, Affinity aff)
        {
            InitEnemy(pos, aff, 24f, 130f + wave * 16f, 58f, 40f, 70);
            var outer = Aff.RandomExcept(aff);
            Affinity inner = aff;
            foreach (var a in Aff.All) if (a != aff && a != outer) inner = a;
            MakeDoubleShield(outer, MaxHp * 0.45f, inner, MaxHp * 0.45f);
            return this;
        }

        protected override void Behave(float dt, GameManager g)
        {
            Vel = (g.Player.Pos - Pos).normalized * Speed;
            if (!hasArt) body.Rotate(0f, 0f, 0.5f * Mathf.Rad2Deg * dt);
        }
    }
}
