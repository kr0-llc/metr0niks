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
    // GDD-D224 (kr0 2026-11-30, "keep only powerful game changing ones"): two vows are kept, Still Water and Glass (KeptMask), and a Chapel
    // offers both. The eight cut ones (Gardener, Tithe, Bell, Swarm, Hunted, Overdrive, Iron, Quick Feet) keep their ids and bits so saves and
    // codes never move, but are never offered, never applied, and a held one is dropped when a save loads (Campaign's constructor masks
    // CampaignSave.Vows to KeptMask).
    public static class Vows
    {
        // ---- the numbers, each a named const (kr0 retunes here; the GDD-D144 row is the plain-words record)
        public const float StillWaterHeatDrain = 25f, StillWaterHeatLockout = 2.5f;
        public const float GlassMechArmor = 0.75f, GlassAtbFill = 4.5f;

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

        public static int AllMask => (1 << All.Length) - 1;   // every id a save may name (CampaignSave.Validate); cut ones included
        /// <summary>GDD-D224: the vows still in the game, the only ones offered or applied.</summary>
        public const int KeptMask = (1 << 1) | (1 << 3);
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
                    }
                }
            });
        }

        /// <summary>The vows a Chapel offers: n different kept ones (GDD-D224) not held, drawn from the op's seed, the campaign's run count and the route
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
