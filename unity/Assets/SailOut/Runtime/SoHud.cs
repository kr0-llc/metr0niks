using UnityEngine;

namespace SailOut
{
    // The controls, always on screen (H hides them), and what the player is driving.
    public class SoHud : MonoBehaviour
    {
        public SoDirector Director;
        GUIStyle title, body, key, panel;
        Texture2D bg;

        static readonly string[,] MechKeys =
        {
            { "W A S D", "walk, strafe, back up" }, { "Shift", "run" }, { "Mouse", "look around" }, { "Wheel", "zoom" },
            { "Space", "jump (fly: climb)" }, { "F", "fly on / off" }, { "Ctrl", "fly: descend" }, { "Left click", "melee swing" },
            { "T", "free cam" }, { "H", "hide controls" }, { "Esc", "free the mouse (click to grab)" },
        };
        static readonly string[,] FreeKeys =
        {
            { "W A S D", "fly along the view" }, { "Q / E", "down / up" }, { "Mouse", "look around" }, { "Shift", "4x speed" },
            { "Ctrl", "slow" }, { "Wheel", "base speed" }, { "T", "back to the mech" }, { "H", "hide controls" }, { "Esc", "free the mouse (click to grab)" },
        };

        void Styles()
        {
            if (title != null) return;
            bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.04f, 0.03f, 0.08f, 0.78f)); bg.Apply();
            panel = new GUIStyle { normal = { background = bg }, padding = new RectOffset(16, 16, 12, 12) };
            title = new GUIStyle { fontSize = 22, fontStyle = FontStyle.Bold, richText = true, normal = { textColor = Color.white } };
            body = new GUIStyle { fontSize = 15, richText = true, normal = { textColor = new Color(0.85f, 0.88f, 0.95f) } };
            key = new GUIStyle(body) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.36f, 0.95f, 1f) } };
        }

        void OnGUI()
        {
            Styles();
            float s = Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            bool free = Director && Director.FreeCam;
            var mech = Director ? Director.Mech : null;
            string mode = free ? "FREE CAM" : mech && mech.Move == SoMove.Fly ? "MECH  ·  FLYING" : mech && mech.Running ? "MECH  ·  RUNNING" : "MECH";
            GUILayout.BeginArea(new Rect(20, 20, 380, 640));
            GUILayout.BeginVertical(panel);
            GUILayout.Label("Metr<color=#ff4f9a>0</color>niks  <size=15><color=#9aa3b8>SailOut</color></size>", title);
            GUILayout.Label("<color=#ff4f9a>" + mode + "</color>" + (mech && !free ? $"   {mech.SpeedNow:0.0} m/s" : ""), body);
            if (Director == null || Director.ShowHelp)
            {
                GUILayout.Space(8);
                var keys = free ? FreeKeys : MechKeys;
                for (int i = 0; i < keys.GetLength(0); i++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(keys[i, 0], key, GUILayout.Width(110));
                    GUILayout.Label(keys[i, 1], body);
                    GUILayout.EndHorizontal();
                }
            }
            else GUILayout.Label("H: show controls", body);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
