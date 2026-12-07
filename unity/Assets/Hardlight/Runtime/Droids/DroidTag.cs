using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Droids
{
    /// <summary>GDD-D278: the words and colours of a field repair droid's tag, pure so the EditMode tests read them. The tag is the pod's
    /// (PodWatch.Landed: FIELD REPAIR +40% or OVERCLOCK 15 S, in the pod colour, GDD-D270) over a state line (BROKEN, FIXING, READY,
    /// ARMOUR FULL, WORKING) and, for the local pilot's pick only, the key prompt (HOLD E · FIX DROID, E · USE DROID). Reads sim state only.</summary>
    public static class DroidTag
    {
        public const string Broken = "BROKEN", Fixing = "FIXING", Ready = "READY", ArmourFull = "ARMOUR FULL", Working = "WORKING", Kept = "KEPT";
        public const string FixPrompt = "HOLD E · FIX DROID", UsePrompt = "E · USE DROID";
        /// <summary>GDD-D278 (4), as GDD-D270's pod line: the toast when a repair droid refuses a pilot at full armour (DroidRefused).</summary>
        public const string WaitLine = "Armour is full: the repair droid waits for you.";
        /// <summary>The tag shows within ShowWithin metres of the pilot's mech (the camera with no mech; it reads from 60 m), its state line within StateWithin (20 m), fully.</summary>
        public const float ShowWithin = 60f, StateWithin = 20f, FadeFrom = 52f;

        /// <summary>The kind line: the pod's own words and the rules' numbers.</summary>
        public static string Kind(PodType t, RulesProfile rules) => PodWatch.Landed(t, rules != null ? rules.PodHeal : 0.4f, rules != null ? rules.OverclockTime : 15f);

        /// <summary>The pod colour: green Field repair, orange Overclock (GDD-D270).</summary>
        public static Color Colour(PodType t) => HlPodFx.Tint(t);

        /// <summary>The state line for the local pilot (me may be null). Null for a spent droid (no tag).</summary>
        public static string State(Raid r, Droid d, Mech me)
        {
            if (r == null || d == null) return null;
            switch (d.State)
            {
                case DroidState.Broken:
                    if (d.HoldBy >= 0) return Fixing;
                    return d.HoldTicks > 0 ? Broken + " · " + Mathf.RoundToInt(d.Hold * 100f) + "% " + Kept : Broken;
                case DroidState.Working:
                    return me != null && !me.Dead && !r.DroidRising(d) && r.DroidWaits(d, me) ? ArmourFull : Ready;
                case DroidState.Bound: return Working;
                default: return null;
            }
        }

        /// <summary>The key prompt, only on the droid the local pilot's E would work on now (Raid.HoldPick, the sim's own pick); else null.</summary>
        public static string Prompt(Raid r, Droid d, Mech me)
        {
            if (r == null || d == null || me == null || me.Dead || r.State != RaidState.Playing) return null;
            if (r.HoldPick(me.Idx, out int idx) != Raid.HoldDroid || idx != d.Index) return null;
            return d.State == DroidState.Broken ? FixPrompt : d.State == DroidState.Working ? UsePrompt : null;
        }

        /// <summary>The prompt with the pilot's own Use key (E by default): "HOLD F · FIX DROID", "F · USE DROID".</summary>
        public static string Keyed(string prompt, string useKey)
        {
            if (prompt == null || string.IsNullOrEmpty(useKey) || useKey == "E") return prompt;
            return prompt == FixPrompt ? "HOLD " + useKey + " · FIX DROID" : prompt == UsePrompt ? useKey + " · USE DROID" : prompt;
        }

        /// <summary>The relay's notched hold ring (RelayFeel.NotchCount steps) shows on a broken droid while it is the local pilot's pick or
        /// anyone holds it; its fill is the kept fix progress (Droid.Hold).</summary>
        public static bool RingShown(Droid d, bool prompted) => d != null && d.State == DroidState.Broken && (prompted || d.HoldBy >= 0);

        /// <summary>The tag's alpha at a distance from the pilot: full to FadeFrom, gone at ShowWithin.</summary>
        public static float Fade(float metres) => 1f - Mathf.InverseLerp(FadeFrom, ShowWithin, metres);

        /// <summary>The state line shows within StateWithin metres (closer reads the state, farther only the kind).</summary>
        public static bool ShowsState(float metres) => metres <= StateWithin;
    }
}
