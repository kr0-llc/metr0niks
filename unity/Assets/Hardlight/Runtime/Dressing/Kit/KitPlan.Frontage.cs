using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // The H1 frontage (coordinator's decision 2026-11-21, pending kr0's override; review 4b, the K6 H1 note): where FoundryStructure left
    // H1's street front unbuilt (an ambush pocket's ring, a sight line, a keep-out holds most of it open), the kit lines the strips it may
    // with view-only set H facades on the west road side (H1's east face line): a shopfront base, one floor of windows and a parapet, 8 m,
    // with a plain back. View only: no voxel, no collider, no sim sight line; each strip is placed only clear of every K11 line (KitPlan.Sights)
    // and every mark's housing ring (HousingMarkM, a box), on cells that stand empty to its top, so nothing the sim reads moves.
    public static partial class KitPlan
    {
        public const int FrontageH = 1;           // the housing rect lined: H1, the west road's front
        public const int FrontageHgt = 8;         // base 4 m + one 3 m floor + a 1 m parapet
        /// The frontage is drawn on the web too (its pieces share the H1 chunk's set H and glow submeshes; TheKitHoldsTheDesktopAndWebCounts
        /// counts it); a build that must drop it sets this (KitInstance.DesktopOnly).
        public const bool FrontageWeb = true;
        /// Dev toggles (view only, default off): the mark-ring distance the frontage keeps (kr0 may loosen it; the K11 sight-line rule stays strict),
        /// the prototype mode that builds H1's front in full ignoring both the ring and the K11 lines, and its overlay of what the fronts cross.
        public static int FrontageRingM = 10;
        public static bool FrontageFull = false;
        public static bool FrontageOverlay = false;

        sealed partial class B
        {
            public void Frontage(FoundryLevel f, int seed)
            {
                var at = P.HousingAt;
                if (at == null || at.Length < FrontageH || f.Housing == null) return;
                var r = at[FrontageH - 1];
                index = Res.Buildings.Count; cur = r; Seed = seed;
                R = new Rng(unchecked(seed * SeedFold + SeedAdd + index * BuildingFold));
                int t = R.Range(0, 3), rhythm = R.Range(0, 3), mi = R.Range(0, 3);
                byte mass = mi == 0 ? Ink.Rust : mi == 1 ? Ink.Ochre : Ink.AwnTeal;
                rec = new Recipe { Kind = KitBuilding.Frontage, Set = KitSet.H, Mass = mass, Trim = Ink.Slate, CapTrim = Ink.Slate, Base = KitCatalog.HouseBase, Cap = KitCatalog.Parapet };
                tone = (byte)t;
                var info = new KitBuildingInfo { Rect = new Rect2(r.X1 - 1, r.Z0, r.X1, r.Z1), Kind = KitBuilding.Frontage, Set = KitSet.H, Base = KitCatalog.HouseBase, Tone = t, Rhythm = rhythm, Mass = mass, House = FrontageH, Own = r, Height = FrontageHgt, Mid = 1, Top = 1 };
                FaceOrigin(r, East, out int ox, out int oz, out int len);
                int bas = KitCatalog.HouseBase, fl = KitCatalog.HouseFloor, placed = 0;
                for (int i = 0, u = 0; u + KitCatalog.Bay <= len; u += KitCatalog.Bay, i++)
                {
                    // the strip: 4 m of the face (x r.X1 - 1 .. r.X1 + 1 deep enough for the relief either side), z from the face run
                    int za = oz + AlongZ[East] * (u + KitCatalog.Bay), zb = oz + AlongZ[East] * u;   // East runs -z: [za, zb)
                    var strip = new Rect2(r.X1 - 1, za, r.X1 + 1, zb);
                    if (!FrontageFree(f, strip)) continue;
                    var probe = new KitInstance { Piece = KitCatalog.BayBlank, Face = East, U = u, W = KitCatalog.Bay, Y = 0, Hgt = FrontageHgt, X = ox + AlongX[East] * u, Z = oz + AlongZ[East] * u };
                    if (!FrontageFull && (Blinds(probe, KitCatalog.MaxRelief) || BlindsBack(r.X1, za, zb))) { Res.Dropped++; continue; }
                    NoteCrossings(strip);
                    // the front: a shopfront or shutter base (the tenement street rhythm), a window floor, the parapet
                    var row = TenStreet[rhythm % TenStreet.Length];
                    int piece = row[i % row.Length]; byte variant = VPlain;
                    if (piece == KitCatalog.BayWorkshopFront && LitRoll(seed, index, East, i, -5) < ShopNeonPct) variant = LitRoll(seed, index, East, i, -7) % 2 == 0 ? VNeonPink : VNeonCyan;
                    int roll = LitRoll(seed, index, East, i, -1);
                    Free(piece, KitZone.Base, East, ox, oz, u, 0, bas, KitCatalog.Pieces[piece].Window && roll < LitPct, variant, (byte)roll);
                    int wr = LitRoll(seed, index, East, i, 0);
                    Free(KitCatalog.BayWindow, KitZone.Middle, East, ox, oz, u, bas, fl, wr < LitPct, VWindow, (byte)wr);   // never a lone boarded bay (plated courses come in 3s)
                    Free(KitCatalog.Parapet, KitZone.Top, East, ox, oz, u, bas + fl, FrontageHgt - bas - fl, false, VPlain, 0);
                    // the back, on the lot side: one plain bay the facade's height (West face, its origin at the strip's low z)
                    Free(KitCatalog.BayBlank, KitZone.Base, West, r.X1, za, 0, 0, FrontageHgt, false, VPlain, 0);
                    placed++;
                }
                info.Doors = placed; Res.FrontageStrips = placed; Res.FrontageRing = FrontageRingM;
                Res.Buildings.Add(info);
            }

            // A frontage strip stands only where no H1 block does, off every mark's housing ring and on cells empty to its top on both sides.
            bool FrontageFree(FoundryLevel f, Rect2 strip)
            {
                foreach (var h in f.Housing) if (h.Rect.Overlaps(strip.Grow(1))) return false;
                if (!FrontageFull) foreach (var m in Marks) if (strip.Grow(FrontageRingM).Contains(m.X, m.Z)) return false;
                for (int z = strip.Z0; z < strip.Z1; z++)
                    for (int x = strip.X0; x < strip.X1; x++)
                    {
                        if (Res.Guarded(x, z)) return false;
                        for (int y = 0; y < FrontageHgt; y++) if (G.Get(x, 1 + y, z) != 0) return false;
                    }
                return true;
            }

            // What a placed strip crosses: every K11 ray through its box and every mark whose frontage ring (FrontageRingM) it enters (the overlay and the cost count).
            void NoteCrossings(Rect2 strip)
            {
                var probe = new KitInstance { Piece = KitCatalog.BayBlank, Face = East, W = strip.Z1 - strip.Z0, Y = 0, Hgt = FrontageHgt, X = strip.X0 + 1, Z = strip.Z1 };
                Box(probe, KitCatalog.MaxRelief, out float x0, out float y0, out float z0, out float x1, out float y1, out float z1);
                if (Sights != null) foreach (var sg in Sights) if (Crosses(sg, x0, y0, z0, x1, y1, z1)) Res.FrontageSights.Add(sg);
                foreach (var m in Marks) if (strip.Grow(FrontageRingM).Contains(m.X, m.Z) && !Res.FrontageMarks.Contains(m)) Res.FrontageMarks.Add(m);
            }

            bool BlindsBack(int x, int za, int zb)
            {
                var back = new KitInstance { Piece = KitCatalog.BayBlank, Face = West, U = 0, W = zb - za, Y = 0, Hgt = FrontageHgt, X = x, Z = za };
                return Blinds(back, KitCatalog.MaxRelief);
            }

            // One view-only piece: no voxel behind it (Cells empty, KitInstance.Free), never flat (its front cells are unguarded).
            void Free(int piece, KitZone zone, int f, int ox, int oz, int u, int y, int hgt, bool lit, byte variant, byte roll)
            {
                byte trim = piece == rec.Cap ? rec.CapTrim : rec.Trim;
                if (piece == KitCatalog.BayShutter) trim = Ink.AwnTeal;
                bool win = KitCatalog.Pieces[piece].Window;
                Res.Instances.Add(new KitInstance
                {
                    Piece = piece, Set = KitSet.H, Kind = rec.Kind, Zone = zone, Building = index, Face = f, U = u, W = KitCatalog.Bay, Y = y, Hgt = hgt,
                    X = ox + AlongX[f] * u, Z = oz + AlongZ[f] * u, Mass = rec.Mass, Trim = trim, Tone = tone, Variant = variant,
                    Lit = lit && win, Roll = win ? roll : (byte)0, Cells = Array.Empty<int>(), Free = true, DesktopOnly = !FrontageWeb,
                });
            }
        }
    }
}
