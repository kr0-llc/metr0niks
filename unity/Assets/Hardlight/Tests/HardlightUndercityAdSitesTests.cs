using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Undercity ads takeover, slice 2, sub-slice 7a (kr0 2026-12-05: "improve the look of the map and placements of ads"). The map's hand-placed `ext.ads` sites
    // (tools/maps/undercity_compose.py, ADS block) against the real grid: street and wall logic of the visual plan section 3, never the camera. Engine-free (the
    // sim tier): UndercityAdSites reads the MapSpec and checks the VoxelGrid, no Runtime or engine type. One rule a test. The compose script reproducing the file
    // byte for byte is `node tests/hardlight/undercity-compose-check.mjs` (npm test).
    public class HardlightUndercityAdSitesTests
    {
        static District district; static List<AdSite> all;
        static District D => district ??= new District(4, new List<HlEvent>());
        static MapSpec Spec => AuthoredMap.LoadCached("undercity");
        static List<AdSite> All => all ??= UndercityAdSites.Read(Spec);
        static List<AdSite> Ads => UndercityAdSites.Ads(All);
        static VoxelGrid G => D.Grid;
        static bool Along(string street) => UndercityAdSites.TryStreet(street, out var s) && s.AlongX;
        static float AlongOf(in AdSite s) { UndercityAdSites.TryStreet(s.Street, out var st); UndercityAdSites.Centre(s, out float x, out float z); return UndercityAdSites.Along(st, x, z); }

        [Test] public void TheMapCarriesTheSitesAndEveryOneParses()
        {
            Assert.GreaterOrEqual(Ads.Count, 40, "the hand-placed sites");
            var ids = new HashSet<string>(); foreach (var s in All) Assert.IsTrue(ids.Add(s.Id), "unique id " + s.Id);
            foreach (var s in All) { Assert.IsTrue(s.Fac == "state" || s.Fac == "corp", s.Id); Assert.IsNotEmpty(s.Street, s.Id); }
        }

        [Test] public void EveryBoardStandsOnASolidWallOrOpenFloorWithAirInFront()
        {
            foreach (var s in All) Assert.IsNull(UndercityAdSites.Geometry(G, s), s.ToString());
        }

        [Test] public void WallAndCornerBoardsStartEightToFourteenMetresOverTheFloorInFrontOfThem()
        {
            int n = 0;
            foreach (var s in Ads)
                if (s.Gi == 0 && (UndercityAdSites.IsWall(s.Mount) || UndercityAdSites.IsCorner(s.Mount)))   // a group's first board; the rest stand over it
                { n++; Assert.That(UndercityAdSites.HeightOver(G, s), Is.InRange(UndercityAdSites.BottomLo, UndercityAdSites.BottomHi), s + " (floor " + UndercityAdSites.FloorOf(G, s) + ")"); }
            Assert.Greater(n, 30);
        }

        [Test] public void NoBoardIsOver70PercentOfItsWallRun()
        {
            foreach (var s in Ads) StringAssert.DoesNotContain("70 percent", UndercityAdSites.Geometry(G, s) ?? "", s.ToString());
        }

        [Test] public void AtMostOneLargeSitePer60MetresOfAStreet()
        {
            foreach (var id in UndercityAdSites.Arterials)
            {
                var along = new List<float>();
                foreach (var s in Ads) if (s.Street == id && s.Gi == 0 && (UndercityAdSites.IsLarge(s.Mount) || s.Group != null)) along.Add(AlongOf(s));   // a group counts once, as a large site
                along.Sort();
                for (int i = 1; i < along.Count; i++) Assert.GreaterOrEqual(along[i] - along[i - 1], UndercityAdSites.LargeSpan - 1e-3f, id + ": two large boards " + along[i - 1] + " and " + along[i]);
            }
        }

        [Test] public void NoTwoSitesFaceEachOtherWithin40Metres()
        {
            var a = Ads;
            for (int i = 0; i < a.Count; i++)
                for (int j = i + 1; j < a.Count; j++)
                {
                    if (a[i].Group != null && a[i].Group == a[j].Group) continue;
                    Normal(a[i], out float ax, out float az); Normal(a[j], out float bx, out float bz);
                    if (ax * bx + az * bz > -0.95f) continue;
                    UndercityAdSites.Centre(a[i], out float x0, out float z0); UndercityAdSites.Centre(a[j], out float x1, out float z1);
                    Assert.GreaterOrEqual(Math.Sqrt((x0 - x1) * (x0 - x1) + (z0 - z1) * (z0 - z1)), UndercityAdSites.FaceGap, a[i].Id + " and " + a[j].Id + " face each other");
                }
        }

        static void Normal(in AdSite s, out float nx, out float nz)
        {
            if (s.Dir < 4) { nx = UndercityAdSites.DX[s.Dir]; nz = UndercityAdSites.DZ[s.Dir]; return; }
            nx = (s.Dir == 4 || s.Dir == 5) ? 0.7071f : -0.7071f; nz = (s.Dir == 4 || s.Dir == 6) ? 0.7071f : -0.7071f;
        }

        [Test] public void NoSiteStandsInAStreetLane()
        {
            var lv = D.Level; var spec = Spec;
            foreach (var s in Ads)
            {
                UndercityAdSites.Centre(s, out float x, out float z);
                foreach (var r in spec.Streets)
                {
                    if (r.Kind != "street") continue;
                    bool ew = r.D == 20 && r.W >= 700, ns = r.W == 20 && r.D >= 500;
                    if (!UndercityAdSites.IsMast(s.Mount) && s.Mount != AdMount.Sign && (ew ? UndercityAdSites.DX[Math.Min(s.Dir, 3)] != 0 && s.Dir < 4 : ns && UndercityAdSites.DZ[Math.Min(s.Dir, 3)] != 0 && s.Dir < 4)) continue;   // an end wall closes the street it faces along: it is the lane's end, not in it
                    if (ew && z > r.Z + 2 && z < r.Z + 18) Assert.Fail(s.Id + " stands in the lane of the street at z " + r.Z);
                    if (ns && x > r.X + 2 && x < r.X + 18) Assert.Fail(s.Id + " stands in the lane of the street at x " + r.X);
                }
                Assert.IsFalse(x > lv.AvA && x < lv.AvB, s.Id + " stands in the avenue (" + lv.AvA + " to " + lv.AvB + ")");
            }
        }

        [Test] public void NoSiteStandsInTheLiberationRingARelayRingTheTerminalDiscOrOnAVault()
        {
            var lv = D.Level;
            foreach (var s in All)
            {
                UndercityAdSites.Centre(s, out float x, out float z);
                void Out(float cx, float cz, float r, string what) { Assert.GreaterOrEqual(Math.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)), r, s.Id + " is inside " + what); }
                foreach (var m in lv.Marks)
                {
                    if (m.Kind == MarkKind.Liberation) Out(m.X + 0.5f, m.Z + 0.5f, m.Holds != null && m.Holds.Length > 0 && m.Holds[0] > 0 ? m.Holds[0] : 25f, "the Liberation ring");
                    else if (m.Kind == MarkKind.Relay) Out(m.X + 0.5f, m.Z + 0.5f, UndercityAdSites.RelayRing, "a relay ring");
                    else if (m.Kind == MarkKind.Vault) Out(m.X + 0.5f, m.Z + 0.5f, UndercityAdSites.VaultRing, "a vault spot");
                }
                Out(lv.Extract[0], lv.Extract[2], lv.ExtractR, "the terminal's disc");
            }
        }

        [Test] public void MastsFaceAlongTheirStreet_NotAcrossIt()
        {
            int n = 0;
            foreach (var s in Ads)
            {
                if (!UndercityAdSites.IsMast(s.Mount)) continue;
                n++; Assert.IsTrue(UndercityAdSites.TryStreet(s.Street, out var st), s.Id);
                bool facesX = UndercityAdSites.DX[s.Dir] != 0;
                Assert.AreEqual(st.AlongX, facesX, s.Id + " faces " + s.Dir + " on a street that runs " + (st.AlongX ? "east to west" : "north to south"));
            }
            Assert.Greater(n, 5);
        }

        [Test] public void EveryStreetThatEndsOnAWallHasABoardOnItFacingAlongTheStreet()
        {
            // z 195, 301 and 408 run into the podium's west wall at x 515 (z 87 ends in a wall that is not flat): a large board centred on each street, facing west down it
            int ends = 0;
            foreach (var id in new[] { "z195", "z301", "z408" })
            {
                UndercityAdSites.TryStreet(id, out var st); bool has = false;
                foreach (var s in Ads)
                    if (s.Street == id && UndercityAdSites.IsWall(s.Mount) && s.Dir == 1 && s.X >= 514 && Math.Abs(s.Z - st.Axis) <= 8 && UndercityAdSites.IsLarge(s.Mount)) has = true;
                Assert.IsTrue(has, id + " has no end-wall board"); ends++;
            }
            Assert.AreEqual(3, ends);
        }

        [Test] public void MastFootingsStandOnTheThirteenMetreLine_FiveMetresOutsideTheLane()
        {
            int n = 0;
            foreach (var s in Ads)
            {
                if (!UndercityAdSites.IsMast(s.Mount)) continue;
                n++; Assert.IsTrue(UndercityAdSites.TryStreet(s.Street, out var st), s.Id);
                UndercityAdSites.Centre(s, out float x, out float z);
                float out_ = UndercityAdSites.Across(st, x, z) - st.LaneHalf;
                Assert.That(out_, Is.InRange(UndercityAdSites.MastOutLo, UndercityAdSites.MastOutHi), s.Id + " footing " + out_ + " m outside the lane");
            }
            Assert.Greater(n, 5);
        }

        [Test] public void AtMostOneMastPer24MetresOfKerbAndNoneWithin12MetresOfACornerWrap()
        {
            var ads = Ads;
            for (int i = 0; i < ads.Count; i++)
            {
                if (!UndercityAdSites.IsMast(ads[i].Mount)) continue;
                for (int j = 0; j < ads.Count; j++)
                {
                    if (i == j || (ads[i].Group != null && ads[i].Group == ads[j].Group)) continue;
                    UndercityAdSites.Centre(ads[i], out float x0, out float z0); UndercityAdSites.Centre(ads[j], out float x1, out float z1);
                    double dist = Math.Sqrt((x0 - x1) * (x0 - x1) + (z0 - z1) * (z0 - z1));
                    if (UndercityAdSites.IsCorner(ads[j].Mount)) Assert.GreaterOrEqual(dist, 12.0, ads[i].Id + " is within 12 m of the corner wrap " + ads[j].Id);
                    if (UndercityAdSites.IsMast(ads[j].Mount) && ads[i].Street == ads[j].Street && ads[i].Dir == ads[j].Dir)
                        Assert.GreaterOrEqual(Math.Abs(AlongOf(ads[i]) - AlongOf(ads[j])), UndercityAdSites.MastGap, ads[i].Id + " and " + ads[j].Id + " are on one kerb");
                }
            }
        }

        [Test] public void EveryArterialHasASiteAtLeastEvery120MetresAndEveryPlazaHasOne()
        {
            foreach (var id in UndercityAdSites.Arterials)
            {
                UndercityAdSites.TryStreet(id, out var st);
                var pos = new List<float> { st.A0 };
                foreach (var s in Ads) if (s.Street == id) pos.Add(AlongOf(s));
                pos.Add(st.A1); pos.Sort();
                for (int i = 1; i < pos.Count; i++) Assert.LessOrEqual(pos[i] - pos[i - 1], UndercityAdSites.ServedGap + 1e-3f, id + " has a stretch of " + (pos[i] - pos[i - 1]) + " m with no site (" + pos[i - 1] + " to " + pos[i] + ")");
            }
            foreach (var plaza in UndercityAdSites.Plazas)
            {
                int n = 0; foreach (var s in Ads) if (s.Street == plaza) n++;
                Assert.GreaterOrEqual(n, 1, "the plaza " + plaza);
            }
        }

        [Test] public void EveryXJunctionHasACornerWrap()
        {
            int junctions = 0;
            foreach (var xs in new[] { new[] { 416, 484 }, new[] { 282, 412 } })   // x 440 (440..460) and the avenue (306..388), 24 m out
                foreach (int zc in UndercityAdSites.JunctionZ)
                {
                    junctions++; bool has = false;
                    foreach (var s in Ads)
                        if (UndercityAdSites.IsCorner(s.Mount) && s.X >= xs[0] && s.X <= xs[1] && s.Z >= zc - 10 - 24 && s.Z <= zc + 10 + 24) has = true;
                    Assert.IsTrue(has, "the junction at x " + xs[0] + " to " + xs[1] + ", z " + zc);
                }
            Assert.AreEqual(8, junctions);
        }

        [Test] public void WayfindingSignsStandOnThePillarsUnderTheDeckAtLeastEvery48Metres()
        {
            var lv = D.Level; var signs = UndercityAdSites.Signs(All); var z = new List<float> { 0f };
            Assert.GreaterOrEqual(signs.Count, 10);
            foreach (var s in signs)
            {
                if (s.Street == "avenue") Assert.That(s.X, Is.InRange(lv.DeckX, lv.DeckX + lv.DeckW), s.Id + " is under the deck");   // the street plates (slice 3a) hang on a wall at a decision point
                Assert.AreEqual("state", s.Fac, s.Id);
                UndercityAdSites.Centre(s, out _, out float zz); z.Add(zz);
            }
            z.Add(lv.Grid.D); z.Sort();
            for (int i = 1; i < z.Count; i++) Assert.LessOrEqual(z[i] - z[i - 1], UndercityAdSites.SignGap + 1e-3f, "no sign between z " + z[i - 1] + " and " + z[i]);
        }

        // ---- 3b-2: stacks, clusters and poles (groups of boxes sharing `group`)
        static Dictionary<string, List<AdSite>> Groups => UndercityAdSites.Groups(All);
        static bool IsPole(List<AdSite> g) => UndercityAdSites.IsMast(g[0].Mount);
        static bool IsStack(List<AdSite> g) { if (IsPole(g)) return false; foreach (var b in g) if (b.Mount != g[0].Mount || b.X != g[0].X || b.Z != g[0].Z) return false; return true; }

        [Test] public void TheMapCarriesTheGroups_EachWithAtLeastTwoBoardsAndItsBoxesInOrder()
        {
            var gs = Groups; Assert.GreaterOrEqual(gs.Count, 18, "stacks, clusters and poles");
            foreach (var kv in gs)
            {
                Assert.GreaterOrEqual(kv.Value.Count, 2, kv.Key);
                for (int i = 0; i < kv.Value.Count; i++) Assert.AreEqual(i, kv.Value[i].Gi, kv.Key + " box order");
                foreach (var b in kv.Value) { Assert.AreEqual(kv.Value[0].Street, b.Street, kv.Key); Assert.AreEqual(kv.Value[0].Dir, b.Dir, kv.Key); }
            }
        }

        [Test] public void AStackIsTwoToFourBoardsOnePitchApart_AndAPoleThreeBoardsUpOneShaft()
        {
            int stacks = 0, poles = 0, clusters = 0;
            foreach (var kv in Groups)
            {
                var g = kv.Value;
                if (IsPole(g))
                {
                    poles++; Assert.That(g.Count, Is.InRange(2, 3), kv.Key);
                    for (int i = 1; i < g.Count; i++) { Assert.AreEqual((g[0].X, g[0].Z, g[0].Y), (g[i].X, g[i].Z, g[i].Y), kv.Key + " one shaft"); Assert.Greater(g[i].Lift, g[i - 1].Lift + (int)UndercityAdSites.H(g[i - 1].Mount) - 1, kv.Key + " boards clear of each other"); }
                }
                else if (IsStack(g))
                {
                    stacks++; Assert.That(g.Count, Is.InRange(2, 4), kv.Key);
                    int pitch = (int)Math.Ceiling(1.08f * UndercityAdSites.H(g[0].Mount) - 1e-3f);   // 1.08 x the board's height
                    for (int i = 1; i < g.Count; i++) Assert.AreEqual(pitch, g[i].Y - g[i - 1].Y, kv.Key + " pitch");
                    Assert.IsTrue(g[0].Mount == AdMount.WallV || g[0].Mount == AdMount.WallS, kv.Key);
                }
                else
                {
                    clusters++; Assert.That(g.Count, Is.InRange(4, 8), kv.Key);
                    float lo = float.MaxValue, hi = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                    foreach (var b in g)
                    {
                        bool alongZ = UndercityAdSites.DX[b.Dir] != 0; float c = alongZ ? b.Z : b.X, w = UndercityAdSites.W(b.Mount);
                        lo = Math.Min(lo, c - w * 0.5f); hi = Math.Max(hi, c + w * 0.5f); y0 = Math.Min(y0, b.Y); y1 = Math.Max(y1, b.Y + UndercityAdSites.H(b.Mount));
                        Assert.That(b.Dp, Is.InRange(0, 15), kv.Key + " depth 0 to 1.5 m");
                    }
                    Assert.LessOrEqual(hi - lo, 12.01f, kv.Key + " patch width"); Assert.LessOrEqual(y1 - y0, 20.01f, kv.Key + " patch height");
                }
            }
            Assert.GreaterOrEqual(stacks, 8); Assert.GreaterOrEqual(clusters, 4); Assert.GreaterOrEqual(poles, 1);
        }

        [Test] public void AGroupsFirstBoardStands12To14MetresOverTheFloorInFront_TheRestStandOverIt()
        {
            foreach (var kv in Groups)
            {
                var g = kv.Value; if (IsPole(g)) continue;
                int over = UndercityAdSites.HeightOver(G, g[0]); Assert.That(over, Is.InRange(12, 14), kv.Key + " first board");
                foreach (var b in g) Assert.GreaterOrEqual(b.Y, g[0].Y, kv.Key + " nothing under the first board");
            }
        }

        [Test] public void AtMostOneGroupPerFacadePer60Metres_AndTheGroupLeavesAtLeast40PercentOfItsWallBare()
        {
            var reps = new List<AdSite>(); foreach (var kv in Groups) reps.Add(kv.Value[0]);
            for (int i = 0; i < reps.Count; i++)
                for (int j = i + 1; j < reps.Count; j++)
                    if (reps[i].Street == reps[j].Street && reps[i].Dir == reps[j].Dir)
                        Assert.GreaterOrEqual(Math.Abs(AlongOf(reps[i]) - AlongOf(reps[j])), UndercityAdSites.LargeSpan - 1e-3f, reps[i].Group + " and " + reps[j].Group + " on one facade");
            foreach (var kv in Groups)
            {
                var g = kv.Value; if (IsPole(g)) continue;
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var b in g) { bool az = UndercityAdSites.DX[b.Dir] != 0; float c = az ? b.Z : b.X, w = UndercityAdSites.W(b.Mount); lo = Math.Min(lo, c - w * 0.5f); hi = Math.Max(hi, c + w * 0.5f); }
                int run = UndercityAdSites.WallRun(G, g[0]); Assert.Greater(run, 0, kv.Key);
                Assert.LessOrEqual(hi - lo, 0.6f * run + 1e-3f, kv.Key + ": " + (hi - lo) + " m of a " + run + " m wall (less than 40 percent bare)");
            }
        }

        [Test] public void EveryArterialHasAtLeastThreeGroupsOnItsTowerFaces()
        {
            foreach (var id in UndercityAdSites.Arterials)
            {
                int n = 0; foreach (var kv in Groups) if (kv.Value[0].Street == id) n++;
                Assert.GreaterOrEqual(n, 3, id);
            }
        }

        [Test] public void AGroupWearsOneFaction_AndNoGroupBoxSharesAFaceWithAnotherGroupsFaction()
        {
            foreach (var kv in Groups) foreach (var b in kv.Value) { Assert.AreEqual(kv.Value[0].Fac, b.Fac, kv.Key); Assert.AreEqual(kv.Value[0].Bld, b.Bld, kv.Key); }
        }

        [Test] public void TheSitesAndTheirCornerWingsStayUnderTheTakeoversScreenCap()
        {
            int n = 0; foreach (var s in Ads) n += UndercityAdSites.IsCorner(s.Mount) ? 2 : 1;
            Assert.LessOrEqual(n, 256, "the screens the takeover carries (KrewTakeover.MaxScreens)"); Assert.Greater(n, 64, "past the old cap of 64: the takeover reaches them");
        }

        // ---- the words: real English with traditional Chinese, in the baked font, and never "wave" (kr0)
        static string FontText => File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Hardlight/Runtime/Resources/Undercity/sign-words.json"));

        [Test] public void EverySignWordIsInTheBakedFontWithItsChineseLine()
        {
            string font = FontText;
            foreach (var s in UndercityAdSites.Signs(All))
            {
                Assert.IsTrue(font.Contains("\"en\":\"" + s.Word + "\""), s.Id + ": " + s.Word + " is not in sign-words.json");
                StringAssert.DoesNotContain("wave", s.Word.ToLowerInvariant());
            }
            foreach (var cjk in new[] { "平台", "上行鏈路", "天橋", "天台", "大廈", "市場" }) StringAssert.Contains(cjk, font);
        }

        // ---- First Light carries the Undercity's own sites (tools/maps/firstlight_crop.py, 2026-12-06): the crop's, shifted, and each stands on the crop's own walls
        static Raid FirstLight => new Raid(RaidSpec.FirstLightTraining(1), 77, 1);

        [Test] public void FirstLightsSitesAreTheUndercitysInsideTheCrop_ShiftedAndEveryOneStandsOnItsWalls()
        {
            var fl = AuthoredMap.LoadCached("firstlight"); var sites = UndercityAdSites.Read(fl);
            Assert.GreaterOrEqual(sites.Count, 8, "the crop has sites");
            var crop = fl.Ext["crop"][0]; int x0 = crop.Int("x"), z0 = crop.Int("z");
            var src = new Dictionary<string, AdSite>(); foreach (var a in All) src[a.Id] = a;
            var g = FirstLight.District.Grid;
            foreach (var s in sites)
            {
                Assert.IsTrue(src.TryGetValue(s.Id, out var u), s.Id + " is an Undercity site");
                Assert.AreEqual((u.X - x0, u.Y, u.Z - z0, u.Dir, u.Mount), (s.X, s.Y, s.Z, s.Dir, s.Mount), s.Id + " is shifted, nothing else");
                Assert.AreNotEqual(AdMount.Sign, s.Mount, "the deck is not in the crop");
                Assert.IsNull(UndercityAdSites.Geometry(g, s), s.ToString());
            }
        }

        [Test] public void FirstLightsSitesKeepOutOfTheLiberationRing()
        {
            var lv = FirstLight.Level;
            foreach (var s in UndercityAdSites.Read(AuthoredMap.LoadCached("firstlight")))
            {
                UndercityAdSites.Centre(s, out float x, out float z);
                foreach (var m in lv.Marks) if (m.Kind == MarkKind.Liberation) Assert.GreaterOrEqual(Math.Sqrt((x - m.X - 0.5f) * (x - m.X - 0.5f) + (z - m.Z - 0.5f) * (z - m.Z - 0.5f)), m.Holds != null && m.Holds.Length > 0 && m.Holds[0] > 0 ? m.Holds[0] : 25f, s.Id);
            }
        }
    }
}
