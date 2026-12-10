using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// The boss polymorphs too: its affinity changes on a timer, telegraphed ahead.
    /// It gets meaner as it loses HP (3 phases) and with every boss wave (tier).
    ///   Phase 1: rotating ring bursts.
    ///   Phase 2 (below 66%): + aimed fan shots + telegraphed charge at the player.
    ///   Phase 3 (below 33%): ENRAGED - faster everything, double spiral, summons minions.
    /// </summary>
    public class Boss : Enemy
    {
        public string BossName = "GOTH QUEEN";
        public Affinity Next { get; private set; }
        public int PhaseIndex { get; private set; } = 1;
        /// <summary>Seconds until the colour shift, and the length of the current cycle (for the HUD countdown).</summary>
        public float ShiftIn => phase;
        public float ShiftEvery { get; private set; } = 4.5f;
        bool stingPlayed;
        float immune, immuneMsgCd;

        /// <summary>
        /// Boss defences: no single hit can take more than 3% of max HP (no instant melts),
        /// 20% armour when enraged, and a short immunity while it changes phase.
        /// </summary>
        protected override float ModifyIncoming(float dmg, GameManager g)
        {
            if (immune > 0f)
            {
                if (immuneMsgCd <= 0f)
                {
                    immuneMsgCd = 0.5f;
                    g.AddEffect(g.Create<FloatText>("Immune").Init(Pos + Vector2.up * Radius, "IMMUNE", Aff.Hex("#ffd166"), 13));
                }
                return 0f;
            }
            if (PhaseIndex == 3) dmg *= 0.8f;
            if (PhaseIndex == 2) dmg *= 0.9f;
            return Mathf.Min(dmg, MaxHp * 0.025f);
        }

        int tier;                                   // 0 on wave 5, 1 on wave 10, ...
        float phase = 4.5f, fireTimer = 2f, aimTimer = 3f, chargeTimer = 5f, summonTimer = 4f, spin;
        float chargeWind, chargeTime;
        Vector2 chargeDir;
        float baseSpeed;
        SpriteRenderer tele;

        protected override float MeleeReach => 0f;
        // every other boss wave brings the second boss: DJ BASS QUEEN (beat-synced sound-wave rings with an escape gap)
        bool dj;
        protected override string ArtName => dj ? "DJ" : "Boss";
        public static bool IsDjWave(int wave) => Mathf.Max(0, wave / 5 - 1) % 2 == 1;   // wave 5, 15...: Goth Queen (first boss); 10, 20...: DJ
        public static string NameFor(int wave)
        {
            int t = Mathf.Max(0, wave / 5 - 1);
            if (IsDjWave(wave)) { int n = t / 2 + 1; return n == 1 ? "DJ BASS QUEEN" : "DJ BASS QUEEN  REMIX " + n; }
            int m = t / 2 + 1; return m == 1 ? "GOTH QUEEN" : "GOTH QUEEN  ENCORE " + m;
        }
        string Short => dj ? "DJ BASS QUEEN" : "GOTH QUEEN";
        protected override Sprite Shape => SpriteFactory.CoreHex;
        protected override float ArtHeight => Radius * 2f * 1.8f * (dj ? 1.45f : 1.3f);   // katana goth sheet: 180px frames, body ~130px
        protected override bool ShowHpBar => false;   // drawn in the HUD instead

        /// <summary>Set by GameManager right before spawning extra bosses on late waves.</summary>
        public static bool? NextDj;
        public static float NextHpMul = 1f;
        public bool IsDj => dj;

        public Boss Init(Vector2 pos, int wave)
        {
            tier = Mathf.Max(0, wave / 5 - 1);
            dj = NextDj ?? IsDjWave(wave);
            float hpMul = NextHpMul;
            NextDj = null; NextHpMul = 1f;
            // much tankier, and it scales with how strong the player's build already is
            float hp = 4000f + wave * 550f + tier * tier * 1500f;
            var pl = GameManager.I != null ? GameManager.I.Player : null;
            if (pl != null) hp *= Mathf.Clamp(0.6f + 0.4f * pl.PowerEstimate, 1f, tier <= 1 ? 1.5f : 4f);   // early bosses barely scale with your build
            hp *= hpMul * (tier == 0 ? 0.4f : tier == 1 ? 0.55f : tier == 2 ? 0.75f : 0.9f);    // early bosses are a lesson, not a wall
            InitEnemy(pos, Affinity.Blade, 42f, hp, 78f + tier * 8f, (tier == 0 ? 45f : tier == 1 ? 55f : 90f) + tier * 15f, 500 + tier * 250);
            baseSpeed = Speed;
            BossName = dj == IsDjWave(wave) ? NameFor(wave) : Short;
            Next = Aff.RandomExcept(Affinity);
            tele = new GameObject("Telegraph").AddComponent<SpriteRenderer>();
            tele.transform.SetParent(transform, false);
            SpriteFactory.ApplyMaterial(tele);
            tele.sprite = SpriteFactory.Ring;
            tele.sortingOrder = 28;
            tele.transform.localScale = Vector3.one * (Radius + U.P(10f)) * 2f;
            return this;
        }

        // early-game softening: 1st boss wave hits for 60%, 2nd for 80%
        float Early => tier == 0 ? 0.35f : tier == 1 ? 0.5f : tier == 2 ? 0.7f : 0.9f;
        float BulletDmg => (16f + tier * 5f + (PhaseIndex - 1) * 4f) * Early;
        float BulletSpeed => 230f + tier * 25f + (PhaseIndex - 1) * 40f;

        protected override void Behave(float dt, GameManager g)
        {
            spin += dt;
            immune -= dt;
            immuneMsgCd -= dt;
            var to = g.Player.Pos - Pos;
            var n = to.normalized;

            // ---- phase changes ----
            float f = Hp / MaxHp;
            int want = f < 0.33f ? 3 : f < 0.66f ? 2 : 1;
            if (want > PhaseIndex)
            {
                PhaseIndex = want;
                immune = 1.6f;
                g.Shake(16f);
                Audio.Play("sfx_boss_rage", 1f, 0f, 0.5f);
                g.ShowBanner(PhaseIndex == 3 ? Short + (dj ? " DROPS THE BASS!" : " IS ENRAGED!") : Short + (dj ? " TURNS IT UP" : " GETS ANGRY"), 1.6f);
                g.AddEffect(g.Create<Shockwave>("BossPhase").Init(Pos, U.P(220f), Color, 0.5f));
                g.Fx(VfxLib.Col(Affinity) + "_boss_shockwave_ring", Pos, 420f, 0f, 22f, this);
                if (dj) RingBurst(g, 28, 0f);
                fireTimer = 1f; aimTimer = 1.2f; chargeTimer = 2.5f; summonTimer = 1.5f;
            }
            float rage = PhaseIndex == 3 ? 1.6f : PhaseIndex == 2 ? 1.25f : 1f;
            Speed = baseSpeed * rage;

            // ---- movement ----
            if (!dj) SwordCombo(dt, g, to, n);
            else if (chargeWind > 0f)
            {
                chargeWind -= dt;
                Vel = Vector2.zero;
                attackAnim = 0.3f;
                if (chargeWind <= 0f) { chargeTime = 0.55f; g.Shake(6f); }
            }
            else if (chargeTime > 0f)
            {
                chargeTime -= dt;
                Vel = chargeDir * U.P(640f + tier * 60f);
            }
            else
            {
                Vel = to.magnitude > U.P(210f) ? n * Speed : U.Perp(n) * Speed;
            }
            if (!hasArt) body.localRotation = Quaternion.Euler(0f, 0f, spin * 0.4f * rage * Mathf.Rad2Deg);
            // the DJ booth hovers: gentle bob, bouncing harder on the beat
            if (dj && hasArt && body != null)
                body.localPosition = new Vector3(0f, U.P(5f) * Mathf.Sin(spin * 3f) + U.P(4f) * Mathf.Clamp01(attackAnim * 2f), 0f);

            // ---- colour shift (faster when angry) ----
            float shiftEvery = PhaseIndex == 3 ? 2.8f : PhaseIndex == 2 ? 3.6f : 4.5f;
            phase -= dt;
            if (phase < 1.2f && !stingPlayed) { stingPlayed = true; Audio.Play("sfx_swap", 0.9f, 0f, 0.3f, 0.7f); }
            if (phase <= 0f)
            {
                Affinity = Next;
                Next = Aff.RandomExcept(Affinity);
                phase = shiftEvery;
                ShiftEvery = shiftEvery;
                stingPlayed = false;
                g.Shake(9f);
                g.AddEffect(g.Create<Shockwave>("BossShift").Init(Pos, U.P(120f), Color, 0.4f));
                g.Fx(VfxLib.Col(Affinity) + "_boss_shockwave_ring", Pos, 300f, 0f, 22f, this);
            }

            // ---- ring bursts (DJ only; the Goth Queen fights with her katana) ----
            fireTimer -= dt;
            if (dj && fireTimer <= 0f)
            {
                // on the beat: a sound-wave ring with a gap the player can slip through
                fireTimer = (PhaseIndex == 3 ? 0.42f : PhaseIndex == 2 ? 0.55f : 0.7f) * (tier <= 1 ? 1.35f : 1f);   // slower beat early
                attackAnim = 0.4f;
                beat++;
                int count = 26 + tier * 2 + (PhaseIndex - 1) * 4 - (tier <= 1 ? 6 : 0);   // wider gaps early
                float gapAt = Mathf.Atan2(n.y, n.x) + Mathf.Sin(beat * 0.9f) * 1.2f;
                WaveRing(g, count, gapAt, beat % 2 == 0 ? Aff.Hex("#ff6fd8") : Aff.Hex("#4fe3ff"));
                g.Fx("bps_dj_bass", Pos, beat % 4 == 0 ? 400f : 290f, 0f, 16f, this)?.Under(0.5f);
                if (PhaseIndex == 3 && beat % 4 == 0) RingBurst(g, 12 + tier, spin);
            }
            else if (false)
            {
                fireTimer = PhaseIndex == 3 ? 0.7f : PhaseIndex == 2 ? 1.0f : 1.3f;
                fireTimer = Mathf.Max(0.55f, fireTimer - tier * 0.1f);
                attackAnim = 0.6f;
                int count = 16 + tier * 3 + (PhaseIndex - 1) * 5;
                RingBurst(g, count, spin);
                if (PhaseIndex == 3) RingBurst(g, count, -spin * 1.7f + 0.2f);   // counter-spiral
            }

            // ---- aimed fan (phase 2+, DJ) ----
            if (dj && PhaseIndex >= 2)
            {
                aimTimer -= dt;
                if (aimTimer <= 0f)
                {
                    aimTimer = (PhaseIndex == 3 ? 1.1f : 1.8f) + (tier <= 1 ? 0.8f : 0f);
                    int shots = 5 + tier + (PhaseIndex == 3 ? 2 : 0) - (tier <= 1 ? 2 : 0);
                    float spread = 0.55f;
                    float a0 = Mathf.Atan2(n.y, n.x);
                    for (int i = 0; i < shots; i++)
                    {
                        float a = a0 + (shots == 1 ? 0f : Mathf.Lerp(-spread, spread, i / (float)(shots - 1)));
                        var d = U.Dir(a);
                        g.SpawnBullet(Pos + d * Radius, d, BulletSpeed * 1.5f, BulletDmg, Team.Enemy, Affinity, Aff.Hex("#ffe1e6"), 6f, false, 4f);
                    }
                    g.Fx(VfxLib.Col(Affinity) + "_cannon_muzzle_flash", Pos + n * Radius, 90f, a0 * Mathf.Rad2Deg, 30f);
                }

                // telegraphed charge
                chargeTimer -= dt;
                if (chargeTimer <= 0f && chargeWind <= 0f && chargeTime <= 0f)
                {
                    chargeTimer = PhaseIndex == 3 ? 3.2f : 4.8f;
                    chargeWind = 0.65f;
                    chargeDir = n;
                    g.AddEffect(g.Create<Shockwave>("BossCharge").Init(Pos, U.P(90f), Aff.Hex("#ff4f6a"), 0.6f));
                }
            }

            // ---- summon minions (phase 3) ----
            if (PhaseIndex == 3)
            {
                summonTimer -= dt;
                if (summonTimer <= 0f)
                {
                    summonTimer = 5.5f;
                    int k = 3 + tier * 2;
                    for (int i = 0; i < k; i++)
                    {
                        var p = Pos + U.Dir(i / (float)k * Mathf.PI * 2f + spin) * (Radius + U.P(40f));
                        g.SpawnEnemy<Mini>(p, Aff.Random());
                        g.Fx("small_gray_dust_cloud", p, 70f, 0f, 20f);
                    }
                }
            }

            // telegraph ring: next colour while shifting, red while winding up a charge
            if (!dj && swWind > 0f)
            {
                tele.enabled = Mathf.FloorToInt(swWind * 16f) % 2 == 0;
                tele.color = Aff.Hex("#ff4f6a");
            }
            else if (chargeWind > 0f)
            {
                tele.enabled = Mathf.FloorToInt(chargeWind * 16f) % 2 == 0;
                tele.color = Aff.Hex("#ff4f6a");
            }
            else
            {
                tele.enabled = phase < 1.2f && Mathf.FloorToInt(phase * 10f) % 2 == 0;
                if (tele.enabled) tele.color = Aff.Col(Next);
            }
        }

        int beat;

        // ================= GOTH QUEEN: katana duelist =================
        // Dash-slash combos: a red lane telegraphs each dash, the dash hits hard on contact and
        // ends in a sword wave. Phase 1: 1 dash, phase 2: 2 chained, phase 3: 3 chained + backslash.
        // After a combo it stays planted for a moment: that's the punish window.
        float swCd = 2.2f, swWind, swDash, swRecover, swGap, swWindTotal = 0.5f, swSlashT, swGhostT;
        int swLeft;
        bool swHit;
        Vector2 swDir;
        SpriteRenderer lane;

        float DashSpeed => U.P(1050f + tier * 90f + (PhaseIndex - 1) * 120f) * (tier == 0 ? 0.8f : tier == 1 ? 0.9f : 1f);
        const float DashTime = 0.30f;

        void SwordCombo(float dt, GameManager g, Vector2 to, Vector2 n)
        {
            if (lane == null)
            {
                lane = new GameObject("DashLane").AddComponent<SpriteRenderer>();
                lane.transform.SetParent(transform, false);
                SpriteFactory.ApplyMaterial(lane);
                lane.sprite = SpriteFactory.Square;
                lane.sortingOrder = -50;
                lane.enabled = false;
            }

            if (swWind > 0f)
            {
                // wind-up: plant, keep tracking the player until the last 0.15s, then lock
                swWind -= dt;
                Vel = Vector2.zero;
                attackAnim = 0.3f;
                if (swWind > 0.15f) swDir = n;
                float len = DashSpeed * DashTime;
                lane.enabled = true;
                lane.color = new Color(1f, 0.25f, 0.35f, swWind > 0.15f ? 0.22f : 0.5f);
                lane.transform.localPosition = (Vector3)(swDir * len * 0.5f);
                lane.transform.localRotation = Quaternion.Euler(0f, 0f, U.Angle(swDir) * Mathf.Rad2Deg);
                lane.transform.localScale = new Vector3(len, Radius * 1.6f, 1f);
                if (swWind <= 0f)
                {
                    lane.enabled = false;
                    swDash = DashTime; swHit = false;
                    g.Shake(6f);
                    g.Fx("crimson_red_dash_afterimage_speed_streak", Pos, 160f, U.Angle(swDir) * Mathf.Rad2Deg + 180f, 30f);
                    Audio.Play("sfx_slash", 1f, 0.05f, 0.05f, 0.8f);
                }
                return;
            }
            lane.enabled = false;

            if (swDash > 0f)
            {
                swDash -= dt;
                // afterimage trail: glowing copies of the held charge pose
                swGhostT -= dt;
                if (swGhostT <= 0f)
                {
                    swGhostT = 0.028f;
                    var gc = Color.Lerp(Aff.Col(Affinity), Color.white, 0.25f); gc.a = 0.7f;
                    AfterImage.Spawn(sr, gc, 0.32f);
                }
                attackAnim = -1f;                       // don't let the "plant feet" damping slow the dash
                Vel = swDir * DashSpeed;
                if (!swHit && !g.Player.Untargetable && (g.Player.Pos - Pos).magnitude < Radius + g.Player.Radius + U.P(16f))
                {
                    swHit = true;
                    g.Player.TakeDamage(BulletDmg * 2.4f);
                    g.Fx("crimson_red_wide_sword_slash_crescent", g.Player.Pos, 130f, U.Angle(swDir) * Mathf.Rad2Deg, 40f);
                    g.Shake(10f);
                }
                if (swDash <= 0f) EndDash(g);
                return;
            }

            if (swGap > 0f)
            {
                swGap -= dt;
                Vel = Vector2.zero;
                if (swGap <= 0f) { swWind = swWindTotal = (PhaseIndex == 3 ? 0.32f : 0.42f) + (tier == 0 ? 0.15f : 0f); }   // chained dashes wind up faster
                return;
            }

            if (swRecover > 0f)
            {
                swRecover -= dt;                        // planted: punish window
                Vel = Vector2.zero;
                return;
            }

            // stalk the player, staying at dash range
            float d = to.magnitude;
            Vel = d > U.P(260f) ? n * Speed : d < U.P(150f) ? -n * Speed * 0.6f : U.Perp(n) * Speed * 0.7f;
            swCd -= dt;
            if (swCd <= 0f)
            {
                swLeft = tier == 0 ? Mathf.Min(PhaseIndex, 2) : PhaseIndex;    // 1 / 2 / 3 dashes (first boss caps at 2)
                swWind = swWindTotal = (PhaseIndex == 1 ? 0.65f : 0.5f) + (tier == 0 ? 0.25f : tier == 1 ? 0.1f : 0f);
                g.AddEffect(g.Create<Shockwave>("SwordWind").Init(Pos, U.P(90f), Aff.Hex("#ff4f6a"), 0.5f));
            }
        }

        const float SlashTime = 0.28f;

        // Goth Queen katana pose: wind up (frames 0-3), FREEZE the raised pose through the whole dash,
        // then release the cut (frames 4-7) only when she arrives.
        protected override void UpdateVisual(float dt, GameManager g)
        {
            base.UpdateVisual(dt, g);
            if (!hasArt || dj || Dead) return;
            if (swWind > 0f)
            {
                float k = 1f - Mathf.Clamp01(swWind / Mathf.Max(0.01f, swWindTotal));
                art.Hold("attack", swDir, Mathf.Min(3, Mathf.FloorToInt(k * 4f)));
            }
            else if (swDash > 0f) art.Hold("attack", swDir, 3);
            else if (swSlashT > 0f)
            {
                swSlashT -= dt;
                float k = 1f - Mathf.Clamp01(swSlashT / SlashTime);
                art.Hold("attack", swDir, 4 + Mathf.Min(3, Mathf.FloorToInt(k * 4f)));
            }
        }

        void EndDash(GameManager g)
        {
            attackAnim = 0.35f;
            swSlashT = SlashTime;
            float a0 = U.Angle(swDir);
            g.Fx("bps_boss_slash", Pos + swDir * Radius * 1.2f, 320f, a0 * Mathf.Rad2Deg, 18f);
            // pure melee: a wide sword arc in front (and behind in phase 3) - no projectiles
            float reach = Radius + U.P(PhaseIndex == 3 ? 150f : 125f);
            float half = 70f * Mathf.Deg2Rad;
            var toP = g.Player.Pos - Pos;
            bool front = toP.magnitude < reach + g.Player.Radius && Vector2.Angle(swDir, toP) * Mathf.Deg2Rad < half;
            bool back = PhaseIndex == 3 && toP.magnitude < reach * 0.8f + g.Player.Radius && Vector2.Angle(-swDir, toP) * Mathf.Deg2Rad < half;
            if (PhaseIndex == 3) g.Fx("bps_boss_slash", Pos - swDir * Radius * 1.2f, 280f, a0 * Mathf.Rad2Deg + 180f, 18f);
            if ((front || back) && !g.Player.Untargetable)
            {
                g.Player.TakeDamage(BulletDmg * 1.8f);
                g.Shake(8f);
            }
            swLeft--;
            if (swLeft > 0) swGap = 0.18f;
            else
            {
                swRecover = (PhaseIndex == 3 ? 0.7f : 1.0f) + (tier == 0 ? 0.5f : tier == 1 ? 0.2f : 0f);
                swCd = PhaseIndex == 3 ? 1.0f : PhaseIndex == 2 ? 1.4f : 1.9f;
                swCd = Mathf.Max(0.7f, swCd - tier * 0.1f) + (tier == 0 ? 0.6f : 0f);
            }
        }

        void WaveRing(GameManager g, int count, float gapAt, Color c)
        {
            float gapHalf = 0.42f - Mathf.Min(0.15f, tier * 0.03f);
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, gapAt * Mathf.Rad2Deg)) < gapHalf * Mathf.Rad2Deg) continue;
                var d = U.Dir(a);
                g.SpawnBullet(Pos + d * Radius, d, BulletSpeed * 0.8f, BulletDmg, Team.Enemy, Affinity, c, 5f, false, 4f).SetArt("bps_dj_note");
            }
        }

        void RingBurst(GameManager g, int count, float offset)
        {
            for (int i = 0; i < count; i++)
            {
                var d = U.Dir(offset + i / (float)count * Mathf.PI * 2f);
                g.SpawnBullet(Pos + d * Radius, d, BulletSpeed, BulletDmg, Team.Enemy, Affinity, Aff.Hex("#ffe1e6"), 5f, false, 4f);
            }
        }
    }
}
