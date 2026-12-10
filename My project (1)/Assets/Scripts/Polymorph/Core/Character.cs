using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// ENCAPSULATION: hp is private. The only way to change it is TakeDamage() / Heal().
    /// </summary>
    public abstract class Character : Entity
    {
        private float hp;
        private float maxHp;

        public float Speed;
        protected float flash;

        public float Hp => hp;
        public float MaxHp => maxHp;

        protected DirectionalAnimator art;     // optional PixelLab sprites
        SpriteRenderer hpBg, hpFill;

        protected virtual bool ShowHpBar => true;

        protected void InitCharacter(float radius, float maxHealth, float speed)
        {
            Radius = radius;
            hp = maxHp = maxHealth;
            Speed = speed;
        }

        public virtual void TakeDamage(float n)
        {
            if (Dead) return;
            hp = Mathf.Max(0f, hp - n);
            flash = 0.07f;
            if (hp <= 0f) Dead = true;
        }

        public void Heal(float n) => hp = Mathf.Min(maxHp, hp + n);

        /// <summary>Raise max HP (and current HP by the same amount). hp itself stays private.</summary>
        protected void RaiseMaxHp(float n) { maxHp = Mathf.Max(20f, maxHp + n); hp = Mathf.Clamp(hp + n, 1f, maxHp); }

        /// <summary>Bring a dead character back with a fraction of max HP.</summary>
        protected void ReviveWith(float fraction) { hp = maxHp * Mathf.Clamp01(fraction); Dead = false; }

        /// <summary>Try to use PixelLab art from Resources/Characters/{key}. Returns true if found.</summary>
        protected bool UseArt(string key, float displayHeight)
        {
            if (art == null) art = new DirectionalAnimator(sr);
            bool ok = art.Load(key);
            if (ok)
            {
                baseColor = Color.white;
                sr.color = Color.white;
                art.SetHeight(body, displayHeight);
            }
            return ok;
        }

        public override void Tick(float dt, GameManager g)
        {
            flash = Mathf.Max(0f, flash - dt);
            base.Tick(dt, g);
            if (!g.Endless)
            {
                var h = g.Half;
                Pos = new Vector2(Mathf.Clamp(Pos.x, -h.x + Radius, h.x - Radius),
                                  Mathf.Clamp(Pos.y, -h.y + Radius, h.y - Radius));
            }
            UpdateVisual(dt, g);
        }

        protected virtual void UpdateVisual(float dt, GameManager g)
        {
            if (sr != null)
            {
                bool hasArt = art != null && art.HasArt;
                Color hit = hasArt ? new Color(1f, 0.45f, 0.45f) : Color.white;
                sr.color = flash > 0f ? hit : baseColor;
                // depth sort by height ON SCREEN (relative to the camera). The old world-space formula sent the
                // player below the floor (order -100) after walking ~11 units north in endless mode.
                if (hasArt)
                {
                    float camY = g != null ? g.ViewCenter.y : 0f;
                    sr.sortingOrder = Mathf.Clamp(10 + Mathf.RoundToInt(-(Pos.y - camY) * 4f), -60, 50);
                }
            }
            DrawHpBar();
        }

        void DrawHpBar()
        {
            if (!ShowHpBar) return;
            bool show = hp < maxHp && !Dead;
            if (hpBg == null)
            {
                if (!show) return;
                hpBg = MakeBar("HpBg", new Color(0.137f, 0.157f, 0.22f), 200);
                hpFill = MakeBar("HpFill", new Color(0.914f, 0.922f, 0.949f), 201);
            }
            hpBg.enabled = hpFill.enabled = show;
            if (!show) return;
            float w = Radius * 2f, y = Radius + U.P(9);
            hpBg.transform.localPosition = new Vector3(0f, y, 0f);
            hpBg.transform.localScale = new Vector3(w, U.P(4), 1f);
            float f = hp / maxHp;
            hpFill.transform.localPosition = new Vector3(-w * (1f - f) / 2f, y, 0f);
            hpFill.transform.localScale = new Vector3(w * f, U.P(4), 1f);
        }

        SpriteRenderer MakeBar(string n, Color c, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            SpriteFactory.ApplyMaterial(r);
            r.sprite = SpriteFactory.Square;
            r.color = c;
            r.sortingOrder = order;
            return r;
        }
    }
}
