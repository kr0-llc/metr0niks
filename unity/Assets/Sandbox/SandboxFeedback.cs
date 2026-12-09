using Hardlight.Runtime;
using Metr0niks.Feedback;
using UnityEngine;

namespace Metr0niks.Sandbox
{
    // F2 in the Sandbox is the shared feedback modal (unity/Assets/Feedback). It posts as game "sandbox" with what the Sandbox is doing as the report's
    // context: map, mission, alert (also sent as "tuning" for the desk parser), playtest, frozen, watching, combat, free cam, camera and mech pose. While the card is up the raid pauses (restored on close).
    public sealed class SandboxFeedback : MonoBehaviour
    {
        public const string Game = "sandbox";
        public static readonly string[] Kinds = { "layout", "look", "mission", "feel", "bug", "idea" };
        public SandboxApp App;
        bool pausedByUs, prevPaused;

        /// The card is up or the frame is being grabbed: the panel steps aside.
        public bool Busy => FeedbackModal.IsOpen || FeedbackModal.Capturing;

        void Awake()
        {
            FeedbackSource.Register(Game, build: () => Hardlight.Netplay.HlBuild.Id, level: Level, context: Context, kinds: Kinds,
                textFocus: () => App != null && App.TextFocused && GUIUtility.keyboardControl != 0, opened: Opened, closed: Closed,
                cameraFor: () => HlRunner.Instance != null && HlRunner.Instance.Cam != null ? HlRunner.Instance.Cam : Camera.main,
                systemText: Hardlight.Runtime.Diag.BugReport.SystemText);
            FeedbackSource.Uid = () => Hardlight.Web.HlWeb.Uid;
            FeedbackModal.Ensure();
        }

        void OnDestroy() { if (FeedbackSource.Game == Game) FeedbackSource.Reset(); }

        void Opened() { var r = HlRunner.Instance; if (r != null) { prevPaused = r.Paused; r.Paused = true; pausedByUs = true; } }
        void Closed() { var r = HlRunner.Instance; if (pausedByUs && r != null) r.Paused = prevPaused; pausedByUs = false; }

        string Level() => App == null ? "" : SandboxBar.Level(App.WorldName, App.MissionName, App.Alert, App.Playtest, App.Frozen, App.Watching);

        string Context()
        {
            var cam = HlRunner.Instance != null && HlRunner.Instance.Cam != null ? HlRunner.Instance.Cam : Camera.main;
            var raid = HlRunner.Instance != null ? HlRunner.Instance.Raid : null;
            var m = raid != null && raid.Mechs.Count > 0 ? raid.Mechs[0] : null;
            var j = new FeedbackJson().Obj();
            if (App != null)
                j.Prop("map", App.WorldName).Prop("mission", App.MissionName).Prop("alert", App.Alert).Prop("tuning", App.Alert).Prop("playtest", App.Playtest).Prop("frozen", App.Frozen).Prop("watching", App.Watching)
                 .Prop("combat", App.CombatOn).Prop("god", App.God).Prop("freeCam", App.FreeCam).Prop("preset", App.PresetName);
            if (App != null && App.Review != null && App.Review.Describe(out var unit, out var elite, out var clip, out var time, out var speed, out var turn, out var compare))
                SandboxReview.WriteContext(j, unit, elite, clip, time, speed, turn, SandboxReview.LookText(), App.Review.Live, compare);
            if (cam != null) { Vec(j, "camPos", cam.transform.position); Vec(j, "camRot", cam.transform.eulerAngles); }
            if (m != null) { Vec(j, "mechPos", new Vector3(m.X, m.Y, m.Z)); j.Prop("mechYaw", m.Aim * Mathf.Rad2Deg, 1); }
            if (raid != null) j.Prop("tick", raid.Tick).Prop("clock", raid.Clock, 2);
            j.Prop("fps", 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 1);
            return j.EndObj().ToString();
        }

        static void Vec(FeedbackJson j, string key, Vector3 v) => j.Key(key).Arr().Num(v.x, 2).Num(v.y, 2).Num(v.z, 2).EndArr();
    }
}
