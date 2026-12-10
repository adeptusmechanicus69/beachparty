using System;
using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>COMPOSITION: the player has three Form objects and delegates attack/special to the active one.</summary>
    public class Player : Character
    {
        public readonly Form[] Forms = { new BladeForm(), new ArcaneForm(), new RangerForm() };
        public int FormIndex { get; private set; }
        public Form Form => Forms[FormIndex];

        public float Overclock;
        public float DashTime { get; private set; }
        public readonly HashSet<Enemy> DashHits = new HashSet<Enemy>();
        public event Action OnHurt;

        Vector2 dashDir = Vector2.right;
        Vector2 aim = Vector2.right;
        Vector2 lastMove;
        float cooldown, swapFx, attackAnim, hurtAnim, invuln;
        SpriteRenderer swapRing, overRing;
        bool hasArt;

        // ---- upgradeable stats (changed only through Upgrade objects) ----
        public float DamageMul { get; private set; } = 1f;
        public float FireRateMul { get; private set; } = 1f;
        public float MoveMul { get; private set; } = 1f;
        public float SpecialRate { get; private set; } = 1f;
        public float CritChance { get; private set; }
        public float LifeSteal { get; private set; }
        public int ExtraArrows { get; private set; }
        public float BladeRange { get; private set; } = 1f;
        public float OrbPower { get; private set; } = 1f;
        public int SwapShock { get; private set; }
        readonly Dictionary<string, int> stacks = new Dictionary<string, int>();

        public int Stacks(string id) => stacks.TryGetValue(id, out var n) ? n : 0;
        public void AddStack(string id) => stacks[id] = Stacks(id) + 1;
        public void AddDamage(float pct) => DamageMul += pct;
        public void AddFireRate(float pct) => FireRateMul += pct;
        public void AddMove(float pct) => MoveMul += pct;
        public void AddSpecialRate(float pct) => SpecialRate += pct;
        public void AddCrit(float pct) => CritChance = Mathf.Min(0.75f, CritChance + pct);
        public void AddLifeSteal(float hp) => LifeSteal += hp;
        public void GrantInvuln(float seconds) => invuln = Mathf.Max(invuln, seconds);
        public float AlphaHeal { get; private set; }
        public int AlphaExtra { get; private set; }
        public void AddAlphaHeal(float hp) => AlphaHeal += hp;
        public void AddAlphaStrikes(int n) => AlphaExtra += n;
        public void AddArrows(int n) => ExtraArrows += n;
        public void AddBladeRange(float pct) => BladeRange += pct;
        public void AddOrbPower(float pct) => OrbPower += pct;
        public void AddSwapShock() => SwapShock++;
        public void AddMaxHp(float n) => RaiseMaxHp(n);

        // ---- extra build stats (upgrades + summer tree) ----
        public float Armor { get; private set; }          // 0..0.6 damage reduction
        public float Regen { get; private set; }          // HP per second
        public float Thorns { get; private set; }         // damage to nearby enemies when hit
        public float Dodge { get; private set; }          // 0..0.4 chance to ignore a hit
        public float KillBoom { get; private set; }       // damage of the on-kill splash
        public float CreditMul { get; private set; } = 1f;
        public float ChargeMul { get; private set; } = 1f;
        public float Execute { get; private set; }        // bonus damage vs enemies under 30% HP (applied in Enemy.TakeHit)
        public void AddArmor(float pct) => Armor = Mathf.Min(0.6f, Armor + pct);
        public void AddRegen(float hps) => Regen += hps;
        public void AddThorns(float dmg) => Thorns += dmg;
        public void AddDodge(float pct) => Dodge = Mathf.Min(0.4f, Dodge + pct);
        public void AddKillBoom(float dmg) => KillBoom += dmg;
        public void AddCreditMul(float pct) => CreditMul += pct;
        public void AddChargeMul(float pct) => ChargeMul += pct;
        public void AddExecute(float pct) => Execute += pct;
        float regenAcc, thornsCd;

        // ---- permanent Neural Tree hooks ----
        readonly float[] formDamage = { 1f, 1f, 1f };
        readonly float[] formSpecialRate = { 1f, 1f, 1f };
        public float ParryMul { get; private set; } = 1f;
        public float NovaHeal { get; private set; }
        public int Revives { get; private set; }
        public void AddFormDamage(Affinity a, float pct) => formDamage[(int)a] += pct;
        /// <summary>Rough "how strong is this build" number (1 = fresh run). Used to scale boss HP.</summary>
        public float PowerEstimate => DamageMul * (formDamage[0] + formDamage[1] + formDamage[2]) / 3f * (1f + CritChance) * FireRateMul;
        public void AddFormSpecialRate(Affinity a, float pct) => formSpecialRate[(int)a] += pct;
        public float SpecialRateFor(Affinity a) => SpecialRate * formSpecialRate[(int)a];
        public void SetParryMul(float m) => ParryMul = Mathf.Max(ParryMul, m);
        public void SetNovaHeal(float hp) => NovaHeal = Mathf.Max(NovaHeal, hp);
        public void AddRevive(int n) => Revives += n;

        /// <summary>SECOND LIFE: returns true if the player was brought back.</summary>
        public bool TryRevive(GameManager g)
        {
            if (!Dead || Revives <= 0) return false;
            Revives--;
            ReviveWith(0.5f);
            g.Shake(16f);
            g.HitStop(0.3f);
            g.AddEffect(g.Create<Shockwave>("Revive").Init(Pos, U.P(260f), Aff.Hex("#ffd166"), 0.6f));
            g.AddEffect(g.Create<FloatText>("Revive").Init(Pos + Vector2.up * U.P(34f), "SECOND LIFE", Aff.Hex("#ffd166"), 18));
            foreach (var b in g.Bullets) if (b.Team == Team.Enemy) b.Dead = true;
            foreach (var e in g.Enemies) if ((e.Pos - Pos).magnitude < U.P(260f)) e.Vel = (e.Pos - Pos).normalized * U.P(600f);
            invuln = 1.5f;                       // brief invulnerability
            return true;
        }

        // ---- SWAP STRIKE: attacks right after swapping hit 50% harder ----
        public float SwapStrike { get; private set; }

        // ---- OVERDRIVE: charge by hitting the right colour, press R: every hit counts as a weakness ----
        public float Charge { get; private set; }
        public float OverdriveTime { get; private set; }
        public bool Overdrive => OverdriveTime > 0f;
        public const float OverdriveDuration = 6f;
        public void AddCharge(float c) { if (!Overdrive) Charge = Mathf.Min(1f, Charge + c * ChargeMul); }
        public void FillCharge() => Charge = 1f;

        /// <summary>Every outgoing hit goes through here: upgrades, swap strike, crits.</summary>
        public float Dmg(float baseDamage)
        {
            float d = baseDamage * DamageMul * formDamage[FormIndex];
            if (SwapStrike > 0f) d *= 1.5f;
            if (Overdrive) d *= 1.25f;
            if (UnityEngine.Random.value < CritChance) d *= 2f;
            return d;
        }

        public override Color Color => Form.Color;
        public bool HasArt => hasArt;
        public Vector2 Aim => aim;
        protected override bool ShowHpBar => false;

        public Player Init(Vector2 pos)
        {
            Pos = pos;
            InitCharacter(U.P(14f), 100f, 0f);
            SetupVisual(SpriteFactory.Circle, Form.Color, Radius * 2f, 50);
            swapRing = MakeRing("SwapRing", SpriteFactory.Ring, 49);
            overRing = MakeRing("Overclock", SpriteFactory.DashedRing, 49);
            overRing.color = Aff.Hex("#ffd166");
            // ---- aura: ground glow + body halo + rising sparkles, in the current form's colour ----
            auraGround = MakeRing("AuraGround", SpriteFactory.SoftGlow, 9);
            auraBody = MakeRing("AuraBody", SpriteFactory.SoftGlow, 9);
            auraGround.enabled = auraBody.enabled = true;
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = MakeRing("AuraSpark", SpriteFactory.Diamond, 11);
                sparkT[i] = UnityEngine.Random.value;                         // stagger so they don't rise in sync
                sparkX[i] = UnityEngine.Random.Range(-1f, 1f);
            }
            auraCol = Form.Color;
            RefreshArt();
            return this;
        }

        SpriteRenderer auraGround, auraBody;
        readonly SpriteRenderer[] sparks = new SpriteRenderer[10];
        readonly float[] sparkT = new float[10], sparkX = new float[10];
        Color auraCol;

        void UpdateAura(float dt)
        {
            if (auraGround == null) return;
            var target = Overdrive ? Aff.Hex("#ffd166") : Form.Color;
            auraCol = Color.Lerp(auraCol, target, Mathf.Clamp01(dt * 8f));
            float vis = Settings.VfxOpacity * (Untargetable ? 0.15f : 1f);
            float t = Time.time;
            float power = Overdrive ? 1.35f : 1f + swapFx;             // swap flares it briefly
            int baseOrder = sr != null ? sr.sortingOrder : 50;

            // where the character actually is on screen (art can be taller than the hit circle)
            Vector2 center = Vector2.zero; float h = Radius * 2f, w = Radius * 2f;
            if (sr != null && sr.sprite != null)
            {
                var b = sr.bounds;
                center = (Vector2)b.center - Pos;
                h = b.size.y; w = b.size.x;
            }
            float feet = center.y - h * 0.42f;

            // ground glow (flat ellipse under the feet)
            float pulse = 1f + 0.08f * Mathf.Sin(t * 3f);
            auraGround.transform.localPosition = new Vector3(0f, feet, 0f);
            auraGround.transform.localScale = new Vector3(U.P(64f) * pulse * power, U.P(24f) * pulse * power, 1f);
            var gc = auraCol; gc.a = 0.55f * vis; auraGround.color = gc;
            auraGround.sortingOrder = baseOrder - 2;

            // body halo behind the sprite
            auraBody.transform.localPosition = new Vector3(center.x, center.y, 0f);
            auraBody.transform.localScale = new Vector3(Mathf.Max(w, U.P(30f)) * 1.25f * power, h * 1.1f * power, 1f);
            var bc = auraCol; bc.a = (0.22f + 0.06f * Mathf.Sin(t * 4f)) * vis; auraBody.color = bc;
            auraBody.sortingOrder = baseOrder - 1;

            // sparkles rising from the feet
            int active = Overdrive ? sparks.Length : 6;
            float rise = h * 0.85f;
            for (int i = 0; i < sparks.Length; i++)
            {
                var s = sparks[i];
                s.enabled = i < active && vis > 0.05f;
                if (!s.enabled) continue;
                sparkT[i] += dt / (Overdrive ? 0.6f : 0.95f);
                if (sparkT[i] >= 1f) { sparkT[i] -= 1f; sparkX[i] = UnityEngine.Random.Range(-1f, 1f); }
                float k = sparkT[i];
                float x = sparkX[i] * w * 0.4f + Mathf.Sin((k * 3f + i) * 2f) * U.P(3f);
                s.transform.localPosition = new Vector3(x, feet + k * rise, 0f);
                float size = U.P(i % 3 == 0 ? 5f : 3.5f) * (1f - k * 0.5f);
                s.transform.localScale = Vector3.one * size;
                var c = Color.Lerp(auraCol, Color.white, 0.35f); c.a = Mathf.Sin(k * Mathf.PI) * 0.9f * vis;
                s.color = c;
                s.sortingOrder = i % 2 == 0 ? baseOrder + 1 : baseOrder - 1;   // some in front, some behind
            }
        }

        SpriteRenderer MakeRing(string n, Sprite s, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            SpriteFactory.ApplyMaterial(r);
            r.sprite = s;
            r.sortingOrder = order;
            r.enabled = false;
            return r;
        }

        void RefreshArt()
        {
            hasArt = UseArt(Form.Name, 1.3f);
            if (!hasArt)
            {
                sr.sprite = SpriteFactory.Circle;
                baseColor = Form.Color;
                SetDiameter(Radius * 2f);
            }
        }

        public void SetForm(int i, GameManager g)
        {
            if (i == FormIndex) return;
            FormIndex = i;
            swapFx = 0.3f;
            Audio.Play("sfx_swap", 0.7f);
            g.AddEffect(g.Create<Shockwave>("Swap").Init(Pos, U.P(46f), Color, 0.22f));
            g.Burst(Pos, Color, 10, 180f);
            RefreshArt();

            SwapStrike = 0.9f;
            g.AddEffect(g.Create<FloatText>("SwapStrike").Init(Pos + Vector2.up * U.P(30f), "SWAP STRIKE", Color, 12));
            if (SwapShock > 0)                       // upgrade: swapping releases a blast of the NEW colour
            {
                float R = U.P(80f + 30f * SwapShock);
                g.AddEffect(g.Create<Shockwave>("SwapShock").Init(Pos, R, Color, 0.3f));
                foreach (var e in g.Enemies)
                    if ((e.Pos - Pos).magnitude < R + e.Radius) e.TakeHit(Dmg(18f * SwapShock), Form.Key, g);
            }
        }

        // ---------- ALPHA STRIKE (Blade special) ----------
        List<Enemy> alphaTargets;
        int alphaIdx;
        float alphaStep;
        Vector2 alphaFrom;
        public bool Untargetable => alphaTargets != null;
        const float AlphaStepTime = 0.085f;

        public void StartAlphaStrike(List<Enemy> targets, GameManager g)
        {
            alphaTargets = targets;
            alphaIdx = 0;
            alphaStep = 0.05f;              // a beat to vanish
            alphaFrom = Pos;
            g.Fx("bps_alpha_vanish", Pos, 130f, 0f, 22f);
            g.AddEffect(g.Create<Shockwave>("AlphaVanish").Init(Pos, U.P(50f), Color, 0.2f));
            g.Shake(4f);
        }

        void TickAlphaStrike(float dt, GameManager g)
        {
            Vel = Vector2.zero;
            alphaStep -= dt;
            if (alphaStep > 0f) return;
            if (alphaIdx >= alphaTargets.Count)
            {
                alphaTargets = null;
                invuln = Mathf.Max(invuln, 0.25f);      // short grace after reappearing
                g.AddEffect(g.Create<Shockwave>("AlphaEnd").Init(Pos, U.P(70f), Color, 0.25f));
                g.Fx("bps_alpha_finish", Pos, 220f, 0f, 18f);
                return;
            }
            var e = alphaTargets[alphaIdx++];
            alphaStep = AlphaStepTime;
            if (e == null || e.Dead) { alphaStep = 0.01f; return; }

            // blink beside the target, coming in from where we were
            Vector2 from = Pos;
            Vector2 side = (e.Pos - from).sqrMagnitude > 0.0001f ? (e.Pos - from).normalized : U.RandomDir();
            Pos = e.Pos - side * (e.Radius + U.P(14f));
            aim = side;
            float ang = U.Angle(side) * Mathf.Rad2Deg;
            g.Fx("bps_alpha_streak", (from + Pos) * 0.5f, Mathf.Clamp((Pos - from).magnitude / U.P(1f) * 1.4f, 90f, 320f), ang, 30f);
            g.Fx("bps_alpha_cut", e.Pos, 150f, UnityEngine.Random.Range(-25f, 25f), 32f);
            g.Fx("crimson_red_parry_spark_flash", e.Pos, 60f, UnityEngine.Random.Range(0f, 360f), 40f);
            e.TakeHit(Dmg(55f), Affinity.Blade, g);
            if (AlphaHeal > 0f) Heal(AlphaHeal);
            attackAnim = 0.2f;
            g.Shake(5f);
        }

        public void StartDash(Vector2 dir, float time)
        {
            DashTime = time;
            dashDir = dir.sqrMagnitude > 0f ? dir.normalized : aim;
            DashHits.Clear();
            var gm = GameManager.I;
            if (gm != null)
            {
                gm.Fx("small_gray_dust_cloud", Pos, 54f, 0f, 24f);
                gm.Fx("crimson_red_dash_afterimage_speed_streak", Pos, 90f, U.Angle(dashDir) * Mathf.Rad2Deg + 180f, 30f, this);
            }
        }

        public override void TakeDamage(float n)
        {
            if (DashTime > 0f || invuln > 0f || Untargetable || Dead) return;   // dash / alpha strike / revive = i-frames
            // contact damage arrives every frame (dmg * dt): only roll dodge / thorns on real hits
            if (n >= 3f && Dodge > 0f && UnityEngine.Random.value < Dodge)
            {
                var gmD = GameManager.I;
                if (gmD != null) gmD.AddEffect(gmD.Create<FloatText>("Dodge").Init(Pos + Vector2.up * U.P(30f), "DODGE", Aff.Hex("#7dd3fc"), 13));
                invuln = Mathf.Max(invuln, 0.2f);
                return;
            }
            n *= Settings.AssistMul * (1f - Armor);
            if (Thorns > 0f && thornsCd <= 0f && GameManager.I != null)
            {
                thornsCd = 0.4f;
                var gmT = GameManager.I;
                foreach (var e in gmT.Enemies)
                    if (!e.Dead && (e.Pos - Pos).magnitude < U.P(130f)) e.TakeHit(Thorns, Form.Key, gmT);
                gmT.AddEffect(gmT.Create<Shockwave>("Thorns").Init(Pos, U.P(130f), Aff.Hex("#ff8fb1"), 0.25f));
                gmT.Fx("bps_spikes", Pos, 150f, 0f, 22f, this);
            }
            base.TakeDamage(n);
            if (n >= 1f) { hurtAnim = 0.3f; Audio.Play("sfx_hurt", 0.8f, 0.08f, 0.15f); }
            OnHurt?.Invoke();
        }

        public Vector2 Muzzle(Vector2 dir) => Pos + dir * (Radius + U.P(6f));

        public override void Tick(float dt, GameManager g)
        {
            thornsCd -= dt;
            if (Regen > 0f && !Dead && Hp < MaxHp)
            {
                regenAcc += Regen * dt;
                if (regenAcc >= 1f) { Heal(Mathf.Floor(regenAcc)); regenAcc -= Mathf.Floor(regenAcc); }
            }
            var inp = g.Input;
            if (inp.Swap >= 0)
            {
                int i = inp.Swap == 10 ? (FormIndex + 1) % 3 : inp.Swap == 11 ? (FormIndex + 2) % 3 : inp.Swap;
                SetForm(i, g);
            }

            var move = inp.Move;
            if (move.sqrMagnitude > 0.01f) lastMove = move;
            if (Untargetable) TickAlphaStrike(dt, g);
            else if (DashTime > 0f)
            {
                DashTime -= dt;
                Vel = dashDir * U.P(950f);
                if (UnityEngine.Random.value < 0.35f) g.Burst(Pos, Color, 1, 30f);
            }
            else Vel = move * Form.Speed * MoveMul * (Overdrive ? 1.2f : 1f);

            base.Tick(dt, g);

            swapFx = Mathf.Max(0f, swapFx - dt);
            SwapStrike = Mathf.Max(0f, SwapStrike - dt);
            OverdriveTime = Mathf.Max(0f, OverdriveTime - dt);
            if (Overdrive && UnityEngine.Random.value < 0.12f) g.Burst(Pos, Aff.Hex("#ffd166"), 1, 60f);
            if (inp.Ultimate && Charge >= 1f && !Overdrive)
            {
                OverdriveTime = OverdriveDuration;
                Charge = 0f;
                g.Shake(12f);
                g.HitStop(0.12f);
                g.AddEffect(g.Create<Shockwave>("Overdrive").Init(Pos, U.P(220f), Aff.Hex("#ffd166"), 0.5f));
                g.AddEffect(g.Create<FloatText>("Overdrive").Init(Pos + Vector2.up * U.P(34f), "OVERDRIVE", Aff.Hex("#ffd166"), 18));
                foreach (var b in g.Bullets) if (b.Team == Team.Enemy) b.Dead = true;
            }
            Overclock = Mathf.Max(0f, Overclock - dt);
            cooldown -= dt;
            attackAnim -= dt;
            hurtAnim -= dt;
            invuln -= dt;
            foreach (var f in Forms) f.Tick(dt, this, g);

            if (!Untargetable) aim = (inp.MouseWorld - Pos).sqrMagnitude > 0.0001f ? (inp.MouseWorld - Pos).normalized : aim;
            if (inp.Fire && cooldown <= 0f && !Untargetable)
            {
                Form.Attack(this, g, aim);                     // POLYMORPHISM
                cooldown = Form.Cooldown * (Overclock > 0f ? 0.5f : 1f) / FireRateMul / (Overdrive ? 1.3f : 1f);
                attackAnim = 0.35f;
                if (hasArt && art.Current == "attack") art.Restart();
            }
            if (inp.Special && !Untargetable) Form.TrySpecial(this, g, move.sqrMagnitude > 0.01f ? move.normalized : aim);
        }

        protected override void UpdateVisual(float dt, GameManager g)
        {
            base.UpdateVisual(dt, g);
            if (hasArt)
            {
                bool moving = Vel.sqrMagnitude > 0.01f;
                // Moving always shows the legs (run cycle). The standing attack pose only plays
                // when the player is planted, so the character never slides with frozen legs.
                string runAnim = art.Has("run") ? "run" : "walk";
                if (moving && attackAnim > 0f && DashTime <= 0f)
                {
                    // RUN + ATTACK: legs keep running, but she turns to face the target
                    // (strafe) so every shot/slash comes out of the direction she is looking.
                    if (art.Has("runattack")) art.Play("runattack", aim, true, 16f);
                    else art.Play(runAnim, aim, true, 14f);
                }
                else if (moving) art.Play(runAnim, Vel, true, DashTime > 0f ? 20f : 14f);
                else if (attackAnim > 0f) art.Play("attack", aim, false, 22f);
                else if (hurtAnim > 0f && art.Has("hurt")) art.Play("hurt", aim, false, 24f);
                else art.Play("idle", aim, true, 6f);
                art.Update(dt);
                if (body != null)
                {
                    float k = moving && attackAnim > 0.2f && !art.Has("runattack") ? (attackAnim - 0.2f) / 0.15f : 0f;   // 1 -> 0 over the first 0.15 s
                    body.localPosition = (Vector3)(aim * U.P(5f) * k);
                }
            }

            UpdateAura(dt);
            swapRing.enabled = swapFx > 0f;
            if (swapRing.enabled)
            {
                float r = Radius + U.P(4f) + (0.3f - swapFx) * U.P(60f);
                swapRing.transform.localScale = Vector3.one * r * 2f;
                var c = Color; c.a = swapFx / 0.3f;
                swapRing.color = c;
            }
            overRing.enabled = Overclock > 0f || Overdrive;
            if (overRing.enabled)
            {
                overRing.transform.localScale = Vector3.one * (Radius + U.P(7f)) * 2f;
                overRing.transform.Rotate(0f, 0f, 90f * dt);
            }
            if (Overdrive && sr != null)
            {
                float k = 0.35f + 0.25f * Mathf.Sin(Time.time * 18f);
                sr.color = Color.Lerp(sr.color, Aff.Hex("#ffd166"), k);
            }
            if (Untargetable && sr != null) { var c0 = sr.color; c0.a = 0.15f; sr.color = c0; }
            else if ((DashTime > 0f || (invuln > 0f && Mathf.Repeat(Time.time, 0.16f) < 0.08f)) && sr != null)
            {
                var c = sr.color; c.a = 0.5f; sr.color = c;
            }
        }
    }
}
