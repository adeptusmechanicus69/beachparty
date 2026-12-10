using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>Blade's arc. Damages enemies inside it and reflects enemy bullets (parry).</summary>
    public class Slash : Entity
    {
        Player owner;
        float angle, damage, life;
        const float MaxLife = 0.14f, Half = 1.05f;
        readonly HashSet<Enemy> hits = new HashSet<Enemy>();

        public Slash Init(Player p, Vector2 dir, float dmg, float rangeMul = 1f)
        {
            owner = p;
            Pos = p.Pos;
            angle = U.Angle(dir);
            damage = dmg;
            life = MaxLife;
            Radius = U.P(72f) * rangeMul;
            var anim = VfxLib.Frames("bps_blade_slash") ?? VfxLib.Frames("crimson_red_wide_sword_slash_crescent");
            bool newArt = VfxLib.Frames("bps_blade_slash") != null;
            var art = anim == null ? Resources.Load<Sprite>("VFX/slash_R") : null;
            if (anim != null)
            {
                SetupVisual(anim[0], Color.white, Radius * (newArt ? 2.7f : 2.2f), 45);
                SpriteAnim.Attach(sr, anim, anim.Length / 0.2f, false);
            }
            else SetupVisual(art != null ? art : SpriteFactory.Wedge, art != null ? Color.white : p.Color, Radius * 2f, 45);
            transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            return this;
        }

        bool InArc(Vector2 p, float extra = 0f)
        {
            var d = p - Pos;
            if (d.magnitude > Radius + extra) return false;
            float da = Mathf.Abs(Mathf.DeltaAngle(U.Angle(d) * Mathf.Rad2Deg, angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
            return da < Half;
        }

        public override void Tick(float dt, GameManager g)
        {
            Pos = owner.Pos;
            life -= dt;
            if (life <= 0f) { Dead = true; return; }
            var c = baseColor; c.a = life / MaxLife * (sr.sprite == SpriteFactory.Wedge ? 0.55f : 1f);
            sr.color = c;
            foreach (var e in g.Enemies)
                if (!e.Dead && !hits.Contains(e) && InArc(e.Pos, e.Radius)) { hits.Add(e); e.TakeHit(damage, Affinity.Blade, g); (g.Player?.Forms[0] as BladeForm)?.OnSlashHit(); }
            foreach (var b in g.Bullets)
                if (b.Team == Team.Enemy && InArc(b.Pos))
                {
                    b.Reflect(owner.ParryMul);
                    g.AddEffect(g.Create<FloatText>("Parry").Init(b.Pos, "PARRY", Aff.Col(Affinity.Blade), 12));
                    g.Fx("bps_parry", b.Pos, 80f, 0f, 28f);
                }
        }
    }
}
