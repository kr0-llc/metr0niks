using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Metr0niks.MetroLab.Levels.Editor
{
    // Metr0niks > MetroLab > Bake Frame Sandbox. Copies the test range of FrameMechPrototype (Range, Crate 1 to 8, Sun) into
    // Levels/FrameSandbox.prefab. The scene is opened in edit mode, where no Awake runs and the missing pack prefabs (the six
    // target mechs, the pilot's armour) are harmless; scripts are stripped from the copies. The prefab is committed, so the
    // pack is never needed to load the level. Nothing under FrameMech is touched: the scene is closed without saving.
    public static class FrameSandboxBake
    {
        public const string ScenePath = "Assets/FrameMech/Scenes/FrameMechPrototype.unity";
        public const string PrefabPath = "Assets/MetroLab/Levels/FrameSandbox.prefab";

        [MenuItem("Metr0niks/MetroLab/Bake Frame Sandbox")]
        public static void Bake()
        {
            var already = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !already.isLoaded;   // close it afterwards only if the bake opened it: unsaved edits in an open scene stay
            var scene = already.isLoaded ? already : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var root = new GameObject("FrameMech sandbox");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                int boxes = 0, crates = 0;
                foreach (var go in scene.GetRootGameObjects())
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    {
                        string n = t.name;
                        if (t.gameObject == root || t.IsChildOf(root.transform)) continue;
                        bool take = n == "Range" || n == "Sun" || (n.StartsWith("Crate ") && t.GetComponent<MeshRenderer>() != null);
                        if (!take) continue;
                        var copy = Object.Instantiate(t.gameObject);
                        copy.name = n;
                        foreach (var child in copy.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);   // a missing script reads back as null below
                        foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null) Object.DestroyImmediate(mb);   // FmTarget
                        copy.transform.SetParent(root.transform, false);
                        copy.transform.SetPositionAndRotation(t.position, t.rotation);
                        copy.transform.localScale = t.lossyScale;   // the crates' parent is the identity; lossy keeps the world size anyway
                        if (n.StartsWith("Crate ")) crates++;
                        if (n == "Range") boxes = copy.GetComponentsInChildren<MeshRenderer>(true).Length;
                    }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Object.DestroyImmediate(root);
                Debug.Log($"Metro Lab: baked {PrefabPath} ({boxes} range boxes, {crates} crates, prefab {(prefab != null ? "ok" : "FAILED")})");
            }
            finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
