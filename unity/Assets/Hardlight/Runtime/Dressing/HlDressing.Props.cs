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
        public readonly List<Hardlight.Gen.Rect2> BridgeSpans = new List<Hardlight.Gen.Rect2>();   // each skybridge's cells on the ground, grown by its half width (tests read it)
        /// <summary>The Foundry's glazed skybridges keep this far (metres) from the kit's conveyor bridge when the kit is off (fix round W, item a).</summary>
        public const int SkybridgeClear = 8;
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
            props.Clear(); tripoAc.Clear(); BridgeChunks.Clear(); BridgeSpans.Clear(); AcCount = BridgeCount = 0;
            propsRoot = new GameObject("tripo props").transform; propsRoot.SetParent(transform, false); regions[-4] = propsRoot.gameObject;
            var ac = TripoKit.Get(TripoPart.AcUnit);
            if (ac != null)
            {
                acMat = PropMat(ac, acMat, 1.25f);
                var n = 0; int seen = 0, total = 0;
                foreach (var it0 in Items) if (it0.Kind == Kind.AcUnit && !SeatHides(it0)) total++;
                int stride = Mathf.Max(1, Mathf.CeilToInt(total / (float)MaxAc));   // every stride-th unit, so they spread over the whole district and not just its first rows
                foreach (var it in Items)
                {
                    if (it.Kind != Kind.AcUnit || SeatHides(it) || n >= MaxAc || seen++ % stride != 0) continue;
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
            // the Foundry (fix round W, item a; section 13 K15): with `look kit` on there is no glazed tube at all (not one of the kit's ids);
            // with it off, none within SkybridgeClear of the conveyor bridge, which stands where the kit would put it
            Hardlight.Gen.Rect2? keep = null;
            if (d.Level != null && d.Level.Profile == Hardlight.Gen.ProfileId.FoundryBelt)
            {
                if (LookProfile.Kit) return;
                var f = d.Level.Foundry ?? DistrictView.FoundryLayout?.Invoke(d.Level.Seed);
                if (f != null && f.Bridge.Built) keep = f.Bridge.Rect.Grow(SkybridgeClear);
            }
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
                            var spanRect = new Hardlight.Gen.Rect2(Mathf.Min(x, ex) - 2, Mathf.Min(z, ez) - 2, Mathf.Max(x, ex) + 3, Mathf.Max(z, ez) + 3);
                            if (keep.HasValue && keep.Value.Overlaps(spanRect)) continue;
                            BridgeSpans.Add(spanRect);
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
        public const float DumpsterWidth = 2.6f;
        /// True for a crate the dumpster takes over (one in eight by position; MaxDumpsters caps the build), with its tilt in 3 degree steps.
        public static bool DumpsterPick(in Item it, out int tilt)
        {
            uint h = Hash((int)(it.Pos.x * 4), (int)it.Pos.y, (int)(it.Pos.z * 4), 31, 5);
            tilt = (int)(h >> 4) % 11 - 5;
            return h % 8 == 0;
        }

        bool TryDumpster(GameObject go, in Item it, Vector3 n, out Item big)
        {
            big = it;
            var a = TripoKit.Get(TripoPart.Dumpster);
            if (a == null || dumpsters >= MaxDumpsters) return false;
            if (!DumpsterPick(it, out int tilt)) return false;
            dumpMat = PropMat(a, dumpMat, 1.25f);
            float width = DumpsterWidth;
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
            UcTake(chunk);   // the Undercity pieces on the chunk: their regions rebuild without them (UndercityDressing)
            foreach (var p in props)
            {
                if (!p.go || (p.chunk != chunk && p.chunk2 != chunk)) continue;
                bool rides = fallInto != null && p.chunk == chunk && (p.chunk2 == 0 || p.chunk2 == chunk);
                if (rides) p.go.transform.SetParent(fallInto, true); else p.go.SetActive(false);
            }
        }


        // ---- roof props (look 5, item 5): one per building roof, by kind. Placed on the flat top of a building (the connected cells whose
        // topmost solid sits at the same height) where Gen left room: the voxels Gen already put on a roof stay.

        public struct Roof { public BuildingKind Kind; public RoofKind Prop; public Vector3 Pos; public float Yaw; public int Chunk, Area; public int Group; public bool Second, Rect; public Vector4 Box; }   // Box: the roof's x0, z0, x1, z1 (crown); Rect: it fills its box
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
                case RoofKind.WaterTower: return new Vector2(1.8f, 1.8f);
                case RoofKind.Antenna: return new Vector2(1.3f, 1.3f);
                case RoofKind.VentStack: return new Vector2(1.6f, 1.1f);
                case RoofKind.Shack: return new Vector2(3.0f, 2.3f);
                case RoofKind.LampMast: return new Vector2(0.8f, 0.8f);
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
                bool variety = LookProfile.Roofs;
                if (variety) { var set = BuildingKinds.RoofSet(kind); prop = set[(int)((h >> 20) % (uint)set.Length)]; }
                bool rect = area >= 0.9f * (maxX - minX + 1) * (maxZ - minZ + 1);
                var box = new Vector4(minX, minZ, maxX + 1, maxZ + 1);
                int first = roofs.Count;
                bool turn = (h & 1) == 1;
                var half = RoofHalf(prop); if (turn) half = new Vector2(half.y, half.x);
                for (int t = 0; t < 10; t++)
                {
                    int px = t == 0 ? mx : minX + 2 + (int)((h >> (t * 3)) % (uint)Mathf.Max(1, maxX - minX - 3));
                    int pz = t == 0 ? mz : minZ + 2 + (int)((h >> ((t * 3 + 11) & 31)) % (uint)Mathf.Max(1, maxZ - minZ - 3));
                    int ix = Mathf.CeilToInt(half.x), iz = Mathf.CeilToInt(half.y);
                    bool fits = true;
                    for (int dz = -iz; dz <= iz && fits; dz++)
                        for (int dx = -ix; dx <= ix && fits; dx++)
                        {
                            int qx = px + dx, qz = pz + dz;
                            fits = qx >= 0 && qz >= 0 && qx < W && qz < D && lab[qz * W + qx] == next;
                        }
                    if (!fits) continue;
                    roofs.Add(new Roof { Kind = kind, Prop = prop, Pos = new Vector3(px + 0.5f, ty + 1f, pz + 0.5f), Yaw = turn ? 90f : 0f, Chunk = Chunk(d, px, ty, pz), Area = area, Group = next, Rect = rect, Box = box });
                    break;
                }
                // a second prop on the same roof (share LookProfile.RoofVariety), clear of the first by a metre
                if (!variety || roofs.Count == first || ((h >> 24) & 255) >= (uint)(LookProfile.RoofVariety * 256f)) continue;
                var p0 = roofs[first]; var h0 = RoofHalf(p0.Prop); if (p0.Yaw != 0f) h0 = new Vector2(h0.y, h0.x);
                var set2 = BuildingKinds.SecondSet(kind); if (set2.Length == 0) continue;
                uint h2 = Hash(minX, ty, minZ, 701, seed);
                var prop2 = set2[(int)((h2 >> 3) % (uint)set2.Length)];
                var half2 = RoofHalf(prop2);
                for (int t = 0; t < 12; t++)
                {
                    int px = minX + 2 + (int)((h2 >> ((t * 5) & 31)) % (uint)Mathf.Max(1, maxX - minX - 3));
                    int pz = minZ + 2 + (int)((Hash(t, ty, minZ, 702, seed) >> 7) % (uint)Mathf.Max(1, maxZ - minZ - 3));
                    if (Mathf.Abs(px + 0.5f - p0.Pos.x) < h0.x + half2.x + 1f && Mathf.Abs(pz + 0.5f - p0.Pos.z) < h0.y + half2.y + 1f) continue;
                    int ix = Mathf.CeilToInt(half2.x), iz = Mathf.CeilToInt(half2.y);
                    bool fits = true;
                    for (int dz = -iz; dz <= iz && fits; dz++)
                        for (int dx = -ix; dx <= ix && fits; dx++)
                        {
                            int qx = px + dx, qz = pz + dz;
                            fits = qx >= 0 && qz >= 0 && qx < W && qz < D && lab[qz * W + qx] == next;
                        }
                    if (!fits) continue;
                    roofs.Add(new Roof { Kind = kind, Prop = prop2, Pos = new Vector3(px + 0.5f, ty + 1f, pz + 0.5f), Yaw = 0f, Chunk = p0.Chunk, Area = area, Group = next, Second = true, Rect = rect, Box = box });
                    break;
                }
            }
        }

        // One object (one draw) per roof: its props and, under LookProfile.Roofs, its crown, merged into one mesh around the first prop.
        void BuildRoofs(District d, int seed)
        {
            PlaceRoofs(d, seed, Roofs);
            if (landmarkCols != null) DroppedOnLandmarks += KitCover.DropOnLandmarks(landmarkCols, Roofs);   // fix round W (b)
            // the Undercity pass's roof clutter stands on the Undercity roofs instead (UndercityDressing): this dressing's Roofs are the ones it
            // draws; PlaceRoofs (pure, the seed pin) is unchanged
            if (builtUc) SteppedAsideRoofs = Roofs.RemoveAll(r => UndercityDressing.RoofStepsAside(r, d.Level));
            var b = new MeshB();
            for (int i = 0; i < Roofs.Count;)
            {
                var r0 = Roofs[i]; b.Clear();
                int j = i;
                for (; j < Roofs.Count && Roofs[j].Group == r0.Group; j++) RoofMesh(b, Roofs[j].Prop, Roofs[j].Pos - r0.Pos, Quaternion.Euler(0, Roofs[j].Yaw, 0));
                if (LookProfile.Roofs && r0.Rect && CrownSeated(d.Grid, r0)) CrownMesh(b, r0.Kind, new Vector2(r0.Box.x - r0.Pos.x, r0.Box.y - r0.Pos.z), new Vector2(r0.Box.z - r0.Pos.x, r0.Box.w - r0.Pos.z), Hash((int)r0.Box.x, (int)r0.Pos.y, (int)r0.Box.y, 703, seed));
                var go = new GameObject("roof " + r0.Prop);
                go.transform.SetParent(propsRoot, false);
                go.transform.SetPositionAndRotation(r0.Pos, Quaternion.identity);
                Emit(go, "lit", b, litMat, true);
                props.Add((go, r0.Chunk, 0));
                i = j;
            }
        }

        /// S1 (float lint): the crown runs along the box edge, so every cell of that edge must be roof (solid under the crown, open at it);
        /// a box with a notch, a step or a lower deck on its edge draws no crown (it would hang over the gap).
        static bool CrownSeated(Hardlight.Gen.VoxelGrid g, in Roof r)
        {
            int y = Mathf.RoundToInt(r.Pos.y) - 1, x0 = (int)r.Box.x, z0 = (int)r.Box.y, x1 = (int)r.Box.z, z1 = (int)r.Box.w;
            bool Cell(int x, int z) => g.Get(x, y, z) != 0 && g.Get(x, y + 1, z) == 0;
            for (int x = x0; x < x1; x++) if (!Cell(x, z0) || !Cell(x, z1 - 1)) return false;
            for (int z = z0; z < z1; z++) if (!Cell(x0, z) || !Cell(x1 - 1, z)) return false;
            return true;
        }

        /// How far past the roof edge a megacorp crown fin hangs (m): clear of the mech's body at the edge (kr0 web report c90e851d).
        public const float FinGap = 2.0f;

        // The crown along a rectangular roof's edge (local to the roof object; lo, hi: the box corners in x, z), by kind: a broken low
        // parapet on a noodle shack, a coped parapet on a clinic, a parapet and a bare sign frame on transit, a stepped parapet with corner
        // piers and a red flag on the State annex, a glass fin on a megacorp tower.
        internal static void CrownMesh(MeshB b, BuildingKind k, Vector2 lo, Vector2 hi, uint h)
        {
            Color C(string hex) => HlPalette.Hex(hex);
            var id = Quaternion.identity; var trim = BuildingKinds.TrimOf(k); var dark = C("2a2a40");
            float w = hi.x - lo.x, dd = hi.y - lo.y, t = 0.45f;
            if (w < 6f || dd < 6f) return;
            void Edge(float height, Color c, float gaps)
            {
                // four runs, inset half a thickness; gaps > 0 breaks a run into hash-chosen pieces
                for (int e = 0; e < 4; e++)
                {
                    bool alongX = e < 2; float len = alongX ? w : dd;
                    int pieces = gaps > 0f ? Mathf.Max(2, Mathf.RoundToInt(len / 4f)) : 1;
                    for (int p = 0; p < pieces; p++)
                    {
                        if (gaps > 0f && ((h >> ((e * 7 + p) & 31)) & 3) == 0) continue;
                        float a0 = len * p / pieces, a1 = len * (p + 1) / pieces, mid = (a0 + a1) * 0.5f, seg = a1 - a0;
                        var centre = alongX ? new Vector3(lo.x + mid, height * 0.5f, e == 0 ? lo.y + t * 0.5f : hi.y - t * 0.5f)
                                            : new Vector3(e == 2 ? lo.x + t * 0.5f : hi.x - t * 0.5f, height * 0.5f, lo.y + mid);
                        b.Box(centre, id, alongX ? new Vector3(seg, height, t) : new Vector3(t, height, seg), c);
                    }
                }
            }
            switch (k)
            {
                case BuildingKind.Noodle: Edge(0.7f, Color.Lerp(trim, dark, 0.35f), 1f); break;
                case BuildingKind.Clinic:
                    Edge(1.0f, trim, 0f);
                    b.Box(new Vector3((lo.x + hi.x) * 0.5f, 1.08f, lo.y + 0.25f), id, new Vector3(w + 0.2f, 0.16f, 0.7f), BuildingKinds.StateCream);
                    b.Box(new Vector3((lo.x + hi.x) * 0.5f, 1.08f, hi.y - 0.25f), id, new Vector3(w + 0.2f, 0.16f, 0.7f), BuildingKinds.StateCream);
                    break;
                case BuildingKind.Transit:
                    {
                        Edge(0.9f, Color.Lerp(trim, dark, 0.2f), 0f);
                        // a bare sign frame on one long edge: two posts and two rails, 4 m up
                        bool xLong = w >= dd; float L = Mathf.Min(10f, (xLong ? w : dd) * 0.6f);
                        var c0 = xLong ? new Vector3((lo.x + hi.x) * 0.5f, 0, lo.y + 1.2f) : new Vector3(lo.x + 1.2f, 0, (lo.y + hi.y) * 0.5f);
                        var ax = xLong ? Vector3.right : Vector3.forward;
                        foreach (float s in new[] { -0.5f, 0.5f }) b.Box(c0 + ax * (s * L) + Vector3.up * 2.2f, id, new Vector3(0.3f, 4.4f, 0.3f), dark);
                        foreach (float yy in new[] { 2.4f, 4.3f }) b.Box(c0 + Vector3.up * yy, id, xLong ? new Vector3(L + 0.3f, 0.22f, 0.22f) : new Vector3(0.22f, 0.22f, L + 0.3f), dark);
                        break;
                    }
                case BuildingKind.StateAnnex:
                    {
                        Edge(1.2f, Color.Lerp(trim, dark, 0.2f), 0f);
                        foreach (var cx in new[] { lo.x + 0.7f, hi.x - 0.7f })
                            foreach (var cz in new[] { lo.y + 0.7f, hi.y - 0.7f })
                                b.Box(new Vector3(cx, 1.3f, cz), id, new Vector3(1.4f, 2.6f, 1.4f), trim);
                        // the State's flag on one corner pier (government red lives on the State's own buildings)
                        var fp = new Vector3(lo.x + 0.7f, 0, lo.y + 0.7f);
                        b.Box(fp + Vector3.up * 5.2f, id, new Vector3(0.16f, 5.2f, 0.16f), dark);
                        b.Box(fp + new Vector3(0.95f, 6.9f, 0), id, new Vector3(1.8f, 1.2f, 0.06f), BuildingKinds.StateRed);
                        break;
                    }
                case BuildingKind.Megacorp:
                    {
                        Edge(0.6f, trim, 0f);
                        // a glass crown fin on one edge, half its length, with a cyan beacon (the megacorp section's colours). kr0 web report c90e851d
                        // ("don't expect to clip through this"): the fin used to stand on the roof 0.4 m in from the edge, where the mech walks, so the
                        // mech's body passed through it. It now hangs out past the edge on two outriggers, 1.7 m clear (the mech's radius is 1.56 m
                        // and its centre stops at the edge), so a mech at the very edge never touches it. View only.
                        bool xLong = w >= dd; float L = (xLong ? w : dd) * 0.5f, fh = 6f + (h & 3), gap = FinGap, fy = 1.0f + fh * 0.5f;
                        var c0 = xLong ? new Vector3((lo.x + hi.x) * 0.5f, fy, hi.y + gap) : new Vector3(hi.x + gap, fy, (lo.y + hi.y) * 0.5f);
                        b.Box(c0, id, xLong ? new Vector3(L, fh, 0.6f) : new Vector3(0.6f, fh, L), C("b8b4cc"));
                        b.Box(c0 + Vector3.up * (fh * 0.5f + 0.2f), id, new Vector3(0.5f, 0.4f, 0.5f), SignWords.MegaCyan);
                        foreach (float s in new[] { -0.4f, 0.4f })
                        {
                            var o0 = c0 + (xLong ? Vector3.right : Vector3.forward) * (s * L);
                            o0.y = 0.9f; if (xLong) o0.z = hi.y + gap * 0.5f - 0.1f; else o0.x = hi.x + gap * 0.5f - 0.1f;
                            b.Box(o0, id, xLong ? new Vector3(0.3f, 0.3f, gap + 0.2f) : new Vector3(gap + 0.2f, 0.3f, 0.3f), dark);
                        }
                        break;
                    }
            }
        }

        static void RoofMesh(MeshB b, RoofKind k) => RoofMesh(b, k, Vector3.zero, Quaternion.identity);

        // One roof prop at off, turned by q, into b.
        static void RoofMesh(MeshB b, RoofKind k, Vector3 off, Quaternion q)
        {
            Color C(string hex) => HlPalette.Hex(hex);
            var id = Quaternion.identity; var dark = C("2a2a40"); var metal = C("8d90a8");
            void Bx(Vector3 centre, Quaternion rot, Vector3 size, Color c) => b.Box(off + q * centre, q * rot, size, c);
            switch (k)
            {
                case RoofKind.TankPair:
                    foreach (float sx in new[] { -1.6f, 1.6f })
                    {
                        Bx(new Vector3(sx, 4.2f, 0), id, new Vector3(2.4f, 2.8f, 2.4f), C("8a6a58"));
                        Bx(new Vector3(sx, 5.7f, 0), id, new Vector3(2.0f, 0.3f, 2.0f), C("5a463e"));
                        foreach (float lx in new[] { -0.9f, 0.9f }) foreach (float lz in new[] { -0.9f, 0.9f }) Bx(new Vector3(sx + lx, 0.8f, lz), id, new Vector3(0.25f, 1.6f, 0.25f), dark);
                    }
                    Bx(new Vector3(0, 3.4f, 0), id, new Vector3(1.6f, 0.2f, 0.2f), dark);
                    break;
                case RoofKind.AcBank:
                    Bx(new Vector3(0, 0.15f, 0), id, new Vector3(8.2f, 0.3f, 2.2f), dark);
                    for (int i = 0; i < 4; i++)
                    {
                        float cx = -3.1f + i * 2.07f;
                        Bx(new Vector3(cx, 1.2f, 0), id, new Vector3(1.8f, 1.8f, 1.8f), metal);
                        Bx(new Vector3(cx, 2.12f, 0), id, new Vector3(1.3f, 0.1f, 1.3f), dark);
                        Bx(new Vector3(cx, 1.2f, 0.92f), id, new Vector3(1.3f, 1.2f, 0.06f), dark);
                    }
                    break;
                case RoofKind.Dish:
                    Bx(new Vector3(0, 0.5f, 0), id, new Vector3(1.4f, 1.0f, 1.4f), dark);
                    Bx(new Vector3(0, 1.8f, 0), id, new Vector3(0.28f, 2.2f, 0.28f), dark);
                    Bx(new Vector3(0, 3.5f, 0.3f), Quaternion.Euler(-40f, 0, 0), new Vector3(3.6f, 0.2f, 3.6f), C("cfc4ad"));
                    Bx(new Vector3(0, 4.1f, 1.2f), Quaternion.Euler(-40f, 0, 0), new Vector3(0.14f, 0.14f, 1.8f), dark);
                    break;
                case RoofKind.Mast:
                    Bx(new Vector3(0, 0.2f, 0), id, new Vector3(2.4f, 0.4f, 2.4f), dark);
                    Bx(new Vector3(0, 5.0f, 0), id, new Vector3(0.36f, 9.2f, 0.36f), dark);
                    Bx(new Vector3(0.6f, 7.2f, 0), id, new Vector3(2.4f, 0.22f, 0.22f), dark);
                    Bx(new Vector3(1.7f, 6.85f, 0), id, new Vector3(0.9f, 0.6f, 1.5f), C("1d1b2c"));
                    Bx(new Vector3(1.7f, 6.85f, 0.78f), id, new Vector3(0.5f, 0.4f, 0.08f), C("6f7da0"));
                    Bx(new Vector3(0, 9.8f, 0), id, new Vector3(0.3f, 0.3f, 0.3f), BuildingKinds.StateRed);
                    break;
                case RoofKind.Garden:
                    Bx(new Vector3(0, 0.3f, 0), id, new Vector3(6.4f, 0.6f, 6.4f), C("3d6258"));
                    Bx(new Vector3(0, 0.65f, 0), id, new Vector3(6.0f, 0.12f, 6.0f), C("5f8c76"));
                    foreach (var tp in new[] { new Vector2(-1.6f, -1.2f), new Vector2(1.4f, 1.5f) })
                    {
                        Bx(new Vector3(tp.x, 1.7f, tp.y), id, new Vector3(0.4f, 2.0f, 0.4f), C("5a4a3a"));
                        Bx(new Vector3(tp.x, 3.6f, tp.y), Quaternion.Euler(0, 45f, 0), new Vector3(2.4f, 2.4f, 2.4f), C("4f6a4a"));
                    }
                    break;
                case RoofKind.WaterTower:
                    foreach (float lx in new[] { -1.1f, 1.1f }) foreach (float lz in new[] { -1.1f, 1.1f }) Bx(new Vector3(lx, 1.5f, lz), id, new Vector3(0.25f, 3.0f, 0.25f), dark);
                    Bx(new Vector3(0, 3.1f, 0), id, new Vector3(3.0f, 0.2f, 3.0f), dark);
                    Bx(new Vector3(0, 4.6f, 0), id, new Vector3(2.8f, 2.8f, 2.8f), C("7a5a48"));
                    Bx(new Vector3(0, 4.6f, 0), Quaternion.Euler(0, 45f, 0), new Vector3(2.5f, 2.8f, 2.5f), C("7a5a48"));
                    Bx(new Vector3(0, 6.3f, 0), Quaternion.Euler(0, 45f, 0), new Vector3(1.9f, 0.6f, 1.9f), C("4f3c34"));
                    foreach (float yy in new[] { 3.9f, 5.3f }) Bx(new Vector3(0, yy, 0), id, new Vector3(2.95f, 0.12f, 2.95f), dark);
                    break;
                case RoofKind.Antenna:
                    Bx(new Vector3(0, 0.2f, 0), id, new Vector3(1.8f, 0.4f, 1.8f), dark);
                    Bx(new Vector3(0, 4.2f, 0), id, new Vector3(0.22f, 8.0f, 0.22f), dark);
                    Bx(new Vector3(0.5f, 5.5f, 0), Quaternion.Euler(0, 0, 25f), new Vector3(0.1f, 2.6f, 0.1f), dark);
                    Bx(new Vector3(-0.4f, 6.6f, 0.3f), Quaternion.Euler(20f, 0, -20f), new Vector3(0.1f, 2.0f, 0.1f), dark);
                    foreach (float yy in new[] { 3.0f, 4.8f, 6.6f }) Bx(new Vector3(0, yy, 0), id, new Vector3(1.4f, 0.08f, 0.08f), dark);
                    Bx(new Vector3(0.6f, 2.4f, 0.2f), id, new Vector3(0.5f, 0.9f, 0.25f), C("8d90a8"));
                    break;
                case RoofKind.VentStack:
                    Bx(new Vector3(0, 0.25f, 0), id, new Vector3(3.0f, 0.5f, 2.0f), dark);
                    foreach (float sx in new[] { -0.8f, 0.0f, 0.8f })
                    {
                        float hh = 1.6f + (sx + 1f) * 0.6f;
                        Bx(new Vector3(sx, 0.5f + hh * 0.5f, 0), id, new Vector3(0.5f, hh, 0.5f), metal);
                        Bx(new Vector3(sx, 0.6f + hh, 0), id, new Vector3(0.75f, 0.14f, 0.75f), dark);
                    }
                    break;
                case RoofKind.Shack:
                    Bx(new Vector3(0, 1.3f, 0), id, new Vector3(5.6f, 2.6f, 4.0f), C("6a6a80"));
                    Bx(new Vector3(0, 2.75f, 0), Quaternion.Euler(6f, 0, 0), new Vector3(6.1f, 0.14f, 4.6f), C("8a6a58"));
                    Bx(new Vector3(-1.4f, 1.0f, 2.02f), id, new Vector3(1.0f, 2.0f, 0.06f), dark);
                    Bx(new Vector3(1.2f, 1.5f, 2.02f), id, new Vector3(1.4f, 0.8f, 0.06f), C("ffb347"));
                    break;
                case RoofKind.LampMast:
                    Bx(new Vector3(0, 0.15f, 0), id, new Vector3(0.8f, 0.3f, 0.8f), dark);
                    Bx(new Vector3(0, 2.6f, 0), id, new Vector3(0.18f, 5.0f, 0.18f), dark);
                    Bx(new Vector3(0.45f, 5.05f, 0), id, new Vector3(1.0f, 0.12f, 0.12f), dark);
                    Bx(new Vector3(0.85f, 4.85f, 0), id, new Vector3(0.5f, 0.28f, 0.36f), C("ff9a2e"));
                    break;
            }
        }

        public int PropChunk(int i) => props[i].chunk;
        public int PropChunk2(int i) => props[i].chunk2;
        public GameObject PropObject(int i) => props[i].go;
        public int PropCount => props.Count;
    }
}
