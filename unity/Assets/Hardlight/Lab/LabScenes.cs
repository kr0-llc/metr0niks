using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardlight.Lab
{
    // Moves between the Showroom and the Sandbox. In the Editor a scene loads by its path (the lab does not put them in Build Settings);
    // in a player build a scene loads by name only if it was added to the build, otherwise Load says no.
    public static class LabScenes
    {
        public const string Showroom = "Assets/Scenes/Tools/HardlightShowroom.unity", Sandbox = "Assets/Scenes/Metr0niks - Sandbox.unity";

        public static bool Load(string path)
        {
            if (SceneManager.GetActiveScene().path == Sandbox) LabToolScene.FromSandbox = true;   // the next scene gets F6 Back to Sandbox (kr0 report e1338679)
#if UNITY_EDITOR
            if (!File.Exists(path)) return false;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            return true;
#else
            string name = Path.GetFileNameWithoutExtension(path);
            if (!Application.CanStreamedLevelBeLoaded(name)) return false;
            SceneManager.LoadScene(name);
            return true;
#endif
        }
    }
}
