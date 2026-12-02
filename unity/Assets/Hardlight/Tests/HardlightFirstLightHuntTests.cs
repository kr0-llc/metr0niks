using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 2026-12-02 (First Light, the onboarding mission): op 1's first mission is the Liberation machinery with a hunt first. After the training (TRAINING), Dz33 sends
    // the pilot to Netsight (SCOUT); six State cameras and two groups of two patrol drones stand across the slums (HUNT); once every camera and every patrol drone is down
    // the waves officially start (WAVES: three waves, three zone segments) and LIBERATED opens the extract prompt (EXTRACT). A plain Liberation is untouched.
    // Engine-free, one rule per test.
    public class HardlightFirstLightHuntTests
    {
        const int Hz = 60;

        static Raid Hunt(int seed = 77, int players = 1) { var r = new Raid(RaidSpec.FirstLightMission(1), seed, players); r.Dev.God = true; return r; }
        static Raid Train(int seed = 77) { var r = new Raid(RaidSpec.FirstLightTraining(1), seed, 1); r.Dev.God = true; return r; }

        static List<HlEvent> Run(Raid r, float secs, PilotInput? held = null)
        {
            var seen = new List<HlEvent>(); var inp = new PilotInput[r.Mechs.Count];
            int n = (int)Math.Round(secs * Hz);
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                if (held.HasValue) inp[0] = held.Value;
                r.Step(inp);
                seen.AddRange(r.Events); r.Events.Clear();
            }
            return seen;
        }

        static int Count(List<HlEvent> ev, HlEv t, int a = -1) { int n = 0; foreach (var e in ev) if (e.Type == t && (a < 0 || e.A == a)) n++; return n; }
        static List<Enemy> Patrols(Raid r) { var l = new List<Enemy>(); foreach (var e in r.Enemies) if (e.Alive && e.Patrol > 0) l.Add(e); return l; }
        static float Plan(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static PilotInput Net(Raid r) { var p = r.Mechs[0]; return PilotInput.Make(0, 0, p.X + 40, p.Y + 4, p.Z, PilotInput.Netsight); }
        static void KillPatrols(Raid r) { foreach (var e in Patrols(r)) r.DevKill(e); }

        // ---- the spec

        [Test] public void TheMissionSpec_IsALiberationWithTheFirstLightFlag_AndNoTrainingOfItsOwn()
        {
            var s = RaidSpec.FirstLightMission(1);
            Assert.AreEqual(RaidKind.Liberation, s.Kind); Assert.IsTrue(s.FirstLight); Assert.IsFalse(s.Tutorial);
        }

        [Test] public void APlainLiberation_RunsNoHunt()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; Run(r, 3f);
            Assert.IsFalse(r.FlOn); Assert.IsFalse(r.FlPre); Assert.AreEqual(0, r.FlCamsTotal); Assert.AreEqual(0, r.FlDronesLeft);
            Assert.AreEqual(LibTune.Cameras, r.LibCameras.Count, "the map's three cameras by the zone"); Assert.AreEqual(5, r.LibWaveCount);
            Assert.AreEqual(0, Patrols(r).Count);
        }

        // ---- phases

        [Test] public void WithoutATutorial_TheHuntBeginsAtOnce_AndSaysSo()
        {
            var r = Hunt(); var ev = Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase); Assert.IsTrue(r.FlPre);
            Assert.AreEqual(1, Count(ev, HlEv.FlPhase, (int)FlPhase.Hunt));
        }

        [Test] public void ATrainingRun_GoesTrainingScoutHuntWavesExtract_OnScriptedInput()
        {
            var r = Train(); var seen = Run(r, 0.2f);
            Assert.AreEqual(FlPhase.Training, r.FlPhase); Assert.AreEqual(1, Count(seen, HlEv.FlPhase, (int)FlPhase.Training));
            r.SkipTutorial(); seen = Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Scout, r.FlPhase); Assert.AreEqual(1, Count(seen, HlEv.FlPhase, (int)FlPhase.Scout));
            Assert.IsTrue(r.LibCamsShown, "Netsight shows all six from Scout on"); Assert.AreEqual(6, r.LibCameras.Count);
            seen = Run(r, 0.1f, Net(r));
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase); Assert.IsTrue(r.FlNetsightSeen); Assert.AreEqual(1, Count(seen, HlEv.FlPhase, (int)FlPhase.Hunt));
            r.DevFlClearHunt();
            Assert.AreEqual(FlPhase.Waves, r.FlPhase);
            r.DevLibJump(3); r.DevLibFill(1f); r.DevLibJump(3);
            Assert.AreEqual(FlPhase.Waves, r.FlPhase);
        }

        [Test] public void Scout_RunsOutAfterTwentySeconds_WithoutNetsight()
        {
            var r = Train(); Run(r, 0.1f); r.SkipTutorial(); Run(r, FlTune.ScoutMax - 1f);
            Assert.AreEqual(FlPhase.Scout, r.FlPhase);
            Run(r, 2f);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase); Assert.IsFalse(r.FlNetsightSeen);
        }

        [Test] public void DuringTheTraining_TheCamerasCannotBeHit()
        {
            var r = Train(); Run(r, 0.1f);
            r.DevLibCamBreak(-1, 0);
            Assert.AreEqual(0, r.LibCamsBroken, "GDD-D213: not before the box shows them");
        }

        // ---- the six cameras

        [Test] public void SixCameras_StandApartOverTheSlums_NotByTheZone_OnWalkableStreets()
        {
            var r = Hunt(); var cs = r.LibCameras;
            Assert.AreEqual(FlTune.Cams, cs.Count); Assert.AreEqual(6, r.FlCamsTotal); Assert.AreEqual(6, r.FlCamsLeft);
            for (int i = 0; i < cs.Count; i++)
            {
                float d = Plan(cs[i].X, cs[i].Z, r.LibX, r.LibZ);
                Assert.GreaterOrEqual(d, FlTune.CamLo - 0.1f, "camera " + i + " is not by the zone"); Assert.LessOrEqual(d, FlTune.CamHi + 0.1f);
                for (int k = 0; k < i; k++) Assert.GreaterOrEqual(Plan(cs[i].X, cs[i].Z, cs[k].X, cs[k].Z), FlTune.CamApart - 0.1f, $"cameras {k} and {i} stand apart");
                int node = r.Nav.NodeAt(cs[i].X, cs[i].Y - FlTune.LensUp, cs[i].Z);
                Assert.GreaterOrEqual(node, 0, "camera " + i + " over a street node"); Assert.AreNotEqual(float.MaxValue, r.Nav.PathMetres(r.Flow, node), "a mech can walk to camera " + i);
            }
        }

        [Test] public void TheSameSeed_PlacesTheCamerasAlike_ADifferentSeedMayNot()
        {
            var a = Hunt(77); var b = Hunt(77);
            for (int i = 0; i < 6; i++) { Assert.AreEqual(a.LibCameras[i].X, b.LibCameras[i].X); Assert.AreEqual(a.LibCameras[i].Z, b.LibCameras[i].Z); }
            Run(a, 5f); Run(b, 5f); Assert.AreEqual(a.StateHash(), b.StateHash(), "the hunt is deterministic");
        }

        // ---- the patrol drones

        [Test] public void TwoGroupsOfTwoPatrolDrones_DropAtTheHuntsStart_AndAreNoWaveUnits()
        {
            var r = Hunt(); Run(r, 0.2f);
            var ps = Patrols(r);
            Assert.AreEqual(4, ps.Count); Assert.AreEqual(4, r.FlDronesLeft); Assert.AreEqual(4, r.FlDronesTotal);
            int g1 = 0, g2 = 0;
            foreach (var e in ps) { Assert.AreEqual(EnemyKind.Drone, e.Kind); Assert.IsTrue(e.Trickle); Assert.IsFalse(Raid.isWaveUnit(e)); if (e.Patrol == 1) g1++; else g2++; }
            Assert.AreEqual(2, g1); Assert.AreEqual(2, g2);
        }

        [Test] public void APatrolDrone_RoamsTowardItsWaypoint_UntilAPilotComesNear()
        {
            var r = Hunt(); Run(r, 4f);
            var d = Patrols(r)[0];
            Assert.IsFalse(d.PatrolHot); Assert.IsTrue(r.FlPatrolTarget(d, out float tx, out float tz));
            float before = Plan(d.X, d.Z, tx, tz); float x0 = d.X, z0 = d.Z;
            Run(r, 6f);
            Assert.Greater(Plan(d.X, d.Z, x0, z0), 2f, "it flies");
            Assert.IsFalse(d.PatrolHot, "the pilot is far away");
            r.DevTeleport(r.Mechs[0], d.X + 10f, d.Z, null); Run(r, 0.2f);
            Assert.IsTrue(d.PatrolHot, "within 40 m it hunts");
        }

        // ---- the hunt's end

        [Test] public void FiveOfSixCameras_StartNoWaves_EvenWithEveryDroneDown()
        {
            var r = Hunt(); Run(r, 3f);
            for (int i = 0; i < 5; i++) r.DevLibCamBreak(i, 0);
            KillPatrols(r); Run(r, 1f);
            Assert.AreEqual(1, r.FlCamsLeft); Assert.AreEqual(0, r.FlDronesLeft);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase); Assert.IsFalse(r.LibStarted);
            Run(r, 30f); Assert.IsFalse(r.LibStarted, "past the 12 s a wave waits on"); Assert.AreEqual(0, r.Wave);
        }

        [Test] public void AllSixCameras_WithADroneUp_StartNoWaves()
        {
            var r = Hunt(); Run(r, 3f);
            r.DevLibCamBreak(-1, 0); Run(r, 0.1f);
            Assert.AreEqual(0, r.FlCamsLeft); Assert.Greater(r.FlDronesLeft, 0);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase);
            foreach (var e in Patrols(r)) Assert.IsTrue(e.PatrolHot, "with the last camera down the drones left come for the pilot");
        }

        [Test] public void TheLastCameraAndTheLastDrone_ClearTheHunt_AndTheWavesStart()
        {
            var r = Hunt(); Run(r, 3f);
            for (int i = 0; i < 5; i++) r.DevLibCamBreak(i, 0);
            KillPatrols(r); Run(r, 0.1f);
            r.DevLibCamBreak(5, 0);
            var ev = Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Waves, r.FlPhase); Assert.IsFalse(r.FlPre);
            Assert.AreEqual(1, Count(ev, HlEv.FlHuntCleared)); Assert.AreEqual(1, Count(ev, HlEv.FlPhase, (int)FlPhase.Waves));
            Run(r, LibTune.StartAfter + 1f);
            Assert.IsTrue(r.LibStarted, "wave 1 is called after the hunt, as after the beats"); Assert.AreEqual(3, r.LibWaveCount);
        }

        [Test] public void LastDroneDownAfterTheCameras_ClearsTheHuntToo()
        {
            var r = Hunt(); Run(r, 3f);
            r.DevLibCamBreak(-1, 0); Run(r, 0.1f);
            KillPatrols(r); var ev = Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Waves, r.FlPhase); Assert.AreEqual(1, Count(ev, HlEv.FlHuntCleared));
        }

        [Test] public void BeforeTheHuntIsCleared_NoWaveUnitExists_NoFill_NoPatrol_AndTheAlertClockStandsStill()
        {
            var r = Hunt(); Run(r, 1f); int pts = r.CrackdownPts;
            r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);
            Run(r, 40f);
            foreach (var e in r.Enemies) Assert.IsFalse(Raid.isWaveUnit(e), "no wave unit");
            Assert.IsFalse(r.LibStarted); Assert.AreEqual(0, r.Wave); Assert.AreEqual(0f, r.LibFill); Assert.AreEqual(0, r.LibInside);
            foreach (var e in r.Enemies) Assert.IsFalse(e.Crack, "no Crackdown patrol");
            Assert.AreEqual(pts, r.CrackdownPts, "the Alert clock does not run in the hunt");
            Assert.IsTrue(r.CrackdownHeld);
        }

        [Test] public void ABrokenCamera_AddsNoCrackdownNoise_AndCallsNoPatrol_InFirstLight()
        {
            var r = Hunt(); Run(r, 3f); int pts = r.CrackdownPts;
            r.DevLibCamBreak(2, 0); var ev = Run(r, 0.2f);
            Assert.AreEqual(0, Count(ev, HlEv.CrackdownDrop)); Assert.AreEqual(pts, r.CrackdownPts); Assert.AreEqual(1, Count(ev, HlEv.LibCamBroken));
        }

        // ---- the waves and the extract

        [Test] public void AfterTheHunt_ThreeWavesAreHeld_ThenLiberated_AndTheExtractPromptOpens()
        {
            var r = Hunt(); Run(r, 2f); r.DevFlClearHunt();
            var inp = new PilotInput[1]; int k = 0; bool lib = false;
            r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);
            for (int t = 0; t < 900 * Hz && r.State == RaidState.Playing && !lib; t++)
            {
                r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.Liberated) lib = true;
                r.Events.Clear();
                if (++k % Hz == 0) foreach (var e in r.Enemies.ToArray()) if (e.Alive && !e.Dropping) r.DevKill(e);
            }
            Assert.IsTrue(lib, "LIBERATED without waiting on any camera"); Assert.AreEqual(3, r.LibWavesEnded);
            Assert.AreEqual(FlPhase.Extract, r.FlPhase); Assert.IsTrue(r.Choosing, "the extract prompt follows");
            Run(r, r.Rules.ChooseTime + 1f); Assert.AreEqual(RaidState.Extracted, r.State);
        }
    }
}
