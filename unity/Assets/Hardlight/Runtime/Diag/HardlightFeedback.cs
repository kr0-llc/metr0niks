using Hardlight.Sim;
using Hardlight.Web;
using Metr0niks.Feedback;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // Hardlight on the shared feedback modal (unity/Assets/Feedback, kr0 2026-12-01): F2 or a typed ? opens it on every screen (GDD-D139),
    // Settings > Display > Report a bug and the credits' FEEDBACK open it from a button. Reports carry game "hardlight", the build id, where
    // the player is (the raid's level and district, else the screen) and, in a raid, its seeds, tick and the mech's spot as context.
    // A live raid pauses under the modal, in co-op for everyone (HlGame.SetPaused asks the room); closing it resumes only what it paused.
    public static class HardlightFeedback
    {
        public const string Game = "hardlight";
        static bool pausedByUs;

        public static void Register()
        {
            // a lab scene that registered itself first (Hardlight Lab, FoundryLab) keeps its own tag
            if (!string.IsNullOrEmpty(FeedbackSource.Game) && FeedbackSource.Game != Game) { FeedbackModal.Ensure(); return; }
            FeedbackSource.Register(Game, build: () => Hardlight.Netplay.HlBuild.Id, level: Level, context: Context,
                blocked: () => HlGame.DevConsoleOpen != null && HlGame.DevConsoleOpen(), opened: Opened, closed: Closed,
                cameraFor: () => HlRunner.Instance != null ? HlRunner.Instance.Cam : null, systemText: BugReport.SystemText);
            FeedbackSource.Uid = () => HlWeb.Uid;
            if (Application.platform == RuntimePlatform.WebGLPlayer) FeedbackIntake.Sink = HlWeb.Sink;   // the page's fetch bridge, relative to its own server
            FeedbackModal.Ensure();
        }

        static HlGame GameNow => HlRunner.Instance != null ? HlRunner.Instance.Game : null;

        /// "level 3 · Undercity" in a raid, else the screen ("garage", "citymap").
        public static string Level()
        {
            var run = HlRunner.Instance; var game = GameNow; var raid = run != null ? run.Raid : null;
            if (game != null && game.Phase == Phase.Raid && raid != null) return "level " + raid.LevelNo + " · " + raid.Spec.Profile;
            return game != null ? game.Phase.ToString().ToLowerInvariant() : "";
        }

        /// The raid's seeds, tick and my mech's spot (the old report's fields), or just the screen outside a raid.
        public static string Context()
        {
            var run = HlRunner.Instance; var game = GameNow; var raid = run != null ? run.Raid : null;
            var j = new HlJson().Obj();
            if (game == null || raid == null || game.Phase != Phase.Raid) return j.Prop("inRaid", false).Prop("phase", game != null ? game.Phase.ToString() : "").EndObj().ToString();
            j.Prop("inRaid", true).Prop("level", raid.LevelNo).Prop("district", raid.Spec.Profile.ToString()).Prop("raidSeed", raid.Seed).Prop("districtSeed", HlTune.Seed).Prop("tick", raid.Tick);
            int i = Mathf.Clamp(run.LocalIdx, 0, raid.Mechs.Count - 1);
            if (i >= 0 && i < raid.Mechs.Count) j.Key("mech").Obj().Prop("x", raid.Mechs[i].X, 1).Prop("z", raid.Mechs[i].Z, 1).EndObj();
            j.Prop("coop", run.NetLive);
            return j.EndObj().ToString();
        }

        // The modal is up (after the screenshot): a live raid pauses (solo the sim stands still; co-op asks the room, EX-6) and the cursor is freed.
        static void Opened()
        {
            var game = GameNow; pausedByUs = false;
            if (game != null && game.Phase == Phase.Raid && !game.IsPaused && !game.RaidEnded) { game.SetPaused(true); pausedByUs = true; }
            HlCursor.Free(); Cursor.visible = true;
        }

        // The modal closed: resume only a pause it made (review 7); a live raid takes the cursor back.
        static void Closed()
        {
            var game = GameNow;
            if (game != null && game.Phase == Phase.Raid)
            {
                if (pausedByUs && game.IsPaused) game.EndFormPause();
                else if (!game.IsPaused && !game.SettingsOpen) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            }
            pausedByUs = false;
        }
    }

    // Puts the diagnostics on the game object (HlGame.LoadSettings calls it once), the feedback modal in the run, and the display settings on the screen.
    public static class DiagHost
    {
        public static void Ensure(GameObject go)
        {
            if (go.GetComponent<PerfOverlay>() == null) go.AddComponent<PerfOverlay>();
            if (go.GetComponent<DiagLog>() == null) go.AddComponent<DiagLog>();
            if (go.GetComponent<WebHost>() == null) go.AddComponent<WebHost>();
            HardlightFeedback.Register();
            DisplaySettings.Apply();
        }
    }
}
