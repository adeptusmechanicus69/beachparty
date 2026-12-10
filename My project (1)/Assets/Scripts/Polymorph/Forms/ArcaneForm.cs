using UnityEngine;

namespace Polymorph
{
    /// <summary>Piercing orb. Special: Nova (big area damage + clears enemy bullets).</summary>
    public class ArcaneForm : Form
    {
        public ArcaneForm() : base(Affinity.Arcane, 245f, 0.4f, 3.4f, "Nova") { }

        public override void Attack(Player p, GameManager g, Vector2 dir)
        {
            Audio.Play("sfx_orb", 0.6f, 0.1f);
            g.SpawnBullet(p.Muzzle(dir), dir, 380f, p.Dmg(36f * p.OrbPower), Team.Player, Key, Color, 11f * p.OrbPower, true, 2.6f);
        }

        protected override void Special(Player p, GameManager g, Vector2 dir)
        {
            float R = U.P(225f);
            g.AddEffect(g.Create<Shockwave>("Nova").Init(p.Pos, R, Color, 0.4f));
            g.Fx("bps_arcane_cast", p.Pos, 200f, 0f, 24f, p);
            g.Fx("bps_nova", p.Pos, 225f * 2.3f, 0f, 20f, p);
            foreach (var e in g.Enemies)
                if ((e.Pos - p.Pos).magnitude < R + e.Radius)
                {
                    e.TakeHit(p.Dmg(90f), Key, g);
                    var push = (e.Pos - p.Pos).normalized;
                    if (!(e is Boss)) e.Pos += push * U.P(60f);          // shove enemies out of your face
                }
            foreach (var b in g.Bullets)
                if (b.Team == Team.Enemy && (b.Pos - p.Pos).magnitude < R) b.Dead = true;
            g.Shake(10f);
            Audio.Play("sfx_nova", 1f, 0.03f);
            if (p.NovaHeal > 0f) p.Heal(p.NovaHeal);
        }
    }
}
