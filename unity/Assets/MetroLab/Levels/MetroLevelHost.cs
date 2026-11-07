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
        public const int Hardlight = 0, Sandbox = 1, City = 2;
        public static readonly string[] Names = { "Hardlight level", "FrameMech sandbox", "Procedural city" };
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

        Transform levelRoot; Coroutine co; int want = -1; bool announced; int pick;
        float savedVolume = 1;
        string info = ""; float infoAt; static GUIStyle footer;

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
            Levels = new IMetroLevel[] { new HardlightLevel(this), new FrameSandboxLevel(this), new CityLevel(this) };
            Marker = LevelMarker.Build(); Marker.transform.SetParent(transform, false); Marker.SetActive(false);
            Overlays = gameObject.AddComponent<LevelOverlays>();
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
                bool had = Current != null || levelRoot != null;
                if (Current != null) { Current.Teardown(); Current = null; }
                announced = false; Index = -1;
                if (Marker != null) Marker.SetActive(false);
                Overlays.Show(null);                                  // the old bounds must not stay up during the swap
                if (levelRoot != null) { Destroy(levelRoot.gameObject); levelRoot = null; }
                yield return null;   // the old root's OnDestroy and camera teardown finish before the next level exists
                if (had) yield return Resources.UnloadUnusedAssets();   // destroying GameObjects does not free runtime meshes, materials and profiles
                int target = want;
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
                    ResetRig();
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
                LevelReady?.Invoke(lv);
            }
            if (lv != null && lv.Ready)
            {
                lv.Frame();
                if (Time.unscaledTime - infoAt > .25f) { infoAt = Time.unscaledTime; info = lv.Info; }   // not per OnGUI call
            }
            var kb = Keyboard.current;
            if (kb == null || GUIUtility.keyboardControl != 0) { UpdateMarker(); return; }   // not while typing in a panel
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
                if (kb.mKey.wasPressedThisFrame && Marker != null) Marker.SetActive(!Marker.activeSelf);
                if (lv.HasSeed)
                {
                    if (kb.rKey.wasPressedThisFrame) lv.SetSeed(UnityEngine.Random.Range(1, 100000));
                    if (kb.leftBracketKey.wasPressedThisFrame) lv.SetSeed(lv.Seed - 1);
                    if (kb.rightBracketKey.wasPressedThisFrame) lv.SetSeed(lv.Seed + 1);
                }
                if (!lv.OwnsPanelKey && kb.f2Key.wasPressedThisFrame) PanelOpen = !PanelOpen;
            }
            UpdateMarker();
        }

        // The marker stands where the screen centre meets the level's ground, facing the camera.
        void UpdateMarker()
        {
            var lv = Current;
            if (Marker == null || !Marker.activeSelf) return;
            if (lv == null || !lv.Ready || lv.Cam == null) { Marker.SetActive(false); return; }
            var t = lv.Cam.transform;
            if (lv.Ground(new Ray(t.position, t.forward), out var at))
            {
                Marker.transform.position = at;
                Marker.transform.rotation = Quaternion.Euler(0, t.eulerAngles.y + 180, 0);
            }
        }

        void OnGUI()
        {
            float k = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * k);
            float W = Screen.width / k, H = Screen.height / k;
            var lv = Current;
            string head = Busy || lv == null ? "Loading " + Names[Mathf.Max(0, want)] + "..." : Names[Index] + (lv.Ready ? "" : " (building...)") + (info.Length > 0 ? "   " + info : "");
            if (footer == null) footer = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            GUI.Label(new Rect(W / 2 - 300, H - 26, 600, 22), head + "   P levels, M 6.5 m marker", footer);
            if (PickerOpen)
            {
                GUILayout.BeginArea(new Rect(W / 2 - 150, H / 2 - 90, 300, 180), GUI.skin.box);
                GUILayout.Label("Levels  (click, or Up/Down and Enter)");
                for (int i = 0; i < Names.Length; i++)
                    if (GUILayout.Button((i == pick ? "> " : "  ") + Names[i] + (i == Index ? "   (loaded)" : ""), GUILayout.Height(30))) { Load(i); PickerOpen = false; }
                GUILayout.EndArea();
            }
            if (PanelOpen && lv != null && lv.Ready && !lv.OwnsPanelKey)
            {
                GUILayout.BeginArea(new Rect(W - 330, 10, 320, 300), GUI.skin.box);
                GUILayout.Label(Names[Index] + "  (F2 hide)");
                lv.Panel();
                Overlays.Panel();
                GUILayout.EndArea();
            }
        }
    }
}
