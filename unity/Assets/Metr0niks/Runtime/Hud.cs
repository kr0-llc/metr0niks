using System.Collections.Generic;
using Metr0niks.Sim;
using UnityEngine;
using Metr0niks.Core;

namespace Metr0niks
{
    // Immediate-mode HUD: bars, wave and scrap, the timing ring at the cursor, toasts, combat text and the
    // outcome card. Quick to change while we explore; a real UI Toolkit HUD comes once a look is chosen.
    public sealed class Hud : MonoBehaviour
    {
        struct Toast { public string Text; public Color Color; public float T; }
        struct Floater { public Vector3 Pos; public string Text; public Color Color; public float T; public bool Big; }

        public Match Match;
        public Camera Cam;
        public string LookName = "", StyleName = "";
        public Color Ink = new Color(.93f, .9f, .85f), Panel = new Color(0, 0, 0, .45f);
        public bool Paused, ShowHelp = true;
        readonly List<Toast> toasts = new List<Toast>();
        readonly List<Floater> floaters = new List<Floater>();
        string banner; float bannerT; Color bannerCol;
        string outcome;
        Texture2D white, ring;
        GUIStyle label, big, small, center;

        void Awake()
        {
            white = Texture2D.whiteTexture;
            ring = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(64, 64));
                float a = Mathf.Clamp01(1 - Mathf.Abs(d - 60) / 3.5f);
                ring.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            ring.Apply();
        }

        public void Clear() { toasts.Clear(); floaters.Clear(); banner = null; outcome = null; }

        public void OnEvent(SimEvent e)
        {
            switch (e.Kind)
            {
                case Ev.Toast: toasts.Add(new Toast { Text = e.Text, Color = Coords.C(e.Color), T = 2.6f }); if (toasts.Count > 4) toasts.RemoveAt(0); break;
                case Ev.FloatText: floaters.Add(new Floater { Pos = Coords.U(e.X, e.Y, e.Z), Text = e.Text, Color = Coords.C(e.Color), T = .9f, Big = e.Text == "PERFECT" || e.Text.StartsWith("CRUSHED") }); break;
                case Ev.MultiKill:
                    string[] names = { "", "", "DOUBLE KILL", "TRIPLE KILL", "QUADRUPLE KILL", "DEVASTATING" };
                    Banner(names[Mathf.Min(e.B, 5)], new Color(1, .62f, .11f)); break;
                case Ev.Combo: if (e.B > 1) floaters.Add(new Floater { Pos = Coords.U(e.X, e.Y, e.Z + .6f), Text = "COMBO x" + e.B, Color = new Color(1, .31f, .6f), T = 1.1f, Big = true }); break;
                case Ev.WaveStart: Banner("WAVE " + e.A + " / " + Match.WaveCount, Ink); break;
                case Ev.Outcome: outcome = e.Text; break;
            }
        }

        void Banner(string s, Color c) { banner = s; bannerT = 1.6f; bannerCol = c; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = toasts.Count - 1; i >= 0; i--) { var t = toasts[i]; t.T -= dt; if (t.T <= 0) toasts.RemoveAt(i); else toasts[i] = t; }
            for (int i = floaters.Count - 1; i >= 0; i--) { var f = floaters[i]; f.T -= dt; f.Pos += Vector3.up * dt * .9f; if (f.T <= 0) floaters.RemoveAt(i); else floaters[i] = f; }
            bannerT -= dt;
        }

        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, richText = true };
            small = new GUIStyle(label) { fontSize = 15, fontStyle = FontStyle.Normal };
            big = new GUIStyle(label) { fontSize = 54, alignment = TextAnchor.MiddleCenter };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        }

        void Rect(float x, float y, float w, float h, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), white); GUI.color = o; }

        void Bar(float x, float y, string name, float v, float max, Color c, string right)
        {
            Rect(x, y, 320, 30, Panel);
            Rect(x + 4, y + 4, 312 * Mathf.Clamp01(v / max), 22, c);
            Shadowed(new Rect(x + 10, y + 3, 300, 26), name, small, Ink);
            var r = new GUIStyle(small) { alignment = TextAnchor.UpperRight };
            Shadowed(new Rect(x + 10, y + 3, 300, 26), right, r, Ink);
        }

        void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var o = GUI.color; GUI.color = new Color(0, 0, 0, .7f * c.a); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            GUI.color = c; GUI.Label(r, s, st); GUI.color = o;
        }

        void OnGUI()
        {
            if (Match == null || Cam == null) return;
            Styles();
            float scale = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float W = Screen.width / scale, H = 1080;
            var p = Match.Players[0];
            var T = Match.T;

            // brand
            Shadowed(new Rect(28, 20, 400, 40), "<size=30>METR<color=#ff4f9a>0</color>NIKS</size>  <size=15>Unity prototype</size>", label, Ink);

            // run info
            int left = Match.Bots.Count + Match.Run.Queue.Count;
            string waveTxt = Match.State == MatchState.Drop ? "Dropping in" : "Wave " + Mathf.Max(1, Match.Run.Wave) + " / " + Match.WaveCount + "   ·   enemies " + left;
            if (Match.Run.Breather > 0) waveTxt = "Next wave in " + Match.Run.Breather.ToString("0.0") + " s";
            Shadowed(new Rect(W / 2 - 300, 20, 600, 30), waveTxt, center, Ink);
            Shadowed(new Rect(W - 330, 20, 300, 30), "<color=#f2c230>■</color> scrap " + Match.Run.Scrap + "    kills " + Match.Run.Kills, new GUIStyle(label) { alignment = TextAnchor.UpperRight }, Ink);
            if (p.Combo > 1) Shadowed(new Rect(W - 330, 52, 300, 30), "<color=#ff4f9a>COMBO x" + p.Combo + "</color>", new GUIStyle(label) { alignment = TextAnchor.UpperRight }, Ink);

            // bars
            float bx = 28, by = H - 170;
            Bar(bx, by, "ARMOR", p.Hp, p.MaxHp, new Color(.88f, .44f, .17f), Mathf.CeilToInt(Mathf.Max(0, p.Hp)) + " / " + p.MaxHp);
            Bar(bx, by + 36, p.Over > 0 ? "HEAT  LOCKED" : "HEAT", p.Heat, 100, p.Over > 0 ? new Color(1, .25f, .2f) : Color.Lerp(new Color(.95f, .76f, .19f), new Color(1, .35f, .2f), p.Heat / 100f), p.Over > 0 ? p.Over.ToString("0.0") + " s" : Mathf.RoundToInt(p.Heat) + "");
            Bar(bx, by + 72, "PILE-BUNKER  (right mouse)", p.Atb, T.AtbFill, p.Atb >= T.AtbFill ? new Color(.25f, .84f, .91f) : new Color(.25f, .5f, .6f), p.Retract > 0 ? "retracting" : p.Atb >= T.AtbFill ? "READY" : Mathf.RoundToInt(p.Atb / T.AtbFill * 100) + "%");
            Bar(bx, by + 108, "MORTAR  (Q)", T.MortarEvery - p.Sq, T.MortarEvery, p.Sq <= 0 ? new Color(.5f, .86f, .42f) : new Color(.3f, .45f, .3f), p.Sq <= 0 ? "READY" : p.Sq.ToString("0.0") + " s");
            if (p.Oc > 0) Shadowed(new Rect(bx + 330, by + 72, 200, 30), "<color=#3fd6e8>OVERCLOCK " + p.Oc.ToString("0") + "s</color>", small, Ink);

            // timing ring at the cursor
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue(); mp.y = Screen.height - mp.y; mp /= scale;
                if (p.Ring >= 0)
                {
                    float rr = Match.RingR(p.Ring) * 1.6f, tr = T.RingTarget * 1.6f;
                    var g = Match.GradeRing(p.Ring);
                    var o = GUI.color;
                    GUI.color = new Color(1, 1, 1, .5f); GUI.DrawTexture(new Rect(mp.x - tr, mp.y - tr, tr * 2, tr * 2), ring);
                    GUI.color = g == Grade.Perfect ? new Color(.95f, .76f, .19f) : g == Grade.Good ? new Color(.5f, .86f, .42f) : new Color(1, .35f, .29f);
                    GUI.DrawTexture(new Rect(mp.x - rr, mp.y - rr, rr * 2, rr * 2), ring);
                    GUI.color = o;
                }
                else
                {
                    float hr = 22; var o = GUI.color;
                    GUI.color = p.Atb >= T.AtbFill ? new Color(.25f, .84f, .91f, .9f) : new Color(1, 1, 1, .35f);
                    GUI.DrawTexture(new Rect(mp.x - hr, mp.y - hr, hr * 2, hr * 2), ring); GUI.color = o;
                }
            }

            // combat text
            foreach (var f in floaters)
            {
                var sp = Cam.WorldToScreenPoint(f.Pos); if (sp.z < 0) continue;
                var c = f.Color; c.a = Mathf.Clamp01(f.T * 2);
                var st = f.Big ? new GUIStyle(center) { fontSize = 30 } : new GUIStyle(center) { fontSize = 18 };
                Shadowed(new Rect(sp.x / scale - 150, (Screen.height - sp.y) / scale - 20, 300, 40), f.Text, st, c);
            }

            // toasts
            for (int i = 0; i < toasts.Count; i++)
            {
                var t = toasts[i]; var c = t.Color; c.a = Mathf.Clamp01(t.T);
                Shadowed(new Rect(W / 2 - 400, 64 + i * 30, 800, 30), t.Text, center, c);
            }

            if (bannerT > 0 && banner != null)
            {
                var c = bannerCol; c.a = Mathf.Clamp01(bannerT);
                Shadowed(new Rect(0, H * .3f, W, 80), banner, big, c);
            }

            // look and help
            var rs = new GUIStyle(small) { alignment = TextAnchor.LowerRight };
            Shadowed(new Rect(W - 760, H - 120, 730, 100),
                "<b>Look: " + LookName + "</b>   ·   <b>Mechs: " + StyleName + "</b>\n" +
                (ShowHelp ? "WASD move · mouse aim · left fire · right hold+release pile-bunker · Space dash · Q mortar\n1-5 looks · Tab mech style · F9 autopilot · Enter new match · P pause · H hide help" : "H help"),
                rs, Ink);

            if (outcome != null)
            {
                Rect(0, 0, W, H, new Color(0, 0, 0, .45f));
                Shadowed(new Rect(0, H * .38f, W, 80), Match.State == MatchState.Extracted ? "EXTRACTED" : "DESTROYED", big, Match.State == MatchState.Extracted ? new Color(.5f, .86f, .42f) : new Color(1, .35f, .29f));
                Shadowed(new Rect(0, H * .38f + 80, W, 40), outcome + "   Enter: new match", center, Ink);
            }
            if (Paused) Shadowed(new Rect(0, H * .45f, W, 80), "PAUSED", big, Ink);
        }
    }
}
