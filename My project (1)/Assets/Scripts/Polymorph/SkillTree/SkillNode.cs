using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// One node of the permanent Neural Tree. Bought with SHARDS earned at the end of a run;
    /// every owned level is applied to the player at the start of each new run.
    /// ABSTRACT + POLYMORPHISM: SkillTree only knows "Apply(player, level)"; each node decides what that means.
    /// </summary>
    public abstract class SkillNode
    {
        public abstract string Id { get; }
        public abstract string Title { get; }
        public abstract string Desc { get; }
        public abstract int Branch { get; }          // 0 Blade, 1 Arcane, 2 Ranger, 3 Core
        public abstract int Tier { get; }            // 0..7 (row in the tree)
        public virtual int MaxLevel => 3;
        protected virtual int BaseCost => 2;
        protected virtual int CostStep => 1;
        /// <summary>Id of the node that must have at least 1 level first (null = root).</summary>
        public virtual string Requires => null;
        public virtual bool Capstone => false;

        public Color Color => Branch < 3 ? Aff.Col(Aff.All[Branch]) : Aff.Hex("#ffd166");
        public int Cost(int currentLevel) => BaseCost + currentLevel * CostStep;

        public abstract void Apply(Player p, GameManager g, int level);
    }

    // ===================== BLADE =====================
    public class SharpenedEdge : SkillNode
    {
        public override string Id => "blade_dmg"; public override string Title => "SHARPENED EDGE";
        public override string Desc => "Blade damage +15% per level.";
        public override int Branch => 0; public override int Tier => 0;
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormDamage(Affinity.Blade, 0.15f * lv);
    }
    public class LongReach : SkillNode
    {
        public override string Id => "blade_reach"; public override string Title => "LONG REACH";
        public override string Desc => "Slash reach +15% per level.";
        public override int Branch => 0; public override int Tier => 1; public override int MaxLevel => 2;
        public override string Requires => "blade_dmg";
        public override void Apply(Player p, GameManager g, int lv) => p.AddBladeRange(0.15f * lv);
    }
    public class QuickDash : SkillNode
    {
        public override string Id => "blade_cd"; public override string Title => "QUICK DASH";
        public override string Desc => "Alpha Strike recharges 25% faster per level.";
        public override int Branch => 0; public override int Tier => 2; public override int MaxLevel => 2;
        protected override int BaseCost => 3;
        public override string Requires => "blade_reach";
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormSpecialRate(Affinity.Blade, 0.25f * lv);
    }
    public class Riposte : SkillNode
    {
        public override string Id => "blade_cap"; public override string Title => "RIPOSTE";
        public override string Desc => "Parried bullets deal triple damage.";
        public override int Branch => 0; public override int Tier => 3; public override int MaxLevel => 1;
        protected override int BaseCost => 6; public override bool Capstone => true;
        public override string Requires => "blade_cd";
        public override void Apply(Player p, GameManager g, int lv) => p.SetParryMul(3f);
    }

    // ===================== ARCANE =====================
    public class ChargedOrb : SkillNode
    {
        public override string Id => "arc_dmg"; public override string Title => "CHARGED ORB";
        public override string Desc => "Arcane damage +15% per level.";
        public override int Branch => 1; public override int Tier => 0;
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormDamage(Affinity.Arcane, 0.15f * lv);
    }
    public class DenseCore : SkillNode
    {
        public override string Id => "arc_size"; public override string Title => "DENSE CORE";
        public override string Desc => "Orb size and power +15% per level.";
        public override int Branch => 1; public override int Tier => 1; public override int MaxLevel => 2;
        public override string Requires => "arc_dmg";
        public override void Apply(Player p, GameManager g, int lv) => p.AddOrbPower(0.15f * lv);
    }
    public class NovaTuning : SkillNode
    {
        public override string Id => "arc_cd"; public override string Title => "NOVA TUNING";
        public override string Desc => "Nova recharges 25% faster per level.";
        public override int Branch => 1; public override int Tier => 2; public override int MaxLevel => 2;
        protected override int BaseCost => 3;
        public override string Requires => "arc_size";
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormSpecialRate(Affinity.Arcane, 0.25f * lv);
    }
    public class ManaShield : SkillNode
    {
        public override string Id => "arc_cap"; public override string Title => "MANA SHIELD";
        public override string Desc => "Every Nova heals 12 HP.";
        public override int Branch => 1; public override int Tier => 3; public override int MaxLevel => 1;
        protected override int BaseCost => 6; public override bool Capstone => true;
        public override string Requires => "arc_cd";
        public override void Apply(Player p, GameManager g, int lv) => p.SetNovaHeal(12f);
    }

    // ===================== RANGER =====================
    public class SharpArrows : SkillNode
    {
        public override string Id => "rng_dmg"; public override string Title => "SHARP ARROWS";
        public override string Desc => "Ranger damage +15% per level.";
        public override int Branch => 2; public override int Tier => 0;
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormDamage(Affinity.Ranger, 0.15f * lv);
    }
    public class ExtraQuiver : SkillNode
    {
        public override string Id => "rng_arrows"; public override string Title => "EXTRA QUIVER";
        public override string Desc => "+1 arrow per shot per level.";
        public override int Branch => 2; public override int Tier => 1; public override int MaxLevel => 2;
        protected override int BaseCost => 3;
        public override string Requires => "rng_dmg";
        public override void Apply(Player p, GameManager g, int lv) => p.AddArrows(lv);
    }
    public class VolleyTuning : SkillNode
    {
        public override string Id => "rng_cd"; public override string Title => "VOLLEY TUNING";
        public override string Desc => "Homing Arrows recharge 25% faster per level.";
        public override int Branch => 2; public override int Tier => 2; public override int MaxLevel => 2;
        protected override int BaseCost => 3;
        public override string Requires => "rng_arrows";
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormSpecialRate(Affinity.Ranger, 0.25f * lv);
    }
    public class HuntersMark : SkillNode
    {
        public override string Id => "rng_cap"; public override string Title => "HUNTER'S MARK";
        public override string Desc => "+12% crit chance (double damage).";
        public override int Branch => 2; public override int Tier => 3; public override int MaxLevel => 1;
        protected override int BaseCost => 6; public override bool Capstone => true;
        public override string Requires => "rng_cd";
        public override void Apply(Player p, GameManager g, int lv) => p.AddCrit(0.12f);
    }

    // ===================== CORE =====================
    public class HardenedShell : SkillNode
    {
        public override string Id => "core_hp"; public override string Title => "HARDENED SHELL";
        public override string Desc => "+10 max HP per level.";
        public override int Branch => 3; public override int Tier => 0;
        public override void Apply(Player p, GameManager g, int lv) => p.AddMaxHp(10f * lv);
    }
    public class StartingFunds : SkillNode
    {
        public override string Id => "core_cr"; public override string Title => "STARTING FUNDS";
        public override string Desc => "Start each run with +30 CR per level.";
        public override int Branch => 3; public override int Tier => 1;
        public override string Requires => "core_hp";
        public override void Apply(Player p, GameManager g, int lv) => g.AddCredits(30 * lv);
    }
    public class OverdriveBattery : SkillNode
    {
        public override string Id => "core_od"; public override string Title => "OVERDRIVE BATTERY";
        public override string Desc => "Start each run with +50% Overdrive charge per level.";
        public override int Branch => 3; public override int Tier => 2; public override int MaxLevel => 2;
        protected override int BaseCost => 3;
        public override string Requires => "core_cr";
        public override void Apply(Player p, GameManager g, int lv) => p.AddCharge(0.5f * lv);
    }
    public class SecondLife : SkillNode
    {
        public override string Id => "core_cap"; public override string Title => "SECOND LIFE";
        public override string Desc => "Once per run, revive with 50% HP when you die.";
        public override int Branch => 3; public override int Tier => 3; public override int MaxLevel => 1;
        protected override int BaseCost => 8; public override bool Capstone => true;
        public override string Requires => "core_od";
        public override void Apply(Player p, GameManager g, int lv) => p.AddRevive(1);
    }

    // =====================================================================
    // DEEP TIERS (4..7) - unlocked after the capstone of the branch
    // =====================================================================

    // ---- BLADE ----
    public class WujuStyle : SkillNode
    {
        public override string Id => "blade_t4"; public override string Title => "WAVE RIDER";
        public override string Desc => "Blade damage +20% per level.";
        public override int Branch => 0; public override int Tier => 4; public override int MaxLevel => 3;
        protected override int BaseCost => 6; protected override int CostStep => 2;
        public override string Requires => "blade_cap";
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormDamage(Affinity.Blade, 0.2f * lv);
    }
    public class Meditate : SkillNode
    {
        public override string Id => "blade_t5"; public override string Title => "SEA BREEZE";
        public override string Desc => "Every Alpha Strike hit heals 3 HP per level.";
        public override int Branch => 0; public override int Tier => 5; public override int MaxLevel => 3;
        protected override int BaseCost => 7; protected override int CostStep => 2;
        public override string Requires => "blade_t4";
        public override void Apply(Player p, GameManager g, int lv) => p.AddAlphaHeal(3f * lv);
    }
    public class DoubleStrike : SkillNode
    {
        public override string Id => "blade_t6"; public override string Title => "RIPTIDE STRIKE";
        public override string Desc => "Alpha Strike hits +1 more enemy per level.";
        public override int Branch => 0; public override int Tier => 6; public override int MaxLevel => 2;
        protected override int BaseCost => 9; protected override int CostStep => 4;
        public override string Requires => "blade_t5";
        public override void Apply(Player p, GameManager g, int lv) => p.AddAlphaStrikes(lv);
    }
    public class Highlander : SkillNode
    {
        public override string Id => "blade_t7"; public override string Title => "BEACH HIGHLANDER";
        public override string Desc => "+15% move speed and +25% attack speed.";
        public override int Branch => 0; public override int Tier => 7; public override int MaxLevel => 1;
        protected override int BaseCost => 18; public override bool Capstone => true;
        public override string Requires => "blade_t6";
        public override void Apply(Player p, GameManager g, int lv) { p.AddMove(0.15f); p.AddFireRate(0.25f); }
    }

    // ---- ARCANE ----
    public class BigBubbles : SkillNode
    {
        public override string Id => "arc_t4"; public override string Title => "BIG BUBBLES";
        public override string Desc => "Orb size and power +20% per level.";
        public override int Branch => 1; public override int Tier => 4; public override int MaxLevel => 3;
        protected override int BaseCost => 6; protected override int CostStep => 2;
        public override string Requires => "arc_cap";
        public override void Apply(Player p, GameManager g, int lv) => p.AddOrbPower(0.2f * lv);
    }
    public class TidePool : SkillNode
    {
        public override string Id => "arc_t5"; public override string Title => "TIDE POOL";
        public override string Desc => "Arcane damage +20% per level.";
        public override int Branch => 1; public override int Tier => 5; public override int MaxLevel => 3;
        protected override int BaseCost => 7; protected override int CostStep => 2;
        public override string Requires => "arc_t4";
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormDamage(Affinity.Arcane, 0.2f * lv);
    }
    public class Whirlpool : SkillNode
    {
        public override string Id => "arc_t6"; public override string Title => "WHIRLPOOL";
        public override string Desc => "Nova recharges 20% faster per level.";
        public override int Branch => 1; public override int Tier => 6; public override int MaxLevel => 2;
        protected override int BaseCost => 9; protected override int CostStep => 4;
        public override string Requires => "arc_t5";
        public override void Apply(Player p, GameManager g, int lv) => p.AddFormSpecialRate(Affinity.Arcane, 0.2f * lv);
    }
    public class Tsunami : SkillNode
    {
        public override string Id => "arc_t7"; public override string Title => "TSUNAMI";
        public override string Desc => "Nova heals 25 HP and Arcane damage +30%.";
        public override int Branch => 1; public override int Tier => 7; public override int MaxLevel => 1;
        protected override int BaseCost => 18; public override bool Capstone => true;
        public override string Requires => "arc_t6";
        public override void Apply(Player p, GameManager g, int lv) { p.SetNovaHeal(25f); p.AddFormDamage(Affinity.Arcane, 0.3f); }
    }

    // ---- RANGER ----
    public class EagleEye : SkillNode
    {
        public override string Id => "rng_t4"; public override string Title => "SEAGULL EYE";
        public override string Desc => "+5% crit chance per level.";
        public override int Branch => 2; public override int Tier => 4; public override int MaxLevel => 3;
        protected override int BaseCost => 6; protected override int CostStep => 2;
        public override string Requires => "rng_cap";
        public override void Apply(Player p, GameManager g, int lv) => p.AddCrit(0.05f * lv);
    }
    public class SplitShot : SkillNode
    {
        public override string Id => "rng_t5"; public override string Title => "SPRINKLER";
        public override string Desc => "+1 arrow per shot per level.";
        public override int Branch => 2; public override int Tier => 5; public override int MaxLevel => 2;
        protected override int BaseCost => 8; protected override int CostStep => 3;
        public override string Requires => "rng_t4";
        public override void Apply(Player p, GameManager g, int lv) => p.AddArrows(lv);
    }
    public class QuickDraw : SkillNode
    {
        public override string Id => "rng_t6"; public override string Title => "QUICK DRAW";
        public override string Desc => "+8% attack speed per level.";
        public override int Branch => 2; public override int Tier => 6; public override int MaxLevel => 3;
        protected override int BaseCost => 8; protected override int CostStep => 3;
        public override string Requires => "rng_t5";
        public override void Apply(Player p, GameManager g, int lv) => p.AddFireRate(0.08f * lv);
    }
    public class StormOfArrows : SkillNode
    {
        public override string Id => "rng_t7"; public override string Title => "MONSOON";
        public override string Desc => "Ranger damage +40% and Homing Arrows recharge 30% faster.";
        public override int Branch => 2; public override int Tier => 7; public override int MaxLevel => 1;
        protected override int BaseCost => 18; public override bool Capstone => true;
        public override string Requires => "rng_t6";
        public override void Apply(Player p, GameManager g, int lv) { p.AddFormDamage(Affinity.Ranger, 0.4f); p.AddFormSpecialRate(Affinity.Ranger, 0.3f); }
    }

    // ---- CORE ----
    public class VitaminD : SkillNode
    {
        public override string Id => "core_t4"; public override string Title => "VITAMIN SEA";
        public override string Desc => "+15 max HP per level.";
        public override int Branch => 3; public override int Tier => 4; public override int MaxLevel => 5;
        protected override int BaseCost => 5; protected override int CostStep => 2;
        public override string Requires => "core_cap";
        public override void Apply(Player p, GameManager g, int lv) => p.AddMaxHp(15f * lv);
    }
    public class CoconutWater : SkillNode
    {
        public override string Id => "core_t5"; public override string Title => "COCONUT WATER";
        public override string Desc => "Heal 1 HP per kill per level.";
        public override int Branch => 3; public override int Tier => 5; public override int MaxLevel => 3;
        protected override int BaseCost => 7; protected override int CostStep => 3;
        public override string Requires => "core_t4";
        public override void Apply(Player p, GameManager g, int lv) => p.AddLifeSteal(1f * lv);
    }
    public class BeachBum : SkillNode
    {
        public override string Id => "core_t6"; public override string Title => "BEACH SPRINT";
        public override string Desc => "+6% move speed per level.";
        public override int Branch => 3; public override int Tier => 6; public override int MaxLevel => 3;
        protected override int BaseCost => 8; protected override int CostStep => 3;
        public override string Requires => "core_t5";
        public override void Apply(Player p, GameManager g, int lv) => p.AddMove(0.06f * lv);
    }
    public class SummerLegend : SkillNode
    {
        public override string Id => "core_t7"; public override string Title => "SUMMER LEGEND";
        public override string Desc => "+1 extra revive and +15% damage for every form.";
        public override int Branch => 3; public override int Tier => 7; public override int MaxLevel => 1;
        protected override int BaseCost => 22; public override bool Capstone => true;
        public override string Requires => "core_t6";
        public override void Apply(Player p, GameManager g, int lv) { p.AddRevive(1); p.AddDamage(0.15f); }
    }
}
