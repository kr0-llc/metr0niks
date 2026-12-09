using System.Collections.Generic;

namespace Metr0niks.Sandbox
{
    /// Which Sandbox keys may act: not while a Sandbox text field has focus and not while the shared feedback card owns the keyboard
    /// (HlGame and the Showroom gate the same way). One predicate for every Sandbox key, the free camera and LabPossess's P.
    public static class SandboxGate
    {
        public static bool KeysLive(bool textFocused, bool feedbackOwnsKeys) => !textFocused && !feedbackOwnsKeys;
    }

    /// The Sandbox's run-state hand-offs as one plain class, so they test without a scene: Watch (the AI plays, the chase camera follows), the F4 freeze
    /// (camera free), the manual free camera, and the Esc pause (a world freeze with the PAUSED card, the camera stays on the mech).
    public sealed class SandboxMode
    {
        public bool Watching, Frozen, FreeManual, EscPaused;

        /// The camera is free (WASD) while frozen or when asked; Watch and the Esc pause keep the chase camera.
        public bool WantFree => Frozen || FreeManual;
        /// The sim stands still: the F4 freeze or the Esc pause.
        public bool WantPaused => Frozen || EscPaused;

        public void Reset() { Watching = false; Frozen = false; FreeManual = false; EscPaused = false; }

        /// F9 is the game's own autopilot toggle. A Watch whose autopilot got switched off (F9) is over: the mech is the player's again, camera and all.
        /// Returns true when it ended Watch. Outside Watch F9 stays the game's.
        public bool Reconcile(bool autopilot)
        {
            if (!Watching || autopilot) return false;
            Watching = false; return true;
        }

        /// F10: starts Watch or hands the mech back. Returns the autopilot the runner should hold.
        public bool ToggleWatch() { Watching = !Watching; return Watching; }

        public bool ToggleEsc() { EscPaused = !EscPaused; return EscPaused; }
    }

    /// The one start state (kr0 2026-12-09, design/plans/2026-12-09-sandbox-redesign.md, G1): what Begin and Adopt set on every load, mission change, restart and R, for every
    /// world and mission. Inspect (the default) looks without being hurt: combat frozen, god on. Playtest is the game's own state: combat running, god off. World freeze (F4),
    /// Watch and the free camera are off in both; the camera is the chase camera behind the mech. Waves are off on Walk and the arenas, otherwise the mission's own.
    /// Plain data, no engine types, so a test can run it over every world and mission.
    public readonly struct SandboxStart
    {
        public readonly bool Playtest, CombatFrozen, God, WorldFrozen, Watching, FreeCam, WavesOff, PanelOpen;

        SandboxStart(bool playtest, bool wavesOff) { Playtest = playtest; CombatFrozen = !playtest; God = !playtest; WorldFrozen = false; Watching = false; FreeCam = false; WavesOff = wavesOff; PanelOpen = !playtest; }

        public static bool IsArena(WorldKind k) => k == WorldKind.Arena || k == WorldKind.OpenArena;

        public static SandboxStart For(WorldKind world, MissionEntry mission, bool playtest) => new SandboxStart(playtest, mission.Walk || IsArena(world));
    }

    /// The top bar's words as pure functions (tested without a scene).
    public static class SandboxBar
    {
        public const string Sep = " \u203A ";

        public static string Title(string map, string mission, int alert) => "SANDBOX \u00B7 " + map + Sep + mission + Sep + "Alert " + alert;

        /// The F2 report's level line: where, which alert, and the mode (the desk shows it next to the report).
        public static string Level(string map, string mission, int alert, bool playtest, bool worldFrozen, bool watching) =>
            map + " \u00B7 " + mission + " \u00B7 alert " + alert + (playtest ? " \u00B7 playtest" : " \u00B7 inspect") + (worldFrozen ? " \u00B7 frozen" : "") + (watching ? " \u00B7 watching" : "");

        /// State chips, in reading order: the mode first, then what is switched off or on.
        public static List<string> Chips(bool playtest, bool escPaused, bool combatOn, bool god, bool worldFrozen, bool watching, bool muted)
        {
            var l = new List<string> { playtest ? "PLAYTEST" : "INSPECT" };
            if (escPaused) l.Add("PAUSED");
            if (!combatOn) l.Add("COMBAT FROZEN");
            if (god) l.Add("GOD");
            if (worldFrozen) l.Add("WORLD FROZEN");
            if (watching) l.Add("WATCHING");
            if (muted) l.Add("SOUND OFF");
            return l;
        }
    }
}
