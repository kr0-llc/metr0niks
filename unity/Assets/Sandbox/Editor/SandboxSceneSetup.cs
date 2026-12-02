using Hardlight.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Metr0niks.Sandbox
{
    // Builds Assets/Scenes/Metr0niks - Sandbox.unity: one HlRunner object and one SandboxApp object (the Lab's pattern); the world is built on Play.
    // Not in Build Settings: dev only. Metr0niks > Sandbox opens it and presses Play.
    public static class SandboxSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/Metr0niks - Sandbox.unity";

        [MenuItem("Metr0niks/Build Sandbox Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var runner = new GameObject("Hardlight").AddComponent<HlRunner>();
            runner.SkipTitle = true; runner.LoopMode = false;
            new GameObject("Sandbox").AddComponent<SandboxApp>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Sandbox: saved " + ScenePath);
        }

        [MenuItem("Metr0niks/Sandbox")]
        public static void Play()
        {
            if (!System.IO.File.Exists(ScenePath)) Build();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
