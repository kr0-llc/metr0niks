using Metr0niks.Feedback;
using UnityEngine;

namespace Metr0niks.MetroLab
{
    // Metro Lab on the shared feedback modal (unity/Assets/Feedback, kr0 2026-12-01): F2 or a typed ? grabs the frame and the card sends it as
    // game "metrolab" with the level, seed and plan settings string as the report's context. The controls panel moved from F2 to F3.
    // Registers only when no other game holds the modal (a Hardlight level loaded in the host keeps its own registration).
    public sealed class MetroLabFeedback : MonoBehaviour
    {
        public const string Game = "metrolab";
        public MetroLabRunner Runner;
        public System.Func<string> LevelName;

        public static void Ensure(GameObject go, MetroLabRunner runner, System.Func<string> levelName = null)
        {
            var f = go.GetComponent<MetroLabFeedback>(); if (f == null) f = go.AddComponent<MetroLabFeedback>();
            if (runner != null) f.Runner = runner;
            if (levelName != null) f.LevelName = levelName;
        }

        void Awake()
        {
            if (!string.IsNullOrEmpty(FeedbackSource.Game) && FeedbackSource.Game != Game) return;
            FeedbackSource.Register(Game, level: () => LevelName != null ? LevelName() : "city", context: Context, cameraFor: () => Camera.main);
            FeedbackModal.Ensure();
        }

        void OnDestroy() { if (FeedbackSource.Game == Game) FeedbackSource.Reset(); }

        string Context()
        {
            var j = new FeedbackJson().Obj();
            if (Runner != null) j.Prop("seed", Runner.Seed).Prop("settings", Runner.Settings.ToString());
            return j.EndObj().ToString();
        }
    }
}
