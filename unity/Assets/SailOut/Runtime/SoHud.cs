using UnityEngine;

namespace SailOut
{
    // The controls, always on screen (H hides them), and what the player is driving.
    public class SoHud : MonoBehaviour
    {
        public SoDirector Director;
        GUIStyle title, body, key, panel;

        static readonly string[,] MechKeys =
        {
            { "W A S D", "walk" }, { "Shift", "hold to run; in the air: air dash" }, { "Mouse", "aim, look around" }, { "Wheel", "zoom" },
            { "Space", "jump; again in air: jet" }, { "Q / Ctrl", "ground dash" }, { "L / R mouse", "saw gun / heavy weapon (X: switch)" }, { "F", "fly on / off" }, { "V", "melee swing" }, { "G", "back gun: shell barrage" },
            { "T", "free cam" }, { "1 - 0, [ ]", "switch level" }, { "L", "toon / lit look" }, { "H", "hide controls" }, { "Esc", "menu" }, { "F2 · `", "feedback · console" }, { "K", "look lab" },
        };
        static readonly string[,] FreeKeys =
        {
            { "W A S D", "fly along the view" }, { "Q / E", "down / up" }, { "Mouse", "look around" }, { "Shift", "4x speed" },
            { "Ctrl", "slow" }, { "Wheel", "base speed" }, { "T", "back to the mech" }, { "1 - 0, [ ]", "switch level" }, { "L", "toon / lit look" }, { "H", "hide controls" }, { "Esc", "menu" }, { "F2 · `", "feedback · console" }, { "K", "look lab" },
        };

        void Styles()
        {
            if (title != null) return;

            panel = new GUIStyle { padding = new RectOffset(16, 16, 12, 12) };
            title = new GUIStyle { fontSize = 22, fontStyle = FontStyle.Bold, richText = true, normal = { textColor = Color.white } };
            body = new GUIStyle { fontSize = 15, richText = true, normal = { textColor = new Color(0.85f, 0.88f, 0.95f) } };
            key = new GUIStyle(body) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.36f, 0.95f, 1f) } };
        }

        static readonly Color PanelTint = new Color(0.04f, 0.03f, 0.08f, 0.78f);

        // The panel's backdrop is drawn from last frame's layout rect with the built-in white texture
        // (a texture of our own gets swept when a level unloads).
        readonly Rect[] rects = new Rect[3];
        void Panel(int i)
        {
            if (rects[i].width > 0) GUI.DrawTexture(rects[i], Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, PanelTint, 0, 0);
            GUILayout.BeginVertical(panel);
        }
        void EndPanel(int i)
        {
            GUILayout.EndVertical();
            if (Event.current.type == EventType.Repaint) rects[i] = GUILayoutUtility.GetLastRect();
        }

        // Short perf line under the mode (kr0 2026-11-30): fps and frame ms averaged over half a second, worst frame in it.
        float perfT, perfSum, perfWorst; int perfN; string perfText = "";
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            perfSum += dt; perfN++; perfWorst = Mathf.Max(perfWorst, dt); perfT += dt;
            if (perfT < 0.5f) return;
            float ms = 1000f * perfSum / perfN, fps = perfN / perfSum;
            string c = fps >= 55 ? "#5cf2ff" : fps >= 30 ? "#ffd640" : "#ff4f9a";
            perfText = $"<color={c}>{fps:0} fps</color>  <color=#9aa3b8>{ms:0.0} ms · worst {1000f * perfWorst:0} ms</color>";
            perfT = perfSum = perfWorst = 0; perfN = 0;
        }
        string Perf() => perfText;

        // ARMOUR (GDD Mission HUD): an outlined bar, pink when low; OVERDRIVE with its seconds while on; shown where drones are.
        void Armour()
        {
            var hp = SoHealth.Player;
            if (SoOverdrive.On && (!hp || !SoDrones.Instance)) GUILayout.Label($"<color=#ffd640>OVERDRIVE  {SoOverdrive.Left:0.0} s</color>", body);
            if (!hp || !SoDrones.Instance) return;
            GUILayout.Space(4);
            GUILayout.Label($"<color=#5cf2ff>ARMOUR</color>  <color=#d8e0f2>{Mathf.CeilToInt(hp.Hp)} / {hp.Max:0}</color>   <color=#9aa3b8>drones {SoDrones.Alive}</color>", body);
            var r = GUILayoutUtility.GetRect(340f, 16f);
            float f = Mathf.Clamp01(hp.Hp / Mathf.Max(1f, hp.Max));
            var line = f > 0.3f ? new Color(0.36f, 0.95f, 1f) : new Color(1f, 0.31f, 0.6f);
            if (Event.current.type == EventType.Repaint)
            {
                var o = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.5f); GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = line; GUI.DrawTexture(new Rect(r.x + 3f, r.y + 3f, (r.width - 6f) * f, r.height - 6f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), Texture2D.whiteTexture);
                GUI.color = o;
            }
            if (SoOverdrive.On) GUILayout.Label($"<color=#ffd640>OVERDRIVE  {SoOverdrive.Left:0.0} s</color>", body);
        }

        void OnGUI()
        {
            Styles();
            float s = Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            bool free = Director && Director.FreeCam;
            var mech = Director ? Director.Mech : null;
            var look = Director ? Director.GetComponent<SoLook>() : null;
            string mode = free ? "FREE CAM" : mech && mech.Move == SoMove.Fly ? "MECH  ·  FLYING" : mech && mech.Running ? "MECH  ·  RUNNING" : "MECH";
            GUILayout.BeginArea(new Rect(20, 20, 380, 640));
            Panel(0);
            GUILayout.Label("<color=#ffffff>Metr</color><color=#ff4f9a>0</color><color=#ffffff>niks</color>  <size=15><color=#9aa3b8>SailOut</color></size>", title);
            GUILayout.Label("<color=#ff4f9a>" + mode + "</color>" + (mech && !free ? $"   <color=#d8e0f2>{mech.SpeedNow:0.0} m/s</color>" : ""), body);
            GUILayout.Label(Perf(), body);
            Armour();
            if (Director == null || Director.ShowHelp)
            {
                GUILayout.Space(8);
                var keys = free ? FreeKeys : MechKeys;
                for (int i = 0; i < keys.GetLength(0); i++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("<color=#5cf2ff>" + keys[i, 0] + "</color>", key, GUILayout.Width(110));
                    GUILayout.Label("<color=#d8e0f2>" + keys[i, 1] + "</color>", body);
                    GUILayout.EndHorizontal();
                }
            }
            else GUILayout.Label("<color=#d8e0f2>H: show controls</color>", body);
            EndPanel(0);
            GUILayout.EndArea();
            LookBadge(look, s);
            Picker(s);
        }

        // Which look is on, top centre, always shown (kr0 2026-11-30): both names, the active one lit up, and a flash on a swap.
        bool lastToon; float flash;
        void LookBadge(SoLook look, float s)
        {
            if (!look) return;
            if (look.Toon != lastToon) { lastToon = look.Toon; flash = 1f; }
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 1.5f);
            float sw = Screen.width / s, w = 420;
            GUILayout.BeginArea(new Rect((sw - w) / 2, 20, w, 80));
            Panel(2);
            string on = flash > 0 ? "#ffffff" : "#ff4f9a";
            string lit = look.Toon ? "<color=#5d6478>LIT  pack's own</color>" : $"<color={on}><b>LIT  pack's own</b></color>";
            string toon = look.Toon ? $"<color={on}><b>TOON  Flat Kit</b></color>" : "<color=#5d6478>TOON  Flat Kit</color>";
            GUILayout.Label($"<color=#5cf2ff>LOOK</color>   {lit}   <color=#5d6478>|</color>   {toon}   <color=#9aa3b8>L</color>", body);
            EndPanel(2);
            GUILayout.EndArea();
        }

        // The level list, top right: number, name, and a note; the current one in pink.
        void Picker(float s)
        {
            var lv = Director ? Director.Levels : null;
            if (lv == null || lv.Levels.Count == 0) return;
            float w = 400f, sw = Screen.width / s;
            GUILayout.BeginArea(new Rect(sw - w - 20, 20, w, 900));
            Panel(1);
            GUILayout.Label("<color=#5cf2ff>LEVELS</color>" + (lv.Loading ? "  <color=#ff4f9a>loading...</color>" : ""), key);
            if (Director.ShowHelp || lv.Loading)
                for (int i = 0; i < lv.Levels.Count; i++)
                {
                    var l = lv.Levels[i];
                    bool on = i == lv.Current;
                    string n = i < 9 ? (i + 1).ToString() : i == 9 ? "0" : " ";
                    GUILayout.Label($"<color=#5cf2ff><b>{n}</b></color>  " + (on ? $"<color=#ff4f9a>{l.Name}</color>" : $"<color=#d8e0f2>{l.Name}</color>")
                        + (string.IsNullOrEmpty(l.Note) ? "" : $"\n     <size=12><color=#8a84a0>{l.Note}</color></size>"), body);
                }
            else if (lv.Current >= 0) GUILayout.Label($"<color=#ff4f9a>{lv.Levels[lv.Current].Name}</color>", body);
            EndPanel(1);
            GUILayout.EndArea();
        }
    }
}
