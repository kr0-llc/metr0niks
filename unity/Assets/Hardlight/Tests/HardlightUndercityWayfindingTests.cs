using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Runtime.Dressing;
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

        // ---- plates: a real place, 250 m or less, an arrow within 45 degrees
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

        [Test] public void EveryPlatesArrowPointsWithin45DegreesOfItsPlace()
        {
            foreach (var s in Signs)
                Assert.LessOrEqual(UndercityWayPlan.ArrowError(s, PlaceOf(s.Place)), UndercityWayPlan.Arc, s.Id + " " + s.Word + " " + s.Arrow);
        }

        [Test] public void ThePlatesUseAllThreeArrows()
        {
            var seen = new HashSet<string>(); foreach (var s in Signs) seen.Add(s.Arrow);
            CollectionAssert.AreEquivalent(new[] { "L", "R", "U" }, seen);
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
            foreach (string zh in new[] { "平台", "上線", "天橋", "天台", "大廈", "市場" }) StringAssert.Contains(zh, font);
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
            Assert.LessOrEqual(UndercityWayPlan.CueError(c, uplink), UndercityWayPlan.Arc);
            int street = -1; foreach (int z in new[] { 87, 195, 301, 408 }) if (c.Z >= z && c.Z < z + 20) street = z;
            Assert.AreNotEqual(-1, street, "it lies in one of the east-west streets (z 87, 195, 301, 408)");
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
                Assert.IsTrue(kinds.TryGetValue(s.Bld ?? "", out string kind), s.Id + " hangs on a named building");
                Assert.AreEqual(kind == "civic" ? "state" : "corp", s.Fac, s.Id + " on " + s.Bld);
            }
        }

        [Test] public void OneBuildingWearsOneFaction()
        {
            var by = new Dictionary<string, string>();
            foreach (var s in All) { if (by.TryGetValue(s.Bld, out string f)) Assert.AreEqual(f, s.Fac, s.Id + " on " + s.Bld); else by[s.Bld] = s.Fac; }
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
