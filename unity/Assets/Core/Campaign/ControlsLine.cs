using System.Text;

namespace Metr0niks.Core
{
    // The HUD footer and the title's controls line, built from the loadout so they never name a part the mech lacks (QA-1 of the
    // 2026-11-08 playtest: the footer always read "LMB MINIGUN ... SHIFT DASH · SPACE JETS", even with a shotgun on siege treads).
    // Pure strings, no engine. The pause screen has its own richer line (PauseScreen.ControlsLine).
    public static class ControlsLine
    {
        /// The footer: movement and aim, the gun, the heavy, the shoulder active (only when one is fitted), dash and jets (only when the legs have them).
        public static string For(Loadout l, bool autopilot = false)
        {
            if (autopilot) return "AUTOPILOT (F9 to take over)";
            var gun = PartIn(l, Slot.ArmR); var heavy = PartIn(l, Slot.ArmL); var shoulder = PartIn(l, Slot.Shoulder); var legs = PartIn(l, Slot.Legs);
            var sb = new StringBuilder("WASD WALK  ·  MOUSE AIM");
            if (gun != null) sb.Append("  ·  LMB ").Append(Up(gun.Name));
            if (heavy != null)
                sb.Append("  ·  RMB ").Append(heavy.Heavy == HeavyKind.Plasma ? "HOLD: " : "HOLD, RELEASE ON THE RING: ").Append(Up(heavy.Name));
            if (shoulder != null && shoulder.Active != ActiveKind.None) sb.Append("  ·  Q ").Append(Up(shoulder.Name));
            if (Dashes(legs)) sb.Append("  ·  SHIFT DASH  ·  SPACE JETS");
            sb.Append("  ·  F9 AUTOPILOT  ·  ESC PAUSE");
            return sb.ToString();
        }

        /// True when the fitted legs dash and jet. Starter legs and every leg part but the siege treads do.
        public static bool Dashes(PartDef legs) => legs == null || !legs.NoDash;

        /// "NO DASH · SIEGE TREADS" for legs that cannot dash, null for legs that can. Shown when Shift or Space is pressed and nothing happens.
        public static string Refusal(Loadout l)
        {
            var legs = PartIn(l, Slot.Legs);
            return Dashes(legs) ? null : "NO DASH · " + Up(legs.Name);
        }

        static PartDef PartIn(Loadout l, Slot s) => l == null ? null : Parts.Get(l.Fitted[(int)s]);
        static string Up(string s) => s.ToUpperInvariant();
    }
}
