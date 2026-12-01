using Hardlight.Sim;
using Hardlight.Web;
using Metr0niks.Feedback;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardlight.Runtime.Diag
{
    // Hardlight on the shared feedback modal (unity/Assets/Feedback, kr0 2026-12-01): F2 or a typed ? opens it on every screen (GDD-D139),
    // Settings > Display > Report a bug and the credits' FEEDBACK open it from a button. Reports carry game "hardlight", the build id, where
    // the player is (the raid's level and district, else the screen) and, in a raid, its seeds, tick and the mech's spot as context.
    // A live raid pauses under the modal, in co-op for everyone (HlGame.SetPaused asks the room); closing it resumes only what it paused.
    public static class HardlightFeedback
    {
        public const string Game = "hardlight";
        static bool pausedByUs, watching;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { pausedByUs = false; if (watching) SceneManager.activeSceneChanged -= OnScene; watching = false; }

        public static void Register()
        {
            // re-register when a lab scene that took the tag unloads (it resets FeedbackSource on destroy; review 8)
            if (!watching) { SceneManager.activeSceneChanged += OnScene; watching = true; }
            // a lab scene that registered itself first (Hardlight Lab, FoundryLab) keeps its own tag
            if (!string.IsNullOrEmpty(FeedbackSource.Game) && FeedbackSource.Game != Game) { FeedbackModal.Ensure(); return; }
            FeedbackSource.Register(Game, build: () => Hardlight.Netplay.HlBuild.Id, level: Level, context: Context,
                blocked: () => HlGame.DevConsoleOpen != null && HlGame.DevConsoleOpen(), opened: Opened, closed: Closed,
                cameraFor: () => HlRunner.Instance != null ? HlRunner.Instance.Cam : null, systemText: BugReport.SystemText);
            FeedbackSource.Uid = () => HlWeb.Uid;
            if (Application.platform == RuntimePlatform.WebGLPlayer) FeedbackIntake.Sink = HlWeb.Sink;   // the page's fetch bridge, relative to its own server
            FeedbackModal.Ensure();
        }

        static void OnScene(Scene from, Scene to)
        {
            if (string.IsNullOrEmpty(FeedbackSource.Game) && HlRunner.Instance != null) Register();
        }

        static HlGame GameNow => HlRunner.Instance != null ? HlRunner.Instance.Game : null;

        /// "level 3 · Undercity" in a raid, else the screen ("garage", "citymap").
        public static string Level()
        {
            var run = HlRunner.Instance; var game = GameNow; var raid = run != null ? run.Raid : null;
            bool inRaid = game != null && game.Phase == Phase.Raid && raid != null;
            return LevelText(inRaid, inRaid ? raid.LevelNo : 0, inRaid ? raid.Spec.Profile.ToString() : "", game != null ? game.Phase.ToString() : "");
        }

        public static string LevelText(bool inRaid, int levelNo, string district, string phase) =>
            inRaid ? "level " + levelNo + " · " + district : (phase ?? "").ToLowerInvariant();

        /// The raid's seeds, tick and my mech's spot (the old report's fields), or just the screen outside a raid.
        public static string Context()
        {
            var run = HlRunner.Instance; var game = GameNow; var raid = run != null ? run.Raid : null;
            if (game == null || raid == null || game.Phase != Phase.Raid) return ScreenJson(game != null ? game.Phase.ToString() : "");
            int i = Mathf.Clamp(run.LocalIdx, 0, raid.Mechs.Count - 1);
            bool mech = i >= 0 && i < raid.Mechs.Count;
            return RaidJson(raid.LevelNo, raid.Spec.Profile.ToString(), raid.Seed, HlTune.Seed, raid.Tick, mech, mech ? raid.Mechs[i].X : 0, mech ? raid.Mechs[i].Z : 0, run.NetLive);
        }

        public static string ScreenJson(string phase) => new HlJson().Obj().Prop("inRaid", false).Prop("phase", phase ?? "").EndObj().ToString();

        public static string RaidJson(int level, string district, int raidSeed, int districtSeed, int tick, bool hasMech, float x, float z, bool coop)
        {
            var j = new HlJson().Obj();
            j.Prop("inRaid", true).Prop("level", level).Prop("district", district ?? "").Prop("raidSeed", raidSeed).Prop("districtSeed", districtSeed).Prop("tick", tick);
            if (hasMech) j.Key("mech").Obj().Prop("x", x, 1).Prop("z", z, 1).EndObj();
            return j.Prop("coop", coop).EndObj().ToString();
        }

        /// The card opens on a live raid that is not paused and not over: it pauses it (solo the sim, co-op the room).
        public static bool PausesOnOpen(bool inRaid, bool paused, bool ended) => inRaid && !paused && !ended;

        public enum CloseStep { Nothing, EndFormPause, LockCursor }

        /// The card closed: a pause it made and that still holds ends through HlGame.EndFormPause (co-op: only my own pause resumes the
        /// room, CoopPauseRules.OnFormClosed); a pause it found (the pause menu, Settings > Report a bug, a partner's) stays; a running raid
        /// takes the cursor back.
        public static CloseStep OnClose(bool inRaid, bool pausedByUs, bool paused, bool settingsOpen)
        {
            if (!inRaid) return CloseStep.Nothing;
            if (paused) return pausedByUs ? CloseStep.EndFormPause : CloseStep.Nothing;
            return settingsOpen ? CloseStep.Nothing : CloseStep.LockCursor;
        }

        // The modal is up (after the screenshot): a live raid pauses (solo the sim stands still; co-op asks the room, EX-6) and the cursor is freed.
        static void Opened()
        {
            var game = GameNow; pausedByUs = false;
            if (game != null && PausesOnOpen(game.Phase == Phase.Raid, game.IsPaused, game.RaidEnded)) { game.SetPaused(true); pausedByUs = true; }
            HlCursor.Free(); Cursor.visible = true;
        }

        // The modal closed: resume only a pause it made (review 7); a live raid takes the cursor back.
        static void Closed()
        {
            var game = GameNow;
            if (game != null)
                switch (OnClose(game.Phase == Phase.Raid, pausedByUs, game.IsPaused, game.SettingsOpen))
                {
                    case CloseStep.EndFormPause: game.EndFormPause(); break;
                    case CloseStep.LockCursor: Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; break;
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
