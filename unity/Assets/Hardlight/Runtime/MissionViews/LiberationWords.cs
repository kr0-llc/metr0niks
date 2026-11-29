using System;
using Hardlight.Sim;

namespace Hardlight.Runtime.Mission
{
    /// <summary>GDD-D208 (S1): the Liberation's plain objective line, read from the Raid (views only). S4's objective strip replaces it; until
    /// then LiberationZoneView shows it at the top centre. Engine-free, so its EditMode test runs on the sim tier.</summary>
    public static class LiberationWords
    {
        public const string Enter = "LIBERATION · ENTER THE ZONE", Incoming = "INCOMING", Hold = "HOLD THE BLOCK", Clear = "CLEAR THE WAVE",
            State = "STATE IN THE ZONE", GetIn = "GET IN THE ZONE", Held = "HELD", Liberated = "LIBERATED";

        /// <summary>What the line asks now (no numbers).</summary>
        public static string Ask(Raid r)
        {
            if (r == null || r.Spec.Kind != RaidKind.Liberation) return "";
            if (r.Liberated) return Liberated;
            if (!r.LibStarted) return Enter;
            if (r.LibNext > 0) return "WAVE " + r.LibNext + " " + Incoming;
            if (r.Breather > 0) return "WAVE " + r.LibWavesEnded + " " + Held;
            if (r.LibHeld) return State;
            if (r.LibInside == 0) return GetIn;
            if (r.LibFill >= r.LibCap - 1e-5f && !r.LibWaveCleared) return Clear;
            return Hold;
        }

        /// <summary>The whole line: the ask, then the segments and the fill ("HOLD THE BLOCK · 2/5 · 43%"), the bounty once LIBERATED.</summary>
        public static string Line(Raid r)
        {
            string ask = Ask(r);
            if (ask.Length == 0) return "";
            if (r.Liberated) return ask + " · +" + r.LibBounty + " SCRAP";
            return ask + " · " + r.LibSegments + "/" + LibTune.Segments + " · " + (int)Math.Floor(r.LibFill * 100f + 1e-3f) + "%";
        }
    }
}
