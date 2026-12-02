// SailOut Uplink corporate gate and the row's start (plan 2026-12-02 section 6, task C-4; cohesion baseline todo "corporate gate and row start
// x 228..306 have no frontage"). The link road z 45..55 from the avenue (x 224) into the megablock row's street. Visual dressing only, except
// the frontage blocks, which get one box collider each (their kit colliders are dropped: a 4 m mech walks the whole spine and must not snag).
// Runs inside M5 before Slim() so everything merges. Menu: Metr0niks/SailOut/Dress Gate 2 (C-4) runs it on the saved level scene.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SailOut.EditorTools.SoDressEastKit;

namespace SailOut.EditorTools
{
    public static class SoDressGate2
    {
        const float Top = -1f, RoadZ = 50f, RoadHalf = 5f;
        static readonly Color Cool = new Color(0.85f, 0.92f, 1f), Teal = new Color(0.35f, 0.9f, 0.95f);

        public static string Run(Transform root)
        {
            var h = Holder(root, "Gate 2 dress");
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            int walks = 0, kerbs = 0, fence = 0, planters = 0, lamps = 0, holos = 0;
            const float x0 = 224f, x1 = 262f;
            // paving change: five more rows of sidewalk slabs beyond the kit strips on each side, kerbs along the road edge
            foreach (float s in new[] { -1f, 1f })
            {
                float edge = RoadZ + s * RoadHalf;
                for (float x = x0 + 2.5f; x < x1; x += 5f)
                    for (int r = 0; r < 5; r++)
                    { float z = edge + s * (2.7f + r); if (Free(ps, x, z, Top) && Put(Walk5, h, x, z, Top - 0.04f, 90) != null) walks++; }
                for (float x = x0 + 1f; x < x1; x += 2f)
                    if (Free(ps, x, edge + s * 2.2f, Top) && Put(Kerb, h, x, edge + s * 2.2f, Top, 90) != null) kerbs++;
                // elegant fence along the back of the paving (z 62.7 and 37.3), a post every 5 m in the line
                float fz = edge + s * 7.8f;
                for (float x = x0 + 4f; x < x1 - 2f; x += 5f)
                    if (Free(ps, x, fz, Top) && Put(Fence5, h, x, fz, Top, 90) != null) fence++;
                // planters in a row in front of the fence, one gap per 15 m for the street crossing
                for (float x = x0 + 8f; x < x1 - 2f; x += 7f)
                    if (Free(ps, x, edge + s * 6f, Top) && Put(Garden2, h, x, edge + s * 6f, Top, 0) != null) planters++;
                // cool white lamps every 14 m along the kerb, arms over the road at 5 m
                for (float x = x0 + 6f + (s > 0 ? 7f : 0f); x < x1; x += 14f)
                    if (Free(ps, x, edge + s * 3.4f, Top) && LampAt(h, x, edge + s * 3.4f, Top, x, RoadZ, Cool) != null) lamps++;
            }
            // two holo logos flanking the gate on low plinths, turned to face the avenue; a teal pool under each
            foreach (var (z, path) in new[] { (RoadZ - 10.5f, HoloA), (RoadZ + 10.5f, HoloB) })
            {
                if (!Free(ps, 228f, z, Top)) continue;
                var plinth = Put(Deco + "Street Furniture/Streetdeco002.prefab", h, 228f, z, Top, 0, new Vector3(1.4f, 1.4f, 1.4f));
                var go = Put(path, h, 228f, z, Top + 2.4f, 90, Vector3.one * 1.5f);
                if (go != null) { holos++; PointAt(h, "Holo pool", new Vector3(228f, Top + 4.5f, z), Teal, 14f, 6f); }
            }
            // frontage: closed blocks on both sides of the street, faces 15 m off the centre line, from the gate to the row's first towers
            int blocks = Frontage(h, ps, 224f, 312f);
            var msg = $"[SailOut] SoDressGate2: {walks} paving slabs, {kerbs} kerbs, {fence} fence, {planters} planters, {lamps} lamps, {holos} holo logos, {blocks} frontage blocks";
            Debug.Log(msg); return msg;
        }

        // Frontage pieces: cheap closed fakes (footprint w x d, height) from the High City and Essential modules.
        static readonly (string path, float w, float d)[] Fronts =
        {
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake00.prefab", 17f, 17f),
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake01.prefab", 40f, 17f),
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake02.prefab", 17f, 17f),
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake03.prefab", 12f, 17f),
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake04.prefab", 13f, 15f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco003e.prefab", 13f, 15f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco003c.prefab", 13f, 14f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco002b.prefab", 13f, 14f),
        };

        static readonly Collider[] Buf = new Collider[64];
        // a standing solid in the way: a collider over 6 m tall that starts under 8 m, inside the footprint (low clutter and floating decor do not count)
        public static bool Taken(PhysicsScene ps, float cx, float cz, float hx, float hz)
        {
            int n = ps.OverlapBox(new Vector3(cx, 15f, cz), new Vector3(hx, 15f, hz), Buf, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var b = Buf[i].bounds; if (b.size.y > 6f && b.min.y < 8f) return true; }
            return false;
        }

        public static int Frontage(Transform parent, PhysicsScene ps, float xFrom, float xTo)
        {
            int n = 0; var rnd = new System.Random(2112);
            foreach (float s in new[] { -1f, 1f })
            {
                float face = RoadZ + s * 15f;      // the street-side face of the blocks (road edge at 5, paving to 8, fence 7.8)
                float yaw = s > 0 ? 0f : 180f;     // prefab fronts face -z at yaw 0 (checked on a capture): north blocks face south
                for (float x = xFrom; x < xTo;)
                {
                    var f = Fronts[rnd.Next(Fronts.Length)];
                    float cx = x + f.w / 2f, cz = face + s * f.d / 2f;
                    // skip a slot where anything already stands (the 3.0 to 18 m band, the footprint plus 1 m)
                    if (Taken(ps, cx, cz, f.w / 2f + 0.5f, f.d / 2f + 0.5f)) { x += 6f; continue; }
                    var go = Put(f.path, parent, cx, cz, Top, yaw);
                    if (go == null) { x += 6f; continue; }
                    // one box collider for the whole block (the kit's own colliders were dropped)
                    var b = BoundsOf(go);
                    var box = new GameObject("Block collider"); box.transform.SetParent(go.transform, true); box.transform.position = b.center; box.transform.rotation = Quaternion.identity;
                    var bc = box.AddComponent<BoxCollider>(); bc.size = b.size; box.isStatic = true;
                    Physics.SyncTransforms();
                    n++; x += f.w + 2f + (float)rnd.NextDouble() * 3f;
                }
            }
            return n;
        }

        [MenuItem("Metr0niks/SailOut/Dress Gate 2 (C-4)")]
        static void Menu()
        {
            var sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive);
            try { var root = sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform; System.IO.File.WriteAllText("/tmp/claude-1000/dress-east/last_gate2.txt", Run(root)); EditorSceneManager.SaveScene(sc); }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
