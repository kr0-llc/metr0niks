using UnityEditor;
using UnityEditor.SceneManagement;

namespace SailOut.EditorTools
{
    // One click to play SailOut (kr0 2026-12-01): opens the scene (asking to save the open one first) and enters Play.
    public static class SoPlay
    {
        [MenuItem("Metr0niks/SailOut/Play SailOutLab", false, 0)]
        static void Lab() => Play(SoSceneBuilder.ScenePath);

        [MenuItem("Metr0niks/SailOut/Play SailOut Uplink", false, 1)]
        static void Uplink() => Play(SoUplinkScene.ScenePath);

        static void Play(string path)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
    }
}
