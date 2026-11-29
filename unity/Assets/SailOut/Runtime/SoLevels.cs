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
    // Number keys 1-9 pick a level. Each level scene carries a "SailOut Spawn" marker (from its demo camera);
    // the mech lands on the ground below it, or flies there when nothing is below.
    public class SoLevels : MonoBehaviour
    {
        public List<SoLevel> Levels = new List<SoLevel>();
        public SoDirector Director;
        public int Current = -1;
        public bool Loading { get; private set; }
        Scene loaded;

        void Start() { if (Levels.Count > 0) Load(0); }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || Loading) return;
            for (int i = 0; i < Mathf.Min(9, Levels.Count); i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame && i != Current) { Load(i); return; }
            var mech = Director ? Director.Mech : null;
            if (mech && mech.transform.position.y < -400f) Spawn();   // fell out of the world
        }

        public void Load(int i) { StartCoroutine(Swap(i)); }

        IEnumerator Swap(int i)
        {
            Loading = true;
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            var lvl = Levels[i];
            AsyncOperation op;
#if UNITY_EDITOR
            op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(lvl.Scene, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            op = SceneManager.LoadSceneAsync(lvl.Scene, LoadSceneMode.Additive);
#endif
            yield return op;
            loaded = SceneManager.GetSceneByPath(lvl.Scene);
            if (!loaded.IsValid()) loaded = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            SceneManager.SetActiveScene(loaded);   // the level's sky, fog and ambient light
            foreach (var root in loaded.GetRootGameObjects())
            {
                foreach (var c in root.GetComponentsInChildren<Camera>(true)) c.gameObject.SetActive(false);
                foreach (var a in root.GetComponentsInChildren<AudioListener>(true)) a.enabled = false;
            }
            Current = i;
            yield return null;
            Physics.SyncTransforms();
            Spawn();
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
