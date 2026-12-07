// SailOut: the Uplink run scene (kr0 2026-11-30): the Undercity alone (the rebuild when built), the rig, and SoUplinkMission with the game's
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
        const string OrbPrefab = "Assets/Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 1/Sci Fi Robots Vol 1/Orb 01/Prefabs/Orb_01.prefab";

        [MenuItem("Metr0niks/SailOut/Build Uplink Scene")]
        public static string Build()
        {
            // kr0 2026-11-30: the run always uses the latest level and everything the explorer scene has (it is a copy of
            // SailOutLab.unity, rebuilt whenever that scene or the rebuild level is). The rebuilt Undercity when it exists, else the
            // generated Neon Undercity with the game's own relay spots.
            var scene = EditorSceneManager.OpenScene(SoSceneBuilder.ScenePath, OpenSceneMode.Single);
            var levels = Object.FindAnyObjectByType<SoLevels>();
            var rebuild = levels.Levels.FirstOrDefault(l => l.Scene == SoRebuild.M1Path);
            var undercity = rebuild ?? levels.Levels.FirstOrDefault(l => l.Name == "Neon Undercity");
            if (undercity == null) return "no Undercity level: run Build Scene first";
            levels.Levels = new System.Collections.Generic.List<SoLevel> { undercity };

            var m = levels.gameObject.AddComponent<SoUplinkMission>();
            m.Levels = levels;
            m.Mech = Object.FindAnyObjectByType<SoMech>();
            SoPilotIntroWire.Wire(m);   // P-2: start on foot from a garage
            if (m.Mech) SoSpawnCatalogBuilder.Wire(m.Mech.transform.root.gameObject);   // D-1: the F4 enemy picker and `spawn`
            if (rebuild != null)
            {
                // relays across the districts built so far (beacons drop onto the street or roof under them); the terminal in the
                // avenue until the podium (M4) is built
                var spots = SoRebuild.UplinkSpots();
                m.Relays = spots.relays.Select(r => r.at).ToArray();
                m.RelayNames = spots.relays.Select(r => r.name).ToArray();
                m.Terminal = spots.terminal;

                // kr0 2026-12-01: maintenance droids (repair, overdrive) and Orb drones on the rebuilt map
                var set = SoDroidPrefab.Holder(levels.gameObject);
                set.Mech = m.Mech;
                set.Items = SoRebuild.DroidSpots().Select(d => new SoMaintDroidSet.Item
                    { Pos = d.at, Kind = d.kind == "overdrive" ? SoMaintDroid.Kind.Overdrive : SoMaintDroid.Kind.Repair, Broken = d.broken }).ToArray();
                var orb = AssetDatabase.LoadAssetAtPath<GameObject>(OrbPrefab);
                if (orb && m.Mech) SoDrones.Install(m.Mech.transform.root.gameObject, SoRebuild.DroneSpots(), orb);
                // kr0 2026-12-01 (V-2): the State vaults, bound at run time to the built "Vaults" props by name
                var vault = SoVault.Install(levels.gameObject, SoRebuild.VaultSpots());
                vault.Mission = m; vault.Mech = m.Mech;
            }
            else
            {
                var spec = AuthoredMap.Load("undercity");
                var lv = AuthoredMap.Build(spec, UcKitShapes.Provider, AuthoredMap.MapSeed);
                m.Relays = spec.Relays.Select(r => new Vector3(r.X, 1 + r.Y, r.Z)).ToArray();
                m.RelayNames = spec.Relays.Select(r => "Relay " + r.Id.Replace('-', ' ')).ToArray();
                m.Terminal = lv.Extract != null ? new Vector3(lv.Extract[0], 1 + lv.Extract[1], lv.Extract[2]) : Vector3.zero;
            }
            string dir = SoSceneBuilder.Root + "/Ads/Materials/";
            var krew = AssetDatabase.FindAssets("t:Material ASSET-107 krew", new[] { dir.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            m.KrewScreens = krew.Where(p => !p.EndsWith("_holo.mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();
            m.KrewHolos = krew.Where(p => p.EndsWith("_holo.mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();

            m.JuggernautPrefab = BossPrefab();   // U-1: the boss's body, by asset path
            NoDummies();                         // kr0 2026-12-02: the Uplink game has no training dummies (the Lab keeps them)
            int droids = levels.GetComponent<SoMaintDroidSet>()?.Items.Length ?? 0;
            EditorSceneManager.SaveScene(scene, ScenePath, true);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return $"built {ScenePath}: {m.Relays.Length} relays, terminal {m.Terminal}, {m.KrewScreens.Length} Krew screens, {droids} droids, {SoRebuild.VaultSpots().Length} vaults";
        }

        // U-1: the Juggernaut prefab (Hardlight's r12 body baked by SoJuggernautModel.Build), built on first use.
        public static GameObject BossPrefab()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(SoJuggernautModel.PrefabPath);
            if (!p) { Debug.Log(SoJuggernautModel.Build()); p = AssetDatabase.LoadAssetAtPath<GameObject>(SoJuggernautModel.PrefabPath); }
            return p;
        }

        public static void NoDummies()
        {
            foreach (var b in Object.FindObjectsByType<SoBellE>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { b.Dummies = false; EditorUtility.SetDirty(b); }
            foreach (var t in Object.FindObjectsByType<SoTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == "Target") Object.DestroyImmediate(t.gameObject);
        }

        // U-1: wires the boss into the open Uplink scene without a full rebuild (the scene stays as it is, only the mission's prefab field changes).
        [MenuItem("Metr0niks/SailOut/Wire Juggernaut Into Uplink Scene")]
        public static string WireBoss()
        {
            if (EditorApplication.isPlaying) return "in Play: stop first";
            var m = Object.FindAnyObjectByType<SoUplinkMission>();
            if (!m) return "no SoUplinkMission in the open scene (open SailOutUplink.unity)";
            m.JuggernautPrefab = BossPrefab();
            NoDummies();
            EditorUtility.SetDirty(m);
            EditorSceneManager.MarkSceneDirty(m.gameObject.scene);
            EditorSceneManager.SaveScene(m.gameObject.scene);
            return "Juggernaut prefab " + (m.JuggernautPrefab ? AssetDatabase.GetAssetPath(m.JuggernautPrefab) : "MISSING (stand-in)") + " wired into " + m.gameObject.scene.path;
        }
    }
}
