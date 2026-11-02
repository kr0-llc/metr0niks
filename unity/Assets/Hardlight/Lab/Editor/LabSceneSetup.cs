using Hardlight.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardlight.Lab
{
    // Builds Assets/Scenes/HardlightLab.unity: the raid's HlRunner (no title card, no loop) plus the LabPanel.
    // Hardlight > Play Lab opens it and enters Play mode.
    public static class LabSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/HardlightLab.unity";

        [MenuItem("Hardlight/Build Lab Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var runner = new GameObject("Hardlight").AddComponent<HlRunner>();
            runner.SkipTitle = true; runner.LoopMode = false;
            new GameObject("Lab").AddComponent<LabPanel>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Hardlight Lab: saved " + ScenePath);
        }

        [MenuItem("Hardlight/Play Lab")]
        public static void Play()
        {
            if (!System.IO.File.Exists(ScenePath)) Build();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
