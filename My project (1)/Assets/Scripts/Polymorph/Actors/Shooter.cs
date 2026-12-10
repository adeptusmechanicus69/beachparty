using UnityEngine;

namespace Polymorph
{
    /// <summary>Keeps its distance, strafes and fires bullets.</summary>
    public class Shooter : Enemy
    {
        float fireTimer;
        float side;

        protected override float MeleeReach => 0f;
        protected override string ArtName => "Shooter";
        protected override Sprite Shape => SpriteFactory.Arrow;
        protected override bool FaceVelocity => false;

        public Shooter Init(Vector2 pos, int wave, Affinity aff)
        {
            InitEnemy(pos, aff, 13f, 30f + wave * 5f, 95f, 15f, 20);
            fireTimer = Random.Range(1f, 2f);
            side = Random.value < 0.5f ? 1f : -1f;
            return this;
        }

        protected override void Behave(float dt, GameManager g)
        {
            var to = g.Player.Pos - Pos;
            float d = to.magnitude;
            var n = to.normalized;
            if (d > U.P(290f)) Vel = n * Speed;
            else if (d < U.P(200f)) Vel = -n * Speed;
            else Vel = U.Perp(n) * Speed * 0.7f * side;
            facing = n;
            if (!hasArt) body.localRotation = Quaternion.Euler(0f, 0f, U.Angle(n) * Mathf.Rad2Deg);

            fireTimer -= dt;
            if (fireTimer <= 0f)
            {
                fireTimer = Random.Range(1.4f, 2.1f);
                attackAnim = 0.6f;
                g.Fx(VfxLib.Col(Affinity) + "_cannon_muzzle_flash", Pos + n * (Radius + U.P(10f)), 40f, U.Angle(n) * Mathf.Rad2Deg, 34f);
                g.SpawnBullet(Pos + n * (Radius + U.P(4f)), n, 290f, 10f * MinionDamageMul, Team.Enemy, Affinity, Aff.Hex("#ffe1e6"), 5f, false, 3f);
            }
        }
    }
}
