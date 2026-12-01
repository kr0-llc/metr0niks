using Hardlight.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardlight.Lab
{
    // Builds Assets/Scenes/Foundry2.unity (TDD-D58, plan task S1): the Lab's pattern, one HlRunner and one FoundryLevelApp object, the rest built on Play.
    // Hardlight > Play Foundry 2 opens it and presses Play.
    public static class FoundrySceneSetup
    {
        public const string ScenePath = "Assets/Scenes/Foundry2.unity";

        [MenuItem("Hardlight/Build Foundry 2 Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var runner = new GameObject("Hardlight").AddComponent<HlRunner>();
            runner.SkipTitle = true; runner.LoopMode = false;
            new GameObject("Foundry2").AddComponent<FoundryLevelApp>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Foundry level: saved " + ScenePath);
        }

        [MenuItem("Hardlight/Play Foundry 2")]
        public static void Play()
        {
            if (!System.IO.File.Exists(ScenePath)) Build();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
