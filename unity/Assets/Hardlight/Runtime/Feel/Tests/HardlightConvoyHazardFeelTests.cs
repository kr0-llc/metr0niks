using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Convoy fun round 2, step 5 (GDD-D195; plan design/plans/2026-11-23-convoy-fun-rounds.md, Round 2): the juicer's hazard tells, spawn doors, radio
    // calls and the deep playtest's view fixes. One rule a test. Views only: the tests set records and state by hand or feed events; no rule is stepped.
    public class HardlightConvoyHazardFeelTests
    {
        readonly List<GameObject> made = new List<GameObject>();
        [TearDown] public void TearDown() { foreach (var g in made) if (g != null) Object.DestroyImmediate(g); made.Clear(); FeelSettings.Reduced = false; }

        static Raid Make() => new Raid(RaidSpec.Convoy(2), 4, 1, true, 4);

        // A hazard 20 m east of the pilot (its trigger a 3 m box 4 m up, its area a 10 m square), and a door 30 m west with its mouth before it.
        static Raid WithRecords(HazardKind kind)
        {
            var r = Make(); var m = r.Mechs[0];
            float cx = m.X + 20f, cz = m.Z, y = m.Y; int ix = Mathf.FloorToInt(cx), iz = Mathf.FloorToInt(cz);
            var hz = new ConvoyHazardRec
            {
                Id = 3, Kind = kind, TX = cx - 1.5f, TY = y + 4f, TZ = cz - 1.5f, TW = 3f, TH = 3f, TD = 3f,
                Rects = new[] { new HazardRect { X0 = ix - 5, Z0 = iz - 5, X1 = ix + 5, Z1 = iz + 5, Y = y } },
            };
            int dx = Mathf.FloorToInt(m.X - 30f), dz = Mathf.FloorToInt(m.Z);
            var door = new ConvoyDoorRec { Id = 5, Facing = 1, X = dx, Y = y, Z = dz, HatchY = y + 10f, RouteM = r.Truck.Arc + 60f, MX0 = dx, MZ0 = dz - 4, MX1 = dx + 6, MZ1 = dz + 4 };
            r.SetConvoyMap(new ConvoyMap { Doors = new[] { door }, Hazards = new[] { hz } });
            return r;
        }

        ConvoyView NewView(Raid r)
        {
            var go = new GameObject("hazard view test"); made.Add(go);
            var v = go.AddComponent<ConvoyView>(); v.Init(null, null); v.Bind(r); return v;
        }

        static HlEvent Ev(HlEv t, int a = 0, int b = 0) => new HlEvent { Type = t, A = a, B = b };

        // ---- the numbers

        [Test] public void Hold_IsNone_WithoutAKill_AndCapped()
        {
            Assert.AreEqual(0f, ConvoyHazardFeel.Hold(0));
            Assert.Greater(ConvoyHazardFeel.Hold(1), 0f);
            Assert.LessOrEqual(ConvoyHazardFeel.Hold(30), 0.12f, "a crowd crushed never holds the frame long");
        }

        [Test] public void Crushed_ReadsTheCount() => Assert.AreEqual("CRUSHED x3", ConvoyHazardFeel.Crushed(3));

        [Test] public void TellBlink_IsUnderTheStrobeLine_AndSteadyWhenReduced()
        {
            Assert.Less(ConvoyHazardFeel.TellHz, 3f);
            for (float t = 0f; t < 2f; t += 0.05f) Assert.IsTrue(ConvoyHazardFeel.BlinkOn(t, true));
        }

        [Test] public void Marker_DoesNotPulse_WithReducedEffects() => Assert.AreEqual(1f, ConvoyHazardFeel.MarkerScale(HazardState.Armed, 0.2f, true));

        [Test] public void DropShake_FallsWithDistance_AndOutweighsAPour()
        {
            Assert.Greater(ConvoyHazardFeel.DropShake(10f), ConvoyHazardFeel.DropShake(120f));
            Assert.Greater(ConvoyHazardFeel.DropShake(10f), ConvoyHazardFeel.PourShake(10f));
        }

        [Test] public void Footprint_ShowsOnlyInTheTell()   // kr0 2026-12-01 (09508d2a): no zone on the floor until it is tripped
        {
            Assert.IsFalse(ConvoyHazardFeel.FootDue(HazardState.Armed, 5f));
            Assert.IsTrue(ConvoyHazardFeel.FootDue(HazardState.Tell, 500f));
            // kr0 2026-12-07 (09508d2a): the zone shows through the tell and while a live floor burns or a pour or live crust cools; never armed
            Assert.IsFalse(ConvoyHazardFeel.ZoneShown(HazardState.Armed, HazardKind.Burst, false));
            Assert.IsFalse(ConvoyHazardFeel.ZoneShown(HazardState.Armed, HazardKind.Live, false));
            Assert.IsTrue(ConvoyHazardFeel.ZoneShown(HazardState.Tell, HazardKind.Drop, false));
            Assert.IsTrue(ConvoyHazardFeel.ZoneShown(HazardState.Live, HazardKind.Live, false));
            Assert.IsFalse(ConvoyHazardFeel.ZoneShown(HazardState.Spent, HazardKind.Drop, true), "a drop leaves no zone behind");
            Assert.IsTrue(ConvoyHazardFeel.ZoneShown(HazardState.Spent, HazardKind.Pour, true), "a pour's crust cools");
        }

        [Test] public void AnArmedProp_PopsOnAHit_AndGrowsAsItBreaks()   // kr0 2026-12-01: easy to see it is destroyable
        {
            Assert.AreEqual(1f, ConvoyHazardFeel.HitScale(-1f, 0f, false), 1e-5f);
            Assert.Greater(ConvoyHazardFeel.HitScale(0f, 0.25f, false), ConvoyHazardFeel.HitScale(-1f, 0.25f, false), "the pop");
            Assert.Greater(ConvoyHazardFeel.HitScale(-1f, 0.75f, false), ConvoyHazardFeel.HitScale(-1f, 0.25f, false), "grows with the hits");
            Assert.AreEqual(ConvoyHazardFeel.HitScale(-1f, 0.5f, true), ConvoyHazardFeel.HitScale(0f, 0.5f, true), 1e-5f, "no pop with reduced effects");
        }

        [Test] public void Cues_AreProportional_ADropIsLouderThanAHatch()
        {
            var drop = ConvoyHazardFeel.For(new HlEvent { Type = HlEv.HazardFire, B = (int)HazardKind.Drop });
            var hatch = ConvoyHazardFeel.For(new HlEvent { Type = HlEv.DoorOpen, B = 1 });
            Assert.AreEqual(Sfx.Boom, drop.Sound);
            Assert.Greater(drop.Volume, hatch.Volume);
        }

        [Test] public void Cues_TheTripSoundsASiren() => Assert.AreEqual(Sfx.FarSiren, ConvoyHazardFeel.For(Ev(HlEv.HazardTripped)).Sound);

        [Test] public void Cues_HazardEndIsSilent_ThePoolsOwnHissPlays() => Assert.AreEqual(Sfx.None, ConvoyHazardFeel.For(Ev(HlEv.HazardEnd)).Sound);

        // ---- the views

        [Test] public void ArmedHazard_ShowsItsMarker_NotItsFootprint_NearThePilot()
        {
            var r = WithRecords(HazardKind.Pour); var v = NewView(r); v.Tick(1f / 60f, r, 0);
            Assert.IsNotNull(v.Tells);
            Assert.IsTrue(v.Tells.MarkerShown(0)); Assert.IsFalse(v.Tells.FootShown(0), "GDD-D247 (2): no floor zone while armed, only through the tell");
            Assert.AreEqual(ConvoyLook.Sodium, v.Tells.MarkerColour(0), "amber while armed");
        }

        [Test] public void TrippedHazard_ShowsTheCountdown_InRed()
        {
            var r = WithRecords(HazardKind.Drop); var v = NewView(r);
            Assert.IsTrue(r.DevTripHazard(0));
            v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.Tells.CountdownShown(0));
            Assert.AreEqual(ConvoyLook.Red, v.Tells.MarkerColour(0));
        }

        [Test] public void Pour_ShowsTheSlagSheet()
        {
            var r = WithRecords(HazardKind.Pour); var v = NewView(r);
            v.OnSim(new HlEvent { Type = HlEv.HazardFire, A = 3, B = (int)HazardKind.Pour }, r);
            Assert.IsTrue(v.Tells.SheetShown(0));
        }

        [Test] public void DropWithKills_PopsCrushedWithTheCount()
        {
            var r = WithRecords(HazardKind.Drop); var v = NewView(r);
            v.OnSim(new HlEvent { Type = HlEv.HazardFire, A = 3, B = (int)HazardKind.Drop }, r);
            for (int i = 0; i < 3; i++) v.OnSim(Ev(HlEv.EnemyKilled, 100 + i), r);
            v.OnSim(new HlEvent { Type = HlEv.HazardEnd, A = 3, B = (int)HazardKind.Drop }, r);
            Assert.AreEqual(3, v.Tells.LastCrushed);
            Assert.IsTrue(v.Tells.TagShowing("CRUSHED x3"));
            Assert.IsTrue(v.Tells.SlabShown(0), "the slab slams in");
        }

        [Test] public void DropWithoutKills_PopsNothing()
        {
            var r = WithRecords(HazardKind.Drop); var v = NewView(r);
            v.OnSim(new HlEvent { Type = HlEv.HazardFire, A = 3, B = (int)HazardKind.Drop }, r);
            v.OnSim(new HlEvent { Type = HlEv.HazardEnd, A = 3, B = (int)HazardKind.Drop }, r);
            Assert.IsFalse(v.Tells.TagShowing("CRUSHED x0"));
        }

        [Test] public void GroundMouth_RollsItsShutterUp()
        {
            var r = WithRecords(HazardKind.Pour); var v = NewView(r);
            v.OnSim(Ev(HlEv.DoorOpen, 5, 0), r);
            Assert.IsTrue(v.Tells.ShutterShown(0)); Assert.IsFalse(v.Tells.HatchShown(0));
        }

        [Test] public void DroneHatch_Flips()
        {
            var r = WithRecords(HazardKind.Pour); var v = NewView(r);
            v.OnSim(Ev(HlEv.DoorOpen, 5, 1), r);
            Assert.IsTrue(v.Tells.HatchShown(0));
        }

        [Test] public void SealedDoor_StaysShut_AndSaysDoorSealed()
        {
            var r = WithRecords(HazardKind.Drop); var v = NewView(r);
            v.OnSim(Ev(HlEv.DoorShut, 5, 3), r);
            for (int i = 0; i < 300; i++) v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.Tells.DoorSealedShown(0)); Assert.IsTrue(v.Tells.ShutterShown(0), "the shutter stays down for good");
            Assert.IsFalse(v.Tells.DoorLampLit(0), "a sealed door's lamp is dark");
        }

        [Test] public void SealedDoor_TagReadsDoorSealed()
        {
            var r = WithRecords(HazardKind.Drop); var v = NewView(r);
            v.OnSim(Ev(HlEv.DoorShut, 5, 3), r);
            Assert.IsTrue(v.Tells.TagShowing(ConvoyHazardFeel.Sealed));
        }

        [Test] public void DoorLamp_LightsInTheBandAheadOfTheTruck()
        {
            var r = WithRecords(HazardKind.Pour); var d = r.Doors[0];
            d.Rec.RouteM = r.Truck.Arc + (r.Tune.DoorAheadLo + r.Tune.DoorAheadHi) * 0.5f;
            Assert.IsTrue(ConvoyHazardFeel.DoorLit(r, d));
            d.Rec.RouteM = r.Truck.Arc + r.Tune.DoorAheadHi + 50f;
            Assert.IsFalse(ConvoyHazardFeel.DoorLit(r, d));
        }

        [Test] public void SweepHook_DrawsOneArmPerHazard()
        {
            var r = WithRecords(HazardKind.Pour); var v = NewView(r);
            v.Tells.Sweep(8, new Vector3(270f, 0f, 91f), 10f, 0f, 6f);
            v.Tells.Sweep(8, new Vector3(270f, 0f, 91f), 10f, 90f, 6f);
            Assert.AreEqual(1, v.Tells.SweepArms);
            var tip = ConvoyHazardTells.SweepTip(new Vector3(270f, 0f, 91f), 10f, 90f);
            Assert.AreEqual(101f, tip.z, 1e-3f);
        }

        [Test] public void SweepHook_ShowsAGroundBand_AndATrailThatFadesWithinASecond()
        {
            var r = WithRecords(HazardKind.Pour); var v = NewView(r); var piv = new Vector3(270f, 0f, 91f);
            for (int a = 0; a <= 60; a += 6) v.Tells.Sweep(8, piv, 10f, a, 6f, 3f);
            Assert.IsTrue(v.Tells.SweepBandShown(8), "the band lies under the arm");
            Assert.Greater(v.Tells.SweepTrailShown(8), 5, "the swept arc stays behind");
            v.Tells.Tick(0.6f, r, null, null, false);
            Assert.Greater(v.Tells.SweepTrailShown(8), 0, "still fading at 0.6 s");
            v.Tells.Tick(0.6f, r, null, null, false);
            Assert.AreEqual(0, v.Tells.SweepTrailShown(8), "gone after 1 s");
            Assert.IsFalse(v.Tells.SweepBandShown(8), "no standing band once the swing stops");
        }

        // ---- the truck runner's tell (GDD-D195 (9))

        static Enemy AddWalker(Raid r, int id, float dx, bool runner)
        {
            var e = new Enemy { Id = id, Kind = EnemyKind.Walker, Alive = true, Hp = 10f, MaxHp = 10f, H = 3f, X = r.Truck.X + dx, Y = r.Truck.Y, Z = r.Truck.Z, Runner = runner };
            r.Enemies.Add(e); return e;
        }

        [Test] public void RunnerTell_ShowsForARunner_NotForAPlainWalker()
        {
            var r = Make(); var v = NewView(r);
            AddWalker(r, 901, 20f, true); AddWalker(r, 902, 25f, false);
            v.RunnerMarks.Tick(0.016f, r, null, false);
            Assert.AreEqual(1, v.RunnerMarks.Shown);
            Assert.AreEqual(901, v.RunnerMarks.IdAt(0));
        }

        [Test] public void RunnerTell_ClearsWithTheFlag_AndWhenItDies()
        {
            var r = Make(); var v = NewView(r); var e = AddWalker(r, 901, 20f, true);
            v.RunnerMarks.Tick(0.016f, r, null, false); Assert.AreEqual(1, v.RunnerMarks.Shown);
            e.Runner = false; v.RunnerMarks.Tick(0.016f, r, null, false);
            Assert.AreEqual(0, v.RunnerMarks.Shown, "a peeled runner loses its chevron");
            Assert.AreEqual(-1, v.RunnerMarks.IdAt(0));
            e.Runner = true; v.RunnerMarks.Tick(0.016f, r, null, false); Assert.AreEqual(1, v.RunnerMarks.Shown);
            e.Alive = false; v.RunnerMarks.Tick(0.016f, r, null, false);
            Assert.AreEqual(0, v.RunnerMarks.Shown, "a dead runner loses it");
        }

        [Test] public void RunnerTell_LineToTheTruck_OnlyWithin60m()
        {
            var r = Make(); var v = NewView(r); AddWalker(r, 901, 30f, true); AddWalker(r, 902, 90f, true);
            v.RunnerMarks.Tick(0.016f, r, null, false);
            Assert.AreEqual(2, v.RunnerMarks.Shown);
            Assert.IsTrue(v.RunnerMarks.LineShown(0), "30 m out: the pointer shows");
            Assert.IsFalse(v.RunnerMarks.LineShown(1), "90 m out: the chevron alone");
            Assert.IsTrue(RunnerFeel.LineDue(60f)); Assert.IsFalse(RunnerFeel.LineDue(60.5f));
        }

        [Test] public void Radio_AFirstRunner_IsDz33sCall_Once()
        {
            var r = Make(); var p = new RacePicker();
            Assert.AreNotEqual(RaceBeat.RunnerSeen, p.Watch(0.1f, r), "no runner, no call");
            AddWalker(r, 901, 20f, true);
            RaceBeat got = RaceBeat.None; for (int i = 0; i < 20 && got != RaceBeat.RunnerSeen; i++) got = p.Watch(0.1f, r);
            Assert.AreEqual(RaceBeat.RunnerSeen, got);
            for (int i = 0; i < 6; i++) Assert.AreNotEqual(RaceBeat.RunnerSeen, p.Watch(0.1f, r), "once a raid");
            Assert.AreEqual(KrewSpeaker.Dz33, RaceLines.Speaker(RaceBeat.RunnerSeen));
        }

        // ---- the radio

        [Test] public void Radio_ASealedDoor_IsDz33sCall()
        {
            var r = WithRecords(HazardKind.Drop); var p = new RacePicker();
            Assert.AreEqual(RaceBeat.DoorSealed, p.Note(Ev(HlEv.DoorShut, 5, 3), r));
            Assert.AreEqual(KrewSpeaker.Dz33, RaceLines.Speaker(RaceBeat.DoorSealed));
        }

        [Test] public void Radio_ADropThatKilled_CallsTheCrush()
        {
            var r = WithRecords(HazardKind.Drop); var p = new RacePicker();
            p.Note(new HlEvent { Type = HlEv.HazardFire, A = 3, B = (int)HazardKind.Drop }, r);
            p.Note(Ev(HlEv.EnemyKilled, 9), r);
            Assert.AreEqual(RaceBeat.HazardCrush, p.Note(new HlEvent { Type = HlEv.HazardEnd, A = 3, B = (int)HazardKind.Drop }, r));
        }

        // kr0 2026-11-30 (convoy radio: "reduce number"): the hazard, door and runner calls are silent; the tells on the map carry them
        [Test] public void Radio_TheHazardDoorAndRunnerCalls_AreSilent()
        {
            var w = RaceWords.Load();
            Assert.IsFalse(w.Proposed, "kr0 accepted the lines on the Review Desk 2026-12-01 (as HardlightConvoyRaceFeelTests)");
            foreach (var b in new[] { RaceBeat.HazardNear, RaceBeat.HazardPour, RaceBeat.HazardCrush, RaceBeat.HazardSwing, RaceBeat.DoorAhead, RaceBeat.DoorSealed, RaceBeat.RunnerSeen })
                Assert.IsFalse(w.Has(b), b.ToString());
        }

        // ---- the deep playtest's view fixes

        [Test] public void Barricade_ShootPointer_DueNearTheWall()
        {
            var r = Make(); var b = r.Level.Mission.Barricade; Assume.That(b != null && r.BarOn);
            var m = r.Mechs[0]; m.X = b[0] + 10f; m.Z = b[2];
            Assert.IsTrue(ConvoyRaceText.ShootDue(r, m, out _, out float share));
            Assert.AreEqual(1f, share, 1e-3f, "a whole wall: a full bar");
        }

        [Test] public void Barricade_ShootPointer_GoneWhenTheWallIsDown()
        {
            var r = Make(); var b = r.Level.Mission.Barricade; Assume.That(b != null);
            r.BarOn = false; var m = r.Mechs[0]; m.X = b[0] + 10f; m.Z = b[2];
            Assert.IsFalse(ConvoyRaceText.ShootDue(r, m, out _, out _));
        }

        [Test] public void RepairPod_WearsTheFieldRepairTell_WhenLandedAndNear()
        {
            var r = Make(); var m = r.Mechs[0];
            var pod = new Pod { Id = 1, Type = PodType.Repair, X = m.X + 20f, Y = m.Y, Z = m.Z, Landed = true };
            Assert.IsTrue(ConvoyRaceText.PodTellDue(pod, m));
            Assert.AreEqual("FIELD REPAIR", ConvoyRaceText.PodWord);
        }

        [Test] public void Overclock_HasNoRepairTell()
        {
            var r = Make(); var m = r.Mechs[0];
            Assert.IsFalse(ConvoyRaceText.PodTellDue(new Pod { Type = PodType.Overclock, X = m.X, Z = m.Z, Landed = true }, m));
        }

        [Test] public void GateLens_NeverSitsUnderTheFloorGuard_AndStandsBack()
        {
            Assert.AreEqual(1f + ChaseCamera.GateLensUp, ChaseCamera.GateLensY(0.2f, 1f, 1f), 1e-4f);
            Assert.AreEqual(30f, ChaseCamera.GateLensY(30f, 1f, 1f), 1e-4f, "a lens already high is left alone");
            Assert.Greater(ChaseCamera.GateDistance(19f, 1f), 19f);
            Assert.AreEqual(19f, ChaseCamera.GateDistance(19f, 0f), 1e-4f, "off: the plain chase");
        }

        [Test] public void GateLens_OnWhileAStopIsWorkedNearThePilot()
        {
            var r = Make(); r.DevConvoyTo(1); var m = r.Mechs[0]; m.X = r.Truck.X + 5f; m.Z = r.Truck.Z;
            Assert.IsTrue(ConvoyRaceText.GateCam(r, m));
            m.X = r.Truck.X + ConvoyRaceText.GateCamR + 10f;
            Assert.IsFalse(ConvoyRaceText.GateCam(r, m));
        }

        [Test] public void BayRoof_FadesWithThePilotUnderIt_NotOnIt()
        {
            var roof = new Rect2(100, 100, 130, 120);
            Assert.IsTrue(ConvoyLevelDressing.UnderRoof(roof, 12f, 110f, 1f, 110f));
            Assert.IsFalse(ConvoyLevelDressing.UnderRoof(roof, 12f, 110f, 13f, 110f), "a pilot on the roof keeps it");
            Assert.IsFalse(ConvoyLevelDressing.UnderRoof(roof, 12f, 150f, 1f, 110f));
        }
    }
}
