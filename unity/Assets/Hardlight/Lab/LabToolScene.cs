using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hardlight.Lab
{
    // kr0 reports e1338679 and 37297ba7 (2026-12-09): "while running sandbox and switch to kitbash preview or anything else, I need to be able to
    // open the panel and return to sandbox", and a fly camera in the Kitbash Preview. A scene the Sandbox opened (a tool scene, a SailOut level,
    // the game) and the Kitbash Preview however it was opened get this object: F6 (the Sandbox's panel key) opens a small panel with Back to
    // Sandbox, and the Kitbash Preview's camera flies (LabFlyCam). The Sandbox scene itself and the Showroom (it has its own Sandbox button,
    // F6 and F10) get none. Play mode only; nothing is saved in a scene.
    public sealed class LabToolScene : MonoBehaviour
    {
        public const string KitbashPreview = "KitbashPreview";
        public const Key PanelKey = Key.F6;
        /// The play session passed through the Sandbox (LabScenes.Load sets it when it leaves the Sandbox scene).
        public static bool FromSandbox;

        public bool PanelOpen { get; private set; }
        LabFlyCam fly; string status = "";
        CursorLockMode lockWas; bool visibleWas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { FromSandbox = false; SceneManager.sceneLoaded -= OnLoaded; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
            OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);   // the first scene loaded before this hook
        }

        /// Which scenes get the panel: the Kitbash Preview always, any other scene once the session came from the Sandbox, never the Sandbox itself.
        public static bool Wants(string scenePath, string sceneName, bool fromSandbox, bool hasOwnSandboxKey)
        {
            if (scenePath == LabScenes.Sandbox || hasOwnSandboxKey) return false;
            return sceneName == KitbashPreview || fromSandbox;
        }

        static void OnLoaded(Scene s, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || !s.IsValid()) return;
            if (!Wants(s.path, s.name, FromSandbox, FindAnyObjectByType<ShowroomApp>() != null)) return;
            var go = new GameObject("Sandbox return (F6)");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<LabToolScene>();
        }

        void Start()
        {
            if (gameObject.scene.name != KitbashPreview) return;
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<LabFlyCam>() == null) fly = cam.gameObject.AddComponent<LabFlyCam>();
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k[PanelKey].wasPressedThisFrame && !k.shiftKey.isPressed) SetPanel(!PanelOpen);
            else if (PanelOpen && k.escapeKey.wasPressedThisFrame) SetPanel(false);
            else if (PanelOpen && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Back();
            if (fly != null) fly.Blocked = PanelOpen;
        }

        void SetPanel(bool open)
        {
            if (open == PanelOpen) return;
            PanelOpen = open;
            if (open) { lockWas = Cursor.lockState; visibleWas = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else { Cursor.lockState = lockWas; Cursor.visible = visibleWas; }
        }

        void Back()
        {
            status = LabScenes.Load(LabScenes.Sandbox) ? "Loading the Sandbox" : "The Sandbox scene is missing: run Metr0niks > Build Sandbox Scene";
        }

        void OnDisable() { if (PanelOpen) SetPanel(false); }

        void OnGUI()
        {
            LabUi.Begin(out float w, out float h);
            GUI.depth = -50;
            string keys = fly != null ? "F6 panel · hold right mouse: look · WASD fly · Q/E down/up · Shift fast · wheel speed · Home overview" : "F6 panel (back to the Sandbox)";
            if (!PanelOpen)
            {
                GUI.Label(new Rect(0, h - 28, w, 28), keys, LabUi.Help);
                return;
            }
            const float pw = 380f, ph = 190f;
            GUILayout.BeginArea(new Rect((w - pw) * 0.5f, (h - ph) * 0.4f, pw, ph), GUI.skin.box);
            GUILayout.Label("SANDBOX", LabUi.Heading);
            GUILayout.Label("This is " + gameObject.scene.name + ". Go back to the Sandbox scene (the map, mission, alert and tuning you left are kept).", LabUi.Small);
            if (GUILayout.Button("Back to Sandbox (Enter)", GUILayout.Height(34))) Back();
            if (GUILayout.Button("Close (F6 or Esc)", GUILayout.Height(28))) SetPanel(false);
            if (status.Length > 0) GUILayout.Label(status, LabUi.Small);
            GUILayout.EndArea();
        }
    }
}
