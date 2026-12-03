using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SailOut
{
    [Serializable]
    public class SoLevel
    {
        public string Name;
        public string Scene;   // asset path, loaded additively
        public string Note;    // one line under the name in the picker
    }

    // Keeps the mech, cameras and post in this scene and swaps whole levels in and out under them.
    // Number keys 1-9 and 0 pick a level, [ and ] step through them all. Each level scene carries a "SailOut Spawn" marker (from its demo camera);
    // the mech lands on the ground below it, or flies there when nothing is below.
    public class SoLevels : MonoBehaviour
    {
        public List<SoLevel> Levels = new List<SoLevel>();
        public SoDirector Director;
        public int Current = -1;
        public bool Loading { get; private set; }
        Scene loaded;

        public const string SandboxLevelKey = "metr0niks.sandbox.sailoutLevel";

        void Start()
        {
#if UNITY_EDITOR
            // Level scenes are built per checkout and gitignored (Assets/SailOut/Levels): drop the ones this checkout lacks, so a key or the
            // Sandbox never lands on a missing scene (LoadSceneInPlayMode throws on one and the Lab stays empty).
            var missing = Levels.FindAll(l => string.IsNullOrEmpty(l.Scene) || !System.IO.File.Exists(l.Scene));
            if (missing.Count > 0)
            {
                Levels.RemoveAll(l => missing.Contains(l));
                Debug.LogWarning($"[SailOut] {missing.Count} level scene(s) not built in this checkout, left out: " + string.Join(", ", missing.ConvertAll(l => l.Name)));
            }
#endif
            if (Levels.Count == 0) { Debug.LogWarning("[SailOut] no level scene is built in this checkout"); return; }
            int first = 0;
#if UNITY_EDITOR
            // The Metr0niks Sandbox picks a SailOut level by name before it opens this scene (Editor only).
            string want = UnityEditor.SessionState.GetString(SandboxLevelKey, "");
            if (want.Length > 0)
            {
                UnityEditor.SessionState.EraseString(SandboxLevelKey);
                int i = Levels.FindIndex(l => l.Name == want);
                if (i >= 0) first = i;
                else Debug.LogWarning($"[SailOut] the Sandbox asked for {want}, which is not built here: opening {Levels[0].Name}");
            }
#endif
            Load(first);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || Loading || SoInput.Blocked) return;
            for (int i = 0; i < Mathf.Min(10, Levels.Count); i++)
                if (k[i == 9 ? Key.Digit0 : Key.Digit1 + i].wasPressedThisFrame && i != Current) { Load(i); return; }
            if (k.rightBracketKey.wasPressedThisFrame) { Load((Current + 1) % Levels.Count); return; }
            if (k.leftBracketKey.wasPressedThisFrame) { Load((Current - 1 + Levels.Count) % Levels.Count); return; }
            var mech = Director ? Director.Mech : null;
            if (mech && mech.transform.position.y < -400f) Spawn();   // fell out of the world
        }

        public void Load(int i) { if (!Loading) { Loading = true; StartCoroutine(Swap(i)); } }

        IEnumerator Swap(int i)
        {
            Loading = true;
            // Default background loading integrates a few ms a frame: the big demos took minutes. Load flat out, the screen is a loading card anyway.
            var priority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.High;
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            var lvl = Levels[i];
            LightmapSettings.lightmaps = new LightmapData[0];   // lifted sections (SoBakedLight) append their own on load
            // A plain load (done at the end of the frame) rather than async: async loads of the big Gallery scenes
            // stalled in Play mode, and the HUD shows "loading..." for that frame anyway.
#if UNITY_EDITOR
            loaded = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(lvl.Scene, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            SceneManager.LoadScene(lvl.Scene, LoadSceneMode.Additive);
            loaded = SceneManager.GetSceneByPath(lvl.Scene);
#endif
            float until = Time.realtimeSinceStartup + 300f;
            while (!loaded.isLoaded && Time.realtimeSinceStartup < until) yield return null;
            if (!loaded.isLoaded)
            {
                Debug.LogWarning($"[SailOut] {lvl.Name} did not load in 5 minutes");
                Application.backgroundLoadingPriority = priority;
                Loading = false;
                yield break;
            }
            SceneManager.SetActiveScene(loaded);   // the level's sky, fog and ambient light
            foreach (var root in loaded.GetRootGameObjects())
            {
                foreach (var c in root.GetComponentsInChildren<Camera>(true)) c.gameObject.SetActive(false);
                foreach (var a in root.GetComponentsInChildren<AudioListener>(true)) a.enabled = false;
            }
            Current = i;
            yield return null;
            var look = GetComponent<SoLook>();
            if (look) look.Set(look.Toon);
            Physics.SyncTransforms();
            Spawn();
            Application.backgroundLoadingPriority = priority;
            Loading = false;
        }

        public void Spawn()
        {
            Transform marker = null;
            if (loaded.IsValid())
                foreach (var root in loaded.GetRootGameObjects())
                    if (root.name == "SailOut Spawn") { marker = root.transform; break; }
            Vector3 at = marker ? marker.position : Vector3.zero;
            float yaw = marker ? marker.eulerAngles.y : 0f;
            var mech = Director ? Director.Mech : null;
            if (mech)
            {
                bool ground = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 200f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                mech.Warp(ground ? hit.point + Vector3.up * 0.1f : at, yaw, !ground);
            }
            if (Director)
            {
                if (Director.Chase) { Director.Chase.Yaw = yaw; Director.Chase.Pitch = 12f; }
                if (Director.Free)
                {
                    Director.Free.transform.SetPositionAndRotation(at + Vector3.up * 8f - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 16f, Quaternion.Euler(12f, yaw, 0f));
                    Director.Free.From(Director.Free.transform);
                }
            }
        }
    }
}
