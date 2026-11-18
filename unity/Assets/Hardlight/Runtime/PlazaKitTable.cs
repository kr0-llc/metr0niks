using Hardlight.Gen;

namespace Hardlight.Runtime
{
    // Which street-kit mesh (art/hardlight/meshes/street-kit, ASSET-050 and the m3 meshes of ASSET-069) stands in for each breakable of the uplink area (GDD-D121,
    // design/city-planning.md section 11), and how it is fitted. Pure data and arithmetic: no scene, no sim state. The sim keeps the voxel
    // chunk for collision and breaking; DistrictView.PlazaKit hides the voxels and mounts the mesh over the same box, and falls back to
    // the voxel box when a slot has no mesh or the mesh is not in HlMeshRefs.
    public enum KitSlot : byte { Mast, Monument, Board, Kiosk, Barricade, Van, Ambulance, Patrol, Planter, TrainCar }

    public readonly struct KitFit
    {
        /// <summary>The GLB name (no extension) in Art/Meshes and HlMeshRefs, or null: the voxel box stays (the reason is in Why).</summary>
        public readonly string Mesh;
        /// <summary>The mesh's natural size in metres in its own axes (x across, y up, z along; front +Z), from the kit README.</summary>
        public readonly float NatX, NatY, NatZ;
        /// <summary>The size it is scaled to, same axes: section 11's size where the README's natural size differs.</summary>
        public readonly float TarX, TarY, TarZ;
        /// <summary>True when the mesh's long axis is its x (the barricade); false when it is z (vehicles, the train car).</summary>
        public readonly bool LongAxisX;
        /// <summary>A yaw added to the box orientation, for a GLB whose scene node turns the mesh (0 for the kit: decimate.py bakes the yaw).</summary>
        public readonly float Yaw;
        /// <summary>Section 11's footprint of the box along the mesh's long axis (0: no footprint rule), and the height cap.</summary>
        public readonly float BoxLong, MaxHeight;
        public readonly string Why;

        public KitFit(string mesh, float nx, float ny, float nz, float tx, float ty, float tz, bool longX, float boxLong, float maxH, string why = "")
        { Mesh = mesh; NatX = nx; NatY = ny; NatZ = nz; TarX = tx; TarY = ty; TarZ = tz; LongAxisX = longX; Yaw = 0f; BoxLong = boxLong; MaxHeight = maxH; Why = why; }

        public bool HasMesh => Mesh != null;
        public float ScaleX => TarX / NatX;
        public float ScaleY => TarY / NatY;
        public float ScaleZ => TarZ / NatZ;
    }

    public static class PlazaKitTable
    {
        public const string KitDir = "art/hardlight/meshes/street-kit";

        // Natural sizes are the kit README's table (the grimy-future m3 meshes, ASSET-069, kept by kr0 2026-11-18). Targets: the mast is 14 m
        // (section 11); the kiosk 4 m; the barricade is scaled to the box's 8 m length (x 8/4.3, the same on y and z); the patrol car is
        // 6.5 m wide, so x is scaled to section 11's 5 m slot (x 0.77, as the README says) with its natural height and 10 m length; the
        // ambulance keeps its natural 4.3 x 4.2 x 10; the metroliner car is 5 x 5 x 26 (x and y scaled, about 0.78 and 0.83).
        static readonly KitFit[] table =
        {
            /* Mast     */ new KitFit("street-mast", 2.8f, 14.0f, 5.9f, 2.8f, 14.0f, 5.9f, false, 0f, 14f),
            /* Monument */ new KitFit(null, 0, 0, 0, 0, 0, 0, false, 0f, 0f, "no kit mesh (the README: van, planter and State monument were not asked for)"),
            /* Board    */ new KitFit(null, 0, 0, 0, 0, 0, 0, false, 0f, 0f, "no kit mesh; the boards slice dresses the poster boards from RaidLevel.Props"),
            /* Kiosk    */ new KitFit("street-kiosk", 3.4f, 4.0f, 3.7f, 3.4f, 4.0f, 3.7f, false, 0f, 4f),
            /* Barricade*/ new KitFit("street-barricade", 4.3f, 1.5f, 1.2f, 8.0f, 2.791f, 2.233f, true, 8f, 3f),
            /* Van      */ new KitFit(null, 0, 0, 0, 0, 0, 0, false, 0f, 0f, "no kit mesh (no van in the kit); the voxel van stays"),
            /* Ambulance*/ new KitFit("street-ambulance", 4.3f, 4.2f, 10.0f, 4.3f, 4.2f, 10.0f, false, 10f, 4.5f),
            /* Patrol   */ new KitFit("street-patrol-car", 6.5f, 3.9f, 10.0f, 5.0f, 3.9f, 10.0f, false, 10f, 4.5f),
            /* Planter  */ new KitFit(null, 0, 0, 0, 0, 0, 0, false, 0f, 0f, "no kit mesh (no planter in the kit); the voxel planter and tree stay"),
            /* TrainCar */ new KitFit("street-metroliner-car", 6.4f, 6.0f, 26.0f, 5.0f, 5.0f, 26.0f, false, 26f, 5f),
        };

        /// <summary>Variant c of the metroliner pod (heavier roof cables, the kit README: 6.0 x 5.8 x 26), fitted to the same 5 x 5 x 26 car. Pod b
        /// (the TrainCar slot) stays the main car; PodCAt picks which car of the three wears c.</summary>
        public static readonly KitFit TrainPodC = new KitFit("street-metro-pod-c", 6.0f, 5.8f, 26.0f, 5.0f, 5.0f, 26.0f, false, 26f, 5f);

        /// <summary>True for the one car of the three (0 to 2) that is pod c on this seed: a hash of the seed, so the same raid always dresses the
        /// same car and the pick moves from seed to seed. View only; the sim never reads it.</summary>
        public static bool PodCAt(int seed, int car)
        {
            uint h = (uint)seed * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return car == (int)(h % 3u);
        }

        /// <summary>The megacorp tint for the kiosk and vending machine materials. The m3 meshes bake a magenta panel; multiplying crew pink
        /// #ff4f9a (hue 333) by this tint gives hue about 292, 41 degrees off crew pink toward violet (test in HardlightPlazaKitTests).</summary>
        public static readonly UnityEngine.Color MegacorpTint = new UnityEngine.Color(0.55f, 0.8f, 1f, 1f);

        public static int Count => table.Length;
        public static KitFit Of(KitSlot s) => table[(int)s];

        public static KitSlot SlotOf(PropKind k)
        {
            switch (k)
            {
                case PropKind.Mast: return KitSlot.Mast;
                case PropKind.Monument: return KitSlot.Monument;
                case PropKind.Board: return KitSlot.Board;
                case PropKind.Kiosk: return KitSlot.Kiosk;
                case PropKind.Barricade: return KitSlot.Barricade;
                case PropKind.Van: return KitSlot.Van;
                case PropKind.Ambulance: return KitSlot.Ambulance;
                case PropKind.Patrol: return KitSlot.Patrol;
                default: return KitSlot.Planter;
            }
        }

        /// <summary>The world yaw about Y that lays the mesh's long axis along the box's: the box lies along x when its width is at least its depth.
        /// Yaw 90 turns +Z to +x and +x to -z, so a long-z mesh on an x-long box (and a long-x mesh on a z-long box) takes 90.</summary>
        public static float YawFor(in KitFit f, bool boxAlongX) => (f.LongAxisX == boxAlongX ? 0f : 90f) + f.Yaw;

        /// <summary>The GLB names the table uses, once each (for the import and Rebuild Mesh Refs checks).</summary>
        public static System.Collections.Generic.List<string> MeshNames()
        {
            var l = new System.Collections.Generic.List<string>();
            foreach (var f in table) if (f.HasMesh && !l.Contains(f.Mesh)) l.Add(f.Mesh);
            l.Add(TrainPodC.Mesh);
            return l;
        }
    }
}
