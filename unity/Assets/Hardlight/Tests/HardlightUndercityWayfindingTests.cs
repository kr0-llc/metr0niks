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
    // Undercity ads takeover, slice 3a (kr0 2026-12-07: wayfinding plates yes, "name only real places on the map, with arrows"; avenue boards "keep it mixed and logical"; QA: first-time
    // players walk the x440 street into a dead end instead of east to the Uplink). Engine-free (sim tier): the map's plates, places, route cue and building factions, read from
    // undercity.json through UndercityAdSites and UndercityWayPlan. The compose script (tools/maps/undercity_compose.py) states the same rules and asserts them before it writes.
    public class HardlightUndercityWayfindingTests
    {
        static MapSpec Spec => AuthoredMap.LoadCached("undercity");
        static List<AdSite> All => UndercityAdSites.Read(Spec);
        static List<AdSite> Signs => UndercityAdSites.Signs(All);
        static List<WayPlace> Places => UndercityWayPlan.Places(Spec);
        static WayPlace PlaceOf(string id) { Assert.IsTrue(UndercityWayPlan.TryPlace(Places, id, out var p), "place " + id); return p; }

        // ---- plates: a real place, 250 m or less, an arrow within 30 degrees
        [Test] public void EveryPlateNamesAPlaceOnTheMapWithin250MetresAndItsWordIsThePlacesWord()
        {
            Assert.GreaterOrEqual(Signs.Count, 12);
            foreach (var s in Signs)
            {
                var p = PlaceOf(s.Place);
                Assert.AreEqual(p.Word, s.Word, s.Id + " names its place's word");
                Assert.LessOrEqual(UndercityWayPlan.Distance(s, p), UndercityWayPlan.Range, s.Id + " to " + p.Id);
            }
        }

        [Test] public void EveryPlatesArrowPointsWithin30DegreesOfItsPlace()
        {
            foreach (var s in Signs)
                Assert.LessOrEqual(UndercityWayPlan.ArrowError(s, PlaceOf(s.Place)), UndercityWayPlan.Arc, s.Id + " " + s.Word + " " + s.Arrow);
        }

        [Test] public void ThePlatesUseTheThreeArrowsAndTheDiagonalsWhereTheOrthogonalIsOff()
        {
            var seen = new HashSet<string>(); foreach (var s in Signs) seen.Add(s.Arrow);
            foreach (var a in new[] { "L", "R", "U" }) CollectionAssert.Contains(seen, a);
            foreach (var a in seen) CollectionAssert.Contains(new[] { "L", "R", "U", "UL", "UR", "DL", "DR" }, a);
            foreach (var s in Signs) if (s.Arrow.Length == 1) Assert.LessOrEqual(UndercityWayPlan.ArrowError(s, PlaceOf(s.Place)), 25.5f, s.Id + ": an orthogonal arrow is within 25 degrees, else the plate takes a diagonal");
        }

        [Test] public void EveryPlaceIsAMarkTheMapAlreadyHas()
        {
            var lm = new Dictionary<string, (int x, int z)>(); foreach (var m in Spec.Landmarks) lm[m.Kind] = (m.X, m.Z);
            var rl = new Dictionary<string, (int x, int z)>(); foreach (var r in Spec.Relays) rl[r.Id] = (r.X, r.Z);
            var terminal = lm["terminal"];
            Assert.GreaterOrEqual(Places.Count, 5);
            foreach (var p in Places)
            {
                var parts = p.Src.Split(':'); (int x, int z) at;
                switch (parts[0])
                {
                    case "landmark": at = lm[parts[1]]; break;
                    case "relay": at = rl[parts[1]]; break;
                    case "band": Assert.AreEqual("podium", parts[1]); at = (Spec.Bands[3], terminal.z); break;
                    default: throw new Exception("place " + p.Id + ": unknown src " + p.Src);
                }
                Assert.AreEqual(at, (p.X, p.Z), p.Id + " stands on its " + p.Src);
            }
        }

        [Test] public void NoPlateNamesAPlaceTheMapLacks()
        {
            string[] gone = { "METRO", "HOSPITAL", "STATION", "CLINIC", "AVENUE", "EXIT" };
            foreach (var s in Signs) CollectionAssert.DoesNotContain(gone, s.Word, s.Id);
        }

        static string FontText => File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Hardlight/Runtime/Resources/Undercity/sign-words.json"));

        [Test] public void EveryPlatesWordIsInTheFontWithItsChineseLine()
        {
            string font = FontText;
            foreach (var p in Places) StringAssert.Contains("\"en\":\"" + p.Word + "\"", font, p.Id);
            foreach (string zh in new[] { "平台", "上行鏈路", "天橋", "天台", "大廈", "市場" }) StringAssert.Contains(zh, font);
        }

        // ---- the Uplink dead end: a plate and a floor cue lead east from the megablocks relay
        [Test] public void AnUplinkPlateNearTheMegablocksRelayPointsEastToTheUplink()
        {
            var relay = PlaceOf("blocks"); var uplink = PlaceOf("uplink"); bool found = false;
            foreach (var s in Signs)
            {
                if (s.Place != "uplink") continue;
                if (Math.Abs(s.X - relay.X) > 40 || Math.Abs(s.Z - relay.Z) > 40) continue;
                found = true; UndercityWayPlan.ArrowDir(s.Dir, s.Arrow, out float ax, out _);
                Assert.Greater(ax, 0f, s.Id + ": its arrow points east (+x)");
                Assert.LessOrEqual(UndercityWayPlan.ArrowError(s, uplink), UndercityWayPlan.Arc);
            }
            Assert.IsTrue(found, "an UPLINK plate within 40 m of the relay at (450, 300)");
        }

        [Test] public void ARouteCueRunsEastAlongTheStreetFromTheRelayTowardTheUplink()
        {
            var relay = PlaceOf("blocks"); var uplink = PlaceOf("uplink"); var cues = UndercityWayPlan.Cues(Spec);
            Assert.GreaterOrEqual(cues.Count, 1);
            var c = cues.Find(q => q.Place == "uplink"); Assert.IsNotNull(c.Id, "an Uplink cue");
            Assert.AreEqual(0, c.Dir, "east, +x"); Assert.Greater(c.Len, 20);
            Assert.LessOrEqual(Math.Abs(c.X - relay.X), 30, "it starts at the relay"); Assert.LessOrEqual(Math.Abs(c.Z - relay.Z), 30);
            Assert.LessOrEqual(UndercityWayPlan.CueError(c, uplink), UndercityWayPlan.CueArc);
            int street = -1; foreach (int z in new[] { 87, 195, 301, 408 }) if (c.Z >= z && c.Z < z + 20) street = z;
            Assert.AreNotEqual(-1, street, "it lies in one of the east-west streets (z 87, 195, 301, 408)");
        }

        [Test] public void EachEastWestStreetThatReachesTheUplinkHasAnUplinkPlateAndACue()
        {
            foreach (string street in new[] { "z195", "z301", "z408" })
            {
                bool plate = false; foreach (var s in Signs) if (s.Place == "uplink" && s.Street == street) plate = true;
                Assert.IsTrue(plate, street + " has an UPLINK plate");
                bool cue = false; foreach (var c in UndercityWayPlan.Cues(Spec)) if (c.Place == "uplink" && c.Dir == 0 && c.Z >= int.Parse(street.Substring(1)) && c.Z < int.Parse(street.Substring(1)) + 20) cue = true;
                Assert.IsTrue(cue, street + " has an eastward cue");
            }
        }

        static District district; static District D => district ??= new District(4, new List<HlEvent>());

        [Test] public void EveryCueLiesOnOpenStreetFloorAtFloorHeightForItsWholeLength()
        {
            var g = D.Grid;
            foreach (var c in UndercityWayPlan.Cues(Spec))
                for (int t = 0; t <= c.Len; t++)
                    for (int dz = -3; dz <= 3; dz++)
                    {
                        int x = c.X + UndercityAdSites.DX[c.Dir] * t, z = c.Z + dz;
                        Assert.AreNotEqual(0, g.Get(x, c.Y - 1, z), c.Id + " has floor under (" + x + "," + z + ")");
                        for (int y = c.Y; y < c.Y + 4; y++) Assert.AreEqual(0, g.Get(x, y, z), c.Id + " is open over (" + x + "," + z + ")");
                    }
        }

        [Test] public void NoPlateStandsInTheRoomOfAnAdSite()
        {
            var rooms = UndercityAdSites.Boxes(All);
            foreach (var s in Signs)
            {
                float x0 = s.X - UndercityAdSites.SignW * 0.5f, x1 = s.X + UndercityAdSites.SignW * 0.5f, y0 = s.Y, y1 = s.Y + UndercityAdSites.SignH, z0 = s.Z - 0.1f, z1 = s.Z + 1.1f;
                if (UndercityAdSites.DX[s.Dir] != 0) { x0 = s.X - 0.1f; x1 = s.X + 1.1f; z0 = s.Z - UndercityAdSites.SignW * 0.5f; z1 = s.Z + UndercityAdSites.SignW * 0.5f; }
                foreach (var r in rooms)
                    Assert.IsFalse(x0 < r[3] && x1 > r[0] && y0 < r[4] && y1 > r[1] && z0 < r[5] && z1 > r[2], s.Id + " stands in an ad site's room");
            }
        }

        [Test] public void AStreetPlateRecordsTheBuildingItHangsOn()
        {
            var kinds = Kinds();
            foreach (var s in Signs) Assert.IsTrue(kinds.ContainsKey(s.Bld ?? ""), s.Id);
            foreach (var s in Signs) if (s.Id.StartsWith("up-")) Assert.IsTrue(s.Bld.StartsWith("mega-") || s.Bld == "podium", s.Id + " hangs on " + s.Bld);
        }

        // ---- factions: each site wears the faction of the building it hangs on
        static Dictionary<string, string> Kinds()
        {
            var d = new Dictionary<string, string>(); foreach (var b in Spec.Ext["buildings"]) d[b.Str("id")] = b.Str("kind"); return d;
        }
        static bool IsSite(in AdSite s) => s.Mount != AdMount.Sign;

        [Test] public void EverySiteWearsTheFactionOfItsBuilding_CivicIsTheStatesAndCommercialTheMegacorps()
        {
            var kinds = Kinds();
            foreach (var s in All)
            {
                if (!IsSite(s)) continue;   // a plate is State street furniture, whatever building it hangs on
                Assert.IsTrue(kinds.TryGetValue(s.Bld ?? "", out string kind), s.Id + " hangs on a named building");
                Assert.AreEqual(kind == "civic" ? "state" : "corp", s.Fac, s.Id + " on " + s.Bld);
            }
        }

        [Test] public void OneBuildingWearsOneFaction()
        {
            var by = new Dictionary<string, string>();
            foreach (var s in All) { if (!IsSite(s)) continue; if (by.TryGetValue(s.Bld, out string f)) Assert.AreEqual(f, s.Fac, s.Id + " on " + s.Bld); else by[s.Bld] = s.Fac; }
        }

        [Test] public void TwoFactionsOnOneWallFaceStand40MetresApart()
        {
            var face = new Dictionary<(int dir, int plane), List<(float at, string fac, string id)>>();
            void Add(int dir, int plane, float at, in AdSite s) { var k = (dir, plane); if (!face.TryGetValue(k, out var l)) face[k] = l = new List<(float, string, string)>(); l.Add((at, s.Fac, s.Id)); }
            foreach (var s in All)
            {
                if (!IsSite(s) || UndercityAdSites.IsMast(s.Mount)) continue;
                if (UndercityAdSites.IsCorner(s.Mount))
                {
                    int sx = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz = (s.Dir == 4 || s.Dir == 6) ? 1 : -1;
                    Add(sz > 0 ? 2 : 3, s.Z, s.X, s); Add(sx > 0 ? 0 : 1, s.X, s.Z, s);   // a corner wraps two faces
                }
                else if (UndercityAdSites.DX[s.Dir] != 0) Add(s.Dir, s.X, s.Z, s); else Add(s.Dir, s.Z, s.X, s);
            }
            foreach (var kv in face)
                for (int i = 0; i < kv.Value.Count; i++)
                    for (int j = i + 1; j < kv.Value.Count; j++)
                        if (kv.Value[i].fac != kv.Value[j].fac)
                            Assert.GreaterOrEqual(Math.Abs(kv.Value[i].at - kv.Value[j].at), UndercityAdSites.FaceFactionGap, kv.Value[i].id + " and " + kv.Value[j].id + " on one face " + kv.Key);
        }

        [Test] public void EachSideOfTheAvenueCarriesBothFactions()
        {
            var west = new HashSet<string>(); var east = new HashSet<string>();
            foreach (var s in All) if (s.Street == "avenue" && IsSite(s)) (s.X < 350 ? west : east).Add(s.Fac);
            CollectionAssert.AreEquivalent(new[] { "state", "corp" }, west, "the west wall");
            CollectionAssert.AreEquivalent(new[] { "state", "corp" }, east, "the east wall");
        }
    }
}
