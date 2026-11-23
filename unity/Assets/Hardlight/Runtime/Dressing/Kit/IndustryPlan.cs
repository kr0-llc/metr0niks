using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // One mesh slice E's view mounts (design/plans/2026-11-22-foundry-industry-e.md s5): the GLB's base name (Art/Meshes/FoundryKit/<Dir>/
    // <Mesh>-lod0..2.glb), its pivot in world metres (Y over the street top), its quarter turn (Unity's Euler y 90 x Quarter), the X stretch a
    // module run takes, the 64 m kit chunk it merges into, the piece it draws and that piece's holder cells (D parts: hide when one falls).
    public struct IndustryInstance
    {
        public string Mesh, Dir; public float X, Y, Z, StretchX; public int Quarter, ChunkX, ChunkZ; public bool Solid; public IndustryKind Kind; public string Group;
        public List<int[]> Holders;
    }

    // Pure placement for slice E's view: FoundryLevel.Industry to mesh instances. Engine-free and reads only Gen's records (the grid is the
    // truth; a mesh replaces voxels only inside its box, TDD-D52). Its own id table, so the kit's K15 ids stay as they are. The tech-artist's
    // DistrictView.Industry mounts these; until it lands the voxels draw as blocks (IndustryView.On is the switch the mount and captures read).
    public static class IndustryPlan
    {
        public const int Chunk = 64;   // the kit's chunk meshes (DistrictView.Kit)

        /// The mesh base name and folder each kind draws; null for a kind the view assembles from parts (the height gate) or none.
        public static (string Mesh, string Dir, bool Centre) MeshOf(IndustryKind k)
        {
            switch (k)
            {
                case IndustryKind.GiantPipe: return ("kit-f-giant-pipe", "Pipes", true);
                case IndustryKind.Bellows: return ("kit-f-giant-pipe-bellows", "Pipes", true);
                case IndustryKind.Cradle: return ("kit-f-pipe-cradle", "Pipes", true);
                case IndustryKind.EndHousing: return ("kit-f-pipe-end-housing", "Pipes", true);
                case IndustryKind.PipeRack3: return ("kit-f-pipe-rack-3", "Pipes", true);
                case IndustryKind.BridgeTower: return ("kit-f-pipe-bridge-tower", "Pipes", true);
                case IndustryKind.BridgeSpan: return ("kit-f-pipe-bridge-truss-8", "Pipes", true);
                case IndustryKind.ValveCluster: return ("kit-f-valve-cluster", "Pipes", true);
                case IndustryKind.Hopper: return ("kit-f-hopper", "Conveyor", false);
                case IndustryKind.TransferTower: return ("kit-f-transfer-tower", "Conveyor", false);
                case IndustryKind.TransferTower4: return ("kit-f-transfer-tower-4way", "Conveyor", false);
                case IndustryKind.Trestle: return ("kit-f-conveyor-trestle", "Conveyor", false);
                case IndustryKind.Gallery: return ("kit-f-conveyor-gallery", "Conveyor", false);
                case IndustryKind.SlewingCrane: return ("kit-f-slewing-crane", "Cranes", true);
                case IndustryKind.SlewingJib: return ("kit-f-slewing-crane-jib", "Cranes", true);
                case IndustryKind.PortalCrane: return ("kit-f-portal-crane", "Cranes", true);
                case IndustryKind.PortalJib: return ("kit-f-portal-crane-jib", "Cranes", true);
                case IndustryKind.YardGantry: return ("kit-f-yard-gantry-parked", "Cranes", true);
                case IndustryKind.YardGantryBridge: return ("kit-f-yard-gantry-bridge-parked", "Cranes", true);
                case IndustryKind.Tank12: return ("kit-f-tank-farm-tank-12", "Props", true);
                case IndustryKind.BundWall: return ("kit-f-bund-wall", "Props", true);
                case IndustryKind.FanUnit: return ("kit-f-fan-unit", "Props", true);
                case IndustryKind.Transformer: return ("kit-f-transformer", "Props", true);
                case IndustryKind.BottleRack: return ("kit-f-bottle-rack", "Props", true);
                case IndustryKind.YardMast16: return ("kit-f-yard-mast-16", "Props", true);
                case IndustryKind.YardMast20: return ("kit-f-yard-mast-20", "Props", true);
                default: return (null, null, false);
            }
        }

        public static List<IndustryInstance> Build(FoundryLevel f)
        {
            var o = new List<IndustryInstance>();
            if (f == null) return o;
            foreach (var pc in f.Industry)
            {
                var r = pc.Rect;
                if (pc.Kind == IndustryKind.HeightGate) { Gate(o, pc); continue; }
                if (pc.Kind == IndustryKind.BridgeSpan) { Run(o, pc, "kit-f-pipe-bridge-truss-8", 8, pc.Bottom); continue; }
                if (pc.Kind == IndustryKind.Gallery) { Run(o, pc, "kit-f-conveyor-gallery", 4, pc.Bottom); continue; }
                var (mesh, dir, centre) = MeshOf(pc.Kind);
                float x, z;
                if (centre) { x = (r.X0 + r.X1) * 0.5f; z = (r.Z0 + r.Z1) * 0.5f; }
                else Corner(pc, out x, out z);
                float y = pc.Solid ? 0f : pc.Bottom;
                if (pc.Kind == IndustryKind.SlewingJib || pc.Kind == IndustryKind.PortalJib) { var h = pc.Holders[0]; x = h[0] + 0.5f; z = h[2] + 0.5f; y = h[1] + 1; }
                if (pc.Kind == IndustryKind.YardGantryBridge) y = pc.Bottom;
                o.Add(Inst(mesh, dir, x, y, z, Quarter(pc), 1f, pc));
            }
            return o;
        }

        // A lower-left pivot's world point: the local origin turned with the piece (IndustryShapes.Turn's corner).
        static void Corner(IndustryPiece pc, out float x, out float z)
        {
            var r = pc.Rect; var sh = IndustryShapes.Of(pc.Kind);
            switch (pc.Yaw)
            {
                case 1: x = r.X0; z = r.Z0 + sh.W; break;
                case 2: x = r.X0 + sh.W; z = r.Z0 + sh.D; break;
                case 3: x = r.X0 + sh.D; z = r.Z0; break;
                default: x = r.X0; z = r.Z0; break;
            }
        }

        // The jib's mesh is authored along +z (its quarter turns it to the piece's heading: 0 east, 1 south, 2 west, 3 north); other meshes
        // along +x, as their pieces.
        static int Quarter(IndustryPiece pc) => pc.Kind == IndustryKind.SlewingJib || pc.Kind == IndustryKind.PortalJib ? (pc.Yaw + 1) & 3 : pc.Yaw;

        // A module run (truss 8 m, gallery 4 m) along the piece's long side, n = round(len / module) modules stretched to fit.
        static void Run(List<IndustryInstance> o, IndustryPiece pc, string mesh, int module, int y)
        {
            var r = pc.Rect; bool alongX = r.W >= r.D; int len = alongX ? r.W : r.D, n = Math.Max(1, (len + module / 2) / module);
            float step = len / (float)n, s = step / module;
            for (int i = 0; i < n; i++)
            {
                float a = (alongX ? r.X0 : r.Z0) + step * i;
                float x = alongX ? a : r.X0, z = alongX ? r.Z0 : a + step;   // lower-left at the run's start (along z: the module turned once)
                if (mesh.EndsWith("truss-8")) { x = alongX ? a + step * 0.5f : (r.X0 + r.X1) * 0.5f; z = alongX ? (r.Z0 + r.Z1) * 0.5f : a + step * 0.5f; }
                o.Add(Inst(mesh, mesh.Contains("conveyor") ? "Conveyor" : "Pipes", x, y, z, alongX ? 0 : 1, s, pc));
            }
        }

        // The 24 m height gate: two posts outside the street, two beam ends and six 4 m beam modules (ASSET-099 r2 height-gate-24).
        static void Gate(List<IndustryInstance> o, IndustryPiece pc)
        {
            var r = pc.Rect; float x = r.X0 + 0.5f, cz = (r.Z0 + r.Z1) * 0.5f;
            foreach (float u in new[] { -12.5f, 12.5f })
            {
                o.Add(Inst("kit-f-height-gate-post", "Props", x, 0f, cz + u, 1, 1f, pc));
                o.Add(Inst("kit-f-height-gate-beam-end", "Props", x, 0f, cz + u, u < 0 ? 1 : 3, 1f, pc));
            }
            for (int i = 0; i < 6; i++) o.Add(Inst("kit-f-height-gate-beam-4", "Props", x, 0f, cz - 10f + 4f * i, 1, 1f, pc));
        }

        static IndustryInstance Inst(string mesh, string dir, float x, float y, float z, int q, float s, IndustryPiece pc) => new IndustryInstance
        {
            Mesh = mesh, Dir = dir, X = x, Y = y, Z = z, Quarter = q & 3, StretchX = s, Solid = pc.Solid, Kind = pc.Kind, Group = pc.Group, Holders = pc.Holders,
            ChunkX = (int)Math.Floor(x / Chunk), ChunkZ = (int)Math.Floor(z / Chunk),
        };
    }

    /// <summary>Slice E's view switch (tests and captures): the mount draws the industry meshes when on. The voxels are the truth either way.</summary>
    public static class IndustryView
    {
        public static bool On = true;
    }
}
