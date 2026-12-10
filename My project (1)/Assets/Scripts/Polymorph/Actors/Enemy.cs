using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// ABSTRACT: every enemy must implement Behave(). ENCAPSULATION: affinity is private and
    /// damage always goes through TakeHit(), which applies the weakness rule (100% vs 25%).
    /// </summary>
    public abstract class Enemy : Character
    {
        private Affinity affinity;

        public float Damage;          // contact damage per second
        public int Points;
        public bool LastHitEffective { get; private set; }

        float resistCd;
        SpriteRenderer weakRing;

        // ---- ELITE SHIELD: a second colour that must be broken first (forces a mid-fight swap) ----
        private float shieldHp, shieldMax;
        private Affinity shieldAff;
        SpriteRenderer shieldRing;
        public bool IsElite { get; private set; }
        public bool Shielded => shieldHp > 0f;
        public Affinity ShieldAffinity => shieldAff;
        public float ShieldFraction => shieldMax > 0f ? shieldHp / shieldMax : 0f;

        public void MakeElite(Affinity shield, float shieldHealth)
        {
            IsElite = true;
            shieldAff = shield;
            shieldHp = shieldMax = shieldHealth;
            Points *= 2;
            shieldRing = new GameObject("Shield").AddComponent<SpriteRenderer>();
            shieldRing.transform.SetParent(transform, false);
            SpriteFactory.ApplyMaterial(shieldRing);
            shieldRing.sprite = SpriteFactory.Hexagon;
            shieldRing.sortingOrder = 60;
            shieldRing.transform.localScale = Vector3.one * (Radius + U.P(12f)) * 2f;
        }
        // ---- DOUBLE SHIELD: a second layer of yet another colour waits under the first ----
        bool hasLayer2;
        Affinity shield2Aff;
        float shield2Max;
        SpriteRenderer shieldRing2;
        public bool HasSecondLayer => hasLayer2;

        public void MakeDoubleShield(Affinity outer, float outerHp, Affinity inner, float innerHp)
        {
            MakeElite(outer, outerHp);
            hasLayer2 = true;
            shield2Aff = inner;
            shield2Max = innerHp;
            shieldRing.transform.localScale = Vector3.one * (Radius + U.P(22f)) * 2f;     // outer layer
            shieldRing2 = new GameObject("Shield2").AddComponent<SpriteRenderer>();
            shieldRing2.transform.SetParent(transform, false);
            SpriteFactory.ApplyMaterial(shieldRing2);
            shieldRing2.sprite = SpriteFactory.Hexagon;
            shieldRing2.sortingOrder = 59;
            shieldRing2.transform.localScale = Vector3.one * (Radius + U.P(10f)) * 2f;   // inner layer
            shieldRing2.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            var c = Aff.Col(inner); c.a = 0.28f; shieldRing2.color = c;
        }

        protected bool hasArt;
        protected Vector2 facing = Vector2.down;
        protected float attackAnim;

        public bool HasArt => hasArt;
        public string ArtKey => ArtName + "_" + Aff.Suffix(affinity);
        public float DisplayHeight => ArtHeight;
        public Vector2 Facing => facing;
        /// <summary>Melee enemies swing when the player is this close (units).</summary>
        protected virtual float MeleeReach => U.P(40f);

        public Affinity Affinity
        {
            get => affinity;
            protected set
            {
                affinity = value;
                if (!hasArt) baseColor = Aff.Col(value);
                OnAffinityChanged();
            }
        }

        public override Color Color => Aff.Col(affinity);

        /// <summary>Art folder name, e.g. "Chaser" -> Resources/Characters/Chaser_R.</summary>
        protected abstract string ArtName { get; }
        protected virtual float ArtHeight => Radius * 2f * 2.2f;
        protected abstract Sprite Shape { get; }
        protected virtual bool FaceVelocity => true;

        public const float MinionSpeedMul = 1.10f, MinionDamageMul = 1.15f;

        protected void InitEnemy(Vector2 pos, Affinity aff, float radiusPx, float hp, float speedPx, float dmg, int pts)
        {
            Pos = pos;
            // minion tuning: every non-boss enemy moves 10% faster and hits 15% harder
            bool minion = !(this is Boss);
            if (minion) { speedPx *= MinionSpeedMul; dmg *= MinionDamageMul; }
            InitCharacter(U.P(radiusPx), hp, U.P(speedPx));
            Damage = dmg;
            Points = pts;
            SetupVisual(Shape, Aff.Col(aff), Radius * 2f, 30);
            affinity = aff;
            RefreshArt();
            weakRing = new GameObject("WeakRing").AddComponent<SpriteRenderer>();
            weakRing.transform.SetParent(transform, false);
            SpriteFactory.ApplyMaterial(weakRing);
            weakRing.sprite = SpriteFactory.DashedRing;
            weakRing.color = new Color(1f, 1f, 1f, 0.75f);
            weakRing.sortingOrder = 29;
            weakRing.transform.localScale = Vector3.one * (Radius + U.P(6f)) * 2f;

            // shape pip above the head: which form this enemy is weak to (shield colour first)
            pip = new GameObject("AffinityPip").AddComponent<SpriteRenderer>();
            pip.transform.SetParent(transform, false);
            SpriteFactory.ApplyMaterial(pip);
            pip.sortingOrder = 61;
        }
        SpriteRenderer pip;
        FloatText lastNum;
        float lastNumAt;
        Affinity pipShown = (Affinity)(-1);
        int pipPalette = -1;

        protected void RefreshArt()
        {
            hasArt = UseArt(ArtKey, ArtHeight);
            if (!hasArt)
            {
                sr.sprite = Shape;
                baseColor = Aff.Col(affinity);
                SetDiameter(Radius * 2f);
            }
        }

        protected virtual void OnAffinityChanged() => RefreshArt();

        public void TakeHit(float dmg, Affinity from, GameManager g)
        {
            if (Dead) return;
            bool overdrive = g.Player != null && g.Player.Overdrive;
            if (shieldHp > 0f)
            {
                if (from == shieldAff || overdrive)
                {
                    shieldHp -= dmg;
                    flash = 0.05f;
                    g.Player.AddCharge(0.015f);
                    if (shieldHp <= 0f && hasLayer2)
                    {
                        // outer layer pops, the inner one takes over
                        g.Burst(Pos, Aff.Col(shieldAff), 10, 300f);
                        g.Shake(5f);
                        g.AddEffect(g.Create<FloatText>("Break1").Init(Pos + Vector2.up * Radius, "LAYER 1 BREAK", Aff.Col(shieldAff), 14));
                        g.Fx("bps_shield_break", Pos, Radius / U.P(1f) * 3.4f, 0f, 24f);
                        if (shieldRing != null) shieldRing.enabled = false;
                        shieldRing = shieldRing2; shieldRing2 = null;
                        shieldAff = shield2Aff;
                        shieldHp = shieldMax = shield2Max;
                        hasLayer2 = false;
                        resistCd = 0f;
                    }
                    else if (shieldHp <= 0f)
                    {
                        shieldHp = 0f;
                        if (shieldRing != null) shieldRing.enabled = false;
                        g.Burst(Pos, Aff.Col(shieldAff), 10, 300f);
                        g.Shake(6f);
                        g.HitStop(0.05f);
                        g.AddEffect(g.Create<FloatText>("Break").Init(Pos + Vector2.up * Radius, "SHIELD BREAK", Aff.Col(shieldAff), 15));
                        g.Fx("bps_shield_break", Pos, Radius / U.P(1f) * 3f, 0f, 24f);
                    }
                }
                else if (resistCd <= 0f)
                {
                    resistCd = 0.5f;
                    g.AddEffect(g.Create<FloatText>("Blocked").Init(Pos + Vector2.up * Radius, "BLOCKED", Aff.Col(shieldAff), 11));
                }
                return;
            }
            bool eff = from == affinity || overdrive;
            if (from == affinity && g.Player != null) g.Player.AddCharge(0.02f);
            float real = eff ? dmg : dmg * 0.25f;
            if (g.Player != null && g.Player.Execute > 0f && Hp < MaxHp * 0.3f) real *= 1f + g.Player.Execute;   // RIPTIDE
            real = ModifyIncoming(real, g);
            LastHitEffective = eff;
            if (real <= 0f) return;
            g.RecordDamage(Mathf.Min(real, Hp), eff);
            TakeDamage(real);
            if (eff)
            {
                // full damage: big bright number + crisp hit (numbers merge per enemy and respect the budget)
                if (Settings.DamageNumbers > 0)
                {
                    bool merge = Settings.DamageNumbers == 1 && lastNum != null && !lastNum.Dead && Time.time - lastNumAt < 0.2f;
                    if (merge) lastNum.AddValue(real);
                    else if (FloatText.Alive < FloatText.Budget)
                    {
                        lastNum = g.Create<FloatText>("Dmg").Init(Pos + Vector2.up * Radius, Mathf.RoundToInt(real).ToString(), Color.white, 16);
                        lastNum.Value = real;
                        g.AddEffect(lastNum);
                    }
                    lastNumAt = Time.time;
                }
                Audio.Play("sfx_hit", 0.5f, 0.1f, 0.04f, 1.1f);
            }
            else
            {
                // wrong form: dull low thud + small grey RESIST (tells you to swap without reading colour)
                Audio.Play("sfx_hit", 0.35f, 0.04f, 0.09f, 0.55f);
                if (resistCd <= 0f && Settings.DamageNumbers > 0 && FloatText.Alive < FloatText.Budget)
                {
                    resistCd = 0.45f;
                    g.AddEffect(g.Create<FloatText>("Resist").Init(Pos + Vector2.up * Radius, "RESIST", Aff.Hex("#9aa3b5"), 11));
                }
            }
        }

        /// <summary>Last chance to change incoming damage (boss armour, immunity...).</summary>
        protected virtual float ModifyIncoming(float dmg, GameManager g) => dmg;

        protected abstract void Behave(float dt, GameManager g);
        public virtual void OnDeath(GameManager g) { }

        public override void Tick(float dt, GameManager g)
        {
            resistCd -= dt;
            attackAnim -= dt;
            Behave(dt, g);
            if (MeleeReach > 0f && (g.Player.Pos - Pos).magnitude < Radius + g.Player.Radius + MeleeReach && attackAnim <= -0.3f)
            {
                attackAnim = 0.6f;
                if (hasArt && art.Current == "attack") art.Restart();
                string meleeFx = this is Tank ? VfxLib.Col(Affinity) + "_shield_bash_impact_shockwave" : VfxLib.Col(Affinity) + "_triple_claw_scratch_marks";
                if (this is Tank && Affinity == Affinity.Arcane) meleeFx = "violet_purple_shield_bash_impact_shockwa";
                g.Fx(meleeFx, g.Player.Pos, 58f, U.Angle(g.Player.Pos - Pos) * Mathf.Rad2Deg, 30f);
            }
            if (attackAnim > 0f) Vel *= 0.12f;            // plant feet while swinging / firing
            if (FaceVelocity && Vel.sqrMagnitude > 0.0001f) facing = Vel;
            base.Tick(dt, g);
            if (Collides(g.Player)) g.Player.TakeDamage(Damage * dt);
        }

        protected override void UpdateVisual(float dt, GameManager g)
        {
            base.UpdateVisual(dt, g);
            if (hasArt)
            {
                var toPlayer = g.Player.Pos - Pos;
                if (flash > 0f && art.Has("hurt")) art.Play("hurt", facing, false, 18f);
                else if (art.Current == "hurt" && !art.Finished) { }
                else if (attackAnim > 0f && art.Has("attack")) art.Play("attack", toPlayer, false, 15f);
                else if (Vel.sqrMagnitude > 0.01f) art.Play(art.Has("run") ? "run" : "walk", facing, true, 13f);
                else art.Play("idle", toPlayer, true, 6f);
                art.Update(dt);
            }
            // "weak to you right now" marker: shows for the shield colour first, then the body colour
            var target = shieldHp > 0f ? shieldAff : affinity;
            weakRing.enabled = g.Player.Form.Key == target || g.Player.Overdrive;
            if (shieldRing != null && shieldHp > 0f)
            {
                var c = Aff.Col(shieldAff);
                c.a = 0.15f + 0.22f * ShieldFraction + 0.06f * Mathf.Sin(Time.time * 6f);
                shieldRing.color = c;
                shieldRing.transform.Rotate(0f, 0f, -25f * dt);
            }
            if (shieldRing2 != null && hasLayer2) shieldRing2.transform.Rotate(0f, 0f, 18f * dt);
            if (weakRing.enabled) weakRing.transform.Rotate(0f, 0f, 40f * dt);
            if (pip != null)
            {
                if (pipShown != target || pipPalette != Settings.Palette) { pip.sprite = SpriteFactory.Glyph(target); pipShown = target; pipPalette = Settings.Palette; }
                float size = Mathf.Clamp(Radius * 0.9f, U.P(11f), U.P(20f));
                pip.transform.localScale = Vector3.one * size;
                float top = hasArt ? ArtHeight * 0.5f : Radius;
                pip.transform.localPosition = new Vector3(0f, top + size * 0.55f, 0f);
                pip.color = new Color(1f, 1f, 1f, weakRing.enabled ? 1f : 0.8f);
            }
        }
    }
}
