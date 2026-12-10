using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    public enum Team { Player, Enemy }

    public class Bullet : Entity
    {
        public Team Team;
        public Affinity Aff;
        public float Damage;
        public bool Pierce;
        public float Life;
        public readonly HashSet<Enemy> Hits = new HashSet<Enemy>();

        public Bullet Init(Vector2 pos, Vector2 dir, float speedPx, float damage, Team team, Affinity aff, Color color, float radiusPx, bool pierce, float life)
        {
            Pos = pos;
            Vel = dir.normalized * U.P(speedPx);
            Damage = damage; Team = team; Aff = aff; Pierce = pierce; Life = life;
            Radius = U.P(radiusPx);
            bool streak = radiusPx <= 3f;
            var anim = VfxLib.Frames(AnimName(team, aff, streak));
            var art = anim == null ? Resources.Load<Sprite>(ArtPath(team, aff, streak)) : null;
            if (anim != null)
            {
                SetupVisual(anim[0], Color.white, Radius * 2f * SizeMul(AnimName(team, aff, streak), streak, team), 40);
                SpriteAnim.Attach(sr, anim, AnimName(team, aff, streak).StartsWith("bps_") ? 12f : 18f, true);
            }
            else if (art != null)
            {
                SetupVisual(art, Color.white, Radius * 2f * (streak ? 6f : 2.6f), 40);
            }
            else
            {
                SetupVisual(streak ? SpriteFactory.Square : SpriteFactory.Circle, color, Radius * 2f, 40);
                if (streak) body.localScale = new Vector3(U.P(16f), U.P(3f), 1f);
            }
            body.localRotation = Quaternion.Euler(0f, 0f, U.Angle(Vel) * Mathf.Rad2Deg);
            if (team == Team.Player && sr != null && Settings.VfxOpacity < 1f) { var c = sr.color; c.a *= Settings.VfxOpacity; sr.color = c; }
            return this;
        }

        /// <summary>Animated PixelLab projectile for this team/colour.</summary>
        static string AnimName(Team team, Affinity aff, bool streak)
        {
            // beach-party PixelLab VFX first; the older colour packs are the fallback
            string nb = team == Team.Enemy ? "bps_enemy_bullet_" + Polymorph.Aff.Suffix(aff)
                      : streak ? (aff == Affinity.Ranger ? "bps_water_arrow" : null)
                      : aff == Affinity.Arcane ? "bps_bubble_orb" : aff == Affinity.Blade ? "bps_blade_wave" : null;
            if (nb != null && VfxLib.Frames(nb) != null) return nb;
            string c = VfxLib.Col(aff);
            if (team == Team.Enemy)
                return aff == Affinity.Arcane ? "violet_purple_energy_cannon_bolt" : c + "_energy_cannon_bolt";
            if (streak) return aff == Affinity.Ranger ? "toxic_green_glowing_energy_arrow_flying_" : c + "_bullet_trail_streak";
            if (aff == Affinity.Arcane) return "violet_purple_glowing_magic_orb_projecti";
            return aff == Affinity.Blade ? "small_crimson_red_dark_magic_orb_bullet" : "small_toxic_green_dark_magic_orb_bullet";
        }

        /// <summary>Display size (x the hit diameter) per art: the PixelLab frames carry different amounts of padding.</summary>
        static float SizeMul(string anim, bool streak, Team team)
        {
            switch (anim)
            {
                case "bps_bubble_orb": return 1.8f;
                case "bps_water_arrow": return 7.5f;
                case "bps_blade_wave": return 3.4f;
                case "bps_dj_note": return 9f;
                case "bps_homing_arrow": return 10f;
            }
            if (anim != null && anim.StartsWith("bps_enemy_bullet")) return 6f;
            return streak ? 7f : team == Team.Enemy ? 3.6f : 3.2f;
        }

        /// <summary>Swap the projectile art (e.g. the DJ boss fires music notes).</summary>
        public Bullet SetArt(string anim, float fps = 12f)
        {
            var f = VfxLib.Frames(anim);
            if (f == null || sr == null) return this;
            SetupVisual(f[0], Color.white, Radius * 2f * SizeMul(anim, false, Team), 40);
            SpriteAnim.Attach(sr, f, fps, true);
            body.localRotation = Quaternion.Euler(0f, 0f, U.Angle(Vel) * Mathf.Rad2Deg);
            return this;
        }

        /// <summary>Optional art: Resources/VFX/bullet_{team}_{R|P|G} or arrow_{R|P|G}.</summary>
        static string ArtPath(Team team, Affinity aff, bool streak)
        {
            string s = Polymorph.Aff.Suffix(aff);
            if (team == Team.Enemy) return "VFX/bullet_enemy_" + s;
            return streak ? "VFX/arrow_" + s : "VFX/orb_" + s;
        }

        /// <summary>Blade parry: the bullet changes team and flies back.</summary>
        public void Reflect(float damageMul = 1f)
        {
            Team = Team.Player;
            Aff = Affinity.Blade;
            Damage = 22f * damageMul;
            baseColor = Polymorph.Aff.Col(Affinity.Blade);
            var rf = VfxLib.Frames("crimson_red_energy_cannon_bolt");
            if (rf != null && sr != null) { SpriteAnim.Attach(sr, rf, 18f, true); sr.color = Color.white; }
            else if (sr != null) sr.color = baseColor;
            Vel *= -1.5f;
            Life = 1.5f;
            body.localRotation = Quaternion.Euler(0f, 0f, U.Angle(Vel) * Mathf.Rad2Deg);
        }

        // ---------- homing (Ranger special) ----------
        Enemy homingTarget;
        float homingTurn;      // radians per second, 0 = straight

        public void MakeHoming(Enemy target, float turnRate)
        {
            homingTarget = target;
            homingTurn = turnRate;
        }

        void Steer(float dt, GameManager g)
        {
            if (homingTarget == null || homingTarget.Dead || Hits.Contains(homingTarget))
            {
                // retarget: nearest enemy we have not hit yet
                homingTarget = null;
                float best = float.MaxValue;
                foreach (var e in g.Enemies)
                {
                    if (e.Dead || Hits.Contains(e)) continue;
                    float d = (e.Pos - Pos).sqrMagnitude;
                    if (d < best) { best = d; homingTarget = e; }
                }
                if (homingTarget == null) return;
            }
            float speed = Vel.magnitude;
            float cur = U.Angle(Vel), want = U.Angle(homingTarget.Pos - Pos);
            float diff = Mathf.DeltaAngle(cur * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float step = Mathf.Clamp(diff, -homingTurn * dt, homingTurn * dt);
            Vel = U.Dir(cur + step) * speed;
            body.localRotation = Quaternion.Euler(0f, 0f, U.Angle(Vel) * Mathf.Rad2Deg);
        }

        public override void Tick(float dt, GameManager g)
        {
            if (homingTurn > 0f && Team == Team.Player) Steer(dt, g);
            base.Tick(dt, g);
            Life -= dt;
            var h = g.ViewHalf + Vector2.one * 1.5f;
            var d = Pos - g.ViewCenter;
            if (Life <= 0f || Mathf.Abs(d.x) > h.x || Mathf.Abs(d.y) > h.y) Dead = true;
        }
    }
}
