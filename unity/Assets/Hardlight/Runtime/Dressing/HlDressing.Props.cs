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
            BuildRoofs(d, seed);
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


        // ---- roof props (look 5, item 5): one per building roof, by kind. Placed on the flat top of a building (the connected cells whose
        // topmost solid sits at the same height) where Gen left room: the voxels Gen already put on a roof stay.

        public struct Roof { public BuildingKind Kind; public RoofKind Prop; public Vector3 Pos; public float Yaw; public int Chunk, Area; }
        public readonly List<Roof> Roofs = new List<Roof>();
        public const int MinRoofArea = 60;

        // Half the footprint (x, z) of each roof prop, metres.
        public static Vector2 RoofHalf(RoofKind k)
        {
            switch (k)
            {
                case RoofKind.TankPair: return new Vector2(3.0f, 1.7f);
                case RoofKind.AcBank: return new Vector2(4.2f, 1.4f);
                case RoofKind.Dish: return new Vector2(2.0f, 2.0f);
                case RoofKind.Mast: return new Vector2(1.6f, 1.6f);
                case RoofKind.Garden: return new Vector2(3.4f, 3.4f);
                default: return Vector2.zero;
            }
        }

        public static void PlaceRoofs(District d, int seed, List<Roof> roofs)
        {
            roofs.Clear();
            if (!LookProfile.Kinds) return;
            var g = d.Grid; var lv = d.Level; int W = g.W, D = g.D;
            var top = new short[W * D];
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int y = g.H - 1; while (y >= 0 && g.Get(x, y, z) == 0) y--;
                    top[z * W + x] = (short)y;
                }
            var lab = new int[W * D]; var stack = new Stack<int>(); int next = 0;
            for (int i = 0; i < lab.Length; i++)
            {
                int ty = top[i];
                if (lab[i] != 0 || ty < 6) continue;
                lab[i] = ++next; stack.Push(i);
                int area = 0, minX = W, maxX = 0, minZ = D, maxZ = 0;
                var cells = new List<int>();
                while (stack.Count > 0)
                {
                    int c = stack.Pop(), cx = c % W, cz = c / W;
                    area++; cells.Add(c);
                    if (cx < minX) minX = cx; if (cx > maxX) maxX = cx; if (cz < minZ) minZ = cz; if (cz > maxZ) maxZ = cz;
                    for (int k = 0; k < 4; k++)
                    {
                        int px = cx + DX[k], pz = cz + DZ[k];
                        if (px < 0 || pz < 0 || px >= W || pz >= D) continue;
                        int n = pz * W + px;
                        if (lab[n] == 0 && top[n] == ty) { lab[n] = next; stack.Push(n); }
                    }
                }
                if (area < MinRoofArea || maxX - minX > 90 || maxZ - minZ > 90) continue;     // a plaza or a deck, not a roof
                int mx = (minX + maxX) / 2, mz = (minZ + maxZ) / 2;
                byte topByte = g.Get(i % W, ty, i / W);
                if (topByte == Hardlight.Gen.Ink.Garden || topByte == Hardlight.Gen.Ink.Deck || topByte == Hardlight.Gen.Ink.Podium || topByte == Hardlight.Gen.Ink.Pave
                    || topByte == Hardlight.Gen.Ink.Street || topByte == Hardlight.Gen.Ink.Lane || topByte == Hardlight.Gen.Ink.Pillar || topByte == Hardlight.Gen.Ink.Rail) continue;
                var band = BuildingKinds.BandOf(lv, mx);
                if (band == Band.Podium && BuildingKinds.IsVault(lv, mx, mz)) continue;
                var kind = BuildingKinds.Of(band, g.Get(mx, ty - 1, mz) != 0 ? g.Get(mx, ty - 1, mz) : g.Get(i % W, ty - 1, i / W));
                var prop = BuildingKinds.RoofOf(kind);
                if (prop == RoofKind.None) continue;
                uint h = Hash(minX, ty, minZ, 700, seed);
                bool turn = (h & 1) == 1;
                var half = RoofHalf(prop); if (turn) half = new Vector2(half.y, half.x);
                for (int t = 0; t < 10; t++)
                {
                    int px = t == 0 ? mx : minX + 2 + (int)((h >> (t * 3)) % (uint)Mathf.Max(1, maxX - minX - 3));
                    int pz = t == 0 ? mz : minZ + 2 + (int)((h >> (t * 3 + 11)) % (uint)Mathf.Max(1, maxZ - minZ - 3));
                    int ix = Mathf.CeilToInt(half.x), iz = Mathf.CeilToInt(half.y);
                    bool fits = true;
                    for (int dz = -iz; dz <= iz && fits; dz++)
                        for (int dx = -ix; dx <= ix && fits; dx++)
                        {
                            int qx = px + dx, qz = pz + dz;
                            fits = qx >= 0 && qz >= 0 && qx < W && qz < D && lab[qz * W + qx] == next;
                        }
                    if (!fits) continue;
                    roofs.Add(new Roof { Kind = kind, Prop = prop, Pos = new Vector3(px + 0.5f, ty + 1f, pz + 0.5f), Yaw = turn ? 90f : 0f, Chunk = Chunk(d, px, ty, pz), Area = area });
                    break;
                }
            }
        }

        void BuildRoofs(District d, int seed)
        {
            PlaceRoofs(d, seed, Roofs);
            var b = new MeshB { Linear = LookProfile.Kinds };   // roof props read as their hex, like the walls
            foreach (var r in Roofs)
            {
                b.Clear(); RoofMesh(b, r.Prop);
                var go = new GameObject("roof " + r.Prop);
                go.transform.SetParent(propsRoot, false);
                go.transform.SetPositionAndRotation(r.Pos, Quaternion.Euler(0, r.Yaw, 0));
                Emit(go, "lit", b, litMat, true);
                props.Add((go, r.Chunk, 0));
            }
        }

        static void RoofMesh(MeshB b, RoofKind k)
        {
            Color C(string hex) => HlPalette.Hex(hex);
            var id = Quaternion.identity; var dark = C("2a2a40"); var metal = C("8d90a8");
            switch (k)
            {
                case RoofKind.TankPair:
                    foreach (float sx in new[] { -1.6f, 1.6f })
                    {
                        b.Box(new Vector3(sx, 4.2f, 0), id, new Vector3(2.4f, 2.8f, 2.4f), C("8a6a58"));
                        b.Box(new Vector3(sx, 5.7f, 0), id, new Vector3(2.0f, 0.3f, 2.0f), C("5a463e"));
                        foreach (float lx in new[] { -0.9f, 0.9f }) foreach (float lz in new[] { -0.9f, 0.9f }) b.Box(new Vector3(sx + lx, 0.8f, lz), id, new Vector3(0.25f, 1.6f, 0.25f), dark);
                    }
                    b.Box(new Vector3(0, 3.4f, 0), id, new Vector3(1.6f, 0.2f, 0.2f), dark);
                    break;
                case RoofKind.AcBank:
                    b.Box(new Vector3(0, 0.15f, 0), id, new Vector3(8.2f, 0.3f, 2.2f), dark);
                    for (int i = 0; i < 4; i++)
                    {
                        float cx = -3.1f + i * 2.07f;
                        b.Box(new Vector3(cx, 1.2f, 0), id, new Vector3(1.8f, 1.8f, 1.8f), metal);
                        b.Box(new Vector3(cx, 2.12f, 0), id, new Vector3(1.3f, 0.1f, 1.3f), dark);
                        b.Box(new Vector3(cx, 1.2f, 0.92f), id, new Vector3(1.3f, 1.2f, 0.06f), dark);
                    }
                    break;
                case RoofKind.Dish:
                    b.Box(new Vector3(0, 0.5f, 0), id, new Vector3(1.4f, 1.0f, 1.4f), dark);
                    b.Box(new Vector3(0, 1.8f, 0), id, new Vector3(0.28f, 2.2f, 0.28f), dark);
                    b.Box(new Vector3(0, 3.5f, 0.3f), Quaternion.Euler(-40f, 0, 0), new Vector3(3.6f, 0.2f, 3.6f), C("cfc4ad"));
                    b.Box(new Vector3(0, 4.1f, 1.2f), Quaternion.Euler(-40f, 0, 0), new Vector3(0.14f, 0.14f, 1.8f), dark);
                    break;
                case RoofKind.Mast:
                    b.Box(new Vector3(0, 0.2f, 0), id, new Vector3(2.4f, 0.4f, 2.4f), dark);
                    b.Box(new Vector3(0, 5.0f, 0), id, new Vector3(0.36f, 9.2f, 0.36f), dark);
                    b.Box(new Vector3(0.6f, 7.2f, 0), id, new Vector3(2.4f, 0.22f, 0.22f), dark);
                    b.Box(new Vector3(1.7f, 6.85f, 0), id, new Vector3(0.9f, 0.6f, 1.5f), C("1d1b2c"));
                    b.Box(new Vector3(1.7f, 6.85f, 0.78f), id, new Vector3(0.5f, 0.4f, 0.08f), C("6f7da0"));
                    b.Box(new Vector3(0, 9.8f, 0), id, new Vector3(0.3f, 0.3f, 0.3f), BuildingKinds.StateRed);
                    break;
                case RoofKind.Garden:
                    b.Box(new Vector3(0, 0.3f, 0), id, new Vector3(6.4f, 0.6f, 6.4f), C("3d6258"));
                    b.Box(new Vector3(0, 0.65f, 0), id, new Vector3(6.0f, 0.12f, 6.0f), C("5f8c76"));
                    foreach (var tp in new[] { new Vector2(-1.6f, -1.2f), new Vector2(1.4f, 1.5f) })
                    {
                        b.Box(new Vector3(tp.x, 1.7f, tp.y), id, new Vector3(0.4f, 2.0f, 0.4f), C("5a4a3a"));
                        b.Box(new Vector3(tp.x, 3.6f, tp.y), Quaternion.Euler(0, 45f, 0), new Vector3(2.4f, 2.4f, 2.4f), C("4f6a4a"));
                    }
                    break;
            }
        }

        public int PropChunk(int i) => props[i].chunk;
        public int PropChunk2(int i) => props[i].chunk2;
        public GameObject PropObject(int i) => props[i].go;
        public int PropCount => props.Count;
    }
}
