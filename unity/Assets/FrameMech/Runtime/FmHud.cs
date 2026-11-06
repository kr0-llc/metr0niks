using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    // The help text, and the clip browser: B opens it, left and right step, up and down jump 20. Every clip of the pack is here.
    public class FmHud : MonoBehaviour
    {
        public FmPilot Pilot;
        public FmLooks Looks;
        public FmGuns Guns;

        bool hide;
        int clip;
        float replay;
        List<string> names;
        GUIStyle style, big;

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f1Key.wasPressedThisFrame) hide = !hide;
            if (k.bKey.wasPressedThisFrame && Pilot.Mode == FmMode.Ground)
            {
                Pilot.Browsing = !Pilot.Browsing;
                names ??= Pilot.Drive.Lengths.Keys.OrderBy(n => n).ToList();
                if (Pilot.Browsing) Show(clip); else Pilot.Drive.Play("Idle_1");
            }
            if (!Pilot.Browsing) return;
            int step = (k.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame ? 1 : 0)
                     + 20 * ((k.downArrowKey.wasPressedThisFrame ? 1 : 0) - (k.upArrowKey.wasPressedThisFrame ? 1 : 0));
            if (step != 0) Show(clip + step);
            replay -= Time.deltaTime;
            if (replay <= -0.6f) Show(clip);
        }

        void Show(int i)
        {
            clip = (i + names.Count) % names.Count;
            Pilot.Drive.Play(names[clip], 0.1f);
            replay = Pilot.Drive.Lengths[names[clip]];
        }

        void OnGUI()
        {
            if (hide) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            big ??= new GUIStyle(style) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            string mode = Pilot.Mode == FmMode.Off ? "Powered off" : Pilot.Mode.ToString();
            string state = (Guns.Combat ? "Combat, " : "") + (Pilot.Running ? "Run" : "Walk");
            GUI.Label(new Rect(16, 12, 1500, 110),
                $"<b>{Pilot.VariantName}</b> (G)   <b>{Looks.LookName}</b> (1-{Looks.Looks.Length})   <b>{mode}</b>   {state}   Rockets {Guns.Rockets}\n" +
                "F power, WASD move, C walk or run, Space twice slide, hold Space jets, Tab flight (W up, S down, A and D sideways, Shift dodge)\n" +
                "LMB rockets, RMB SAW, Shift plus A or D dodge in combat, V melee, E shoulder cannon (LMB fires, E leaves)\n" +
                "B clip browser, click to grab the mouse (Esc frees it), wheel zoom, F1 hides this", style);
            if (Pilot.Mode == FmMode.Off) GUI.Label(new Rect(0, Screen.height * 0.72f, Screen.width, 40), "<b>Press F to power up</b>", big);
            if (Pilot.Browsing)
                GUI.Label(new Rect(0, Screen.height * 0.8f, Screen.width, 80),
                    $"<b>{names[clip]}</b>  {clip + 1} of {names.Count}  ({Pilot.Drive.Lengths[names[clip]]:F2} s)\nLeft and right step, up and down jump 20, B closes", big);
            if (Guns.Combat) GUI.Label(new Rect(0, Screen.height / 2f - 20f, Screen.width, 40), "+", big);
        }
    }
}
