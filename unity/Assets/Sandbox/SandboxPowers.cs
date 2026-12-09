using System;
using System.Collections.Generic;
using System.Globalization;
using Hardlight.Lab;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Metr0niks.Sandbox
{
    // Tune > Powers (plan 2026-12-09-sandbox-redesign, slice 9, goal G6): the 17 Netsight power numbers (LabKnobs group "Powers", seam 8a; slider ranges from
    // HlMoveTune.PowerRange through LabKnobs), cast buttons, the Bandwidth meter and each power's level on the Sandbox mech.
    // Casts go through the game's own path: Blackout, Decoy and Supply through Raid.DevCast (castPower: the caster's level, the Uplink discount, the raid's tuned
    // cost, Bandwidth.Spend), at the aim point clamped to the vision range as castSlot does. Trace has no dev cast (castPower spends but does nothing for it):
    // the Sandbox presses R for one tick on the input it already holds (SandboxApp asks TraceHeld), so castPing runs with its cooldown and its spend.
    // BwStart is read when the raid is built: its row says "next drop" and changes nothing until a restart. Every other knob is LIVE (SandboxApp pushes on Rev).
    // The Fill and Empty buttons write the meter as the console's `bandwidth N` does (dev only; no rule is changed).
    public sealed class SandboxPowers
    {
        public const string Group = "Powers";
        public const string NextDrop = "NEXT DROP";

        // ---- pure (the tests call these)

        /// The power knobs in slider order (17).
        public static List<Knob> Knobs()
        {
            var l = new List<Knob>();
            foreach (var k in LabKnobs.All) if (k.Group == Group) l.Add(k);
            return l;
        }

        /// A Restart knob (BwStart) is labelled "next drop": the raid reads it once, at the drop.
        public static string Label(Knob k) => k.Live ? k.Key : k.Key + " (next drop)";
        public static string Tag(Knob k) => k.Live ? "LIVE" : NextDrop;

        /// The power a knob belongs to, for the sub-headings: Blackout, Trace (R) (the Ping* and Trace* fields), Decoy, Supply, or Bandwidth (the meter's own pacing).
        public static string SectionOf(string key)
        {
            if (key.StartsWith("Blackout", StringComparison.Ordinal)) return "Blackout";
            if (key.StartsWith("Ping", StringComparison.Ordinal) || key.StartsWith("Trace", StringComparison.Ordinal)) return "Trace (R)";
            if (key.StartsWith("Decoy", StringComparison.Ordinal)) return "Decoy";
            if (key.StartsWith("Supply", StringComparison.Ordinal)) return "Supply";
            return "Bandwidth";
        }

        public static readonly string[] Sections = { "Blackout", "Trace (R)", "Decoy", "Supply", "Bandwidth" };

        /// The four powers a pilot can cast (Trace on R, the rest from the hand).
        public static Power[] Casts => new[] { Power.Blackout, Power.Trace, Power.Decoy, Power.Supply };

        public static Power? PowerOf(string section)
        {
            switch (section)
            {
                case "Blackout": return Power.Blackout;
                case "Trace (R)": return Power.Trace;
                case "Decoy": return Power.Decoy;
                case "Supply": return Power.Supply;
                default: return null;
            }
        }

        static string N(float v) => v.ToString("0", CultureInfo.InvariantCulture);

        /// The cost by level under a tune, and with the Uplink antenna: "Mk I 40 · II 36 · III 32 · Uplink 32 / 29 / 26".
        public static string CostLine(Power p, HlMoveTune tune) =>
            "Mk I " + N(Bandwidth.Cost(p, 1, false, tune)) + " · II " + N(Bandwidth.Cost(p, 2, false, tune)) + " · III " + N(Bandwidth.Cost(p, 3, false, tune))
            + " · Uplink " + N(Bandwidth.Cost(p, 1, true, tune)) + " / " + N(Bandwidth.Cost(p, 2, true, tune)) + " / " + N(Bandwidth.Cost(p, 3, true, tune));

        /// What this mech pays for p now: its level, its Uplink, the raid's tune.
        public static float CostFor(Raid raid, Mech m, Power p) => Bandwidth.Cost(p, m.Loadout.NetMkOf((int)p), m.Stats.Uplink, raid.Move);

        /// Casts Blackout, Decoy or Supply at the mech's aim (clamped to the vision range, as castSlot does) through Raid.DevCast, which spends Bandwidth the
        /// game's way. Returns what happened. Trace is not cast here (see RequestTrace).
        public static string Cast(Raid raid, Mech m, Power p)
        {
            if (p == Power.Trace) return "Trace rides the R key: use its own button";
            if (raid.State != RaidState.Playing || m.Dead) return p + ": the raid is not running";
            float before = m.Bw.Value, cost = CostFor(raid, m, p);
            float x = m.AimX, y = m.AimY, z = m.AimZ, dx = x - m.X, dz = z - m.Z, d2 = dx * dx + dz * dz;
            if (d2 > HlTune.VisionFar * HlTune.VisionFar) { float k = HlTune.VisionFar / (float)Math.Sqrt(d2); x = m.X + dx * k; z = m.Z + dz * k; y = raid.FloorAt(x, z, 1, 40); }
            raid.DevCast(m, p, x, y, z);
            float spent = before - m.Bw.Value;
            if (spent > 0f) return p + " cast at the aim: spent " + N(spent) + " Bandwidth (" + N(before) + " -> " + N(m.Bw.Value) + ")";
            if (p == Power.Supply && before + 1e-4f >= cost) return "Supply: no clear node near the aim, nothing spent";
            return p + " refused: it costs " + N(cost) + ", the meter holds " + N(before);
        }

        /// Sets the mech's meter (0 to 100), as the console's `bandwidth N`.
        public static void SetBandwidth(Mech m, float v) => m.Bw.Value = Math.Max(0f, Math.Min(HlTune.BandwidthMax, v));

        /// The power's level on the mech (Mk 1 to 3): a loadout copy through Raid.DevSetLoadout, so the cost changes the way a garage upgrade would.
        public static void SetLevel(Raid raid, Mech m, Power p, int mk)
        {
            var l = SandboxGarage.Copy(m.Loadout);
            l.NetMk[(int)p] = (byte)Math.Max(1, Math.Min(3, mk));
            SandboxGarage.Fit(raid, m, l, true);
        }

        // ---- Trace through the R key (SandboxApp holds the mech's input while the panel is open; the R press rides it for one tick)

        Raid traceRaid; int traceTick; float traceBefore, tracePingCd; bool tracePending;
        public bool TracePending => tracePending;

        public void RequestTrace(Raid raid)
        {
            if (raid == null || raid.State != RaidState.Playing) { say("Trace: the raid is not running"); return; }
            var m = raid.Mechs[0];
            traceRaid = raid; traceTick = raid.Tick; traceBefore = m.Bw.Value; tracePingCd = m.PingCd; tracePending = true;
            say("Trace: pressing R on the next tick");
        }

        /// SandboxApp asks this every frame it holds the mech still: true while the R press should ride the held input. When the tick has passed it says what happened.
        public bool TraceHeld(Raid raid)
        {
            if (!tracePending) return false;
            if (raid != traceRaid) { tracePending = false; say("Trace dropped: the raid restarted"); return false; }
            if (raid.Tick <= traceTick) return true;
            tracePending = false;
            var m = raid.Mechs[0];
            float spent = traceBefore - m.Bw.Value;
            if (spent > 0.5f) say("Trace cast (R): spent " + N(spent) + " Bandwidth (" + N(traceBefore) + " -> " + N(m.Bw.Value) + "), cooldown " + m.PingCd.ToString("0.0", CultureInfo.InvariantCulture) + " s");
            else if (tracePingCd > 0f) say("Trace refused: R is cooling down (" + tracePingCd.ToString("0.0", CultureInfo.InvariantCulture) + " s left)");
            else say("Trace refused: it costs " + N(CostFor(raid, m, Power.Trace)) + ", the meter held " + N(traceBefore));
            return false;
        }

        // ---- the tab

        readonly LabSession session; readonly Func<Raid> raidOf; readonly Action<string> say;
        public SandboxPowers(LabSession session, Func<Raid> raid, Action<string> say) { this.session = session; raidOf = raid; this.say = say; }

        public void Draw()
        {
            var raid = raidOf(); var knobs = Knobs();
            GUILayout.Label("POWERS", LabUi.Heading);
            GUILayout.Label("Each power's numbers push into the running raid (LIVE) and every new raid, and save in a tuning profile. BwStart is the fill at the drop: it shows from the next drop (Restart). Casts spend Bandwidth the game's way.", LabUi.Small, LabUi.Fit);
            if (raid != null && raid.Mechs.Count > 0)
            {
                var m = raid.Mechs[0];
                GUILayout.Label("BANDWIDTH", LabUi.Heading);
                GUILayout.Label("<b>" + N(m.Bw.Value) + " / " + N(HlTune.BandwidthMax) + "</b>" + (m.Stats.Uplink ? " · Uplink fitted (gains x1.5, casts -20%)" : "") + (raid.Dev.InfBandwidth ? " · infinite (console)" : ""), LabUi.Fit);
                GUILayout.BeginHorizontal();
                if (LabUi.Btn("Fill")) { SetBandwidth(m, HlTune.BandwidthMax); say("Bandwidth filled"); }
                if (LabUi.Btn("Half")) { SetBandwidth(m, HlTune.BandwidthMax / 2f); say("Bandwidth at half"); }
                if (LabUi.Btn("Empty")) { SetBandwidth(m, 0f); say("Bandwidth emptied"); }
                GUILayout.EndHorizontal();
                GUILayout.Label("Hand (keys 1 to 3): " + HandText(m.Loadout.Hand) + " · Trace on R", LabUi.Small, LabUi.Fit);
                if (tracePending) GUILayout.Label("Trace waiting for the next tick" + (raid.Tick == traceTick ? " (the world is frozen, or the panel is not holding the mech: possess and Watch take it)" : ""), LabUi.Small, LabUi.Fit);
            }
            else GUILayout.Label("No raid running.", LabUi.Small, LabUi.Fit);

            foreach (var sec in Sections)
            {
                GUILayout.Label(sec.ToUpperInvariant(), LabUi.Heading);
                var p = PowerOf(sec);
                if (p.HasValue && raid != null && raid.Mechs.Count > 0)
                {
                    var m = raid.Mechs[0]; var pw = p.Value; int mk = m.Loadout.NetMkOf((int)pw);
                    GUILayout.Label("Cost " + CostLine(pw, raid.Move) + " · this mech: Mk " + mk + ", " + N(CostFor(raid, m, pw)), LabUi.Small, LabUi.Fit);
                    GUILayout.BeginHorizontal();
                    if (LabUi.Btn(pw == Power.Trace ? "Cast Trace (R)" : "Cast at the aim"))
                    {
                        if (pw == Power.Trace) RequestTrace(raid); else say(Cast(raid, m, pw));
                    }
                    for (int k = 1; k <= 3; k++)
                        if (LabUi.Btn((k == mk ? ">" : "") + "Mk " + k, LabUi.Mini, GUILayout.Width(56)) && k != mk) { SetLevel(raid, m, pw, k); say(pw + " at Mk " + k + " on this mech (costs " + N(CostFor(raid, m, pw)) + ")"); }
                    GUILayout.EndHorizontal();
                }
                foreach (var k in knobs) if (SectionOf(k.Key) == sec) SandboxEdit.Row(session, k, Label(k), Tag(k), say);
            }
            GUILayout.Space(8);
            int changed = SandboxEdit.CountChanged(session, knobs);
            GUI.enabled = changed > 0;
            if (LabUi.Btn("Reset the power numbers (" + changed + " changed)")) { SandboxEdit.ResetAll(session, knobs); say("Power numbers back to the defaults"); }
            GUI.enabled = true;
        }

        static string HandText(byte[] hand)
        {
            var parts = new List<string>();
            for (int i = 0; i < Loadout.HandSize; i++) parts.Add((i + 1) + " " + (hand != null && i < hand.Length && hand[i] != 0 ? ((Power)hand[i]).ToString() : "empty"));
            return string.Join(", ", parts);
        }
    }
}
