using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    public enum SiteKind : byte { Factory, Power, Data, Base }
    public enum Use : byte { Ordinary, Ministry, Post, Hq, Mega, Hospital, Slum, Market }

    // A big walled site (factory, power plant, data campus, security base): a yard of street with buildings as boxes.
    public sealed class Site
    {
        public SiteKind Kind; public int X0, Z0, X1, Z1;
        public int Towers, TowerTop, Chimneys, Halls, Cradles, Bays, HeavyDoor, SpireLights;
        public int TowerR;     // 0: the power plant sizes its cooling towers from the site; set, they have exactly this radius (Showcase Street keeps them in the west half)
        public int SpireTop;   // 0: the base draws a random spire height; set, it draws exactly this (Showcase Street)
        public int GateX, GateZ;   // the hangar gate (base) on the apron street
    }

    // Building types (design/city-planning.md section 4). Sites are placed before the arterials (own Rng); blocks ask
    // their own Rng whether they are a campus; slum blocks split into small lots with alleys; then every lot gets a
    // use from its zone, minimum counts are topped up, and the drawing adds each type's silhouette cues.
    public static class MetroBuildings
    {
        public const int SiteId = 930001, TypeId = 700000, BlockId = 600000, SpireId = 930002, SquareId = 1000000, OpenId = 1100000;   // blocks of ids, each indexed inside its block
        public const int AlleyEvery = 32, Square = 32, MarketReach = 48;   // a market lot is within MarketReach of a ramp or stair landing

        // Per 2.4 km2 (the Legacy area), rounded up.
        public static int Units(MetroPlan p) => (int)(((long)p.SizeX * p.SizeZ + 2359295) / 2359296);

        // ---- sites ----

        public static void Sites(MetroPlan p)
        {
            var st = p.Settings; if (st.Types == 0) return;
            var rng = new Rng(unchecked(p.Seed * 1000003 + SiteId));
            int u = Units(p);
            int power = st.TPower > 0 ? System.Math.Max(1, (int)(((long)p.SizeX * p.SizeZ + 5999999) / 6000000)) : 0;
            int bases = st.TPolice > 0 && st.Bases > 0 ? System.Math.Max(1, (u * st.Bases + 99) / 100) : 0;
            var order = new List<SiteKind>();
            for (int i = 0; i < power; i++) order.Add(SiteKind.Power);
            for (int i = 0; i < (st.TFactory > 0 ? u : 0); i++) order.Add(SiteKind.Factory);
            for (int i = 0; i < (st.TData > 0 ? u : 0); i++) order.Add(SiteKind.Data);
            for (int i = 0; i < bases; i++) order.Add(SiteKind.Base);
            foreach (var k in order) Place(p, k, ref rng);
        }

        // Minimum and maximum footprints (w along x, d along z) at Campus scale 100.
        public static (int w0, int w1, int d0, int d1) Footprint(SiteKind k) => k switch
        {
            SiteKind.Factory => (192, 384, 256, 512),
            SiteKind.Power => (384, 512, 384, 512),
            SiteKind.Data => (192, 256, 192, 384),
            _ => (192, 256, 192, 320),
        };

        static int Scale(MetroPlan p, int m) => System.Math.Max(96, m * p.Settings.CampusScale / 100 / 8 * 8);

        static void Place(MetroPlan p, SiteKind k, ref Rng rng)
        {
            int nBase = 0; foreach (var o in p.Sites) if (o.Kind == SiteKind.Base) nBase++;
            if (Try(p, k, ref rng, nBase) || k != SiteKind.Base || nBase >= 2) return;
            Try(p, k, ref rng, 2);   // the first two bases have a placement rule of their own; if it cannot be met a base still goes on the core's edge
        }

        static bool Try(MetroPlan p, SiteKind k, ref Rng rng, int nBase)
        {
            var (w0, w1, d0, d1) = Footprint(k);
            for (int t = 0; t < 240; t++)
            {
                // the first 40 tries draw a size between the minimum and maximum footprint; then the minimum, never less.
                // The kind's hard rule (factory away from the core, base on the core's edge) holds on every try; the soft
                // zone preference (beside a highway, at the edge) holds for the first 80.
                int w = Scale(p, w0 + 8 * rng.Range(0, (w1 - w0) / 8 + 1));
                int d = Scale(p, d0 + 8 * rng.Range(0, (d1 - d0) / 8 + 1));
                if (t >= 40) { w = Scale(p, w0); d = Scale(p, d0); }
                if (w + 96 > p.SizeX || d + 96 > p.SizeZ) continue;
                int x = 48 + 8 * rng.Range(0, (p.SizeX - 96 - w) / 8 + 1), z = 48 + 8 * rng.Range(0, (p.SizeZ - 96 - d) / 8 + 1);
                int m = t < 120 ? 32 : 16;
                if (!Free(p, x - m, z - m, x + w + m, z + d + m)) continue;
                if (!HardRule(p, k, nBase, x, z, x + w, z + d)) continue;
                if (t < 80 && !Fits(p, k, x, z, x + w, z + d)) continue;
                var s = new Site { Kind = k, X0 = x, Z0 = z, X1 = x + w, Z1 = z + d };
                for (int cz = (z - 16) / 8; cz < (z + d + 16) / 8; cz++)
                    for (int cx = (x - 16) / 8; cx < (x + w + 16) / 8; cx++)
                    {
                        int i = cz * p.NX + cx;
                        bool inside = cx * 8 >= x && cx * 8 < x + w && cz * 8 >= z && cz * 8 < z + d;
                        p.Reserve[i] = inside ? MetroPlan.RSite : MetroPlan.RTail;
                        p.Kind[i] = (byte)CellKind.Street;   // the yard and its apron are street: units deploy straight out
                    }
                p.Sites.Add(s);
                return true;
            }
            return false;
        }

        static bool Free(MetroPlan p, int x0, int z0, int x1, int z1)
        {
            if (x0 < 0 || z0 < 0 || x1 > p.SizeX || z1 > p.SizeZ) return false;
            for (int cz = z0 / 8; cz < z1 / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                    if (p.Reserve[cz * p.NX + cx] != 0) return false;
            foreach (var ic in p.Interchanges) if (x0 - 32 < ic.X1 && ic.X0 < x1 + 32 && z0 - 32 < ic.Z1 && ic.Z0 < z1 + 32) return false;
            return true;
        }

        // Zone rules: factories beside a highway away from the core, power plants at the edge, data campuses beside a
        // highway near the spires, security bases on the core's edge.
        static bool Fits(MetroPlan p, SiteKind k, int x0, int z0, int x1, int z1)
        {
            int d = MetroZones.Dist(p, (x0 + x1) / 2, (z0 + z1) / 2), core = p.Settings.CoreR;
            switch (k)
            {
                case SiteKind.Factory: return d > 500 && NearHighway(p, x0, z0, x1, z1, 224);
                case SiteKind.Power: return d > 600 && (x0 < 160 || z0 < 160 || x1 > p.SizeX - 160 || z1 > p.SizeZ - 160);
                case SiteKind.Data: return d >= 300 && d <= 1000 && NearHighway(p, x0, z0, x1, z1, 256);
                default: return d >= core - 64 && d <= core + 448;
            }
        }

        // True when any 128 m tile in the inclusive range is a core tile.
        static bool AnyCore(MetroPlan p, int tx0, int tz0, int tx1, int tz1)
        {
            int tx = MetroZones.TilesX(p), tz = MetroZones.TilesZ(p);
            for (int j = System.Math.Max(0, tz0); j <= System.Math.Min(tz - 1, tz1); j++)
                for (int i = System.Math.Max(0, tx0); i <= System.Math.Min(tx - 1, tx1); i++)
                    if (MetroZones.IsCoreTile(p, i, j)) return true;
            return false;
        }

        // The rule a site always keeps (design/city-planning.md section 4): a factory is more than 500 m from the plaza
        // and never on or beside a core tile; the first base touches the core, the second sits one tile off it (so a
        // slum patch can fill the gap and face it), the rest sit on the core's edge. Other kinds have no hard rule.
        static bool HardRule(MetroPlan p, SiteKind k, int nBase, int x0, int z0, int x1, int z1)
        {
            int T = MetroZones.Tile, i0 = x0 / T, j0 = z0 / T, i1 = (x1 - 1) / T, j1 = (z1 - 1) / T;
            switch (k)
            {
                case SiteKind.Factory:
                    return MetroZones.Dist(p, (x0 + x1) / 2, (z0 + z1) / 2) > 500 && !AnyCore(p, i0 - 1, j0 - 1, i1 + 1, j1 + 1) && (!p.Scaled || MetroDistricts.OutsideRing(p, x0, z0, x1, z1));
                case SiteKind.Base:
                    if (AnyCore(p, i0, j0, i1, j1)) return false;
                    if (nBase == 0) return AnyCore(p, i0 - 1, j0 - 1, i1 + 1, j1 + 1);
                    if (nBase == 1) return !AnyCore(p, i0 - 1, j0 - 1, i1 + 1, j1 + 1) && AnyCore(p, i0 - 2, j0 - 2, i1 + 2, j1 + 2);
                    return true;
                case SiteKind.Power: case SiteKind.Data:
                    return !p.Scaled || MetroDistricts.OutsideRing(p, x0, z0, x1, z1);   // the inner ring is for the slums, the core and the bases
                default: return true;
            }
        }

        static bool NearHighway(MetroPlan p, int x0, int z0, int x1, int z1, int m)
        {
            foreach (var l in p.Net.Lines)
                if (l.Kind == NetKind.Highway)
                    foreach (var r in l.Runs) if (r.Overlaps(x0 - m, z0 - m, x1 + m, z1 + m)) return true;
            return p.Net.Lines.Count == 0;   // no highways: nothing to be near
        }

        // ---- blocks: campus or slum (called by FillBlock when types are on) ----

        public static bool Block(MetroPlan p, int index, int x0, int z0, int x1, int z1, bool allFree)
        {
            var zone = p.ZoneAt((x0 + x1) / 2, (z0 + z1) / 2);
            var br = new Rng(unchecked(p.Seed * 1000003 + BlockId + index));
            if (zone == Zone.Slum || zone == Zone.Undercity) { SlumBlock(p, ref br, zone, x0, z0, x1, z1); return true; }
            int w = x1 - x0, d = z1 - z0, sb = p.Settings.Setback, big = p.Scaled ? p.Settings.BlockMax + 8 : 160;
            bool usable = allFree;   // a hospital block may touch a ring or a rail corridor, but every cell must be free
            if (!usable && p.Scaled && w >= 112 && d >= 112 && w <= big && d <= big)
            {
                usable = true;
                for (int cz = z0 / 8; cz < z1 / 8 && usable; cz++)
                    for (int cx = x0 / 8; cx < x1 / 8; cx++) if (!p.Free(cz * p.NX + cx)) { usable = false; break; }
            }
            if (!usable || w < 48 || d < 48 || w > big || d > big) return false;
            int chance = zone switch { Zone.Core => 40, Zone.Xenu => 50, Zone.Stacks => 45, Zone.Infra => 20, Zone.Foundry => 20, _ => 0 };
            bool roll = br.Range(0, 100) < chance;
            // hospitals need a 96 m footprint on a quiet block: the first blocks that can hold one (not core, undercity or beside a slum) are campuses
            bool hospital = p.Scaled && p.Settings.THospital > 0 && p.HospitalBlocks < 2 * HospitalWant(p) && zone != Zone.Core && zone != Zone.Undercity && zone != Zone.Slum && zone != Zone.Medical
                && w - 2 * sb >= HospitalMin && d - 2 * sb >= HospitalMin && !BesideSlumRect(p, x0, z0, x1, z1);
            // the Ministry's block: the first core block that can hold a 56 m footprint is always a campus
            bool guarantee = p.Scaled && !p.CoreCampus && zone == Zone.Core && MetroZones.Dist(p, (x0 + x1) / 2, (z0 + z1) / 2) < p.Settings.CoreR && w - 2 * sb >= 72 && d - 2 * sb >= 72;
            if (!allFree) roll = false;   // only the hospital block may take cells beside a ring or corridor
            if (!roll && !guarantee && !hospital) return false;
            if (!allFree && !hospital) return false;
            if (guarantee) p.CoreCampus = true;
            else if (hospital) p.HospitalBlocks++;
            if (p.Scaled && (w - 2 * sb < 24 || d - 2 * sb < 24)) return false;
            var lot = p.NewLot(LotKind.Filler, x0 + sb, z0 + sb, x1 - sb, z1 - sb, 24);   // the campus building sits sb inside the block
            lot.Campus = true;
            for (int cz = z0 / 8; cz < z1 / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    int i = cz * p.NX + cx;
                    if (!p.Free(i)) continue;
                    if (cx * 8 + 4 >= lot.X0 && cx * 8 + 4 < lot.X1 && cz * 8 + 4 >= lot.Z0 && cz * 8 + 4 < lot.Z1) p.Claim(i, lot);
                    else if (p.Scaled) p.Kind[i] = (byte)CellKind.Open;
                }
            return true;
        }

        // 8 m alleys every 32 m both ways; 8 to 24 m lots between them; one 32 x 32 m market square per slum tile.
        static void SlumBlock(MetroPlan p, ref Rng br, Zone zone, int x0, int z0, int x1, int z1)
        {
            // a market square on a block corner (so it opens onto two streets) inside each slum tile without one
            if (x1 - x0 >= Square + 8 && z1 - z0 >= Square + 8)
                foreach (var (sx, sz) in new[] { (x0, z0), (x1 - Square, z0), (x0, z1 - Square), (x1 - Square, z1 - Square) })
                {
                    int tile = ((sz + Square / 2) / MetroZones.Tile) * MetroZones.TilesX(p) + (sx + Square / 2) / MetroZones.Tile;
                    if (p.ZoneAt(sx + Square / 2, sz + Square / 2) != Zone.Slum || p.SquaredTiles.Contains(tile)) continue;
                    bool free = true;
                    for (int cz = sz / 8; cz < (sz + Square) / 8 && free; cz++)
                        for (int cx = sx / 8; cx < (sx + Square) / 8; cx++) if (!p.Free(cz * p.NX + cx)) { free = false; break; }
                    if (!free) continue;
                    for (int cz = sz / 8; cz < (sz + Square) / 8; cz++)
                        for (int cx = sx / 8; cx < (sx + Square) / 8; cx++) p.Kind[cz * p.NX + cx] = (byte)CellKind.Street;
                    p.Squares.Add(new Area(sx, sz, sx + Square, sz + Square));
                    p.SquaredTiles.Add(tile);
                }
            // with Mech scale, a 24 m street (LocalW) runs through the middle of every big slum block, along its long side,
            // so every slum tile keeps one lane a mech can walk end to end; the alleys stay 8 m, crew only
            if (p.Settings.Mech != 0 && System.Math.Max(x1 - x0, z1 - z0) >= 96 && System.Math.Min(x1 - x0, z1 - z0) >= 64)
            {
                int sw = p.LocalW; bool alongX = x1 - x0 >= z1 - z0;
                int a0 = alongX ? z0 + (z1 - z0 - sw) / 16 * 8 : x0 + (x1 - x0 - sw) / 16 * 8;
                for (int cz = z0 / 8; cz < z1 / 8; cz++)
                    for (int cx = x0 / 8; cx < x1 / 8; cx++)
                    {
                        int across = alongX ? cz * 8 : cx * 8;
                        if (across >= a0 && across < a0 + sw && p.Free(cz * p.NX + cx)) p.Kind[cz * p.NX + cx] = (byte)CellKind.Street;
                    }
            }
            for (int cz = z0 / 8; cz < z1 / 8; cz++)
                for (int cx = x0 / 8; cx < x1 / 8; cx++)
                {
                    int lx = cx * 8 - x0, lz = cz * 8 - z0, i = cz * p.NX + cx;
                    bool alley = (lx % AlleyEvery == 24 && cx * 8 + 8 < x1) || (lz % AlleyEvery == 24 && cz * 8 + 8 < z1);
                    if (alley && p.Settings.Alleys != 0 && p.Free(i)) { p.Kind[i] = (byte)CellKind.Street; p.Alleys.Add(i); }
                }
            for (int bz = z0; bz < z1; bz += AlleyEvery)
                for (int bx = x0; bx < x1; bx += AlleyEvery)
                {
                    int ex = System.Math.Min(x1, bx + 24), ez = System.Math.Min(z1, bz + 24);
                    for (int s = bx; s < ex;)
                    {
                        int w = System.Math.Min(ex - s, 8 * (1 + br.Range(0, 3)));
                        var lot = p.NewLot(LotKind.Filler, s, bz, s + w, ez, 16);
                        lot.Use = zone == Zone.Slum ? Use.Slum : Use.Slum;
                        bool any = false;
                        for (int cz = bz / 8; cz < ez / 8; cz++)
                            for (int cx = s / 8; cx < (s + w) / 8; cx++) { int i = cz * p.NX + cx; if (p.Free(i)) { p.Claim(i, lot); any = true; } }
                        if (!any) lot.Use = Use.Ordinary;   // swallowed by a square: an empty record
                        s += w;
                    }
                }
        }

        // ---- types ----

        static readonly byte[] SlumFacades = { Ink.Rust, Ink.AwnRed, Ink.AwnTeal, Ink.Rust, Ink.Ochre };

        public static void Types(MetroPlan p)
        {
            var st = p.Settings; if (st.Types == 0) return;
            int u = Units(p);
            var landings = new List<(int x, int z)>();
            foreach (var n in p.Net.Nodes) if (n.Kind == NodeKind.Landing) landings.Add((n.X, n.Z));
            foreach (var lot in p.Lots)
            {
                if (lot == null || lot.Kind == LotKind.Dome || lot.Kind == LotKind.District) continue;
                lot.Zone = p.ZoneAt((lot.X0 + lot.X1) / 2, (lot.Z0 + lot.Z1) / 2);
                if (lot.Use == Use.Slum && lot.Zone == Zone.Undercity && st.TMarket > 0 && NearAny(landings, lot, 32)) lot.Use = Use.Market;
                if (lot.Campus)
                    lot.Use = lot.Zone == Zone.Xenu && st.THq > 0 && (!p.Scaled || MinDim(lot, 48)) ? Use.Hq : (lot.Zone == Zone.Stacks || lot.Zone == Zone.Infra) && st.TMega > 0 ? Use.Mega : Use.Ordinary;
            }
            // exactly one Ministry tower, inside the core radius: the biggest campus or lot there
            if (st.TMinistry > 0)
            {
                var m = Best(p, l => MetroZones.Dist(p, (l.X0 + l.X1) / 2, (l.Z0 + l.Z1) / 2) < st.CoreR && l.Kind != LotKind.Wall && l.Use == Use.Ordinary && MinDim(l, 56) && Owns(p, l), l => Size(l) + (l.Campus ? 100000 : 0));
                if (m != null) m.Use = Use.Ministry;
            }
            // hospitals: one per 768 m of the longer side, on an arterial near a ramp, never in a slum or the Undercity
            if (st.THospital > 0)
            {
                int want = HospitalWant(p);
                for (int h = 0; h < want; h++)
                {
                    var c = Best(p, l => (l.Use == Use.Ordinary || l.Use == Use.Mega || l.Use == Use.Hq) && l.Kind == LotKind.Filler && !OverSlum(p, l)
                        && l.Zone != Zone.Undercity && l.Zone != Zone.Core && !BesideSlum(p, l) && MinDim(l, HospitalMin) && Owns(p, l),
                        l => (l.Campus ? 100000 : 0) - Nearest(landings, l) * 10 + Size(l) / 100);
                    if (c == null) break;
                    c.Use = Use.Hospital; c.Zone = Zone.Medical;
                    SetTile(p, c, Zone.Medical);
                }
            }
            FillSquares(p);
            TopUp(p, Use.Hq, st.THq, 2 * u, l => l.Zone == Zone.Xenu && MinDim(l, 48), l => Size(l));
            TopUp(p, Use.Hq, st.THq, 2 * u, l => l.Zone != Zone.Core && l.Zone != Zone.Slum && l.Zone != Zone.Undercity && MinDim(l, 48), l => Size(l));
            TopUp(p, Use.Mega, st.TMega, 3 * u, l => l.Zone == Zone.Stacks && Size(l) >= 48 * 48, l => Size(l));
            TopUp(p, Use.Mega, st.TMega, 3 * u, l => l.Zone != Zone.Core && l.Zone != Zone.Slum && Size(l) >= 40 * 40, l => Size(l));
            TopUp(p, Use.Post, st.TPolice, 2 * u, l => (l.Zone == Zone.Stacks || l.Zone == Zone.Undercity) && Size(l) >= 24 * 32, l => -System.Math.Abs(Size(l) - 32 * 48));
            TopUp(p, Use.Post, st.TPolice, 2 * u, l => l.Zone != Zone.Core && Size(l) >= 16 * 24, l => -System.Math.Abs(Size(l) - 32 * 48));
            TopUp(p, Use.Market, st.TMarket, 3 * u, l => l.Use == Use.Slum && NearAny(landings, l, 32), l => -Nearest(landings, l));
            // not enough slum lots at a stair foot or ramp: an ordinary small lot beside one becomes a market hall
            TopUp(p, Use.Market, st.TMarket, 3 * u, l => l.Use == Use.Ordinary && l.Kind == LotKind.Filler && !l.Campus && l.Zone != Zone.Core && l.Zone != Zone.Xenu && l.Zone != Zone.Medical && NearAny(landings, l, MarketReach) && Size(l) <= 64 * 64, l => -Nearest(landings, l));
            foreach (var lot in p.Lots) if (lot != null && lot.Kind != LotKind.Dome && lot.Kind != LotKind.District) Shape(p, lot);
        }

        static bool OverSlum(MetroPlan p, Lot l)
        {
            for (int z = l.Z0 / MetroZones.Tile * MetroZones.Tile; z < l.Z1; z += MetroZones.Tile)
                for (int x = l.X0 / MetroZones.Tile * MetroZones.Tile; x < l.X1; x += MetroZones.Tile)
                    if (p.ZoneAt(x, z) == Zone.Slum) return true;
            return false;
        }

        // Slum tiles that got no square from their blocks: carve 32 x 32 m out of slum lots where it touches a street.
        static void FillSquares(MetroPlan p)
        {
            int tx = MetroZones.TilesX(p);
            for (int k = 0; k < p.Zones.Length; k++)
            {
                if (p.Zones[k] != (byte)Zone.Slum || p.SquaredTiles.Contains(k)) continue;
                int x0 = (k % tx) * MetroZones.Tile, z0 = (k / tx) * MetroZones.Tile;
                for (int sz = z0; sz + Square <= z0 + MetroZones.Tile && !p.SquaredTiles.Contains(k); sz += 8)
                    for (int sx = x0; sx + Square <= x0 + MetroZones.Tile; sx += 8)
                    {
                        if (sx + Square > p.SizeX || sz + Square > p.SizeZ) continue;
                        bool ok = true, opens = false; int slumCells = 0;
                        for (int cz = sz / 8; cz < (sz + Square) / 8 && ok; cz++)
                            for (int cx = sx / 8; cx < (sx + Square) / 8; cx++)
                            {
                                int i = cz * p.NX + cx; var kind = (CellKind)p.Kind[i];
                                var lo = kind == CellKind.Lot && p.LotId[i] != 0 ? p.Lots[p.LotId[i]] : null;
                                bool slumLot = (lo != null && (lo.Use == Use.Slum || (lo.Use == Use.Ordinary && lo.Kind == LotKind.Filler && !lo.Campus)))
                                    || (kind == CellKind.Lot && p.LotId[i] == 0 && p.Reserve[i] == 0);   // an unclaimed cell goes with them
                                if (slumLot) slumCells++;
                                else if (kind != CellKind.Street || p.Reserve[i] == MetroPlan.RSite) { ok = false; break; }
                                else opens = true;
                            }
                        if (!ok || slumCells < 8) continue;
                        for (int a = 0; a < Square && !opens; a += 8)
                            foreach (var (x, z) in new[] { (sx - 4, sz + a), (sx + Square + 4, sz + a), (sx + a, sz - 4), (sx + a, sz + Square + 4) })
                                if (p.InCity(x, z) && p.Kind[p.CellIndex(x, z)] == (byte)CellKind.Street && !p.Alleys.Contains(p.CellIndex(x, z))) opens = true;
                        if (!opens) continue;
                        for (int cz = sz / 8; cz < (sz + Square) / 8; cz++)
                            for (int cx = sx / 8; cx < (sx + Square) / 8; cx++)
                            {
                                int i = cz * p.NX + cx;
                                p.Kind[i] = (byte)CellKind.Street; p.LotId[i] = 0; p.Roof[i] = 0;
                            }
                        p.Squares.Add(new Area(sx, sz, sx + Square, sz + Square));
                        p.SquaredTiles.Add(k);
                        break;
                    }
            }
        }

        public const int HospitalMin = 96;
        public static int HospitalWant(MetroPlan p) => System.Math.Max(Units(p), System.Math.Max(p.SizeX, p.SizeZ) / 768);

        static bool BesideSlumRect(MetroPlan p, int x0, int z0, int x1, int z1)
        {
            for (int z = z0 / MetroZones.Tile * MetroZones.Tile - MetroZones.Tile; z < z1 + MetroZones.Tile; z += MetroZones.Tile)
                for (int x = x0 / MetroZones.Tile * MetroZones.Tile - MetroZones.Tile; x < x1 + MetroZones.Tile; x += MetroZones.Tile)
                    if (p.ZoneAt(x, z) == Zone.Slum) return true;
            return false;
        }

        // Every cell of the lot's rect belongs to it (no site, street or other lot cut into it).
        static bool Owns(MetroPlan p, Lot l)
        {
            for (int z = l.Z0; z < l.Z1; z += 8)
                for (int x = l.X0; x < l.X1; x += 8)
                    if (!p.InCity(x, z) || p.LotId[p.CellIndex(x, z)] != l.Id) return false;
            return true;
        }
        static bool MinDim(Lot l, int m) => System.Math.Min(l.X1 - l.X0, l.Z1 - l.Z0) >= m;

        // A slum tile within one 128 m tile of the lot (a hospital never stands next to one).
        static bool BesideSlum(MetroPlan p, Lot l)
        {
            for (int z = l.Z0 / MetroZones.Tile * MetroZones.Tile - MetroZones.Tile; z < l.Z1 + MetroZones.Tile; z += MetroZones.Tile)
                for (int x = l.X0 / MetroZones.Tile * MetroZones.Tile - MetroZones.Tile; x < l.X1 + MetroZones.Tile; x += MetroZones.Tile)
                    if (p.ZoneAt(x, z) == Zone.Slum) return true;
            return false;
        }

        static int Size(Lot l) => (l.X1 - l.X0) * (l.Z1 - l.Z0);

        static Lot Best(MetroPlan p, System.Predicate<Lot> ok, System.Func<Lot, int> score)
        {
            Lot best = null; int top = int.MinValue;
            foreach (var l in p.Lots)
                if (l != null && l.Kind != LotKind.Dome && l.Kind != LotKind.District && ok(l)) { int s = score(l); if (s > top) { top = s; best = l; } }
            return best;
        }

        // Converts the best-scoring ordinary lots that pass `ok` until there are `min` of the use (weight 0: none).
        static void TopUp(MetroPlan p, Use use, int weight, int min, System.Predicate<Lot> ok, System.Func<Lot, int> score)
        {
            if (weight == 0) return;
            int have = 0;
            foreach (var l in p.Lots) if (l != null && l.Use == use) have++;
            while (have < min)
            {
                var b = Best(p, l => (l.Use == Use.Ordinary || (use == Use.Market && l.Use == Use.Slum)) && l.Kind != LotKind.Wall && ok(l), score);
                if (b == null) return;
                b.Use = use; have++;
            }
        }

        static bool NearAny(List<(int x, int z)> pts, Lot l, int m)
        {
            foreach (var (x, z) in pts) if (x >= l.X0 - m && x < l.X1 + m && z >= l.Z0 - m && z < l.Z1 + m) return true;
            return false;
        }

        static int Nearest(List<(int x, int z)> pts, Lot l)
        {
            int best = 100000, cx = (l.X0 + l.X1) / 2, cz = (l.Z0 + l.Z1) / 2;
            foreach (var (x, z) in pts) best = System.Math.Min(best, System.Math.Max(System.Math.Abs(x - cx), System.Math.Abs(z - cz)));
            return best;
        }

        static void SetTile(MetroPlan p, Lot l, Zone z)
        {
            int tx = MetroZones.TilesX(p);
            p.Zones[((l.Z0 + l.Z1) / 2 / MetroZones.Tile) * tx + (l.X0 + l.X1) / 2 / MetroZones.Tile] = (byte)z;
        }

        // Height, per-cell silhouette and palette of a lot from its use and zone, from Rng(seed * 1000003 + 700000 + id).
        static void Shape(MetroPlan p, Lot lot)
        {
            var st = p.Settings;
            var r = new Rng(unchecked(p.Seed * 1000003 + TypeId + lot.Id));
            int H(int lo, int hi) => lo + 8 * r.Range(0, System.Math.Max(0, (hi - lo) / 8) + 1);
            int d = MetroZones.Dist(p, (lot.X0 + lot.X1) / 2, (lot.Z0 + lot.Z1) / 2);
            int far = System.Math.Max(p.SizeX, p.SizeZ) / 2;
            int cap = Grad(st, d, far);
            switch (lot.Use)
            {
                case Use.Ministry: lot.Roof = H(240, 416); Paint(lot, Ink.Slate, Ink.WinWarm, Ink.Stone, Ink.Slate, 10); break;
                case Use.Hq: lot.Roof = H(280, 416); Paint(lot, Ink.Glass, Ink.WinCyan, Ink.Cream, Ink.Cream, 45); break;
                case Use.Mega: lot.Roof = H(120, 240); Paint(lot, (lot.Id & 1) == 0 ? Ink.Stone : Ink.Indigo, Ink.WinWarm, Ink.Stone, Ink.Slate, 50); break;
                case Use.Hospital: lot.Roof = H(120, 160); Paint(lot, Ink.Cream, Ink.WinWarm, Ink.AwnTeal, Ink.Cream, 55); break;
                case Use.Post: lot.Roof = H(24, 40); Paint(lot, Ink.Slate, Ink.WinWarm, Ink.Slate, Ink.Slate, 10); break;
                case Use.Slum: lot.Roof = lot.Zone == Zone.Undercity ? H(8, 48) : H(16, 64); Paint(lot, SlumFacades[r.Range(0, SlumFacades.Length)], Ink.WinWarm, Ink.Rust, Ink.Rust, 35); lot.Shop = (sbyte)r.Range(0, st.ShopKinds); break;
                case Use.Market: lot.Roof = H(8, 48); Paint(lot, (lot.Id & 1) == 0 ? Ink.Rust : Ink.AwnTeal, Ink.WinWarm, Ink.AwnRed, Ink.Rust, 40); lot.Shop = (sbyte)r.Range(0, st.ShopKinds); break;
                default:
                    if (lot.Kind != LotKind.Filler && !(lot.Kind == LotKind.Tower && lot.Zone != Zone.Core && lot.Zone != Zone.Xenu && lot.Zone != Zone.Stacks)) return;
                    var (lo, hi) = Band(lot.Zone);
                    hi = System.Math.Max(lo, System.Math.Min(hi, cap));
                    lot.Roof = H(lo, hi);
                    if (lot.Kind == LotKind.Tower) lot.Kind = LotKind.Filler;
                    lot.Setback = lot.Roof >= 120 && lot.X1 - lot.X0 >= 32 && lot.Z1 - lot.Z0 >= 32;
                    break;
            }
            if (lot.Use != Use.Ordinary) { lot.Setback = false; lot.Neon = lot.Use == Use.Hq; }
            lot.Roof = System.Math.Min(lot.Roof, MetroPlan.HeightCap);
            Silhouette(p, lot);
        }

        // Per-cell roofs carry the silhouette (a stepped ziggurat, a blade on a podium, a cross of wards, rooftop shacks).
        internal static void Silhouette(MetroPlan p, Lot lot)
        {
            int cx0 = lot.X0 / 8, cz0 = lot.Z0 / 8, cw = (lot.X1 - lot.X0) / 8, cd = (lot.Z1 - lot.Z0) / 8;
            for (int cz = cz0; cz < cz0 + cd; cz++)
                for (int cx = cx0; cx < cx0 + cw; cx++)
                {
                    int i = cz * p.NX + cx;
                    if (cx >= p.NX || cz >= p.NZ || p.LotId[i] != lot.Id) continue;
                    int e = System.Math.Min(System.Math.Min(cx - cx0, cx0 + cw - 1 - cx), System.Math.Min(cz - cz0, cz0 + cd - 1 - cz));
                    int h = lot.Roof;
                    switch (lot.Use)
                    {
                        case Use.Ministry: h = e == 0 ? 48 : e == 1 ? 96 : e == 2 ? 160 : lot.Roof; break;   // a stepped ziggurat
                        case Use.Hq: h = e == 0 ? 16 : lot.Roof; break;                                      // a blade on a podium
                        case Use.Mega: if (cw >= 8 && cd >= 8 && e >= 2) h = 8; break;                        // a courtyard slab
                        case Use.Hospital:
                            {
                                int mx = 2 * cx + 1 - (2 * cx0 + cw), mz = 2 * cz + 1 - (2 * cz0 + cd);      // half-cells from the centre
                                bool arm = (System.Math.Abs(mx) <= 2 && System.Math.Abs(mz) <= 9) || (System.Math.Abs(mz) <= 2 && System.Math.Abs(mx) <= 9);
                                h = arm ? lot.Roof : 24;                                                   // a cross of wards on a podium
                                break;
                            }
                        case Use.Slum:
                            {
                                uint hh = Hash(lot.Id, cx, cz);
                                h = lot.Roof + (int)(hh % 3) * 8 - (lot.Zone == Zone.Undercity ? 8 : 0);  // rooftop shacks, leaning stacks
                                if (h < 8) h = 8;
                                break;
                            }
                    }
                    p.Roof[i] = (short)System.Math.Min(h, MetroPlan.HeightCap);
                }
        }

        static void Paint(Lot l, byte facade, byte window, byte b, byte cap, int lit) { l.Facade = facade; l.Window = window; l.Base = b; l.Cap = cap; l.Lit = lit; }

        public static (int lo, int hi) Band(Zone z) => z switch
        {
            Zone.Core => (160, 416), Zone.Xenu => (120, 416), Zone.Foundry => (32, 96), Zone.Stacks => (64, 240),
            Zone.Medical => (48, 160), Zone.Undercity => (8, 48), Zone.Infra => (24, 160), Zone.Slum => (16, 64), _ => (24, 160),
        };

        // The height gradient: core cap falling to the edge cap, linear or steep, with distance from the plaza.
        static int Grad(MetroSettings st, int d, int far)
        {
            d = System.Math.Min(d, far);
            if (st.Steep == 0) return st.CoreCap - (st.CoreCap - st.EdgeCap) * d / far;
            long v = far - d;
            return st.EdgeCap + (int)((st.CoreCap - st.EdgeCap) * v * v / ((long)far * far));
        }

        public static uint Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 15; h *= 0x2C1B3C6DU; h ^= h >> 12; h *= 0x297A2D39U; h ^= h >> 15;
                return h;
            }
        }

        // ---- the hospital's ambulance ramp: 24 m up to the podium from the arterial side ----

        public static void Ramps(MetroPlan p)
        {
            foreach (var lot in p.Lots)
            {
                if (lot == null || lot.Use != Use.Hospital) continue;
                // the long side facing a street; the ramp is the 16 m strip along it, rising 24 m to the podium
                int w = lot.X1 - lot.X0, d = lot.Z1 - lot.Z0;
                foreach (int side in new[] { 0, 1, 2, 3 })
                {
                    bool alongX = side < 2;
                    int len = System.Math.Min(96, alongX ? w : d);
                    if (len < 48) continue;
                    int ox = side == 2 ? lot.X0 - 4 : side == 3 ? lot.X1 + 4 : lot.X0 + 4, oz = side == 0 ? lot.Z0 - 4 : side == 1 ? lot.Z1 + 4 : lot.Z0 + 4;
                    if (!p.InCity(ox, oz) || (p.Kind[p.CellIndex(ox, oz)] != (byte)CellKind.Street && p.Kind[p.CellIndex(ox, oz)] != (byte)CellKind.Open)) continue;
                    int x0 = alongX ? lot.X0 : side == 2 ? lot.X0 : lot.X1 - 16, z0 = alongX ? (side == 0 ? lot.Z0 : lot.Z1 - 16) : lot.Z0;
                    int x1 = alongX ? lot.X0 + len : x0 + 16, z1 = alongX ? z0 + 16 : lot.Z0 + len;
                    for (int cz = z0 / 8; cz < z1 / 8; cz++)
                        for (int cx = x0 / 8; cx < x1 / 8; cx++)
                        {
                            int i = cz * p.NX + cx;
                            p.Kind[i] = (byte)CellKind.Street; p.LotId[i] = 0; p.Roof[i] = 0;
                        }
                    int cells = len / 8;
                    for (int k = 0; k < cells; k++)
                    {
                        int top = 24 * (k + 1) / cells;   // up toward the high-coordinate end
                        var b = alongX ? new Box(x0 + 8 * k, 0, z0, x0 + 8 * k + 8, top, z1, Ink.Cream, true) : new Box(x0, 0, z0 + 8 * k, x1, top, z0 + 8 * k + 8, Ink.Cream, true);
                        b.Nav = true; p.Boxes.Add(b);
                    }
                    p.HospitalRamps.Add((alongX ? x1 - 4 : (x0 + x1) / 2, alongX ? (z0 + z1) / 2 : z1 - 4));
                    // the podium deck: walkable at 24
                    for (int cz = lot.Z0 / 8; cz < lot.Z1 / 8; cz++)
                        for (int cx = lot.X0 / 8; cx < lot.X1 / 8; cx++)
                        {
                            int i = cz * p.NX + cx;
                            if (p.LotId[i] == lot.Id && p.Roof[i] == 24) p.Boxes.Add(new Box(cx * 8, 23, cz * 8, cx * 8 + 8, 24, cz * 8 + 8, Ink.Pave, true) { Nav = true });
                        }
                    break;
                }
            }
        }

        // ---- drawing: type cues, sites, slum life, spires ----

        public static void Draw(MetroPlan p)
        {
            if (p.Settings.Types == 0) return;
            var B = p.Boxes;
            foreach (var lot in p.Lots)
            {
                if (lot == null) continue;
                switch (lot.Use)
                {
                    case Use.Ministry: Ministry(p, lot); break;
                    case Use.Hq: Hq(p, lot); break;
                    case Use.Hospital: Hospital(p, lot); break;
                    case Use.Post:
                        {
                            int x = (lot.X0 + lot.X1) / 2, z = (lot.Z0 + lot.Z1) / 2, y = Capped(p, lot, x, z);
                            B.Add(new Box(x - 6, y, z - 6, x + 6, y + 2, z + 6, Ink.Pave, true));
                            B.Add(new Box(x - 1, y + 2, z - 1, x + 1, y + 10, z + 1, Ink.Slate));
                            B.Add(new Box(x - 1, y + 10, z - 1, x + 1, y + 12, z + 1, MetroInk.GovRed));
                            break;
                        }
                    case Use.Mega: B.Add(new Box((lot.X0 + lot.X1) / 2 - 1, 8, (lot.Z0 + lot.Z1) / 2 - 1, (lot.X0 + lot.X1) / 2 + 1, 12, (lot.Z0 + lot.Z1) / 2 + 1, MetroInk.Sodium)); break;
                    case Use.Slum: case Use.Market: Shop(p, lot); break;
                }
            }
            for (int si = 0; si < p.Sites.Count; si++)
            {
                var s = p.Sites[si];
                switch (s.Kind)
                {
                    case SiteKind.Factory: Factory(p, s, si); break;
                    case SiteKind.Power: Power(p, s, si); break;
                    case SiteKind.Data: Data(p, s, si); break;
                    default: Base(p, s, si); break;
                }
            }
            Squares(p);
            Cables(p);
            Spires(p);
        }

        // The lot's roof at metres (x, z): lower than the lot's own under the El, so cues never poke through a deck.
        static int Capped(MetroPlan p, Lot l, int x, int z)
        {
            if (!p.InCity(x, z)) return l.Roof;
            int i = p.CellIndex(x, z);
            return p.LotId[i] == l.Id ? System.Math.Min(l.Roof, p.Roof[i]) : l.Roof;
        }

        static void Ring(List<Box> B, int x0, int z0, int x1, int z1, int y, byte c, int step)
        {
            for (int x = x0; x < x1; x += step) { B.Add(new Box(x, y, z0, x + 2, y + 2, z0 + 2, c)); B.Add(new Box(x, y, z1 - 2, x + 2, y + 2, z1, c)); }
            for (int z = z0 + step; z < z1 - 2; z += step) { B.Add(new Box(x0, y, z, x0 + 2, y + 2, z + 2, c)); B.Add(new Box(x1 - 2, y, z, x1, y + 2, z + 2, c)); }
        }

        static void Ministry(MetroPlan p, Lot l)
        {
            var B = p.Boxes;
            int[] steps = { 48, 96, 160 };
            for (int k = 0; k < steps.Length; k++)
            {
                int inset = 8 * k;
                if (l.X1 - l.X0 > 2 * inset + 16 && l.Z1 - l.Z0 > 2 * inset + 16) Ring(B, l.X0 + inset, l.Z0 + inset, l.X1 - inset, l.Z1 - inset, steps[k], MetroInk.GovRed, 8);
            }
            foreach (var (x, z) in new[] { (l.X0 - 2, l.Z0 - 2), (l.X1, l.Z0 - 2), (l.X0 - 2, l.Z1), (l.X1, l.Z1) })
                B.Add(new Box(x, 0, z, x + 2, 4, z + 2, MetroInk.Sodium));
        }

        internal static void Hq(MetroPlan p, Lot l)
        {
            var B = p.Boxes; int y = Capped(p, l, (l.X0 + l.X1) / 2, (l.Z0 + l.Z1) / 2);
            Ring(B, l.X0 + 8, l.Z0 + 8, l.X1 - 8, l.Z1 - 8, y, Ink.Holo, 4);           // the hologram crown
            Ring(B, l.X0 + 8, l.Z0 + 8, l.X1 - 8, l.Z1 - 8, y + 6, Ink.Holo, 8);
            B.Add(new Box(l.X0, 8, l.Z0 - 2, l.X0 + System.Math.Min(32, l.X1 - l.X0), 14, l.Z0, p.Gallery != null ? MetroInk.CorpAccent : (l.Id & 1) == 0 ? Ink.NeonPink : Ink.NeonCyan));   // podium ad (Showcase: the corporate magenta)
        }

        internal static void Hospital(MetroPlan p, Lot l)
        {
            var B = p.Boxes; int cx = (l.X0 + l.X1) / 2, cz = (l.Z0 + l.Z1) / 2, y = Capped(p, l, cx, cz);
            p.Discs.Add(new Disc(cx, cz, 12, 16, y, y + (p.Gallery != null ? 2 : 1), Ink.NeonCyan));   // Showcase: 2 m, a 1 m ring on an even metre has no 2 m voxel centre   // the helipad ring (a ring glyph, never a red cross)
            B.Add(new Box(cx - 20, 18, l.Z0 - 2, cx + 20, 22, l.Z0, Ink.NeonCyan));
            for (int x = l.X0 + 4; x < l.X1 - 4; x += 12) B.Add(new Box(x, 0, l.Z0 - 8, x + 6, 4, l.Z0 - 4, Ink.Rust));   // shacks queue at the gate
        }

        // 8 shop kinds: awning colour on the ground-floor front, and a sign shape (no words), neon only on shops.
        static readonly byte[] Awnings = { Ink.AwnRed, Ink.Rust, Ink.Ochre, Ink.AwnTeal, Ink.Glass, Ink.Slate, Ink.Indigo, Ink.Cream };
        static readonly byte[] Signs = { Ink.NeonPink, Ink.NeonCyan, Ink.WinWarm, Ink.NeonCyan, Ink.NeonCyan, Ink.NeonCyan, Ink.NeonPink, MetroInk.Sodium };

        internal static void Shop(MetroPlan p, Lot l)
        {
            if (l.Shop < 0 || !p.InCity(l.X0, l.Z0) || p.LotId[p.CellIndex(l.X0, l.Z0)] != l.Id) return;
            int k = l.Shop, x0 = l.X0, x1 = System.Math.Min(l.X1, l.X0 + 24);
            var B = new List<Box>();
            // the front facing -z, inside the lot: awning at 4 m, sign above it
            B.Add(new Box(x0, 4, l.Z0, x1, 6, l.Z0 + 2, Awnings[k]));
            int sx = x0 + 2;
            switch (k % 4)
            {
                case 0: B.Add(new Box(sx, 6, l.Z0, sx + 2, 14, l.Z0 + 2, Signs[k])); break;           // blade
                case 1: B.Add(new Box(sx, 7, l.Z0, sx + 8, 9, l.Z0 + 2, Signs[k])); break;            // bar
                case 2: B.Add(new Box(sx, 6, l.Z0, sx + 4, 10, l.Z0 + 2, Signs[k])); break;           // square
                default: B.Add(new Box(sx, 6, l.Z0, sx + 6, 8, l.Z0 + 2, Signs[k])); B.Add(new Box(sx + 2, 8, l.Z0, sx + 4, 12, l.Z0 + 2, Signs[k])); break;   // T
            }
            foreach (var b in B)   // kept within the lot's front, so nothing hangs low over the alley beside it
            {
                var c = b; c.X1 = System.Math.Min(c.X1, l.X1);
                if (c.X1 > c.X0) p.Boxes.Add(c);
            }
        }

        internal static void Squares(MetroPlan p)
        {
            var B = p.Boxes; int n = p.Settings.Trash;
            foreach (var a in p.Squares)
            {
                var r = new Rng(unchecked(p.Seed * 1000003 + SquareId + p.Squares.IndexOf(a)));
                for (int i = 0; i < n; i++)
                {
                    int x = a.X0 + 2 + 2 * r.Range(0, 12), z = a.Z0 + 2 + 2 * r.Range(0, 12), h = 4 + 2 * r.Range(0, 3);
                    B.Add(new Box(x, 0, z, x + 4, h, z + 4, (i & 1) == 0 ? Ink.Rust : Ink.Ochre));   // trash heaps, cover
                }
                B.Add(new Box(a.X0 + 14, 0, a.Z0 + 14, a.X0 + 16, 3, a.Z0 + 16, MetroInk.Sodium));   // a burning barrel
            }
        }

        // Cables and laundry across the alleys, always above 12 m so mechs keep their headroom.
        internal static void Cables(MetroPlan p)
        {
            int k = 0;
            var alleys = new List<int>(p.Alleys); alleys.Sort();
            foreach (int i in alleys)
            {
                if (k++ % 3 != 0) continue;
                int x = (i % p.NX) * 8, z = (i / p.NX) * 8, y = 14 + 2 * (int)(Hash(i, 3, 5) % 3);
                p.Boxes.Add(new Box(x, y, z + 3, x + 8, y + 1, z + 5, (k & 1) == 0 ? Ink.Rail : Ink.AwnRed));
            }
        }

        internal static void Factory(MetroPlan p, Site s, int si)
        {
            var B = p.Boxes; var r = new Rng(unchecked(p.Seed * 1000003 + 950000 + si));
            int w = s.X1 - s.X0, d = s.Z1 - s.Z0;
            int halls = System.Math.Max(2, (w - 32) / 64);
            for (int h = 0; h < halls; h++)
            {
                int x0 = s.X0 + 16 + h * 64, x1 = x0 + 48, z0 = s.Z0 + 48, z1 = s.Z1 - 16, top = 48 + 8 * r.Range(0, 7);
                if (x1 > s.X1 - 16) break;
                B.Add(new Box(x0, 0, z0, x1, top, z1, (h & 1) == 0 ? Ink.Rust : Ink.Ochre, true));
                for (int z = z0; z + 16 <= z1; z += 16) B.Add(new Box(x0, top, z, x1, top + 8, z + 8, Ink.Slate, true));   // sawtooth
                for (int z = z0 + 8; z + 8 <= z1; z += 24) B.Add(new Box(x0 - 1, 12, z, x0, 16, z + 6, Ink.WinWarm));       // furnace slots
                s.Halls++;
            }
            int chimneys = 4 + r.Range(0, 5);
            for (int c = 0; c < chimneys; c++)
            {
                int x = s.X0 + 40 + (c * (w - 80)) / System.Math.Max(1, chimneys - 1), z = s.Z0 + 48 + 24 + (c & 1) * 32, top = 120 + 8 * r.Range(0, 11);
                p.Discs.Add(new Disc(x, z, 0, 5, 0, top, Ink.Slate, true));
                p.Discs.Add(new Disc(x, z, 0, 5, top, top + 6, Ink.Rust, true));
                B.Add(new Box(x - 1, top + 6, z - 1, x + 1, top + 8, z + 1, p.Gallery != null ? Ink.Ochre : MetroInk.GovRed));   // corporate chimneys use Ochre (Showcase)
                s.Chimneys++;
            }
            // the loading yard: robot-arm gantries, sodium lamps, a showroom with a giant cyan holo limb
            for (int x = s.X0 + 24; x + 24 < s.X1; x += 48)
            {
                B.Add(new Box(x, 0, s.Z0 + 16, x + 2, 16, s.Z0 + 18, Ink.Rust)); B.Add(new Box(x, 16, s.Z0 + 16, x + 24, 18, s.Z0 + 18, Ink.Rust));
                B.Add(new Box(x + 12, 10, s.Z0 + 16, x + 14, 16, s.Z0 + 18, Ink.Ochre));
                B.Add(new Box(x + 30, 0, s.Z0 + 8, x + 32, 10, s.Z0 + 10, Ink.Slate)); B.Add(new Box(x + 30, 10, s.Z0 + 8, x + 32, 12, s.Z0 + 10, MetroInk.Sodium));
            }
            int sx = s.X1 - 48, sz = s.Z0;
            B.Add(new Box(sx, 0, sz, sx + 32, 24, sz + 24, Ink.Glass, true));
            B.Add(new Box(sx + 8, 24, sz + 10, sx + 12, 48, sz + 14, Ink.NeonCyan)); B.Add(new Box(sx + 8, 44, sz + 10, sx + 28, 48, sz + 14, Ink.NeonCyan));
            B.Add(new Box(sx + 24, 32, sz + 10, sx + 28, 44, sz + 14, Ink.NeonCyan));
        }

        // Showcase Street: eight Ochre beacons round the rim of a cooling tower's top ring (megacorp-owned, so no red).
        static void PowerRing(MetroPlan p, int cx, int cz, int rb, int top, int waist)
        {
            int dy = top - 8 - waist, span = top - waist, rr = rb * 2 / 3 + (rb / 3) * dy * dy / (span * span);
            for (int a = 0; a < 360; a += 45)
            {
                int x = cx + rr * Geo.Cos(a) / 4096, z = cz + rr * Geo.Sin(a) / 4096;
                p.Boxes.Add(new Box(x - 1, top, z - 1, x + 1, top + 2, z + 1, Ink.Ochre));
            }
        }

        // Hyperboloid cooling towers (stacked rings, waist at 2/3 height), a reactor dome, halls and a switchyard.
        internal static void Power(MetroPlan p, Site s, int si)
        {
            var B = p.Boxes; var r = new Rng(unchecked(p.Seed * 1000003 + 960000 + si));
            int w = s.X1 - s.X0, d = s.Z1 - s.Z0;
            int towers = 3 + r.Range(0, 2), rb = s.TowerR > 0 ? s.TowerR : System.Math.Max(24, System.Math.Min(w, d) / 7);
            for (int t = 0; t < towers; t++)
            {
                int cx = s.X0 + rb + 16 + (t % 2) * (2 * rb + 24), cz = s.Z0 + rb + 16 + (t / 2) * (2 * rb + 24);
                if (cx + rb > s.X1 || cz + rb > s.Z1) { cx = s.X1 - rb - 16 - (t % 2) * 8; cz = s.Z1 - rb - 16; }
                int top = 160 + 8 * r.Range(0, 6), waist = top * 2 / 3;
                for (int y = 0; y < top; y += 8)
                {
                    int dy = y - waist, span = dy < 0 ? waist : top - waist;
                    int rr = rb * 2 / 3 + (rb / 3) * dy * dy / (span * span);
                    p.Discs.Add(new Disc(cx, cz, rr - 3, rr, y, y + 8, Ink.Stone, true));
                }
                B.Add(new Box(cx - 1, top, cz - rb * 2 / 3, cx + 1, top + 2, cz - rb * 2 / 3 + 2, p.Gallery != null ? Ink.Ochre : MetroInk.GovRed));   // megacorp-owned: Ochre beacons, no GovRed (Showcase)
                if (p.Gallery != null) PowerRing(p, cx, cz, rb, top, waist);
                p.Discs.Add(new Disc(cx, cz, 0, rb * 2 / 3 - 4, top - 2, top, Ink.Cream));   // a pale steam cap
                s.Towers++; s.TowerTop = System.Math.Max(s.TowerTop, top);
            }
            int dx = s.X1 - 72, dz = s.Z1 - 72;
            for (int y = 0; y < 40; y += 8) p.Discs.Add(new Disc(dx, dz, 0, Geo.Isqrt(40L * 40 - (long)y * y), y, y + 8, Ink.Cream, true));   // the reactor dome
            B.Add(new Box(s.X0 + 16, 0, s.Z1 - 48, s.X1 - 128, 48, s.Z1 - 16, Ink.Slate, true));
            for (int x = s.X0 + 16; x < s.X1 - 16; x += 24) B.Add(new Box(x, 0, s.Z0 + 4, x + 2, 24, s.Z0 + 6, Ink.Pillar));   // pylons
        }

        internal static void Data(MetroPlan p, Site s, int si)
        {
            var B = p.Boxes; var r = new Rng(unchecked(p.Seed * 1000003 + 970000 + si));
            int halls = System.Math.Min(6, System.Math.Max(3, (s.Z1 - s.Z0 - 32) / 56)), pitch = (s.Z1 - s.Z0 - 32) / halls;
            for (int h = 0; h < halls; h++)
            {
                int z0 = s.Z0 + 16 + h * pitch, z1 = z0 + pitch - 12, top = 48 + 8 * r.Range(0, 3);
                if (z1 > s.Z1 - 16) break;
                B.Add(new Box(s.X0 + 16, 0, z0, s.X1 - 48, top, z1, (h & 1) == 0 ? Ink.Indigo : Ink.Slate, true));
                if (p.Gallery != null) B.Add(new Box(s.X0 + 16, 20, z0 - 2, s.X1 - 48, 22, z0, Ink.WinWarm));   // Showcase: WinWarm, 2 m deep so it exists at 2 m voxels
                else B.Add(new Box(s.X0 + 16, 20, z0 - 1, s.X1 - 48, 22, z0, Ink.NeonCyan));   // status strip (Showcase: WinWarm)
                for (int x = s.X0 + 24; x + 8 < s.X1 - 48; x += 16) B.Add(new Box(x, top, z0 + 8, x + 8, top + 4, z1 - 8, Ink.Slate, true));   // roof fans
                s.Halls++;
            }
            for (int k = 0; k < 2; k++) p.Discs.Add(new Disc(s.X1 - 24, s.Z0 + 40 + k * 64, 0, 8, 0, 96, Ink.Stone, true));   // cooling stacks
            for (int x = s.X0; x < s.X1; x += 32) B.Add(new Box(x, 0, s.Z0 - 2, x + 2, 6, s.Z0, p.Gallery != null ? Ink.Ochre : MetroInk.GovRed));   // fence lamps (Showcase: Ochre)
        }

        // The security base: a command bunker with the searchlight spire, a drone hive with launch cradles, a row of
        // mech hangar bays (one heavy 40 m door for the Warden) opening onto an apron and a gate to the street.
        internal static void Base(MetroPlan p, Site s, int si)
        {
            var B = p.Boxes; var r = new Rng(unchecked(p.Seed * 1000003 + 980000 + si));
            int w = s.X1 - s.X0, d = s.Z1 - s.Z0;
            // bunker with a sloped skirt, the spire on its roof
            int bx = s.X0 + 16, bz = s.Z1 - 80, bh = 48 + 8 * r.Range(0, 4);
            B.Add(new Box(bx, 0, bz, bx + 64, 16, bz + 64, Ink.Slate, true));
            B.Add(new Box(bx + 8, 16, bz + 8, bx + 56, bh, bz + 56, Ink.Slate, true));
            B.Add(new Box(bx + 8, 12, bz + 6, bx + 56, 14, bz + 8, Ink.Ochre));   // hazard band
            int sh = bh + 64 + 8 * r.Range(0, 8);
            if (s.SpireTop > 0) sh = s.SpireTop;
            p.Discs.Add(new Disc(bx + 32, bz + 32, 0, 3, bh, sh, Ink.Slate, true));
            for (int a = 0; a < 360; a += 30)
            {
                int x = bx + 32 + 6 * Geo.Cos(a) / 4096, z = bz + 32 + 6 * Geo.Sin(a) / 4096, y = sh - 2 * (a / 90);
                B.Add(new Box(x - 1, y, z - 1, x + 1, y + 2, z + 1, p.Gallery != null || (a / 30 & 1) != 0 ? MetroInk.GovRed : Ink.WinWarm));   // searchlights and camera eyes (Showcase: all red)
                s.SpireLights++;
            }
            // drone hive: a tower with launch cradles at three levels
            int hx = s.X1 - 48, hz = s.Z1 - 48, hh = 96 + 8 * r.Range(0, 5);
            B.Add(new Box(hx, 0, hz, hx + 24, hh, hz + 24, Ink.Slate, true));
            int cradles = 6 + r.Range(0, 7);
            for (int c = 0; c < cradles; c++)
            {
                int y = 40 + (c / 4) * 24, f = c % 4;
                int x = f == 0 ? hx - 8 : f == 1 ? hx + 24 : hx + 8, z = f == 2 ? hz - 8 : f == 3 ? hz + 24 : hz + 8;
                B.Add(new Box(x, y, z, x + 8, y + 2, z + 8, Ink.Pave, true));
                B.Add(new Box(x + 3, y + 2, z + 3, x + 5, y + (p.Gallery != null ? 4 : 3), z + 5, MetroInk.GovRed));   // Showcase: 2 m, so the cradle light exists at 2 m voxels
                s.Cradles++;
            }
            // hangar block: 3 to 6 bays 16 to 24 m wide with 24 m doors, then the heavy 40 m bay
            int bays = 3 + r.Range(0, 4), bw = 16 + 8 * r.Range(0, 2), x0 = s.X0 + 16, hz0 = s.Z0 + 64;
            for (int b = 0; b < bays && x0 + bw <= s.X1 - 64; b++, x0 += bw + 4)
            {
                B.Add(new Box(x0, 24, hz0, x0 + bw, 32, hz0 + 48, Ink.Slate, true));
                B.Add(new Box(x0 - 2, 0, hz0, x0, 24, hz0 + 48, Ink.Slate, true));
                B.Add(new Box(x0 + 2, 22, hz0 - (p.Gallery != null ? 2 : 1), x0 + bw - 2, 24, hz0, MetroInk.GovRed));   // Showcase: 2 m deep
                s.Bays++;
            }
            if (x0 + 44 <= s.X1 - 16)
            {
                B.Add(new Box(x0, 40, hz0, x0 + 44, 48, hz0 + 56, Ink.Slate, true));   // the heavy bay: a 40 m door
                B.Add(new Box(x0 - 2, 0, hz0, x0, 40, hz0 + 56, Ink.Slate, true));
                B.Add(new Box(x0 + 44, 0, hz0, x0 + 46, 48, hz0 + 56, Ink.Slate, true));
                B.Add(new Box(x0 + 2, 38, hz0 - (p.Gallery != null ? 2 : 1), x0 + 42, 40, hz0, MetroInk.GovRed));
                s.HeavyDoor = 40;
            }
            // the apron in front of the bays, and the gate onto the street
            s.GateX = s.X0 + w / 2; s.GateZ = s.Z0 + 8;
            B.Add(new Box(s.X0, 0, s.Z0, s.X1, 0, s.Z0 + 56, Ink.Pave));
            B.Add(new Box(s.GateX - 18, 0, s.Z0, s.GateX - 16, 8, s.Z0 + 2, MetroInk.GovRed));
            B.Add(new Box(s.GateX + 16, 0, s.Z0, s.GateX + 18, 8, s.Z0 + 2, MetroInk.GovRed));
        }

        // Props on the open lots, each from Rng(seed * 1000003 + OpenId + index): lamps and a planter on a plaza, cars on a
        // parking yard, stacked containers on a freight yard, low heaps on a rubble lot. Visual only (not macro, no nav).
        public static void OpenProps(MetroPlan p)
        {
            var B = p.Boxes;
            for (int k = 0; k < p.OpenLots.Count; k++)
            {
                var (a, kind) = p.OpenLots[k];
                var r = new Rng(unchecked(p.Seed * 1000003 + OpenId + k));
                int w = a.X1 - a.X0, d = a.Z1 - a.Z0;
                if (w < 24 || d < 24) continue;
                switch (kind)
                {
                    case OpenKind.Plaza:
                        foreach (var (x, z) in new[] { (a.X0 + 6, a.Z0 + 6), (a.X1 - 8, a.Z0 + 6), (a.X0 + 6, a.Z1 - 8), (a.X1 - 8, a.Z1 - 8) })
                        {
                            B.Add(new Box(x, 0, z, x + 2, 10, z + 2, Ink.Slate));
                            B.Add(new Box(x - 1, 10, z - 1, x + 3, 12, z + 3, MetroInk.Sodium));   // a sodium lamp
                        }
                        B.Add(new Box((a.X0 + a.X1) / 2 - 6, 0, (a.Z0 + a.Z1) / 2 - 6, (a.X0 + a.X1) / 2 + 6, 2, (a.Z0 + a.Z1) / 2 + 6, Ink.Stone));   // a planter
                        B.Add(new Box((a.X0 + a.X1) / 2 - 4, 2, (a.Z0 + a.Z1) / 2 - 4, (a.X0 + a.X1) / 2 + 4, 6, (a.Z0 + a.Z1) / 2 + 4, Ink.Tree));
                        break;
                    case OpenKind.Parking:
                        for (int z = a.Z0 + 8; z + 6 <= a.Z1 - 8; z += 16)
                            for (int x = a.X0 + 8; x + 12 <= a.X1 - 8; x += 16)
                                if (r.Range(0, 100) < 70)
                                    B.Add(new Box(x, 0, z, x + 10, 3, z + 5, (x / 16 + z / 16 & 1) == 0 ? Ink.Slate : r.Range(0, 4) == 0 ? Ink.Rust : Ink.Indigo));
                        break;
                    case OpenKind.Freight:
                        for (int z = a.Z0 + 8; z + 6 <= a.Z1 - 8; z += 20)
                            for (int x = a.X0 + 8; x + 12 <= a.X1 - 8; x += 16)
                            {
                                if (r.Range(0, 100) >= 75) continue;
                                int h = r.Range(0, 3) == 0 ? 12 : 6;
                                B.Add(new Box(x, 0, z, x + 12, h, z + 6, (x / 16 + z / 20 & 1) == 0 ? Ink.Rust : Ink.Ochre));
                            }
                        break;
                    case OpenKind.Rubble:
                        for (int n = 0; n < 8; n++)
                        {
                            int x = a.X0 + 4 + 2 * r.Range(0, (w - 16) / 2), z = a.Z0 + 4 + 2 * r.Range(0, (d - 16) / 2), s = 4 + 2 * r.Range(0, 4);
                            B.Add(new Box(x, 0, z, x + s + 2, 2 + 2 * r.Range(0, 3), z + s, (n & 1) == 0 ? Ink.Stone : Ink.Rust));
                        }
                        break;
                }
            }
        }

        // Surveillance spires on street corners: spacing SpireSpacing in the core, doubling per ring outward.
        static void Spires(MetroPlan p)
        {
            var st = p.Settings; if (st.TSpire == 0) return;
            var r = new Rng(unchecked(p.Seed * 1000003 + SpireId));
            var cand = new List<(int x, int z, int sp)>();
            foreach (int ax in p.ArtX)
                foreach (int az in p.ArtZ)
                {
                    int x = ax / 8 * 8, z = az / 8 * 8;
                    if (!p.InCity(x, z) || p.Kind[p.CellIndex(x, z)] != (byte)CellKind.Street) continue;
                    var zone = p.ZoneAt(x, z);
                    int sp = st.SpireSpacing * (zone == Zone.Core ? 1 : zone == Zone.Xenu ? 2 : 4);
                    cand.Add((x, z, sp));
                }
            for (int i = cand.Count - 1; i > 0; i--) { int k = r.Range(0, i + 1); var t = cand[i]; cand[i] = cand[k]; cand[k] = t; }
            cand.Sort((a, b) => a.sp != b.sp ? a.sp.CompareTo(b.sp) : a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z));
            int min = 6 * Units(p);
            foreach (var (x, z, sp) in cand)
            {
                bool close = p.Spires.Exists(s => System.Math.Max(System.Math.Abs(s.x - x), System.Math.Abs(s.z - z)) < (p.Spires.Count < min ? sp / 2 : sp));
                if (close) continue;
                int top = 64 + 8 * r.Range(0, 13);
                SpireAt(p, x, z, top);
            }
        }

        // One surveillance spire in the 8 x 8 m cell at (x, z): a mast and a cluster of searchlights.
        internal static void SpireAt(MetroPlan p, int x, int z, int top)
        {
            p.Boxes.Add(new Box(x + 2, 0, z + 2, x + 6, top, z + 6, Ink.Slate));
            for (int k = 0; k < 6; k++)
            {
                int ox = (k % 3) * 3 - 1, oz = (k / 3) * 4;
                p.Boxes.Add(new Box(x + ox, top - oz, z + 1 + (k & 1) * 4, x + ox + 2, top - oz + 2, z + 3 + (k & 1) * 4, (k & 1) == 0 || p.Gallery != null ? MetroInk.GovRed : Ink.WinWarm));   // Showcase: all red
            }
            p.Spires.Add((x + 4, z + 4));
        }
    }
}
