using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // "Update available · Shift+F6 to restart" (kr0 2026-12-01). The Editor (SoUpdateWatch) marks Pending when SailOut code or the
    // level changes during Play; Shift+F6 (F6 alone is the Sandbox panel) asks it to stop, recompile and play again, and the mech comes back where it stood.
    public class SoUpdate : MonoBehaviour
    {
        public static bool Pending;       // set by the Editor watcher
        public static string What = "";   // what changed, short
        public const string SandboxScene = "Assets/Scenes/Metr0niks - Sandbox.unity";
        public static bool Requested;     // Shift+F6 pressed; the Editor watcher acts on it
        const string Key = "so.restart.pose";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!FindAnyObjectByType<SoDirector>()) return;   // SailOut scenes only
            Requested = false;
            var go = new GameObject("SailOut update") { hideFlags = HideFlags.HideInHierarchy };
            go.AddComponent<SoUpdate>();
        }

        float restoreAt = -1f;

        void Start() { if (PlayerPrefs.HasKey(Key)) restoreAt = Time.time + 1.5f; }   // after SoLevels spawned the mech

        void Update()
        {
            if (restoreAt > 0f && Time.time >= restoreAt)
            {
                restoreAt = -1f;
                var p = PlayerPrefs.GetString(Key).Split(',');
                PlayerPrefs.DeleteKey(Key);
                var m = FindAnyObjectByType<SoMech>();
                if (m && p.Length == 4 && float.TryParse(p[0], out var x) && float.TryParse(p[1], out var y) && float.TryParse(p[2], out var z) && float.TryParse(p[3], out var yaw))
                    m.Warp(new Vector3(x, y + 0.2f, z), yaw, false);
            }
            var k = Keyboard.current;
#if UNITY_EDITOR
            // F6 alone opens the Metr0niks Sandbox in Play mode (Editor only); Shift+F6 is restart-on-update below.
            if (k != null && k.f6Key.wasPressedThisFrame && !k.shiftKey.isPressed)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SandboxScene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                return;
            }
#endif
            if (Pending && k != null && k.f6Key.wasPressedThisFrame && k.shiftKey.isPressed && !Requested)
            {
                var m = FindAnyObjectByType<SoMech>();
                if (m)
                {
                    var t = m.transform;
                    PlayerPrefs.SetString(Key, $"{t.position.x},{t.position.y},{t.position.z},{t.eulerAngles.y}");
                    PlayerPrefs.Save();
                }
                Requested = true;
            }
        }

        void OnGUI()
        {
            if (!Pending) return;
            var sz = SoUi.Begin();
            string text = Requested ? "Restarting with the update..." : "Update available" + (string.IsNullOrEmpty(What) ? "" : " (" + What + ")") + " · Shift+F6 to restart";
            var st = SoUi.Label;
            var w = st.CalcSize(new GUIContent(text)).x + 36f;
            var r = new Rect((sz.x - w) * 0.5f, 64f, w, 34f);
            SoUi.Fill(r, SoUi.Note);
            SoUi.Fill(new Rect(r.x, r.yMax - 3f, r.width, 3f), SoUi.Pink);
            var old = st.normal.textColor; st.normal.textColor = SoUi.Ink;
            GUI.Label(new Rect(r.x + 18f, r.y + 6f, w, 26f), text, st);
            st.normal.textColor = old;
        }
    }
}
