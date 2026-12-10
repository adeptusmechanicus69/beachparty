using UnityEngine;

namespace Polymorph
{
    /// <summary>ABSTRACT: every pickup decides what Apply() does.</summary>
    public abstract class Pickup : Entity
    {
        float life = 9f, t;
        Vector2 home;

        protected abstract Color PickupColor { get; }
        protected abstract string ArtName { get; }
        /// <summary>Animated PixelLab strip in Resources/VFX (optional).</summary>
        protected virtual string AnimName => null;
        public abstract void Apply(Player p, GameManager g);

        public Pickup Init(Vector2 pos)
        {
            Pos = home = pos;
            Radius = U.P(11f);
            var anim = VfxLib.Frames(AnimName);
            var art = anim == null ? Resources.Load<Sprite>("VFX/" + ArtName) : null;
            if (anim != null)
            {
                SetupVisual(anim[0], Color.white, Radius * 2f * 1.9f, 20);
                SpriteAnim.Attach(sr, anim, 12f, true);
            }
            else SetupVisual(art != null ? art : SpriteFactory.Circle, art != null ? Color.white : PickupColor, Radius * 2f * (art != null ? 1.6f : 1f), 20);
            return this;
        }

        public override void Tick(float dt, GameManager g)
        {
            life -= dt; t += dt;
            Pos = home + Vector2.up * U.P(Mathf.Sin(t * 4f) * 3f);
            sr.enabled = !(life < 2.5f && Mathf.FloorToInt(life * 8f) % 2 == 1);
            if (life <= 0f) Dead = true;
        }
    }
}
