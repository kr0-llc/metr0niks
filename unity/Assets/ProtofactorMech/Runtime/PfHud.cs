using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProtofactorMech
{
    // A status bar and a panel of only the keys that work right now. B opens the clip browser: left and right step.
    public class PfHud : MonoBehaviour
    {
        public PfPilot Pilot;
        public PfLooks Looks;
        public PfGuns Guns;

        static readonly string[][] Off = { new[] { "F", "Power up" }, new[] { "Tab", "Swap loadout" } };
        static readonly string[][] Ground =
        {
            new[] { "W A S D", "Walk, facing where you look" }, new[] { "Shift + move", "Dodge" }, new[] { "Space", "Jump" }, new[] { "LMB", "Gatlings" }, new[] { "RMB", "Cannons" },
            new[] { "E", "Missiles" }, new[] { "Tab", "Swap loadout" }, new[] { "H", "Look around" }, new[] { "F", "Power down" }, new[] { "B", "Clip browser" },
        };
        static readonly string[][] Browser = { new[] { "Left Right", "Step" }, new[] { "B", "Close" } };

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
            if (k.bKey.wasPressedThisFrame && Pilot.Mode == PfMode.Ground)
            {
                Pilot.Browsing = !Pilot.Browsing;
                names ??= Pilot.Lengths.Keys.OrderBy(n => n).ToList();
                if (Pilot.Browsing) Show(clip); else Pilot.Anim.CrossFadeInFixedTime("IdleActivated", 0.2f, 0, 0f);
            }
            if (!Pilot.Browsing) return;
            int step = (k.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            if (step != 0) Show(clip + step);
            replay -= Time.deltaTime;
            if (replay <= -0.6f) Show(clip);
        }

        void Show(int i)
        {
            clip = (i + names.Count) % names.Count;
            Pilot.Anim.CrossFadeInFixedTime(names[clip], 0.1f, 0, 0f);
            replay = Pilot.Lengths[names[clip]];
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

        string Title()
        {
            if (Pilot.Browsing) return "Clip browser";
            switch (Pilot.Mode)
            {
                case PfMode.Off: return "Powered off";
                case PfMode.Air: return "Airborne";
                case PfMode.Dodge: return "Dodging";
                case PfMode.Busy: return "Busy";
                default: return "Ready";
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
            if (Guns.Aiming || (view.Fixed && view.Free))
            {
                var aim = view.Reticle() / s;
                GUI.Label(new Rect(aim.x - w / 2f, aim.y - 24f, w, 48f), "+", big);
            }
            if (Cursor.lockState != CursorLockMode.Locked) Banner(w, h * 0.3f, "Click to grab the mouse");
            else if (Pilot.Mode == PfMode.Off) Banner(w, h * 0.3f, "Press F to power up");
            if (Pilot.Browsing) Banner(w, h * 0.8f, $"{names[clip]}   {clip + 1} of {names.Count}   {Pilot.Lengths[names[clip]]:F2} s");

            if (hide) return;
            string bar = $"{Looks.LookName}   |   {Looks.SkinName}   |   {Guns.Mount}   |   {view.ShotName}" + ((Guns.Mount & PfMount.Racks) != 0 ? $"   |   {Guns.Missiles}" : "");
            float barWidth = Mathf.Max(PanelWidth, body.CalcSize(new GUIContent(bar)).x + 30f);
            Fill(new Rect(20f, 20f, barWidth, 44f), Back);
            GUI.Label(new Rect(34f, 20f, barWidth, 44f), bar, body);

            var keys = Pilot.Browsing ? Browser : Pilot.Mode == PfMode.Off ? Off : Ground;
            float height = 56f + keys.Length * Row + 50f;
            float y = h - height - 20f;
            Fill(new Rect(20f, y, PanelWidth, height), Back);
            Fill(new Rect(20f, y, 5f, height), Pink);
            GUI.Label(new Rect(38f, y + 8f, PanelWidth - 30f, 40f), Title(), head);
            y += 54f;
            foreach (var row in keys)
            {
                Fill(new Rect(38f, y + 3f, KeyWidth, Row - 6f), Cap);
                GUI.Label(new Rect(38f, y, KeyWidth, Row), row[0], key);
                GUI.Label(new Rect(38f + KeyWidth + 14f, y, PanelWidth - KeyWidth - 30f, Row), row[1], body);
                y += Row;
            }
            GUI.Label(new Rect(38f, y + 6f, PanelWidth - 30f, 36f), "G skin    1-6 look    T view    Esc mouse    F1 hide", body);
        }

        void Banner(float w, float y, string text)
        {
            float width = Mathf.Min(w - 40f, text.Length * 19f + 80f);
            Fill(new Rect((w - width) / 2f, y, width, 64f), Back);
            GUI.Label(new Rect(0f, y, w, 64f), text, big);
        }
    }
}
