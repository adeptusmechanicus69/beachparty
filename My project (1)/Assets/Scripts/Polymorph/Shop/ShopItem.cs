using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Item sold in the between-wave shop, paid with Credits dropped by enemies.
    /// ABSTRACT + POLYMORPHISM: each item decides its own price curve, when it can be bought and what it does.
    /// </summary>
    public abstract class ShopItem
    {
        public abstract string Title { get; }
        public abstract string Desc { get; }
        public virtual Color Color => Aff.Hex("#ffd166");
        protected abstract int BasePrice { get; }
        protected virtual int PriceStep => 0;          // price goes up every time it is bought
        public int Bought { get; private set; }

        public int Price => BasePrice + Bought * PriceStep;
        public virtual bool Available(GameManager g) => true;
        public bool CanBuy(GameManager g) => g.Credits >= Price && Available(g);

        public void Buy(GameManager g)
        {
            g.SpendCredits(Price);
            Bought++;
            OnBuy(g);
        }

        protected abstract void OnBuy(GameManager g);

        /// <summary>Fresh shop for a new run (prices reset).</summary>
        public static List<ShopItem> NewShop() => new List<ShopItem>
        {
            new RepairKit(), new Reroll(), new OverdriveCell(), new BlackMarketChip(),
        };
    }

    public class RepairKit : ShopItem
    {
        public override string Title => "COCONUT DRINK";
        public override string Desc => "Heal 40 HP.";
        public override Color Color => Aff.Hex("#7dd3fc");
        protected override int BasePrice => 40;
        protected override int PriceStep => 10;
        public override bool Available(GameManager g) => g.Player.Hp < g.Player.MaxHp;
        protected override void OnBuy(GameManager g) => g.Player.Heal(40f);
    }

    public class Reroll : ShopItem
    {
        public override string Title => "REROLL";
        public override string Desc => "New set of 3 upgrade cards.";
        public override Color Color => Aff.Hex("#5ef2ff");
        protected override int BasePrice => 25;
        protected override int PriceStep => 15;
        protected override void OnBuy(GameManager g) => g.RerollOffer();
    }

    public class OverdriveCell : ShopItem
    {
        public override string Title => "SUGAR RUSH SODA";
        public override string Desc => "Fill the Overdrive meter.";
        protected override int BasePrice => 70;
        protected override int PriceStep => 20;
        public override bool Available(GameManager g) => g.Player.Charge < 1f;
        protected override void OnBuy(GameManager g) => g.Player.FillCharge();
    }

    public class BlackMarketChip : ShopItem
    {
        public override string Title => "MYSTERY COCKTAIL";
        public override string Desc => "Install a random extra upgrade now.";
        public override Color Color => Aff.Hex("#ff4fd8");
        protected override int BasePrice => 120;
        protected override int PriceStep => 60;
        public override bool Available(GameManager g) => Upgrade.Roll(g.Player, 1).Count > 0;
        protected override void OnBuy(GameManager g) => g.ApplyRandomUpgrade();
    }
}
