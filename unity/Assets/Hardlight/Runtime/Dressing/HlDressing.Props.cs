using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    // The Scenario ink props (art/hardlight/meshes/v3, ASSET-035) in the street: AC units on the upper walls, glass skybridges
    // across the avenues, dumpster-and-crate stacks at the wall foot. Placement reads the same district grid and seed hash as the
    // procedural dressing (never the sim's RNG), nothing here has a collider, every instance shares one mesh and one instanced
    // material. A prop sits above the mech's headroom (AC, bridge) or at the wall foot (dumpster, the mech tramples it like a crate).
    public sealed partial class HlDressing
    {
        public const int MaxAc = 90, MaxBridges = 6, MaxDumpsters = 14;
        public int AcCount, BridgeCount, DumpsterCount;
        public readonly List<(int a, int b)> BridgeChunks = new List<(int, int)>();   // the wall chunks each skybridge is set into (tests read it)
        readonly HashSet<Vector3> tripoAc = new HashSet<Vector3>();
        readonly List<(GameObject go, int chunk, int chunk2)> props = new List<(GameObject, int, int)>();
        Material acMat, bridgeMat, dumpMat;
        Transform propsRoot;
        int dumpsters;

        static Material PropMat(TripoAsset a, Material cached, float gain)
        {
            if (cached != null) return cached;
            var m = TripoKit.MakeMaterial(a, Hardlight.InkKit.Ink.Orange);
            m.SetColor("_BaseColor", new Color(gain, gain, gain, 1f));
            m.SetFloat("_HatchDensity", 0.7f);
            return m;
        }

        void BuildProps(District d, int seed)
        {
            props.Clear(); tripoAc.Clear(); BridgeChunks.Clear(); AcCount = BridgeCount = 0;
            propsRoot = new GameObject("tripo props").transform; propsRoot.SetParent(transform, false); regions[-4] = propsRoot.gameObject;
            var ac = TripoKit.Get(TripoPart.AcUnit);
            if (ac != null)
            {
                acMat = PropMat(ac, acMat, 1.25f);
                var n = 0; int seen = 0, total = 0;
                foreach (var it0 in Items) if (it0.Kind == Kind.AcUnit) total++;
                int stride = Mathf.Max(1, Mathf.CeilToInt(total / (float)MaxAc));   // every stride-th unit, so they spread over the whole district and not just its first rows
                foreach (var it in Items)
                {
                    if (it.Kind != Kind.AcUnit || n >= MaxAc || seen++ % stride != 0) continue;
                    var dir = new Vector3(DX[it.Dir], 0, DZ[it.Dir]);
                    // a pair of units on a bracket, 2.4 m wide, back flat on the wall (the mesh faces +Z after its yaw)
                    var root = new GameObject("ac unit");
                    root.transform.SetParent(propsRoot, false);
                    root.transform.SetPositionAndRotation(it.Pos - dir * 0.55f, Quaternion.LookRotation(dir, Vector3.up));
                    TripoKit.Mount(root.transform, ac, TripoKit.Yaw[(int)TripoPart.AcUnit], 2.4f, new Vector3(0.5f, 0.5f, 0f), Vector3.zero, acMat, "mesh");
                    props.Add((root, it.Chunk, 0));
                    tripoAc.Add(it.Pos); n++;
                }
                AcCount = n;
            }
            BuildBridges(d, seed);
        }

        // Spans: at some level above the street, a wall on each side of an open gap 8 to 30 m wide with nothing standable
        // under it for the mech's headroom and a free box for the tube. At most MaxBridges, one per 48 m cell.
        void BuildBridges(District d, int seed)
        {
            var br = TripoKit.Get(TripoPart.Skybridge);
            if (br == null) return;
            bridgeMat = PropMat(br, bridgeMat, 1.3f);
            var g = d.Grid; var cells = new HashSet<int>();
            for (int y = (int)Headroom + 4; y < g.H - 6 && BridgeCount < MaxBridges; y += 2)
                for (int z = 3; z < g.D - 3 && BridgeCount < MaxBridges; z++)
                    for (int x = 3; x < g.W - 3 && BridgeCount < MaxBridges; x++)
                        for (int axis = 0; axis < 2; axis++)
                        {
                            int dx = axis == 0 ? 1 : 0, dz = axis == 0 ? 0 : 1;
                            if (g.Get(x, y, z) != 0 || g.Get(x - dx, y, z - dz) == 0 || g.Get(x - dx, y + 1, z - dz) == 0 || g.Get(x - dx, y + 2, z - dz) == 0) continue;
                            uint h = Hash(x, y, z, 900 + axis, seed);
                            if (h % 400 > 6) continue;
                            int span = 0, ex = 0, ez = 0;
                            for (int s = 1; s <= 30; s++)
                            {
                                int px = x + dx * s, pz = z + dz * s;
                                if (!g.InBounds(px, y, pz)) { span = -1; break; }
                                if (g.Get(px, y, pz) != 0) { span = s; ex = px; ez = pz; break; }
                                for (int k = 1; k <= 3; k++) if (g.Get(px, y + k, pz) != 0) { span = -1; break; }
                                if (span < 0) break;
                            }
                            if (span < 8 || g.Get(ex, y + 1, ez) == 0 || g.Get(ex, y + 2, ez) == 0 || !cells.Add((x / 48) * 1000 + z / 48)) continue;
                            // open below along the whole gap, for the mech's height under it
                            bool open = true;
                            for (int s = 0; s < span && open; s++)
                                for (int k = 1; k <= (int)Headroom && open; k++) if (g.Get(x + dx * s, y - k, z + dz * s) != 0) open = false;
                            if (!open) continue;
                            PlaceBridge(d, br, new Vector3(x + 0.5f, y, z + 0.5f), new Vector3(ex + 0.5f, y, ez + 0.5f), axis, x - dx, y, z - dz, ex, ez);
                        }
        }

        // (x, y, z) and (ex, y, ez) are the two wall cells the tube is set into: it hangs off both and goes when either goes
        void PlaceBridge(District d, TripoAsset br, Vector3 a, Vector3 b, int axis, int x, int y, int z, int ex, int ez)
        {
            var mid = (a + b) * 0.5f; float len = (b - a).magnitude + 1.2f;   // half a metre into each wall
            // raw mesh: long axis X (1.0), height Y (0.45), width Z (0.65); yaw 0 puts the length along X, 90 along Z
            var bb = br.Mesh.bounds;
            var go = new GameObject("skybridge");
            go.transform.SetParent(propsRoot, false);
            var rot = Quaternion.Euler(0, axis == 0 ? 0f : 90f, 0);
            var scale = new Vector3(len / bb.size.x, 3.8f / bb.size.y, 4.4f / bb.size.z);
            go.transform.localScale = scale; go.transform.localRotation = rot;
            go.transform.localPosition = new Vector3(mid.x, y + 1.9f, mid.z) - rot * Vector3.Scale(bb.center, scale);
            go.AddComponent<MeshFilter>().sharedMesh = br.Mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = bridgeMat; mr.shadowCastingMode = ShadowCastingMode.On;
            props.Add((go, Chunk(d, x, y + 1, z), Chunk(d, ex, y + 1, ez)));
            BridgeChunks.Add((props[props.Count - 1].chunk, props[props.Count - 1].chunk2));
            BridgeCount++;
        }

        // A dumpster-and-crates stack in place of a crate box now and then (about one in four, capped); the footprint grows
        // so the mech tramples it like any crate.
        bool TryDumpster(GameObject go, in Item it, Vector3 n, out Item big)
        {
            big = it;
            var a = TripoKit.Get(TripoPart.Dumpster);
            if (a == null || dumpsters >= MaxDumpsters) return false;
            uint h = Hash((int)(it.Pos.x * 4), (int)it.Pos.y, (int)(it.Pos.z * 4), 31, 5);
            if (h % 8 != 0) return false;
            dumpMat = PropMat(a, dumpMat, 1.25f);
            float width = 2.6f; int tilt = (int)(h >> 4) % 11 - 5;
            big.Size = new Vector3(width, 1.6f, width * 0.85f);
            big.Pos = it.Pos + n * (width * 0.4f - it.Size.z * 0.5f);
            go.transform.SetPositionAndRotation(big.Pos, Quaternion.Euler(0, Quaternion.LookRotation(n, Vector3.up).eulerAngles.y + tilt * 3f, 0));
            TripoKit.Mount(go.transform, a, TripoKit.Yaw[(int)TripoPart.Dumpster], width, new Vector3(0.5f, 0f, 0.5f), new Vector3(0, -it.Size.y * 0.5f, 0), dumpMat, "mesh");
            dumpsters++; DumpsterCount = dumpsters;
            return true;
        }

        // A chunk broke (fallInto null: its props go) or let go (they ride its piece down; a skybridge also set into a chunk
        // that still stands snaps and goes).
        void PropsOf(int chunk, Transform fallInto)
        {
            foreach (var p in props)
            {
                if (!p.go || (p.chunk != chunk && p.chunk2 != chunk)) continue;
                bool rides = fallInto != null && p.chunk == chunk && (p.chunk2 == 0 || p.chunk2 == chunk);
                if (rides) p.go.transform.SetParent(fallInto, true); else p.go.SetActive(false);
            }
        }

        public int PropChunk(int i) => props[i].chunk;
        public int PropChunk2(int i) => props[i].chunk2;
        public GameObject PropObject(int i) => props[i].go;
        public int PropCount => props.Count;
    }
}
