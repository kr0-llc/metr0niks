using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardlight.Lab
{
    // Moves between the two lab scenes (the Lab arena and the Showroom). In the Editor a scene loads by its path (the lab does not put them in Build Settings);
    // in a player build a scene loads by name only if it was added to the build, otherwise Load says no.
    public static class LabScenes
    {
        public const string Showroom = "Assets/Scenes/HardlightShowroom.unity", Lab = "Assets/Scenes/HardlightLab.unity";
        public const string Sandbox = Lab;   // the old name the Showroom still uses (its F10 into the Lab)

        public static bool Load(string path)
        {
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
