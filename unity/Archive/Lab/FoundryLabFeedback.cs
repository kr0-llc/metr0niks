using Hardlight.Runtime;
using Hardlight.Web;
using Metr0niks.Feedback;
using UnityEngine;

namespace Hardlight.Lab
{
    // FoundryLab on the shared feedback modal (unity/Assets/Feedback, kr0 2026-12-01; it was a copy of SailOut's card saving to a local folder).
    // F2 grabs the frame (the lab panel hidden while FeedbackModal.Capturing), then the card takes marks, a kind and a note, and SEND posts to
    // the intake as game "foundrylab", with the map, mission, tuning, god, free cam, camera and mech pose and fps as the report's context, so it
    // reaches feedback/human/web/ and the Review Desk. Items saved before (npm run foundrylab:feedback) stay where they are.
    public sealed class FoundryLabFeedback : MonoBehaviour
    {
        public const string Game = "foundrylab";
        public static readonly string[] Kinds = { "layout", "look", "mission", "feel", "bug", "idea" };

        public FoundryLabApp App;
        /// The card is up or the frame is being grabbed: the lab panel steps aside and the mech holds still.
        public bool Busy => FeedbackModal.IsOpen || FeedbackModal.Capturing;

        void Awake()
        {
            FeedbackSource.Register(Game, build: () => Hardlight.Netplay.HlBuild.Id, level: Level, context: Context, kinds: Kinds,
                opened: () => { if (App != null) App.SetMuted(true); }, closed: () => { if (App != null) App.SetMuted(false); },
                cameraFor: () => Camera.main, systemText: Hardlight.Runtime.Diag.BugReport.SystemText);
            FeedbackSource.Uid = () => HlWeb.Uid;
            FeedbackModal.Ensure();
        }

        void OnDestroy() { if (FeedbackSource.Game == Game) FeedbackSource.Reset(); }

        string Level() => App == null ? "" : App.MapName + " · " + App.MissionName + " · tuning " + App.Tuning + (App.FreeCam ? " · free cam" : "");

        string Context()
        {
            var cam = Camera.main; var run = HlRunner.Instance; var raid = run != null ? run.Raid : null;
            var m = raid != null && raid.Mechs.Count > 0 ? raid.Mechs[0] : null;
            var j = new FeedbackJson().Obj();
            if (App != null) j.Prop("map", App.MapName).Prop("mission", App.MissionName).Prop("tuning", App.Tuning).Prop("god", App.God).Prop("freeCam", App.FreeCam);
            if (cam != null) { Vec(j, "camPos", cam.transform.position); Vec(j, "camRot", cam.transform.eulerAngles); }
            if (m != null) { Vec(j, "mechPos", new Vector3(m.X, m.Y, m.Z)); j.Prop("mechYaw", m.Aim * Mathf.Rad2Deg, 1); }
            j.Prop("fps", 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 1);
            if (raid != null) j.Prop("clock", raid.Clock, 2);
            return j.EndObj().ToString();
        }

        static void Vec(FeedbackJson j, string key, Vector3 v) => j.Key(key).Arr().Num(v.x, 2).Num(v.y, 2).Num(v.z, 2).EndArr();
    }
}
