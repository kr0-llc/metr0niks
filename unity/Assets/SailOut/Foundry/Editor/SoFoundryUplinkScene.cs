// SailOut: the Uplink run on Foundry v2 (kr0 2026-12-06: finish the SailOut Foundry and play the Uplink on it; plan
// https://claude.ai/artifact/RZsDtbvvgo8R3NeYmeucGa). A copy of the explorer scene with Foundry v2 as its only level and SoUplinkMission fed from the
// layout's `uplink` block (tools/maps/foundry_v2_compose.py): relays on the stove deck, the conveyor bridge and the war works floor, the terminal on the
// Warden's floor in the proving hall, riot drone stream spots on the streets, maintenance droids. Boss: the Juggernaut stands in until the Warden is ported to SailOut.
// Menu: Metr0niks/SailOut/Build Foundry Uplink Scene (after SailOut/Build Foundry v2). Batch entry: Build(). Writes Scenes/SailOutFoundryUplink.unity.
using System;
using System.IO;
using System.Linq;
using SailOut.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SailOut.Foundry
{
    public static class SoFoundryUplinkScene
    {
        public const string ScenePath = SoSceneBuilder.Root + "/Scenes/SailOutFoundryUplink.unity";
        const float FloorDrop = 6f;
        const string StateDronePrefab = "Assets/SailOut/Enemies/hl_drone.prefab";
        const string OrbPrefab = "Assets/Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 1/Sci Fi Robots Vol 1/Orb 01/Prefabs/Orb_01.prefab";

        [Serializable] class P3 { public string id; public float x, y, z; }
        [Serializable] class Droid { public float x, z; public string kind; public bool broken; }
        [Serializable] class Up { public P3 terminal; public P3[] relays; public P3[] drones; public Droid[] droids; }
        [Serializable] class Lay { public Up uplink; }

        [MenuItem("Metr0niks/SailOut/Build Foundry Uplink Scene")]
        public static string Build()
        {
            var json = File.ReadAllText(Path.Combine(Application.dataPath, "..", FoundryBuilder.LayoutFile));
            var up = JsonUtility.FromJson<Lay>(json).uplink;
            if (up == null || up.relays == null || up.terminal == null) return "the layout has no uplink block: run tools/maps/foundry_v2_compose.py";

            var scene = EditorSceneManager.OpenScene(SoSceneBuilder.ScenePath, OpenSceneMode.Single);
            var levels = Object.FindAnyObjectByType<SoLevels>();
            var foundry = levels ? levels.Levels.FirstOrDefault(l => l.Name == FoundryBuilder.LevelName) : null;
            if (foundry == null) return "no Foundry v2 level in the Lab's list: run Metr0niks/SailOut/Build Foundry v2 first";
            levels.Levels = new System.Collections.Generic.List<SoLevel> { foundry };

            var m = levels.gameObject.AddComponent<SoUplinkMission>();
            m.Levels = levels;
            m.Mech = Object.FindAnyObjectByType<SoMech>();
            SoPilotIntroWire.Wire(m);   // start on foot from a garage beside the insertion, as the Undercity run does
            if (m.Mech) SoSpawnCatalogBuilder.Wire(m.Mech.transform.root.gameObject);   // the F4 enemy picker and `spawn`
            // a relay's y is its deck: the beacon drops from just above it, so the bridge relay lands on the walkway inside the gallery, not on its roof.
            // MakeBeacon drops from the sky unless y > 5, so a floor spot starts at 6 m: under the hall roofs (the war works relay, the terminal), not on them
            m.Relays = up.relays.Select(r => new Vector3(r.x, r.y > 4f ? r.y + 1.5f : r.y + FloorDrop, r.z)).ToArray();
            m.RelayNames = up.relays.Select(r => "Relay " + (r.id ?? "").Replace('-', ' ')).ToArray();
            m.Terminal = new Vector3(up.terminal.x, FloorDrop, up.terminal.z);

            var set = SoDroidPrefab.Holder(levels.gameObject);
            set.Mech = m.Mech;
            set.Items = (up.droids ?? new Droid[0]).Select(d => new SoMaintDroidSet.Item
                { Pos = new Vector3(d.x, 1f, d.z), Kind = d.kind == "overdrive" ? SoMaintDroid.Kind.Overdrive : SoMaintDroid.Kind.Repair, Broken = d.broken }).ToArray();
            var orb = AssetDatabase.LoadAssetAtPath<GameObject>(OrbPrefab);
            var spots = (up.drones ?? new P3[0]).Select(d => new Vector3(d.x, d.y, d.z)).ToArray();
            // the riot drones wear the State's drone (red armour, hazard bands) in the Foundry; the Undercity keeps Orb_01 (kr0 2026-12-06: the robots read comical)
            var stateDrone = AssetDatabase.LoadAssetAtPath<GameObject>(StateDronePrefab);
            if ((stateDrone || orb) && m.Mech) { var dr = SoDrones.Install(m.Mech.transform.root.gameObject, spots, stateDrone ? stateDrone : orb); if (stateDrone) { dr.Scale = 1.35f; foreach (var mb in dr.Template.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb); } }

            string dir = SoSceneBuilder.Root + "/Ads/Materials";
            var krew = AssetDatabase.FindAssets("t:Material ASSET-107 krew", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            m.KrewScreens = krew.Where(p => !p.EndsWith("_holo.mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();
            m.KrewHolos = krew.Where(p => p.EndsWith("_holo.mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();
            m.JuggernautPrefab = SoUplinkScene.BossPrefab();   // the Warden is the GDD's Foundry boss; the Juggernaut stands in until it is ported
            SoUplinkScene.NoDummies();

            EditorSceneManager.SaveScene(scene, ScenePath, true);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return $"built {ScenePath}: {m.Relays.Length} relays, terminal {m.Terminal}, {spots.Length} drone spots, {set.Items.Length} droids, {m.KrewScreens.Length} Krew screens, boss {(m.JuggernautPrefab ? "Juggernaut" : "MISSING")}";
        }

        [MenuItem("Metr0niks/SailOut/Play Foundry Uplink")]
        public static void Play()
        {
            if (EditorApplication.isPlaying) return;
            if (!File.Exists(Path.Combine(Application.dataPath, "..", ScenePath))) Debug.Log(Build());
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
    }
}
