using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Metr0niks.MetroLab.Levels
{
    // The scene's one object (TDD-D33, metrolab-tdd.md section 6). It loads whole levels one at a time: Hardlight's own district
    // (the default), the FrameMech sandbox and the procedural city. P opens the picker. A swap destroys the level's root, waits
    // one frame (so HlRunner.OnDestroy and the camera teardown finish), then builds the next. The host owns what every level
    // shares: the fly camera keys (WASD in MetroCamera; 1 to 5 here), the 6.5 m marker (M), the seed keys ([ ] R) and the overlays.
    public sealed class MetroLevelHost : MonoBehaviour
    {
        public const int Hardlight = 0, Sandbox = 1, City = 2, Showcase = 3;
        public static readonly string[] Names = { "Hardlight level", "FrameMech sandbox", "Procedural city", "Showcase Street" };
        public const int DefaultLevel = Hardlight;   // loads on Play (kr0, 2026-11-07)

        public VolumeProfile InkVolume;              // Rendering/InkVolume.asset, for the city's bloom
        public GameObject SandboxPrefab;             // Levels/FrameSandbox.prefab, baked from FrameMechPrototype

        public IMetroLevel[] Levels { get; private set; }
        public IMetroLevel Current { get; private set; }
        public int Index { get; private set; } = -1;
        public Camera SceneCamera { get; private set; }
        public Light SceneMoon { get; private set; }
        public LevelOverlays Overlays { get; private set; }
        public GameObject Marker { get; private set; }
        public bool Busy => co != null;
        public bool Ready => co == null && Current != null && Current.Ready;
        public bool PickerOpen, PanelOpen;
        public event Action<IMetroLevel> LevelReady;
        public int Swaps { get; private set; }
        public bool MarkerOn { get; private set; }          // dropped: it stays through swaps and is re-grounded per level
        public bool CardVisible => co != null;              // the loading card is up while a swap runs
        public int CardFrames { get; private set; }         // rendered frames that showed the card, counted in OnGUI
        public int CardFramesAtBuild { get; private set; }  // how many of them came before the last Build began
        public const float MaxDrop = 60f;                   // farthest ground hit along the ray the marker is dropped on
        public bool Failed { get; private set; }            // the last build threw: the footer says so

        Transform levelRoot; Coroutine co; int want = -1; bool announced, replaceMarker; int pick;
        float savedVolume = 1;
        string info = ""; float infoAt; string headText = "", keysText = "", cardText = ""; int textState = -1;
        public string HeadText => headText; static GUIStyle footer, cardTitle, cardLine; bool needUnload;

        void Awake()
        {
            var cam = FindAnyObjectByType<Camera>();
            SceneCamera = cam;
            if (cam != null)
            {
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();   // the scene camera had none
                if (cam.GetComponent<MetroCamera>() == null) cam.gameObject.AddComponent<MetroCamera>();
            }
            SceneMoon = FindAnyObjectByType<Light>();
            Levels = new IMetroLevel[] { new HardlightLevel(this), new FrameSandboxLevel(this), new CityLevel(this), new ShowcaseLevel(this) };
            Marker = LevelMarker.Build(); Marker.transform.SetParent(transform, false); Marker.SetActive(false);
            Overlays = gameObject.AddComponent<LevelOverlays>();
            MetroLabFeedback.Ensure(gameObject, null, () => Index >= 0 && Index < Names.Length ? Names[Index] : "");   // F2: the shared feedback modal (the panel is F3)
            savedVolume = AudioListener.volume;
        }

        void Start() { if (Current == null && co == null && want < 0) Load(DefaultLevel); }

        // Asks for a level. Safe to call while a swap runs: the latest request wins.
        public void Load(int index)
        {
            if (index < 0 || index >= Levels.Length) throw new ArgumentOutOfRangeException(nameof(index));
            want = index; pick = index;
            if (co == null) co = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            while (true)
            {
                bool had = Current != null || levelRoot != null || needUnload; needUnload = false;
                int cardAtStart = CardFrames;
                if (Current != null) { Current.Teardown(); Current = null; }
                announced = false; replaceMarker = false; Index = -1;
                if (Marker != null) Marker.SetActive(false);
                Overlays.Show(null);                                  // the old bounds must not stay up during the swap
                if (levelRoot != null) { Destroy(levelRoot.gameObject); levelRoot = null; }
                yield return null;   // the old root's OnDestroy and camera teardown finish before the next level exists
                if (had) yield return Resources.UnloadUnusedAssets();   // destroying GameObjects does not free runtime meshes, materials and profiles
                // The loading card must be rendered at least once before a long build (Hardlight's takes about 2.6 s): wait for a Repaint, or a few frames headless.
                for (int w = 0; w < 6 && CardFrames == cardAtStart; w++) yield return null;
                CardFramesAtBuild = CardFrames - cardAtStart;
                int target = want; Failed = false;
                levelRoot = new GameObject("level " + Names[target]).transform;
                levelRoot.SetParent(transform, false);
                ResetRig();
                try { Levels[target].Build(levelRoot); Current = Levels[target]; Index = target; Swaps++; }
                catch (Exception e)
                {
                    // A failed build must not leave a half-built level behind (a live HlRunner with its own camera and listener).
                    Debug.LogException(e);
                    Current = null;
                    try { Levels[target].Teardown(); } catch (Exception e2) { Debug.LogException(e2); }
                    Destroy(levelRoot.gameObject); levelRoot = null;
                    ResetRig(); Failed = true; needUnload = true;
                }
                if (want == target) break;
            }
            co = null;
        }

        // Back to a neutral rig before a level sets its own: the scene camera on, the moon on, defaults.
        void ResetRig()
        {
            AudioListener.volume = savedVolume;
            if (SceneCamera != null)
            {
                SceneCamera.gameObject.SetActive(true);
                SceneCamera.nearClipPlane = .3f; SceneCamera.farClipPlane = 1000; SceneCamera.fieldOfView = 60;
                SceneCamera.clearFlags = CameraClearFlags.SolidColor;
                SceneCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            }
            if (SceneMoon != null) SceneMoon.gameObject.SetActive(true);
        }

        // What a level asks of the scene's own camera and moon.
        public void UseSceneRig(bool camera, bool moon)
        {
            if (SceneCamera != null) SceneCamera.gameObject.SetActive(camera);
            if (SceneMoon != null) SceneMoon.gameObject.SetActive(moon);
        }

        void OnDestroy() { AudioListener.volume = savedVolume; }

        void Update()
        {
            var lv = Current;
            if (lv != null && !announced && lv.Ready)
            {
                announced = true;
                Overlays.Show(lv);
                if (MarkerOn) { if (lv is ShowcaseLevel) replaceMarker = true; else PlaceMarker(lv); }   // dropped earlier: stand it on this level's ground; Showcase after its first Frame (it moves the camera there, GF-5), the others at once as before
                LevelReady?.Invoke(lv);
            }
            if (lv != null && lv.Ready)
            {
                lv.Frame();
                if (replaceMarker) { replaceMarker = false; PlaceMarker(lv); }
                if (Time.unscaledTime - infoAt > .25f) { infoAt = Time.unscaledTime; info = lv.Info; textState = -1; }   // not per OnGUI call
            }
            RefreshText();
            var kb = Keyboard.current;
            if (kb == null || GUIUtility.keyboardControl != 0) return;   // not while typing in a panel
            if (kb.pKey.wasPressedThisFrame) PickerOpen = !PickerOpen;
            if (PickerOpen)
            {
                if (kb.downArrowKey.wasPressedThisFrame) pick = (pick + 1) % Levels.Length;
                if (kb.upArrowKey.wasPressedThisFrame) pick = (pick + Levels.Length - 1) % Levels.Length;
                if (kb.enterKey.wasPressedThisFrame) { Load(pick); PickerOpen = false; }
            }
            else if (lv != null && lv.Ready)
            {
                for (int k = 0; k < 5; k++) if (kb[(Key)((int)Key.Digit1 + k)].wasPressedThisFrame) lv.Shot(k);
                if (kb.mKey.wasPressedThisFrame) { if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) HideMarker(); else DropMarker(); }
                if (lv.HasSeed)
                {
                    if (kb.rKey.wasPressedThisFrame) lv.SetSeed(UnityEngine.Random.Range(1, 100000));
                    if (kb.leftBracketKey.wasPressedThisFrame) lv.SetSeed(lv.Seed - 1);
                    if (kb.rightBracketKey.wasPressedThisFrame) lv.SetSeed(lv.Seed + 1);
                }
                if (!lv.OwnsPanelKey && kb.f3Key.wasPressedThisFrame) PanelOpen = !PanelOpen;
            }
        }

        // The footer and card strings are built here, when something they show changes, not by concatenation in every OnGUI event.
        void RefreshText()
        {
            var lv = Current;
            int state = (Busy ? 1 : 0) | (Failed ? 2 : 0) | ((Index + 1) << 2) | (Mathf.Max(0, want) << 6) | ((lv != null && lv.Ready ? 1 : 0) << 9);
            if (state == textState) return;
            textState = state;
            int w = Mathf.Max(0, want);
            cardText = "Loading " + Names[w] + "...";
            headText = Busy ? "" : lv == null ? (Failed ? "Failed to load " + Names[w] + ": see the Console" : "") : Names[Index] + (lv.Ready ? "" : " (building...)") + (info.Length > 0 ? "   " + info : "");
            keysText = (lv != null && !Busy ? "Shots: " + lv.Keys + "   |   " : "") + "P levels   M drop 6.5 m marker, Shift+M hide";
        }

        // M: drop the 6.5 m marker where the screen centre meets the level's ground. It stays put while you fly; M again moves it.
        public void DropMarker()
        {
            var lv = Current;
            if (lv == null || !lv.Ready || lv.Cam == null) return;
            MarkerOn = true; PlaceMarker(lv);
        }

        // Shift+M: hide it (and it stays hidden through swaps).
        public void HideMarker() { MarkerOn = false; if (Marker != null) Marker.SetActive(false); }

        // Where the camera points; looking at the sky, the ground 40 m ahead of it. Facing the camera.
        void PlaceMarker(IMetroLevel lv)
        {
            if (Marker == null || lv.Cam == null) return;
            var t = lv.Cam.transform;
            // The ground under the crosshair, if it is 15 to 60 m away along the ray; a grazing ray that lands far off (200 m at eye level, GF-1)
            // drops it on the ground 40 m ahead instead. A hit nearer than 15 m is kept: pointing at your feet is deliberate.
            if (!lv.Ground(new Ray(t.position, t.forward), out var at) || (at - t.position).sqrMagnitude > MaxDrop * MaxDrop)
            {
                var ahead = t.position + new Vector3(t.forward.x, 0, t.forward.z).normalized * 40f;
                if (!lv.Ground(new Ray(new Vector3(ahead.x, 500f, ahead.z), Vector3.down), out at)) { Marker.SetActive(false); return; }
            }
            Marker.transform.SetPositionAndRotation(at, Quaternion.Euler(0, t.eulerAngles.y + 180, 0));
            Marker.SetActive(true);
        }

        void OnGUI()
        {
            float k = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * k);
            float W = Screen.width / k, H = Screen.height / k;
            var lv = Current;
            if (footer == null)
            {
                footer = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
                cardTitle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
                cardLine = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            }
            if (Busy)
            {
                if (Event.current.type == EventType.Repaint) CardFrames++;
                int w = Mathf.Max(0, want);
                GUI.Box(new Rect(W / 2 - 200, H / 2 - 55, 400, 110), GUIContent.none);
                GUI.Label(new Rect(W / 2 - 200, H / 2 - 40, 400, 40), cardText, cardTitle);
                GUI.Label(new Rect(W / 2 - 200, H / 2 + 4, 400, 30), w == Hardlight ? "builds the real district, about 3 s" : "one moment", cardLine);
            }
            GUI.Label(new Rect(W / 2 - 500, H - 46, 1000, 22), headText, footer);
            GUI.Label(new Rect(W / 2 - 500, H - 26, 1000, 22), keysText, footer);
            if (PickerOpen)
            {
                GUILayout.BeginArea(new Rect(W / 2 - 150, H / 2 - 110, 300, 220), GUI.skin.box);
                GUILayout.Label("Levels  (click, or Up/Down and Enter)");
                for (int i = 0; i < Names.Length; i++)
                    if (GUILayout.Button((i == pick ? "> " : "  ") + Names[i] + (i == Index ? "   (loaded)" : ""), GUILayout.Height(30))) { Load(i); PickerOpen = false; }
                GUILayout.EndArea();
            }
            if (PanelOpen && lv != null && lv.Ready && !lv.OwnsPanelKey)
            {
                GUILayout.BeginArea(new Rect(W - 330, 10, 320, 300), GUI.skin.box);
                GUILayout.Label(Names[Index] + "  (F3 hide)");
                lv.Panel();
                Overlays.Panel();
                GUILayout.EndArea();
            }
        }
    }
}
