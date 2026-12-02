// SailOut Uplink podium base, vault annex and the plain east of it (plan 2026-12-02 section 6, task C-7; visual critic U2, B8, "podium floats
// over a dark plain"). (1) UnderWall pieces close the gap between the island's underside and the street all round its edge, so it reads as a
// building and not a floating platform. (2) The podium vault's concrete box becomes a kit compound: a CityWalls back wall behind the gate and two
// wing walls (VaultCompound, called from AddVaults, which runs after Slim, at the same door spot and with the same camera lines). (3) The bare
// east lot is filled with closed blocks and a ring of cool lamps. Visual dressing with one box collider per solid piece, none on the spine
// (the stairs stay on the island's west face, x 466..476). Runs inside M5 before Slim(). Menu: Metr0niks/SailOut/Dress Podium (C-7).
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SailOut.EditorTools.SoDressEastKit;

namespace SailOut.EditorTools
{
    public static class SoDressPodium
    {
        const float Top = -1f, Cell = 2.5f;
        static readonly Color Cool = new Color(0.85f, 0.92f, 1f);
        const string UW = Prem + "High City/Platform Street/UnderWall/";

        public static string Run(Transform root)
        {
            var h = Holder(root, "Podium dress");
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            int under = UnderWalls(h, ps, out int lamps);
            int blocks = FillEast(h, ps);
            var msg = $"[SailOut] SoDressPodium: {under} underwall tiles, {lamps} base lamps, {blocks} east-lot blocks";
            Debug.Log(msg); return msg;
        }

        // --- (1) the island's underside ---
        // Cells of 2.5 m over x 456..520, z 5..95 where something hangs over the street with at least 2.5 m of air under it (a ray up from the
        // street finds the underside). Cells on the edge of that region get a UnderWall08 tile pushed under the edge, its top in the slab.
        static int UnderWalls(Transform parent, PhysicsScene ps, out int lamps)
        {
            const float x0 = 456f, z0 = 5f; const int nx = 26, nz = 36;
            var u = new float[nx, nz]; var mark = new bool[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = x0 + i * Cell + Cell / 2f, z = z0 + j * Cell + Cell / 2f;
                    if (ps.Raycast(new Vector3(x, Top + 0.1f, z), Vector3.up, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y - Top > 2.5f)
                    { u[i, j] = hit.point.y; mark[i, j] = true; }
                }
            int n = 0; lamps = 0; var tile = UW + "UnderWall08.prefab";
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (!mark[i, j]) continue;
                    bool Edge(int a, int b) => a < 0 || b < 0 || a >= nx || b >= nz || !mark[a, b];
                    bool e = Edge(i + 1, j) || Edge(i - 1, j) || Edge(i, j + 1) || Edge(i, j - 1);
                    if (!e) continue;
                    float x = x0 + i * Cell + Cell / 2f, z = z0 + j * Cell + Cell / 2f;
                    var go = Put(tile, parent, x, z, u[i, j] - 0.9f, 0);
                    if (go == null) continue;
                    CutBelow(go, Top - 0.3f);
                    var b = BoundsOf(go);
                    var box = new GameObject("Tile collider"); box.transform.SetParent(go.transform, true);
                    float yb = Top, yt = u[i, j]; box.transform.position = new Vector3(x, (yb + yt) / 2f, z);
                    box.AddComponent<BoxCollider>().size = new Vector3(Cell, yt - yb, Cell); box.isStatic = true;
                    n++;
                }
            // a cool white pool at the wall foot every fifth edge tile, on the outer side
            int k = 0;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if (mark[i, j] && (i + 1 >= nx || !mark[i + 1, j]) && k++ % 5 == 0)
                    { PointAt(parent, "Base pool", new Vector3(x0 + i * Cell + Cell + 1f, 2.5f, z0 + j * Cell + Cell / 2f), Cool, 13f, 9f); lamps++; }
            return n;
        }

        // --- (2) the vault compound ---
        // Called from AddVaults for "Vault podium" in place of the primitive block. `vt` sits at the door floor, forward out of the wall. The
        // back wall fills the door plane (the gate, jambs and header go on its face, as for the other vaults); two wing walls run forward on
        // each side, 8 m from the door's axis, leaving 14 m of open approach and the cameras' line to the door clear.
        public static void VaultCompound(Transform vt, Material steel)
        {
            const string W = NC + "1_Premade/Neon Buildings/Streets/Street Walls/CityWalls/CityWallsPremade00.prefab";
            var holder = new GameObject("Compound").transform; holder.SetParent(vt, false);
            var fwd = vt.forward; var right = vt.right; var door = vt.position;
            float yaw = vt.eulerAngles.y;
            void Wall(Vector3 centre, float yawDeg, Vector3 scale)
            {
                var w = Put(W, holder, centre.x, centre.z, door.y, yawDeg, scale, false); if (w == null) return;
                Retile(w.transform);
                var b = BoundsOf(w); var box = new GameObject("Wall collider"); box.transform.SetParent(w.transform, true); box.transform.position = b.center;
                box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true;
            }
            Wall(door - fwd * 1f, yaw + 90f, Vector3.one);                                              // back wall: 15 m wide, 2 m thick, face on the door plane
            foreach (float s in new[] { -1f, 1f })
                Wall(door + right * (s * 8.5f) + fwd * 4.5f, yaw, new Vector3(1f, 1f, 0.6f));            // wings: 9 m long, along the approach
            // two white lamps at the wing heads, arms toward the door
            foreach (float s in new[] { -1f, 1f })
            {
                var at = door + right * (s * 6f) + fwd * 8.5f;
                var lamp = LampAt(holder, at.x, at.z, door.y, door.x, door.z, Cool, 16f, 14f, LampTall);
            }
            // a red lens over the gate, the vault's own light
            PointAt(holder, "Gate lamp", door + fwd * 1.5f + Vector3.up * 4.8f, new Color(1f, 0.25f, 0.2f), 12f, 12f);
        }

        // Visual critic r2 N5: the kit wall's brick material is mapped for a 3 m tile, and on a 15 m compound wall it shows as big blotches.
        // Each of its materials is copied once to an asset with its UVs tiled 4x, and the compound's renderers take the copy.
        public static void Retile(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (!m || m.name.StartsWith("SoPodiumWall") || !(m.name.StartsWith("Brick") || m.name.StartsWith("Concrete"))) continue;   // only the wall faces: windows, doors and lights keep their own mapping
                    string path = SoSceneBuilder.Root + "/Materials/SoPodiumWall_" + m.name + ".mat";
                    var t = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!t)
                    {
                        t = new Material(m) { name = "SoPodiumWall_" + m.name };
                        foreach (var tex in new[] { "_BaseMap", "_MainTex", "_BumpMap" }) if (t.HasProperty(tex)) t.SetTextureScale(tex, new Vector2(4f, 4f));
                        AssetDatabase.CreateAsset(t, path);
                    }
                    mats[i] = t;
                }
                r.sharedMaterials = mats;
            }
        }

        // --- (3) the east lot ---
        // Closed blocks on a 24 m grid over x 456..562, z -80..140, skipping the island, the link road and forecourt, the vault corridor and the
        // compound, and anything already standing. Heights run 20 to 62 m, the rows nearest the island lowest.
        static readonly (string path, float w, float d)[] Pieces =
        {
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake00.prefab", 17f, 17f),
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake02.prefab", 17f, 17f),
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake03.prefab", 12f, 17f),
            (Prem + "High City/Decorative/Buildings Deco/BuildingFake04.prefab", 13f, 15f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco003e.prefab", 13f, 15f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco003c.prefab", 13f, 14f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco003b.prefab", 10f, 10f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco003g.prefab", 10f, 10f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco01.prefab", 11f, 11f),
            (Prem + "Essential/Decorative/Modules/Simple/BuildingDeco002b.prefab", 13f, 14f),
        };

        static bool Keep(float x, float z)
        {
            if (x > 440f && x < 482f && z > 36f && z < 74f) return false;    // link road, forecourt and the stairs
            if (x > 462f && x < 506f && z > 12f && z < 84f) return false;    // the island and its apron
            if (x > 496f && x < 546f && z > 46f && z < 78f) return false;     // the vault approach, compound and the cameras' lines
            return true;
        }

        public static int FillEast(Transform parent, PhysicsScene ps) => FillLot(parent, ps, new Rect(456f, -80f, 106f, 220f), 3141, Keep, 24f);

        // Closed blocks on a `pitch` grid inside `lot`; `keep(x, z)` vetoes a slot. Blocks turn their fronts to the nearest lot edge's street.
        public static int FillLot(Transform parent, PhysicsScene ps, Rect lot, int seed, System.Func<float, float, bool> keep, float pitch)
        {
            int n = 0; var rnd = new System.Random(seed);
            for (float cz = lot.yMin + pitch / 2f; cz < lot.yMax; cz += pitch)
                for (float cx = lot.xMin + pitch / 2f; cx < lot.xMax; cx += pitch)
                {
                    if (!keep(cx, cz) || rnd.NextDouble() < 0.12) continue;
                    var p = Pieces[rnd.Next(Pieces.Length)];
                    float jx = ((float)rnd.NextDouble() - 0.5f) * 3f, jz = ((float)rnd.NextDouble() - 0.5f) * 3f;
                    float x = cx + jx, z = cz + jz, yaw = (rnd.Next(4)) * 90f;
                    float hx = (yaw % 180f == 0 ? p.w : p.d) / 2f, hz = (yaw % 180f == 0 ? p.d : p.w) / 2f;
                    if (!keep(x - hx, z - hz) || !keep(x + hx, z + hz) || !keep(x - hx, z + hz) || !keep(x + hx, z - hz)) continue;
                    if (SoDressGate2.Taken(ps, x, z, hx + 1.5f, hz + 1.5f)) continue;
                    var go = Put(p.path, parent, x, z, Top, yaw);
                    if (go == null) continue;
                    Retile(go.transform);   // N5: the kit's deco concrete is mapped too coarse for a 40 m face
                    var b = BoundsOf(go);
                    var box = new GameObject("Block collider"); box.transform.SetParent(go.transform, true); box.transform.position = b.center;
                    box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true;
                    Physics.SyncTransforms(); n++;
                }
            return n;
        }

        [MenuItem("Metr0niks/SailOut/Dress Podium (C-7)")]
        static void Menu()
        {
            var sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive);
            try
            {
                var root = sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
                System.IO.File.WriteAllText("/tmp/claude-1000/dress-east/last_podium.txt", Run(root));
                SoRebuild.AddVaults(root);   // the compound lives under the vaults: rebuild them too
                EditorSceneManager.SaveScene(sc);
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
