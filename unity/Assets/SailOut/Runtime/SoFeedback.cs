using Metr0niks.Feedback;
using UnityEngine;

namespace SailOut
{
    // SailOut on the shared feedback modal (unity/Assets/Feedback, kr0 2026-12-01: the card SailOut started is now every scene's). F2, a typed ?
    // or the menu's SEND FEEDBACK grabs the frame (SailOut's overlays hidden while FeedbackModal.Capturing), then the card takes marks, a kind
    // and a note; SEND posts to the intake as game "sailout" with the level, the look, the cameras, the mech pose and fps as the report's
    // context, so it reaches feedback/human/web/ and the Review Desk. The game pauses while it is open (SoInput.Feedback). Items saved
    // to the old local folder before (npm run sailout:feedback) stay there.
    public class SoFeedback : MonoBehaviour
    {
        public const string Game = "sailout";
        public static readonly string[] Categories = { "look", "level", "mech", "bug", "idea" };

        SoDirector director;
        bool hid;

        void Awake()
        {
            director = FindFirstObjectByType<SoDirector>();
            FeedbackSource.Register(Game, level: Level, context: Context, kinds: Categories, blocked: () => SoInput.Console,
                opened: Opened, closed: Closed, cameraFor: () => Camera.main);
            FeedbackModal.Ensure();
        }

        void OnDestroy()
        {
            if (FeedbackSource.Game == Game) FeedbackSource.Reset();
            if (hid) SoInput.HideUi = false;
        }

        // SailOut's tool overlays (console, menu, drones' labels) step aside while the frame is grabbed
        void Update()
        {
            bool c = FeedbackModal.Capturing;
            if (c != hid) { hid = c; SoInput.HideUi = c; }
        }

        /// Opens the card (the menu's SEND FEEDBACK).
        public static void Begin() => FeedbackModal.Begin();

        static void Opened()
        {
            if (SoInput.Menu) { var menu = FindFirstObjectByType<SoMenu>(); if (menu != null) menu.Show(false); }
            SoInput.Feedback = true; SoInput.Apply();   // paused, the mouse free
        }

        static void Closed()
        {
            SoInput.Feedback = false; SoInput.UseEsc(); SoInput.Apply();   // the Esc that closed the card does not also open the menu
        }

        string Level()
        {
            var lv = director ? director.Levels : null;
            return lv != null && lv.Current >= 0 && lv.Current < lv.Levels.Count ? lv.Levels[lv.Current].Name : "";
        }

        string Context()
        {
            var d = director; var cam = Camera.main; var mech = d ? d.Mech : null; var look = d ? d.GetComponent<SoLook>() : null;
            var j = new FeedbackJson().Obj();
            j.Prop("levelIndex", d && d.Levels ? d.Levels.Current : -1).Prop("look", look ? (look.Toon ? "toon" : "lit") : "").Prop("freeCam", d && d.FreeCam);
            if (cam) { Vec(j, "camPos", cam.transform.position); Vec(j, "camRot", cam.transform.eulerAngles); }
            if (mech) { Vec(j, "mechPos", mech.transform.position); Vec(j, "mechRot", mech.transform.eulerAngles); }
            j.Prop("fps", 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 1);
            return j.EndObj().ToString();
        }

        static void Vec(FeedbackJson j, string key, Vector3 v) => j.Key(key).Arr().Num(v.x, 2).Num(v.y, 2).Num(v.z, 2).EndArr();
    }
}
