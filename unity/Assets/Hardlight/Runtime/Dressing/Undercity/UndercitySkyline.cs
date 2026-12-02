using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Undercity's distance (look swarm S4; critique "Look at distance": 29 lone towers on a bare plane, a floating sky band). View only:
    // no collider, no shadow, no sim, no random (a hash of the layout), so both co-op machines draw the same city. Built after the kit lots.
    //  1. The ring: three depth rows of far-LOD kit towers and megablocks past all four edges (UndercityRing.RowIn: 22, 120 and 270 m from
    //     the grid edge), each row two staggered passes, heights rising with the row (UndercityRing.RowHeight), standing on a dark ground
    //     that runs to the far plane. One merged mesh per side and row (12 draws), so the camera culls the sides it does not face.
    //  2. Monoliths: a few huge dark slabs 500 to 850 m out with thin sodium and warm white light strips on the faces toward the city.
    //  3. Highways: the overpass deck (x DeckX0 to DeckX1, top DeckTop) carries on past the north and south edges on piers, rising, with a
    //     fork off the north one that stacks over it, all running off into the haze. Nothing here stands on a lane the play space uses.
    // The fog does the rest (HlFogRules: UcHaze*, UcEdgeSpan). East rows stand lower so nothing rises over the Uplink's beacon from the insertion.
    public static class UndercityRing
    {
        public const int Rows = 3, SidesCount = 4, MaxDraws = 40, MaxTris = 150000;
        /// Metres from the grid edge to a row's near face.
        public static readonly float[] RowIn = { 22f, 120f, 270f };
        /// Tower heights per row (metres over the street, lerped by a 0..1 hash): rising with distance so the rows read as layers.
        public static readonly float[] RowLo = { 45f, 95f, 170f }, RowHi = { 95f, 175f, 310f };
        /// The east side (the Uplink's) keeps this share of the height.
        public const float EastHeight = 0.55f;
        /// S and N rows run this much past the grid's corners so the corner squares are not bare (W and E rows stop at the corners).
        public const float CornerExtra = 90f;
        /// A ring piece over its row's triangle count gives way to the next candidate (the whole ring stays under MaxTris).
        public static readonly int[] RowTriCap = { 400, 650, 900 };
        public const float Sink = -6f;
        /// The ground ring runs this far past the grid on every side (the camera's far plane is 1300 m).
        public const float GroundReach = 1250f, GroundY = 0.97f;


        // ---- E3, the moat: low dense block mass in the first 50 m past every edge, under the tower ring (view only, one merged mesh per side)
        public const float MoatNear = 8f, MoatMouthNear = 16f, MoatFar = 50f, MoatBaseEast = -30f, MoatMaxTris = 30000f;
        public static readonly float[] MoatOutLo = { 8f, 22f, 36f }, MoatOutHi = { 22f, 36f, 50f };
        public static readonly float[] MoatHLo = { 10f, 16f, 22f }, MoatHHi = { 18f, 24f, 30f };
        /// The x spans kept clear north and south: the avenue deck (320-354) and x440 lane with 40 m each side.
        public const float CorridorLo = 280f, CorridorHi = 490f;
        /// The west street mouths (the edge builder shuts them 0 to 16 m out); a block that overlaps one by 14 m starts 16 m out.
        public static readonly float[] WestMouthZ = { 87f, 195f, 301f, 408f };
        public const float MouthHalf = 14f;

        public struct MoatBlock
        {
            public int Side, Row; public float X0, X1, Z0, Z1, BaseY, H, Tank, Band; public Color Ink;   // Tank: 0 none else size; Band: 0 none else height fraction
            public float Top => BaseY + H;
            public int Tris => 12 * (1 + (Tank > 0f ? 1 : 0) + (Band > 0f ? 1 : 0));
        }

        /// The N/S street and alley mouths the edge builds a gantry or fence at (centre, width), read from the edge's own mouth list.
        /// <param name="map">The authored map (RaidLevel.MapName; null: "undercity"). GDD-D256: First Light's walled slum is "firstlight".</param>
        public static List<Vector2> NsMouths(bool south, string map = null)
        {
            var o = new List<Vector2>();
            try { foreach (var m in UndercityEdge.Mouths(Hardlight.Gen.Maps.AuthoredMap.LoadCached(map ?? "undercity"))) if (m.Side == (south ? EdgeSide.South : EdgeSide.North)) o.Add(new Vector2(m.Centre, m.Width)); }
            catch (System.Exception) { }
            return o;
        }
        public const float MouthRoadDepth = 36f;   // rows 0 and 1 (out to 36 m) stay open behind a gantry or fence: the road runs on

        public static List<MoatBlock> MoatPlan(float L, float D) => MoatPlan(L, D, NsMouths(true), NsMouths(false));
        /// <summary>GDD-D256: the moat round another authored map (its own north, south and west mouths).</summary>
        public static List<MoatBlock> MoatPlan(float L, float D, string map) => map == null || map == "undercity" ? MoatPlan(L, D) : MoatPlan(L, D, NsMouths(true, map), NsMouths(false, map), WestMouths(map));

        /// <summary>GDD-D256: the west street mouths of another authored map (each street's low z, as WestMouthZ holds the Undercity's).</summary>
        public static float[] WestMouths(string map)
        {
            var o = new List<float>();
            try { foreach (var m in UndercityEdge.Mouths(Hardlight.Gen.Maps.AuthoredMap.LoadCached(map))) if (m.Side == EdgeSide.West) o.Add(m.Centre - m.Width * 0.5f); }
            catch (System.Exception) { }
            return o.ToArray();
        }

        public static List<MoatBlock> MoatPlan(float L, float D, List<Vector2> southMouths, List<Vector2> northMouths) => MoatPlan(L, D, southMouths, northMouths, WestMouthZ);

        public static List<MoatBlock> MoatPlan(float L, float D, List<Vector2> southMouths, List<Vector2> northMouths, float[] westMouthZ)
        {
            var list = new List<MoatBlock>(); float tris = 0f;
            for (int side = 0; side < SidesCount; side++)
                for (int row = 0; row < 3; row++)
                {
                    bool alongX = side < 2, east = side == 3;
                    float lo = alongX ? -MoatFar : 0f, hi = alongX ? L + MoatFar : D, cur = lo;
                    for (int n = 0; cur < hi - 4f; n++)
                    {
                        float a0 = cur, a1 = Mathf.Min(hi, a0 + 9f + 11f * Hash(side * 5 + row, n, 11));
                        if (side == 2 && row == 0) { cur = hi; continue; }   // inside the west wall (x -22..-8): the mass steps up behind it from row 1
                        if (alongX && a1 > CorridorLo && a0 < CorridorHi)
                        {
                            if (a0 < CorridorLo - 4f) a1 = CorridorLo; else { cur = Mathf.Max(cur, CorridorHi); continue; }
                        }
                        if (alongX && row < 2)   // a road continues out behind every gantry and fence mouth: at least the mouth's width, 36 m deep
                        {
                            bool skip = false;
                            foreach (var mo in side == 0 ? southMouths : northMouths)
                            {
                                float gl = mo.x - mo.y * 0.5f - 3f, gh = mo.x + mo.y * 0.5f + 3f;
                                if (a1 > gl && a0 < gh) { if (a0 < gl - 4f) a1 = gl; else { cur = Mathf.Max(cur, gh); skip = true; } break; }
                            }
                            if (skip) continue;
                        }
                        cur = a1 + 0.6f;
                        if (a1 - a0 < 4f) continue;
                        float oLo = MoatOutLo[row];
                        if (side == 2 && row == 0) foreach (float m in westMouthZ) if (a0 < m + MouthHalf && a1 > m - MouthHalf) oLo = MoatMouthNear;
                        float oHi = MoatOutHi[row];
                        var b = new MoatBlock { Side = side, Row = row, BaseY = -1f };
                        b.H = Mathf.Lerp(MoatHLo[row], MoatHHi[row], Hash(side * 3 + row, n, 12)) + (east ? 0f : 1f);
                        if (east) b.H = 6f + 8f * Hash(side, n * 3 + row, 12);   // base -1, tops 5 to 13: a roofscape below the podium rim (y 20), above the skyline floor
                        switch (side)
                        {
                            case 0: b.X0 = a0; b.X1 = a1; b.Z0 = -oHi; b.Z1 = -oLo; break;
                            case 1: b.X0 = a0; b.X1 = a1; b.Z0 = D + oLo; b.Z1 = D + oHi; break;
                            case 2: b.X0 = -oHi; b.X1 = -oLo; b.Z0 = a0; b.Z1 = a1; break;
                            default: b.X0 = L + oLo; b.X1 = L + oHi; b.Z0 = a0; b.Z1 = a1; break;
                        }
                        float g = 0.30f + 0.10f * Hash(side, n, 13) + 0.02f * row;
                        b.Ink = new Color(g * 0.95f, g * 1.04f, g * 1.2f, 1f);
                        if (Hash(side + 9, n * 5 + row, 14) < 0.22f && Mathf.Min(a1 - a0, oHi - oLo) > 8f) b.Tank = 2.6f + 1.4f * Hash(side, n, 15);
                        if (Hash(side + 4, n * 7 + row, 16) < 0.4f) b.Band = 0.25f + 0.5f * Hash(side, n, 17);
                        if (tris + b.Tris > MoatMaxTris) { b.Band = 0f; b.Tank = 0f; }
                        tris += b.Tris; list.Add(b);
                    }
                }
            return list;
        }

        public static float RowHeight(int row, float u, bool east)
        {
            row = Mathf.Clamp(row, 0, Rows - 1);
            return Mathf.Lerp(RowLo[row], RowHi[row], Mathf.Clamp01(u)) * (east ? EastHeight : 1f);
        }

        /// A 0..1 number from three ints (no Random: the layout is the seed).
        public static float Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + c * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        // ---- the highways: leave the map where the overpass does
        public const float DeckX0 = 320f, DeckX1 = 354f, DeckTop = RaidGen.DeckY + 1f, DeckThick = 2.2f, Span = 36f;
        public struct Highway
        {
            public Vector2 From, Dir; public float Len, Y0, Rise, Width;
            public Vector2 At(float s) => From + Dir * s;
            public float Y(float s) => Y0 + Rise * s;
        }

        /// The highways for a grid of l by d metres: north and south carry the overpass on, a fork peels off the north one and stacks over it.
        public static Highway[] Highways(float l, float d)
        {
            float cx = (DeckX0 + DeckX1) * 0.5f, w = DeckX1 - DeckX0;
            var north = new Highway { From = new Vector2(cx, d), Dir = Vector2.up, Len = 900f, Y0 = DeckTop, Rise = 1f / 28f, Width = w };
            var south = new Highway { From = new Vector2(cx, 0f), Dir = Vector2.down, Len = 900f, Y0 = DeckTop, Rise = 1f / 60f, Width = w };
            float fs = 160f; var fp = north.At(fs); float a = 16f * Mathf.Deg2Rad;
            var fork = new Highway { From = fp, Dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), Len = 760f, Y0 = north.Y(fs) + 4f, Rise = 1f / 14f, Width = w * 0.8f };
            return new[] { north, south, fork };
        }

        /// Whether a ring piece centred at (x, z) with this radius keeps clear of every highway (its deck and piers, plus a margin).
        public static bool HighwayClear(Highway[] hw, float x, float z, float radius, float margin = 12f)
        {
            var p = new Vector2(x, z);
            foreach (var h in hw)
            {
                float s = Mathf.Clamp(Vector2.Dot(p - h.From, h.Dir), 0f, h.Len);
                if ((p - h.At(s)).magnitude < h.Width * 0.5f + radius + margin) return false;
            }
            return true;
        }
    }

    public sealed partial class HlDressing
    {
        // ---- the skyline past the grid (pack_02 and the far kit LODs, view only: no chunk, no collider; merged meshes, no shadow)
        public const string SkylinePrefix = "uc-kit-bg-";
        /// The ring's pieces per row: kit names (their far LOD stands when it exists) and pack_02 skyline pieces ("bg:").
        static readonly string[][] RingPieces =
        {
            new[] { "Tokyo_07_Tall_Olive_Tenement", "Tokyo_02_Yellow_Arch_Tower", "Retro_Skyscraper_Olive_A", "Retro_Night_Neon_Block_B", "Retro_Bridged_Alley_Block_A", "Retro_Curved_Drum_Tower", "Retro_Cylindrical_Silo_Cluster", "cyberpunk_tower", "Tokyo_05_Stairway_Alley_Block" },
            new[] { "Retro_Skyscraper_Cantilever_B", "PodTower_A", "PodTower_B", "PodTower_C", "Hero_Stack_Megablock", "Kowloon_Hero_Walled_Block", "cyberpunk_tower", "Retro_Skyscraper_Olive_A", "bg:BG_02", "bg:BG_05" },
            new[] { "bg:BG_01", "bg:BG_02", "bg:BG_03", "bg:BG_04", "bg:BG_05", "bg:BG_06", "bg:BG_08", "bg:Mega_01", "bg:Mega_02", "PodTower_B" },
        };
        public int SkylinePieces { get; private set; }
        /// Triangles, draws and pieces of the last skyline build (the capture notes and the budget test read them).
        public int SkylineTris { get; private set; }
        public int SkylineDraws { get; private set; }

        /// A dark ground past the grid edge, under the ring (the pale haze floor showed under the towers): the street ink, 3 cm under the street so
        /// it never fights the grid floor. `SkylineGround = false` shows the old haze (A/B); `SkylineRing = false` drops the ring, monoliths and highways.
        public static bool SkylineGround = true, SkylineRing = true;
        public const float SkylineGroundY = UndercityRing.GroundY;
        static readonly Color SkylineGroundInk = HlPalette.Hex("3d3f5e");   // RInk.Street, the street material's colour

        static void SkylineFloor(MeshB b, int L, int D)
        {
            float R = UndercityRing.GroundReach, y = SkylineGroundY;
            // four quads around the grid rect (none over it, so no overlap with the street): west and east full height, south and north between
            b.Flat(new Vector3(-R * 0.5f, y, D * 0.5f), 0f, R, D + 2f * R, SkylineGroundInk);
            b.Flat(new Vector3(L + R * 0.5f, y, D * 0.5f), 0f, R, D + 2f * R, SkylineGroundInk);
            b.Flat(new Vector3(L * 0.5f, y, -R * 0.5f), 0f, L, R, SkylineGroundInk);
            b.Flat(new Vector3(L * 0.5f, y, D + R * 0.5f), 0f, L, R, SkylineGroundInk);
        }

        // gunmetal for the far city: the kit's colour pulled toward a steel of the same lightness, a little darker with each row
        static Color RingColour(Color linear, int row)
        {
            var gm = UndercityKitView.Colour(linear).gamma;
            float g = gm.r * 0.299f + gm.g * 0.587f + gm.b * 0.114f;
            var steel = new Color(g * 0.8f + 0.05f, g * 0.88f + 0.07f, g * 0.98f + 0.11f, 1f);
            var c = Color.Lerp(gm, steel, 0.72f);
            float tone = row == 0 ? 0.95f : row == 1 ? 0.85f : 0.75f;
            return new Color(c.r * tone, c.g * tone, c.b * tone, 1f).linear;
        }

        // one piece (a kit LOD or a skyline piece) at a base point, a yaw and a scale, re-centred on its footprint and stood on its base
        static void PutPiece(MeshB b, Mesh m, Vector3 at, float yaw, float sxz, float sy, int row)
        {
            var k = UndercityHousingView.Data(m);
            var c = k.B.center; var off = new Vector3(-c.x, -k.B.min.y, -c.z);
            var M = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), new Vector3(sxz, sy, sxz));
            var MN = M.inverse.transpose;
            // wall panels for the night window rows (UndercityKitView.WallOf): a vertex of a wall face is split per face, so it keeps that face's bay
            // coordinates and floor count in its uv0 and alpha; everything else is alpha 0 (no window)
            var wi = UndercityKitView.WallOf(m, k);
            var map = new Dictionary<long, int>();
            for (int t = 0; t < k.T.Length / 3; t++)
            {
                int comp = wi.Comp[t];
                for (int j = 0; j < 3; j++)
                {
                    int vi = k.T[3 * t + j]; long key = (long)vi * (wi.Count + 1) + comp;
                    if (!map.TryGetValue(key, out int idx))
                    {
                        idx = b.V.Count; map[key] = idx;
                        b.V.Add(M.MultiplyPoint3x4(k.V[vi] + off)); b.N.Add(MN.MultiplyVector(k.N[vi]).normalized);
                        var col = RingColour(k.C[vi], row); col.a = comp > 0 ? wi.Alpha(comp, sy) : 0f; b.C.Add(col);
                        b.U.Add(comp > 0 ? wi.Bay(comp, k.V[vi], sxz, sy) : Vector2.zero);
                    }
                    b.T.Add(idx);
                }
            }
        }

        static Mesh RingMesh(string name)
        {
            if (name.StartsWith("bg:")) return UndercityKitView.MeshNamed(SkylinePrefix + name.Substring(3));
            return UndercityKitView.MeshNamed(UndercityKitView.Prefix + name + UndercityKitView.FarSuffix) ?? UndercityKitView.MeshNamed(UndercityKitView.Prefix + name);
        }

        void BuildSkyline(District d)
        {
            SkylinePieces = 0; SkylineTris = 0; SkylineDraws = 0;
            if (!builtUcBldg) return;
            int L = d.Grid.W, D = d.Grid.D;
            var root = new GameObject("kit skyline"); root.transform.SetParent(transform, false); regions[-7] = root;
            int tris = 0, draws = 0;
            void Done(GameObject go, MeshB b) { if (go != null) { draws++; tris += b.T.Count / 3; } }

            // the ground first: the old skyline's dark floor, now out to the far plane
            if (SkylineGround) { var g = new MeshB(); SkylineFloor(g, L, D); Done(Emit(root, "ground", g, litMat, false), g); }
            if (!SkylineRing) { SkylineTris = tris; SkylineDraws = draws; return; }

            var hw = UndercityRing.Highways(L, D);
            bool lean = LookProfile.LowQuality || HlFogRules.Web;
            int passes = lean ? 1 : 2;
            // triangles: 12k held back for the monoliths and highways; the rest shared by side length (S and N are longest) and by row
            float[] sideLen = { L + 540f + 2f * UndercityRing.CornerExtra, L + 540f + 2f * UndercityRing.CornerExtra, D, D }; float sideSum = 0f; foreach (float sl in sideLen) sideSum += sl;
            float[] rowShare = { 0.4f, 0.35f, 0.25f };
            for (int side = 0; side < UndercityRing.SidesCount; side++)
                for (int row = 0; row < UndercityRing.Rows; row++)
                {
                    var b = new MeshB(); var list = RingPieces[row];
                    bool alongX = side < 2, east = side == 3;
                    int budget = (int)((UndercityRing.MaxTris - 12000) * sideLen[side] / sideSum * rowShare[row]);
                    for (int pass = 0; pass < passes; pass++)
                    {
                        float lo = alongX ? -UndercityRing.RowIn[row] - UndercityRing.CornerExtra : 0f, hi = alongX ? L + UndercityRing.RowIn[row] + UndercityRing.CornerExtra : D;
                        float along = lo + UndercityRing.Hash(side, row, 90 + pass) * 20f;
                        for (int n = 1; along < hi && (pass == 0 || b.T.Count / 3 < budget); n++)   // pass 0 covers the whole side; the second only while the budget lasts
                        {
                            int key = n + pass * 1000;
                            // the hash picks a piece; one over the row's triangle cap gives way to the next in the list (the ring is a budget)
                            int pick = (int)(UndercityRing.Hash(side * 7 + row, key, 1) * list.Length) % list.Length; Mesh m = null;
                            for (int tryN = 0; tryN < list.Length; tryN++)
                            {
                                var cand = RingMesh(list[(pick + tryN) % list.Length]); if (cand == null) continue;
                                if (m == null || UndercityHousingView.Data(cand).T.Length / 3 < UndercityHousingView.Data(m).T.Length / 3) m = cand;
                                if (UndercityHousingView.Data(cand).T.Length / 3 <= UndercityRing.RowTriCap[row]) { m = cand; break; }
                            }
                            if (m == null) { along += 30f; continue; }
                            var bb = UndercityHousingView.Data(m).B;
                            float ht = UndercityRing.RowHeight(row, UndercityRing.Hash(side * 13 + row, key, 2), east) * (0.9f + 0.2f * UndercityRing.Hash(side, key, 5));
                            float sy = Mathf.Clamp(ht / Mathf.Max(bb.size.y, 1f), 0.5f, 9f), sxz = Mathf.Clamp(Mathf.Lerp(1f, sy, 0.7f), 0.8f, 6f);
                            int rot = (int)(UndercityRing.Hash(side, key, 3) * 4f) % 4; bool odd = (rot & 1) == 1;
                            // S and N rows run along x and stand out in z; W and E run along z and stand out in x; a quarter turn swaps the footprint
                            float fx = (odd ? bb.size.z : bb.size.x) * sxz, fz = (odd ? bb.size.x : bb.size.z) * sxz;
                            float wAlong = alongX ? fx : fz, wOut = alongX ? fz : fx;
                            float outD = UndercityRing.RowIn[row] + wOut * 0.5f + pass * (wOut * 0.8f + 18f) + UndercityRing.Hash(side, key, 6) * 14f;
                            float a = along + wAlong * 0.5f; Vector3 at;
                            switch (side)
                            {
                                case 0: at = new Vector3(a, UndercityRing.Sink, -outD); break;
                                case 1: at = new Vector3(a, UndercityRing.Sink, D + outD); break;
                                case 2: at = new Vector3(-outD, UndercityRing.Sink, a); break;
                                default: at = new Vector3(L + outD, UndercityRing.Sink, a); break;
                            }
                            along += wAlong * (1.02f + 0.1f * UndercityRing.Hash(side, key, 4));
                            if (!UndercityRing.HighwayClear(hw, at.x, at.z, Mathf.Max(wAlong, wOut) * 0.5f)) continue;
                            PutPiece(b, m, at, 90f * rot, sxz, sy, row);
                            SkylinePieces++;
                        }
                    }
                    if (b.V.Count > 0) Done(Emit(root, "ring s" + side + " r" + row, b, RingMat(), false), b);
                }

            BuildMoat(root, L, D, d.Level?.MapName, ref tris, ref draws);
            BuildFarLandmarks(root, hw, L, D, ref tris, ref draws);
            SkylineTris = tris; SkylineDraws = draws;
        }


        // the moat's block mass: one merged lit mesh per side (the camera culls the sides it does not face); sparse lit window bands on the face
        // toward the city, a water tank on some roofs. The gunmetal of the far city, under the ring.
        static readonly Color MoatBand = HlPalette.Hex("ffb85a"), MoatTank = HlPalette.Hex("2a2d33");
        public int MoatBlocks { get; private set; }

        void BuildMoat(GameObject root, int L, int D, string map, ref int tris, ref int draws)
        {
            MoatBlocks = 0;
            var plan = UndercityRing.MoatPlan(L, D, map);
            var bs = new MeshB[UndercityRing.SidesCount];
            for (int i = 0; i < bs.Length; i++) bs[i] = new MeshB();
            foreach (var k in plan)
            {
                var b = bs[k.Side]; MoatBlocks++;
                float w = k.X1 - k.X0, d = k.Z1 - k.Z0, cx = (k.X0 + k.X1) * 0.5f, cz = (k.Z0 + k.Z1) * 0.5f;
                b.Box(new Vector3(cx, k.BaseY + k.H * 0.5f, cz), Quaternion.identity, new Vector3(w, k.H, d), k.Ink.linear);
                if (k.Tank > 0f) b.Box(new Vector3(cx, k.Top + k.Tank * 0.6f, cz), Quaternion.identity, new Vector3(k.Tank, k.Tank * 1.2f, k.Tank), MoatTank);
                if (k.Band > 0f)
                {
                    var n = k.Side == 0 ? Vector3.forward : k.Side == 1 ? Vector3.back : k.Side == 2 ? Vector3.right : Vector3.left;
                    bool alongX = k.Side < 2; float face = alongX ? w : d;
                    var c = new Vector3(cx, k.BaseY + k.H * k.Band + 1f, cz) + n * ((alongX ? d : w) * 0.5f + 0.1f);
                    b.Box(c, Quaternion.identity, alongX ? new Vector3(face * 0.8f, 0.9f, 0.3f) : new Vector3(0.3f, 0.9f, face * 0.8f), MoatBand);
                }
            }
            for (int i = 0; i < bs.Length; i++)
                if (bs[i].V.Count > 0) { var g = Emit(root, "moat s" + i, bs[i], litMat, false); if (g != null) { draws++; tris += bs[i].T.Count / 3; } }
        }

        // ---- monoliths and highways: boxes, plus thin strips of light in the neon mesh (HlNeon, solid flag: uv1.z -1)
        static readonly Color MonoInk = HlPalette.Hex("2c3038"), MonoCrown = HlPalette.Hex("3a3f48"), DeckInk = HlPalette.Hex("4a4f58"), DeckRail = HlPalette.Hex("5d626c"), PierInk = HlPalette.Hex("353941");
        static readonly Color SodiumStrip = HlPalette.Hex("ffa23a"), WarmWhiteStrip = HlPalette.Hex("ffe9c8");

        static void NeonQuad(MeshB m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col)
        {
            col = col.linear; col.a = 1f;
            int v0 = m.V.Count;
            m.V.Add(a); m.V.Add(b); m.V.Add(c); m.V.Add(d);
            for (int i = 0; i < 4; i++) { m.N.Add(n); m.C.Add(col); m.U.Add(Vector2.zero); m.U1.Add(new Vector3(0f, 0f, -1f)); }
            m.T.Add(v0); m.T.Add(v0 + 1); m.T.Add(v0 + 2); m.T.Add(v0); m.T.Add(v0 + 2); m.T.Add(v0 + 3);
        }

        // a strip of light on a face: centre, face normal (horizontal), across (unit, along the face), width and height in metres
        static void FaceStrip(MeshB m, Vector3 centre, Vector3 n, Vector3 across, float w, float h, Color col)
        {
            var du = across * (w * 0.5f); var dv = Vector3.up * (h * 0.5f); var p = centre + n * 0.4f;
            NeonQuad(m, p - du - dv, p + du - dv, p + du + dv, p - du + dv, n, col);
        }

        void BuildFarLandmarks(GameObject root, UndercityRing.Highway[] hw, int L, int D, ref int tris, ref int draws)
        {
            var lit = new MeshB(); var neon = new MeshB();
            // monoliths: dark slabs with a plinth, a stepped crown, and light strips on the two faces toward the city
            var cityC = new Vector3(L * 0.5f, 0f, D * 0.5f);
            var monos = new[]   // x, z, width, depth, height
            {
                new Vector3(L * 0.18f, D + 620f, 330f), new Vector3(L * 0.74f, D + 760f, 430f), new Vector3(L * 0.30f, -640f, 360f), new Vector3(L * 0.80f, -830f, 450f),
                new Vector3(-560f, D * 0.25f, 300f), new Vector3(-770f, D * 0.82f, 400f), new Vector3(L + 540f, D * 0.30f, 190f), new Vector3(L + 720f, D * 0.85f, 230f),
            };
            var sizes = new[] { new Vector2(75f, 70f), new Vector2(90f, 90f), new Vector2(80f, 70f), new Vector2(100f, 90f), new Vector2(70f, 80f), new Vector2(95f, 85f), new Vector2(70f, 70f), new Vector2(80f, 80f) };
            for (int i = 0; i < monos.Length; i++)
            {
                var c = new Vector3(monos[i].x, 0f, monos[i].y); float h = monos[i].z, w = sizes[i].x, dp = sizes[i].y;
                lit.Box(c + Vector3.up * (h * 0.5f), Quaternion.identity, new Vector3(w, h, dp), MonoInk);
                lit.Box(c + Vector3.up * (h * 0.02f), Quaternion.identity, new Vector3(w * 1.35f, h * 0.04f, dp * 1.35f), MonoCrown);
                lit.Box(c + Vector3.up * (h * 1.04f), Quaternion.identity, new Vector3(w * 0.72f, h * 0.08f, dp * 0.72f), MonoCrown);
                lit.Box(c + Vector3.up * (h * 1.11f), Quaternion.identity, new Vector3(w * 0.3f, h * 0.06f, dp * 0.3f), MonoCrown);
                var toCity = cityC - c;   // the two faces toward the city: normal ±x and ±z
                var faces = new[] { new Vector3(Mathf.Sign(toCity.x), 0f, 0f), new Vector3(0f, 0f, Mathf.Sign(toCity.z)) };
                for (int f = 0; f < 2; f++)
                {
                    var n = faces[f]; var across = f == 0 ? Vector3.forward : Vector3.right; float fw = f == 0 ? dp : w, fd = f == 0 ? w : dp;
                    var fc = c + n * (fd * 0.5f);
                    for (int s = -1; s <= 1; s++)   // three tall strips, the middle one white
                        FaceStrip(neon, fc + across * (s * fw * 0.3f) + Vector3.up * (h * 0.58f), n, across, 1.6f, h * 0.7f, s == 0 ? WarmWhiteStrip : SodiumStrip);
                    for (int band = 0; band < 4; band++)   // four bands across
                        FaceStrip(neon, fc + Vector3.up * (h * (0.3f + 0.14f * band + 0.02f * f)), n, across, fw * 0.92f, 1.0f, (band + f) % 3 == 0 ? WarmWhiteStrip : SodiumStrip);
                }
            }
            // highways: a deck of 36 m spans on pitched boxes, rails, light strips on the outer faces, and a pier pair under every span
            foreach (var h in hw)
            {
                var dir = new Vector3(h.Dir.x, 0f, h.Dir.y); var right = Vector3.Cross(Vector3.up, dir);
                float pitch = Mathf.Atan(h.Rise);
                var rot = Quaternion.LookRotation((dir * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch)).normalized, Vector3.up);
                int segs = Mathf.CeilToInt(h.Len / UndercityRing.Span);
                for (int s = 0; s < segs; s++)
                {
                    float mid = (s + 0.5f) * UndercityRing.Span; var xz = h.At(mid); float top = h.Y(mid);
                    var cen = new Vector3(xz.x, top - UndercityRing.DeckThick * 0.5f, xz.y);
                    float segLen = UndercityRing.Span * 1.02f;
                    lit.Box(cen, rot, new Vector3(h.Width, UndercityRing.DeckThick, segLen), DeckInk);
                    foreach (int sd in new[] { -1, 1 })
                    {
                        lit.Box(cen + rot * new Vector3(sd * (h.Width * 0.5f - 0.5f), UndercityRing.DeckThick * 0.5f + 0.55f, 0f), rot, new Vector3(1.0f, 1.1f, segLen), DeckRail);
                        var fc = cen + rot * new Vector3(sd * (h.Width * 0.5f + 0.05f), 0.1f, 0f);   // the light strip on the deck's outer face
                        var along = rot * Vector3.forward * (segLen * 0.5f); var dv = Vector3.up * 0.35f;
                        NeonQuad(neon, fc - along - dv, fc + along - dv, fc + along + dv, fc - along + dv, right * sd, (s + (sd > 0 ? 1 : 0)) % 5 == 4 ? WarmWhiteStrip : SodiumStrip);
                    }
                    float ph = top - UndercityRing.DeckThick - 1f;
                    // the fork starts on the north deck: no pier through it
                    bool onNorth = h.From != hw[0].From && (xz - hw[0].At(Mathf.Clamp(Vector2.Dot(xz - hw[0].From, hw[0].Dir), 0f, hw[0].Len))).magnitude < hw[0].Width * 0.5f + 6f;
                    if (ph > 1f && !onNorth)
                        foreach (int sd in new[] { -1, 1 })
                            lit.Box(new Vector3(xz.x, 1f + ph * 0.5f, xz.y) + right * (sd * h.Width * 0.26f), Quaternion.LookRotation(dir), new Vector3(3.4f, ph, 3.4f), PierInk);
                }
            }
            if (lit.V.Count > 0) { var g = Emit(root, "highways", lit, litMat, false); if (g != null) { draws++; tris += lit.T.Count / 3; } }
            if (neon.V.Count > 0 && neonMat != null) { var g = Emit(root, "far light strips", neon, neonMat, false); if (g != null) { draws++; tris += neon.T.Count / 3; } }
        }
    }
}
