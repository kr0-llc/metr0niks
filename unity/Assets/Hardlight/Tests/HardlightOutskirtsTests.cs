using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Fix round W, item f (tech-artist): HlOutskirts, the map edge's ground skirt and two rings of blocky skyline cards. Budget (at most three
    // draw calls and 12k triangles with the window ribbons, the web too), everything outside the grid, the cards 40 to 140 m tall in their rings, no collider, the
    // layout a pure function of the seed, quality low cheaper. Look only; nothing here is read by the sim.
    public class HardlightOutskirtsTests
    {
        const int W = 600, D = 480;   // the Foundry Belt's grid (DistrictProfile FoundryBelt: L 600, D 480)

        [SetUp] public void On() { LookProfile.SetAll(true); HlOutskirts.On = true; HlOutskirts.Windows = true; }
        [TearDown] public void Off() { LookProfile.SetAll(true); HlOutskirts.On = true; HlOutskirts.Windows = true; }

        [Test]
        public void Budget_ThreeSubmeshes_AtMost12kTriangles_EverySeed()
        {
            var m = new Mesh();
            try
            {
                int most = 0, fewest = int.MaxValue;
                for (int seed = 1; seed <= 60; seed++)
                    foreach (bool low in new[] { false, true })
                    {
                        int tris = HlOutskirts.Fill(m, W, D, 1f, seed, low);
                        Assert.That(m.subMeshCount, Is.EqualTo(HlOutskirts.Draws), "one draw for the skirt, one for the cards, one for the window ribbons");
                        Assert.That(tris, Is.LessThanOrEqualTo(HlOutskirts.MaxTris), $"seed {seed} low {low}");
                        Assert.That(m.GetTriangles(0).Length / 3, Is.EqualTo(8), "the skirt: four trapezoids");
                        Assert.That(m.GetTriangles(1).Length / 3, Is.GreaterThan(400), $"seed {seed}: a real skyline");
                        Assert.That(m.indexFormat, Is.EqualTo(UnityEngine.Rendering.IndexFormat.UInt16), "a 16-bit index buffer (the web)");
                        if (!low) { most = Mathf.Max(most, tris); fewest = Mathf.Min(fewest, tris); }
                    }
                Debug.Log($"outskirts: {fewest}..{most} triangles (desktop and web), seeds 1-60");
                // quality low: ring 1 only, no stepped tops
                int hi = HlOutskirts.Fill(m, W, D, 1f, 4242, false), lo = HlOutskirts.Fill(m, W, D, 1f, 4242, true);
                Assert.That(lo, Is.LessThan(hi * 0.7f), "quality low is cheaper");
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void Cards_SitOutsideTheGrid_InTheirRings_40To140mTall()
        {
            var m = new Mesh();
            try
            {
                foreach (int seed in new[] { 1, 7, 4242 })
                {
                    HlOutskirts.Fill(m, W, D, 2f, seed, false);
                    var v = m.vertices; var cards = m.GetTriangles(1); var skirt = m.GetTriangles(0);
                    var seen = new HashSet<int>(cards);
                    float top = float.MinValue;
                    foreach (int i in seen)
                    {
                        var p = v[i];
                        float ox = Mathf.Max(Mathf.Max(-p.x, p.x - W), 0f), oz = Mathf.Max(Mathf.Max(-p.z, p.z - D), 0f);
                        float outBy = Mathf.Max(ox, oz);
                        Assert.That(outBy, Is.GreaterThanOrEqualTo(HlOutskirts.Ring1In - 0.01f), $"seed {seed}: a card vertex {p} at least {HlOutskirts.Ring1In} m past the edge");
                        Assert.That(outBy, Is.LessThanOrEqualTo(HlOutskirts.Ring2Out + 0.01f), $"seed {seed}: and inside ring 2");
                        Assert.That(p.y, Is.InRange(2f - 0.06f, 2f + HlOutskirts.MaxHeight), "street to 140 m");
                        top = Mathf.Max(top, p.y);
                    }
                    Assert.That(top - 2f, Is.GreaterThan(HlOutskirts.Ring2Lo), "some towers rise over ring 2's floor");
                    // every box's roof is at least the ring's low height over the street: a card top (normal up) sits 40 m or more up
                    var n = m.normals;
                    for (int t = 0; t < cards.Length; t += 3)
                        if (n[cards[t]].y > 0.9f) Assert.That(v[cards[t]].y - 2f, Is.GreaterThanOrEqualTo(HlOutskirts.Ring1Lo - 0.01f), "a card roof");
                    // the skirt: at the street (a hair under), outside or on the grid's rect, reaching SkirtOut
                    float far = 0f;
                    foreach (int i in skirt)
                    {
                        var p = v[i];
                        Assert.That(p.y, Is.EqualTo(2f - 0.05f).Within(1e-4f));
                        Assert.That(p.x <= 0f || p.x >= W || p.z <= 0f || p.z >= D, Is.True, $"skirt vertex {p} not inside the grid");
                        far = Mathf.Max(far, Mathf.Max(-p.x, p.x - W));
                        Assert.That(n[i], Is.EqualTo(Vector3.up));
                    }
                    Assert.That(far, Is.EqualTo(HlOutskirts.SkirtOut).Within(0.01f));
                    // the skirt faces up: its triangles wind clockwise seen from above (Unity's front face)
                    for (int t = 0; t < skirt.Length; t += 3)
                        Assert.That(Vector3.Cross(v[skirt[t + 1]] - v[skirt[t]], v[skirt[t + 2]] - v[skirt[t]]).y, Is.GreaterThan(0f), "skirt triangle faces up");
                    // every card face winds toward its normal
                    for (int t = 0; t < cards.Length; t += 3)
                        Assert.That(Vector3.Dot(Vector3.Cross(v[cards[t + 1]] - v[cards[t]], v[cards[t + 2]] - v[cards[t]]), n[cards[t]]), Is.GreaterThan(0f), "card face toward its normal");
                }
            }
            finally { Object.DestroyImmediate(m); }
        }

        // Look pass 2026-11-21 (tech-artist): the slabs' window ribbons, on the face toward the city, each run with a scheduled lit roll
        // (HlInkLit _KitWin: lit while the roll is under 0.16 of 254 by day and 0.60 at night), so the edge is lit at night and mostly dark by day.
        [Test]
        public void Windows_FaceTheCity_OnTheKitSchedule_AndSwitchOff()
        {
            var m = new Mesh();
            try
            {
                HlOutskirts.Fill(m, W, D, 1f, 4242, false);
                var v = m.vertices; var n = m.normals; var c = m.colors32; var wins = m.GetTriangles(2);
                Assert.That(wins.Length / 3, Is.GreaterThan(800), "a real window grid on the near slabs");
                var hue = HlOutskirts.WinHue; int day = 0, night = 0, runs = 0;
                var centre = new Vector3(W * 0.5f, 0f, D * 0.5f);
                for (int t = 0; t < wins.Length; t += 3)
                {
                    int i = wins[t];
                    var to = centre - v[i]; to.y = 0f;
                    Assert.That(Vector3.Dot(n[i], to), Is.GreaterThan(0f), $"window {v[i]} faces the city");
                    Assert.That(Vector3.Dot(Vector3.Cross(v[wins[t + 1]] - v[i], v[wins[t + 2]] - v[i]), n[i]), Is.GreaterThan(0f), "winds toward its normal");
                    float ox = Mathf.Max(Mathf.Max(-v[i].x, v[i].x - W), 0f), oz = Mathf.Max(Mathf.Max(-v[i].z, v[i].z - D), 0f);
                    Assert.That(Mathf.Max(ox, oz), Is.GreaterThanOrEqualTo(HlOutskirts.Ring1In - HlOutskirts.WinProud - 0.01f), "outside the grid, on a card");
                    Assert.That(c[i].r, Is.EqualTo(hue.r)); Assert.That(c[i].g, Is.EqualTo(hue.g)); Assert.That(c[i].b, Is.EqualTo(hue.b));
                    Assert.That(c[i].a, Is.LessThan(HlLook.KitAlwaysLit), "every run on the schedule, none always lit");
                    if (t % 6 == 0) { runs++; if (HlLook.KitWindowOn(c[i].a, 0f) > 0.5f) day++; if (HlLook.KitWindowOn(c[i].a, 1f) > 0.5f) night++; }
                }
                float dayShare = day / (float)runs, nightShare = night / (float)runs;
                Debug.Log($"outskirts windows: {runs} runs, {dayShare:P0} lit by day, {nightShare:P0} at night");
                Assert.That(dayShare, Is.InRange(0.04f, 0.18f), "by day about one run in ten");
                Assert.That(nightShare, Is.InRange(0.26f, 0.48f), "at night about a third (the rest dark offices)");
                Assert.That(nightShare, Is.GreaterThan(dayShare * 2.5f), "lit at night, not by day");
                HlOutskirts.Windows = false;
                HlOutskirts.Fill(m, W, D, 1f, 4242, false);
                Assert.That(m.GetTriangles(2).Length, Is.EqualTo(0), "the A/B: no ribbons");
            }
            finally { Object.DestroyImmediate(m); HlOutskirts.Windows = true; }
        }

        // Industrial scale slice A (tech-artist, fix pass 2026-11-21; reviewer round 1 should-fix 3, playtest broken 1: a slab stood inside the
        // hero tower's base and the stack). With the heroes drawn no card box overlaps a hero footprint plus KeepOutMargin, and ring 1's north
        // cards stop at NorthCap so the heroes lead; with them off the layout is what it was.
        static List<Rect> CardBoxes(Mesh m)
        {
            var v = m.vertices; var c = m.GetTriangles(1); var l = new List<Rect>();
            for (int t = 0; t + 29 < c.Length; t += 30)   // a card box: a top and four sides, 10 triangles in order
            {
                float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, top = float.MinValue;
                for (int k = 0; k < 30; k++) { var p = v[c[t + k]]; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); top = Mathf.Max(top, p.y); }
                l.Add(Rect.MinMaxRect(x0, z0, x1, z1)); tops.Add(top);
            }
            return l;
        }
        static readonly List<float> tops = new List<float>();

        static bool Overlaps(Rect a, Rect b) => a.xMax > b.xMin && a.xMin < b.xMax && a.yMax > b.yMin && a.yMin < b.yMax;

        [Test]
        public void WithTheHeroes_NoCardStandsInAHeroFootprintPlus20m_AndRing1NorthStopsAt60m()
        {
            var m = new Mesh();
            try
            {
                var keep = HlOutskirts.KeepOutRects();
                Assert.AreEqual(FoundryHeroes.Footprints().Length, keep.Length, "a keep-out per hero footprint and cable corridor (slice A three, slice B the plant, slice C the works, slice D the far quay)");
                Assert.AreEqual(FoundryHeroes.SliceAFootprints().Length + FoundryHeroes.PlantFootprints().Length + FoundryHeroes.CableCorridors().Length + FoundryHeroes.FurnaceFootprints().Length + FoundryHeroes.BayFootprints().Length + FoundryHeroes.WaterFootprints().Length, keep.Length, "slice C's sight corridor is no keep-out (it caps cards); slice D adds its far quay and the water");
                Assert.AreEqual(20f, HlOutskirts.KeepOutMargin);
                // each slice past its own edge (reviewer round 1, should fix 4): A, B and the cable corridors north, C's works west
                foreach (var f in FoundryHeroes.SliceAFootprints()) Assert.GreaterOrEqual(f.yMin, D + FoundryHeroes.MinPastEdge - 0.01f, $"slice A footprint {f} past the north edge");
                foreach (var f in FoundryHeroes.PlantFootprints()) Assert.GreaterOrEqual(f.yMin, D + FoundryHeroes.MinPastEdge - 0.01f, $"slice B footprint {f} past the north edge");
                foreach (var f in FoundryHeroes.CableCorridors()) Assert.GreaterOrEqual(f.yMin, D + FoundryHeroes.MinPastEdge - 0.01f, $"cable corridor {f} past the north edge");
                foreach (var f in FoundryHeroes.FurnaceFootprints()) Assert.LessOrEqual(f.xMax, -FoundryHeroes.MinPastEdge + 0.01f, $"slice C footprint {f} past the west edge");
                foreach (var f in FoundryHeroes.FurnaceSightCorridors()) Assert.LessOrEqual(f.xMax, -FoundryHeroes.MinPastEdge + 0.01f, $"slice C's corridor {f} past the west edge");
                foreach (var f in FoundryHeroes.BayFootprints()) Assert.GreaterOrEqual(f.xMin, W + FoundryHeroes.MinPastEdge - 0.01f, $"slice D footprint {f} past the east edge (the water x {W}-{W + FoundryHeroes.MinPastEdge} between)");
                foreach (var f in FoundryHeroes.WaterFootprints()) { Assert.AreEqual(W, f.xMin, 0.01f, "the water from the east edge"); Assert.AreEqual(W + FoundryHeroes.MinPastEdge, f.xMax, 0.01f, "to the far quay"); }
                int clashesOff = 0;
                foreach (int seed in new[] { 1, 7, 42, 4242, 9001 })
                {
                    tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, false);
                    foreach (var b in CardBoxes(m)) foreach (var k in keep) if (Overlaps(b, k)) clashesOff++;
                    tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, true);
                    var boxes = CardBoxes(m);
                    for (int i = 0; i < boxes.Count; i++)
                    {
                        foreach (var k in keep) Assert.IsFalse(Overlaps(boxes[i], k), $"seed {seed}: card {boxes[i]} inside a hero keep-out {k}");
                        bool ring1North = boxes[i].yMin >= D + HlOutskirts.Ring1In - 0.01f && boxes[i].yMax <= D + HlOutskirts.Ring1Out + 0.01f && boxes[i].xMin >= -HlOutskirts.Ring1Out && boxes[i].xMax <= W + HlOutskirts.Ring1Out;
                        if (ring1North) Assert.That(tops[i] - 1f, Is.LessThanOrEqualTo(HlOutskirts.NorthCap + 0.01f), $"seed {seed}: ring 1 north card {boxes[i]} at {tops[i] - 1f:0} m");
                    }
                    // the window ribbons go with their card
                    var v = m.vertices; var wn = m.GetTriangles(2);
                    foreach (int i in wn) foreach (var k in keep) Assert.IsFalse(k.Contains(new Vector2(v[i].x, v[i].z)), $"seed {seed}: a window ribbon in a keep-out");
                }
                Assert.Greater(clashesOff, 0, "without the keep-out the rings do clash with the heroes (the test bites)");
                // heroes off: the layout as before the keep-out
                Mesh a = new Mesh(), b2 = new Mesh();
                try { HlOutskirts.Fill(a, W, D, 1f, 4242, false); HlOutskirts.Fill(b2, W, D, 1f, 4242, false, false); CollectionAssert.AreEqual(a.vertices, b2.vertices); }
                finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b2); }
                // the switch HlOutskirts reads is the heroes' own
                FoundryHeroes.On = true; LookProfile.Kit = true; LookProfile.Heroes = true; Assert.IsTrue(HlOutskirts.HeroesShown);
                LookProfile.Heroes = false; Assert.IsFalse(HlOutskirts.HeroesShown);
                LookProfile.Heroes = true; LookProfile.Kit = false; Assert.IsFalse(HlOutskirts.HeroesShown);
            }
            finally { Object.DestroyImmediate(m); LookProfile.Heroes = true; FoundryHeroes.On = true; }
        }

        // Industrial scale slice B (tech-artist, fix pass 2026-11-21; playtest orbit and r2match: cards as tall as the dome crowded the fence).
        // With the heroes drawn, a card within PlantHalo of the plant's fence stops at PlantHaloCap; no card moves (only heights drop, and a
        // stepped top may go); with the halo off the cards there do stand taller (the test bites). Logs the seed 4242 triangle counts for the
        // sign-off of the WinProud keep-out grow (reviewer round 1, should fix 7).
        [Test]
        public void WithTheHeroes_CardsNearThePlantsFence_StopUnderTheDomesBand_AndNoCardMoves()
        {
            var m = new Mesh(); var halo = HlOutskirts.PlantHaloRect();
            try
            {
                Assert.Less(HlOutskirts.PlantHaloCap, FoundryHeroes.DomeBandY, "under the dome's band");
                int capped = 0, tallerOff = 0;
                foreach (int seed in new[] { 1, 7, 42, 4242, 9001 })
                {
                    HlOutskirts.PlantHaloOn = false; tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, true);
                    var off = CardBoxes(m); var offTops = new List<float>(tops);
                    for (int i = 0; i < off.Count; i++) if (Overlaps(off[i], halo) && offTops[i] - 1f > HlOutskirts.PlantHaloCap + 0.01f) tallerOff++;
                    HlOutskirts.PlantHaloOn = true; tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, true);
                    var on = CardBoxes(m);
                    for (int i = 0; i < on.Count; i++)
                    {
                        if (Overlaps(on[i], halo)) { capped++; Assert.That(tops[i] - 1f, Is.LessThanOrEqualTo(HlOutskirts.PlantHaloCap + 0.01f), $"seed {seed}: card {on[i]} by the plant at {tops[i] - 1f:0} m"); }
                        bool found = false;
                        foreach (var r in off) if (Mathf.Abs(r.xMin - on[i].xMin) < 0.01f && Mathf.Abs(r.xMax - on[i].xMax) < 0.01f && Mathf.Abs(r.yMin - on[i].yMin) < 0.01f && Mathf.Abs(r.yMax - on[i].yMax) < 0.01f) { found = true; break; }
                        Assert.IsTrue(found, $"seed {seed}: card {on[i]} is not where the halo-off layout has one (a card moved)");
                    }
                }
                Assert.Greater(capped, 0, "cards stand by the plant"); Assert.Greater(tallerOff, 0, "and without the halo some stand taller (the test bites)");
                // the sign-off log: seed 4242, heroes on, the keep-out grow at 0 (before slice B's WinProud touch) and at WinProud, the halo off and on
                float grow = HlOutskirts.KeepOutGrow;
                try
                {
                    HlOutskirts.KeepOutGrow = 0f; HlOutskirts.PlantHaloOn = false; int g0 = HlOutskirts.Fill(m, W, D, 1f, 4242, false, true);
                    HlOutskirts.KeepOutGrow = HlOutskirts.WinProud; int g1 = HlOutskirts.Fill(m, W, D, 1f, 4242, false, true);
                    HlOutskirts.PlantHaloOn = true; int g2 = HlOutskirts.Fill(m, W, D, 1f, 4242, false, true);
                    int heroesOff = HlOutskirts.Fill(m, W, D, 1f, 4242, false, false);
                    Debug.Log($"outskirts seed 4242 triangles: heroes off {heroesOff}; heroes on, grow 0 {g0}, grow WinProud {g1}, plus the plant halo {g2}");
                    Assert.LessOrEqual(g2, HlOutskirts.MaxTris);
                }
                finally { HlOutskirts.KeepOutGrow = grow; }
            }
            finally { Object.DestroyImmediate(m); HlOutskirts.PlantHaloOn = true; }
        }

        // Industrial scale slice C fix pass (tech-artist, 2026-11-21; capture set: the north-west cards out-scaled the furnace from the west
        // road, and the old clear corridor left a flat field before the works). With the heroes drawn, a card in the works' halo stops at
        // WorksHaloCap and one in the sight corridor at CorridorCap; the corridor keeps cards (no clearing); no card moves; with the halo off
        // the cards there stand taller (the test bites). The caps sit under the works: the halo's under the stove tops and the gas plant's
        // scrubbers, the corridor's under the cast house walls.
        [Test]
        public void WithTheHeroes_CardsByTheFurnaceWorks_StandUnderThem_TheCorridorKeepsLowCards_AndNoCardMoves()
        {
            var m = new Mesh(); var halo = FoundryHeroes.FurnaceHalo(); var corr = FoundryHeroes.FurnaceSightCorridors();
            try
            {
                Assert.Less(HlOutskirts.WorksHaloCap, FoundryHeroes.StoveTop, "the halo's cards under the stove tops");
                Assert.Less(HlOutskirts.WorksHaloCap, FoundryHeroes.ScrubTop, "and under the scrubbers");
                Assert.Less(HlOutskirts.CorridorCap, FoundryHeroes.CastH + FoundryHeroes.CastMonH, "the corridor's under the cast house monitor");
                Assert.Less(HlOutskirts.CorridorCap, HlOutskirts.WorksHaloCap);
                int inHalo = 0, inCorr = 0, tallerOff = 0;
                foreach (int seed in new[] { 1, 7, 42, 4242, 9001 })
                {
                    HlOutskirts.WorksHaloOn = false; tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, true);
                    var off = CardBoxes(m); var offTops = new List<float>(tops);
                    for (int i = 0; i < off.Count; i++) if (Overlaps(off[i], halo) && offTops[i] - 1f > HlOutskirts.WorksHaloCap + 0.01f) tallerOff++;
                    HlOutskirts.WorksHaloOn = true; tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, true);
                    var on = CardBoxes(m);
                    for (int i = 0; i < on.Count; i++)
                    {
                        bool c = false; foreach (var r in corr) if (Overlaps(on[i], r)) c = true;
                        if (c) { inCorr++; Assert.That(tops[i] - 1f, Is.LessThanOrEqualTo(HlOutskirts.CorridorCap + 0.01f), $"seed {seed}: corridor card {on[i]} at {tops[i] - 1f:0} m"); }
                        else if (Overlaps(on[i], halo)) { inHalo++; Assert.That(tops[i] - 1f, Is.LessThanOrEqualTo(HlOutskirts.WorksHaloCap + 0.01f), $"seed {seed}: halo card {on[i]} at {tops[i] - 1f:0} m"); }
                        bool found = false;
                        foreach (var r in off) if (Mathf.Abs(r.xMin - on[i].xMin) < 0.01f && Mathf.Abs(r.xMax - on[i].xMax) < 0.01f && Mathf.Abs(r.yMin - on[i].yMin) < 0.01f && Mathf.Abs(r.yMax - on[i].yMax) < 0.01f) { found = true; break; }
                        Assert.IsTrue(found, $"seed {seed}: card {on[i]} is not where the halo-off layout has one (a card moved)");
                    }
                }
                Assert.Greater(inHalo, 0, "cards stand round the works"); Assert.Greater(inCorr, 0, "and low cards stand in the corridor (no empty field)");
                Assert.Greater(tallerOff, 0, "without the halo some stand taller (the test bites)");
                HlOutskirts.WorksHaloOn = true; int t4242 = HlOutskirts.Fill(m, W, D, 1f, 4242, false, true);
                Debug.Log($"outskirts seed 4242, heroes on with the works halo: {t4242} triangles; {inHalo} halo and {inCorr} corridor cards over 5 seeds");
                Assert.LessOrEqual(t4242, HlOutskirts.MaxTris);
            }
            finally { Object.DestroyImmediate(m); HlOutskirts.WorksHaloOn = true; }
        }

        // slice C fix pass: the painted sky skyline drops behind the works (west) only on the Foundry with the heroes drawn, and the A/B
        [Test]
        public void TheSkyBehindTheWorks_Dips_OnlyOnTheFoundryWithTheHeroes()
        {
            try
            {
                var v = HlOutskirts.SkyDip(true, true);
                Assert.AreEqual(-Mathf.PI * 0.5f, v.x, 1e-5f, "west (atan2(x, z) of -x)");
                Assert.That(v.y, Is.InRange(30f * Mathf.Deg2Rad, 60f * Mathf.Deg2Rad), "the sector covers the works from every west street");
                Assert.That(v.z, Is.InRange(0.2f, 0.5f), "low roofs, not a gap");
                // the works' bearings from the four K25 points sit inside the sector's full-dip core (0.6 of its half width)
                foreach (var feet in new[] { new Vector2(130, 260), new Vector2(130, 400), new Vector2(140, 305), new Vector2(144, 340) })
                    foreach (var w3 in new[] { FoundryHeroes.Top(HeroPart.Furnace), FoundryHeroes.Top(HeroPart.Chimney), FoundryHeroes.WorksW(new Vector3(FoundryHeroes.StoveX, 0f, FoundryHeroes.StoveZs[2])) })
                    {
                        var t = new Vector2(w3.x, w3.z);
                        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(t.x - feet.x, t.y - feet.y) * Mathf.Rad2Deg, v.x * Mathf.Rad2Deg)), v.y * 0.6f * Mathf.Rad2Deg, $"{t} from {feet}");
                    }
                Assert.AreEqual(Vector4.zero, HlOutskirts.SkyDip(false, true), "off the Foundry: none");
                // grow pass: the plant's and the bay's sectors, the same form; each hero's bearing from its street points in the full-dip core
                var n = HlOutskirts.SkyDipPlant(true, true); var e = HlOutskirts.SkyDipBay(true, true);
                // each part from its own street points (slice B's: the pair from 140 and 260, the compound from 260, 384 and 416)
                var towers = new[] { FoundryHeroes.Top(HeroPart.PlantTowerA), FoundryHeroes.Top(HeroPart.PlantTowerB) };
                var compound = new[] { FoundryHeroes.Top(HeroPart.Dome), FoundryHeroes.PlantW(new Vector3(FoundryHeroes.HallX0, 0f, FoundryHeroes.HallZ0)), FoundryHeroes.PlantW(new Vector3(FoundryHeroes.HallX1, 0f, FoundryHeroes.HallZ0)) };
                foreach (var (feet, set) in new[] { (new Vector2(140, 305), towers), (new Vector2(260, 305), towers), (new Vector2(260, 305), compound), (new Vector2(384, 305), compound), (new Vector2(416, 305), compound) })
                    foreach (var w3 in set)
                        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(w3.x - feet.x, w3.z - feet.y) * Mathf.Rad2Deg, n.x * Mathf.Rad2Deg)), n.y * 0.6f * Mathf.Rad2Deg, $"plant {w3} from {feet}");
                foreach (var feet in new[] { new Vector2(480, 184), new Vector2(552, 184), new Vector2(552, 104) })
                    foreach (var w3 in new[] { FoundryHeroes.BayP(0f, -FoundryHeroes.BayW * 0.5f, 0f), FoundryHeroes.BayP(0f, FoundryHeroes.BayW * 0.5f, 0f), FoundryHeroes.BayP(FoundryHeroes.BayL, -FoundryHeroes.BayW * 0.5f, 0f), FoundryHeroes.BayP(FoundryHeroes.BayL, FoundryHeroes.BayW * 0.5f, 0f) })
                        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(w3.x - feet.x, w3.z - feet.y) * Mathf.Rad2Deg, e.x * Mathf.Rad2Deg)), e.y * 0.6f * Mathf.Rad2Deg, $"bay corner {w3} from {feet}");
                Assert.AreEqual(n.z, v.z); Assert.AreEqual(e.z, v.z);
                Assert.AreEqual(Vector4.zero, HlOutskirts.SkyDipPlant(true, false)); Assert.AreEqual(Vector4.zero, HlOutskirts.SkyDipBay(false, true));
                HlOutskirts.PlantHaloOn = false; HlOutskirts.BayHaloOn = false;
                Assert.AreEqual(Vector4.zero, HlOutskirts.SkyDipPlant(true, true)); Assert.AreEqual(Vector4.zero, HlOutskirts.SkyDipBay(true, true));
                HlOutskirts.PlantHaloOn = true; HlOutskirts.BayHaloOn = true;
                Assert.AreEqual(Vector4.zero, HlOutskirts.SkyDip(true, false), "heroes off: none");
                HlOutskirts.WorksHaloOn = false; Assert.AreEqual(Vector4.zero, HlOutskirts.SkyDip(true, true), "the A/B");
                var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInkOutline.shader");
                StringAssert.Contains("float4 _HlSkyDip;", src);
                StringAssert.Contains("hF *= dip; hN *= dip; hM *= dip;", src);
                StringAssert.Contains("float4 _HlSkyDipN, _HlSkyDipE;", src);
                StringAssert.Contains("dip *= HlSkyDipK(az, _HlSkyDipN) * HlSkyDipK(az, _HlSkyDipE);", src);
            }
            finally { HlOutskirts.WorksHaloOn = true; HlOutskirts.PlantHaloOn = true; HlOutskirts.BayHaloOn = true; }
        }

        // the high orbit's seam (playtest s7, broken 2): the skirt is the district's own street colour
        [Test]
        public void TheSkirt_IsTheStreetsColour()
        {
            var go = new GameObject("fog"); var o = go.AddComponent<HlOutskirts>();
            try
            {
                o.Init(null, null);
                var street = HlOutskirts.StreetGround(Band.Civic);
                Assert.AreEqual(Hardlight.Runtime.DistrictView.StreetColour(Band.Civic), street);
                Assert.AreNotEqual(HlOutskirts.GroundColour, street, "not the old darker plain");
                o.BuildFor(W, D, 1f, 4242, false, true, street);
                var ground = o.Root.GetComponent<MeshRenderer>().sharedMaterials[0];
                var got = ground.GetColor("_BaseColor");
                Assert.That(got.r, Is.EqualTo(street.r).Within(1e-3f)); Assert.That(got.g, Is.EqualTo(street.g).Within(1e-3f)); Assert.That(got.b, Is.EqualTo(street.b).Within(1e-3f));
            }
            finally
            {
                if (o.Root != null) { var mr = o.Root.GetComponent<MeshRenderer>(); foreach (var mat in mr.sharedMaterials) if (mat != null) Object.DestroyImmediate(mat); Object.DestroyImmediate(o.Root.GetComponent<MeshFilter>().sharedMesh); }
                Object.DestroyImmediate(go);
            }
        }

        // Grow pass (tech-artist, 2026-11-21; slice D owed, and the B and C heroes grown under the relaxed K25): from each hero's street points
        // (the 6 m eye) no outskirts card that shares a hero's azimuth span stands higher on screen than that hero's top; the bay's halo caps
        // its cards at BayHaloCap (no card moves: only heights drop); no card stands in the water (its keep-out); with the bay halo off a
        // card there stands taller (the test bites).
        static readonly (string name, Vector2 feet, HeroPart[] parts)[] HeroEyes =
        {
            ("north 140", new Vector2(140, 305), new[] { HeroPart.PlantTowerA, HeroPart.PlantTowerB }),
            ("north 260", new Vector2(260, 305), new[] { HeroPart.PlantTowerA, HeroPart.PlantTowerB, HeroPart.Dome, HeroPart.TurbineHall }),
            ("north 384", new Vector2(384, 305), new[] { HeroPart.Dome, HeroPart.TurbineHall }),
            ("north 416", new Vector2(416, 305), new[] { HeroPart.Dome, HeroPart.TurbineHall }),
            ("west road 260", new Vector2(130, 260), new[] { HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney }),
            ("west road 400", new Vector2(130, 400), new[] { HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney }),
            ("smelter yard", new Vector2(144, 340), new[] { HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney }),
            ("stop 8", new Vector2(480, 184), new[] { HeroPart.AssemblyBay }),
        };

        [Test]
        public void WithTheHeroes_NoCardOutTopsAHeroFromItsStreets_TheBaysHaloCapsItsCards_NoneInTheWater_AndNoCardMoves()
        {
            var m = new Mesh(); var halo = FoundryHeroes.BayHalo();
            var hm = FoundryHeroes.Build((ink, tone, x) => new Color32(ink, (byte)tone, 0, 255), new Color32(255, 154, 46, 255), true, Vector2.zero, Vector2.one);
            try
            {
                Assert.Less(HlOutskirts.BayHaloCap, FoundryHeroes.BayEave, "the bay's cards under its eaves");
                var water = FoundryHeroes.WaterFootprints()[0];
                int capped = 0, tallerOff = 0, checkedCards = 0; float tightest = 99f; string tightAt = ""; var outTops = new List<string>();
                foreach (int seed in new[] { 1, 7, 42, 4242, 9001 })
                {
                    HlOutskirts.BayHaloOn = false; tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, true);
                    var off = CardBoxes(m); var offTops = new List<float>(tops);
                    for (int i = 0; i < off.Count; i++) if (Overlaps(off[i], halo) && offTops[i] - 1f > HlOutskirts.BayHaloCap + 0.01f) tallerOff++;
                    HlOutskirts.BayHaloOn = true; tops.Clear(); HlOutskirts.Fill(m, W, D, 1f, seed, false, true);
                    var on = CardBoxes(m); var onTops = new List<float>(tops);
                    for (int i = 0; i < on.Count; i++)
                    {
                        Assert.IsFalse(Overlaps(on[i], water), $"seed {seed}: card {on[i]} in the water");
                        if (Overlaps(on[i], halo)) { capped++; Assert.That(onTops[i] - 1f, Is.LessThanOrEqualTo(HlOutskirts.BayHaloCap + 0.01f), $"seed {seed}: card {on[i]} by the bay at {onTops[i] - 1f:0} m"); }
                        bool found = false;
                        foreach (var r in off) if (Mathf.Abs(r.xMin - on[i].xMin) < 0.01f && Mathf.Abs(r.xMax - on[i].xMax) < 0.01f && Mathf.Abs(r.yMin - on[i].yMin) < 0.01f && Mathf.Abs(r.yMax - on[i].yMax) < 0.01f) { found = true; break; }
                        Assert.IsTrue(found, $"seed {seed}: card {on[i]} is not where the halo-off layout has one (a card moved)");
                    }
                    // no card out-tops a hero it shares an azimuth with, from the hero's street points
                    foreach (var (name, feet, parts) in HeroEyes)
                    {
                        var eye = new Vector3(feet.x + 0.5f, 7f, feet.y + 0.5f);
                        float El(Vector3 p) => Mathf.Atan2(p.y - eye.y, new Vector2(p.x - eye.x, p.z - eye.z).magnitude) * Mathf.Rad2Deg;
                        foreach (var hp in parts)
                        {
                            var c = FoundryHeroes.Top(hp); float b0 = Mathf.Atan2(c.x - eye.x, c.z - eye.z) * Mathf.Rad2Deg, a0 = 999f, a1 = -999f, top = -99f;
                            for (int v = hm.V0[(int)hp]; v < hm.V1[(int)hp]; v++)
                            {
                                var p = hm.V[v]; float a = Mathf.DeltaAngle(b0, Mathf.Atan2(p.x - eye.x, p.z - eye.z) * Mathf.Rad2Deg);
                                a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); top = Mathf.Max(top, El(p));
                            }
                            for (int i = 0; i < on.Count; i++)
                            {
                                var r = on[i]; float ca0 = 999f, ca1 = -999f, ct = -99f;
                                foreach (var q in new[] { new Vector3(r.xMin, onTops[i], r.yMin), new Vector3(r.xMax, onTops[i], r.yMin), new Vector3(r.xMin, onTops[i], r.yMax), new Vector3(r.xMax, onTops[i], r.yMax) })
                                { float a = Mathf.DeltaAngle(b0, Mathf.Atan2(q.x - eye.x, q.z - eye.z) * Mathf.Rad2Deg); ca0 = Mathf.Min(ca0, a); ca1 = Mathf.Max(ca1, a); ct = Mathf.Max(ct, El(q)); }
                                var cc = r.center; if (Mathf.Abs(Mathf.DeltaAngle(b0, Mathf.Atan2(cc.x - eye.x, cc.y - eye.z) * Mathf.Rad2Deg)) > 90f) continue;   // behind the eye
                                if (ca1 < a0 || ca0 > a1) continue;
                                checkedCards++;
                                if (top - ct < tightest) { tightest = top - ct; tightAt = $"{hp} from {name} vs card {r} at {onTops[i] - 1f:0} m (seed {seed})"; }
                                if (ct >= top) outTops.Add($"seed {seed}: card {r} ({onTops[i] - 1f:0} m) out-tops {hp} from {name}: {ct:0.0} over {top:0.0} deg");
                            }
                        }
                    }
                }
                Assert.IsEmpty(outTops, string.Join("\n", outTops.GetRange(0, Mathf.Min(20, outTops.Count))));
                Assert.Greater(capped, 0, "cards stand by the bay"); Assert.Greater(tallerOff, 0, "and without the halo some stand taller (the test bites)");
                Debug.Log($"outskirts vs heroes: {checkedCards} card-hero pairs share an azimuth over 5 seeds; tightest {tightest:0.0} deg under the hero ({tightAt}); {capped} bay-halo cards");
            }
            finally { Object.DestroyImmediate(m); HlOutskirts.BayHaloOn = true; }
        }

        // the high orbit's sky (playtest s7: "a ring of skyline buildings hangs upside down across the sky", over a pale gap above the far
        // ground): the painted skyline sinks as the camera rises (HlFogRules.SkyDrop, HlInkOutline _HlHighFog.w), so its foot stays under
        // the skirt's horizon; nothing moves at eye height
        [Test]
        public void TheSkySkyline_SinksWithTheCameraHeight_SoItsFootStaysUnderTheFarGround()
        {
            Assert.AreEqual(0f, HlFogRules.SkyDrop(6f)); Assert.AreEqual(0f, HlFogRules.SkyDrop(HlFogRules.SkyDropFrom)); Assert.AreEqual(0f, HlFogRules.SkyDrop(float.NaN));
            const float foot = -0.05f;   // HlInkOutline: the bands start at el -0.05
            foreach (float camH in new[] { 40f, 80f, 120f, 175f, 260f })
            {
                // the farthest skirt edge from a camera over the grid's south edge: grid depth plus SkirtOut
                float far = D + HlOutskirts.SkirtOut + 100f, horizon = -camH / far;
                Assert.That(foot - HlFogRules.SkyDrop(camH), Is.LessThan(horizon), $"camera {camH} m: the skyline's foot under the skirt's horizon (no pale gap)");
            }
            var outline = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInkOutline.shader");
            StringAssert.Contains("float el = dir.y + _HlHighFog.w;", outline, "the sky skyline reads the drop");
        }

        // photo mode hides the see-through lens (playtest broken 4): the stipple cone is off while HlPhoto.On
        [Test]
        public void PhotoMode_TurnsTheSeeThroughLensOff()
        {
            Assert.AreEqual(1f, HlLook.FadeGlobal(true, false, 0.18f, 4.5f).x);
            Assert.AreEqual(0f, HlLook.FadeGlobal(true, true, 0.18f, 4.5f).x, "photo on: no lens");
            Assert.AreEqual(0f, HlLook.FadeGlobal(false, false, 0.18f, 4.5f).x);
            Assert.AreEqual(new Vector4(1f, 0.18f, 4.5f, 0f), HlLook.FadeGlobal(true, false, 0.18f, 4.5f));
        }

        // the near-lens fade (kr0 2026-12-09, mech map guide 3.1): clutter within 3 m of the lens stipples out, fully at 1.2 m; off in photo mode
        [Test]
        public void TheNearLensFade_IsOnByDefault_AndOffInPhotoMode()
        {
            Assert.AreEqual(new Vector4(1f, 3f, 1.2f, 0f), HlLook.NearGlobal(true, false, HlLook.NearFadeFrom, HlLook.NearFadeTo));
            Assert.AreEqual(Vector4.zero, HlLook.NearGlobal(true, true, 3f, 1.2f), "photo on: no fade");
            Assert.AreEqual(Vector4.zero, HlLook.NearGlobal(false, false, 3f, 1.2f));
            Assert.AreEqual(Vector4.zero, HlLook.NearGlobal(true, false, 1f, 2f), "from must be farther than to");
            var ink = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlInk.hlsl");
            StringAssert.Contains("float roof = max(HlRoof(ws), HlNearLens(ws));", ink, "every clip pass reads the near fade");
        }

        [Test]
        public void Layout_IsAPureFunctionOfTheSeed()
        {
            Mesh a = new Mesh(), b = new Mesh();
            try
            {
                HlOutskirts.Fill(a, W, D, 1f, 4242, false); HlOutskirts.Fill(b, W, D, 1f, 4242, false);
                CollectionAssert.AreEqual(a.vertices, b.vertices, "both co-op machines draw the same skyline");
                HlOutskirts.Fill(b, W, D, 1f, 4243, false);
                CollectionAssert.AreNotEqual(a.vertices, b.vertices, "another seed, another skyline");
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        [Test]
        public void Built_HasNoCollider_NoShadow_ThreeMaterials_InTheFacadeKind()
        {
            var go = new GameObject("fog"); var o = go.AddComponent<HlOutskirts>();
            try
            {
                o.Init(null, null);
                o.BuildFor(W, D, 1f, 4242, false);
                var root = o.Root;
                Assert.That(root, Is.Not.Null); Assert.That(o.Mesh, Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty, "no collider: nothing to walk or shoot");
                var mr = root.GetComponent<MeshRenderer>();
                Assert.That(mr.sharedMaterials.Length, Is.EqualTo(HlOutskirts.Draws));
                Assert.That(mr.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off)); Assert.That(mr.receiveShadows, Is.False);
                var cards = mr.sharedMaterials[1];
                Assert.That(cards, Is.Not.Null, "Hardlight/InkLit resolves");
                Assert.That(cards.shader.name, Is.EqualTo("Hardlight/InkLit"), "the ink look: lines, wash, fog");
                Assert.That(cards.GetFloat("_FacadeKind"), Is.EqualTo(HlOutskirts.FacadeKind), "the far facade kind");
                Assert.That(cards.GetFloat("_SeeThrough"), Is.EqualTo(0f));
                Assert.That(mr.sharedMaterials[0].GetFloat("_FacadeKind"), Is.EqualTo(0f), "the skirt is plain ground");
                var wins = mr.sharedMaterials[2];
                Assert.That(wins.GetFloat("_KitWin"), Is.EqualTo(1f), "the ribbons on the kit's night schedule");
                Assert.That(wins.GetFloat("_EmissionFromVertex"), Is.EqualTo(1f)); Assert.That(wins.GetFloat("_SeeThrough"), Is.EqualTo(0f));
                Assert.That(wins.shaderKeywords, Is.Empty, "no keyword, no variant");
                Assert.That(cards.shaderKeywords, Is.Empty, "no keyword, no variant");
                // no raid: LateUpdate hides it (op 2 only)
                var t = typeof(HlOutskirts).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                t.Invoke(o, null);
                Assert.That(root.activeSelf, Is.False, "no Foundry raid: no outskirts");
            }
            finally
            {
                if (o.Root != null) { var mr = o.Root.GetComponent<MeshRenderer>(); foreach (var mat in mr.sharedMaterials) if (mat != null) Object.DestroyImmediate(mat); }
                if (o.Root != null && o.Root.GetComponent<MeshFilter>().sharedMesh != null) Object.DestroyImmediate(o.Root.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(go);
            }
        }
    }
}
