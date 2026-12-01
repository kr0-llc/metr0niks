using Hardlight.Runtime;
using Hardlight.Sim;
using Hardlight.Web;
using Metr0niks.Feedback;
using UnityEngine;

namespace Hardlight.Lab
{
    // Feedback from the Lab on the shared feedback modal (unity/Assets/Feedback; Lab redesign L5, TDD-D44, D48): F2 or a typed ? grabs the frame
    // (the Lab's panel hidden), the card takes marks, a kind and a note, and SEND posts to the intake as game "hardlight-lab" with what the Lab
    // is doing as the report's context. Send always works: with no address, or a failed send, the post is queued in the outbox and says
    // "Saved, sends when online" (kr0 2026-11-18). While it is open the raid pauses and the mech holds still. Usage events keep surface "lab".
    public sealed class LabFeedback : MonoBehaviour
    {
        public LabPanel Panel;
        public const string Game = "hardlight-lab", SurfaceId = "lab";
        public const string SendLine = "Sends the screenshot, your marks, the text and what the Lab is doing (mode, preset, changed sliders, spawned units). If it cannot be sent now it is kept and sent when it can.";

        bool pausedByUs, prevPaused;

        void Awake()
        {
            HlWeb.Surface = SurfaceId;
            FeedbackSource.Register(Game, build: () => Hardlight.Netplay.HlBuild.Id, level: Level, context: Json, textFocus: () => Panel != null && Panel.TextFocused && GUIUtility.keyboardControl != 0,
                opened: Opened, closed: Closed, cameraFor: () => HlRunner.Instance != null ? HlRunner.Instance.Cam : null, systemText: Hardlight.Runtime.Diag.BugReport.SystemText);
            FeedbackSource.Uid = () => HlWeb.Uid;
            FeedbackModal.Ensure();
        }

        void OnDestroy()
        {
            if (FeedbackSource.Game == Game) FeedbackSource.Reset();
            HlWeb.Surface = null;
            if (Panel != null) Panel.Modal = false;
        }

        void Opened()
        {
            if (Panel != null) Panel.Modal = true;
            var run = HlRunner.Instance;
            if (run != null) { prevPaused = run.Paused; run.Paused = true; pausedByUs = true; }
        }

        void Closed()
        {
            if (Panel != null) Panel.Modal = false;
            var run = HlRunner.Instance;
            if (pausedByUs && run != null) run.Paused = prevPaused;
            pausedByUs = false;
        }

        string Level() => Panel == null ? "" : (Panel.Mode == LabMode.Arena ? "arena" : "tuning") + (string.IsNullOrEmpty(Panel.Session.PresetName) ? "" : " · " + Panel.Session.PresetName);

        // ---- the context (the report's context object)
        string Json() => Json(Panel.Session, Panel.Mode, Panel.Possess != null && Panel.Possess.Body != null ? LabPossess.KindName(Panel.Possess.Body) : null,
                              Panel.CombatOn, Panel.Spawner, HlRunner.Instance != null ? HlRunner.Instance.Raid : null);

        public static string Json(LabSession s, LabMode mode, string possessing, bool combat, LabSpawner sp, Raid raid)
        {
            var j = new HlJson().Obj();
            j.Prop("mode", mode == LabMode.Arena ? "arena" : "tuning").Prop("preset", s.PresetName ?? "").Prop("rulesHash", s.RulesHash());
            j.Prop("district", s.Arena ? "arena" : "undercity").Prop("level", s.Level).Prop("god", s.God).Prop("combat", combat);
            j.Key("possessing"); if (string.IsNullOrEmpty(possessing)) j.Raw("null"); else j.Str(possessing);
            j.Key("changed").Arr();
            foreach (var k in s.ChangedKnobs()) j.Obj().Prop("key", k.Key).Prop("value", s.Get(k), 4).Prop("default", k.Default, 4).Prop("live", k.Live).EndObj();
            j.EndArr();
            j.Key("spawned").Obj().Prop("total", sp.Total).Key("units").Obj();
            for (int i = 0; i < LabSpawner.Units.Length; i++) if (sp.ByUnit[i] > 0) j.Prop(LabSpawner.Name(LabSpawner.Units[i]), sp.ByUnit[i]);
            j.EndObj().EndObj();
            if (raid != null)
            {
                int alive = 0; foreach (var e in raid.Enemies) if (e.Alive && e.Kind != EnemyKind.Part) alive++;
                j.Prop("alive", alive).Prop("tick", raid.Tick).Prop("raidSeed", raid.Seed);
                if (raid.Mechs.Count > 0) j.Key("mech").Obj().Prop("x", raid.Mechs[0].X, 1).Prop("z", raid.Mechs[0].Z, 1).EndObj();
            }
            return j.EndObj().ToString();
        }
    }
}
