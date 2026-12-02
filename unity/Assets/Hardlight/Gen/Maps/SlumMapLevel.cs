using System;
using System.Collections.Generic;

namespace Hardlight.Gen.Maps
{
    // GDD-D256 (Proposed, kr0 2026-12-02): First Light's own walled slum map, Resources/Maps/firstlight.json (a crop of undercity.json made by
    // tools/maps/firstlight_crop.py). Built without RaidGen: the street floor, the slum through UndercityGen.FromMap (every lot west of the grid's
    // east edge, the prims, the yards and the market square), and the facts a Liberation reads. There is no avenue, deck, podium or uplink area:
    // AvA, AvB, DeckX and PodX all sit on the east wall (L), so every band past band 2 is empty. The grid edge is the wall (RaidWorld: no floor
    // off the grid); the views draw it. Engine-free, integers only, file order throughout; the seed names the level only.
    public static class SlumMapLevel
    {
        /// <summary>The map name this builder knows.</summary>
        public const string Name = "firstlight";

        public static RaidLevel Build(MapSpec s, IKitShapes kits, int seed)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (s.Map != Name) throw new NotSupportedException("SlumMapLevel builds the " + Name + " map");
            if (s.Bands == null || s.Bands.Length != 4) throw new FormatException("map bands: 4 values");
            const int v = 1;
            var g = new VoxelGrid(s.L, s.H + 1, s.D, v);
            g.FillBox(0, 0, 0, g.W, 1, g.D, Ink.Street);
            var lv = new RaidLevel { Seed = seed, VoxPerM = v, Grid = g, Profile = ProfileId.Undercity };

            // the east-west streets that run the whole width split the map into rows, as RaidGen's do
            var streets = new List<int>();
            foreach (var r in s.Streets) if (r.Kind == "street" && r.X == 0 && r.W == s.L) { if (r.D != RaidGen.St) throw new FormatException($"{Name}: east-west street at z {r.Z} is {r.D} m (RaidGen.St {RaidGen.St})"); streets.Add(r.Z); }
            streets.Sort();
            if (streets.Count == 0) throw new FormatException(Name + ": no east-west street");
            var rows = new List<int[]>();
            for (int i = 0, z = 0; i <= streets.Count; i++) { int z1 = i < streets.Count ? streets[i] : s.D; if (z1 > z) rows.Add(new[] { z, z1 }); if (i < streets.Count) z = streets[i] + RaidGen.St; }
            int insertSt = streets.Find(z => s.Insert.Z >= z && s.Insert.Z < z + RaidGen.St);
            if (!(s.Insert.Z >= insertSt && s.Insert.Z < insertSt + RaidGen.St)) throw new FormatException(Name + ": the insertion stands on no east-west street");

            lv.SlumMid = s.Bands[0]; lv.AvA = lv.AvB = lv.DeckX = lv.PodX = s.L; lv.DeckW = 0;
            lv.Streets = streets.ToArray(); lv.InsertSt = insertSt; lv.PlazaSt = insertSt; lv.StairSt = insertSt; lv.RampX = s.L;
            lv.Under = UndercityGen.FromMap(g, v, s, kits ?? UcKitShapes.Provider, lv.Streets, rows, insertSt, s.L, lv.SlumMid);
            lv.Interiors = MapInteriors.Read(s);   // TDD-D55: read, never hashed

            var lib = AuthoredMap.LiberationMark(s) ?? throw new FormatException(Name + ": the map needs its 'liberation' zone");
            lv.Route = new[] { new[] { s.Insert.X, 0, s.Insert.Z }, new[] { lib.X, lib.Y, lib.Z } };
            lv.Extract = new[] { lib.X, lib.Y, lib.Z }; lv.ExtractR = lib.Holds[0];
            lv.Marks.Add(new Mark(MarkKind.Insert, s.Insert.X, 0, s.Insert.Z));
            lv.Marks.Add(lib);
            lv.Marks.AddRange(AuthoredMap.LibCameraMarks(s));
            lv.Marks.AddRange(AuthoredMap.TutorialMarks(s));
            FoundryMapMissions.SpotMarks(s, lv);   // the file's vaults and their cameras (none in the crop: the Undercity's band-2 vault stands outside it)
            if (s.Vaults.Count == 0) VaultSites.PlaceAuthored(lv, 2);   // kr0 2026-12-02: the one band-2 vault, a camera is set beside it in the hunt (RaidFirstLight)
            UndercityGen.MarkVaultFaces(lv);
            g.MarkAllDirty();
            return lv;
        }
    }
}
