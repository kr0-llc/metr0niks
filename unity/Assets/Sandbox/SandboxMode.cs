using System;
using System.Collections.Generic;
using Hardlight.Lab;
using UnityEngine;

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

    /// The Sandbox's setup carried across a scene round trip (kr0 2026-12-09, playtest finding 1): world, mission, alert, Inspect or Playtest, the tab and the changed tuning
    /// sliders. SandboxApp saves it just before LabScenes.Load leaves the Sandbox and takes it back in Awake; a static survives scene loads, and ResetStatics clears it on each Play start.
    /// Pure serialise and parse, so a test round-trips it without a scene.
    [Serializable]
    public sealed class SandboxSetup
    {
        public string world = "", mission = "", tab = "";
        public int alert = 1; public bool playtest;
        public LabPreset tuning = new LabPreset();

        /// The setup waiting for the next Sandbox scene (null: a fresh start).
        public static string Saved;

        public string ToJson() => JsonUtility.ToJson(this);

        public static SandboxSetup FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { var s = JsonUtility.FromJson<SandboxSetup>(json); if (s == null) return null; if (s.tuning == null) s.tuning = new LabPreset(); s.alert = Math.Max(1, Math.Min(5, s.alert)); return s; }
            catch (Exception) { return null; }
        }

        /// Reads and clears the saved setup (a Sandbox scene load takes it once).
        public static SandboxSetup Take() { var s = FromJson(Saved); Saved = null; return s; }
    }

    /// Where the panels may go so they leave the game's HUD readable (kr0 2026-12-09, playtest finding 6). Units are the IMGUI units LabUi.Begin scales to; screenPx is the screen height in
    /// pixels, k the scale (px per unit). The HUD numbers are the game's own (HlHud, px at 1080 p).
    public static class SandboxLayout
    {
        public const float RefH = 1080f;

        static float Units(float px1080, float screenPx, float k) => px1080 * (screenPx / RefH) / k;

        /// The height the left panel may take: it ends above the bottom-left vitals and power tiles (their top edge is VitalsBottom + VitalsH up from the foot), and above the key strip.
        public static float LeftPanelHeight(float h, float stripH, float screenPx, float k)
        {
            float band = Units(Hardlight.Runtime.HlHud.VitalsBottom + Hardlight.Runtime.HlHud.VitalsH, screenPx, k) + 6f;
            return Math.Max(220f, h - 8f - stripH - band);
        }

        /// The slider column sits in the gap of the HUD's right column: below the OBJECTIVES box at its tallest (ObjectivesBox.MaxBottom px of 1080) and above the minimap radar (bottom right).
        /// The Tune tab's switch hides it, and so does the column's own Hide button.
        public const float SliderTopPx = Hardlight.Runtime.Ui.ObjectivesBox.MaxBottom;
        public const float RadarTopPx = RefH - Hardlight.Runtime.Ui.MinimapRadar.Margin - Hardlight.Runtime.Ui.MinimapRadar.Size;
        public static float SliderTop(float screenPx, float k) => Units(SliderTopPx, screenPx, k) + 4f;
        public static float SliderBottom(float screenPx, float k) => Units(RadarTopPx, screenPx, k) - 6f;
        /// The column's height: the gap above the radar, never under 120 units (it scrolls).
        public static float SliderHeight(float screenPx, float k) => Math.Max(120f, SliderBottom(screenPx, k) - SliderTop(screenPx, k));

        // ---- the left panel's width and the width its content may take
        public const float PanelX = 8f, PanelW = 380f;
        /// Box padding, the vertical scrollbar and a little air come off the panel width: the content is exactly this wide, so nothing can widen the scroll view.
        public const float PanelInnerPad = 40f;
        public static float PanelInner(float panelW) => panelW - PanelInnerPad;

        // ---- the top bar sits between the panel (or, with the panel hidden, the scrap counter top left) and the HUD's top-right column (Alert Level panel, timer, OBJECTIVES)
        public const float BarPad = 8f, StackBelow = 760f, WideH = 72f, StackedH = 116f;
        public static float ScrapRightPx => Hardlight.Runtime.HlHud.ScrapX + Hardlight.Runtime.HlHud.ScrapW;
        public static float HudRightPx => Hardlight.Runtime.Ui.ObjectivesBox.Right + Hardlight.Runtime.Ui.CrackdownStrip.W;

        /// The top bar's left and right edge in units: right of the panel (panel open) or of the scrap counter (hidden), left of the HUD's top-right column. right is never under left.
        public static void TopBarSpan(float wUnits, bool panelOpen, float screenPx, float k, out float left, out float right)
        {
            left = panelOpen ? PanelX + PanelW + BarPad : Units(ScrapRightPx, screenPx, k) + BarPad;
            right = Math.Max(left, wUnits - Units(HudRightPx, screenPx, k) - BarPad);
        }

        /// A bar narrower than this stacks its rows (title, buttons, chips, status) instead of putting the buttons beside the title.
        public static bool TopBarStacked(float barW) => barW < StackBelow;
        public static float TopBarHeight(float barW) => TopBarStacked(barW) ? StackedH : WideH;
    }
}
