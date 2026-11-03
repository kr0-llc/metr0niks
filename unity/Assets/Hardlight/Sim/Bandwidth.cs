using System;
using System.Collections.Generic;

namespace Hardlight.Sim
{
    // The sim's names; the ids are what the saved hand holds (Loadout.Hand), so never renumber.
    public enum Power : byte { None, Blackout, Retired2 /* the Structural mark, removed (GDD-D74): never cast, the id is kept so saved hands do not renumber */, Ping /* on the R key, not in the hand */, Decoy, Supply }

    // One per-raid Netsight meter, 0 to 100, shared by every mech: fills on credited kills, Perfects and chunk breaks,
    // and any mech can spend it on a power (M3 plan). Hashed by the raid.
    public sealed class Bandwidth
    {
        public float Value;
        public float Offered;     // every point a source offered this raid, before the cap (a measure for tuning; no rule reads it, not hashed)
        public float Add(float n) { n = Math.Max(0, n); Offered += n; float got = Math.Min(HlTune.BandwidthMax - Value, n); Value += got; return got; }
        public bool Spend(float cost) { if (Value + 1e-4f < cost) return false; Value -= cost; return true; }
        public static float Cost(Power p)
        {
            switch (p)
            {
                case Power.Blackout: return HlTune.BlackoutCost;
                                case Power.Ping: return HlTune.PingCost;
                case Power.Decoy: return HlTune.DecoyCost;
                case Power.Supply: return HlTune.SupplyCost;
                default: return 0f;
            }
        }
    }

    // A Blackout circle (GDD-D76): every living enemy inside shuts off. Id is unique per raid; Hit holds the ids of the enemies this circle
    // has already shut off (a boss once per circle, a rebooted enemy is not shut off again by the same circle).
    public struct Blackout { public int Id; public float X, Z, T; public List<int> Hit; }
    // A Decoy hologram: enemies in range walk toward it until T runs out.
    public struct Decoy { public float X, Y, Z, T; public int By; }
}
