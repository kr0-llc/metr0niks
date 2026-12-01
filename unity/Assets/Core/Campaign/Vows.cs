using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    public enum VowKind { Buff, Price, Mix }

    // GDD-D233 (4): one stat row on a vow card: an icon key from Vows.Icons and the plain-words effect under the lore line.
    public sealed class VowStat
    {
        public string Icon, Text;
        public VowStat(string icon, string text) { Icon = icon; Text = text; }
    }

    public sealed class VowDef
    {
        public int Id; public string Name, Text; public VowKind Kind;
        /// <summary>GDD-D233 (4): the card's in-world line, no numbers (content/text/_proposed/2026-11-23-chapel-vows.yaml); null on a cut vow.</summary>
        public string Lore;
        /// <summary>GDD-D233 (4): the card's stat rows, icon then text; Text says the same numbers in one line. Empty on a cut vow.</summary>
        public VowStat[] Stats = new VowStat[0];
        public int Bit => 1 << Id;
    }

    // GDD-D144, TDD-D49 (Proposed): Chapel vows (the Safehouse's before GDD-D153). A vow is a change to numbers RulesProfile already has, kept for the whole campaign
    // (a bit mask in CampaignSave.Vows). Apply returns the profile the campaign's own sums and the solo raid read; the raid code does
    // not change. Engine-free. Names and texts are working names (lore-writer, narrative-consistency).
    // GDD-D233 (kr0 2026-11-30, amends GDD-D224 (5)): five vows are kept, Still Water, Glass, Swarm, Overdrive and Quick Feet (KeptMask), and
    // a Chapel offers 3 of them. The five cut ones (Gardener, Tithe, Bell, Hunted, Iron) keep their ids and bits so saves and codes never
    // move, but are never offered, never applied, and a held one is dropped when a save loads (Campaign's constructor masks
    // CampaignSave.Vows to KeptMask).
    public static class Vows
    {
        // ---- the numbers, each a named const (kr0 retunes here; the GDD-D144 row is the plain-words record)
        public const float StillWaterHeatDrain = 25f, StillWaterHeatLockout = 2.5f;
        public const float GlassMechArmor = 0.75f, GlassAtbFill = 4.5f;
        public const int SwarmMul = 2;   // GDD-D244: twice the drones and tick drones (RulesProfile.SwarmMul), each at RulesProfile.SwarmHp (half)
        public const float OverdriveTime = 22f, OverdriveEndLockMul = 2f;
        public const float QuickFeetDashCooldown = 1.0f, QuickFeetMechArmor = 0.9f;

        /// <summary>GDD-D233 (4): the stat-row icon keys a vow card draws (a fixed vocabulary; the view has one glyph per key).</summary>
        public static readonly string[] Icons = { "armour", "heat", "dash", "charge", "drones", "scrap", "overclock" };

        public static readonly VowDef[] All =
        {
            new VowDef { Id = 0, Name = "Gardener", Kind = VowKind.Buff, Text = "A Field repair pod heals 55% of max armour (was 40%)." },
            new VowDef { Id = 1, Name = "Still Water", Kind = VowKind.Buff, Text = "Heat drains 25 a second (was 20); an overheat locks for 2.5 s (was 3).",
                Lore = "Sit by the candles until your breathing slows. Your reactor learns it too.",
                Stats = new[] { new VowStat("heat", "Heat drains 25 a second (was 20)"), new VowStat("heat", "Overheat locks for 2.5 s (was 3)") } },
            new VowDef { Id = 2, Name = "Tithe", Kind = VowKind.Price, Text = "+100 scrap now. The Night Bazaar's repairs cost double (1 scrap per armour, was 1 per 2)." },
            new VowDef { Id = 3, Name = "Glass", Kind = VowKind.Mix, Text = "Max armour x0.75. The heavy charges in 4.5 s (was 6).",
                Lore = "Press your palm to the chapel glass. It rings at the lightest touch, and so will you.",
                Stats = new[] { new VowStat("armour", "Max armour ×0.75"), new VowStat("charge", "The heavy charges in 4.5 s (was 6)") } },
            new VowDef { Id = 4, Name = "Bell", Kind = VowKind.Mix, Text = "Perfect window +-0.120 s (was 0.086); Good window +-0.22 s (was 0.31)." },
            // GDD-D244 (kr0 2026-12-01): the card's line and stat lines are the decision's words; Text states the cost as the doubled fire (build default)
            new VowDef { Id = 5, Name = "Swarm", Kind = VowKind.Mix, Text = "Twice the drones and tick drones, each at half armour: twice the guns firing on you.",
                Lore = "The State will send swarms of bots.",
                Stats = new[] { new VowStat("drones", "Twice the drones and tick drones"), new VowStat("armour", "Each at half armour") } },
            new VowDef { Id = 6, Name = "Hunted", Kind = VowKind.Mix, Text = "The trickles keep up to 4 (approach) and 6 (charge) alive, was 2 and 4. Trickle kills pay full scrap (was half)." },
            new VowDef { Id = 7, Name = "Overdrive", Kind = VowKind.Mix, Text = "An Overclock lasts 22 s (was 15) and its overheat at the end locks you twice as long (6 s).",
                Lore = "Burn the candle to the wick. It gives the brightest light it will ever give.",
                Stats = new[] { new VowStat("overclock", "Overclock lasts 22 s (was 15)"), new VowStat("heat", "Overheat at its end locks 6 s (was 3)") } },
            new VowDef { Id = 8, Name = "Iron", Kind = VowKind.Mix, Text = "Enemy damage grows +12% a level (was +8%). A Perfect kill pays x2.6 (was x2)." },
            new VowDef { Id = 9, Name = "Quick Feet", Kind = VowKind.Mix, Text = "Dash cooldown 1.0 s (was 1.3). Max armour x0.9.",
                Lore = "Hang an armour plate on the chapel wall and leave it there. Lighter feet find the way out.",
                Stats = new[] { new VowStat("dash", "Dash cooldown 1.0 s (was 1.3)"), new VowStat("armour", "Max armour ×0.9") } },
        };

        public static int AllMask => (1 << All.Length) - 1;   // every id a save may name (CampaignSave.Validate); cut ones included
        /// <summary>GDD-D233 (amends GDD-D224): the vows still in the game, the only ones offered or applied: Still Water, Glass, Swarm,
        /// Overdrive, Quick Feet.</summary>
        public const int KeptMask = (1 << 1) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 9);
        public static bool Kept(int id) => id >= 0 && id < 31 && (KeptMask >> id & 1) != 0;
        public static bool Holds(int mask, int id) => id >= 0 && id < All.Length && (mask >> id & 1) != 0;
        public static VowDef Get(int id) => id >= 0 && id < All.Length ? All[id] : null;

        /// <summary>The profile with every held kept vow applied in id order. Mask 0 (or no kept bit) returns r itself.</summary>
        public static RulesProfile Apply(RulesProfile r, int mask)
        {
            mask &= KeptMask;
            if (mask == 0) return r;
            return r.With(p =>
            {
                for (int id = 0; id < All.Length; id++)
                {
                    if (!Holds(mask, id)) continue;
                    switch (id)
                    {
                        case 1: p.HeatDrain = StillWaterHeatDrain; p.HeatLockout = StillWaterHeatLockout; break;
                        case 3: p.MechArmor *= GlassMechArmor; p.AtbFill = GlassAtbFill; break;
                        case 5: p.SwarmMul = SwarmMul; break;   // GDD-D244: the raid doubles the drones and ticks (WaveTable, RaidDirector, Raid.dropIn)
                        case 7: p.OverclockTime = OverdriveTime; p.OverclockEndLockMul = OverdriveEndLockMul; break;
                        case 9: p.DashCooldown = QuickFeetDashCooldown; p.MechArmor *= QuickFeetMechArmor; break;
                    }
                }
            });
        }

        /// <summary>The vows a Chapel offers: n different kept ones (GDD-D233: 3 of the 5) not held, drawn from the op's seed, the campaign's run count and the route
        /// step (the same each time this run meets the stop; a new run of the op draws again, GDD-D153 (6)). Fewer than n when fewer are left;
        /// empty when all are held.</summary>
        public static VowDef[] Offer(int opSeed, int run, int step, int held, int n = 3)
        {
            var pool = new List<VowDef>();
            foreach (var v in All) if (Kept(v.Id) && !Holds(held, v.Id)) pool.Add(v);
            var rng = new SplitMix(unchecked(opSeed * 977 + run * 7907 + step * 31 + 5));
            int take = Math.Min(n, pool.Count);
            var res = new VowDef[take];
            for (int i = 0; i < take; i++)
            {
                int k = rng.Range(i, pool.Count);
                var t = pool[i]; pool[i] = pool[k]; pool[k] = t;
                res[i] = pool[i];
            }
            return res;
        }
    }
}
