using System;
using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    public enum WebKind { Root, Minor, Notable, Keystone, Ring }

    public class WebNode
    {
        public string Id, Name, Desc;
        public Vector2 Pos;               // layout position (centre = 0,0; y grows downward)
        public WebKind Kind;
        public int Branch;                // 0..5, -1 for root / ring
        public int Cost;
        public Action<Player, GameManager> Apply;
    }

    /// <summary>
    /// SUMMER TREE as a radial skill WEB (Path-of-Exile style) built on <see cref="Graph{T}"/>.
    /// Six branches grow out of the centre; each has a spine, two hexagon clusters with a
    /// notable in the middle, and a keystone at the tip. An outer ring links every branch,
    /// so the web has cycles (a real graph, not just a tree).
    /// Rule: you can buy a skill if it touches a skill you already own (graph adjacency).
    /// Hovering a far skill runs BFS to show the cheapest chain of skills to reach it.
    /// </summary>
    public static class SkillWeb
    {
        public static readonly Graph<WebNode> G = new Graph<WebNode>();
        public static readonly HashSet<int> Owned = new HashSet<int>();
        public static int Root { get; private set; }

        public static readonly string[] BranchNames = { "BLADE", "SPEED", "ARCANE", "VITALITY", "RANGER", "FORTUNE" };
        public static readonly Color[] BranchColors =
        {
            Aff.Hex("#ff6a3d"), Aff.Hex("#56d8ff"), Aff.Hex("#b58cff"), Aff.Hex("#8be36a"), Aff.Hex("#5fe0a0"), Aff.Hex("#ffd166"),
        };

        const string SaveKey = "skillweb_owned", MigratedKey = "skillweb_migrated";
        static bool built;

        // ---------------------------------------------------------------- build
        struct BranchDef
        {
            public string minorName, minorDesc; public Action<Player, GameManager> minor;
            public string aName, aDesc; public Action<Player, GameManager> a;
            public string bName, bDesc; public Action<Player, GameManager> b;
            public string kName, kDesc; public Action<Player, GameManager> k;
            public string cName, cDesc; public Action<Player, GameManager> c;   // outer cluster notable (past the ring)
            public string mName, mDesc; public Action<Player, GameManager> m;   // MASTERY keystone at the very edge
        }

        static BranchDef[] Defs() => new[]
        {
            new BranchDef {   // 0 BLADE
                minorName = "Edge", minorDesc = "Blade damage +5%", minor = (p, g) => p.AddFormDamage(Affinity.Blade, 0.05f),
                aName = "Long Reach", aDesc = "Blade slash reach +15%", a = (p, g) => p.AddBladeRange(0.15f),
                bName = "Riptide Strike", bDesc = "Alpha Strike hits +1 enemy", b = (p, g) => p.AddAlphaStrikes(1),
                kName = "WAVE RIDER", kDesc = "Blade damage +30%, parry reflects x2, Alpha Strike heals 3 per hit",
                k = (p, g) => { p.AddFormDamage(Affinity.Blade, 0.3f); p.SetParryMul(2f); p.AddAlphaHeal(3f); },
                cName = "Sharkbite", cDesc = "Blade damage +12%, slash reach +10%", c = (p, g) => { p.AddFormDamage(Affinity.Blade, 0.12f); p.AddBladeRange(0.1f); },
                mName = "RONIN OF THE REEF", mDesc = "Blade damage +40%, Alpha Strike +2 hits, take 10% less damage",
                m = (p, g) => { p.AddFormDamage(Affinity.Blade, 0.4f); p.AddAlphaStrikes(2); p.AddArmor(0.1f); }, },
            new BranchDef {   // 1 SPEED
                minorName = "Flip Flops", minorDesc = "Move speed +2%", minor = (p, g) => p.AddMove(0.02f),
                aName = "Quick Hands", aDesc = "Attack speed +8%", a = (p, g) => p.AddFireRate(0.08f),
                bName = "Second Wind", bDesc = "All specials recharge 15% faster", b = (p, g) => p.AddSpecialRate(0.15f),
                kName = "BEACH HIGHLANDER", kDesc = "Move speed +10%, attack speed +15%",
                k = (p, g) => { p.AddMove(0.1f); p.AddFireRate(0.15f); },
                cName = "Tailwind", cDesc = "Dodge chance +6%", c = (p, g) => p.AddDodge(0.06f),
                mName = "JET SKI", mDesc = "Move speed +12%, attack speed +20%, dodge +8%",
                m = (p, g) => { p.AddMove(0.12f); p.AddFireRate(0.2f); p.AddDodge(0.08f); }, },
            new BranchDef {   // 2 ARCANE
                minorName = "Bubble", minorDesc = "Arcane damage +5%", minor = (p, g) => p.AddFormDamage(Affinity.Arcane, 0.05f),
                aName = "Big Bubbles", aDesc = "Orb size and power +20%", a = (p, g) => p.AddOrbPower(0.2f),
                bName = "Whirlpool", bDesc = "Nova recharges 20% faster", b = (p, g) => p.AddFormSpecialRate(Affinity.Arcane, 0.2f),
                kName = "TSUNAMI", kDesc = "Nova heals 25 HP, Arcane damage +25%",
                k = (p, g) => { p.SetNovaHeal(25f); p.AddFormDamage(Affinity.Arcane, 0.25f); },
                cName = "Sea Foam", cDesc = "Orb size and power +20%, Arcane damage +8%", c = (p, g) => { p.AddOrbPower(0.2f); p.AddFormDamage(Affinity.Arcane, 0.08f); },
                mName = "MOON TIDE", mDesc = "Arcane damage +40%, Nova heals 35 HP, regenerate 1 HP/s",
                m = (p, g) => { p.AddFormDamage(Affinity.Arcane, 0.4f); p.SetNovaHeal(35f); p.AddRegen(1f); }, },
            new BranchDef {   // 3 VITALITY
                minorName = "Sunscreen", minorDesc = "Max HP +6", minor = (p, g) => p.AddMaxHp(6f),
                aName = "Coconut Water", aDesc = "Heal 1 HP per kill", a = (p, g) => p.AddLifeSteal(1f),
                bName = "Vitamin Sea", bDesc = "Max HP +30", b = (p, g) => p.AddMaxHp(30f),
                kName = "SPARE FLOATIE", kDesc = "Revive once with half HP",
                k = (p, g) => p.AddRevive(1),
                cName = "Shade Tent", cDesc = "Take 8% less damage", c = (p, g) => p.AddArmor(0.08f),
                mName = "LIFEGUARD ON DUTY", mDesc = "Max HP +60, regenerate 2 HP/s, spikes deal 30 when you are hit",
                m = (p, g) => { p.AddMaxHp(60f); p.AddRegen(2f); p.AddThorns(30f); }, },
            new BranchDef {   // 4 RANGER
                minorName = "Nozzle", minorDesc = "Ranger damage +5%", minor = (p, g) => p.AddFormDamage(Affinity.Ranger, 0.05f),
                aName = "Sprinkler", aDesc = "+1 arrow per shot", a = (p, g) => p.AddArrows(1),
                bName = "Seagull Eye", bDesc = "Crit chance +6%", b = (p, g) => p.AddCrit(0.06f),
                kName = "MONSOON", kDesc = "Ranger damage +30%, Homing Arrows recharge 25% faster",
                k = (p, g) => { p.AddFormDamage(Affinity.Ranger, 0.3f); p.AddFormSpecialRate(Affinity.Ranger, 0.25f); },
                cName = "Tide Reader", cDesc = "Crit chance +6%, +20% damage to enemies under 30% HP", c = (p, g) => { p.AddCrit(0.06f); p.AddExecute(0.2f); },
                mName = "STORM SURGE", mDesc = "Ranger damage +40%, +2 arrows per shot",
                m = (p, g) => { p.AddFormDamage(Affinity.Ranger, 0.4f); p.AddArrows(2); }, },
            new BranchDef {   // 5 FORTUNE
                minorName = "Tip Jar", minorDesc = "Start each run with +15 credits", minor = (p, g) => g.AddCredits(15),
                aName = "Overdrive Battery", aDesc = "Start with Overdrive 40% charged", a = (p, g) => p.AddCharge(0.4f),
                bName = "Beach Bonus", bDesc = "Start each run with +60 credits", b = (p, g) => g.AddCredits(60),
                kName = "JACKPOT", kDesc = "All damage +10%, +100 starting credits",
                k = (p, g) => { p.AddDamage(0.1f); g.AddCredits(100); },
                cName = "Lucky Tide", cDesc = "+15% credits from kills", c = (p, g) => p.AddCreditMul(0.15f),
                mName = "HIGH ROLLER", mDesc = "+40% credits, Overdrive charges 25% faster, kills burst for 25 damage",
                m = (p, g) => { p.AddCreditMul(0.4f); p.AddChargeMul(0.25f); p.AddKillBoom(25f); }, },
        };

        static int FindId(string id) { for (int i = 0; i < G.Count; i++) if (G[i].Id == id) return i; return Root; }

        static int Add(string id, string name, string desc, Vector2 pos, WebKind kind, int branch, int cost, Action<Player, GameManager> fx)
            => G.AddNode(new WebNode { Id = id, Name = name, Desc = desc, Pos = pos, Kind = kind, Branch = branch, Cost = cost, Apply = fx });

        static void Build()
        {
            if (built) return;
            built = true;
            Root = Add("root", "SUMMER START", "Where every build begins.", Vector2.zero, WebKind.Root, -1, 0, null);
            var defs = Defs();
            const float ringR = 470f;
            int[] ringAtBranch = new int[6], ringBetween = new int[6], keystones = new int[6];

            for (int b = 0; b < 6; b++)
            {
                var d = defs[b];
                float ang = (-90f + b * 60f) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var perp = new Vector2(-dir.y, dir.x);

                // spine of 6 minors
                int prev = Root;
                var spine = new int[6];
                for (int i = 0; i < 6; i++)
                {
                    float r = 70f + i * 52f;
                    int cost = 1 + i / 2;
                    spine[i] = Add($"b{b}_s{i}", d.minorName, d.minorDesc, dir * r, WebKind.Minor, b, cost, d.minor);
                    G.AddEdge(prev, spine[i]);
                    prev = spine[i];
                }

                // two hexagon clusters: ring of 6 minors around a notable, hooked to the spine
                void Hex(string tag, Vector2 center, int hookTo, string nName, string nDesc, Action<Player, GameManager> nFx, int baseCost)
                {
                    int notable = Add($"b{b}_{tag}n", nName, nDesc, center, WebKind.Notable, b, baseCost + 3, nFx);
                    var ring = new int[6];
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad + ang;
                        ring[i] = Add($"b{b}_{tag}{i}", d.minorName, d.minorDesc, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 40f, WebKind.Minor, b, baseCost, d.minor);
                    }
                    for (int i = 0; i < 6; i++) G.AddEdge(ring[i], ring[(i + 1) % 6]);
                    // the notable is reached from the two ring nodes facing away from the spine
                    G.AddEdge(notable, ring[0]);
                    G.AddEdge(notable, ring[3]);
                    // hook: the ring node closest to the spine node
                    int best = ring[0]; float bd = float.MaxValue;
                    foreach (var rn in ring) { float dd = (G[rn].Pos - G[hookTo].Pos).sqrMagnitude; if (dd < bd) { bd = dd; best = rn; } }
                    G.AddEdge(hookTo, best);
                }
                Hex("a", dir * 190f + perp * 92f, spine[2], d.aName, d.aDesc, d.a, 2);
                Hex("b", dir * 300f - perp * 92f, spine[4], d.bName, d.bDesc, d.b, 3);

                keystones[b] = Add($"b{b}_key", d.kName, d.kDesc, dir * 395f, WebKind.Keystone, b, 12, d.k);
                G.AddEdge(spine[5], keystones[b]);

                ringAtBranch[b] = Add($"ring{b}", "Sun Charm", "All damage +2%", dir * ringR, WebKind.Ring, -1, 3, (p, g) => p.AddDamage(0.02f));
                G.AddEdge(keystones[b], ringAtBranch[b]);
                float a2 = ang + 30f * Mathf.Deg2Rad;
                ringBetween[b] = Add($"ringx{b}", "Sea Breeze", "Max HP +10 and move speed +2%", new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * ringR,
                    WebKind.Ring, -1, 3, (p, g) => { p.AddMaxHp(10f); p.AddMove(0.02f); });

                // ---- OUTER LAYER (past the ring): a third hexagon cluster and a MASTERY keystone ----
                Hex("c", dir * 585f, ringAtBranch[b], d.cName, d.cDesc, d.c, 4);
                int mastery = Add($"b{b}_mastery", d.mName, d.mDesc, dir * 700f, WebKind.Keystone, b, 18, d.m);
                G.AddEdge(FindId($"b{b}_cn"), mastery);
                // tide pool between branches, hanging off the outer ring
                int pool = Add($"pool{b}", "Tide Pool", "Regenerate 0.5 HP/s and take 3% less damage",
                    new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * (ringR + 85f), WebKind.Notable, -1, 4, (p, g) => { p.AddRegen(0.5f); p.AddArmor(0.03f); });
                G.AddEdge(ringBetween[b], pool);
            }
            // outer ring: branch tip -> between node -> next branch tip
            for (int b = 0; b < 6; b++)
            {
                G.AddEdge(ringAtBranch[b], ringBetween[b]);
                G.AddEdge(ringBetween[b], ringAtBranch[(b + 1) % 6]);
            }
            Load();
        }

        // ---------------------------------------------------------------- save / load
        static void Load()
        {
            Owned.Clear();
            Owned.Add(Root);
            // one-time: refund shards spent on the old linear tree
            if (PlayerPrefs.GetInt(MigratedKey, 0) == 0)
            {
                SkillTree.Respec();
                PlayerPrefs.SetInt(MigratedKey, 1);
                PlayerPrefs.Save();
            }
            string s = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(s)) return;
            var ids = new HashSet<string>(s.Split(','));
            for (int i = 0; i < G.Count; i++) if (ids.Contains(G[i].Id)) Owned.Add(i);
        }

        static void Save()
        {
            var ids = new List<string>();
            foreach (var i in Owned) if (i != Root) ids.Add(G[i].Id);
            PlayerPrefs.SetString(SaveKey, string.Join(",", ids));
            PlayerPrefs.Save();
        }

        public static void Ensure() => Build();

        // ---------------------------------------------------------------- rules
        public static bool IsOwned(int i) { Build(); return Owned.Contains(i); }

        /// <summary>Adjacent to something you own = reachable now.</summary>
        public static bool IsReachable(int i)
        {
            Build();
            if (Owned.Contains(i)) return false;
            foreach (int nb in G.Neighbors(i)) if (Owned.Contains(nb)) return true;
            return false;
        }

        public static bool CanBuy(int i) => IsReachable(i) && SkillTree.Shards >= G[i].Cost;

        public static bool Buy(int i)
        {
            if (!CanBuy(i)) return false;
            SkillTree.Spend(G[i].Cost);
            Owned.Add(i);
            Save();
            return true;
        }

        /// <summary>BFS: cheapest chain (fewest skills) from what you own to node i.</summary>
        public static List<int> PathTo(int i) { Build(); return G.ShortestPath(Owned, i); }

        public static int PathCost(List<int> path)
        {
            if (path == null) return 0;
            int c = 0; foreach (var n in path) c += G[n].Cost;
            return c;
        }

        /// <summary>Buy every skill on the BFS path in order (only if you can afford all of it).</summary>
        public static bool BuyPath(int i)
        {
            var path = PathTo(i);
            if (path == null || path.Count == 0 || SkillTree.Shards < PathCost(path)) return false;
            foreach (var n in path) { SkillTree.Spend(G[n].Cost); Owned.Add(n); }
            Save();
            return true;
        }

        public static int Spent()
        {
            Build();
            int c = 0; foreach (var i in Owned) c += G[i].Cost;
            return c;
        }

        public static void Respec()
        {
            Build();
            SkillTree.AddShards(Spent());
            Owned.Clear(); Owned.Add(Root);
            Save();
        }

        public static void ApplyAll(Player p, GameManager g)
        {
            Build();
            foreach (var i in Owned) G[i].Apply?.Invoke(p, g);
        }
    }
}
