using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Undercity pass B, the housing plan (BOARD "Undercity pass B: plan", 2026-11-23; ASSET-102 canon kit, kr0: "use the kits"): which kit piece goes
    // where over the voxel massing UndercityGen built (RaidLevel.Under). Pure placement: the same level gives the same list; its own hash stream;
    // nothing here is a rule, nothing has a collider, nothing reads LookProfile (the view reads `look uchousing`). The voxels stay the truth
    // (TDD-D52): a piece only skins or dresses voxels that are already there, or stands where the walk does not go (roofs off the perch cells,
    // the plateau's back, the yard at the mound's foot, over the gate above 14 m, behind the west map edge).
    //
    // Piece contract (UcHousePiece), grid metres, y up:
    //   Shape   what it is (UcHouse); Course which part of a building it dresses (UcCourse).
    //   Pack, Piece   the ASSET-102 kit piece (pack folder under Art/Kitbash, the piece's node name in that pack's GLB), or Pack "hl" for our own
    //           gap fillers. Kit.Of(shape) lists every allowed (pack, piece) pair; the plan picks one by Variant, the view may fall back within it.
    //   Pos     the centre of the piece's box; Size its box: x along the wall (or world x for roof, ground and backdrop pieces), y height, z depth
    //           out from the wall (or world z). Wall pieces stand Size.z proud of the face, seated on it (Seat = 0, within 0.3 m).
    //   Dir     the facing for wall pieces (HlDressing: 0 +x, 1 -x, 2 +z, 3 -z), -1 otherwise.
    //   Lot     the UndercityLayout.Lots index it dresses (-1 for the gate, the terrace, the street and the backdrop).
    //   Chunk   the district chunk it rides (0 without a district: a sweep).
    //   Tone    its colour band: never red (red is the State's only; CP-5). The gate, the tower and the water tower are Terracotta or Ochre.
    //   Variant a stable 0..255 pick.
    public enum UcHouse : byte
    {
        Facade, TowerSkin, WalledSkin, Plinth, Storefront, AcUnit, Conduit, FireStair, Cornice, Crown, RoofShack,
        GateArch, CableWeb, MassSkin, NeonFrame, TerraceShack, TarpStall, StreetCart, StallGoods, WaterTower,
        Garbage, KerbCover, Skywalk, Backdrop,
    }

    public enum UcCourse : byte { Base, Middle, Top, Gate, Terrace, Street, Backdrop }

    public enum UcTone : byte { Plaster, Terracotta, Ochre, Rust, Cream, StateGrey, Teal, Steel }

    public struct UcHousePiece
    {
        public UcHouse Shape; public UcCourse Course;
        public string Pack, Piece;
        public Vector3 Pos, Size;
        public int Dir, Lot, Chunk;
        public float Seat;
        public UcTone Tone;
        public byte Variant;
        public bool IsWall => Dir >= 0;
    }

    public static class UndercityHousing
    {
        public const int Stream = 0x40C5;
        public const float Proud = 0.6f, AcProud = 0.8f, StairProud = 2f, SetBack = 2f, Lane = HlDressing.LaneWidth;

        /// The kit pieces each shape may use (pack, piece). kr0's kit first; Pack "hl" only where the kit has no piece.
        public static class Kit
        {
            const string P01 = "pack_01_modular_buildings", P02 = "pack_02_mega_skyline", P04 = "pack_04_roads_skywalks", P05 = "pack_05_neon_signage",
                P06 = "pack_06_set_dressing_garbage", P07 = "pack_07_tokyo_shanty_buildings", P08 = "pack_08_retro_megablocks", P09 = "pack_09_hvac_piping_arrays",
                P10 = "pack_10_barriers_kegs", P11 = "pack_11_kowloon_favela", Tower = "cyberpunk_tower", Hl = "hl";
            static string[] L(string pack, params string[] p) { var r = new string[p.Length]; for (int i = 0; i < p.Length; i++) r[i] = pack + "|" + p[i]; return r; }
            static string[] Cat(params string[][] a) { var r = new List<string>(); foreach (var x in a) r.AddRange(x); return r.ToArray(); }

            public static readonly string[] FacadeTall = L(P08, "Retro_Skyscraper_Olive_A", "Retro_Night_Neon_Block_B", "Retro_Skyscraper_Cantilever_B", "Retro_Bridged_Alley_Block_A");
            public static readonly string[] FacadeMid = Cat(L(P07, "Tokyo_07_Tall_Olive_Tenement", "Tokyo_05_Stairway_Alley_Block", "Tokyo_02_Yellow_Arch_Tower"), L(P11, "Kowloon_Shack_Twin_Stack"));
            public static readonly string[] FacadeLow = L(P01, "KitA_Pod_01_IndustrialStrip", "KitB_Pod_01_CantileverL", "KitB_Pod_02_TowerStepped", "KitB_Pod_05_EndCap");
            public static readonly string[] FacadeKerb = L(P01, "KitB_Glazed_Lobby", "KitB_Industrial_Warehouse");
            public static readonly string[] TowerSkin = L(Tower, "cyberpunk_tower");
            public static readonly string[] WalledSkin = Cat(L(P11, "Kowloon_Hero_Walled_Block", "Kowloon_Shack_Concrete_Shaft", "Kowloon_Shack_Cantilever_Cage", "Kowloon_Shack_Corner_Bay"));
            public static readonly string[] Plinth = L(Hl, "state_base_trim");
            public static readonly string[] Storefront = L(P01, "KitA_Storefront_Bay_A", "KitA_Storefront_Bay_B", "KitA_Storefront_Bay_C");
            public static readonly string[] AcUnit = Cat(L(P09, "AC_Condenser_Single_RoundFan_A", "AC_Condenser_SquareGrille_B", "AC_Condenser_Curved_WideGrille_D", "AC_Condenser_Twin_Compact_F",
                "AC_Condenser_Louver_Hood_H", "AC_Condenser_Radial_Grille_I", "AC_Condenser_Mini_VerticalSlats_K"), L(P11, "Kowloon_AC_Wall_Cluster"));
            public static readonly string[] Conduit = L(P09, "Wall_Conduit_Vertical_Riser_Spine", "Wall_Conduit_Riser_L_Left", "Wall_Conduit_Dual_Tier_Run", "Wall_Conduit_Cable_Tray_Long_A");
            public static readonly string[] FireStair = L(P11, "Kowloon_Stair_ZigZag_Flight");
            public static readonly string[] Cornice = L(P01, "KitA_Rooftop_Parapet_U", "KitA_Rooftop_BullnoseCap");
            public static readonly string[] Crown = Cat(L(P11, "Kowloon_WaterTank_Rust_Barrel", "Kowloon_WaterTank_Blue_Twin", "Kowloon_Shack_Roof_Penthouse", "Kowloon_Dish_Cluster", "Kowloon_Solar_Patch_Rack"),
                L(P01, "KitA_Rooftop_MechVent", "KitA_Rooftop_ManifoldCap", "KitA_Rooftop_ConduitTrench"), L(P09, "HVAC_Array_01_TripleOlive_L_Duct", "HVAC_Array_02_PerimeterFrame_DualRun"));
            public static readonly string[] RoofShack = L(P11, "Kowloon_Shack_Corrugated_2x4", "Kowloon_Shack_Cantilever_Cage", "Kowloon_Laundry_Cage", "Kowloon_Pipe_Ladder_Riser");
            public static readonly string[] GateArch = L(P11, "Kowloon_Alley_Gate_Arch");
            public static readonly string[] CableWeb = L(P11, "Kowloon_Cable_Web_Span");
            public static readonly string[] MassSkin = L(P11, "Kowloon_Shack_Bridge_Pod");
            public static readonly string[] NeonFrame = L(P05, "Sign_Food_Market_Wide", "Sign_Repair_Clinic", "Sign_Repair_Cog", "Sign_Salvage_Square", "Sign_Pawn_Shield", "Sign_Bar_Stack_Vertical",
                "Sign_Vertical_Marquee_Blue", "Sign_Vertical_Tube_Green", "Sign_Pill_Orange_Blue", "Sign_Bar_Wide");
            public static readonly string[] TerraceShack = L(P11, "Kowloon_Shack_Corrugated_2x4", "Kowloon_Shack_Roof_Penthouse");
            public static readonly string[] TarpStall = L(P11, "Kowloon_Shack_Tarp_Stall");
            public static readonly string[] StreetCart = Cat(L(P11, "Kowloon_Street_Cart_Stall"), L(P06, "Kiosk_Street_Noodle_Stall"));
            public static readonly string[] StallGoods = Cat(L(P10, "Keg_Steel_Double_ShortStack", "Keg_Steel_Short_Single", "Gas_Cylinder_Blue_Cap", "Gas_Cylinder_Orange_Domed"), L(P06, "Milk_Crate_Cluster_OrangeBlue_A", "Cardboard_Cluster_Stacked"));
            public static readonly string[] WaterTower = L(P11, "Kowloon_WaterTank_Rust_Barrel", "Kowloon_WaterTank_Blue_Twin");
            public static readonly string[] Garbage = L(P06, "Trash_Bag_Pile_AlleyRow", "Trash_Bag_Pile_SingleCluster", "Dumpster_Closed_Green", "Dumpster_Open_Overflowing", "Cardboard_Cluster_Crushed", "Curb_Scatter_Debris_Pile");
            // no red: the red hazard drums are left out (CP-5)
            public static readonly string[] KerbCover = L(P10, "Barricade_Cones_3Pole", "Guardrail_Wide_WhiteOrange", "Guardrail_Narrow_WhiteGreen", "Hazard_Drum_Chevron_YellowA", "WheelStop_Block_Concrete", "Bollard_Reflector_01");
            public static readonly string[] Skywalk = Cat(L(P04, "Skywalk_Brutalist_Conduit"), L(P01, "KitB_BridgeDeck_L_Skybridge"));
            public static readonly string[] Backdrop = L(P02, "BG_01_Slanted_XBrace_Tower", "BG_02_Blocky_Cutout_Tower", "BG_03_Pyramid_Base_Monolith", "BG_05_Cantilever_Vent_Block",
                "BG_06_Narrow_Stepped_Spire", "BG_08_Corner_Industrial_Tower", "Mega_01_Cantilever_Arcology", "Mega_02_Split_Monolith");

            public static string[] Of(UcHouse s)
            {
                switch (s)
                {
                    case UcHouse.Facade: return Cat(FacadeTall, FacadeMid, FacadeLow, FacadeKerb);
                    case UcHouse.TowerSkin: return TowerSkin; case UcHouse.WalledSkin: return WalledSkin; case UcHouse.Plinth: return Plinth;
                    case UcHouse.Storefront: return Storefront; case UcHouse.AcUnit: return AcUnit; case UcHouse.Conduit: return Conduit;
                    case UcHouse.FireStair: return FireStair; case UcHouse.Cornice: return Cornice; case UcHouse.Crown: return Crown;
                    case UcHouse.RoofShack: return RoofShack; case UcHouse.GateArch: return GateArch; case UcHouse.CableWeb: return CableWeb;
                    case UcHouse.MassSkin: return MassSkin; case UcHouse.NeonFrame: return NeonFrame; case UcHouse.TerraceShack: return TerraceShack;
                    case UcHouse.TarpStall: return TarpStall; case UcHouse.StreetCart: return StreetCart; case UcHouse.StallGoods: return StallGoods;
                    case UcHouse.WaterTower: return WaterTower; case UcHouse.Garbage: return Garbage; case UcHouse.KerbCover: return KerbCover;
                    case UcHouse.Skywalk: return Skywalk; default: return Backdrop;
                }
            }
        }

        static uint H(int a, int b, int c, int d, int seed) => HlDressing.Hash(a, b, c, d, seed ^ Stream);

        static readonly int[] PerchDx = { 0, 3, -3, 0, 0, 3, 3, -3, -3 }, PerchDz = { 0, 0, 0, 3, -3, 3, -3, 3, -3 };   // RaidSniper's perch offsets (EX-3)

        /// <summary>The housing pieces of a district (its chunks give Chunk and the snipers' perch cells).</summary>
        public static List<UcHousePiece> Place(District d) => Place(d.Level, d);

        /// <summary>The same from a level alone (district null: Chunk 0, perch cells from the 8 m chunk lattice), for seed sweeps.</summary>
        public static List<UcHousePiece> Place(RaidLevel lv, District d = null)
        {
            var list = new List<UcHousePiece>();
            if (lv == null || lv.Under == null || lv.Profile != ProfileId.Undercity) return list;
            var c = new Ctx { Lv = lv, U = lv.Under, D = d, Seed = lv.Seed };
            c.Perches = PerchCells(lv, d);
            for (int i = 0; i < c.U.Lots.Count; i++) Building(c, i, list);
            Gate(c, list);
            Terrace(c, list);
            Street(c, list);
            Backdrop(c, list);
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                uint h = H(Mathf.FloorToInt(p.Pos.x * 4f), Mathf.FloorToInt(p.Pos.y * 4f), Mathf.FloorToInt(p.Pos.z * 4f), 700 + (int)p.Shape, c.Seed);
                p.Variant = (byte)(h >> 24);
                var kit = Kit.Of(p.Shape);
                if (p.Pack == null) { var pick = kit[p.Variant % kit.Length].Split('|'); p.Pack = pick[0]; p.Piece = pick[1]; }
                if (d != null && p.Chunk == 0) p.Chunk = ChunkUnder(lv, d, p);
                list[i] = p;
            }
            return list;
        }

        sealed class Ctx { public RaidLevel Lv; public UndercityLayout U; public District D; public int Seed; public HashSet<long> Perches; }

        static long Key(int x, int z) => ((long)x << 20) | (uint)z;

        /// <summary>The snipers' perch cells on Undercity roofs (x, z): each standing roof chunk's centre and the 8 cells 3 m off it.</summary>
        public static HashSet<long> PerchCells(RaidLevel lv, District d)
        {
            var s = new HashSet<long>();
            if (d != null)
            {
                foreach (var ch in d.Chunks)
                {
                    if (ch.Kind != ChunkKind.Block || ch.MaxY + 1 < 6 || ch.CentreX >= lv.AvA) continue;
                    for (int k = 0; k < PerchDx.Length; k++) s.Add(Key(Mathf.FloorToInt(ch.CentreX) + PerchDx[k], Mathf.FloorToInt(ch.CentreZ) + PerchDz[k]));
                }
                return s;
            }
            int C = HlTune.UpperChunk;
            foreach (var l in lv.Under.Lots)
                for (int cx = l.X / C; cx * C < l.X + l.W; cx++)
                    for (int cz = l.Z / C; cz * C < l.Z + l.D; cz++)
                    {
                        int x0 = Mathf.Max(l.X, cx * C), x1 = Mathf.Min(l.X + l.W, cx * C + C), z0 = Mathf.Max(l.Z, cz * C), z1 = Mathf.Min(l.Z + l.D, cz * C + C);
                        int fx = Mathf.FloorToInt((x0 + x1) * 0.5f), fz = Mathf.FloorToInt((z0 + z1) * 0.5f);
                        for (int k = 0; k < PerchDx.Length; k++) s.Add(Key(fx + PerchDx[k], fz + PerchDz[k]));
                    }
            return s;
        }

        static bool HitsPerch(Ctx c, int x, int z, int w, int dd)
        {
            for (int zz = z; zz < z + dd; zz++) for (int xx = x; xx < x + w; xx++) if (c.Perches.Contains(Key(xx, zz))) return true;
            return false;
        }

        static UcHousePiece Wall(UcHouse s, UcCourse course, int lot, UcLot l, int dir, float along, float y, float w, float h, float proud, UcTone tone)
        {
            Vector3 n = HlDressing.Outward(dir), face;
            if (dir == 0) face = new Vector3(l.X + l.W, 0, along); else if (dir == 1) face = new Vector3(l.X, 0, along);
            else if (dir == 2) face = new Vector3(along, 0, l.Z + l.D); else face = new Vector3(along, 0, l.Z);
            return new UcHousePiece { Shape = s, Course = course, Pos = face + n * (proud * 0.5f) + Vector3.up * y, Size = new Vector3(w, h, proud), Dir = dir, Lot = lot, Tone = tone };
        }

        static UcTone ToneOf(byte ink) => ink == Ink.Rust ? UcTone.Rust : ink == Ink.Ochre ? UcTone.Ochre : ink == Ink.Cream ? UcTone.Cream : ink == Ink.AwnTeal ? UcTone.Teal : UcTone.StateGrey;

        // ---- one building: base, middle, top
        static void Building(Ctx c, int li, List<UcHousePiece> list)
        {
            var l = c.U.Lots[li];
            bool bare = l.VaultFace;   // CP-3, EX-6: the vault-face lot keeps its State look (no shutters, signs, mouths or AC)
            float mid0 = l.Base, midH = l.Roof - 1 - l.Base;
            // middle: the facade skin for the building's type (the view fits it to the voxel block)
            if (l.Kind == UcLotKind.Tower)
                list.Add(new UcHousePiece { Shape = UcHouse.TowerSkin, Course = UcCourse.Middle, Pos = new Vector3(l.ShaftX + l.ShaftW * 0.5f, (l.Base + l.ShaftTop) * 0.5f, l.ShaftZ + l.ShaftD * 0.5f), Size = new Vector3(l.ShaftW, l.ShaftTop - l.Base, l.ShaftD), Dir = -1, Lot = li, Tone = ToneOf(l.WallInk) });
            else if (l.Kind == UcLotKind.WalledHalf)
                list.Add(new UcHousePiece { Shape = UcHouse.WalledSkin, Course = UcCourse.Middle, Pos = new Vector3(l.X + l.W * 0.5f, mid0 + midH * 0.5f, l.Z + l.D * 0.5f), Size = new Vector3(l.W, midH, l.D), Dir = -1, Lot = li, Tone = ToneOf(l.WallInk) });
            else
            {
                var kit = l.Kind == UcLotKind.Kerb ? Kit.FacadeKerb : l.Top >= 28 ? Kit.FacadeTall : l.Top >= 18 ? Kit.FacadeMid : Kit.FacadeLow;
                var pick = kit[(int)(H(l.X, l.Z, l.Top, 1, c.Seed) % (uint)kit.Length)].Split('|');
                list.Add(new UcHousePiece { Shape = UcHouse.Facade, Course = UcCourse.Middle, Pack = pick[0], Piece = pick[1], Pos = new Vector3(l.X + l.W * 0.5f, mid0 + midH * 0.5f, l.Z + l.D * 0.5f), Size = new Vector3(l.W, midH, l.D), Dir = -1, Lot = li, Tone = ToneOf(l.WallInk) });
            }
            // base: storefront bays on every open face, on the 4 m bays (the vault-face lot: its State plinth only)
            int fronts = 0;
            for (int dir = 0; dir < 4 && !bare; dir++)
            {
                if ((l.Faces & (1 << dir)) == 0) continue;
                if (dir == 0 && l.X + l.W >= c.U.Kerb) continue;   // the kerb face toward the avenue keeps the State base
                int len = dir < 2 ? l.D : l.W, o = dir < 2 ? l.Z : l.X;
                for (int b = 0; b + UndercityGen.Lattice <= len; b += UndercityGen.Lattice)
                {
                    list.Add(Wall(UcHouse.Storefront, UcCourse.Base, li, l, dir, o + b + 2f, l.Base * 0.5f, UndercityGen.Lattice, l.Base, Proud, ToneOf(l.BaseInk)));
                    fronts++;
                }
            }
            if (fronts == 0)
                list.Add(new UcHousePiece { Shape = UcHouse.Plinth, Course = UcCourse.Base, Pos = new Vector3(l.X + l.W * 0.5f, l.Base * 0.5f, l.Z + l.D * 0.5f), Size = new Vector3(l.W, l.Base, l.D), Dir = -1, Lot = li, Tone = ToneOf(l.BaseInk) });
            // middle: AC units in rows on the floor lines (every third floor line, alternate bay columns), seated on the wall
            if (!bare && l.Kind != UcLotKind.Tower)
                for (int dir = 0; dir < 4; dir++)
                {
                    if ((l.Faces & (1 << dir)) == 0) continue;
                    int len = dir < 2 ? l.D : l.W, o = dir < 2 ? l.Z : l.X;
                    for (int f = 1; f < l.Floors; f += 3)
                        for (int b = ((f / 3) & 1) * UndercityGen.Lattice; b + UndercityGen.Lattice <= len; b += 2 * UndercityGen.Lattice)
                            list.Add(Wall(UcHouse.AcUnit, UcCourse.Middle, li, l, dir, o + b + 2f, l.FloorLine(f) + 0.6f, 1.6f, 1.2f, AcProud, UcTone.Steel));
                }
            // corner lots: a conduit riser and fire stairs on the open x face (never the kerb face)
            if (!bare && l.Corner && l.Kind == UcLotKind.Tenement && l.Floors >= 2)
            {
                int dir = (l.Faces & 1) != 0 && l.X + l.W < c.U.Kerb ? 0 : (l.Faces & 2) != 0 ? 1 : -1;
                if (dir >= 0)
                {
                    float atEdge = (l.Faces & 8) != 0 ? l.Z + 1f : l.Z + l.D - 1f;
                    list.Add(Wall(UcHouse.Conduit, UcCourse.Middle, li, l, dir, atEdge, mid0 + midH * 0.5f, 0.8f, midH, 0.5f, UcTone.Steel));
                    for (int f = 0; f + 2 <= l.Floors; f += 2)
                        list.Add(Wall(UcHouse.FireStair, UcCourse.Middle, li, l, dir, l.Z + l.D * 0.5f, l.FloorLine(f) + 3f, 6f, 6f, StairProud, UcTone.Steel));
                }
            }
            // top: a cornice on the roof edge and a crown 2 m back, off the snipers' perch cells
            float roofY = l.Kind == UcLotKind.Tower ? l.ShaftTop : l.Roof;
            int rx = l.Kind == UcLotKind.Tower ? l.ShaftX : l.X, rz = l.Kind == UcLotKind.Tower ? l.ShaftZ : l.Z, rw = l.Kind == UcLotKind.Tower ? l.ShaftW : l.W, rd = l.Kind == UcLotKind.Tower ? l.ShaftD : l.D;
            list.Add(new UcHousePiece { Shape = UcHouse.Cornice, Course = UcCourse.Top, Pos = new Vector3(rx + rw * 0.5f, roofY + 0.5f, rz + rd * 0.5f), Size = new Vector3(rw, 1f, rd), Dir = -1, Lot = li, Tone = ToneOf(l.WallInk) });
            if (l.Kind == UcLotKind.WalledHalf) { RoofShacks(c, li, l, list); return; }
            int cs = rw >= 14 && rd >= 14 ? 4 : 3;
            int[][] spots = { new[] { rx + 2, rz + 2 }, new[] { rx + rw - 2 - cs, rz + 2 }, new[] { rx + 2, rz + rd - 2 - cs }, new[] { rx + rw - 2 - cs, rz + rd - 2 - cs }, new[] { rx + (rw - cs) / 2, rz + 2 }, new[] { rx + (rw - cs) / 2, rz + rd - 2 - cs } };
            int start = (int)(H(l.X, l.Z, 2, 3, c.Seed) % (uint)spots.Length);
            for (int k = 0; k < spots.Length; k++)
            {
                var s = spots[(start + k) % spots.Length];
                if (HitsPerch(c, s[0], s[1], cs, cs)) continue;
                list.Add(new UcHousePiece { Shape = UcHouse.Crown, Course = UcCourse.Top, Pos = new Vector3(s[0] + cs * 0.5f, roofY + 1.5f, s[1] + cs * 0.5f), Size = new Vector3(cs, 3f, cs), Dir = -1, Lot = li, Tone = UcTone.Rust });
                break;
            }
        }

        // The walled roof (EX-5): an ordinary roof; its shacks ring the edge (2 to 6 m in), the walkable middle stays free, never on a perch cell.
        static void RoofShacks(Ctx c, int li, UcLot l, List<UcHousePiece> list)
        {
            for (int x = l.X + 2; x + 4 <= l.X + l.W - 2; x += 6)
                foreach (int z in new[] { l.Z + 2, l.Z + l.D - 6 })
                {
                    if (HitsPerch(c, x, z, 4, 4) || (H(x, z, li, 5, c.Seed) & 3) == 0) continue;
                    list.Add(new UcHousePiece { Shape = UcHouse.RoofShack, Course = UcCourse.Top, Pos = new Vector3(x + 2f, l.Roof + 1.5f, z + 2f), Size = new Vector3(4f, 3f, 4f), Dir = -1, Lot = li, Tone = UcTone.Rust });
                }
        }

        // ---- the walled block's gate: arches at both mouths, a cable web above 14 m, the bridge skin on the mass, neon frames down the gate street
        static void Gate(Ctx c, List<UcHousePiece> list)
        {
            var w = c.U.Walled; if (w == null) return;
            float gx = w.GateX + w.GateW * 0.5f;
            foreach (int z in new[] { w.Z, w.Z + w.D })
                list.Add(new UcHousePiece { Shape = UcHouse.GateArch, Course = UcCourse.Gate, Pos = new Vector3(gx, 9f, z), Size = new Vector3(w.GateW, 18f, 2f), Dir = -1, Lot = -1, Tone = UcTone.Terracotta });   // a frame: its opening keeps the gate 16 m wide and 14 m clear
            float webY = (14f + w.MassY0) * 0.5f;
            list.Add(new UcHousePiece { Shape = UcHouse.CableWeb, Course = UcCourse.Gate, Pos = new Vector3(gx, webY, w.Z + w.D * 0.5f), Size = new Vector3(w.GateW, Mathf.Max(1f, w.MassY0 - 14f), w.D), Dir = -1, Lot = -1, Tone = UcTone.Steel });
            list.Add(new UcHousePiece { Shape = UcHouse.MassSkin, Course = UcCourse.Gate, Pos = new Vector3(gx, (w.MassY0 + w.MassY1) * 0.5f, w.MassZ + w.MassD * 0.5f), Size = new Vector3(w.GateW, w.MassY1 - w.MassY0, w.MassD), Dir = -1, Lot = -1, Tone = UcTone.Ochre });
            int wi = c.U.Lots.IndexOf(w.West), ei = c.U.Lots.IndexOf(w.East);
            for (int z = w.Z + 6; z + 6 <= w.Z + w.D; z += 12)
            {
                list.Add(Wall(UcHouse.NeonFrame, UcCourse.Gate, wi, w.West, 0, z, 7f, 2.4f, 5f, 1.2f, UcTone.Plaster));
                list.Add(Wall(UcHouse.NeonFrame, UcCourse.Gate, ei, w.East, 1, z + 6, 7f, 2.4f, 5f, 1.2f, UcTone.Plaster));
            }
        }

        // ---- the terrace mound: shack skins on the voxel shacks, the water tower, two neon frames on the top's front, the stall at its foot
        static void Terrace(Ctx c, List<UcHousePiece> list)
        {
            var t = c.U.Terrace; if (t == null) return;
            foreach (var s in t.Shacks)
                list.Add(new UcHousePiece { Shape = UcHouse.TerraceShack, Course = UcCourse.Terrace, Pos = new Vector3(s[0] + s[2] * 0.5f, t.TopY + s[4] * 0.5f, s[1] + s[3] * 0.5f), Size = new Vector3(s[2], s[4], s[3]), Dir = -1, Lot = -1, Tone = UcTone.Plaster });
            list.Add(new UcHousePiece { Shape = UcHouse.WaterTower, Course = UcCourse.Terrace, Pos = new Vector3(t.TowerX + 0.5f, t.TopY + 4f, t.TowerZ + 0.5f), Size = new Vector3(4f, 8f, 4f), Dir = -1, Lot = -1, Tone = UcTone.Terracotta });
            float fz = t.Front > 0 ? t.Z + t.D : t.Z; int fdir = t.Front > 0 ? 2 : 3; Vector3 n = HlDressing.Outward(fdir);
            for (int k = 0; k < 2; k++)
                list.Add(new UcHousePiece { Shape = UcHouse.NeonFrame, Course = UcCourse.Terrace, Pos = new Vector3(2f + k * (t.PlateauW - 4f) * 0.5f + 1.5f, t.TopY - 4f, fz) + n * 0.6f, Size = new Vector3(3f, 3f, 1.2f), Dir = fdir, Lot = -1, Tone = UcTone.Plaster });
            // at the mound's foot, in its yard (open ground off every street lane): the tarp stall, the cart and their goods
            float yx = t.X + t.W + 4f, yz = t.Front > 0 ? t.Z + t.D - 6f : t.Z + 6f;
            list.Add(new UcHousePiece { Shape = UcHouse.TarpStall, Course = UcCourse.Terrace, Pos = new Vector3(yx, 1.5f, yz), Size = new Vector3(4f, 3f, 3f), Dir = fdir, Lot = -1, Tone = UcTone.Teal });
            list.Add(new UcHousePiece { Shape = UcHouse.StreetCart, Course = UcCourse.Terrace, Pos = new Vector3(yx + 7f, 1.2f, yz), Size = new Vector3(3f, 2.4f, 2f), Dir = fdir, Lot = -1, Tone = UcTone.Ochre });
            list.Add(new UcHousePiece { Shape = UcHouse.StallGoods, Course = UcCourse.Terrace, Pos = new Vector3(yx - 1f, 0.6f, yz - 3f), Size = new Vector3(1.5f, 1.2f, 1.5f), Dir = -1, Lot = -1, Tone = UcTone.Steel });
            list.Add(new UcHousePiece { Shape = UcHouse.StallGoods, Course = UcCourse.Terrace, Pos = new Vector3(yx + 10f, 0.6f, yz - 3f), Size = new Vector3(1.5f, 1.2f, 1.5f), Dir = -1, Lot = -1, Tone = UcTone.Steel });
        }

        // ---- street dressing: garbage against walls on the kerb strips (outside the 16 m lane), kerb cover on the avenue kerb every 48 to 64 m,
        // and skywalks over yards between two tall neighbours (above 14 m, view only)
        static void Street(Ctx c, List<UcHousePiece> list)
        {
            var U = c.U;
            for (int li = 0; li < U.Lots.Count; li++)
            {
                var l = U.Lots[li];
                if (l.VaultFace) continue;
                for (int dir = 2; dir < 4; dir++)
                {
                    if ((l.StreetFaces & (1 << dir)) == 0 || (H(l.X, l.Z, dir, 9, c.Seed) % 3) != 0) continue;
                    float along = l.X + 2f + (H(l.X, l.Z, dir, 10, c.Seed) % (uint)Mathf.Max(1, l.W - 4));
                    list.Add(Wall(UcHouse.Garbage, UcCourse.Street, li, l, dir, along, 0.7f, 2.4f, 1.4f, 1.5f, UcTone.Steel));
                }
            }
            for (int z = 24 + (int)(H(U.AvA, 0, 0, 11, c.Seed) % 24u); z < c.Lv.Grid.D - 8; z += 48 + (int)(H(U.AvA, z, 0, 12, c.Seed) % 17u))
            {
                bool onStreet = false;
                foreach (int s in U.Streets) if (z >= s - 2 && z < s + RaidGen.St + 2) onStreet = true;
                if (onStreet) continue;
                list.Add(new UcHousePiece { Shape = UcHouse.KerbCover, Course = UcCourse.Street, Pos = new Vector3(U.Kerb + 2f, 0.6f, z + 0.5f), Size = new Vector3(1.2f, 1.2f, 4f), Dir = -1, Lot = -1, Tone = UcTone.Ochre });
            }
            foreach (var y in U.Yards)
            {
                var a = U.LotAt(y[0] - 1, y[1] + y[3] / 2); var b = U.LotAt(y[0] + y[2], y[1] + y[3] / 2);
                if (a == null || b == null || y[2] > 24) continue;
                int top = Mathf.Min(a.Roof, b.Roof) - 6;
                if (top < 20) continue;
                list.Add(new UcHousePiece { Shape = UcHouse.Skywalk, Course = UcCourse.Street, Pos = new Vector3(y[0] + y[2] * 0.5f, top, y[1] + y[3] * 0.5f), Size = new Vector3(y[2], 3f, 6f), Dir = -1, Lot = -1, Tone = UcTone.StateGrey });
            }
        }

        // ---- the pack_02 skyline behind the west map edge: view only, 40 m or more past the edge so the chase camera never meets it
        public const float BackdropFrom = 40f;
        static void Backdrop(Ctx c, List<UcHousePiece> list)
        {
            int D = c.Lv.Grid.D;
            for (int z = 10, k = 0; z < D; z += 34 + (int)(H(k, 0, 0, 13, c.Seed) % 20u), k++)
            {
                uint h = H(k, z, 0, 14, c.Seed);
                float w = 24f + h % 16u, ht = 70f + (h >> 8) % 60u, depth = 24f + (h >> 16) % 16u;
                float x = -BackdropFrom - depth * 0.5f - (h >> 20) % 40u;
                list.Add(new UcHousePiece { Shape = UcHouse.Backdrop, Course = UcCourse.Backdrop, Pos = new Vector3(x, ht * 0.5f, z), Size = new Vector3(depth, ht, w), Dir = -1, Lot = -1, Tone = UcTone.StateGrey });
            }
        }

        static int ChunkUnder(RaidLevel lv, District d, UcHousePiece p)
        {
            if (p.Course == UcCourse.Backdrop || p.Lot < 0 && p.Course != UcCourse.Gate) return 0;
            var g = lv.Grid;
            int x = Mathf.FloorToInt(p.Pos.x - (p.Dir >= 0 ? HlDressing.Outward(p.Dir).x * (p.Size.z * 0.5f + 0.5f) : 0f));
            int z = Mathf.FloorToInt(p.Pos.z - (p.Dir >= 0 ? HlDressing.Outward(p.Dir).z * (p.Size.z * 0.5f + 0.5f) : 0f));
            int y0 = Mathf.FloorToInt(p.Pos.y - p.Size.y * 0.5f) + 1;
            for (int y = Mathf.Min(g.H - 1, y0 + 1); y >= 0 && y >= y0 - 4; y--)
            {
                if (!g.InBounds(x, y, z)) continue;
                int id = d.ChunkOf[g.Index(x, y, z)];
                if (id != 0) return id;
            }
            return 0;
        }
    }
}
