using Hardlight.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardlight.Lab
{
    // Builds the two lab scenes. Hardlight > Play Lab opens the Lab: a raid in the Arena district with the spawn tool, the frame refit and
    // the sliders (Lab redesign). Hardlight > Play Showroom opens the Showroom (assets and animations, no raid). Each scene file holds only
    // its one app object, which builds the rest on Play.
    public static class LabSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/HardlightLab.unity", ShowroomPath = "Assets/Scenes/Tools/HardlightShowroom.unity";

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

        [MenuItem("Hardlight/Play Lab")]
        public static void Play() => PlayScene(ScenePath, Build);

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
