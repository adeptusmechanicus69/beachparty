using UnityEngine;

namespace Polymorph
{
    /// <summary>Plays a character's PixelLab "death" animation once where it died, then fades out.</summary>
    public class DeathFx : Entity
    {
        DirectionalAnimator anim;
        float hold = 0.6f;

        public DeathFx Init(Vector2 pos, string artKey, float height, Vector2 facing)
        {
            Pos = pos;
            SetupVisual(SpriteFactory.Square, Color.white, 1f, 5);
            anim = new DirectionalAnimator(sr);
            if (!anim.Load(artKey) || !anim.Has("death")) { Dead = true; sr.enabled = false; return this; }
            anim.SetHeight(body, height);
            anim.Play("death", facing, false, 14f);
            anim.Update(0f);
            sr.sortingOrder = 5;
            return this;
        }

        public override void Tick(float dt, GameManager g)
        {
            anim.Update(dt);
            if (!anim.Finished) return;
            hold -= dt;
            var c = sr.color; c.a = Mathf.Clamp01(hold / 0.6f); sr.color = c;
            if (hold <= 0f) Dead = true;
        }
    }
}
