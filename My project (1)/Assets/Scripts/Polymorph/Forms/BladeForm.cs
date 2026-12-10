using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Melee arc that also parries enemy bullets.
    /// Special: ALPHA STRIKE (like Master Yi's Q) - vanish, blink between up to 4 enemies near the
    /// cursor striking each one, untargetable the whole time. Every slash that lands shaves time
    /// off the cooldown, so aggressive play keeps it rolling.
    /// </summary>
    public class BladeForm : Form
    {
        public const int MaxStrikes = 4;
        const float CastRangePx = 360f, BounceRangePx = 240f;

        public BladeForm() : base(Affinity.Blade, 265f, 0.3f, 4f, "Alpha Strike") { }

        public override void Attack(Player p, GameManager g, Vector2 dir)
        {
            g.AddEffect(g.Create<Slash>("Slash").Init(p, dir, p.Dmg(30f), p.BladeRange));
            Audio.Play("sfx_slash", 0.7f, 0.1f);
        }

        protected override void Special(Player p, GameManager g, Vector2 dir)
        {
            // first target: the enemy closest to the cursor, within cast range of the player
            Enemy first = null;
            float best = float.MaxValue, cast = U.P(CastRangePx);
            Vector2 cursor = g.Input.MouseWorld;
            foreach (var e in g.Enemies)
            {
                if (e.Dead || (e.Pos - p.Pos).magnitude > cast + e.Radius) continue;
                float d = (e.Pos - cursor).sqrMagnitude;
                if (d < best) { best = d; first = e; }
            }
            if (first == null)
            {
                // nothing in range: a quick blink-dash so the button never feels dead
                p.StartDash(dir, 0.16f);
                Audio.Play("sfx_swap", 0.8f);
                g.Shake(5f);
                return;
            }

            // bounce targets: nearest other enemies around the first one
            var near = new List<Enemy>();
            float bounce = U.P(BounceRangePx);
            foreach (var e in g.Enemies)
                if (!e.Dead && e != first && (e.Pos - first.Pos).magnitude < bounce) near.Add(e);
            near.Sort((a, b) => (a.Pos - first.Pos).sqrMagnitude.CompareTo((b.Pos - first.Pos).sqrMagnitude));

            var targets = new List<Enemy> { first };
            int maxStrikes = MaxStrikes + p.AlphaExtra;
            for (int i = 0; i < near.Count && targets.Count < maxStrikes; i++) targets.Add(near[i]);
            // a lone target eats the spare strikes (like hitting a single champion)
            int extra = 0;
            while (targets.Count + extra < maxStrikes && targets.Count == 1 && extra < 1) extra++;
            for (int i = 0; i < extra; i++) targets.Add(first);

            p.StartAlphaStrike(targets, g);
            Audio.Play("sfx_alpha", 1f, 0.03f);
        }

        /// <summary>Called by Slash for each enemy hit: on-hit cooldown refund (Yi's passive feel).</summary>
        public void OnSlashHit() => Refund(0.35f);

        public override void Tick(float dt, Player p, GameManager g)
        {
            base.Tick(dt, p, g);
            if (p.DashTime <= 0f) return;
            foreach (var e in g.Enemies)
                if (!e.Dead && !p.DashHits.Contains(e) && p.Collides(e))
                {
                    p.DashHits.Add(e);
                    e.TakeHit(p.Dmg(45f), Key, g);
                }
        }
    }
}
