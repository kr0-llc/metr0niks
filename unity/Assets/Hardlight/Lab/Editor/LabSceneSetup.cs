using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardlight.Lab
{
    // Builds the Showroom scene (assets and animations, no raid): Hardlight > Play Showroom. The old Lab and Foundry Lab scenes were retired
    // to unity/Archive on 2026-12-02; the Sandbox (Assets/Sandbox) hosts that testing. The scene file holds only its one app object.
    public static class LabSceneSetup
    {
        public const string ShowroomPath = "Assets/Scenes/Tools/HardlightShowroom.unity";

        [MenuItem("Hardlight/Build Showroom Scene")]
        public static void BuildShowroom()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Showroom").AddComponent<ShowroomApp>();
            EditorSceneManager.SaveScene(scene, ShowroomPath);
            Debug.Log("Hardlight Lab: saved " + ShowroomPath);
        }

        // The Ops Orbit lab scene (kr0 2026-11-23) is retired: the city map is that prototype now (GDD-D230, Runtime/CityMap; captures
        // art/hardlight/playtest/2026-11-23-ops-orbit-proto/, the code in git history).

        [MenuItem("Hardlight/Play Showroom")]
        public static void PlayShowroom() => PlayScene(ShowroomPath, BuildShowroom);

        static void PlayScene(string path, System.Action build)
        {
            if (!System.IO.File.Exists(path)) build();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
            EditorApplication.isPlaying = true;
        }
    }
}
