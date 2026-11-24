using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime
{
    /// <summary>The Foundry landmarks the kit can mount (ASSET-085; design/city-planning.md section 13 ids, but `spire-top`, which is pending).</summary>
    public enum LandmarkKind : byte { SmelterStack, CoolingTower, LadleGantry, SpireTop, ConveyorBridge, StateBooth }

    /// <summary>Where one landmark mesh stands and which voxels it replaces (world metres; boxes are cells x0..x1-1, y0..y1-1, z0..z1-1).</summary>
    public sealed class LandmarkPlace
    {
        public LandmarkKind Kind; public string Id; public bool Pending, State;
        /// <summary>The mesh's pivot (its footprint's lower-left on the ground it stands on), its yaw (degrees) and its local scale.</summary>
        public Vector3 Pivot, Scale = Vector3.one; public float Yaw; public int Modules = 1;
        /// <summary>The footprint on the ground (LOD distance, K7) and the grid rows the mesh replaces (grid y = 1 + design y: row 0 is the street slab).</summary>
        public Rect2 Foot; public int Y0, Y1;
        /// <summary>The voxel boxes it replaces; a disc (Rx &gt; 0) keeps only the cells of the round column round (Cx, Cz) of radius Rx.</summary>
        public readonly List<int[]> Boxes = new List<int[]>(); public int Cx, Cz, Rx;
        /// <summary>The inks it replaces (null: any).</summary>
        public byte[] Inks;
        /// <summary>The roles' colours (section 4 inks; State pieces take GovRed and gunmetal, not a district ink).</summary>
        public byte MassInk, TrimInk;
        /// <summary>The bridge's landing lip, drawn by the mesh (look pass 3): the deck plate on exactly the lip's voxel box (cells Lip.X0..X1-1,
        /// LipY0..LipY1-1, Lip.Z0..Z1-1; the top row is the deck course, flush with the deck) and two knee brackets under it back to the far
        /// wall (LipWallZ, the wall's face). Lip.W 0: none.</summary>
        public Rect2 Lip; public int LipY0, LipY1, LipWallZ;
    }

    /// <summary>The landmark placement rule (kit plan slice 3, replace mode), pure: from the layout and the grid as it stands; it writes nothing.</summary>
    public static class FoundryLandmarks
    {
        public const string Prefix = "kit-f-";
        /// <summary>Plan section 2: at most 8 landmark shadow casters; the triangle budget per LOD.</summary>
        public const int MaxCasters = 8;
        public static readonly int[] TriBudget = { 8000, 3000, 800 };
        /// <summary>The cooling tower GLB's reference size (ASSET-085): 34 m across, 50 m tall; each tower scales to its own draws.</summary>
        public const float TowerRefD = 34f, TowerRefH = 50f, BridgeModule = 4f;
        /// <summary>The landing lip draws as a landing (look pass 3, 2026-11-21): the bridge mesh replaces the whole lip box and draws a deck plate
        /// on exactly its voxels, flush with the deck top, in line with the deck, held to the far wall by two knee brackets, so the 2 m joint
        /// (BridgeLipJoint) reads as a deliberate gap between bridge and landing. Off: the lip's voxels as Gen draws them.</summary>
        public static bool LipPlate = true;
        /// <summary>The knee brackets: thickness across the deck (m), inset from each deck edge (m).</summary>
        public const float LipBracketT = 0.5f, LipBracketIn = 0.25f;
        /// <summary>`spire-top` is not a section 13 id (section 13 has `control-spire` for the whole building): placed, flagged pending until kr0 names it.</summary>
        public static bool IsPending(string id) => id == "spire-top";
        /// <summary>Why the State booth is not placed (section 13: only at a gate section 12 names, and no rule picks its cell yet; it replaces no voxel).</summary>
        public const string BoothSkipped = "state-booth: not placed (section 13 names its block, the quay gate, but not its cell, and as an S piece it needs sim voxels first)";
        /// <summary>Section 13 landmarks this view-only slice does not place: S pieces with no voxels yet (they need sim voxels and a golden re-cut, like slice 4a's bridge).</summary>
        public static readonly string[] NotYet = { "state-booth (quay gate)", "state-barrier (quay gate)", "plate store crane", "perch gantry (east margin)", "scrap yard cranes" };

        /// <summary>F3 molten glow (`look smog`, HlMoltenGlow): where a ladle gantry vat's slag shows. The sim's Vat mark sits on the deck at the vat's centre; the
        /// mouth is the vat's rim, vatH over it (the kit's `foundry/vat/s4-h4` is 4 m tall), lifted a hair so the disc does not z-fight the rim. View only.</summary>
        public static Vector3 VatMouth(Mark m, int vatH) => new Vector3(m.X, m.Y + vatH + 0.1f, m.Z);

        public static string IdOf(LandmarkKind k) =>
            k == LandmarkKind.SmelterStack ? "smelter-stack" : k == LandmarkKind.CoolingTower ? "cooling-tower" : k == LandmarkKind.LadleGantry ? "ladle-gantry"
            : k == LandmarkKind.SpireTop ? "spire-top" : k == LandmarkKind.ConveyorBridge ? "conveyor-bridge" : "state-booth";

        public static string MeshName(string id, int lod) => Prefix + id + "-lod" + lod;

        /// <summary>The landmarks of a Foundry layout, in caster order: the stack, the four towers, the gantry, the spire top, the bridge (if built).</summary>
        public static List<LandmarkPlace> Place(FoundryLevel f, VoxelGrid g)
        {
            var o = new List<LandmarkPlace>();
            if (f == null || f.Profile == null || g == null) return o;
            var p = f.Profile;

            // the smelter stack over FoundryGen's Stack (Rust, an Ochre course every 12 m)
            var st = New(LandmarkKind.SmelterStack, p.Stack, G, G + p.ChimneyH, RInk.Rust, RInk.Ochre);
            st.Pivot = new Vector3(p.Stack.X0, G, p.Stack.Z0);
            st.Boxes.Add(Box(p.Stack, G, G + p.ChimneyH)); st.Inks = new[] { RInk.Rust, RInk.Ochre };
            o.Add(st);

            // the four cooling towers, each scaled to its own draws (radius and height read back from the voxels FoundryGen wrote)
            foreach (int tx in p.TowerX)
                foreach (int tz in p.TowerZ)
                {
                    if (!TowerSize(g, tx, tz, out int r, out int h) || r * 2 < p.TowerDLo - 1 || r * 2 > p.TowerDHi + 1 || h < p.TowerHLo || h > p.TowerHHi) continue;
                    var foot = new Rect2(tx - r, tz - r, tx + r, tz + r);
                    var t = New(LandmarkKind.CoolingTower, foot, G, G + h, RInk.Stone, RInk.Slate);
                    t.Pivot = new Vector3(foot.X0, G, foot.Z0); t.Scale = new Vector3(2f * r / TowerRefD, h / TowerRefH, 2f * r / TowerRefD);
                    t.Boxes.Add(Box(foot, G, G + h)); t.Cx = tx; t.Cz = tz; t.Rx = r; t.Inks = new[] { RInk.Stone };
                    o.Add(t);
                }

            // the ladle gantry over the gallery deck, its three legs and four vats (slag glow inside the rims)
            var ga = New(LandmarkKind.LadleGantry, p.Gallery, G, G + p.DeckY + p.VatH, RInk.Rust, RInk.Ochre);
            ga.Pivot = new Vector3(p.Gallery.X0, G, p.Gallery.Z0);
            ga.Boxes.Add(Box(p.Gallery, G + p.DeckY - p.GalleryThick, G + p.DeckY));
            foreach (int lx in p.GalleryLegX) ga.Boxes.Add(new[] { lx, G, p.GalleryLegZ, lx + p.LegSize, G + p.DeckY - p.GalleryThick, p.GalleryLegZ + p.LegSize });
            foreach (int vx in p.VatX) ga.Boxes.Add(new[] { vx, G + p.DeckY, p.VatZ, vx + p.VatSize, G + p.DeckY + p.VatH, p.VatZ + p.VatSize });
            ga.Inks = new[] { RInk.Deck, RInk.Rust, RInk.Ochre, RInk.WinWarm };
            o.Add(ga);

            // the spire top over the uplink tower and its GovRed light ring (pending id)
            int ux = p.Spire.CX - p.UplinkW / 2, uz = p.Spire.CZ - p.UplinkW / 2;
            var ringFoot = new Rect2(ux - 1, uz - 1, ux + p.UplinkW + 1, uz + p.UplinkW + 1);
            var sp = New(LandmarkKind.SpireTop, ringFoot, G + p.SpireH, G + p.UplinkTop, RInk.Slate, RInk.Slate);
            sp.Pending = IsPending(sp.Id); sp.State = true;
            sp.Pivot = new Vector3(ringFoot.X0, G + p.SpireH, ringFoot.Z0);
            sp.Boxes.Add(new[] { ux, G + p.SpireH, uz, ux + p.UplinkW, G + p.UplinkTop, uz + p.UplinkW });
            sp.Boxes.Add(new[] { ringFoot.X0, G + p.UplinkTop - 4, ringFoot.Z0, ringFoot.X1, G + p.UplinkTop - 3, ringFoot.Z1 });
            sp.Inks = new[] { RInk.Slate, RInk.AwnRed };
            o.Add(sp);

            // the conveyor bridge (slice 4a's voxels): 4 m modules along its north-south span, the module's +x turned to world +z
            var b = f.Bridge;
            if (b.Built && b.Rect.D > 0)
            {
                // look pass 2026-11-21: the landing lip's Rust body (a BridgeT-1 tall box past the joint) drew as a crate hanging off the far
                // wall with a facade window on its face. Pass 3: hiding only the body left its 1 m Ochre course as a slab floating on the wall,
                // so the bridge replaces the whole lip box and draws it as a landing (Lip below; Bake). The footprint spans bridge, joint and
                // lip (the sim keeps every voxel, as ever).
                var foot = b.Lip.W > 0 ? new Rect2(Mathf.Min(b.Rect.X0, b.Lip.X0), Mathf.Min(b.Rect.Z0, b.Lip.Z0), Mathf.Max(b.Rect.X1, b.Lip.X1), Mathf.Max(b.Rect.Z1, b.Lip.Z1)) : b.Rect;
                var br = New(LandmarkKind.ConveyorBridge, foot, G + b.Bottom, G + b.Top, RInk.Rust, RInk.Ochre);
                int n = Mathf.Max(1, Mathf.RoundToInt(b.Rect.D / BridgeModule));
                br.Modules = n; br.Yaw = -90f;
                br.Pivot = new Vector3(b.Rect.X1, G + b.Bottom, b.Rect.Z0);   // yaw -90: local +x is world +z, local +z is world -x
                br.Scale = new Vector3(b.Rect.D / (BridgeModule * n), (b.Top - b.Bottom) / BridgeModule, b.Rect.W / BridgeModule);
                br.Boxes.Add(Box(b.Rect, G + b.Bottom, G + b.Top)); br.Inks = new[] { RInk.Rust, RInk.Ochre };   // as FoundryStructure draws it
                if (b.Lip.W > 0 && LipPlate)
                {
                    br.Boxes.Add(Box(b.Lip, G + b.Bottom, G + b.Top));   // the whole lip: body and deck course
                    br.Lip = b.Lip; br.LipY0 = G + b.Bottom; br.LipY1 = G + b.Top;
                    br.LipWallZ = b.HeldSouth ? b.Lip.Z1 : b.Lip.Z0;     // the far hall: north of a south-held bridge, else south
                }
                o.Add(br);
            }
            // the State booth, the plate store crane, the perch gantry and the scrap cranes are not placed (NotYet)
            return o;
        }

        static LandmarkPlace New(LandmarkKind k, Rect2 foot, int y0, int y1, byte mass, byte trim) =>
            new LandmarkPlace { Kind = k, Id = IdOf(k), Foot = foot, Y0 = y0, Y1 = y1, MassInk = mass, TrimInk = trim };

        static int[] Box(Rect2 r, int y0, int y1) => new[] { r.X0, y0, r.Z0, r.X1, y1, r.Z1 };

        /// <summary>A tower's radius and height as FoundryGen drew them: the radius is the largest ring round the centre at grid row 12 (design
        /// 11 m, under the waist) whose cells are at least half Stone, so a pipe, rack or wall cell that cuts one axis run cannot read the
        /// radius short (fix round W, item b: the old shortest-of-four-axis-runs could read a metre under, leaving a stepped voxel rim outside
        /// the shell); the height is the centre column's top.</summary>
        public const int MeasureY = 12, MaxTowerR = 24;
        /// <summary>The street slab: the generators write design y at grid row 1 + y (FoundryGen.Box), and the street top is world y 1.</summary>
        public const int G = 1;
        public static bool TowerSize(VoxelGrid g, int cx, int cz, out int r, out int h)
        {
            r = 0; h = 0;   // h in design metres (the centre column's top row less the street slab)
            int my = MeasureY;
            if (g.Get(cx, my, cz) != RInk.Stone) return false;
            for (int rr = MaxTowerR; rr >= 1 && r == 0; rr--)
            {
                long lo = 4L * (rr - 1) * (rr - 1), hi = 4L * rr * rr; int all = 0, stone = 0;
                for (int z = cz - rr; z <= cz + rr; z++)
                    for (int x = cx - rr; x <= cx + rr; x++)
                    {
                        long dd = FoundryGen.Dd(x, z, cx, cz);
                        if (dd <= lo || dd > hi) continue;
                        all++; if (g.InBounds(x, my, z) && g.Get(x, my, z) == RInk.Stone) stone++;
                    }
                if (all > 0 && stone * 2 >= all) r = rr;
            }
            for (int y = g.H - 1; y >= G; y--) if (g.Get(cx, y, cz) != 0) { h = y + 1 - G; break; }
            return r > 0 && h > 1;
        }

        /// <summary>The grid cells a landmark replaces: its boxes' cells of its inks (and inside its disc), standing now.</summary>
        public static List<int> Cells(LandmarkPlace lp, VoxelGrid g)
        {
            var cells = new List<int>();
            foreach (var bx in lp.Boxes)
                for (int y = Mathf.Max(1, bx[1]); y < bx[4]; y++)
                    for (int z = bx[2]; z < bx[5]; z++)
                        for (int x = bx[0]; x < bx[3]; x++)
                        {
                            if (!g.InBounds(x, y, z)) continue;
                            byte c = g.Get(x, y, z);
                            if (c == 0 || (lp.Inks != null && System.Array.IndexOf(lp.Inks, c) < 0)) continue;
                            if (lp.Rx > 0 && FoundryGen.Dd(x, z, lp.Cx, lp.Cz) > 4L * lp.Rx * lp.Rx) continue;
                            cells.Add(g.Index(x, y, z));
                        }
            return cells;
        }

        /// <summary>A landmark's world point from its mesh's local one (scale, yaw, pivot).</summary>
        public static Vector3 ToWorld(LandmarkPlace lp, Vector3 local) => lp.Pivot + Quaternion.Euler(0f, lp.Yaw, 0f) * Vector3.Scale(local, lp.Scale);
    }

    // Kit plan slice 3: the Foundry landmarks in replace mode (plan section 1; ASSET-085, the scripted GLBs in Art/Meshes/FoundryKit/Landmarks
    // through HlMeshRefs). Each landmark mesh stands over the voxels FoundryLandmarks.Place says it replaces, and those voxels are left out of the
    // column meshes while it stands (the PlazaKit pattern: a KitMount in `kit` with no root of its own, so PlazaHide takes the cells out and
    // MountPlazaKit's restart never destroys this file's objects). The sim keeps every voxel for collision, sight and breaking. When any chunk
    // under a landmark falls or breaks, the whole mesh hides and its voxels show again (the falling piece and the rubble are voxels, as ever).
    // LOD by distance on the kit's rings (LOD0 to 64 m, LOD1 to 160, LOD2 past it; web 48 and 112); every landmark casts (8 at most); the
    // Netsight hologram (DistrictView.Override or NetsightView's ColumnSwap) does not remesh anything: the landmarks stay mounted and draw with the
    // hologram's material, as the columns do. On a break the mesh stays drawn until its columns have been remeshed with the voxels back, then
    // hides in the same KitTick (Update remeshes before it), so the landmark neither vanishes for a few frames nor draws twice.
    public sealed partial class DistrictView
    {
        sealed class Landmark
        {
            public LandmarkPlace Place; public KitMount Mount; public GameObject Root; public GameObject[] Lods = new GameObject[3];
            public Mesh[] Meshes = new Mesh[3]; public int[] Tris = new int[3]; public int Lod = -1; public bool Broken, Casts, PendingHide;
            public Material[][] Mats = new Material[3][];   // each LOD's own materials, put back when the hologram closes
        }

        Transform lmRoot; Material lmGovGlow, lmHolo; bool lmHidden;
        /// <summary>Look switch (as PlazaKitOn): false mounts no landmark, so the kit is skin mode only (tests of skin mode).</summary>
        public static bool LandmarksOn = true;
        readonly List<Landmark> lms = new List<Landmark>();

        /// <summary>GovRed for the State landmarks' trim and glow (art/style/hardlight-ink.md, canon colour), and the State glass gunmetal (Vault).</summary>
        public static Color LandmarkGovRed => Feel.HlPalette.GovRed;
        public static readonly Color LandmarkGunmetal = BoardPalette.Hex("3e4258");

        public int FoundryLandmarksPlaced => lms.Count;
        public int FoundryLandmarksLive { get { int n = 0; foreach (var l in lms) if (!l.Broken) n++; return n; } }
        /// <summary>Landmark renderers casting a shadow now (the drawn LOD of each standing landmark that casts).</summary>
        public int FoundryLandmarkCasters { get { int n = 0; foreach (var l in lms) if (!l.Broken && l.Casts && l.Lod >= 0 && l.Lods[l.Lod] != null && l.Lods[l.Lod].activeSelf) n++; return n; } }
        /// <summary>Triangles of every standing landmark at one LOD, and those drawn now.</summary>
        public int FoundryLandmarkTriangles(int lod) { int n = 0; foreach (var l in lms) if (!l.Broken) n += l.Tris[lod]; return n; }
        public int FoundryLandmarkTrianglesDrawn { get { int n = 0; foreach (var l in lms) if (!l.Broken && l.Lod >= 0) n += l.Tris[l.Lod]; return n; } }
        /// <summary>The mounted landmarks (tests): id, pending flag, LOD drawn, standing, triangles per LOD, the renderer of a LOD.</summary>
        public IEnumerable<(string id, bool pending, int lod, bool live, int[] tris)> FoundryLandmarkList { get { foreach (var l in lms) yield return (l.Place.Id, l.Place.Pending, l.Lod, !l.Broken, l.Tris); } }
        public MeshRenderer FoundryLandmarkRenderer(int i, int lod) => i >= 0 && i < lms.Count && lms[i].Lods[lod] != null ? lms[i].Lods[lod].GetComponent<MeshRenderer>() : null;
        public LandmarkPlace FoundryLandmarkPlace(int i) => i >= 0 && i < lms.Count ? lms[i].Place : null;
        /// <summary>The owner chunks of landmark i (tests break one).</summary>
        public int[] FoundryLandmarkChunks(int i) => i >= 0 && i < lms.Count ? lms[i].Mount.Chunks : null;
        /// <summary>True while grid cell i is left out of the column meshes (a standing, shown landmark replaces it).</summary>
        public bool FoundryLandmarkHides(int cell) { foreach (var l in lms) if (l.Mount.Active && System.Array.IndexOf(l.Mount.Cells, cell) >= 0) return true; return false; }
        /// <summary>True while the hologram draws on the landmarks (they stay mounted, in its material).</summary>
        public bool FoundryLandmarksHolo => lmHidden;
        /// <summary>Landmark i draws now (a broken one keeps drawing until its columns are remeshed).</summary>
        public bool FoundryLandmarkDrawn(int i) => i >= 0 && i < lms.Count && lms[i].Root != null && lms[i].Root.activeInHierarchy;
        /// <summary>True when the kit's hologram probe column is one a landmark touches (tests: it never is).</summary>
        public bool FoundryKitProbeOnLandmark => fkProbe != null && OnLandmarkColumn(fkProbe.gameObject);

        void MountLandmarks()
        {
            UnmountLandmarks();
            if (!LandmarksOn || fkRoot == null || district == null) return;
            var layout = district.Level.Foundry ?? FoundryLayout?.Invoke(district.Level.Seed);
            if (layout == null) return;
            var g = district.Grid;
            var places = FoundryLandmarks.Place(layout, g);
            if (places.Count == 0) return;
            if (fkMats == null) BuildKitMaterials();
            if (lmGovGlow == null)
            {
                lmGovGlow = new Material(Feel.HlPalette.Lit) { name = "foundry landmark gov glow", enableInstancing = true };
                lmGovGlow.SetColor("_BaseColor", LandmarkGovRed); lmGovGlow.SetFloat("_UseVertexColor", 1f);
                if (fkAtlas != null) lmGovGlow.SetTexture("_BaseMap", fkAtlas);
                lmGovGlow.SetColor("_EmissionColor", LandmarkGovRed);
                lmGovGlow.SetColor("_NetColor", new Color(0.27f, 0.88f, 1f, 0f));
            }
            lmRoot = new GameObject("foundry landmarks").transform;
            lmRoot.SetParent(transform, false);
            int casters = 0, C = VoxelGrid.Chunk;
            foreach (var lp in places)
            {
                var cells = FoundryLandmarks.Cells(lp, g);
                if (cells.Count == 0) continue;
                // it stands only while every chunk behind it stands (a view rebuilt after a break keeps that landmark's voxels)
                var owners = new List<int>(); bool ok = true;
                foreach (int cell in cells)
                {
                    int id = district.ChunkOf[cell];
                    if (id <= 1) continue;   // 0 empty, 1 the ground
                    var s = district.Chunks[id].State;
                    if (s == ChunkState.Falling || s == ChunkState.Gone) { ok = false; break; }
                    if (!owners.Contains(id)) owners.Add(id);
                }
                if (!ok || owners.Count == 0) continue;
                var l = new Landmark { Place = lp };
                if (!BakeLandmark(l)) continue;
                l.Casts = casters < FoundryLandmarks.MaxCasters; if (l.Casts) casters++;
                l.Root = new GameObject("landmark " + lp.Id); l.Root.transform.SetParent(lmRoot, false);
                for (int lod = 0; lod < 3; lod++)
                {
                    if (l.Meshes[lod] == null) continue;
                    var go = new GameObject("lod" + lod); go.transform.SetParent(l.Root.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = l.Meshes[lod];
                    var mr = go.AddComponent<MeshRenderer>();
                    bool glows = l.Meshes[lod].subMeshCount > 1;
                    mr.sharedMaterials = l.Mats[lod] = glows ? new[] { fkMats[0], lp.State ? lmGovGlow : fkMats[1] } : new[] { fkMats[0] };
                    mr.shadowCastingMode = l.Casts ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = true;
                    mr.renderingLayerMask |= Feel.HlLook.SpillLayer;
                    go.SetActive(false);
                    l.Lods[lod] = go;
                }
                int x0 = int.MaxValue, x1 = -1, z0 = int.MaxValue, z1 = -1;
                foreach (int i in cells) { int x = i % g.W, z = (i / g.W) % g.D; if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z; }
                l.Mount = new KitMount { Root = null, Chunks = owners.ToArray(), Cells = cells.ToArray(), Slot = KitSlot.Monument, Mesh = FoundryLandmarks.MeshName(lp.Id, 0),
                    Cx0 = Mathf.Max(0, (x0 - 1) / C), Cx1 = Mathf.Min(g.ChunksX - 1, (x1 + 1) / C), Cz0 = Mathf.Max(0, (z0 - 1) / C), Cz1 = Mathf.Min(g.ChunksZ - 1, (z1 + 1) / C) };
                kit.Add(l.Mount);
                lms.Add(l);
            }
            lmHidden = false;
            RemeshLandmarkColumns();   // at load, so no frame shows the voxels and the mesh together
            // the hologram probe (ColumnsSwapped) must not be a column these remesh (a break), or a remesh while the map is open would read as the map closing
            if (fkProbe != null && OnLandmarkColumn(fkProbe.gameObject))
                foreach (var kv in columns) if (!OnLandmarkColumn(kv.Value.go)) { fkProbe = kv.Value.go.GetComponent<MeshRenderer>(); break; }
            Debug.Log($"[kit] foundry landmarks: {lms.Count} of {places.Count} placed, {casters} casters; not yet: {string.Join(", ", FoundryLandmarks.NotYet)}");
        }

        bool OnLandmarkColumn(GameObject col)
        {
            foreach (var kv in columns)
            {
                if (kv.Value.go != col) continue;
                int cx = kv.Key % district.Grid.ChunksX, cz = kv.Key / district.Grid.ChunksX;
                foreach (var l in lms) if (cx >= l.Mount.Cx0 && cx <= l.Mount.Cx1 && cz >= l.Mount.Cz0 && cz <= l.Mount.Cz1) return true;
                return false;
            }
            return false;
        }

        /// <summary>Re-meshes now every column a landmark touches (mount, and tests; the hologram and a break go through the remesh queue).</summary>
        public void RemeshLandmarkColumns()
        {
            if (district == null) return;
            var g = district.Grid; var done = new HashSet<int>();
            foreach (var l in lms)
                for (int cz = l.Mount.Cz0; cz <= l.Mount.Cz1; cz++)
                    for (int cx = l.Mount.Cx0; cx <= l.Mount.Cx1; cx++)
                        if (done.Add(cz * g.ChunksX + cx)) { Remesh(cx, cz); g.Dirty[cz * g.ChunksX + cx] = false; }
        }

        void DirtyLandmark(Landmark l)
        {
            var g = district.Grid;
            for (int cz = l.Mount.Cz0; cz <= l.Mount.Cz1; cz++) for (int cx = l.Mount.Cx0; cx <= l.Mount.Cx1; cx++) g.Dirty[cz * g.ChunksX + cx] = true;
        }

        void UnmountLandmarks()
        {
            foreach (var l in lms)
            {
                // still in `kit`: the same district (MountPlazaKit clears `kit` on a new one), so its voxels come back through the remesh queue
                if (kit.Remove(l.Mount) && l.Mount.Active) DirtyLandmark(l);
                foreach (var m in l.Meshes) if (m != null) Gone(m);
            }
            if (lmRoot != null) Gone(lmRoot.gameObject);
            lmRoot = null; lms.Clear(); lmHidden = false; lmHolo = null;
        }

        void ReleaseLandmarks()
        {
            UnmountLandmarks();
            if (lmGovGlow != null) Gone(lmGovGlow);
            lmGovGlow = null;
        }

        /// <summary>A chunk fell or broke: every landmark standing on it goes for good and its voxels show again; its mesh draws on until its
        /// columns are remeshed (LandmarkTick hides it then).</summary>
        void LandmarkChunkGone(int id)
        {
            foreach (var l in lms)
            {
                if (l.Broken || System.Array.IndexOf(l.Mount.Chunks, id) < 0) continue;
                l.Broken = true; l.Mount.Active = false; l.PendingHide = true;
                DirtyLandmark(l);
            }
        }

        bool LandmarkDirty(Landmark l)
        {
            var g = district.Grid;
            for (int cz = l.Mount.Cz0; cz <= l.Mount.Cz1; cz++) for (int cx = l.Mount.Cx0; cx <= l.Mount.Cx1; cx++) if (g.Dirty[cz * g.ChunksX + cx]) return true;
            return false;
        }

        // The hologram's material, the one the columns draw with now: DistrictView.Override, or the swap NetsightView's ColumnSwap put on the probe.
        Material HoloMaterial() => Override != null ? Override : fkProbe != null ? fkProbe.sharedMaterial : null;

        void LandmarkMaterials(Material holo)
        {
            foreach (var l in lms)
                for (int k = 0; k < 3; k++)
                {
                    if (l.Lods[k] == null || l.Mats[k] == null) continue;
                    var mr = l.Lods[k].GetComponent<MeshRenderer>();
                    if (holo == null) { mr.sharedMaterials = l.Mats[k]; continue; }
                    var h = new Material[l.Mats[k].Length]; for (int i = 0; i < h.Length; i++) h[i] = holo;
                    mr.sharedMaterials = h;
                }
        }

        // The frame step (KitTick): the hologram's material on or off (no remesh), a broken landmark hidden once its columns are clean, the LODs.
        void LandmarkTick(bool hide)
        {
            if (lms.Count == 0) return;
            var holo = hide ? HoloMaterial() : null;
            if (hide != lmHidden || holo != lmHolo) { lmHidden = hide; lmHolo = holo; LandmarkMaterials(holo); }
            bool web = KitWeb;
            foreach (var l in lms)
            {
                if (l.PendingHide && !LandmarkDirty(l)) { l.PendingHide = false; if (l.Root != null) l.Root.SetActive(false); }
                if (l.Broken) continue;
                var f = l.Place.Foot;
                float d;
                if (fkEyeSet)
                {
                    float dx = Mathf.Max(Mathf.Max(f.X0 - fkEye.x, 0f), fkEye.x - f.X1), dz = Mathf.Max(Mathf.Max(f.Z0 - fkEye.z, 0f), fkEye.z - f.Z1);
                    d = Mathf.Sqrt(dx * dx + dz * dz);
                }
                else d = (web ? KitCatalog.Lod0Web : KitCatalog.Lod0Desktop) + KitCatalog.LodSlack + 1f;   // no camera yet: LOD1, as the kit
                int want = KitCatalog.LodFor(d, web, l.Lod < 0 ? KitCatalog.LodNone : l.Lod);
                if (l.Meshes[want] == null) want = l.Meshes[1] != null ? 1 : 0;
                if (want == l.Lod) continue;
                for (int k = 0; k < 3; k++) if (l.Lods[k] != null) l.Lods[k].SetActive(k == want);
                l.Lod = want;
            }
        }

        // ---- the meshes: the GLB's roles (COLOR_0 mass 1,0,0; trim 0,1,0; glow 0,0,1; glass 0,0,0) as vertex colours, baked into district space

        static readonly List<Vector3> lmV = new List<Vector3>(), lmN = new List<Vector3>();
        static readonly List<Color32> lmC = new List<Color32>();
        static readonly List<Vector2> lmUv = new List<Vector2>();
        static readonly List<int> lmSet = new List<int>(), lmGlow = new List<int>();

        bool BakeLandmark(Landmark l)
        {
            var lp = l.Place; int x = lp.Foot.CX;
            Color32 mass, trim, glass;
            if (lp.State)
            {
                mass = KitColour(lp.MassInk, x, 1); trim = Lin(LandmarkGovRed); glass = Lin(LandmarkGunmetal);
            }
            else
            {
                mass = KitColour(lp.MassInk, x, 1); trim = KitColour(lp.TrimInk, x, 2);
                glass = new Color32((byte)(mass.r * 0.3f), (byte)(mass.g * 0.3f), (byte)(mass.b * 0.3f), 255);
            }
            var glow = new Color32(255, 255, 255, 255);   // the glow material's colour (kit amber, or GovRed on State pieces); alpha 255: always lit (_KitWin)
            bool any = false;
            for (int lod = 0; lod < 3; lod++)
            {
                if (!HlMeshRefs.TryGet(FoundryLandmarks.MeshName(lp.Id, lod), out var src, out _) || src == null) continue;
                if (!src.isReadable) { Debug.LogWarning($"[kit] {src.name} is not readable: the landmark keeps its voxels"); continue; }
                var m = Bake(src, lp, mass, trim, glass, glow, out int tris);
                if (m == null) continue;
                m.name = "landmark " + lp.Id + " lod" + lod;
                l.Meshes[lod] = m; l.Tris[lod] = tris; any = true;
            }
            if (!any) return false;
            if (l.Meshes[0] == null || l.Meshes[1] == null || l.Meshes[2] == null)
                for (int lod = 0; lod < 3; lod++) if (l.Meshes[lod] == null) { int k = l.Meshes[1] != null ? 1 : l.Meshes[0] != null ? 0 : 2; l.Tris[lod] = l.Tris[k]; }
            return true;
        }

        static Color32 Lin(Color c) { c.a = 1f; c = c.linear; c.a = 1f; return c; }

        /// <summary>The lip's deck plate (exactly its voxel box, so flush with the deck and in line with it) and two knee brackets: wedges
        /// from the wall's face, the box's full height there, to nothing at the plate's open edge, inside the lip's own cells.</summary>
        static void LipLanding(LandmarkPlace lp, Color32 trim, Color32 mass, Vector2 uv0, Vector2 uv1, Vector2 massUv)
        {
            var r = lp.Lip; float y0 = lp.LipY0, y1 = lp.LipY1, yc = y1 - 1f, zw = lp.LipWallZ, ze = zw == r.Z0 ? r.Z1 : r.Z0;
            float du = (uv1.x - uv0.x) / FoundryLandmarks.BridgeModule, dv = r.W > 0 ? (uv1.y - uv0.y) / r.W : 0f;
            var mid = (uv0 + uv1) * 0.5f;   // the plate's edges: one plank texel, so they read as a plain nosing
            System.Func<Vector3, Vector3, Vector2> plank = (p, nr) => Mathf.Abs(nr.y) > 0.5f ? new Vector2(uv0.x + Mathf.Abs(p.z - ze) * du, uv0.y + (r.X1 - p.x) * dv) : mid;
            Hex(Corners(r.X0, r.X1, yc, yc, y1, y1, r.Z0, r.Z1), trim, plank);
            System.Func<Vector3, Vector3, Vector2> flat = (p, nr) => massUv;
            float t = FoundryLandmarks.LipBracketT, inset = FoundryLandmarks.LipBracketIn;
            foreach (float bx in new[] { r.X0 + inset, r.X1 - inset - t })
            {
                // a wedge: at the wall it runs from y0 to the plate's underside, at the open edge it closes to the underside
                var c = new Vector3[8];
                c[0] = new Vector3(bx, y0, zw); c[1] = new Vector3(bx + t, y0, zw); c[2] = new Vector3(bx + t, yc, ze); c[3] = new Vector3(bx, yc, ze);
                c[4] = new Vector3(bx, yc, zw); c[5] = new Vector3(bx + t, yc, zw); c[6] = new Vector3(bx + t, yc, ze); c[7] = new Vector3(bx, yc, ze);
                Hex(c, mass, flat);
            }
        }

        static Vector3[] Corners(float x0, float x1, float yb0, float yb1, float yt0, float yt1, float z0, float z1) => new[]
        {
            new Vector3(x0, yb0, z0), new Vector3(x1, yb0, z0), new Vector3(x1, yb1, z1), new Vector3(x0, yb1, z1),
            new Vector3(x0, yt0, z0), new Vector3(x1, yt0, z0), new Vector3(x1, yt1, z1), new Vector3(x0, yt1, z1),
        };

        static readonly int[][] HexFaces = { new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 }, new[] { 1, 2, 6, 5 }, new[] { 2, 3, 7, 6 }, new[] { 3, 0, 4, 7 } };

        /// <summary>A six-faced solid (corners: bottom 0-3, top 4-7, as Corners) into the bake lists, hard normals, every face wound outward; a
        /// face that has collapsed to a line (a wedge's edge) is left out.</summary>
        static void Hex(Vector3[] c, Color32 col, System.Func<Vector3, Vector3, Vector2> uvOf)
        {
            var mid = Vector3.zero; foreach (var p in c) mid += p; mid /= 8f;
            foreach (var f in HexFaces)
            {
                Vector3 a = c[f[0]], b = c[f[1]], d = c[f[2]], e = c[f[3]];
                var nrm = Vector3.Cross(b - a, d - a) + Vector3.Cross(d - a, e - a);
                if (nrm.sqrMagnitude < 1e-6f) continue;
                var fc = (a + b + d + e) * 0.25f;
                if (Vector3.Dot(nrm, fc - mid) < 0f) { nrm = -nrm; var q = b; b = e; e = q; }
                nrm.Normalize();
                int i0 = lmV.Count;
                foreach (var p in new[] { a, b, d, e }) { lmV.Add(p); lmN.Add(nrm); lmC.Add(col); lmUv.Add(uvOf(p, nrm)); }
                // Unity's front face: cross(b - a, c - a) along the normal
                AddTri(i0, i0 + 1, i0 + 2, nrm); AddTri(i0, i0 + 2, i0 + 3, nrm);
            }
        }

        static void AddTri(int a, int b, int c, Vector3 nrm)
        {
            var g = Vector3.Cross(lmV[b] - lmV[a], lmV[c] - lmV[a]);
            if (g.sqrMagnitude < 1e-8f) return;   // a wedge's collapsed corner
            if (Vector3.Dot(g, nrm) < 0f) { lmSet.Add(a); lmSet.Add(c); lmSet.Add(b); } else { lmSet.Add(a); lmSet.Add(b); lmSet.Add(c); }
        }

        /// <summary>A GLB landmark in district space: glTFast's x negation folded back, the roles coloured, the triangles wound to their normals,
        /// repeated Modules times along local x (the bridge), scaled, turned and moved to the pivot. Two submeshes when any role glows.</summary>
        public static Mesh Bake(Mesh src, LandmarkPlace lp, Color32 mass, Color32 trim, Color32 glass, Color32 glow, out int tris)
        {
            tris = 0;
            var v = src.vertices; var n = src.normals; var uv = src.uv; var col = src.colors;
            if (v.Length == 0) return null;
            bool hasN = n != null && n.Length == v.Length, hasUv = uv != null && uv.Length == v.Length, hasC = col != null && col.Length == v.Length;
            var idx = new List<int>(); for (int sm = 0; sm < src.subMeshCount; sm++) idx.AddRange(src.GetTriangles(sm));
            var role = new byte[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i].x = -v[i].x; if (hasN) n[i].x = -n[i].x;
                var c = hasC ? col[i] : Color.red;
                role[i] = (byte)(c.r > 0.5f && c.g < 0.5f && c.b < 0.5f ? 0 : c.g > 0.5f && c.r < 0.5f && c.b < 0.5f ? 1 : c.b > 0.5f && c.r < 0.5f && c.g < 0.5f ? 2 : c.r < 0.5f && c.g < 0.5f && c.b < 0.5f ? 3 : 0);
            }
            var rot = Quaternion.Euler(0f, lp.Yaw, 0f); var s = lp.Scale; var inv = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            lmV.Clear(); lmN.Clear(); lmC.Clear(); lmUv.Clear(); lmSet.Clear(); lmGlow.Clear();
            for (int k = 0; k < Mathf.Max(1, lp.Modules); k++)
            {
                int b = lmV.Count; var off = new Vector3(k * FoundryLandmarks.BridgeModule, 0f, 0f);
                for (int i = 0; i < v.Length; i++)
                {
                    lmV.Add(lp.Pivot + rot * Vector3.Scale(v[i] + off, s));
                    lmN.Add(hasN ? (rot * Vector3.Scale(n[i], inv)).normalized : Vector3.up);
                    lmC.Add(role[i] == 0 ? mass : role[i] == 1 ? trim : role[i] == 2 ? glow : glass);
                    lmUv.Add(hasUv ? uv[i] : Vector2.zero);
                }
                for (int t = 0; t + 2 < idx.Count; t += 3)
                {
                    int a = idx[t], c1 = idx[t + 1], c2 = idx[t + 2];
                    // the fold mirrored the piece: wind each triangle to face its normals (or flip it, with no normals)
                    var gn = Vector3.Cross(v[c1] - v[a], v[c2] - v[a]);
                    bool swap = hasN ? Vector3.Dot(gn, n[a] + n[c1] + n[c2]) < 0f : true;
                    if (swap) { int q = c1; c1 = c2; c2 = q; }
                    var list = role[a] == 2 ? lmGlow : lmSet;
                    list.Add(b + a); list.Add(b + c1); list.Add(b + c2);
                }
            }
            if (lp.Lip.W > 0)
            {
                // the landing (pass 3): the deck plate takes the deck top's planks from the module (u along the bridge, v across it), the
                // brackets a flat mass texel
                Vector2 deckUv0 = Vector2.zero, deckUv1 = Vector2.zero, massUv = Vector2.zero; bool deck = false; int masses = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    if (role[i] == 0 && hasUv && hasN && Mathf.Abs(n[i].y) < 0.1f) { massUv += uv[i]; masses++; }   // the middle of the sides' texels, off their edge lines
                    if (role[i] != 1 || !hasN || n[i].y < 0.9f || !hasUv) continue;
                    if (!deck) { deckUv0 = deckUv1 = uv[i]; deck = true; } else { deckUv0 = Vector2.Min(deckUv0, uv[i]); deckUv1 = Vector2.Max(deckUv1, uv[i]); }
                }
                LipLanding(lp, trim, mass, deckUv0, deckUv1, masses > 0 ? massUv / masses : massUv);
            }
            var m = new Mesh { indexFormat = lmV.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(lmV); m.SetNormals(lmN); m.SetColors(lmC); m.SetUVs(0, lmUv);
            bool glows = lmGlow.Count > 0;
            m.subMeshCount = glows ? 2 : 1;
            m.SetTriangles(lmSet, 0, false);
            if (glows) m.SetTriangles(lmGlow, 1, false);
            m.RecalculateBounds();
            tris = (lmSet.Count + lmGlow.Count) / 3;
            m.UploadMeshData(true);
            return m;
        }
    }
}
