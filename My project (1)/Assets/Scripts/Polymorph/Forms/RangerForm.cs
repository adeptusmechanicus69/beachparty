using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Fast triple shot. Special: HOMING ARROWS - a fan of arrows that each lock onto a different
    /// nearby enemy and curve after it. Extra arrows from upgrades add more homing arrows too.
    /// </summary>
    public class RangerForm : Form
    {
        public RangerForm() : base(Affinity.Ranger, 255f, 0.25f, 3.2f, "Homing Arrows") { }

        public override void Attack(Player p, GameManager g, Vector2 dir)
        {
            int n = 3 + p.ExtraArrows;                      // Split Arrow upgrade adds more
            Audio.Play("sfx_arrow", 0.5f, 0.12f, 0.06f);
            float spread = 0.15f;
            for (int i = 0; i < n; i++)
            {
                var d = U.Rotate(dir, (i - (n - 1) / 2f) * spread);
                g.SpawnBullet(p.Muzzle(d), d, 700f, p.Dmg(10f), Team.Player, Key, Color, 3f, false, 2f);
            }
        }

        protected override void Special(Player p, GameManager g, Vector2 dir)
        {
            int n = 8 + p.ExtraArrows * 2;

            // targets: nearest enemies first, each arrow gets its own if there are enough
            var targets = new List<Enemy>();
            foreach (var e in g.Enemies) if (!e.Dead) targets.Add(e);
            targets.Sort((a, b) => (a.Pos - p.Pos).sqrMagnitude.CompareTo((b.Pos - p.Pos).sqrMagnitude));

            for (int i = 0; i < n; i++)
            {
                // fan out behind/around the aim so the arrows visibly curve in
                float t = n == 1 ? 0f : i / (float)(n - 1) - 0.5f;
                var d = U.Rotate(dir, t * 2.4f);
                var b = g.SpawnBullet(p.Muzzle(d), d, 560f, p.Dmg(24f), Team.Player, Key, Color, 3f, false, 3f);
                b.MakeHoming(targets.Count > 0 ? targets[i % targets.Count] : null, 9f);
                b.SetArt("bps_homing_arrow", 14f);
            }
            g.AddEffect(g.Create<Shockwave>("Volley").Init(p.Pos, U.P(60f), Color, 0.25f));
            Audio.Play("sfx_homing", 1f, 0.03f);
            g.Fx("toxic_green_arrow_volley_light_burst", p.Pos, 150f, 0f, 30f, p);
            g.Fx("bps_volley_burst", p.Muzzle(dir), 190f, U.Angle(dir) * Mathf.Rad2Deg, 20f);
        }
    }
}
