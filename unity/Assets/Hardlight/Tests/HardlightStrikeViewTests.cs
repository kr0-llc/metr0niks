using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // The Strike's views (Foundry op 2 hand-off B): beacons, outlines, plant zones, the charge and its ring, the pickup, the objective strip and its
    // words. Views only: every test reads a Raid the sim built and feeds its events through StrikeView.OnSim and Tick. One rule per test.
    public class HardlightStrikeViewTests
    {
        const float Hz = 60f, Dt = 1f / 60f;
        static readonly PilotInput Use = new PilotInput { Ext = PilotInput.Use };
        static readonly HlMoveTune Move = new HlMoveTune();
        GameObject host; bool reducedBefore;

        [SetUp] public void Before() { reducedBefore = FeelSettings.Reduced; FeelSettings.Reduced = false; host = new GameObject("strike view test"); }
        [TearDown] public void After() { FeelSettings.Reduced = reducedBefore; UnityEngine.Object.DestroyImmediate(host); }

        StrikeView View() { var v = host.AddComponent<StrikeView>(); v.Init(null, null); return v; }

        // The raid as HardlightStrikeTests builds it (copied: that file keeps its helpers private).
        static Raid Make(int districtSeed = 4, int players = 1, Action<MissionTune> tune = null, int alert = 2)
        {
            var spec = RaidSpec.Uplink(alert).With(s => { s.Kind = RaidKind.Strike; s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; if (tune != null) s.Tune = s.Tune.With(tune); });
            var r = new Raid(spec, 77, players, true, districtSeed);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            r.Step(null);   // the sites are laid out on the first tick
            return r;
        }

        static PilotInput[] Hold(Raid r) { var a = new PilotInput[r.Mechs.Count]; for (int i = 0; i < a.Length; i++) a[i] = Use; return a; }

        // Steps the raid and feeds every tick's events and a frame to the view, as the runner does.
        static void Run(Raid r, StrikeView v, float seconds, Func<int, PilotInput[]> inputs = null)
        {
            int n = (int)Math.Round(seconds * Hz);
            for (int i = 0; i < n && r.State == RaidState.Playing; i++)
            {
                r.Step(inputs == null ? null : inputs(i));
                foreach (var e in r.Events) v.OnSim(e, r);
                r.Events.Clear(); v.Tick(Dt, r, 0);
            }
        }

        static bool Near(Raid r, int site, int leg, int k = 0, float want = 2.6f)
        {
            var s = r.Strikes[site]; var m = r.Mechs[k]; var c = r.District.Chunks[s.Chunks[leg]];
            for (float d = want; d <= 3.9f; d += 0.1f)
                for (int a = 0; a < 4; a++)
                {
                    float x = a == 0 ? c.MaxX + 1 + d : a == 1 ? c.MinX - d : c.CentreX, z = a == 2 ? c.MaxZ + 1 + d : a == 3 ? c.MinZ - d : c.CentreZ;
                    float y = r.FloorAt(x, z, Move.MechRadius, s.Legs[leg][1] + 4);
                    if (r.Blocked(x, z, y, Move.MechRadius, Move.MechHeight)) continue;
                    m.X = x; m.Z = z; m.Y = y; m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
                    return true;
                }
            return false;
        }

        static bool Plant(Raid r, StrikeView v, int site)
        {
            if (!Near(r, site, 0)) return false;
            Run(r, v, r.Tune.PlantHold + 0.2f, i => Hold(r));
            return r.Strikes[site].State != StrikeSite.Open;
        }

        // A mech over a support but on a roof more than 8 m above it cannot plant; the strip says so (and only then).
        [Test] public void AMechOverASupportButTooHigh_IsToldToDropDown()
        {
            var r = Make(); var m = r.Mechs[0];
            Assert.IsTrue(Near(r, 0, 0));
            Assert.IsNull(r.PlantAbove(m), "at ground level in reach: nothing above");
            Assert.AreEqual("PLANT THE CHARGES 0/3", StrikeHudText.Title(r, m));
            m.Y += 12f;
            Assert.IsNotNull(r.PlantAbove(m));
            Assert.AreEqual(StrikeHudText.DropDown, StrikeHudText.Title(r, m));
            Assert.AreEqual("PLANT THE CHARGES 0/3", StrikeHudText.Title(r, null), "a spectator reads the plain line");
            m.X += 1000f;
            Assert.IsNull(r.PlantAbove(m), "high but out of xz reach: no hint");
        }

        static void StepAway(Raid r) { var m = r.Mechs[0]; m.X += 25f; m.Y = r.FloorAt(m.X, m.Z, 2f, 6); }

        // ---- the sites

        // Fix round W (c): each beacon starts on the top solid voxel over its site's anchor (a smelter roof, not the street under it), so no
        // solid cell stands in its column above the base; the street top where nothing stands over the anchor. Seed 4242 (the walkthrough's) and 4.
        [Test] public void EachBeacon_StartsOnTheTopSolidVoxelOverItsAnchor_SoItNeverDrawsThroughARoof()
        {
            foreach (int seed in new[] { 4242, 4 })
            {
                var r = Make(seed); var v = View(); v.Tick(Dt, r, 0); var g = r.District.Grid; int roofs = 0;
                for (int i = 0; i < v.SiteCount; i++)
                {
                    var s = r.Strikes[i]; int x = Mathf.FloorToInt(s.G.X), z = Mathf.FloorToInt(s.G.Z), b = (int)v.BeaconBaseOf(i);
                    string at = $"seed {seed} site {i} at {x},{z}: base {b}";
                    Assert.AreEqual(StrikeLook.BeaconBase(g, s.G.X, s.G.Z), v.BeaconBaseOf(i), at);
                    Assert.GreaterOrEqual(b, 1, at + ": on the street top or higher");
                    Assert.AreNotEqual(0, g.Get(x, b - 1, z), at + ": a solid voxel under the base");
                    for (int y = b; y < g.H; y++) Assert.AreEqual(0, g.Get(x, y, z), $"{at}: solid at y {y} in the beacon's column");
                    if (b > 1) roofs++;
                }
                TestContext.WriteLine($"seed {seed}: {roofs} of {v.SiteCount} beacons stand on a roof");
                if (seed == 4242) Assert.GreaterOrEqual(roofs, 1, "seed 4242 (the walkthrough's): at least one beacon stands on a roof, so the roof rule runs");
                UnityEngine.Object.DestroyImmediate(v);
            }
        }

        // Fix round W (final captures): the near shaft is blended, not a halftone cutout, so it never reads as dithered white squares.
        [Test] public void EachBeaconsNearShaft_IsBlended_NotAHalftoneCutout()
        {
            var r = Make(); var v = View(); v.Tick(Dt, r, 0);
            for (int i = 0; i < v.SiteCount; i++) Assert.IsTrue(v.BeaconBlended(i), $"site {i}");
        }

        [Test] public void NearShaft_IsDrawnByTheLatePass_AfterTheFogAndFieldPasses_NotByItsRenderer()
        {
            Assert.Greater(HlFogRules.BeaconEvent, HlFogRules.FieldEvent, "after the field");
            Assert.Greater(HlFogRules.FieldEvent, HlFogRules.FogEvent);
            Assert.Less(HlFogRules.BeaconEvent, 50, "before AfterRenderingPostProcessing: the bloom still catches it");
            StringAssert.Contains("BeforeRenderingPostProcessing + HlFogRules.BeaconEvent;", System.IO.File.ReadAllText("Assets/Hardlight/Runtime/Feel/BeaconLatePass.cs"));
            var r = Make(); var v = View(); v.Tick(Dt, r, 0);
            Assert.IsNotNull(v.LatePass);
            Assert.AreEqual(v.SiteCount + 1, v.LatePass.Items.Count, "one near shaft per site and the pickup column");
            foreach (var it in v.LatePass.Items)
            {
                Assert.AreEqual(3050, it.Mat.renderQueue, "the near material keeps its blended queue");
                var mats = it.T.GetComponent<MeshRenderer>().sharedMaterials;
                CollectionAssert.DoesNotContain(mats, it.Mat, "the renderer no longer draws the near shaft (it would be inked and fogged)");
            }
        }

        [Test] public void ThreeBeacons_Outlines_AndPlantZones_StandAfterTheFirstTick()
        {
            var r = Make(); var v = View(); v.Tick(Dt, r, 0);
            Assert.IsTrue(v.Active); Assert.AreEqual(3, v.SiteCount);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(v.BeaconShown(i), "beacon " + i); Assert.IsTrue(v.OutlineShown(i), "outline " + i);
                int standing = 0; for (int k = 0; k < r.Strikes[i].Legs.Count; k++) if (StrikeLook.Standing(r, r.Strikes[i], k)) standing++;
                Assert.Greater(standing, 0); Assert.AreEqual(standing, v.ZonesShown(i), "one plant zone per standing leg of site " + i);
                Assert.AreEqual(StrikeLook.ColumnHeight, v.BeaconHeightOf(i), 0.01f);
            }
            Assert.IsFalse(v.PickupShown); Assert.IsFalse(v.ChargeShown(0));
        }

        [Test] public void TheSitesBuildOnTheFirstTickThatHasThem()
        {
            var spec = RaidSpec.Uplink(2).With(s => { s.Kind = RaidKind.Strike; s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; });
            var r = new Raid(spec, 77, 1, true, 4);   // no step yet: no sites
            var v = View(); v.Tick(Dt, r, 0);
            Assert.IsTrue(v.Active); Assert.AreEqual(0, v.SiteCount);
            r.Step(null); v.Tick(Dt, r, 0);
            Assert.AreEqual(3, v.SiteCount);
        }

        [Test] public void TheBeaconColour_ForEachOfOpenAlertPlantedBlown()
        {
            Assert.AreEqual(StatePalette.Bone, StrikeLook.Beacon(SiteLook.Open, 0f, false, out float h0, out _));
            Assert.AreEqual(Hardlight.Runtime.Feel.HlPalette.GovGlow, StrikeLook.Beacon(SiteLook.Alert, 0f, false, out float h1, out _));
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, StrikeLook.Beacon(SiteLook.Planted, 0f, false, out float h2, out _));
            Assert.AreEqual(StatePalette.Grey, StrikeLook.Beacon(SiteLook.Blown, 0f, false, out float h3, out _));
            Assert.AreEqual(StrikeLook.ColumnHeight, h0); Assert.AreEqual(StrikeLook.ColumnHeight, h1); Assert.AreEqual(StrikeLook.ColumnHeight, h2);
            Assert.Less(h3, h0, "a blown site's beacon is short");
        }

        [Test] public void APlantedBeacon_PulsesUnderTwoHertz_AndHoldsStillWithReducedEffects()
        {
            Assert.Less(StrikeLook.PulseHz, 2f);
            StrikeLook.Beacon(SiteLook.Planted, 0.1f, false, out _, out float a); StrikeLook.Beacon(SiteLook.Planted, 0.4f, false, out _, out float b);
            Assert.AreNotEqual(a, b);
            StrikeLook.Beacon(SiteLook.Planted, 0.1f, true, out _, out float c); StrikeLook.Beacon(SiteLook.Planted, 0.4f, true, out _, out float d);
            Assert.AreEqual(c, d);
        }

        [Test] public void TheBeaconWidens_WithDistance()
        {
            Assert.Greater(StrikeLook.WidthAt(200f, SiteLook.Open), StrikeLook.WidthAt(10f, SiteLook.Open));
            Assert.Less(StrikeLook.WidthAt(50f, SiteLook.Blown), StrikeLook.WidthAt(50f, SiteLook.Open));
        }

        [Test] public void TheBeacon_FollowsTheGarrison_RedWhileAlerted()
        {
            var r = Make(); var v = View(); v.Tick(Dt, r, 0);
            Assert.AreEqual(StatePalette.Bone, v.BeaconColourOf(1));
            r.Strikes[1].G.Alerted = true; v.Tick(Dt, r, 0);
            Assert.AreEqual(Hardlight.Runtime.Feel.HlPalette.GovGlow, v.BeaconColourOf(1)); Assert.AreEqual(SiteLook.Alert, v.LookOf(1));
            r.Strikes[1].G.Alerted = false; v.Tick(Dt, r, 0);
            Assert.AreEqual(StatePalette.Bone, v.BeaconColourOf(1), "SiteQuiet: back to bone");
        }

        [Test] public void APlantZone_TurnsCyan_WhileTheLocalMechIsInReach()
        {
            var r = Make(); r.ClearEnemies(); var v = View();
            r.Mechs[0].X = r.Strikes[0].G.X + 300f; v.Tick(Dt, r, 0);
            Assert.AreEqual(StatePalette.Bone.r, v.ZoneLine(0, 0).r, 0.01f);
            Assert.IsTrue(Near(r, 0, 0)); v.Tick(Dt, r, 0);
            Assert.AreEqual(Hardlight.InkKit.Ink.Cyan.r, v.ZoneLine(0, 0).r, 0.01f); Assert.AreEqual(Hardlight.InkKit.Ink.Cyan.g, v.ZoneLine(0, 0).g, 0.01f);
        }

        // ---- the charge

        [Test] public void APlantedCharge_ShowsABoxAndARingThatShrinksOverTheFuse()
        {
            var r = Make(); r.ClearEnemies(); var v = View();
            Assert.IsTrue(Plant(r, v, 0)); v.Tick(Dt, r, 0);
            Assert.IsTrue(v.ChargeShown(0)); Assert.AreEqual(SiteLook.Planted, v.LookOf(0));
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink.r, v.ChargeColourOf(0).r, 0.01f);
            float r0 = v.ChargeRingRadius(0);
            Assert.AreEqual(StrikeLook.ChargeRadius(r.Strikes[0].Fuse, r.Tune.FuseTime), r0, 0.01f);
            StepAway(r); Run(r, v, 10f);
            Assert.Less(v.ChargeRingRadius(0), r0, "the ring shrinks as the fuse burns");
            Assert.Greater(v.ChargeRingRadius(0), StrikeLook.ChargeMin);
            Assert.AreEqual(0, v.ZonesShown(0), "a planted site has no plant zone");
        }

        [Test] public void TheRingRadius_RunsFromMaxToMin()
        {
            Assert.AreEqual(StrikeLook.ChargeMax, StrikeLook.ChargeRadius(25f, 25f), 0.001f);
            Assert.AreEqual(StrikeLook.ChargeMin, StrikeLook.ChargeRadius(0f, 25f), 0.001f);
            Assert.Less(StrikeLook.ChargeRadius(10f, 25f), StrikeLook.ChargeRadius(20f, 25f));
        }

        [Test] public void ADisarm_TurnsTheChargeRed_AndTheDisarmRemovesIt()
        {
            FeelSettings.Reduced = true;   // steady red, no flashing
            var r = Make(); r.ClearEnemies(); var v = View();
            Assert.IsTrue(Plant(r, v, 1)); v.Tick(Dt, r, 0);
            var s = r.Strikes[1];
            s.Disarm = 1f; v.Tick(Dt, r, 0);
            Assert.AreEqual(Hardlight.Runtime.Feel.HlPalette.GovGlow.r, v.ChargeColourOf(1).r, 0.01f, "red while an enemy stands on it");
            Assert.AreEqual(Hardlight.Runtime.Feel.HlPalette.GovGlow.g, v.ChargeColourOf(1).g, 0.01f);
            s.State = StrikeSite.Open; s.Disarm = 0f; s.Fuse = 0f; v.Tick(Dt, r, 0);   // what the sim does on ChargeDisarmed
            Assert.IsFalse(v.ChargeShown(1)); Assert.AreEqual(SiteLook.Open, v.LookOf(1));
            Assert.AreEqual(StatePalette.Bone, v.BeaconColourOf(1));
        }

        [Test] public void TheDisarmFlash_IsNeverFasterThanThreeAndAHalfHertz_AndStopsWhenReduced()
        {
            Assert.LessOrEqual(StrikeLook.FlashHz, 3.5f);
            var a = StrikeLook.ChargeColour(1f, 0.05f, false); var b = StrikeLook.ChargeColour(1f, 0.25f, false);
            Assert.AreNotEqual(a, b);
            Assert.AreEqual(StrikeLook.ChargeColour(1f, 0.05f, true), StrikeLook.ChargeColour(1f, 0.25f, true));
            Assert.AreEqual(StrikeLook.Plant, StrikeLook.ChargeColour(0f, 0.05f, false));
        }

        [Test] public void ABlow_RemovesTheCharge_AndGreysTheBeacon()
        {
            var r = Make(4, 1, t => t.FuseTime = 1f); r.ClearEnemies(); var v = View();
            Assert.IsTrue(Plant(r, v, 0)); StepAway(r);
            Run(r, v, 1.5f);
            Assert.AreEqual(StrikeSite.Blown, r.Strikes[0].State);
            Assert.IsFalse(v.ChargeShown(0)); Assert.AreEqual(SiteLook.Blown, v.LookOf(0));
            Assert.AreEqual(StatePalette.Grey, v.BeaconColourOf(0)); Assert.AreEqual(StrikeLook.BlownHeight, v.BeaconHeightOf(0), 0.01f);
            Assert.AreEqual(1, v.Blasts); Assert.IsTrue(v.BeaconShown(0), "a blown site's short grey beacon stays");
        }

        // ---- the pickup

        static Raid AllBlown(StrikeView v, out Raid r)
        {
            r = Make(4, 1, t => t.FuseTime = 1f); r.ClearEnemies();
            foreach (int i in new[] { 2, 0, 1 }) { Assert.IsTrue(Plant(r, v, i), "plant " + i); StepAway(r); Run(r, v, 1.5f); }
            return r;
        }

        [Test] public void ThePickup_ColumnAndRing_AppearOnPickupLit()
        {
            var v = View(); AllBlown(v, out var r);
            Assert.IsTrue(r.PickupOn); v.Tick(Dt, r, 0);
            Assert.IsTrue(v.PickupShown); Assert.AreEqual(r.Tune.PickupR, v.PickupRingRadius, 0.001f);
            Assert.AreEqual(260f, StrikeLook.PickupHeight);
        }

        [Test] public void ThePickup_IsHiddenUntilTheLastBlast()
        {
            var r = Make(4, 1, t => t.FuseTime = 1f); r.ClearEnemies(); var v = View();
            Assert.IsTrue(Plant(r, v, 0)); StepAway(r); Run(r, v, 1.5f);
            Assert.IsFalse(r.PickupOn); Assert.IsFalse(v.PickupShown);
        }

        // ---- the words

        [Test] public void TheTitle_ForEveryState()
        {
            var r = Make(); var m = r.Mechs[0];
            m.X = r.Strikes[0].G.X + 300f;
            Assert.AreEqual("PLANT THE CHARGES 0/3", StrikeHudText.Title(r, m));
            Assert.AreEqual("PLANT THE CHARGES 0/3", StrikeHudText.Title(r, null), "a spectator reads the same line");
            var s = r.Strikes[0]; s.State = StrikeSite.Planted; s.Leg = 0; s.Fuse = 17.2f;
            Assert.AreEqual("PLANT THE CHARGES 1/3", StrikeHudText.Title(r, m), "planted far from the charge: still planting");
            m.X = s.LegX(0) + 6f; m.Z = s.LegZ(0);
            Assert.AreEqual("GET CLEAR · 18 s", StrikeHudText.Title(r, m), "within 20 m of a planted charge");
            m.X = s.LegX(0) + 21f;
            Assert.AreEqual("PLANT THE CHARGES 1/3", StrikeHudText.Title(r, m));
            foreach (var q in r.Strikes) q.State = StrikeSite.Blown;
            Assert.AreEqual("PLANT THE CHARGES 3/3", StrikeHudText.Title(r, m));
        }

        [Test] public void TheTitle_AtThePickup_GivesMetres_ThenHoldE()
        {
            var v = View(); AllBlown(v, out var r);
            var m = r.Mechs[0]; m.X = r.PickupX - 30f; m.Z = r.PickupZ;
            Assert.AreEqual("GET TO THE PICKUP · 30 m", StrikeHudText.Title(r, m));
            m.X = r.PickupX - 2f; m.Y = r.FloorAt(m.X, m.Z, 2f, 8);
            Run(r, v, 0.5f, i => Hold(r));
            Assert.AreEqual("HOLD E", StrikeHudText.Title(r, m));
        }

        [Test] public void ThePipText_ForEveryState()
        {
            var r = Make(); var s = r.Strikes[2];
            Assert.AreEqual("SITE 3", StrikeHudText.Pip(s, 3)); Assert.AreEqual(StatePalette.Bone, StrikeHudText.PipColour(s));
            s.G.Alerted = true;
            Assert.AreEqual("SITE 3 · ALARM", StrikeHudText.Pip(s, 3)); Assert.AreEqual(StrikeLook.Alert, StrikeHudText.PipColour(s));
            s.State = StrikeSite.Planted; s.Fuse = 12.3f;
            Assert.AreEqual("3 · 13 s", StrikeHudText.Pip(s, 3)); Assert.AreEqual(StrikeLook.Plant, StrikeHudText.PipColour(s));
            s.Disarm = 0.5f;
            Assert.AreEqual("DISARM!", StrikeHudText.Pip(s, 3)); Assert.AreEqual(StrikeLook.Alert, StrikeHudText.PipColour(s));
            s.State = StrikeSite.Blown; s.Disarm = 0f;
            Assert.AreEqual("SITE 3 · DONE", StrikeHudText.Pip(s, 3)); Assert.AreEqual(StrikeLook.Ours, StrikeHudText.PipColour(s));
        }

        [Test] public void TheToasts_AreTheEventsWords()
        {
            var r = Make();
            string T(HlEvent e) => StrikeHudText.ToastFor(e, r, out _);
            Assert.AreEqual("SITE 2 ALARM", T(new HlEvent { Type = HlEv.SiteAlert, A = r.Strikes[1].G.Id, V = 1 }));
            Assert.AreEqual("SECOND ALARM · DOUBLE RESPONSE", T(new HlEvent { Type = HlEv.SiteAlert, A = r.Strikes[1].G.Id, V = 2 }));
            Assert.AreEqual("QUIET PLANT +25", T(new HlEvent { Type = HlEv.QuietBonus, A = 0, B = 25 }));
            Assert.AreEqual("CHARGE DISARMED", T(new HlEvent { Type = HlEv.ChargeDisarmed, A = 0 }));
            Assert.AreEqual("RESPONSE INBOUND", T(new HlEvent { Type = HlEv.FinalResponse, A = 5 }));
            Assert.IsNull(T(new HlEvent { Type = HlEv.FuseTick, A = 0, V = 3 }));
            StrikeHudText.ToastFor(new HlEvent { Type = HlEv.SiteAlert, A = r.Strikes[0].G.Id, V = 1 }, r, out var red);
            Assert.AreEqual(StrikeLook.Alert, red);
            StrikeHudText.ToastFor(new HlEvent { Type = HlEv.QuietBonus, B = 10 }, r, out var cyan);
            Assert.AreEqual(StrikeLook.Ours, cyan);
        }

        [Test] public void TheAlertToast_IsRaisedOnTheTickOfSiteAlert()
        {
            // Site 1's support has a guard 25 m away, inside gunfire hearing (GuardHear 40). Site 0 on the authored Foundry map has its nearest guard 47 m
            // from its support, so firing there wakes nobody (the old generated layout put the guards by the support).
            var r = Make(); var v = View();
            Assert.IsTrue(Near(r, 1, 0)); v.Tick(Dt, r, 0);
            int seenAt = -1, toastAt = -1;
            for (int i = 0; i < 4 * (int)Hz && toastAt < 0; i++)
            {
                r.Step(new[] { RaidFixtures.Idle(r.Mechs[0], PilotInput.Fire) });
                bool alert = r.Events.Any(e => e.Type == HlEv.SiteAlert);
                int before = v.Toasts;
                foreach (var e in r.Events) v.OnSim(e, r);
                r.Events.Clear(); v.Tick(Dt, r, 0);
                if (alert && seenAt < 0) seenAt = i;
                if (v.Toasts > before) toastAt = i;
            }
            Assert.GreaterOrEqual(seenAt, 0, "the sim raised an alert");
            Assert.AreEqual(seenAt, toastAt, "the toast came on the same tick");
            StringAssert.Contains("ALARM", v.LastToast);
            Assert.AreEqual(v.LastToast, v.Hud.ToastText);
        }

        // ---- the HUD

        [Test] public void TheHud_ShowsTheTitleAndThePips_AndHidesWhenTold()
        {
            var r = Make(); var v = View(); v.Tick(Dt, r, 0);
            Assert.IsTrue(v.Hud.Shown); Assert.AreEqual("PLANT THE CHARGES 0/3", v.Hud.TitleText);
            Assert.AreEqual("SITE 1", v.Hud.PipTextOf(0)); Assert.AreEqual("SITE 3", v.Hud.PipTextOf(2));
            v.Hud.Tick(r, 0, Dt, null, false);
            Assert.IsFalse(v.Hud.Shown, "a map or the free camera hides the strip");
        }

        [Test] public void TheHoldRing_FillsWithThePlantHold_AndSaysPlanting()
        {
            var r = Make(); r.ClearEnemies(); var v = View();
            Assert.IsTrue(Near(r, 0, 0));
            Run(r, v, r.Tune.PlantHold * 0.5f, i => Hold(r));
            Assert.IsTrue(v.Hud.RingShown); Assert.AreEqual("PLANTING", v.Hud.RingText);
            Assert.AreEqual(r.PlantShare(0), v.Hud.RingFill, 0.001f); Assert.Greater(v.Hud.RingFill, 0.3f);
            Run(r, v, 0.5f);
            Assert.IsFalse(v.Hud.RingShown, "let go: the ring goes");
        }

        [Test] public void TheHoldRing_SaysPickup_AtTheLitPickup()
        {
            var v = View(); AllBlown(v, out var r); r.ClearEnemies();
            var m = r.Mechs[0]; m.X = r.PickupX - 2f; m.Z = r.PickupZ; m.Y = r.FloorAt(m.X, m.Z, 2f, 8);
            Run(r, v, 0.8f, i => Hold(r));
            Assert.IsTrue(v.Hud.RingShown); Assert.AreEqual("PICKUP", v.Hud.RingText);
        }

        [Test] public void TheArrowTarget_IsTheNearestOpenSite_ThenThePickup()
        {
            var r = Make(); var m = r.Mechs[0];
            m.X = r.Strikes[1].G.X; m.Z = r.Strikes[1].G.Z;
            Assert.IsTrue(StrikeHudText.ArrowTarget(r, m, out var at, out float metres, out _));
            Assert.AreEqual(r.Strikes[1].G.X, at.x, 0.01f); Assert.AreEqual(0f, metres, 0.1f);
            r.Strikes[1].State = StrikeSite.Planted;
            Assert.IsTrue(StrikeHudText.ArrowTarget(r, m, out at, out metres, out _));
            Assert.AreNotEqual(r.Strikes[1].G.X, at.x, "a planted site is no longer the next target");
            foreach (var s in r.Strikes) s.State = StrikeSite.Blown;
            Assert.IsFalse(StrikeHudText.ArrowTarget(r, m, out _, out _, out _), "nothing open, no pickup yet");
        }

        // ---- the kept arc (GDD-D157 (2)): StrikeHudText.KeptNear and KeptAlphaAt

        // Puts site i's only support at (x, z): the kept-arc tests own the geometry.
        static void OneLegAt(StrikeSite s, int x, int z) { int y = s.Legs[0][1]; s.Legs.Clear(); s.Legs.Add(new[] { x, y, z }); }

        [Test] public void KeptNear_IsNull_WhenNoSiteKeepsProgress()
        {
            var r = Make(); var m = r.Mechs[0]; var s = r.Strikes[1];
            m.X = s.LegX(0); m.Z = s.LegZ(0);
            foreach (var t in r.Strikes) Assert.AreEqual(0f, t.Plant);
            Assert.IsNull(StrikeHudText.KeptNear(r, m, out float kept)); Assert.AreEqual(0f, kept);
            s.Plant = 2f;
            Assert.AreSame(s, StrikeHudText.KeptNear(r, m, out kept));
            Assert.AreEqual(2f / r.Tune.PlantHold, kept, 1e-4f, "kept is the site's share");
            Assert.IsNull(StrikeHudText.KeptNear(r, null, out _), "a spectator sees no kept arc");
        }

        [Test] public void KeptNear_IsNull_ForADeadMech()
        {
            var r = Make(); var m = r.Mechs[0]; var s = r.Strikes[1];
            m.X = s.LegX(0); m.Z = s.LegZ(0); s.Plant = 2f;
            m.Dead = true;
            Assert.IsNull(StrikeHudText.KeptNear(r, m, out float kept)); Assert.AreEqual(0f, kept);
        }

        [Test] public void KeptNear_SkipsASiteThatIsNotOpen()
        {
            var r = Make(); var m = r.Mechs[0]; var s = r.Strikes[1];
            m.X = s.LegX(0); m.Z = s.LegZ(0); s.Plant = 2f;
            s.State = StrikeSite.Planted;
            Assert.IsNull(StrikeHudText.KeptNear(r, m, out _), "planted");
            s.State = StrikeSite.Blown;
            Assert.IsNull(StrikeHudText.KeptNear(r, m, out _), "blown");
        }

        [Test] public void KeptNear_TheNearestSiteWins_WithinKeptR()
        {
            var r = Make(); var m = r.Mechs[0]; var a = r.Strikes[1]; var b = r.Strikes[2];
            int x = a.Legs[0][0], z = a.Legs[0][2];
            OneLegAt(a, x, z); OneLegAt(b, x + 12, z);
            a.Plant = 1f; b.Plant = 3f;
            m.Z = a.LegZ(0);
            m.X = a.LegX(0) + 3f;
            Assert.AreSame(a, StrikeHudText.KeptNear(r, m, out float kept), "3 m from a, 9 m from b");
            Assert.AreEqual(1f / r.Tune.PlantHold, kept, 1e-4f, "the winner's share");
            m.X = a.LegX(0) + 8f;
            Assert.AreSame(b, StrikeHudText.KeptNear(r, m, out kept), "8 m from a, 4 m from b");
            Assert.AreEqual(3f / r.Tune.PlantHold, kept, 1e-4f);
            m.X = b.LegX(0) + StrikeHudText.KeptR + 1f;
            Assert.IsNull(StrikeHudText.KeptNear(r, m, out _), "past KeptR of every support");
        }

        [Test] public void KeptAlpha_IsSteady_WhileItHoldsOrClimbs_AndWithReducedEffects()
        {
            for (float t = 0f; t < 2f; t += 0.07f)
            {
                Assert.AreEqual(StrikeHudText.KeptAlpha, StrikeHudText.KeptAlphaAt(false, t, false), 1e-6f, "not draining");
                Assert.AreEqual(StrikeHudText.KeptAlpha, StrikeHudText.KeptAlphaAt(true, t, true), 1e-6f, "draining, reduced effects");
            }
        }

        [Test] public void KeptAlpha_BreathesBetween028And056_WhileItDrains()
        {
            float lo = 1f, hi = 0f;
            for (float t = 0f; t < 2f; t += 0.01f)
            {
                float a = StrikeHudText.KeptAlphaAt(true, t, false);
                Assert.GreaterOrEqual(a, 0.28f - 1e-4f); Assert.LessOrEqual(a, 0.56f + 1e-4f);
                lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a);
            }
            Assert.Greater(hi - lo, 0.2f, "it breathes, not holds");
        }

        [Test] public void TheEdgePoint_StaysInsideTheScreen_AndPointsTheWayToTurn()
        {
            var size = new Vector2(1920, 1080);
            var p = StrikeHud.EdgePoint(new Vector3(1.6f, 0.5f, 5f), size, out bool inView, out float angle);
            Assert.IsFalse(inView); Assert.AreEqual(0f, angle, 1f); Assert.LessOrEqual(Mathf.Abs(p.x), 0.44f * 1920f + 0.1f);
            p = StrikeHud.EdgePoint(new Vector3(0.5f, 0.5f, -5f), size, out inView, out angle);   // behind the camera: it points the other way, into the screen's edge
            Assert.IsFalse(inView); Assert.LessOrEqual(Mathf.Abs(p.y), 0.40f * 1080f + 0.1f);
            StrikeHud.EdgePoint(new Vector3(0.5f, 0.5f, 5f), size, out inView, out _);
            Assert.IsTrue(inView, "on screen: the arrow stays hidden");
        }

        static readonly Vector2[] Canvases = { new Vector2(1920, 1080), new Vector2(1920, 1200), new Vector2(2520, 1080) };   // 16:9, 16:10, 21:9 (Expand keeps 1080 high)

        [Test] public void TheStrip_ClearsTheOtherHudPieces_At16x9_16x10_And21x9()   // GDD-D272: the plate is hidden; its rect (the toast's band) clears the columns
        {
            var rects = new List<Rect>();
            foreach (var canvas in Canvases)
                foreach (bool coop in new[] { false, true })
                {
                    var up = new HlHud.HudUp { Vitals = true, Scrap = true, Coop = coop, Box = Hardlight.Runtime.Ui.ObjectivesBox.MaxH, Effects = 0 };
                    HlHud.BusyFor(canvas, up, rects);
                    var box = StrikeHud.BoxRect(canvas, coop);
                    Assert.AreEqual(StrikeHud.W, box.width, "no co-op squeeze (no partner card)");
                    Assert.AreEqual(canvas.x * 0.5f, box.center.x, 0.01f, "centred");
                    Assert.AreEqual(canvas.y - 16f, box.yMax, 0.01f, "the box starts 16 from the top");
                    Assert.GreaterOrEqual(canvas.y - box.yMin, 134f); Assert.LessOrEqual(canvas.y - box.yMin, 150f, "and ends by 150 from the top");
                    foreach (var o in rects) Assert.IsFalse(box.Overlaps(o), "the strip overlaps " + o + " at " + canvas + (coop ? " co-op" : ""));
                    Assert.IsFalse(box.Overlaps(HlHud.VitalsRect(canvas)));
                }
        }

        [Test] public void ThePlate_TitleAndPips_NeverDraw_TheToastDoes()   // GDD-D272 item 11
        {
            var hud = StrikeHud.Create(null);
            try
            {
                var box = hud.transform.Find("strike box");
                Assert.IsNotNull(box);
                Assert.IsFalse(box.GetComponent<Image>().enabled, "no plate");
                foreach (var t in box.GetComponentsInChildren<Text>(true))
                    if (t.fontSize == 30) Assert.IsTrue(t.enabled, "the toast line stays");
                    else Assert.IsFalse(t.enabled, "title and pips hidden: " + t.text);
            }
            finally { UnityEngine.Object.DestroyImmediate(hud.gameObject); }
        }

        // ---- the whole run, and the other kinds

        [Test] public void AFullScriptedRun_FeedsEveryTick_WithNoException()
        {
            var r = Make(4, 1, t => t.FuseTime = 2f); var v = View(); r.ClearEnemies();
            foreach (int i in new[] { 0, 1, 2 }) { Assert.IsTrue(Plant(r, v, i), "plant " + i); StepAway(r); Run(r, v, 2.5f); }
            Assert.IsTrue(r.PickupOn); Assert.AreEqual(3, v.Blasts);
            var m = r.Mechs[0]; m.X = r.PickupX - 2f; m.Z = r.PickupZ; m.Y = r.FloorAt(m.X, m.Z, 2f, 8);
            Run(r, v, r.Tune.PickupHold + 0.6f, i => Hold(r));
            Assert.AreEqual(RaidState.Extracted, r.State);
            v.Tick(Dt, r, 0);
            Assert.IsFalse(v.Hud.Shown, "the raid is over: the strip is gone");
        }

        [Test] public void AFullRunInCoop_FeedsBothMechs_WithNoException()
        {
            var r = Make(4, 2, t => t.FuseTime = 2f); var v = View(); r.ClearEnemies();
            Assert.IsTrue(Plant(r, v, 0, 1)); v.Tick(Dt, r, 1);
            Assert.IsTrue(v.ChargeShown(0)); Assert.IsTrue(v.Hud.Shown);
        }

        static bool Plant(Raid r, StrikeView v, int site, int mech)
        {
            if (!Near(r, site, 0, mech)) return false;
            int n = (int)Math.Round((r.Tune.PlantHold + 0.2f) * Hz);
            for (int i = 0; i < n; i++)
            {
                var a = new PilotInput[r.Mechs.Count]; a[mech] = Use;
                r.Step(a); foreach (var e in r.Events) v.OnSim(e, r); r.Events.Clear(); v.Tick(Dt, r, mech);
            }
            return r.Strikes[site].State != StrikeSite.Open;
        }

        [Test] public void AConvoyRaid_BuildsNothing()
        {
            var r = ConvoyFixtures.Make(); var v = View(); v.Tick(Dt, r, 0); v.Bind(r);
            Assert.IsFalse(v.Active); Assert.AreEqual(0, v.SiteCount); Assert.AreEqual(0, v.ObjectCount); Assert.IsFalse(v.Hud.Shown);
        }

        [Test] public void AnUplinkRaid_BuildsNothing()
        {
            var r = new Raid(RaidSpec.Uplink(1), 77, 1); r.Step(null); var v = View(); v.Tick(Dt, r, 0); v.Bind(r);
            Assert.IsFalse(v.Active); Assert.AreEqual(0, v.SiteCount); Assert.AreEqual(0, v.ObjectCount); Assert.IsFalse(v.Hud.Shown);
            foreach (var e in r.Events) v.OnSim(e, r);
            Assert.AreEqual(0, v.Toasts);
        }

        [Test] public void NoRaid_IsInert()
        {
            var v = View(); v.Tick(Dt, null, 0); v.OnSim(new HlEvent { Type = HlEv.SiteAlert }, null);
            Assert.IsFalse(v.Active); Assert.AreEqual(0, v.ObjectCount);
        }

        [Test] public void BindTwice_LeavesNoOrphanObjects()
        {
            var r = Make(); var v = View(); v.Bind(r); v.Tick(Dt, r, 0);
            int kids = v.ObjectCount, hostKids = host.transform.childCount, all = v.GetComponentsInChildren<Transform>(true).Length;
            Assert.Greater(kids, 0);
            v.Bind(r); v.Tick(Dt, r, 0);
            Assert.AreEqual(kids, v.ObjectCount); Assert.AreEqual(hostKids, host.transform.childCount);
            Assert.AreEqual(all, v.GetComponentsInChildren<Transform>(true).Length, "nothing left over from the first bind");
        }

        [Test] public void ANewRaid_RebuildsTheView()
        {
            var r = Make(); var v = View(); v.Tick(Dt, r, 0);
            var r2 = Make(5); v.Tick(Dt, r2, 0);
            Assert.AreEqual(3, v.SiteCount); Assert.AreEqual(r2.Strikes[0].G.X, v.GetComponentsInChildren<Transform>(true).First(t => t.name == "site beacon 0").position.x, 0.01f);
        }
    }
}
