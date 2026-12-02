using Hardlight.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardlight.Lab
{
    // Builds Assets/Scenes/FoundryLab.unity (TDD-D58, plan task S1): the Lab's pattern, one HlRunner and one FoundryLabApp object, the rest built on Play.
    // Hardlight > Play FoundryLab opens it and presses Play.
    public static class FoundrySceneSetup
    {
        public const string ScenePath = "Assets/Scenes/FoundryLab.unity";

        [MenuItem("Hardlight/Build FoundryLab Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var runner = new GameObject("Hardlight").AddComponent<HlRunner>();
            runner.SkipTitle = true; runner.LoopMode = false;
            new GameObject("FoundryLab").AddComponent<FoundryLabApp>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Foundry level: saved " + ScenePath);
        }

        [MenuItem("Hardlight/Play FoundryLab")]
        public static void Play()
        {
            if (!System.IO.File.Exists(ScenePath)) Build();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
