using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    public enum VowKind { Buff, Price, Mix }

    public sealed class VowDef
    {
        public int Id; public string Name, Text; public VowKind Kind;
        public int Bit => 1 << Id;
    }

    // GDD-D144, TDD-D49 (Proposed): Chapel vows (the Safehouse's before GDD-D153). A vow is a change to numbers RulesProfile already has, kept for the whole campaign
    // (a bit mask in CampaignSave.Vows). Apply returns the profile the campaign's own sums and the solo raid read; the raid code does
    // not change. Engine-free. Names and texts are working names (lore-writer, narrative-consistency).
    public static class Vows
    {
        // ---- the numbers, each a named const (kr0 retunes here; the GDD-D144 row is the plain-words record)
        public const float GardenerPodHeal = 0.55f;
        public const float StillWaterHeatDrain = 25f, StillWaterHeatLockout = 2.5f;
        public const int TitheRepairPerScrap = 2, TitheBank = 100;
        public const float GlassMechArmor = 0.75f, GlassAtbFill = 4.5f;
        public const float BellRingPerfect = 0.120f, BellRingGood = 0.22f;
        public const int SwarmExtraDrones = 2, SwarmDroneCap = 8;
        public const float SwarmNormalKillScrap = 0.7f;
        public const int HuntedApproachCap = 4, HuntedTrickleCap = 6;
        public const float HuntedTrickleScrap = 1.0f;
        public const float OverdriveTime = 22f, OverdriveEndLockMul = 2f;
        public const float IronLvDmg = 0.12f, IronPerfectKillScrap = 2.6f;
        public const float QuickFeetDashCooldown = 1.0f, QuickFeetMechArmor = 0.9f;

        public static readonly VowDef[] All =
        {
            new VowDef { Id = 0, Name = "Gardener", Kind = VowKind.Buff, Text = "A Field repair pod heals 55% of max armour (was 40%)." },
            new VowDef { Id = 1, Name = "Still Water", Kind = VowKind.Buff, Text = "Heat drains 25 a second (was 20); an overheat locks for 2.5 s (was 3)." },
            new VowDef { Id = 2, Name = "Tithe", Kind = VowKind.Price, Text = "+100 scrap now. The Night Bazaar's repairs cost double (1 scrap per armour, was 1 per 2)." },
            new VowDef { Id = 3, Name = "Glass", Kind = VowKind.Mix, Text = "Max armour x0.75. The heavy charges in 4.5 s (was 6)." },
            new VowDef { Id = 4, Name = "Bell", Kind = VowKind.Mix, Text = "Perfect window +-0.120 s (was 0.086); Good window +-0.22 s (was 0.31)." },
            new VowDef { Id = 5, Name = "Swarm", Kind = VowKind.Mix, Text = "Waves hold 2 more drones (cap 8, was 6). Normal kills pay 0.7 scrap (was 0.5)." },
            new VowDef { Id = 6, Name = "Hunted", Kind = VowKind.Mix, Text = "The trickles keep up to 4 (approach) and 6 (charge) alive, was 2 and 4. Trickle kills pay full scrap (was half)." },
            new VowDef { Id = 7, Name = "Overdrive", Kind = VowKind.Mix, Text = "An Overclock lasts 22 s (was 15) and its overheat at the end locks you twice as long (6 s)." },
            new VowDef { Id = 8, Name = "Iron", Kind = VowKind.Mix, Text = "Enemy damage grows +12% a level (was +8%). A Perfect kill pays x2.6 (was x2)." },
            new VowDef { Id = 9, Name = "Quick Feet", Kind = VowKind.Mix, Text = "Dash cooldown 1.0 s (was 1.3). Max armour x0.9." },
        };

        public static int AllMask => (1 << All.Length) - 1;
        public static bool Holds(int mask, int id) => id >= 0 && id < All.Length && (mask >> id & 1) != 0;
        public static VowDef Get(int id) => id >= 0 && id < All.Length ? All[id] : null;

        /// <summary>Scrap a vow banks at the pick (Tithe's 100), else 0.</summary>
        public static int BankNow(int id) => id == 2 ? TitheBank : 0;

        /// <summary>The profile with every held vow applied in id order. Mask 0 (or no known bit) returns r itself.</summary>
        public static RulesProfile Apply(RulesProfile r, int mask)
        {
            mask &= AllMask;
            if (mask == 0) return r;
            return r.With(p =>
            {
                for (int id = 0; id < All.Length; id++)
                {
                    if (!Holds(mask, id)) continue;
                    switch (id)
                    {
                        case 0: p.PodHeal = GardenerPodHeal; break;
                        case 1: p.HeatDrain = StillWaterHeatDrain; p.HeatLockout = StillWaterHeatLockout; break;
                        case 2: p.RepairPerScrap = TitheRepairPerScrap; break;   // the flag Campaign.StallArmourPerScrap reads (the Chapel itself is free)
                        case 3: p.MechArmor *= GlassMechArmor; p.AtbFill = GlassAtbFill; break;
                        case 4: p.RingPerfect = BellRingPerfect; p.RingGood = BellRingGood; break;
                        case 5:
                            foreach (var w in p.Waves) w[0] += SwarmExtraDrones;
                            p.DroneCap = SwarmDroneCap; p.NormalKillScrap = SwarmNormalKillScrap; break;
                        case 6: p.ApproachCap = HuntedApproachCap; p.TrickleCap = HuntedTrickleCap; p.TrickleScrap = HuntedTrickleScrap; break;
                        case 7: p.OverclockTime = OverdriveTime; p.OverclockEndLockMul = OverdriveEndLockMul; break;
                        case 8: p.LvDmg = IronLvDmg; p.PerfectKillScrap = IronPerfectKillScrap; break;
                        case 9: p.DashCooldown = QuickFeetDashCooldown; p.MechArmor *= QuickFeetMechArmor; break;
                    }
                }
            });
        }

        /// <summary>The vows a Chapel offers: n different ones not held, drawn from the op's seed, the campaign's run count and the route
        /// step (the same each time this run meets the stop; a new run of the op draws again, GDD-D153 (6)). Fewer than n when fewer are left;
        /// empty when all are held.</summary>
        public static VowDef[] Offer(int opSeed, int run, int step, int held, int n = 3)
        {
            var pool = new List<VowDef>();
            foreach (var v in All) if (!Holds(held, v.Id)) pool.Add(v);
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
