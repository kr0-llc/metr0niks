using Metr0niks.Micro;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Metr0niks.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Metr0niks.ArtBoards.Tests
{
    public class ArtBoardTests
    {
        static List<Part> Sphere5m() => new List<Part>
        {
            // a 0.8 m sphere on the 1.6 m mech is a 5 m sphere on the 10 m mech
            new Part { Shape = Shape.Sphere, Mode = Mode.Add, Center = Vector3.zero, Size = Vector3.one * 5f, Rot = Quaternion.identity, Rgb = 0xFFFFFF },
        };

        // A 5 m sphere centred on a lattice corner holds exactly the voxel centres within 2.5 m of it. The expected
        // counts are the same ratios as before the rescale (the sphere and the voxel both grew 6.25 times), and within
        // 5 percent of the sphere's volume.
        [TestCase(1.25f, 32)]
        [TestCase(.625f, 280)]
        [TestCase(.3125f, 2176)]
        public void MechSphereVoxelizesToExpectedCountAtEachVoxelSize(float voxel, int expected)
        {
            var m = Voxelizer.Build(Sphere5m(), voxel);
            Assert.AreEqual(expected, m.CountSolid());
            float analytic = 4f / 3f * Mathf.PI * 2.5f * 2.5f * 2.5f / (voxel * voxel * voxel);
            Assert.That(Mathf.Abs(m.CountSolid() - analytic) / analytic, Is.LessThan(.05f), "close to the sphere's volume");
        }

        // Board D's 1 m voxel is too coarse for a volume check (56 against 65.4 is 14 percent off): the exact count is the
        // test. The 64 centres in the 4 m cube minus the 8 corners (|x|,|y|,|z| all 1.5 m) lie within 2.5 m.
        [Test]
        public void MechSphereVoxelizesToExactly56VoxelsOnBoardD()
        {
            Assert.AreEqual(56, Voxelizer.Build(Sphere5m(), 1f).CountSolid());
        }

        // Four styles, and the voxels to a 10 m mech are the plan's 8, 32, 16 and 10: the same ratios as before.
        [Test]
        public void StylesUseThePlannedVoxelSizes()
        {
            Assert.AreEqual(6.25f, BoardSubjects.MechHeight / BoardSubjects.SimMechHeight, 1e-5f);
            Assert.AreEqual(4, BoardStyle.All.Length);
            var voxels = BoardStyle.All.Select(s => s.MechVoxels).ToArray();
            CollectionAssert.AreEqual(new[] { 8, 32, 16, 10 }, voxels);
            Assert.IsTrue(BoardStyle.All[3].Proto);
            Assert.AreEqual(1.25f, BoardStyle.All[0].Voxel); Assert.AreEqual(.3125f, BoardStyle.All[1].Voxel);
            Assert.AreEqual(.625f, BoardStyle.All[2].Voxel); Assert.AreEqual(1f, BoardStyle.All[3].Voxel);
        }

        static IEnumerable<Subject> AllSubjects(BoardStyle s)
        {
            yield return BoardSubjects.Hero(s);
            foreach (var e in BoardSubjects.Enemies(s)) yield return e;
            foreach (var b in BoardSubjects.Buildings(s)) yield return b;
            yield return BoardSubjects.Roof(s, BoardSubjects.PerchHeight);
            yield return BoardSubjects.Ground(s, 20, 20, 1);
            yield return BoardSubjects.Ground(s, 20, 20, 1, true);
        }

        // Every Add part used at a style's voxel size writes at least one voxel, so nothing silently vanishes. Board D's
        // subjects are hand-placed on its 1 m cells, so they are checked at D's voxel only.
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void EverySubjectBuildsWithNoEmptyPart(int style)
        {
            var st = BoardStyle.All[style];
            foreach (var subj in AllSubjects(st))
            {
                var counts = new int[subj.Parts.Count];
                var m = Voxelizer.Build(subj.Parts, st.Voxel, counts);
                Assert.That(m.CountSolid(), Is.GreaterThan(0), $"{subj.Id} at {st.Voxel} m");
                for (int i = 0; i < subj.Parts.Count; i++)
                    if (subj.Parts[i].Mode == Mode.Add && subj.Parts[i].UsedAt(st.Voxel))
                        Assert.That(counts[i], Is.GreaterThan(0), $"{subj.Id} part {i} ({subj.Parts[i].Shape}) is empty at {st.Voxel} m");
            }
        }

        static float Top(Subject s, float voxel)
        {
            var m = Voxelizer.Build(s.Parts, voxel, null, null, p => (p.Flags & PartFlags.Holo) == 0 && (p.Flags & PartFlags.Tag) == 0);
            float top = 0;
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
                if (m.Get(x, y, z) != 0) top = Mathf.Max(top, (m.Origin.y + y + 1) * m.Size);
            return top;
        }

        // Tim-o matches the canon frame: the minigun is on his right arm (+X, the viewer's left in hero-v1),
        // the pile-bunker spike on his left (-X), and the reactor pack rises behind him. He is 10 m tall now.
        [Test]
        public void TimOMinigunRightSpikeLeftPackBehind()
        {
            var t = BoardSubjects.TimO();
            Part spike = default; bool found = false;
            foreach (var p in t.Parts) if (p.Shape == Shape.Cone && p.Rgb == BoardSubjects.Spike) { spike = p; found = true; }
            Assert.IsTrue(found, "spike");
            Assert.Less(spike.Center.x, 0, "spike on his left (-X)");
            int barrels = 0;
            foreach (var p in t.Parts) if (p.Rgb == BoardSubjects.GunDark && p.Shape == Shape.Cylinder && p.Center.x > 1.9f) barrels++;
            Assert.Greater(barrels, 0, "minigun barrels on his right (+X)");
            Assert.That(Top(t, .3125f), Is.InRange(9.7f, 10.7f), "about 10 m tall");
        }

        // Grime Micro in the game paints rig parts with MicroPaint, a lean copy of the board's style B pass: the two stay equal.
        [Test]
        public void MicroPaintEqualsBoardPaintForStyleB()
        {
            var b = BoardStyle.All[1];
            var parts = BoardSubjects.TimO().Parts;
            var board = Voxelizer.Build(parts, b.Voxel);
            var game = Voxelizer.Build(parts, b.Voxel);
            StyleFx.Apply(board, b, Faction.Crew, false);
            MicroPaint.Apply(game, b.GrimeHeight);
            Assert.AreEqual(board.Cells.Length, game.Cells.Length);
            CollectionAssert.AreEqual(board.Cells, game.Cells, "every voxel painted the same");
        }

        // Greedy meshing merges a flat-coloured box into six quads and keeps every face.
        [Test]
        public void GreedyMeshMergesAFlatBox()
        {
            var parts = new List<Part> { new Part { Shape = Shape.Box, Mode = Mode.Add, Center = new Vector3(.5f, .5f, .5f), Size = Vector3.one, Rot = Quaternion.identity, Rgb = 0x808080 } };
            var m = Voxelizer.Build(parts, .1f);
            Assert.AreEqual(1000, m.CountSolid());
            Assert.AreEqual(6, VoxelMesher.Mesh(m, false).Quads);
        }

        // The style pass is deterministic and the 8-colour palette only ever returns palette colours.
        [Test]
        public void StreetBlockPaletteHasEightColours()
        {
            var seen = new HashSet<uint>();
            var m = Voxelizer.Build(BoardSubjects.TimO().Parts, BoardStyle.All[0].Voxel);
            StyleFx.Apply(m, BoardStyle.All[0], Faction.Crew, false);
            foreach (var c in m.Cells) if (c != 0 && VoxelModel.GlowOf(c) == 0) seen.Add(VoxelModel.Rgb(c));
            foreach (var c in seen) CollectionAssert.Contains(BoardStyle.Eight, c);
        }

        // Board A's hand-placed Tim-o: the minigun barrels at +X (his right, the viewer's left in hero-v1), the
        // spike at -X, both up at forearm height and pointing forward, never down beside the legs. Metres, at 10 m.
        [Test]
        public void StreetBlockTimOWeaponSidesReadAboveTheLegs()
        {
            var m = Voxelizer.Build(BoardSubjects.TimO().Parts, BoardStyle.All[0].Voxel);
            int gun = 0, spike = 0;
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                uint c = m.Get(x, y, z);
                if (c == 0) continue;
                var p = m.CellCenter(x, y, z);
                uint rgb = VoxelModel.Rgb(c);
                if (rgb == BoardSubjects.GunDark) { gun++; Assert.Greater(p.x, 2.5f, "minigun on his right"); Assert.Greater(p.y, 2.5f, "minigun above the shins"); Assert.Greater(p.z, 1.25f, "barrel forward"); }
                if (rgb == BoardSubjects.Spike) { spike++; Assert.Less(p.x, -2.5f, "spike on his left"); Assert.Greater(p.y, 2.5f, "spike above the shins"); Assert.Greater(p.z, 2.5f, "spike tip forward"); }
                if (p.y < 3.7f && Mathf.Abs(p.x) > 2.5f) Assert.Fail($"an arm reaches down beside the legs at {p}");
            }
            Assert.Greater(gun, 0); Assert.Greater(spike, 0);
        }

        // The insets match the Prototype's game camera: its size is read from GameRunner (a sim number, 1.6 m mech), and
        // the pitch and yaw mirrored here match the rotation GameRunner sets. The zoom is scaled by 6.25 for the 10 m mech.
        [Test]
        public void InsetCameraMatchesGameRunnerWithZoomScaled()
        {
            var go = new GameObject("game runner probe"); go.SetActive(false);
            float size = go.AddComponent<Metr0niks.GameRunner>().CameraSize;
            Object.DestroyImmediate(go);
            Assert.AreEqual(size, ArtBoardRunner.GameOrthoSize);
            var src = File.ReadAllText("Assets/Legacy/Metr0niks/Runtime/GameRunner.cs");
            var m = Regex.Match(src, @"cam\.transform\.rotation = Quaternion\.Euler\((\d+), (\d+), 0\)");
            Assert.IsTrue(m.Success, "GameRunner still sets the camera rotation inline");
            Assert.AreEqual(ArtBoardRunner.GamePitch, float.Parse(m.Groups[1].Value));
            Assert.AreEqual(ArtBoardRunner.GameYaw, float.Parse(m.Groups[2].Value));
            // the inset camera for a 240 px panel shows 240 / 11.5 m of height; computed here from GameRunner's size alone
            float expectedHalfHeight = 240f / 2f * (2 * size * 6.25f) / 1080f;
            Assert.AreEqual(expectedHalfHeight, ArtBoardRunner.InsetOrthoSize(240), 1e-3f, "the inset's orthographic size is the game's, zoomed out 6.25 times");
            Assert.AreEqual(11.52f, ArtBoardRunner.InsetPxPerMetre, .01f, "11.5 px per metre at 1080p");
        }

        // Each enemy keeps its Tune.cs height against the mech: sim height / 1.6 m of the 10 m mech. Voxels quantise the
        // height to the nearest step, so the allowance is half a voxel plus 10 cm (0.7 m on A, 0.4 m on C, 0.26 m on B).
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void EnemyHeightRatioToTheMechMatchesTune(int style)
        {
            var st = BoardStyle.All[style];
            var t = new Tune();
            var want = new Dictionary<string, float>
            {
                ["Patrol bot"] = t.BotHeight, ["Heavy loader"] = t.LoaderHeight, ["Bounty sniper"] = t.SniperHeight,
                ["Scuttler"] = t.ScuttlerHeight, ["Bulwark"] = t.BulwarkHeight,
            };
            float allowance = st.Voxel / 2 + .1f;
            foreach (var e in BoardSubjects.Enemies(st))
            {
                float target = want[e.Name] / t.Height * BoardSubjects.MechHeight;
                float top = Top(e, st.Voxel);
                Assert.AreEqual(target, e.Nominal, .06f, "the label height is Tune.cs's");
                Assert.That(Mathf.Abs(top - target), Is.LessThanOrEqualTo(allowance), $"{e.Name} on board {st.Letter}: {top} m against {target} m");
            }
        }

        static bool HasColour(Subject s, uint rgb) => s.Parts.Any(p => p.Rgb == rgb && p.Mode == Mode.Add);

        // Board D's hero is the prototype Brawler, not Tim-o: no cream eye ring, none of his salmon or sage, and it has the
        // spike (minigun at +X, spike at -X, both forward of the body) and the cyan visor and reactor.
        [Test]
        public void ProtoHeroIsTheBrawlerNotTimO()
        {
            var d = BoardStyle.All[3];
            var hero = BoardSubjects.Hero(d);
            Assert.AreEqual("Brawler", hero.Name);
            foreach (var tim in new[] { BoardSubjects.Cream, BoardSubjects.Salmon, BoardSubjects.Sage, BoardSubjects.Lens })
                Assert.IsFalse(hero.Parts.Any(p => p.Rgb == tim), $"no Tim-o colour {tim:X6}");
            Assert.IsFalse(hero.Parts.Any(p => p.Shape == Shape.Cylinder || p.Shape == Shape.Sphere), "no round shapes: slabs only");
            Assert.IsTrue(hero.Parts.Any(p => p.Rgb == BoardSubjects.P1.Orange), "orange shoulder panels");
            Assert.IsTrue(hero.Parts.Any(p => p.Rgb == BoardSubjects.P1.Cyan && p.Mode == Mode.Paint), "cyan visor");
            Assert.AreEqual(10f, Top(hero, d.Voxel), "10 voxels tall");
            // the spike: light steel cells at -X forward of the arm that taper (fewer cells per slice toward the tip); the
            // minigun: a barrel cluster at +X that does not
            var m = Voxelizer.Build(hero.Parts, d.Voxel);
            var spike = new SortedDictionary<int, int>(); var gun = new SortedDictionary<int, int>();
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                var c = m.Get(x, y, z); if (c == 0 || VoxelModel.Rgb(c) != BoardSubjects.P1.Steel) continue;
                var p = m.CellCenter(x, y, z);
                int slice = Mathf.FloorToInt(p.z);
                if (p.x < -2f && p.z > 3.5f) spike[slice] = (spike.ContainsKey(slice) ? spike[slice] : 0) + 1;
                if (p.x > 2f && p.z > 3.5f) gun[slice] = (gun.ContainsKey(slice) ? gun[slice] : 0) + 1;
            }
            var sp = spike.Values.ToArray();
            Assert.GreaterOrEqual(sp.Length, 2, "the spike runs forward over at least two slices");
            for (int i = 1; i < sp.Length; i++) Assert.Less(sp[i], sp[i - 1], "the spike tapers: fewer cells toward the tip");
            Assert.AreEqual(1, sp[sp.Length - 1], "ending in one tip cell");
            var gn = gun.Values.ToArray();
            Assert.GreaterOrEqual(gn.Length, 2, "the barrels run forward");
            Assert.IsTrue(gn.All(c => c >= 2), "a 2 x 2 barrel cluster, not a taper");
        }

        // Board D draws from its own 12 colours: every voxel of every D subject is one of them (windows and lights are
        // the same colour with a glow). Ground tiles are scenery and not counted.
        [Test]
        public void ProtoSubjectsUseOnlyThe12Colours()
        {
            var d = BoardStyle.All[3];
            Assert.AreEqual(12, BoardStyle.PaletteD.Distinct().Count());
            foreach (var s in AllSubjects(d).Where(x => x.Kind != SubjectKind.Ground))
            {
                var m = Voxelizer.Build(s.Parts, d.Voxel);
                StyleFx.Apply(m, d, s.Faction, false);
                foreach (var c in m.Cells) if (c != 0) CollectionAssert.Contains(BoardStyle.PaletteD, VoxelModel.Rgb(c), $"{s.Id}");
            }
        }

        // Board D is flat: none of the per-voxel treatments, no AO, bloom, fog or gloss, and no hologram parts.
        [Test]
        public void ProtoStyleIsFlat()
        {
            var d = BoardStyle.All[3];
            Assert.IsFalse(d.Noise || d.Chips || d.Grime || d.Tags || d.AO || d.EdgeGlow || d.Holo || d.Palette8);
            Assert.AreEqual(0, d.Bloom); Assert.AreEqual(0, d.Gloss); Assert.AreEqual(0, d.AOStrength); Assert.AreEqual(0, d.FogAmount);
            var before = Voxelizer.Build(BoardSubjects.BrawlerP1().Parts, d.Voxel);
            var after = Voxelizer.Build(BoardSubjects.BrawlerP1().Parts, d.Voxel);
            StyleFx.Apply(after, d, Faction.Crew, false);
            CollectionAssert.AreEqual(before.Cells, after.Cells, "the D style pass changes nothing");
        }

        // Buildings are in real metres on one rule: floors 3.5 m, tenement 9 floors (about 32 m), glass tower about 60 m,
        // a mech walks under the transit deck (12 m clear), container 2.6 x 12 m, substation 8 m, billboard 18 m.
        static Bounds PartBounds(Subject s, System.Func<Part, bool> pick)
        {
            Bounds? b = null;
            foreach (var p in s.Parts)
            {
                if (p.Mode != Mode.Add || !pick(p)) continue;
                var h = p.Size * .5f;
                for (int i = 0; i < 8; i++)
                {
                    var c = p.Center + p.Rot * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                    if (b == null) b = new Bounds(c, Vector3.zero); else { var bb = b.Value; bb.Encapsulate(c); b = bb; }
                }
            }
            return b.Value;
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void BuildingsFollowOneScaleRule(int style)
        {
            var st = BoardStyle.All[style];
            var by = BoardSubjects.Buildings(st).ToDictionary(x => x.Id);
            Bool(PartBounds(by["tenement"], p => p.Size.y > 20).max.y, 31f, 34f, "tenement body, nine floors");
            Bool(PartBounds(by["glass-tower"], p => (p.Flags & PartFlags.Holo) == 0).max.y, 58f, 68f, "glass tower, about 60 m");
            var deck = by["transit-deck"];
            float pillar = deck.Parts.Where(p => p.Size.x < 2 && p.Size.y > 8).Max(p => p.Size.y);
            Assert.AreEqual(12f, pillar, .01f, "12 m under the deck");
            Bool(PartBounds(deck, p => p.Size.x > 15 && p.Size.y > 3 && p.Size.y < 4).size.x, 15.9f, 16.1f, "the tram is 16 m long");
            Bool(PartBounds(deck, p => p.Size.x > 15 && p.Size.y > 3 && p.Size.y < 4).size.y, 3.4f, 3.6f, "and 3.5 m tall");
            var box = by["container-yard"].Parts.First(p => Mathf.Approximately(p.Size.z, 12.2f));
            Assert.AreEqual(2.6f, box.Size.y, .01f); Assert.AreEqual(12.2f, box.Size.z, .01f);
            Bool(PartBounds(by["substation"], p => true).max.y, 7.5f, 9f, "substation tower, 8 m");
            Bool(PartBounds(by["billboard"], p => true).max.y, 17.5f, 18.6f, "billboard frame, 18 m");
        }

        // The label height is the building's own authored height, the same on every board, and the built building
        // reaches it: within 7 percent plus one voxel (the voxel top snaps up), tenement and tower masts included.
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void BuildingHeightsAreOneAuthoredHeightAcrossBoards(int style)
        {
            var st = BoardStyle.All[style];
            var want = new Dictionary<string, float>
            {
                ["tenement"] = 32, ["glass-tower"] = 60, ["transit-deck"] = 20, ["substation"] = 8, ["container-yard"] = 12, ["billboard"] = 18,
                ["town-houses-p1"] = 7, ["tall-block-p1"] = 17, ["shop-p1"] = 7, ["overpass-p1"] = 16, ["crate-stack-p1"] = 6, ["broken-span-p1"] = 15,
            };
            foreach (var b in BoardSubjects.Buildings(st))
            {
                Assert.AreEqual(want[b.Id], b.Nominal, $"{b.Id} label height");
                float top = b.Id == "tenement" ? PartBounds(b, p => p.Size.y > 20).max.y : Top(b, st.Voxel);
                Assert.That(Mathf.Abs(top - b.Nominal), Is.LessThanOrEqualTo(.07f * b.Nominal + st.Voxel), $"{b.Id} on board {st.Letter}: top {top} m against {b.Nominal} m");
            }
        }

        // the corners of every solid cell, moved by offset: what the runner projects from the meshes' vertices
        static IEnumerable<Vector3> SolidPoints(Subject s, float voxel, Vector3 offset, uint? silhouette = null)
        {
            var m = Voxelizer.Build(s.Parts, voxel, null, silhouette, p => (p.Flags & PartFlags.Tag) == 0);
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                if (m.Get(x, y, z) == 0) continue;
                var c = m.CellCenter(x, y, z) + offset;
                for (int k = 0; k < 8; k++) yield return c + new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1) * (voxel * .5f);
            }
        }

        static Bounds ModelBounds(Subject s, float voxel, uint? silhouette = null)
        {
            var m = Voxelizer.Build(s.Parts, voxel, null, silhouette, p => (p.Flags & PartFlags.Tag) == 0);
            Bounds? b = null;
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                if (m.Get(x, y, z) == 0) continue;
                var c = new Bounds(m.CellCenter(x, y, z), Vector3.one * voxel);
                if (b == null) b = c; else { var bb = b.Value; bb.Encapsulate(c); b = bb; }
            }
            return b.Value;
        }

        // The layout rules, checked on the real buildings: one px per metre across the row (the runner builds every panel
        // from the one RowScale value), the scale is large enough to read (4 px/m on A to C, 10.5 on D), every panel is wide
        // enough for its label and the panels fill the row, the tallest content fits each panel, and the 10 m silhouette
        // stands beside every building. The runner's LabelReport (no label overflows its box) needs Play mode and stays a
        // runtime check; it is empty on all four boards.
        [TestCase(0, 4f)] [TestCase(1, 4f)] [TestCase(2, 4f)] [TestCase(3, 10.5f)]
        public void BuildingRowSharesOneScaleWithATenMetreSilhouetteInEachPanel(int style, float minPxPerMetre)
        {
            var st = BoardStyle.All[style];
            var hero = BoardSubjects.Hero(st);
            var sil = ModelBounds(hero, st.Voxel, 0x8FA3B8);
            Assert.AreEqual(10f, sil.size.y, .7f, "the silhouette is a 10 m mech");
            var blds = BoardSubjects.Buildings(st);
            int n = blds.Length;
            var sw = new float[n]; var sh = new float[n]; var minW = Enumerable.Repeat(260f, n).ToArray();
            for (int i = 0; i < n; i++)
            {
                var b = ModelBounds(blds[i], st.Voxel);
                var at = ArtBoardRunner.SilhouettePos(b);
                var span = ArtBoardRunner.RowSpan(SolidPoints(blds[i], st.Voxel, Vector3.zero).Concat(SolidPoints(hero, st.Voxel, at, 0x8FA3B8)));
                sw[i] = span.x; sh[i] = span.y;
                Assert.Greater(span.x, ArtBoardRunner.RowSpan(SolidPoints(blds[i], st.Voxel, Vector3.zero)).x - .01f, $"{blds[i].Id}: the silhouette is in the panel");
            }
            float ppm = ArtBoardRunner.RowScale(sw, sh, minW, 1872, 342, out var widths);
            string dims = "widths " + string.Join(",", sw.Select(v => v.ToString("0.0")).ToArray()) + " heights " + string.Join(",", sh.Select(v => v.ToString("0.0")).ToArray());
            Assert.GreaterOrEqual(ppm, minPxPerMetre, "board " + st.Letter + ": shared scale; span " + dims);
            float total = ArtBoardRunner.RowGap * (n - 1);
            for (int i = 0; i < n; i++)
            {
                total += widths[i];
                Assert.GreaterOrEqual(widths[i], 260f, $"{blds[i].Id}: wide enough for its label");
                Assert.LessOrEqual(sh[i] * ppm, 342 * .85f + .1f, $"{blds[i].Id}: fits the panel's height at the shared scale");
            }
            Assert.AreEqual(1872f, total, .5f, "the panels fill the row");
        }

        static void Bool(float v, float lo, float hi, string what) => Assert.That(v, Is.InRange(lo, hi), what);

        // Board D's six buildings are the prototype's: houses, a tall block, a shop with an awning, an overpass on grey
        // pillars with yellow rails, a crate stack and a broken span; the overpass leaves 12 m for a mech to walk under.
        [Test]
        public void ProtoBuildingsAreThePrototypesSix()
        {
            var d = BoardStyle.All[3];
            var names = BoardSubjects.Buildings(d).Select(b => b.Name).ToArray();
            CollectionAssert.AreEqual(new[] { "Town houses", "Tall block", "Shop with awning", "Overpass", "Crate stack", "Broken span" }, names);
            var over = BoardSubjects.OverpassP1();
            Assert.IsTrue(HasColour(over, BoardSubjects.P1.Yellow) && HasColour(over, BoardSubjects.P1.Concrete), "yellow rails on grey pillars");
            var m = Voxelizer.Build(over.Parts, d.Voxel);
            // under the deck nothing solid below 12 m except the grey pillars and their cross beams
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                var c = m.Get(x, y, z);
                if (c == 0) continue;
                var p = m.CellCenter(x, y, z);
                if (p.y < 12f && VoxelModel.Rgb(c) != BoardSubjects.P1.Concrete) Assert.Fail($"something blocks the way under the span at {p}");
            }
            // and the gap between the two pillar groups is wide enough for a 7 m mech
            var open = 0;
            for (int x = 0; x < m.W; x++)
            {
                bool clear = true;
                for (int z = 0; z < m.D && clear; z++) for (int y = 0; y < m.H && clear; y++) if (m.Get(x, y, z) != 0 && m.CellCenter(x, y, z).y < 12f) clear = false;
                if (clear && m.CellCenter(x, 0, 0).x > -5f && m.CellCenter(x, 0, 0).x < 4f) open++;
            }
            Assert.GreaterOrEqual(open, 7, "a 7 m wide mech fits between the pillars");
        }
    }
}
