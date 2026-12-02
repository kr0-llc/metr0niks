using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Builds Assets/Scenes/Metr0niks - Latest Game.unity: the scene file holds only the HlRunner, which builds the rest on Play.
    // Metr0niks > Latest Game opens it and enters Play mode.
    public static class HardlightSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/Metr0niks - Latest Game.unity";

        [MenuItem("Hardlight/Build Raid Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Hardlight").AddComponent<HlRunner>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Hardlight: saved " + ScenePath);
        }

        [MenuItem("Metr0niks/Latest Game")]
        public static void Play()
        {
            if (!System.IO.File.Exists(ScenePath)) Build();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
