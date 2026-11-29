using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Hardlight.Tests
{
    // Undercity pass C (BOARD "Undercity pass C: plan", tests C1, C2, C6, C8): whole kit buildings and the 768 x 512 district.
    public class HardlightUndercityKitTests
    {
        static RaidLevel lv4;
        static RaidLevel Lv4 => lv4 ?? (lv4 = Hardlight.Gen.Maps.AuthoredMap.Has("undercity")
            ? Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, 1)
            : RaidGen.Generate(HlTune.Seed));

        // C1: every shape decodes to its Hash, stands 88 m or lower, footprint 8 m or more on its short side (city-planning s14: the kit at 1:1, so the
        // smallest Tokyo shop is 7.4 m; the plan's 12 m assumed the 1.5 bake scale).
        [Test]
        public void EveryShapeDecodesToItsHash()
        {
            Assert.Greater(UcKitShapes.All.Length, 0);
            for (int i = 0; i < UcKitShapes.All.Length; i++)
            {
                var s = UcKitShapes.All[i];
                Assert.AreEqual(i, s.Id, s.Key);
                Assert.AreEqual(s.Hash, UcKitShape.Fnv(s.Bytes), s.Key);
                Assert.LessOrEqual(s.H, 88, s.Key);
                Assert.GreaterOrEqual(Math.Min(s.W, s.D), 8, s.Key);
            }
        }

        // The rot contract: rot r turns local face d like Unity yaw 90 r, and the local column under every rotated cell is in range and distinct.
        [Test]
        public void RotTurnsFacesLikeUnityYaw()
        {
            Assert.AreEqual(0, UcKitShape.TurnFace(2, 1));   // yaw 90: local +z (forward) to world +x
            Assert.AreEqual(3, UcKitShape.TurnFace(0, 1));   // local +x to world -z
            Assert.AreEqual(3, UcKitShape.TurnFace(2, 2));
            Assert.AreEqual(1, UcKitShape.TurnFace(2, 3));
            foreach (var s in UcKitShapes.All)
                for (int r = 0; r < 4; r++)
                {
                    Assert.AreEqual(r, s.RotFacing(UcKitShape.TurnFace(s.Front, r)), s.Key);
                    var seen = new HashSet<int>();
                    for (int k = 0; k < s.WZ(r); k++)
                        for (int i = 0; i < s.WX(r); i++)
                        {
                            s.LocalOf(r, i, k, out int lx, out int lz);
                            Assert.That(lx >= 0 && lx < s.W && lz >= 0 && lz < s.D, $"{s.Key} rot {r} cell {i},{k}");
                            Assert.IsTrue(seen.Add(lz * s.W + lx), $"{s.Key} rot {r}: two cells on one column");
                        }
                }
        }

        // C2: the voxels of each kit lot's footprint equal its shape stamped alone (its runs under its Rot and ScalePct), every 7th lot for time.
        [Test]
        public void KitLotsHoldTheirShapesVoxels()
        {
            var lv = Lv4; var g = lv.Grid; int n = 0;
            Assert.IsTrue(lv.Under.Kit);
            var steps = new System.Collections.Generic.List<Hardlight.Gen.Maps.MapMark>();
            foreach (var m in Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity").Landmarks) if (m.Kind == "roofstep") steps.Add(m);
            Assert.Greater(steps.Count, 0, "the map names its roof routes");
            for (int li = 0; li < lv.Under.Lots.Count; li += 7)
            {
                var l = lv.Under.Lots[li];
                if (l.Kind != UcLotKind.Kit) continue;
                var k = UcKitShapes.All[l.Shape].ToKitShape();
                var solo = new VoxelGrid(l.KW, g.H, l.KD, 1);
                Hardlight.Gen.Maps.KitStamp.Stamp(solo, 1, k, 0, l.Y, 0, l.Rot, l.ScalePct);
                for (int y = 1; y < g.H; y += 2)
                    for (int z = 0; z < l.KD; z += 2)
                        for (int x = 0; x < l.KW; x += 2)
                        {
                            byte c = solo.Get(x, y, z);
                            bool covered = false;   // a stacked upper building (Y above this lot's) stands over this column: its voxels may replace the roof spikes
                            foreach (var u in lv.Under.Lots)
                                if (u != l && u.Kind == UcLotKind.Kit && u.Y > l.Y && y >= 1 + u.Y && l.KX + x >= u.KX && l.KX + x < u.KX + u.KW && l.KZ + z >= u.KZ && l.KZ + z < u.KZ + u.KD) { covered = true; break; }
                            // a roof route's deck (a Stone plate at the roof height, its Rail rim and the crates on its last roof: rows Y to Y + 2 of a "roofstep" landmark's footprint) is
                            // stamped over the kit roof on purpose (map prims go in after the lots): the cells the map's own roof routes name are not the shape's to hold
                            if (!covered) foreach (var st in steps) if (l.KX + x >= st.X && l.KX + x < st.X + st.W && l.KZ + z >= st.Z && l.KZ + z < st.Z + st.D && y >= st.Y && y <= st.Y + 2) { covered = true; break; }
                            if (c != 0 && !covered) Assert.AreEqual(c, g.Get(l.KX + x, y, l.KZ + z), $"{k.Key} lot {li} at {l.KX + x},{y},{l.KZ + z}");
                        }
                n++;
            }
            Assert.Greater(n, 5);
        }

        // C6: 768 x 512, the chunk count fits a ushort with room (under 60,000), and Gen time (logged; the raid build budget is 3000 ms).
        [Test]
        public void TheDistrictIs768By512WithChunksUnder60k()
        {
            Assert.AreEqual((768, 512, 96), (RaidGen.L, RaidGen.D, RaidGen.H));
            var sw = Stopwatch.StartNew();
            var lv = RaidGen.Generate(7);
            long gen = sw.ElapsedMilliseconds; sw.Restart();
            var r = new Raid(7, 1, false, 7);
            long build = sw.ElapsedMilliseconds;
            Assert.AreEqual((768, 512), (lv.Grid.W, lv.Grid.D));
            Assert.Less(r.District.Chunks.Count, 60000);
            var goals = new List<int> { r.Nav.NodeAt(r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z) };
            sw.Restart(); for (int i = 0; i < 5; i++) r.Nav.Flow(r.Flow, goals); double flow = sw.Elapsed.TotalMilliseconds / 5;
            int kit = 0; foreach (var l in lv.Under.Lots) if (l.Kind == UcLotKind.Kit) kit++;
            Debug.Log($"UNDERCITY PASS C seed 7: gen {gen} ms, raid build {build} ms, flow {flow:0.0} ms, chunks {r.District.Chunks.Count}, nav {r.Nav.LiveCount}, kit lots {kit}, AvA {lv.AvA} SlumMid {lv.SlumMid} DeckX {lv.DeckX} AvB {lv.AvB} PodX {lv.PodX} T {lv.Extract[0]},{lv.Extract[2]} westRamp {lv.WestRampZ}");
            Assert.Less(build, 6000, "raid build (budget 3000 ms in a player; the Editor test is slower)");
        }

        // C8: band 1 is the west slum (x < SlumMid), band 2 the east slum and the avenue.
        [Test]
        public void TheSlumHoldsBandsOneAndTwo()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed); var lv = r.Level;
            Assert.That(lv.SlumMid, Is.InRange(lv.AvA / 2 - 1, lv.AvA / 2 + 1));
            int b1 = 0, b2slum = 0;
            for (int n = 0; n < r.Nav.Count; n++)
            {
                if (!r.Nav.Alive[n]) continue;
                int x = r.Nav.NX[n];
                if (r.InBand(1, n)) { b1++; Assert.Less(x, lv.SlumMid); }
                if (r.InBand(2, n) && x < lv.AvA) b2slum++;
                if (r.InBand(2, n)) Assert.GreaterOrEqual(x, lv.SlumMid);
            }
            Assert.Greater(b1, 100); Assert.Greater(b2slum, 100);
        }

        // The authored map's first draft (kr0 2026-11-23: one fixed map): when HL_EXPORT_MAP names a file, write the kit generator's seed-4
        // district as Resources/Maps/undercity.json (lots, prims, streets, bands, the west ramp). Hand edits follow in the file itself.
        [Test]
        public void ExportTheDraftMapWhenAsked()
        {
            var path = Environment.GetEnvironmentVariable("HL_EXPORT_MAP");
            if (string.IsNullOrEmpty(path)) { Assert.Pass("HL_EXPORT_MAP not set"); return; }
            var text = UndercityGen.ExportMap(RaidGen.Generate(HlTune.Seed, 1, null, null, null, null));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
            var spec = Hardlight.Gen.Maps.AuthoredMap.Parse(text);
            Assert.AreEqual("undercity", spec.Map);
        }

        // Kit variety and the map (logged; C7): distinct pieces, the vaults and relays, and a top-down PNG when HL_TOPDOWN_PNG names a file.
        [Test]
        public void LogTheMapAndWriteTheTopDown()
        {
            var lv = Lv4; var g = lv.Grid;
            var distinct = new HashSet<int>(); int kit = 0;
            foreach (var l in lv.Under.Lots) if (l.Kind == UcLotKind.Kit) { kit++; distinct.Add(l.Shape); }
            var s = $"UNDERCITY PASS C seed {HlTune.Seed}: kit lots {kit}, distinct {distinct.Count}, lots {lv.Under.Lots.Count}; marks:";
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Vault || m.Kind == MarkKind.Relay || m.Kind == MarkKind.Insert || m.Kind == MarkKind.Extract) s += $" {m.Kind}@{m.X},{m.Y},{m.Z}";
            Debug.Log(s);
            Assert.GreaterOrEqual(distinct.Count, Math.Min(10, UcKitShapes.All.Length - 2));
            var path = Environment.GetEnvironmentVariable("HL_TOPDOWN_PNG");
            if (string.IsNullOrEmpty(path)) return;
            const int px = 2;
            var tex = new Texture2D(g.W * px, g.D * px, TextureFormat.RGB24, false);
            for (int z = 0; z < g.D; z++)
                for (int x = 0; x < g.W; x++)
                {
                    int top = 0; byte c = 0;
                    for (int y = g.H - 1; y >= 0; y--) { c = g.Get(x, y, z); if (c != 0) { top = y; break; } }
                    uint rgb = c < Ink.Rgb.Length ? Ink.Rgb[c] : 0xff00ffu;
                    float shade = 0.45f + 0.55f * Math.Min(1f, top / 80f);
                    var col = new Color32((byte)(((rgb >> 16) & 255) * shade), (byte)(((rgb >> 8) & 255) * shade), (byte)((rgb & 255) * shade), 255);
                    for (int a = 0; a < px; a++) for (int b = 0; b < px; b++) tex.SetPixel(x * px + a, (g.D - 1 - z) * px + b, col);
                }
            foreach (var m in lv.Marks)
            {
                Color32 mc = m.Kind == MarkKind.Vault ? new Color32(255, 40, 40, 255) : m.Kind == MarkKind.Relay ? new Color32(68, 224, 255, 255)
                    : m.Kind == MarkKind.Insert || m.Kind == MarkKind.Extract ? new Color32(255, 79, 154, 255) : new Color32(0, 0, 0, 0);
                if (mc.a == 0) continue;
                for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++)
                {
                    int X = m.X * px + a, Y = (g.D - 1 - m.Z) * px + b;
                    if (X >= 0 && Y >= 0 && X < tex.width && Y < tex.height) tex.SetPixel(X, Y, mc);
                }
            }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
