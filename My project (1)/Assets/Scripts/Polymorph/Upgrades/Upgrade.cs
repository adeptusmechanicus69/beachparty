using System;
using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Roguelite upgrade card offered between waves.
    /// ABSTRACT + POLYMORPHISM: each card only says what it does in OnApply(); the game treats
    /// every card the same way (show 3, call Apply on the chosen one).
    /// </summary>
    public abstract class Upgrade
    {
        public abstract string Title { get; }
        public abstract string Desc { get; }
        public virtual Color Color => Aff.Hex("#5ef2ff");
        public virtual int MaxStacks => 8;
        /// <summary>-1 = every form, else the form (Affinity) this card is for (shown as its shape icon).</summary>
        public virtual int FormIndex => -1;

        string Id => GetType().Name;
        public int Level(Player p) => p.Stacks(Id);
        public bool CanOffer(Player p) => p.Stacks(Id) < MaxStacks;

        public void Apply(Player p, GameManager g)
        {
            p.AddStack(Id);
            OnApply(p, g);
        }

        protected abstract void OnApply(Player p, GameManager g);

        /// <summary>Every card in the game. Add a new class here to add it to the pool.</summary>
        public static readonly Func<Upgrade>[] Pool =
        {
            () => new OverclockedCore(), () => new NeuralTrigger(), () => new ChromeLegs(),
            () => new BioPlating(), () => new VampireCode(), () => new SplitArrow(),
            () => new WideEdge(), () => new SingularityOrb(), () => new SwapShock(),
            () => new CritChip(), () => new CooldownHack(),
            () => new SunTan(), () => new SurfSkills(), () => new BubbleMagic(), () => new WaterGunPro(), () => new SecondWind(),
            () => new BeachUmbrella(), () => new CoconutDrink(), () => new SeaUrchin(), () => new SlipperyOil(),
            () => new BeachBallBoom(), () => new TipJar(), () => new PartyHype(), () => new Riptide(),
            () => new TidalCombo(), () => new SpaDay(), () => new FireHose(), () => new GlassCannon(),
        };

        public static List<Upgrade> Roll(Player p, int count)
        {
            var all = new List<Upgrade>();
            foreach (var f in Pool) { var u = f(); if (u.CanOffer(p)) all.Add(u); }
            for (int i = all.Count - 1; i > 0; i--)       // shuffle
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var t = all[i]; all[i] = all[j]; all[j] = t;
            }
            if (all.Count > count) all.RemoveRange(count, all.Count - count);
            return all;
        }
    }

    // ---------------- general ----------------
    public class OverclockedCore : Upgrade
    {
        public override string Title => "SUNSCREEN SPF 100";
        public override string Desc => "+20% damage for every form.";
        protected override void OnApply(Player p, GameManager g) => p.AddDamage(0.2f);
    }

    public class NeuralTrigger : Upgrade
    {
        public override string Title => "QUICK TRIGGER";
        public override string Desc => "+15% attack speed.";
        protected override void OnApply(Player p, GameManager g) => p.AddFireRate(0.15f);
    }

    public class ChromeLegs : Upgrade
    {
        public override string Title => "FLIP FLOPS";
        public override string Desc => "+12% move speed.";
        public override int MaxStacks => 6;
        protected override void OnApply(Player p, GameManager g) => p.AddMove(0.12f);
    }

    public class BioPlating : Upgrade
    {
        public override string Title => "LIFE VEST";
        public override string Desc => "+25 max HP and heal 25.";
        public override Color Color => Aff.Hex("#7dd3fc");
        protected override void OnApply(Player p, GameManager g) => p.AddMaxHp(25f);
    }

    public class VampireCode : Upgrade
    {
        public override string Title => "BBQ SNACKS";
        public override string Desc => "Heal 2 HP on every kill.";
        public override Color Color => Aff.Hex("#ff4f6a");
        protected override void OnApply(Player p, GameManager g) => p.AddLifeSteal(2f);
    }

    public class CritChip : Upgrade
    {
        public override string Title => "LUCKY SHELL";
        public override string Desc => "+10% chance to deal double damage.";
        public override Color Color => Aff.Hex("#ffd166");
        public override int MaxStacks => 6;
        protected override void OnApply(Player p, GameManager g) => p.AddCrit(0.1f);
    }

    public class CooldownHack : Upgrade
    {
        public override string Title => "ICE COLD DRINK";
        public override string Desc => "Specials recharge 25% faster.";
        protected override void OnApply(Player p, GameManager g) => p.AddSpecialRate(0.25f);
    }

    // ---------------- form specific ----------------
    public class WideEdge : Upgrade
    {
        public override int FormIndex => 0;
        public override string Title => "LONG BOARD";
        public override string Desc => "BLADE: slash reach +25%.";
        public override Color Color => Aff.Col(Affinity.Blade);
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) => p.AddBladeRange(0.25f);
    }

    public class SingularityOrb : Upgrade
    {
        public override int FormIndex => 1;
        public override string Title => "GIANT BUBBLE";
        public override string Desc => "ARCANE: orb +30% size and damage.";
        public override Color Color => Aff.Col(Affinity.Arcane);
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) => p.AddOrbPower(0.3f);
    }

    public class SplitArrow : Upgrade
    {
        public override int FormIndex => 2;
        public override string Title => "TRIPLE NOZZLE";
        public override string Desc => "RANGER: +2 arrows per shot.";
        public override Color Color => Aff.Col(Affinity.Ranger);
        public override int MaxStacks => 4;
        protected override void OnApply(Player p, GameManager g) => p.AddArrows(2);
    }

    public class SwapShock : Upgrade
    {
        public override string Title => "CANNONBALL";
        public override string Desc => "Swapping form blasts nearby enemies with the new colour.";
        public override Color Color => Aff.Hex("#ff4fd8");
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) => p.AddSwapShock();
    }

    // ---------------- new: deeper builds ----------------
    /// <summary>Never maxes out, so there is always something to pick in endless runs.</summary>
    public class SunTan : Upgrade
    {
        public override string Title => "GOLDEN TAN";
        public override string Desc => "+8% damage and +10 max HP. Stacks forever.";
        public override Color Color => Aff.Hex("#ffb347");
        public override int MaxStacks => 999;
        protected override void OnApply(Player p, GameManager g) { p.AddDamage(0.08f); p.AddMaxHp(10f); }
    }

    public class SurfSkills : Upgrade
    {
        public override int FormIndex => 0;
        public override string Title => "SURF SKILLS";
        public override string Desc => "BLADE: +25% damage, special recharges 15% faster.";
        public override Color Color => Aff.Col(Affinity.Blade);
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) { p.AddFormDamage(Affinity.Blade, 0.25f); p.AddFormSpecialRate(Affinity.Blade, 0.15f); }
    }

    public class BubbleMagic : Upgrade
    {
        public override int FormIndex => 1;
        public override string Title => "BUBBLE MAGIC";
        public override string Desc => "ARCANE: +25% damage, special recharges 15% faster.";
        public override Color Color => Aff.Col(Affinity.Arcane);
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) { p.AddFormDamage(Affinity.Arcane, 0.25f); p.AddFormSpecialRate(Affinity.Arcane, 0.15f); }
    }

    public class WaterGunPro : Upgrade
    {
        public override int FormIndex => 2;
        public override string Title => "WATER GUN PRO";
        public override string Desc => "RANGER: +25% damage, special recharges 15% faster.";
        public override Color Color => Aff.Col(Affinity.Ranger);
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) { p.AddFormDamage(Affinity.Ranger, 0.25f); p.AddFormSpecialRate(Affinity.Ranger, 0.15f); }
    }

    // ---------------- defence ----------------
    public class BeachUmbrella : Upgrade
    {
        public override string Title => "BEACH UMBRELLA";
        public override string Desc => "Take 8% less damage.";
        public override Color Color => Aff.Hex("#7dd3fc");
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) => p.AddArmor(0.08f);
    }

    public class CoconutDrink : Upgrade
    {
        public override string Title => "COCONUT WATER";
        public override string Desc => "Regenerate 1.5 HP per second.";
        public override Color Color => Aff.Hex("#8be36a");
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) => p.AddRegen(1.5f);
    }

    public class SeaUrchin : Upgrade
    {
        public override string Title => "SEA URCHIN";
        public override string Desc => "When hit, spikes deal 25 damage to enemies around you.";
        public override Color Color => Aff.Hex("#ff8fb1");
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) => p.AddThorns(25f);
    }

    public class SlipperyOil : Upgrade
    {
        public override string Title => "SLIPPERY OIL";
        public override string Desc => "8% chance to dodge a hit completely.";
        public override Color Color => Aff.Hex("#ffd166");
        public override int MaxStacks => 4;
        protected override void OnApply(Player p, GameManager g) => p.AddDodge(0.08f);
    }

    // ---------------- offence / economy ----------------
    public class BeachBallBoom : Upgrade
    {
        public override string Title => "BEACH BALL BOOM";
        public override string Desc => "Enemies burst on death for 30 damage around them.";
        public override Color Color => Aff.Hex("#ff6fd8");
        public override int MaxStacks => 5;
        protected override void OnApply(Player p, GameManager g) => p.AddKillBoom(30f);
    }

    public class TipJar : Upgrade
    {
        public override string Title => "TIP JAR";
        public override string Desc => "+25% credits from kills, +40 credits now.";
        public override Color Color => Aff.Hex("#ffd166");
        public override int MaxStacks => 4;
        protected override void OnApply(Player p, GameManager g) { p.AddCreditMul(0.25f); g.AddCredits(40); }
    }

    public class PartyHype : Upgrade
    {
        public override string Title => "PARTY HYPE";
        public override string Desc => "Overdrive charges 30% faster.";
        public override Color Color => Aff.Hex("#ff4fd8");
        public override int MaxStacks => 4;
        protected override void OnApply(Player p, GameManager g) => p.AddChargeMul(0.3f);
    }

    public class Riptide : Upgrade
    {
        public override string Title => "RIPTIDE";
        public override string Desc => "+40% damage to enemies under 30% HP.";
        public override Color Color => Aff.Hex("#56d8ff");
        public override int MaxStacks => 4;
        protected override void OnApply(Player p, GameManager g) => p.AddExecute(0.4f);
    }

    public class GlassCannon : Upgrade
    {
        public override string Title => "NO SUNSCREEN";
        public override string Desc => "+35% damage, but -15 max HP.";
        public override Color Color => Aff.Hex("#ff4f6a");
        public override int MaxStacks => 3;
        protected override void OnApply(Player p, GameManager g) { p.AddDamage(0.35f); p.AddMaxHp(-15f); }
    }

    // ---------------- form specials ----------------
    public class TidalCombo : Upgrade
    {
        public override int FormIndex => 0;
        public override string Title => "TIDAL COMBO";
        public override string Desc => "BLADE: Alpha Strike hits +2 enemies and heals 3 per hit.";
        public override Color Color => Aff.Col(Affinity.Blade);
        public override int MaxStacks => 4;
        protected override void OnApply(Player p, GameManager g) { p.AddAlphaStrikes(2); p.AddAlphaHeal(3f); }
    }

    public class SpaDay : Upgrade
    {
        public override int FormIndex => 1;
        public override string Title => "SPA DAY";
        public override string Desc => "ARCANE: Nova heals 15 HP and recharges 15% faster.";
        public override Color Color => Aff.Col(Affinity.Arcane);
        public override int MaxStacks => 3;
        protected override void OnApply(Player p, GameManager g) { p.SetNovaHeal(15f * p.Stacks(nameof(SpaDay))); p.AddFormSpecialRate(Affinity.Arcane, 0.15f); }
    }

    public class FireHose : Upgrade
    {
        public override int FormIndex => 2;
        public override string Title => "FIRE HOSE";
        public override string Desc => "RANGER: +1 arrow per shot and +10% attack speed.";
        public override Color Color => Aff.Col(Affinity.Ranger);
        public override int MaxStacks => 4;
        protected override void OnApply(Player p, GameManager g) { p.AddArrows(1); p.AddFireRate(0.1f); }
    }

    public class SecondWind : Upgrade
    {
        public override string Title => "SPARE FLOATIE";
        public override string Desc => "Revive once with half HP when you would die.";
        public override Color Color => Aff.Hex("#ff7aa2");
        public override int MaxStacks => 2;
        protected override void OnApply(Player p, GameManager g) => p.AddRevive(1);
    }
}
