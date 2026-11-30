// SailOut: the Uplink run scene (kr0 2026-11-30): the Neon Undercity alone, the rig, and SoUplinkMission with the game's
// relay spots and Uplink terminal (Hardlight's undercity.json and generator, read only). No enemies.
// Built after the explorer scene by Metr0niks/SailOut/Build Scene, or alone with Metr0niks/SailOut/Build Uplink Scene.
using System.Linq;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoUplinkScene
    {
        public const string ScenePath = SoSceneBuilder.Root + "/Scenes/SailOutUplink.unity";

        [MenuItem("Metr0niks/SailOut/Build Uplink Scene")]
        public static string Build()
        {
            var spec = AuthoredMap.Load("undercity");
            var lv = AuthoredMap.Build(spec, UcKitShapes.Provider, AuthoredMap.MapSeed);

            var scene = EditorSceneManager.OpenScene(SoSceneBuilder.ScenePath, OpenSceneMode.Single);
            var levels = Object.FindAnyObjectByType<SoLevels>();
            var undercity = levels.Levels.FirstOrDefault(l => l.Name == "Neon Undercity");
            if (undercity == null) return "no Neon Undercity level: run Build Scene first";
            levels.Levels = new System.Collections.Generic.List<SoLevel> { undercity };

            var m = levels.gameObject.AddComponent<SoUplinkMission>();
            m.Levels = levels;
            m.Mech = Object.FindAnyObjectByType<SoMech>();
            m.Relays = spec.Relays.Select(r => new Vector3(r.X, 1 + r.Y, r.Z)).ToArray();
            m.RelayNames = spec.Relays.Select(r => "Relay " + r.Id.Replace('-', ' ')).ToArray();
            m.Terminal = lv.Extract != null ? new Vector3(lv.Extract[0], 1 + lv.Extract[1], lv.Extract[2]) : Vector3.zero;
            string dir = SoSceneBuilder.Root + "/Ads/Materials/";
            var krew = AssetDatabase.FindAssets("t:Material ASSET-107 krew", new[] { dir.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            m.KrewScreens = krew.Where(p => !p.EndsWith("_holo.mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();
            m.KrewHolos = krew.Where(p => p.EndsWith("_holo.mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();

            EditorSceneManager.SaveScene(scene, ScenePath, true);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return $"built {ScenePath}: {m.Relays.Length} relays, terminal {m.Terminal}, {m.KrewScreens.Length} Krew screens";
        }
    }
}
