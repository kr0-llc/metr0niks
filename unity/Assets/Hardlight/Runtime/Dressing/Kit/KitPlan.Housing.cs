using System;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // The housing recipes (kit plan slice 4b; design/city-planning.md section 13 Recipes and Housing; ASSET-086, set H): the tenements and
    // workshop blocks FoundryStructure built on H1 to H6 get their skins here, after every section 12 kind, so the halls' kit is unchanged.
    // A block is a 4 m base, 3 m floors (its Floors) and a top band that takes the rest, capped with `parapet`, its roof all deck.
    //  - Tenement: shopfronts and shutters on at least half the street bays (bay-workshop-front or bay-shutter), a canopy over a shopfront
    //    where its pavement allows; floors of bay-window with some boarded (bay-plated); one fire escape a face, from floor 2.
    //  - Workshop block: every base bay a shopfront or a shutter; a few window columns over blank bays.
    // Colours: the block's own mass (Rust, Ochre or AwnTeal, as FoundryStructure painted it), a tenement's trim Slate (the courses the
    // generator paints), a workshop's Rust (Ochre on a Rust block); shutters and canopy cloth AwnTeal (KitPlan.B.Wall); windows WinWarm on
    // the night schedule; shop neon (pink or cyan) only on a base's shopfront display.
    public static partial class KitPlan
    {
        public const int StreetReach = 10;      // a base bay is a street bay when a guarded cell (street, plaza, lane, rail, pad) lies within 10 m in front of it
        public const int ShopNeonPct = 35;      // a shopfront's display is shop neon (else WinWarm on the schedule)
        public const int BoardPct = 22;         // a tenement window bay boarded up (bay-plated), per bay and floor
        public const int ShopWinPct = 35;       // a workshop block's middle column is windows (else blank)
        public const int CanopyY = 2;           // the H canopy: its valance foot at 2 m, its top under the 4 m base's belt (ASSET-086)
        public const int EscapeMinFloors = 2;   // a fire escape needs two floors to join

        static readonly int Fr = KitCatalog.BayWorkshopFront, Sh = KitCatalog.BayShutter, Bl = KitCatalog.BayBlank;
        // base bays by the building's rhythm: a workshop block's every bay a shopfront or a shutter; a tenement's street bays 75 to 100 %
        // shopfronts and shutters; its other bays mostly blank, a shutter now and then (yards and alleys)
        static readonly int[][] ShopBase = { new[] { Fr, Sh }, new[] { Sh, Fr, Fr }, new[] { Fr, Sh, Sh } };
        static readonly int[][] TenStreet = { new[] { Fr, Sh }, new[] { Fr, Fr, Sh, Bl }, new[] { Sh, Fr, Fr, Bl } };
        static readonly int[][] TenBack = { new[] { Bl, Sh }, new[] { Bl, Bl, Sh }, new[] { Bl, Fr, Bl, Sh } };

        /// The pavement a housing block's deep dressing (canopy 2 m, fire escape 1.5 m) may hang over (section 13 Pieces: "a housing lot's own
        /// pavement"): its housing rect grown one lattice step, or for H6 (no rect of its own) its lot grown one lattice step. A piece needs its
        /// cells unguarded and empty too (K10).
        public static Rect2 OwnPavement(FoundryLevel f, Housing h)
        {
            var at = f.Profile.HousingAt; int l = Math.Max(1, f.Profile.Lattice);
            return at != null && h.H >= 1 && h.H <= at.Length ? at[h.H - 1].Grow(l) : h.Rect.Grow(l);
        }

        // The draw-call row (web: 120, three passes): a kit chunk with set F pieces already draws two submeshes and a housing block in it adds
        // two more, so its shopfronts keep the WinWarm display there and shop neon (a fifth) stands only in chunks of housing alone.
        static void NeonOffMixedChunks(KitPlanResult res)
        {
            var mixed = new System.Collections.Generic.HashSet<int>();
            foreach (var i in res.Instances) if (i.Set != KitSet.H) mixed.Add(ChunkKey(i));
            for (int k = 0; k < res.Instances.Count; k++)
            {
                var i = res.Instances[k];
                if (i.Piece != KitCatalog.BayWorkshopFront || (i.Variant != VNeonPink && i.Variant != VNeonCyan) || !mixed.Contains(ChunkKey(i))) continue;
                i.Variant = VPlain; res.Instances[k] = i;
            }
        }

        sealed partial class B
        {
            public void House(Housing hb, Rect2 own, int seed)
            {
                index = Res.Buildings.Count; cur = hb.Rect; Seed = seed;
                bool ten = hb.Kind == HousingKind.Tenement;
                byte trimInk = ten ? Ink.Slate : hb.Mass == Ink.Rust ? Ink.Ochre : Ink.Rust;
                rec = new Recipe { Kind = ten ? KitBuilding.Tenement : KitBuilding.Workshop, Set = KitSet.H, Mass = hb.Mass, Trim = trimInk, CapTrim = trimInk, Base = KitCatalog.HouseBase, Cap = KitCatalog.Parapet };
                R = new Rng(unchecked(seed * SeedFold + SeedAdd + index * BuildingFold));
                int t = R.Range(0, 3), rhythm = R.Range(0, 3), esc = R.Range(0, 4);
                var r = hb.Rect;
                int h = WallTop(G, r), bas = KitCatalog.HouseBase, fl = KitCatalog.HouseFloor, mid = Math.Max(0, hb.Floors);
                while (mid > 0 && h - bas - mid * fl < 2) mid--;   // the top band keeps 2 m or more (a parapet over a frieze)
                int top = h - bas - mid * fl;
                var info = new KitBuildingInfo { Rect = r, Kind = rec.Kind, Set = KitSet.H, Base = bas, BandPct = 60, Tone = t, Rhythm = rhythm, Pipe = esc, Mass = hb.Mass, House = hb.H, Own = own, Height = h, Mid = mid, Top = top };
                Distinct(ref info);
                tone = (byte)info.Tone;
                if (r.W <= 0 || r.D <= 0 || h < bas + 2) { Res.Buildings.Add(info); return; }
                int topY = bas + mid * fl;
                for (int f = 0; f < 4; f++)
                {
                    FaceOrigin(r, f, out int ox, out int oz, out int len);
                    Face(len, out int c0, out int bays, out int c1);
                    bool turns = f == North || f == South;
                    var at = new int[Math.Max(0, bays), mid + 2];
                    for (int i = 0; i < bays; i++) for (int lv = 0; lv < mid + 2; lv++) at[i, lv] = -1;
                    // corners: one pier from the street to the parapet, or a segment a storey where something stands against the corner
                    for (int side = 0; side < 2; side++)
                    {
                        int u = side == 0 ? 0 : len - c1, w = side == 0 ? c0 : c1;
                        if (w <= 0) continue;
                        byte wrap = (byte)(!turns ? 0 : side == 0 ? 1 : 2);
                        if (top > 1 && Clear(f, ox, oz, u, w, 0, h - 1) && Wall(KitCatalog.CornerPier, KitZone.Base, f, ox, oz, u, w, 0, h - 1, wrap)) continue;
                        Wall(KitCatalog.CornerPier, KitZone.Base, f, ox, oz, u, w, 0, bas, wrap, false, VSegment);
                        for (int m = 0; m < mid; m++) Wall(KitCatalog.CornerPier, KitZone.Middle, f, ox, oz, u, w, bas + m * fl, fl, wrap, false, VSegment);
                        if (top > 1) Wall(KitCatalog.CornerPier, KitZone.Top, f, ox, oz, u, w, topY, top - 1, wrap, false, VSegment);
                    }
                    var shop = new bool[Math.Max(0, bays)];
                    for (int i = 0; i < bays; i++)
                    {
                        int u = c0 + i * KitCatalog.Bay;
                        // the base: a shopfront (WinWarm display or shop neon), a shutter or a blank bay, by the rhythm and whether it faces a street
                        var row = !ten ? ShopBase[rhythm % ShopBase.Length] : StreetBay(f, ox, oz, u) ? TenStreet[rhythm % TenStreet.Length] : TenBack[rhythm % TenBack.Length];
                        int piece = row[i % row.Length]; byte variant = VPlain;
                        if (piece == KitCatalog.BayWorkshopFront)
                        {
                            int nr = LitRoll(seed, index, f, i, -5);
                            // the hue by the 64 m kit chunk, a chessboard (pink, cyan), so a chunk draws one neon material at most
                            if (nr < ShopNeonPct) variant = (ChunkKey(ox + AlongX[f] * u, oz + AlongZ[f] * u) % 1024 + ChunkKey(ox + AlongX[f] * u, oz + AlongZ[f] * u) / 1024) % 2 == 0 ? VNeonPink : VNeonCyan;
                        }
                        int roll = LitRoll(seed, index, f, i, -1);
                        bool win = KitCatalog.Pieces[piece].Window;
                        if (Wall(piece, KitZone.Base, f, ox, oz, u, KitCatalog.Bay, 0, bas, 0, win && roll < LitPct, variant, false, (byte)roll))
                        { at[i, 0] = Pv(piece, variant); shop[i] = piece == KitCatalog.BayWorkshopFront; }
                        // the floors: a tenement's window bays (some boarded); a workshop block's window columns over blank bays
                        bool col = ten || MidRoll(seed, index, f, i, -6) < ShopWinPct;
                        for (int m = 0; m < mid; m++)
                        {
                            int y = bas + m * fl, pv;
                            if (!col) pv = Pv(KitCatalog.BayBlank, VPlain);
                            else if (ten && MidRoll(seed, index, f, i, m) < BoardPct) pv = Pv(KitCatalog.BayPlated, (m & 1) == 0 ? VSheetA : VSheetB);
                            else pv = Pv(KitCatalog.BayWindow, VWindow);
                            int wr = LitRoll(seed, index, f, i, m);
                            if (Wall(pv / 8, KitZone.Middle, f, ox, oz, u, KitCatalog.Bay, y, fl, 0, IsWindow(pv) && wr < LitPct, (byte)(pv % 8), false, (byte)wr)) at[i, 1 + m] = pv;
                        }
                    }
                    // the top band: one blank bay a bay (the H brick keeps its course size), under the parapet
                    if (top > 1)
                        for (int i = 0; i < bays; i++)
                            if (Wall(KitCatalog.BayBlank, KitZone.Top, f, ox, oz, c0 + i * KitCatalog.Bay, KitCatalog.Bay, topY, top - 1, 0)) at[i, mid + 1] = Bb0;
                    // the top line: the parapet across corners and bays
                    int cap = rec.Cap;
                    if (c0 > 0) Wall(cap, KitZone.Top, f, ox, oz, 0, c0, h - 1, 1, (byte)(turns ? 1 : 0));
                    for (int i = 0; i < bays; i += 2) Wall(cap, KitZone.Top, f, ox, oz, c0 + i * KitCatalog.Bay, (i + 1 < bays ? 2 : 1) * KitCatalog.Bay, h - 1, 1, 0);
                    if (c1 > 0) Wall(cap, KitZone.Top, f, ox, oz, len - c1, c1, h - 1, 1, (byte)(turns ? 2 : 0));
                    if (!ten) continue;
                    // a canopy over each tenement shopfront its own pavement takes; one fire escape a face
                    for (int i = 0; i < bays; i++) if (shop[i]) HouseCanopy(f, ox, oz, c0 + i * KitCatalog.Bay, own);
                    Escape(f, ox, oz, c0, bays, mid, topY, at, own, (esc + f) % Math.Max(1, bays));
                }
                Decks(r, h);
                Res.Buildings.Add(info);
            }

            // Whether a base bay faces a street: a guarded cell within StreetReach metres in front of any of its four metres.
            bool StreetBay(int f, int ox, int oz, int u)
            {
                for (int du = 0; du < KitCatalog.Bay; du++)
                {
                    Cell(ox, oz, f, u + du, true, out int x, out int z);
                    for (int d = 0; d < StreetReach; d++) if (Res.Guarded(x + OutX[f] * d, z + OutZ[f] * d)) return true;
                }
                return false;
            }

            // The cells a deep piece reaches over, `deep` metres out along a bay, from y0 to y1: each on the block's own pavement, unguarded and
            // empty (K10; section 13 Pieces).
            bool Pavement(int f, int ox, int oz, int u, int w, int deep, int y0, int y1, Rect2 own)
            {
                for (int du = 0; du < w; du++)
                {
                    Cell(ox, oz, f, u + du, true, out int x1, out int z1);
                    for (int d = 0; d < deep; d++)
                    {
                        int x = x1 + OutX[f] * d, z = z1 + OutZ[f] * d;
                        if (!own.Contains(x, z) || Res.Guarded(x, z)) return false;
                        for (int dy = y0; dy < y1; dy++) if (G.Get(x, 1 + dy, z) != 0) return false;
                    }
                }
                return true;
            }

            bool Blinds(KitInstance probe, float relief)
            {
                if (Sights == null) return false;
                Box(probe, relief, out float x0, out float y0, out float z0, out float x1, out float y1, out float z1);
                foreach (var s in Sights) if (Crosses(s, x0, y0, z0, x1, y1, z1)) return true;
                return false;
            }

            // A canopy over a tenement shopfront (section 13: at the base top, 2 m out, only over the lot's own pavement), the H awning, thin:
            // one metre tall under the base's belt. Left out over a street or anything standing, or across a sight line (K10, K11).
            void HouseCanopy(int f, int ox, int oz, int u, Rect2 own)
            {
                int deep = (int)Math.Ceiling(KitCatalog.CanopyOut);
                if (!Pavement(f, ox, oz, u, KitCatalog.Bay, deep, 0, rec.Base, own)) return;
                var probe = new KitInstance { Piece = KitCatalog.Canopy, Face = f, U = u, W = KitCatalog.Bay, Y = CanopyY, Hgt = 1, X = ox + AlongX[f] * u, Z = oz + AlongZ[f] * u };
                if (Blinds(probe, KitCatalog.CanopyOut)) { Res.Dropped++; return; }
                Wall(KitCatalog.Canopy, KitZone.Base, f, ox, oz, u, KitCatalog.Bay, CanopyY, 1, 0, false, 0, true);
            }

            // One fire escape on a tenement face (section 13: one a face, from floor 2, 1.5 m out): a floor piece on every middle floor of one bay
            // column, from the first floor over the base to the top floor, placed whole or not at all, on the first column from `pick` whose
            // bays all stand and whose pavement is clear; a stack a sight line would cross is left out (K11).
            void Escape(int f, int ox, int oz, int c0, int bays, int mid, int topY, int[,] at, Rect2 own, int pick)
            {
                if (mid < EscapeMinFloors || bays < 1) return;
                int deep = (int)Math.Ceiling(KitCatalog.FireEscapeOut), bas = rec.Base, fl = KitCatalog.HouseFloor;
                for (int k = 0; k < bays; k++)
                {
                    int i = (pick + k) % bays, u = c0 + i * KitCatalog.Bay;
                    bool ok = true;
                    for (int m = 0; m < mid && ok; m++) if (at[i, 1 + m] < 0) ok = false;
                    if (!ok || !Pavement(f, ox, oz, u, KitCatalog.Bay, deep, bas, topY, own)) continue;
                    var probe = new KitInstance { Piece = KitCatalog.FireEscape, Face = f, U = u, W = KitCatalog.Bay, Y = bas, Hgt = mid * fl, X = ox + AlongX[f] * u, Z = oz + AlongZ[f] * u };
                    if (Blinds(probe, KitCatalog.FireEscapeOut)) { Res.Dropped++; continue; }
                    int n0 = Res.Instances.Count; bool all = true;
                    for (int m = 0; m < mid && all; m++) all = Wall(KitCatalog.FireEscape, KitZone.Middle, f, ox, oz, u, KitCatalog.Bay, bas + m * fl, fl, 0, false, 0, true);
                    if (all) return;
                    Res.Instances.RemoveRange(n0, Res.Instances.Count - n0);
                }
            }
        }
    }
}
