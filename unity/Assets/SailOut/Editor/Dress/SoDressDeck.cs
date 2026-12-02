// SailOut Uplink deck dressing (task D-2, after the visual critic's r2 report: the terminal deck was a bare hex floor in a box under a pink
// beam). The podium's top deck (x 477..495, z 22..76, floor 5.2 m) gets an Uplink tower look: a server wall and antenna masts on its east
// side, a hologram pair, cable runs, cool floods and a railing round the east and north edges. The terminal spot (485, 62), the lock cubes
// and the beacon pad stay as they are: nothing here has a collider (every piece is a visual, so the walk lane and the extract zone are
// untouched), and the 6 m round the terminal is kept empty. Runs inside M5 before Slim() so it merges. Menu: Metr0niks/SailOut/Dress Deck (D-2).
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SailOut.EditorTools.SoDressEastKit;

namespace SailOut.EditorTools
{
    public static class SoDressDeck
    {
        const float TX = 485f, TZ = 62f, EdgeX = 494.6f, Clear = 6f;
        const string Deco2 = NC + "2_Deco/";
        const string Rack = Deco2 + "Building Deco/CoolingBox/";
        const string Tech = Deco2 + "Building Deco/Tech/";
        static readonly Color Cyan = new Color(0.35f, 0.9f, 1f), Pink = new Color(1f, 0.31f, 0.6f);

        public static string Run(Transform root)
        {
            var h = Holder(root, "Deck dress");
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            float fy = ps.Raycast(new Vector3(TX, 40f, TZ), Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 5.2f;
            int racks = 0, masts = 0, holos = 0, cables = 0, rails = 0, lamps = 0, screens = 0;
            bool Far(float x, float z) => (new Vector2(x, z) - new Vector2(TX, TZ)).magnitude >= Clear;

            // server wall: cooling boxes in a row along the east edge, 2 to 3 m high, turned to face the terminal, a monitor bank every third
            string[] boxes = { "Coolbox01.prefab", "Coolbox01d Variant.prefab", "Coolbox01.prefab", "Coolbox01d Variant.prefab" };
            int k = 0;
            for (float z = 35f; z <= 73f; z += 4.4f, k++)
            {
                float x = EdgeX - 0.6f + (k % 2) * 0.5f;
                if (Put(Rack + boxes[k % boxes.Length], h, x, z, fy, 180, k % 2 == 0 ? new Vector3(2f, 2.1f + 0.3f * (k % 3), 2f) : new Vector3(1.5f, 1.7f, 1.5f)) != null) racks++;
                if (k % 3 == 1 && Put(Tech + "MonitorBase00b Variant.prefab", h, x - 2.4f, z, fy, 270, Vector3.one * 1.3f) != null) screens++;
            }
            // second rank behind the first near the terminal: three taller units (4 to 5 m)
            foreach (float z in new[] { 53f, 62f, 71f })
                if (Put(Rack + "Coolbox01d Variant.prefab", h, EdgeX + 2.2f, z, fy, 180, new Vector3(1.7f, 2.4f, 1.7f)) != null) racks++;

            // antenna masts: the kit's roof pinnacle stretched into a spire, three of them behind the wall, the middle one the tallest
            foreach (var (z, s) in new[] { (50f, 1.2f), (62f, 2.2f), (74f, 1.2f) })
                if (Put(Deco2 + "Building Deco/Roof Deco/BuildRoof_Pinnacle00.prefab", h, EdgeX + 0.2f, z, fy + 0.6f, 0, new Vector3(1.4f, s, 1.4f)) != null)
                {
                    masts++;
                    PointAt(h, "Mast light", new Vector3(EdgeX + 0.2f, fy + 9.9f * s * 0.85f, z), z == 62f ? Pink : Cyan, 14f, 10f);
                }
            // holo screens: a pair flanking the terminal on the east wall, turned west, with a teal pool each
            foreach (var (z, path) in new[] { (53f, HoloA), (71f, HoloC) })
                if (Put(path, h, EdgeX - 3.4f, z, fy + 1.2f, 270, Vector3.one * 1.6f) != null)
                { holos++; PointAt(h, "Holo pool", new Vector3(EdgeX - 4.5f, fy + 3.5f, z), Cyan, 12f, 6f); }

            // cable runs: flat bundles on the floor from the wall toward the terminal, stopping 6 m short of it
            foreach (float z in new[] { 40f, 46f, 52f, 56f, 68f, 74f })
            {
                float x = EdgeX - 5.4f; if (!Far(x - 4.9f, z)) continue;
                if (Put(Deco2 + "Street Deco/Cable/CableWiresPacked00.prefab", h, x, z, fy, 0) != null) cables++;
            }
            // railing: the elegant fence along the east edge and the north end (the south end and the west side are the way in)
            for (float z = 32f; z < 76f; z += 5f)
                if (Put(Fence5, h, EdgeX + 1.9f, z + 2.5f, fy, 90) != null) rails++;
            for (float x = 478.5f; x < 494f; x += 5f)
                if (Put(Fence5, h, x + 2.5f, 76.2f, fy, 0) != null) rails++;
            // floods: tall lamps on the west half of the wall line, pointing at the terminal, cool white and a pink one
            foreach (var (z, c) in new[] { (46f, Cyan), (78f - 6f, Cyan), (62f - 12f, Pink), (62f + 12f, Pink) })
                if (LampAt(h, 478.4f, z, fy, TX, TZ, c, 16f, 12f, LampTall) != null) lamps++;

            var msg = $"[SailOut] SoDressDeck: {racks} server units, {screens} monitors, {masts} masts, {holos} holos, {cables} cable runs, {rails} rail pieces, {lamps} floods";
            Debug.Log(msg); return msg;
        }

        [MenuItem("Metr0niks/SailOut/Dress Deck (D-2)")]
        static void Menu()
        {
            var sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive);
            try { var root = sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform; Debug.Log(Run(root)); EditorSceneManager.SaveScene(sc); }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
