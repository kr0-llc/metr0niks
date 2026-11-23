using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime
{
    // The street kit on the uplink area's breakables (GDD-D121, ASSET-050, art/hardlight/meshes/street-kit; the table is PlazaKitTable). View only: the sim
    // keeps its voxel chunk for collision and breaking. A mounted mesh stands over its prop's box and the box's voxels are left out of the column meshes
    // (they are put back in the grid for the moment a column is meshed, never changed for the sim); a slot with no mesh, or a mesh not in HlMeshRefs,
    // keeps its voxels. When the chunk breaks (or, for the train, a span under it falls) the mesh hides and the voxels, the cracks and the existing
    // debris show, as they do for any chunk. The metroliner car is used 3 times along the platform (the Gen train: Station deck x + 7, 5 x 5 x 26 m cars
    // at T.z - 41 + 28 k); a car's cells straddle two or three spans, so when any span under it falls the car is swapped for its voxels (which fall
    // with their spans as pieces).
    public sealed partial class DistrictView
    {
        sealed class KitMount { public GameObject Root; public int[] Chunks, Cells; public int Cx0, Cx1, Cz0, Cz1; public bool Active = true; public KitSlot Slot; public string Mesh; }

        /// <summary>Look switch: false shows the voxel boxes only (the old look).</summary>
        public static bool PlazaKitOn = true;
        /// <summary>The State patrol car mesh is off for now (kr0, review desk 2026-11-23: redraw later); the voxel car stays. Code and mesh are kept.</summary>
        public static bool PatrolCarMeshOn = false;
        /// <summary>Where a mesh comes from (Rebuild Mesh Refs fills HlMeshRefs); a test swaps it. Null: no mesh, the voxel box stays.</summary>
        public static System.Func<string, TripoAsset> KitLoader = name => HlMeshRefs.TryGet(name, out var m, out var t) ? new TripoAsset { Name = name, Mesh = m, Tex = t, HadTexture = t != null } : null;

        readonly List<KitMount> kit = new List<KitMount>();
        readonly Dictionary<string, Material> kitMats = new Dictionary<string, Material>();
        readonly List<int> hiddenAt = new List<int>(); readonly List<byte> hiddenVal = new List<byte>();
        public int PlazaMounted => kit.Count;
        /// <summary>The GLB names of the mounted train cars, in order (pod b or pod c), for the variant test.</summary>
        public List<string> PlazaTrainMeshes { get { var l = new List<string>(); foreach (var m in kit) if (m.Slot == KitSlot.TrainCar) l.Add(m.Mesh); return l; } }
        public int PlazaActive { get { int n = 0; foreach (var m in kit) if (m.Active) n++; return n; } }

        void MountPlazaKit()
        {
            foreach (var m in kit) if (m.Root) Destroy(m.Root);
            kit.Clear();
            if (!PlazaKitOn || district == null || KitLoader == null) return;
            var lv = district.Level;
            if (lv.Profile != ProfileId.Undercity) return;   // the kit stands on the uplink area's props and the metroliner deck: Undercity only (TDD-D37)
            for (int k = 0; k < lv.Props.Count; k++)
            {
                var p = lv.Props[k]; var slot = PlazaKitTable.SlotOf(p.Kind); var fit = PlazaKitTable.Of(slot);
                if (!fit.HasMesh || (slot == KitSlot.Patrol && !PatrolCarMeshOn)) continue;
                var a = KitLoader(fit.Mesh); if (a == null || a.Mesh == null) continue;
                bool alongX = p.W >= p.D;
                var cells = new List<int>(district.Chunks[district.PropChunk[k]].Cells);
                Mount(slot, fit, a, new Vector3(p.X + p.W * 0.5f, p.Y, p.Z + p.D * 0.5f), PlazaKitTable.YawFor(fit, alongX), cells, new[] { district.PropChunk[k] });
            }
            if (lv.Decks.Count > 1 && lv.Extract != null)
            {
                var fitB = PlazaKitTable.Of(KitSlot.TrainCar); var aB = fitB.HasMesh ? KitLoader(fitB.Mesh) : null;
                var fitC = PlazaKitTable.TrainPodC; var aC = KitLoader(fitC.Mesh);
                if (aC == null || aC.Mesh == null) { aC = aB; fitC = fitB; }   // no pod c in the refs: every car is pod b
                if (aB != null && aB.Mesh != null)
                    for (int c = 0; c < 3; c++)
                    {
                        bool podC = PlazaKitTable.PodCAt(lv.Seed, c); var fit = podC ? fitC : fitB; var a = podC ? aC : aB;
                        int x0 = lv.Decks[1].A0 + 7, z0 = lv.Extract[2] - 41 + 28 * c, top = RaidGen.StationTop; var g = district.Grid;
                        var cells = new List<int>(); var spans = new List<int>();
                        for (int y = 1 + top; y < 1 + top + 6; y++)
                            for (int z = z0; z < z0 + 26; z++)
                                for (int x = x0; x < x0 + 5; x++)
                                {
                                    if (!g.InBounds(x, y, z) || g.Get(x, y, z) == 0) continue;
                                    cells.Add(g.Index(x, y, z));
                                    var ch = district.ChunkAtCell(x, y, z); if (ch != null && ch.Kind == ChunkKind.Span && !spans.Contains(ch.Id)) spans.Add(ch.Id);
                                }
                        if (cells.Count == 0 || spans.Count == 0) continue;
                        Mount(KitSlot.TrainCar, fit, a, new Vector3(x0 + 2.5f, top, z0 + 13f), PlazaKitTable.YawFor(fit, false), cells, spans.ToArray());
                    }
            }
        }

        void Mount(KitSlot slot, KitFit fit, TripoAsset a, Vector3 baseCentre, float yaw, List<int> cells, int[] chunks)
        {
            var root = new GameObject("kit " + slot);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = baseCentre; root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var mesh = new GameObject("mesh"); mesh.transform.SetParent(root.transform, false);
            var s = new Vector3(fit.ScaleX, fit.ScaleY, fit.ScaleZ); var b = a.Mesh.bounds;
            mesh.transform.localScale = s;
            mesh.transform.localPosition = -Vector3.Scale(s, new Vector3(b.center.x, b.min.y, b.center.z));   // base centre of the mesh on the box's base centre
            mesh.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
            var mr = mesh.AddComponent<MeshRenderer>();
            if (!kitMats.TryGetValue(a.Name, out var mat) || mat == null)
            {
                mat = slot == KitSlot.Patrol ? TripoKit.MakeMaterial(a, new Color(0.27f, 0.88f, 1f, 0f), TripoKit.StateCar)
                                             : TripoKit.MakeMaterial(a, new Color(0.27f, 0.88f, 1f, 0f)); mat.name = "plaza " + a.Name; if (slot == KitSlot.Patrol) mat.SetColor("_BaseColor", TripoKit.StateCarTint); kitMats[a.Name] = mat;
                if (slot == KitSlot.Kiosk) mat.SetColor("_BaseColor", mat.GetColor("_BaseColor") * PlazaKitTable.MegacorpTint);   // megacorp magenta off crew pink
            }
            mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            mr.renderingLayerMask |= Feel.HlLook.SpillLayer;
            var g = district.Grid; int x0 = int.MaxValue, x1 = -1, z0 = int.MaxValue, z1 = -1;
            foreach (int i in cells) { int x = i % g.W, z = (i / g.W) % g.D; if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z; }
            int C = VoxelGrid.Chunk;
            kit.Add(new KitMount { Root = root, Chunks = chunks, Cells = cells.ToArray(), Slot = slot, Mesh = a.Name,
                Cx0 = Mathf.Max(0, (x0 - 1) / C), Cx1 = Mathf.Min(g.ChunksX - 1, (x1 + 1) / C), Cz0 = Mathf.Max(0, (z0 - 1) / C), Cz1 = Mathf.Min(g.ChunksZ - 1, (z1 + 1) / C) });
        }

        // While column (cx, cz) is meshed: the voxels of every mounted prop that touches it are out of the grid (its neighbours' faces show, the
        // prop's do not), and PlazaRestore puts them back before anything else reads the grid.
        void PlazaHide(int cx, int cz)
        {
            hiddenAt.Clear(); hiddenVal.Clear();
            if (kit.Count == 0) return;
            var cells = district.Grid.Cells;
            foreach (var m in kit)
            {
                if (!m.Active || cx < m.Cx0 || cx > m.Cx1 || cz < m.Cz0 || cz > m.Cz1) continue;
                foreach (int i in m.Cells) if (cells[i] != 0) { hiddenAt.Add(i); hiddenVal.Add(cells[i]); cells[i] = 0; }
            }
        }

        void PlazaRestore()
        {
            var cells = district.Grid.Cells;
            for (int k = 0; k < hiddenAt.Count; k++) cells[hiddenAt[k]] = hiddenVal[k];
            hiddenAt.Clear(); hiddenVal.Clear();
        }

        /// <summary>A chunk broke or let go: the meshes standing on it hide and their voxels (or their rubble) show.</summary>
        void PlazaChunkGone(int id)
        {
            foreach (var m in kit)
            {
                if (!m.Active || System.Array.IndexOf(m.Chunks, id) < 0) continue;
                m.Active = false; if (m.Root) m.Root.SetActive(false);
                var g = district.Grid;
                for (int cz = m.Cz0; cz <= m.Cz1; cz++) for (int cx = m.Cx0; cx <= m.Cx1; cx++) g.Dirty[cz * g.ChunksX + cx] = true;
            }
        }
    }
}
