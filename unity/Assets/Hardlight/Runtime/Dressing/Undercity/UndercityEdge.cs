using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    // The Undercity's map edge (wave 2, E1 + E2 + E4 + E5, kr0 2026-12-01 "the recommended edge"). View only: no collider (the invisible edge wall
    // already blocks), no sim read, no random. Every street that meets the edge ends in a visible reason to stop, and nothing stands inside the
    // playable rect except the podium-wall doors, which sit flush on the wall.
    //  West (x 0):   a megablock wall beyond the edge, an alcove at each of the 4 street mouths shut by a row of shutter bays between two jambs;
    //                the Uplink insertion's mouth has its right-hand bays raised and bent (the gate the Krew came through) over a rubble plug.
    //  North, south: a State checkpoint gantry (12 m clear, booth and closed boom barrier built in) just past the edge at each street mouth; a row
    //                of 4 m mesh fence modules across each alley that stops short of the edge. The overpass deck carries on as the ring's highways.
    //  East (x 768): 8 m parapet modules along the podium rim with a corner post at each end, and the rim face going down to the canyon.
    //  Podium wall (x 515): a State freight door (20 m) where each street that has no stair meets it.
    // The plan (Plan) is pure: it reads the map's street rects and puts Blender edge kit modules (ASSET-114, HlMeshRefs "uc_edge_*-lod0") at the
    // mouths. The wall and rim face are plain masses. The view merges the kit modules into a lit and a glow mesh per side on the Foundry kit's
    // material and atlas, the roles coloured by the State recipe (mass grey, trim State red, glass gunmetal, glow sodium).
    public enum EdgeSide { West, South, North, East, Podium }
    public enum EdgeKind { Wall, ShutterBay, ShutterJamb, Rubble, Gantry, Fence, Parapet, ParapetCorner, RimFace, PodiumDoor }

    public struct EdgePiece
    {
        public string Id; public EdgeKind Kind; public EdgeSide Side; public int Mouth;   // Mouth: index into Mouths, or -1
        public Vector3 Pos;     // the module's pivot (footprint centre on its base; the corner post for a corner)
        public float Yaw;       // degrees about y; the module's front (+z) faces the city (the drop, for the parapet)
        public bool Mirror;     // z mirrored (the south-east parapet corner)
        public float Lift, Roll, LenScale;   // a raised, tilted bay; a parapet module's stretch along its length (1 when 0)
        public Vector3 Lo, Hi;  // the module's local box (Blender frame); for a mass, its size about the base centre
        /// The world footprint (axis aligned: yaw is a multiple of 90).
        public Rect Foot
        {
            get
            {
                Vector3 lo = Lo, hi = Hi; if (Mirror) { float z0 = -hi.z, z1 = -lo.z; lo.z = z0; hi.z = z1; }
                float ls = LenScale > 0f ? LenScale : 1f; lo.x *= ls; hi.x *= ls;
                var q = Quaternion.Euler(0, Yaw, 0); var a = q * new Vector3(lo.x, 0, lo.z); var b = q * new Vector3(hi.x, 0, hi.z);
                return Rect.MinMaxRect(Pos.x + Mathf.Min(a.x, b.x), Pos.z + Mathf.Min(a.z, b.z), Pos.x + Mathf.Max(a.x, b.x), Pos.z + Mathf.Max(a.z, b.z));
            }
        }
    }

    public struct EdgeMouth { public EdgeSide Side; public string What; public float Centre, Width; public Vector2 At; }

    public static class UndercityEdge
    {
        public const string RootName = "uc-edge";
        public const float GroundY = 1f, WallTop = 18f, AlleyReach = 8f, RimDepth = 30f, Seg = 32f, GantryClear = 12f, PodiumDoorSet = 0.3f;   // PodiumDoorSet: the door module's pivot stands this far street-side of the wall, so its leaf (local z -0.2) is 0.1 m proud

        // the modules' local boxes (art/hardlight/kit/undercity/blender/edge-pieces.json, "bounds0")
        static readonly Dictionary<string, (Vector3 lo, Vector3 hi)> Box = new Dictionary<string, (Vector3, Vector3)>
        {
            { "uc_edge_shutter_bay", (new Vector3(-2, 0, -0.8f), new Vector3(2, 14, 0.8f)) },
            { "uc_edge_shutter_jamb", (new Vector3(-1.2f, 0, -1), new Vector3(1.2f, 14, 1)) },
            { "uc_edge_rubble", (new Vector3(-7.9f, 0, -3.9f), new Vector3(8, 5.857f, 3.956f)) },
            { "uc_edge_gantry_24", (new Vector3(-12.3f, 0, -2.3f), new Vector3(12.3f, 15, 4.1f)) },
            { "uc_edge_gantry_32", (new Vector3(-16.3f, 0, -2.3f), new Vector3(16.3f, 15, 4.1f)) },
            { "uc_edge_fence", (new Vector3(-2, 0, -0.4f), new Vector3(2, 6, 0.4f)) },
            { "uc_edge_parapet", (new Vector3(-4, 0, -0.65f), new Vector3(4, 2.85f, 0.65f)) },
            { "uc_edge_parapet_corner", (new Vector3(-4, 0, -4), new Vector3(0.65f, 2.85f, 0.65f)) },
            { "uc_edge_podium_door", (new Vector3(-10, 0, -1), new Vector3(10, 16, 1.12f)) },
        };

        // ---- the colour roles: State is red, white, gunmetal, grey and sodium; never pink or cyan
        static Color Lin(string hex) => HlPalette.Hex(hex).linear;
        const string Gun = UndercityState.Gunmetal, GunDeep = UndercityState.GunmetalDeep, Grey = UndercityState.Concrete, Red = UndercityState.State, Sodium = "ff9a2e";

        // ================================================================================================ the plan (pure)
        /// Every place a street or alley meets the edge, or a street meets the podium wall, found from the map's street rects.
        public static List<EdgeMouth> Mouths(MapSpec s)
        {
            var o = new List<EdgeMouth>();
            int podX = s.Bands != null && s.Bands.Length >= 4 ? s.Bands[3] : 0;
            foreach (var r in s.Streets)
            {
                if (r.Kind != "street") continue;
                if (r.W > r.D)   // runs east to west
                {
                    float zc = r.Z + r.D * 0.5f;
                    if (r.X <= 0) o.Add(new EdgeMouth { Side = EdgeSide.West, What = "street", Centre = zc, Width = r.D, At = new Vector2(0, zc) });
                    if (Walled(s) && r.X + r.W >= s.L) o.Add(new EdgeMouth { Side = EdgeSide.East, What = "street", Centre = zc, Width = r.D, At = new Vector2(s.L, zc) });   // GDD-D256: a walled map's east side
                    else if (r.X <= 0 && podX > 0 && r.X + r.W > podX && !HasStair(s, r)) o.Add(new EdgeMouth { Side = EdgeSide.Podium, What = "street", Centre = zc, Width = r.D, At = new Vector2(podX, zc) });
                }
                else if (r.D > r.W)   // runs north to south
                {
                    float xc = r.X + r.W * 0.5f;
                    if (r.Z <= 0) o.Add(new EdgeMouth { Side = EdgeSide.South, What = "street", Centre = xc, Width = r.W, At = new Vector2(xc, 0) });
                    if (r.Z + r.D >= s.D) o.Add(new EdgeMouth { Side = EdgeSide.North, What = "street", Centre = xc, Width = r.W, At = new Vector2(xc, s.D) });
                }
            }
            foreach (var r in s.Streets)   // alleys that stop a few metres short of a north or south edge
            {
                if (r.Kind != "alley" || r.D <= r.W) continue;
                float xc = r.X + r.W * 0.5f;
                if (r.Z > 0 && r.Z <= AlleyReach) o.Add(new EdgeMouth { Side = EdgeSide.South, What = "alley", Centre = xc, Width = r.W, At = new Vector2(xc, 0) });
                if (r.Z + r.D < s.D && r.Z + r.D >= s.D - AlleyReach) o.Add(new EdgeMouth { Side = EdgeSide.North, What = "alley", Centre = xc, Width = r.W, At = new Vector2(xc, s.D) });
            }
            return o;
        }

        static bool HasStair(MapSpec s, MapRect r)
        {
            foreach (var m in s.Landmarks) if (m.Kind == "stair" && m.Z >= r.Z - 2 && m.Z <= r.Z + r.D + 2) return true;
            return false;
        }

        static EdgePiece Mod(string id, EdgeKind k, EdgeSide side, int mouth, Vector3 pos, float yaw)
        {
            var b = Box[id]; return new EdgePiece { Id = id, Kind = k, Side = side, Mouth = mouth, Pos = pos, Yaw = yaw, Lo = b.lo, Hi = b.hi };
        }

        static EdgePiece Mass(string id, EdgeKind k, EdgeSide side, Vector3 baseCentre, Vector3 size, float yaw = 0f)
            => new EdgePiece { Id = id, Kind = k, Side = side, Mouth = -1, Pos = baseCentre, Yaw = yaw, Lo = new Vector3(-size.x * 0.5f, 0, -size.z * 0.5f), Hi = new Vector3(size.x * 0.5f, size.y, size.z * 0.5f) };

        /// GDD-D256: a map cropped out of another (ext.crop, First Light's walled slum) is walled on all four sides.
        public static bool Walled(MapSpec s) => s != null && s.Ext.ContainsKey("crop");

        /// The edge's pieces for a map. Same map, same list.
        public static List<EdgePiece> Plan(MapSpec s)
        {
            if (Walled(s)) return WalledPlan(s);
            var p = new List<EdgePiece>(); var mouths = Mouths(s); float L = s.L, D = s.D;
            // ---- west: a back slab, front blocks between the alcoves, a lintel over each, then the gate modules in each mouth
            var west = new List<int>(); for (int i = 0; i < mouths.Count; i++) if (mouths[i].Side == EdgeSide.West) west.Add(i);
            west.Sort((a, b) => mouths[a].Centre.CompareTo(mouths[b].Centre));
            p.Add(Mass("uc_edge_wall", EdgeKind.Wall, EdgeSide.West, new Vector3(-19f, GroundY - 0.5f, D * 0.5f), new Vector3(14f, WallTop, D + 40f)));
            float z0 = -20f;
            foreach (int i in west)
            {
                var m = mouths[i]; float a = m.Centre - m.Width * 0.5f, b = m.Centre + m.Width * 0.5f;
                if (a > z0) p.Add(Mass("uc_edge_wall", EdgeKind.Wall, EdgeSide.West, new Vector3(-6.8f, GroundY - 0.5f, (z0 + a) * 0.5f), new Vector3(10.4f, WallTop, a - z0)));
                p.Add(Mass("uc_edge_wall", EdgeKind.Wall, EdgeSide.West, new Vector3(-6.8f, GroundY + 14f, m.Centre), new Vector3(10.4f, WallTop - 14.5f, m.Width)));   // the lintel
                z0 = b;
            }
            if (z0 < D + 20f) p.Add(Mass("uc_edge_wall", EdgeKind.Wall, EdgeSide.West, new Vector3(-6.8f, GroundY - 0.5f, (z0 + D + 20f) * 0.5f), new Vector3(10.4f, WallTop, D + 20f - z0)));
            foreach (int i in west)
            {
                var m = mouths[i]; float zc = m.Centre, W = m.Width; float gx = -2.6f;   // the modules' front stands flush with the wall's face at x -1.6
                bool insertion = s.Insert.X <= 24 && Mathf.Abs(s.Insert.Z - zc) <= W * 0.5f;
                int nb = Mathf.Max(1, Mathf.FloorToInt((W - 2f) / 4f));   // 4 bays of 4 m fit a 20 m mouth between the jambs' inner faces
                foreach (float sg in new[] { -1f, 1f }) p.Add(Mod("uc_edge_shutter_jamb", EdgeKind.ShutterJamb, EdgeSide.West, i, new Vector3(gx, GroundY, zc + sg * (nb * 2f + 1.2f)), 90f));
                for (int k = 0; k < nb; k++)
                {
                    var bay = Mod("uc_edge_shutter_bay", EdgeKind.ShutterBay, EdgeSide.West, i, new Vector3(gx, GroundY, zc + (k - (nb - 1) * 0.5f) * 4f), 90f);
                    if (insertion && k >= nb / 2) { bay.Lift = 3.2f; bay.Roll = (k % 2 == 0 ? 5f : -3f); }   // the gate the Krew came through: its right-hand bays forced up and bent
                    p.Add(bay);
                }
                if (insertion) { var r = Mod("uc_edge_rubble", EdgeKind.Rubble, EdgeSide.West, i, new Vector3(-8.5f, GroundY, zc + 2f), 90f); p.Add(r); }
            }
            // ---- north and south: a gantry at each street mouth, a row of fence modules across each alley
            for (int i = 0; i < mouths.Count; i++)
            {
                var m = mouths[i];
                if (m.Side == EdgeSide.South || m.Side == EdgeSide.North)
                {
                    bool south = m.Side == EdgeSide.South; float sg = south ? -1f : 1f, edge = south ? 0f : D, yaw = south ? 0f : 180f;
                    if (m.What == "alley")
                    {
                        int n = Mathf.CeilToInt(m.Width / 4f);
                        for (int k = 0; k < n; k++) p.Add(Mod("uc_edge_fence", EdgeKind.Fence, m.Side, i, new Vector3(m.Centre + (k - (n - 1) * 0.5f) * 4f, GroundY, edge + sg * 0.5f), yaw));
                        continue;
                    }
                    string g = m.Width + 4f <= 24.01f ? "uc_edge_gantry_24" : "uc_edge_gantry_32";
                    p.Add(Mod(g, EdgeKind.Gantry, m.Side, i, new Vector3(m.Centre, GroundY, edge + sg * 4.2f), yaw));   // its front (z +4.1) ends at the edge line
                }
                else if (m.Side == EdgeSide.Podium)   // the 20 m door: its leaf flush on the street face of the wall, the piers and header proud
                    p.Add(Mod("uc_edge_podium_door", EdgeKind.PodiumDoor, EdgeSide.Podium, i, new Vector3(m.At.x - PodiumDoorSet, GroundY, m.Centre), 270f));
            }
            // ---- east: 8 m parapet modules along the rim between two corner posts, and the rim face below
            float top = RaidGen.PodY + 1f, px = L + 0.65f;
            var ne = Mod("uc_edge_parapet_corner", EdgeKind.ParapetCorner, EdgeSide.East, -1, new Vector3(px, top, D + 0.65f), 0f);
            var se = Mod("uc_edge_parapet_corner", EdgeKind.ParapetCorner, EdgeSide.East, -1, new Vector3(px, top, -0.65f), 0f); se.Mirror = true;
            p.Add(ne); p.Add(se);
            float run = D - 2f * 3.35f; int cnt = Mathf.RoundToInt(run / 8f); float len = run / cnt;   // stretched by under half a percent to meet the posts
            for (int k = 0; k < cnt; k++)
            {
                var m = Mod("uc_edge_parapet", EdgeKind.Parapet, EdgeSide.East, -1, new Vector3(px, top, 3.35f + (k + 0.5f) * len), 90f); m.LenScale = len / 8f; p.Add(m);
            }
            for (float z = 0; z < D - 0.01f; z += Seg)
            {
                float sl = Mathf.Min(Seg, D - z);
                p.Add(Mass("uc_edge_rimface", EdgeKind.RimFace, EdgeSide.East, new Vector3(L + 1.5f, top - 1f - RimDepth - 20f, z + sl * 0.5f), new Vector3(3f, RimDepth + 21f, sl), 0f));
            }
            return p;
        }

        /// GDD-D256: the four-sided wall of a cropped map: the West side's megablock wall on every side, a shutter alcove (two jambs, a row of bays,
        /// a lintel over it) at every street mouth, the corners closed by the slabs running 20 m past each end. A plain first pass; the art is later.
        static List<EdgePiece> WalledPlan(MapSpec s)
        {
            var p = new List<EdgePiece>(); var mouths = Mouths(s); float L = s.L, D = s.D;
            foreach (var side in new[] { EdgeSide.West, EdgeSide.East, EdgeSide.South, EdgeSide.North })
            {
                bool alongZ = side == EdgeSide.West || side == EdgeSide.East; float len = alongZ ? D : L;
                float yaw = side == EdgeSide.West ? 90f : side == EdgeSide.East ? 270f : side == EdgeSide.South ? 0f : 180f;
                // a point `out` metres beyond the edge (out > 0 is outside), `a` metres along it
                Vector3 At(float a, float y, float o) => side == EdgeSide.West ? new Vector3(-o, y, a) : side == EdgeSide.East ? new Vector3(L + o, y, a)
                    : side == EdgeSide.South ? new Vector3(a, y, -o) : new Vector3(a, y, D + o);
                Vector3 Size(float acrossOut, float h, float along) => alongZ ? new Vector3(acrossOut, h, along) : new Vector3(along, h, acrossOut);
                var mine = new List<int>(); for (int i = 0; i < mouths.Count; i++) if (mouths[i].Side == side && mouths[i].What == "street") mine.Add(i);
                mine.Sort((a, b) => mouths[a].Centre.CompareTo(mouths[b].Centre));
                p.Add(Mass("uc_edge_wall", EdgeKind.Wall, side, At(len * 0.5f, GroundY - 0.5f, 19f), Size(14f, WallTop, len + 40f)));
                float a0 = -20f;
                foreach (int i in mine)
                {
                    var m = mouths[i]; float lo = m.Centre - m.Width * 0.5f, hi = m.Centre + m.Width * 0.5f;
                    if (lo > a0) p.Add(Mass("uc_edge_wall", EdgeKind.Wall, side, At((a0 + lo) * 0.5f, GroundY - 0.5f, 6.8f), Size(10.4f, WallTop, lo - a0)));
                    p.Add(Mass("uc_edge_wall", EdgeKind.Wall, side, At(m.Centre, GroundY + 14f, 6.8f), Size(10.4f, WallTop - 14.5f, m.Width)));   // the lintel
                    a0 = hi;
                }
                if (a0 < len + 20f) p.Add(Mass("uc_edge_wall", EdgeKind.Wall, side, At((a0 + len + 20f) * 0.5f, GroundY - 0.5f, 6.8f), Size(10.4f, WallTop, len + 20f - a0)));
                foreach (int i in mine)
                {
                    var m = mouths[i]; int nb = Mathf.Max(1, Mathf.FloorToInt((m.Width - 2f) / 4f));
                    foreach (float sg in new[] { -1f, 1f }) p.Add(Mod("uc_edge_shutter_jamb", EdgeKind.ShutterJamb, side, i, At(m.Centre + sg * (nb * 2f + 1.2f), GroundY, 2.6f), yaw));
                    for (int k = 0; k < nb; k++) p.Add(Mod("uc_edge_shutter_bay", EdgeKind.ShutterBay, side, i, At(m.Centre + (k - (nb - 1) * 0.5f) * 4f, GroundY, 2.6f), yaw));
                }
            }
            return p;
        }

        // ================================================================================================ the stand-ins for the masses
        sealed class Acc
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> T = new List<int>();
            public int Tris => T.Count / 3;
            public void Box(Vector3 c, Vector3 s, Color col)
            {
                var h = s * 0.5f; Face(c, Vector3.right, h, col); Face(c, Vector3.left, h, col); Face(c, Vector3.up, h, col); Face(c, Vector3.back, h, col); Face(c, Vector3.forward, h, col);
            }
            void Face(Vector3 c, Vector3 n, Vector3 h, Color col)
            {
                Vector3 u, v;
                if (n == Vector3.up) { v = Vector3.back; u = Vector3.right; } else if (n == Vector3.right) { u = Vector3.back; v = Vector3.up; }
                else if (n == Vector3.left) { u = Vector3.forward; v = Vector3.up; } else if (n == Vector3.back) { u = Vector3.left; v = Vector3.up; } else { u = Vector3.right; v = Vector3.up; }
                var o = Vector3.Scale(n, h); var du = Vector3.Scale(u, h); var dv = Vector3.Scale(v, h);
                int b = V.Count; V.Add(c + o - du - dv); V.Add(c + o + du - dv); V.Add(c + o + du + dv); V.Add(c + o - du + dv);
                for (int i = 0; i < 4; i++) { N.Add(n); C.Add(col); U.Add(Vector2.zero); }
                bool flip = Vector3.Dot(Vector3.Cross(V[b + 1] - V[b], V[b + 2] - V[b]), n) < 0f;
                if (flip) { T.Add(b); T.Add(b + 2); T.Add(b + 1); T.Add(b); T.Add(b + 3); T.Add(b + 2); } else { T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3); }
            }
        }

        sealed class Side { public Acc MassLit = new Acc(), MassGlow = new Acc(), KitLit = new Acc(), KitGlow = new Acc(); }

        /// Where the ASSET-114 meshes come from (a module id, null if it is not registered). A test replaces it.
        public static Func<string, Mesh> MeshSource = id => HlMeshRefs.TryGet(id + "-lod0", out var m, out _) ? m : null;

        static void Compose(EdgePiece pc, Side sd)
        {
            if (pc.Kind == EdgeKind.Wall || pc.Kind == EdgeKind.RimFace)
            {
                var size = pc.Hi - pc.Lo; var c = pc.Pos + new Vector3(0, size.y * 0.5f, 0);
                if (pc.Kind == EdgeKind.Wall)
                {
                    sd.MassLit.Box(c, size, Lin(Gun));
                    if (size.x < 12f && size.y > 10f) WallBands(pc, size, sd);
                }
                else
                {
                    sd.MassLit.Box(c, size, Lin(GunDeep));
                    for (float y = 8f; y < size.y; y += 14f) sd.MassLit.Box(new Vector3(pc.Pos.x + 1.9f, pc.Pos.y + y, pc.Pos.z), new Vector3(0.8f, 0.8f, size.z), Lin(Grey));
                    sd.MassGlow.Box(new Vector3(pc.Pos.x + 1.55f, pc.Pos.y + size.y - 1.6f, pc.Pos.z), new Vector3(0.15f, 0.35f, size.z), Lin(Red));
                }
                return;
            }
            var mesh = MeshSource != null ? MeshSource(pc.Id) : null; if (mesh == null || !mesh.isReadable) return;
            Append(sd, mesh, pc);
        }

        /// The west wall's city face (x -1.6): a floor line every 4 m and sparse lit windows, so the wall reads as a megablock, not a slab. Same recipe as the moat bands.
        static void WallBands(EdgePiece pc, Vector3 size, Side sd)
        {
            float face = pc.Pos.x + size.x * 0.5f, z0 = pc.Pos.z - size.z * 0.5f, z1 = pc.Pos.z + size.z * 0.5f; var glow = Lin("ffb85a");
            for (float y = GroundY + 5f; y < GroundY + size.y - 1f; y += 4f)
            {
                sd.MassLit.Box(new Vector3(face + 0.1f, y + 2f, pc.Pos.z), new Vector3(0.2f, 0.25f, size.z), Lin(GunDeep));
                int lv = Mathf.RoundToInt((y - GroundY) / 4f);
                for (float z = z0 + 2f; z + 3.5f < z1; z += 7f)
                    if (UndercityRing.Hash(lv, Mathf.RoundToInt(z), 31) < 0.28f) sd.MassGlow.Box(new Vector3(face + 0.1f, y + 1f, z + 1.75f), new Vector3(0.15f, 1.3f, 3.5f), glow);
            }
        }

        static void Append(Side sd, Mesh m, EdgePiece pc)
        {
            var v = m.vertices; var n = m.normals; var uv = m.uv; var col = m.colors;
            bool hasN = n != null && n.Length == v.Length, hasUv = uv != null && uv.Length == v.Length, hasC = col != null && col.Length == v.Length;
            var idx = new List<int>(); for (int s = 0; s < m.subMeshCount; s++) idx.AddRange(m.GetTriangles(s));
            Color mass = Lin(Grey), trim = Lin(Red), glass = Lin(Gun); Color glow = KitMeshes.GlowVertex(Lin(Sodium), 255);
            var q = Quaternion.Euler(0, pc.Yaw, 0) * Quaternion.Euler(0, 0, pc.Roll);
            float ls = pc.LenScale > 0f ? pc.LenScale : 1f; var sc = new Vector3(ls, 1f, pc.Mirror ? -1f : 1f); var off = pc.Pos + Vector3.up * pc.Lift;
            var role = new byte[v.Length]; var w = new Vector3[v.Length]; var wn = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i].x = -v[i].x; if (hasN) n[i].x = -n[i].x;   // glTFast's x negation folded back
                var c = hasC ? col[i] : Color.red;
                role[i] = (byte)(c.r > 0.5f && c.g < 0.5f && c.b < 0.5f ? 0 : c.g > 0.5f && c.r < 0.5f && c.b < 0.5f ? 1 : c.b > 0.5f && c.r < 0.5f && c.g < 0.5f ? 2 : c.r < 0.5f && c.g < 0.5f && c.b < 0.5f ? 3 : 0);
                w[i] = off + q * Vector3.Scale(v[i], sc);
                wn[i] = hasN ? (q * Vector3.Scale(n[i], new Vector3(1f / sc.x, 1f, 1f / sc.z))).normalized : Vector3.up;
            }
            var mapL = new Dictionary<int, int>(); var mapG = new Dictionary<int, int>();
            for (int t = 0; t + 2 < idx.Count; t += 3)
            {
                int a = idx[t], b = idx[t + 1], c2 = idx[t + 2]; bool g = role[a] == 2; var acc = g ? sd.KitGlow : sd.KitLit; var map = g ? mapG : mapL;
                var gn = Vector3.Cross(w[b] - w[a], w[c2] - w[a]);
                if (Vector3.Dot(gn, wn[a] + wn[b] + wn[c2]) < 0f) { int tmp = b; b = c2; c2 = tmp; }
                foreach (int vi in new[] { a, b, c2 })
                {
                    if (!map.TryGetValue(vi, out int k))
                    {
                        k = acc.V.Count; map[vi] = k; acc.V.Add(w[vi]); acc.N.Add(wn[vi]); acc.U.Add(hasUv ? uv[vi] : Vector2.zero);
                        acc.C.Add(role[vi] == 0 ? mass : role[vi] == 1 ? trim : role[vi] == 2 ? glow : glass);
                    }
                    acc.T.Add(k);
                }
            }
        }

        // ================================================================================================ the view
        public static int Draws { get; private set; }
        public static int Triangles { get; private set; }

        /// Builds the edge under `parent` for an Undercity district (replacing the last one); null for any other district or look.
        public static GameObject Mount(Transform parent, District d)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var old = parent.GetChild(i); if (old.name != RootName) continue;
                old.name = RootName + " (gone)";
                if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject); else UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            Draws = 0; Triangles = 0;
            if (!LookProfile.Undercity || d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity) return null;
            MapSpec spec; try { spec = AuthoredMap.LoadCached(d.Level.MapName ?? "undercity"); } catch (Exception) { return null; }
            var lit = HlPalette.Lit; var atlas = HlMeshRefs.Texture(KitMeshes.AtlasName);
            var massMat = new Material(lit) { name = "uc edge mass" }; massMat.SetColor("_BaseColor", Color.white); massMat.SetFloat("_UseVertexColor", 1f); massMat.SetFloat("_WashScale", 0.6f);
            var massGlow = new Material(lit) { name = "uc edge mass glow" }; massGlow.SetColor("_BaseColor", Color.white); massGlow.SetFloat("_UseVertexColor", 1f); massGlow.SetFloat("_EmissionFromVertex", 1f); massGlow.SetColor("_EmissionColor", new Color(1.7f, 1.7f, 1.7f, 1f));
            // the Foundry kit's two materials (DistrictView.Kit.cs BuildKitMaterials): the set on the trim atlas, and the one glow material
            var kitMat = new Material(lit) { name = "uc edge kit", enableInstancing = true }; kitMat.SetColor("_BaseColor", Color.white); kitMat.SetFloat("_UseVertexColor", 1f); if (atlas != null) kitMat.SetTexture("_BaseMap", atlas);
            var kitGlow = new Material(lit) { name = "uc edge kit glow", enableInstancing = true }; kitGlow.SetColor("_BaseColor", Color.white); kitGlow.SetFloat("_UseVertexColor", 1f); if (atlas != null) kitGlow.SetTexture("_BaseMap", atlas);
            kitGlow.SetFloat("_EmissionFromVertex", 1f); kitGlow.SetVector("_EmissionColor", new Vector4(KitMeshes.GlowGain, KitMeshes.GlowGain, KitMeshes.GlowGain, 1f)); kitGlow.SetFloat("_KitWin", 1f);
            var root = new GameObject(RootName); root.transform.SetParent(parent, false);
            var sides = new Dictionary<EdgeSide, Side>();
            foreach (var pc in Plan(spec))
            {
                if (!sides.TryGetValue(pc.Side, out var sd)) sides[pc.Side] = sd = new Side();
                Compose(pc, sd);
            }
            foreach (var kv in sides)
            {
                Emit(root.transform, "mass " + kv.Key, kv.Value.MassLit, massMat, true); Emit(root.transform, "mass glow " + kv.Key, kv.Value.MassGlow, massGlow, false);
                Emit(root.transform, "kit " + kv.Key, kv.Value.KitLit, kitMat, true); Emit(root.transform, "kit glow " + kv.Key, kv.Value.KitGlow, kitGlow, false);
            }
            return root;
        }

        static void Emit(Transform root, string name, Acc a, Material m, bool shadows)
        {
            if (a.V.Count == 0) return;
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var mesh = new Mesh { name = "uc edge " + name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(a.V); mesh.SetNormals(a.N); mesh.SetColors(a.C); mesh.SetUVs(0, a.U); mesh.SetTriangles(a.T, 0); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.renderingLayerMask |= HlLook.SpillLayer;
            Draws++; Triangles += a.Tris;
        }
    }
}
