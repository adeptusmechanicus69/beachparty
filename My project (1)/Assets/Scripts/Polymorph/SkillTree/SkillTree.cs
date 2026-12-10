using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>Permanent meta-progression saved in PlayerPrefs (shards + level of each node).</summary>
    public static class SkillTree
    {
        public static readonly List<SkillNode> Nodes = new List<SkillNode>
        {
            new SharpenedEdge(), new LongReach(), new QuickDash(), new Riposte(),
            new ChargedOrb(), new DenseCore(), new NovaTuning(), new ManaShield(),
            new SharpArrows(), new ExtraQuiver(), new VolleyTuning(), new HuntersMark(),
            new HardenedShell(), new StartingFunds(), new OverdriveBattery(), new SecondLife(),
            // deep tiers
            new WujuStyle(), new Meditate(), new DoubleStrike(), new Highlander(),
            new BigBubbles(), new TidePool(), new Whirlpool(), new Tsunami(),
            new EagleEye(), new SplitShot(), new QuickDraw(), new StormOfArrows(),
            new VitaminD(), new CoconutWater(), new BeachBum(), new SummerLegend(),
        };
        public const int Tiers = 8;

        const string ShardKey = "polymorph_shards";
        static string Key(SkillNode n) => "polymorph_skill_" + n.Id;

        public static int Shards
        {
            get => PlayerPrefs.GetInt(ShardKey, 0);
            private set { PlayerPrefs.SetInt(ShardKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static void Spend(int n) => Shards -= n;
        public static void AddShards(int n) => Shards += n;

        public static int Level(SkillNode n) => PlayerPrefs.GetInt(Key(n), 0);
        static void SetLevel(SkillNode n, int lv) { PlayerPrefs.SetInt(Key(n), lv); PlayerPrefs.Save(); }

        public static SkillNode Find(string id) => Nodes.Find(n => n.Id == id);

        public static bool Unlocked(SkillNode n)
        {
            if (n.Requires == null) return true;
            var req = Find(n.Requires);
            return req == null || Level(req) > 0;
        }

        public static bool CanBuy(SkillNode n) =>
            Unlocked(n) && Level(n) < n.MaxLevel && Shards >= n.Cost(Level(n));

        public static bool Buy(SkillNode n)
        {
            if (!CanBuy(n)) return false;
            Shards -= n.Cost(Level(n));
            SetLevel(n, Level(n) + 1);
            return true;
        }

        public static int Spent()
        {
            int total = 0;
            foreach (var n in Nodes)
                for (int lv = 0; lv < Level(n); lv++) total += n.Cost(lv);
            return total;
        }

        /// <summary>Refund every shard and clear the tree.</summary>
        public static void Respec()
        {
            int refund = Spent();
            foreach (var n in Nodes) SetLevel(n, 0);
            Shards += refund;
        }

        /// <summary>Shards for a finished run: waves matter most, kills and score add a little.</summary>
        public static int Award(int score, int wave, int kills)
        {
            int n = wave * 2 + kills / 15 + score / 1000;
            n = Mathf.Max(1, n);
            Shards += n;
            return n;
        }

        /// <summary>Called at the start of every run: apply all owned levels to the new player.</summary>
        public static void ApplyAll(Player p, GameManager g)
        {
            SkillWeb.ApplyAll(p, g);          // the radial skill web (current system)
            foreach (var n in Nodes)          // legacy linear tree (refunded on migration, normally all 0)
            {
                int lv = Level(n);
                if (lv > 0) n.Apply(p, g, lv);
            }
        }
    }
}
