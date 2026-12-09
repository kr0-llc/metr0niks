using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The sim's names; the ids are what the saved hand holds (Loadout.Hand), so never renumber.
    public enum Power : byte { None, Blackout, Retired2 /* the Structural mark, removed (GDD-D74): never cast, the id is kept so saved hands do not renumber */, Trace /* on the R key, not in the hand; was Ping before GDD-D100, same id 3 */, Decoy, Supply }

    // A pilot's own Netsight meter (Mech.Bw), 0 to 100 (GDD-D79): fills on that pilot's credited kills, Perfects and chunk breaks,
    // and only that pilot spends it, at the cost of the ability's level in their loadout. Hashed per mech.
    public sealed class Bandwidth
    {
        public float Value;
        public float Offered;     // every point a source offered this raid, before the cap (a measure for tuning; no rule reads it, not hashed)
        public float Gain = 1f;   // the Uplink antenna's x1.5 (NetsightRules.UplinkGain), set from the loadout; applied before the cap, no rounding
        public float Add(float n) { n = Math.Max(0, n) * Gain; Offered += n; float got = Math.Min(HlTune.BandwidthMax - Value, n); Value += got; return got; }
        // Refuses a negative or NaN cost and a NaN meter (Sandbox 8a fix pass, EX-2: a negative cost would add past the cap, a NaN meter would cast free).
        public bool Spend(float cost) { if (!(cost >= 0f) || float.IsNaN(Value) || Value + 1e-4f < cost) return false; Value -= cost; return true; }
        // The cost of casting `p` at level `mk`: the one Core function (NetsightRules.Cost) over the base cost, with the Uplink antenna's discount when `uplink`. 0 for a power that costs nothing.
        // The base is the raid's tune (Sandbox 8a: HlMoveTune.BlackoutCost, PingCost, DecoyCost, SupplyCost; the defaults are HlTune's constants), rounded to a whole
        // number because the Core rule is integer. The three-argument form reads the default tune: views and tests that have no raid.
        public static float Cost(Power p, int mk, bool uplink = false) => Cost(p, mk, uplink, HlMoveTune.Default);
        public static float Cost(Power p, int mk, bool uplink, HlMoveTune tune)
        {
            var t = tune ?? HlMoveTune.Default;
            switch (p)
            {
                case Power.Blackout: return NetsightRules.Cost(Whole(t.BlackoutCost), mk, uplink);
                case Power.Trace: return NetsightRules.Cost(Whole(t.PingCost), mk, uplink);
                case Power.Decoy: return NetsightRules.Cost(Whole(t.DecoyCost), mk, uplink);
                case Power.Supply: return NetsightRules.Cost(Whole(t.SupplyCost), mk, uplink);
                default: return 0f;
            }
        }
        // A tuned base cost to the whole number the Core rule takes (40.4 is 40, 40.6 is 41; the defaults are whole, so they pass unchanged).
        static int Whole(float v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);
    }

    // A Blackout circle (GDD-D76): every living enemy inside shuts off. Id is unique per raid; Hit holds the ids of the enemies this circle
    // has already shut off (a boss once per circle, a rebooted enemy is not shut off again by the same circle).
    public struct Blackout { public int Id; public float X, Z, T; public List<int> Hit; }
    // A Decoy hologram: enemies in range walk toward it until T runs out.
    public struct Decoy { public float X, Y, Z, T; public int By; }
}
