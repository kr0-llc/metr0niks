// SailOut Uplink gateway 3, the State forecourt (plan 2026-12-02 section 6, task C-5): the podium link road (z 50..60, x 444..466) used to
// stop at the terrace wall with nothing there. Now it ends in a walled 20 m forecourt: CityWalls flanks, paving, bollards, planters, white
// floods, four searchlights and red beacons (government red: here and at gateway 1 only). Everything is visual except the two flank walls,
// which get one box collider each, set 10 m off the spine (z 45 and 65); the road, the paving and the lane loop stay free.
// The twin lanes at z 52.5 / 57.5 are joined into a loop at x 466 by SoDressTraffic (C-10), so no lane ends at the terrace wall.
// Runs inside M5 before Slim() so everything merges. Menu: Metr0niks/SailOut/Dress Forecourt (C-5).
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SailOut.EditorTools.SoDressEastKit;

namespace SailOut.EditorTools
{
    public static class SoDressForecourt
    {
        const float Top = -1f, RoadZ = 55f, X0 = 444f, X1 = 466f;
        static readonly Color White = new Color(0.9f, 0.95f, 1f), Red = new Color(1f, 0.1f, 0.08f);

        public static string Run(Transform root)
        {
            var h = Holder(root, "Forecourt dress");
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            int walks = 0, bollards = 0, planters = 0, walls = 0, lamps = 0, search = 0, beacons = 0;
            foreach (float s in new[] { -1f, 1f })
            {
                float edge = RoadZ + s * 5f;
                // paving: slabs from the road edge to the flank wall
                for (float x = X0 + 2.5f; x < X1 + 1f; x += 5f)
                    for (int r = 0; r < 4; r++)
                    { float z = edge + s * (0.7f + r); if (Free(ps, x, z, Top) && Put(Walk5, h, x, z, Top - 0.04f, 90) != null) walks++; }
                // bollards on the kerb line, every 3 m, a gap of 6 m opposite the lane loop's turn
                for (float x = X0 + 1.5f; x < X1 - 0.5f; x += 3f)
                    if (Put(Bollard, h, x, edge + s * 0.9f, Top, 0) != null) bollards++;
                // planters in front of the walls, 5 m apart
                for (float x = X0 + 3f; x < X1 - 1f; x += 5f)
                    if (Free(ps, x, RoadZ + s * 8.8f, Top) && Put(Garden2, h, x, RoadZ + s * 8.8f, Top, 0) != null) planters++;
                // the flank wall: two CityWalls pieces end to end (15 m each), box collider, red beacon on each end
                foreach (float cx in new[] { X0 + 7.5f, X1 - 7.5f })
                {
                    var w = Put(NC + "1_Premade/Neon Buildings/Streets/Street Walls/CityWalls/CityWallsPremade00.prefab", h, cx, RoadZ + s * 10f, Top, 90);
                    if (w == null) continue;
                    walls++;
                    var b = BoundsOf(w);
                    var box = new GameObject("Wall collider"); box.transform.SetParent(w.transform, true); box.transform.position = b.center;
                    box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true;
                }
                foreach (float x in new[] { X0 + 0.5f, X1 - 0.5f })
                    if (Put(Beacon, h, x, RoadZ + s * 10f, Top + 11.2f, 0, Vector3.one * 1.6f) != null) { beacons++; PointAt(h, "Beacon", new Vector3(x, Top + 12.4f, RoadZ + s * 10f), Red, 16f, 18f); }
                // white floods on arms over the paving, every 8 m
                for (float x = X0 + 4f; x < X1; x += 9f)
                    if (LampAt(h, x, RoadZ + s * 7f, Top, x, RoadZ, White, 18f, 18f, LampTall) != null) lamps++;
                // searchlights at the wall feet: the beam mesh stands 92 m straight up
                foreach (float x in new[] { X0 + 5f, X1 - 5f })
                    if (Put(Search, h, x, RoadZ + s * 8f, Top, 0) != null) search++;
            }
            // red beacons on the deck corners, a floodlit stair foot: the summit reads from the plaza
            foreach (var (x, z) in new[] { (479f, 22f), (479f, 76f), (497f, 22f), (497f, 76f) })
                if (Put(Beacon, h, x, z, 5.2f + 0.2f, 0, Vector3.one * 1.6f) != null) { beacons++; PointAt(h, "Deck beacon", new Vector3(x, 6.8f, z), Red, 18f, 20f); }
            PointAt(h, "Stair flood", new Vector3(462f, 7f, RoadZ), White, 22f, 40f);
            var msg = $"[SailOut] SoDressForecourt: {walks} paving slabs, {bollards} bollards, {planters} planters, {walls} wall pieces, {lamps} lamps, {search} searchlights, {beacons} beacons";
            Debug.Log(msg); return msg;
        }

        [MenuItem("Metr0niks/SailOut/Dress Forecourt (C-5)")]
        static void Menu()
        {
            var sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive);
            try { var root = sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform; System.IO.File.WriteAllText("/tmp/claude-1000/dress-east/last_forecourt.txt", Run(root)); EditorSceneManager.SaveScene(sc); }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
