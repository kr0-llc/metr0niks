using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // One mesh or code-built box slice G's view mounts (design/plans/2026-11-23-foundry-war-works-g.md s6): a canon GLB's base name
    // (Art/Meshes/FoundryKit/<Dir>/<Mesh>-lod0..2.glb) with its pivot in world metres (Y over the street top) and quarter turn, or, for a piece
    // whose r2 art has not landed (Placeholder), a box in its role colour (Role: Slate machine parts, Ochre crane steel, Stone walls, Rust cars
    // and wrecks, GovRed State lamps and beacons: kr0 2026-11-23, the Ministry owns the works). The 64 m kit chunk it merges into, the piece
    // it draws and that piece's holder cells (D parts: hide when one falls).
    public struct WorksInstance
    {
        public string Mesh, Dir, Role; public float X, Y, Z; public int Quarter, ChunkX, ChunkZ; public bool Solid, Placeholder; public WorksKind Kind; public string Group;
        public int[] Box;   // a placeholder's box (x0, y0, z0, x1, y1, z1 world metres, y 0 the first metre over the street); null for a mesh
        public List<int[]> Holders;
    }

    // Pure placement for slice G's view: FoundryLevel.Works to mesh instances and placeholder boxes. Engine-free and reads only Gen's records
    // (the grid is the truth; a mesh replaces voxels only inside its box, TDD-D52). Its own id table, so the kit's K15 ids and slice E's
    // IndustryPlan stay as they are. The tech-artist's DistrictView.Works mounts these; until it lands the voxels draw as blocks (WorksView.On
    // is the switch the mount and captures read). The cut (W3's alcove) has no instance: the hall's voxels are already gone.
    // The fixed-map bake (authored map M6) writes FoundryLevel.Works itself: each piece's Id, Tag (solid, view or cut), Rect, Yaw and Boxes.
    public static class WorksPlan
    {
        public const int Chunk = 64;   // the kit's chunk meshes (DistrictView.Kit)

        /// The canon mesh and folder a kind draws (lower-left pivot, as the pieces jsons), or null for a placeholder.
        public static (string Mesh, string Dir) MeshOf(WorksKind k)
        {
            switch (k)
            {
                case WorksKind.ThighCradle: return ("kit-f-limb-cradle-thigh", "Works");
                case WorksKind.ShinCradle: return ("kit-f-limb-cradle-shin", "Works");
                case WorksKind.ForearmCradle: return ("kit-f-limb-cradle-forearm", "Works");
                case WorksKind.PlateRack: return ("kit-f-plate-rack", "Works");
                case WorksKind.Transformer: return ("kit-f-transformer", "Props");
                case WorksKind.TankCar: return ("kit-f-tank-car", "Props");
                default: return (null, null);
            }
        }

        /// The role colour a placeholder box draws in.
        public static string RoleOf(WorksKind k)
        {
            switch (k)
            {
                case WorksKind.GateLamp: case WorksKind.Beacon: return "GovRed";
                case WorksKind.RunwayLeg: case WorksKind.Runway: case WorksKind.RunwayLoad: return "Ochre";
                case WorksKind.BlastWall: case WorksKind.BufferStop: case WorksKind.Fence: return "Stone";
                case WorksKind.TankCar: case WorksKind.Flatcar: case WorksKind.FlatcarThigh: case WorksKind.TorsoCar: case WorksKind.WreckTarget: case WorksKind.SidingTrack: case WorksKind.Turnout: case WorksKind.LineTrack: return "Rust";
                default: return "Slate";
            }
        }

        public static List<WorksInstance> Build(FoundryLevel f)
        {
            var o = new List<WorksInstance>();
            if (f == null) return o;
            foreach (var pc in f.Works)
            {
                if (pc.Cut) continue;
                var (mesh, dir) = MeshOf(pc.Kind);
                if (mesh != null)
                {
                    Corner(pc, out float x, out float z);
                    o.Add(Inst(mesh, dir, null, x, 0f, z, pc.Yaw, pc));
                    continue;
                }
                foreach (var b in pc.Boxes)
                    o.Add(Inst(null, null, b, (b[0] + b[3]) * 0.5f, b[1], (b[2] + b[5]) * 0.5f, pc.Yaw, pc));
            }
            return o;
        }

        // A lower-left pivot's world point: the local origin turned with the piece (IndustryShapes.Turn's corner).
        static void Corner(WorksPiece pc, out float x, out float z)
        {
            var r = pc.Rect; var sh = WorksShapes.Of(pc.Kind);
            switch (pc.Yaw)
            {
                case 1: x = r.X0; z = r.Z0 + sh.W; break;
                case 2: x = r.X0 + sh.W; z = r.Z0 + sh.D; break;
                case 3: x = r.X0 + sh.D; z = r.Z0; break;
                default: x = r.X0; z = r.Z0; break;
            }
        }

        static WorksInstance Inst(string mesh, string dir, int[] box, float x, float y, float z, int q, WorksPiece pc) => new WorksInstance
        {
            Mesh = mesh, Dir = dir, Box = box, Role = RoleOf(pc.Kind), X = x, Y = y, Z = z, Quarter = q & 3, Solid = pc.Solid, Placeholder = mesh == null,
            Kind = pc.Kind, Group = pc.Group, Holders = pc.Holders, ChunkX = (int)Math.Floor(x / Chunk), ChunkZ = (int)Math.Floor(z / Chunk),
        };
    }

    /// <summary>Slice G's view switch (tests and captures): the mount draws the works' meshes and boxes when on. The voxels are the truth either way.</summary>
    public static class WorksView
    {
        public static bool On = true;
    }
}
