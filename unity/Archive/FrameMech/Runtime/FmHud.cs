using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    // A status bar and a panel of only the keys that work right now. B opens the clip browser: left and right step, up and down jump 20.
    public class FmHud : MonoBehaviour
    {
        public FmPilot Pilot;
        public FmLooks Looks;
        public FmGuns Guns;

        static readonly string[][] Off = { new[] { "F", "Power up" } };
        static readonly string[][] Ground =
        {
            new[] { "W A S D", "Move" }, new[] { "C", "Walk / run" }, new[] { "Hold Shift", "Slide (boots on)" }, new[] { "Hold Space", "Jets" }, new[] { "Tab", "Fly" },
            new[] { "LMB", "Rockets" }, new[] { "RMB", "SAW" }, new[] { "V", "Melee" }, new[] { "E", "Shoulder cannon" }, new[] { "F", "Power down" }, new[] { "B", "Clip browser" },
        };
        static readonly string[][] Slide =
        {
            new[] { "W A S D", "Slide" }, new[] { "Release Shift", "Stop" }, new[] { "Hold Space", "Jets" }, new[] { "Tab", "Fly" },
            new[] { "LMB", "Rockets" }, new[] { "RMB", "SAW" }, new[] { "E", "Shoulder cannon" },
        };
        static readonly string[][] Air = { new[] { "Hold Space", "Rise" }, new[] { "Release", "Descend" }, new[] { "W A S D", "Steer" }, new[] { "LMB", "Rockets" }, new[] { "RMB", "SAW" } };
        static readonly string[][] Fly =
        {
            new[] { "W S", "Forward / back, where you look" }, new[] { "A D", "Sideways" }, new[] { "Space", "Up" }, new[] { "Ctrl", "Down" },
            new[] { "Shift + A D", "Dodge" }, new[] { "Tab", "Land" },
        };
        static readonly string[][] FlyFixed =
        {
            new[] { "W A S D", "Fly across the screen" }, new[] { "Space", "Up" }, new[] { "Ctrl", "Down" }, new[] { "Shift + A D", "Dodge" }, new[] { "Tab", "Land" },
        };
        static readonly string[][] Arty = { new[] { "Mouse", "Aim" }, new[] { "LMB", "Fire" }, new[] { "E", "Leave" } };
        static readonly string[][] Browser = { new[] { "Left Right", "Step" }, new[] { "Up Down", "Jump 20" }, new[] { "B", "Close" } };
        static readonly string[][] Dodge = { new[] { "Shift + A D", "Dodge" } };

        const float Row = 34f, KeyWidth = 150f, PanelWidth = 560f;
        static readonly Color Pink = new Color(1f, 0.31f, 0.6f);
        static readonly Color Back = new Color(0.04f, 0.05f, 0.07f, 0.82f);
        static readonly Color Cap = new Color(0.2f, 0.22f, 0.27f, 1f);

        bool hide;
        int clip;
        float replay;
        List<string> names;
        GUIStyle body, key, head, big;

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

        static void Fill(Rect r, Color c)
        {
            var was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        void Styles()
        {
            if (body != null) return;
            body = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            body.normal.textColor = Color.white;
            key = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = 18, alignment = TextAnchor.MiddleCenter };
            head = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = 24 };
            big = new GUIStyle(head) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
        }

        string[][] Keys()
        {
            if (Pilot.Browsing) return Browser;
            switch (Pilot.Mode)
            {
                case FmMode.Off: return Off;
                case FmMode.Slide: return Guns.Combat ? Slide.Concat(Dodge).ToArray() : Slide;
                case FmMode.Air: return Air;
                case FmMode.Fly: return Pilot.View.Fixed ? FlyFixed : Fly;
                case FmMode.Arty: return Arty;
                default: return Guns.Combat ? Ground.Concat(Dodge).ToArray() : Ground;
            }
        }

        string Title()
        {
            if (Pilot.Browsing) return "Clip browser";
            switch (Pilot.Mode)
            {
                case FmMode.Off: return "Powered off";
                case FmMode.Ground: return Pilot.Running ? "Running" : "Walking";
                case FmMode.Slide: return "Sliding";
                case FmMode.Air: return "Jets";
                case FmMode.Fly: return "Flight";
                case FmMode.Arty: return "Shoulder cannon";
                default: return "Busy";
            }
        }

        void OnGUI()
        {
            Styles();
            // Designed at 1080 lines; never shrinks below readable.
            float s = Mathf.Max(Screen.height / 1080f, 0.85f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;

            var view = Pilot.View;
            if (Guns.Combat || (view.Fixed && view.Free))
            {
                var aim = view.Reticle() / s;
                GUI.Label(new Rect(aim.x - w / 2f, aim.y - 24f, w, 48f), "+", big);
            }
            if (Cursor.lockState != CursorLockMode.Locked)
                Banner(w, h * 0.3f, "Click to grab the mouse");
            else if (Pilot.Mode == FmMode.Off) Banner(w, h * 0.3f, "Press F to power up");
            if (Pilot.Browsing)
                Banner(w, h * 0.8f, $"{names[clip]}   {clip + 1} of {names.Count}   {Pilot.Drive.Lengths[names[clip]]:F2} s");

            if (hide) return;
            string bar = $"{Pilot.VariantName}   |   {Looks.SkinName}   |   {Looks.LookName}   |   {view.ShotName}" + (Guns.Armed ? $"   |   Rockets {Guns.Rockets}" : "");
            float barWidth = Mathf.Max(PanelWidth, body.CalcSize(new GUIContent(bar)).x + 30f);
            Fill(new Rect(20f, 20f, barWidth, 44f), Back);
            GUI.Label(new Rect(34f, 20f, barWidth, 44f), bar, body);

            var keys = Keys();
            float height = 56f + keys.Length * Row + 50f;
            float y = h - height - 20f;
            Fill(new Rect(20f, y, PanelWidth, height), Back);
            Fill(new Rect(20f, y, 5f, height), Pink);
            GUI.Label(new Rect(38f, y + 8f, PanelWidth - 30f, 40f), Title() + (Guns.Combat ? ", combat" : ""), head);
            y += 54f;
            foreach (var row in keys)
            {
                Fill(new Rect(38f, y + 3f, KeyWidth, Row - 6f), Cap);
                GUI.Label(new Rect(38f, y, KeyWidth, Row), row[0], key);
                GUI.Label(new Rect(38f + KeyWidth + 14f, y, PanelWidth - KeyWidth - 30f, Row), row[1], body);
                y += Row;
            }
            GUI.Label(new Rect(38f, y + 6f, PanelWidth - 30f, 36f), "G variant    K skin    1-6 look    T view    Esc    F1", body);
        }

        void Banner(float w, float y, string text)
        {
            float width = Mathf.Min(w - 40f, text.Length * 19f + 80f);
            Fill(new Rect((w - width) / 2f, y, width, 64f), Back);
            GUI.Label(new Rect(0f, y, w, 64f), text, big);
        }
    }
}
