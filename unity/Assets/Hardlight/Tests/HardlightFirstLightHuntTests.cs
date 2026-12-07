using System;
using System.Collections.Generic;
using Hardlight.Gen;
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
        static List<Enemy> Patrols(Raid r) { var l = new List<Enemy>(); foreach (var e in r.Enemies) if (e.Alive && e.Patrol > 0 && e.Kind == EnemyKind.Drone) l.Add(e); return l; }
        static List<Enemy> Walkers(Raid r) { var l = new List<Enemy>(); foreach (var e in r.Enemies) if (e.Alive && e.Patrol > 0 && e.Kind == EnemyKind.Walker) l.Add(e); return l; }
        static float Plan(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static PilotInput Net(Raid r) { var p = r.Mechs[0]; return PilotInput.Make(0, 0, p.X + 40, p.Y + 4, p.Z, 0).WithVision(true); }   // GDD-D267: Netsight vision
        static PilotInput Trace(Raid r) { var p = r.Mechs[0]; return Net(r).WithSlot(HlTune.PingSlot, p.X, p.Y, p.Z); }
        static void KillPatrols(Raid r) { foreach (var e in Patrols(r)) r.DevKill(e); }

        // ---- the spec

        [Test] public void TheMissionSpec_IsALiberationWithTheFirstLightFlag_AndNoTrainingOfItsOwn()
        {
            var s = RaidSpec.FirstLightMission(1);
            Assert.AreEqual(RaidKind.Liberation, s.Kind); Assert.IsTrue(s.FirstLight); Assert.IsFalse(s.Tutorial);
        }

        [Test] public void TheHunt_EndsOnTheSixthCamera_WithPatrolDronesStillAlive()   // kr0 2026-12-02: "destroyed all the cameras and nothing happened"
        {
            foreach (int seed in new[] { 77, 4, 463827115 })
            {
                var r = Hunt(seed); Run(r, 0.2f);
                Assert.AreEqual(FlPhase.Hunt, r.FlPhase);
                r.DevLibCamBreak(-1);
                Run(r, 1f);
                Assert.AreEqual(0, r.FlCamsLeft, "seed " + seed);
                Run(r, 0.5f);
                Assert.AreEqual(FlPhase.Waves, r.FlPhase, "seed " + seed + ": the hunt cleared though patrol drones were not all down");
                Assert.AreEqual(0, r.FlDronesLeft, "seed " + seed + ": what patrol is left lifts off");
            }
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
            Assert.IsFalse(r.LibCamsShown, "kr0 2026-12-02: no camera shows before Netsight opens"); Assert.AreEqual(FlTune.Cams, r.LibCameras.Count); Assert.IsFalse(r.LibCamsOnMap);
            Assert.IsTrue(r.FlTraceHidden, "GDD-D267: no Trace before vision");
            seen = Run(r, 0.1f, Net(r));
            Assert.AreEqual(FlPhase.Scout, r.FlPhase, "vision on: the hunt waits"); Assert.IsTrue(r.FlNetsightSeen); Assert.IsFalse(r.FlFirstLook); Assert.IsFalse(r.FlTraceHidden, "Dz33 asks for a Trace");
            Assert.AreEqual(1, Count(seen, HlEv.FlNetsightOpened)); Assert.IsFalse(r.LibCamsOnMap);
            seen = Run(r, 0.1f, Trace(r)); seen.AddRange(Run(r, 0.1f, Net(r)));
            Assert.AreEqual(1, Count(seen, HlEv.FlTraced)); Assert.IsTrue(r.FlFirstLook); Assert.IsTrue(r.LibCamsOnMap); Assert.IsFalse(r.LibCamsShown);
            Assert.AreEqual(FlPhase.Scout, r.FlPhase, "traced, vision still on: the hunt waits");
            seen = Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase, "closed: the hunt"); Assert.AreEqual(1, Count(seen, HlEv.FlPhase, (int)FlPhase.Hunt)); Assert.IsTrue(r.LibCamsShown); Assert.IsFalse(r.FlFirstLook);
            r.DevFlClearHunt();
            Assert.AreEqual(FlPhase.Waves, r.FlPhase);
            r.DevLibJump(3); r.DevLibFill(1f); r.DevLibJump(3);
            Assert.AreEqual(FlPhase.Waves, r.FlPhase);
        }

        [Test] public void Scout_SpawnsNothing_AndTheCamerasAreNotHittable_WhileVisionIsOn_AndATracedScoutWaitsAtMostTracedHold()
        {
            var r = Train(); Run(r, 0.1f); r.SkipTutorial(); Run(r, 0.1f);
            Assert.AreEqual(0, Patrols(r).Count); Assert.AreEqual(0, r.FlDronesTotal);
            r.Dev.InfBandwidth = true;
            Run(r, FlTune.ScoutMax - 5f, Net(r));
            Assert.AreEqual(FlPhase.Scout, r.FlPhase, "vision on, no Trace yet: nothing begins");
            Assert.AreEqual(0, Patrols(r).Count); Assert.AreEqual(0, r.FlDronesTotal); Assert.AreEqual(0, r.FlWalkersTotal); Assert.AreEqual(0, r.Pods.Count);
            r.DevLibCamBreak(-1, 0); Assert.AreEqual(0, r.LibCamsBroken, "not hittable before the hunt");
            Run(r, 0.1f, Trace(r)); Run(r, FlTune.TracedHold - 1f, Net(r));
            Assert.AreEqual(FlPhase.Scout, r.FlPhase, "traced, vision held: the hunt waits");
            Run(r, 2f, Net(r));
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase, "GDD-D267 review: held past TracedHold, the hunt begins anyway"); Assert.Greater(Patrols(r).Count, 0);
            r.DevLibCamBreak(0, 0); Assert.AreEqual(1, r.LibCamsBroken, "hittable once the hunt began");
        }

        [Test] public void Scout_RunsOutAfterTheFallback_WithoutNetsight()
        {
            var r = Train(); Run(r, 0.1f); r.SkipTutorial(); Run(r, FlTune.ScoutMax - 1f);
            Assert.AreEqual(FlPhase.Scout, r.FlPhase); Assert.AreEqual(0, Patrols(r).Count);
            Run(r, 2f);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase); Assert.IsFalse(r.FlNetsightSeen);
        }

        [Test] public void DuringTheTraining_TheCamerasCannotBeHit()
        {
            var r = Train(); Run(r, 0.1f);
            r.DevLibCamBreak(-1, 0);
            Assert.AreEqual(0, r.LibCamsBroken, "GDD-D213: not before the box shows them");
        }

        // ---- the four cameras (GDD-D267)

        [Test] public void FourCameras_StandApartOverTheSlums_NotByTheZone_OnWalkableStreets()
        {
            var r = Hunt(); var cs = r.LibCameras;
            Assert.AreEqual(FlTune.Cams, cs.Count); Assert.AreEqual(FlTune.Cams, r.FlCamsTotal); Assert.AreEqual(FlTune.Cams, r.FlCamsLeft);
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
            for (int i = 0; i < FlTune.Cams; i++) { Assert.AreEqual(a.LibCameras[i].X, b.LibCameras[i].X); Assert.AreEqual(a.LibCameras[i].Z, b.LibCameras[i].Z); }
            Run(a, 5f); Run(b, 5f); Assert.AreEqual(a.StateHash(), b.StateHash(), "the hunt is deterministic");
        }

        // ---- the patrol drones

        [Test] public void TwoGroupsOfThreePatrolDrones_DropAtTheHuntsStart_AndAreNoWaveUnits()
        {
            var r = Hunt(); Run(r, 0.2f);
            var ps = Patrols(r);
            Assert.AreEqual(6, ps.Count); Assert.AreEqual(6, r.FlDronesLeft); Assert.AreEqual(6, r.FlDronesTotal);
            int g1 = 0, g2 = 0;
            foreach (var e in ps) { Assert.AreEqual(EnemyKind.Drone, e.Kind); Assert.IsTrue(e.Trickle); Assert.IsFalse(Raid.isWaveUnit(e)); if (e.Patrol == 1) g1++; else g2++; }
            Assert.AreEqual(3, g1); Assert.AreEqual(3, g2);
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

        // ---- the patrol walkers (kr0 2026-12-02, report cc345912)

        [Test] public void ThreePatrolWalkers_DropAtTheHuntsStart_FarFromTheCameras_AndAreNoWaveUnits_NorCountInTheHunt()
        {
            var r = Hunt(); Run(r, 0.2f);
            var ws = Walkers(r);
            Assert.AreEqual(FlTune.PatrolWalkers, ws.Count); Assert.AreEqual(FlTune.PatrolWalkers, r.FlWalkersTotal);
            Assert.AreEqual(6, r.FlDronesLeft, "walkers are not counted among the drones left");
            foreach (var w in ws)
            {
                Assert.IsTrue(w.Trickle); Assert.IsFalse(Raid.isWaveUnit(w));
                foreach (var c in r.LibCameras) Assert.GreaterOrEqual(Plan(w.X, w.Z, c.X, c.Z), FlTune.WalkerApart - 1f, "a post is not by a camera");
            }
        }

        [Test] public void NoPatrolWalkerPost_StandsNearThePilot_SoAnIdleDropIsNotRammed()   // QA 2026-12-07 Q8: seed 1234 posted a walker 14 m from the drop (66 armour in 12 s)
        {
            foreach (int seed in new[] { 77, 4, 463827115, 11, 1234, 99, 5, 2026 })
            {
                var r = new Raid(RaidSpec.FirstLightMission(1), seed, 1); var p = r.Mechs[0];
                var ev = Run(r, 0.2f);
                Assert.AreEqual(FlPhase.Hunt, r.FlPhase, "seed " + seed);
                Assert.AreEqual(FlTune.PatrolWalkers, r.FlWalkersTotal, "seed " + seed + ": the rule still places every walker");
                foreach (var w in Walkers(r)) Assert.GreaterOrEqual(Plan(w.X, w.Z, p.X, p.Z), FlTune.WalkerPilotClear - 1f, "seed " + seed + ": a post by the drop");
                ev.AddRange(Run(r, 12f));
                foreach (var e in ev) Assert.IsFalse(e.Type == HlEv.MechHit && e.B == 1, "seed " + seed + ": a walker rammed the idle pilot at the drop");
            }
        }

        [Test] public void APatrolWalker_PacesItsBeat_UntilAPilotComesNear()
        {
            var r = Hunt(); Run(r, 1f);
            var w = Walkers(r)[0]; float x0 = w.X, z0 = w.Z;
            Run(r, 8f);
            Assert.Greater(Plan(w.X, w.Z, x0, z0), 3f, "it walks"); Assert.IsFalse(w.PatrolHot, "the pilot is far away");
            r.DevTeleport(r.Mechs[0], w.X + 10f, w.Z, w.Y); Run(r, 0.2f);
            Assert.IsTrue(w.PatrolHot, "within 30 m it hunts: walker " + w.X + "," + w.Y + "," + w.Z + " pilot " + r.Mechs[0].X + "," + r.Mechs[0].Y + "," + r.Mechs[0].Z + " alive " + w.Alive);
        }

        [Test] public void ThePatrolWalkers_LiftOffUnpaid_WhenTheHuntIsCleared_AndAreSameForTheSameSeed()
        {
            var a = Hunt(77); var b = Hunt(77); Run(a, 2f); Run(b, 2f);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            var ws = Walkers(a); Assert.Greater(ws.Count, 0);
            a.DevLibCamBreak(-1, 0); KillPatrols(a); Run(a, 0.2f);
            Assert.AreEqual(FlPhase.Waves, a.FlPhase); Assert.AreEqual(0, Walkers(a).Count);
        }

        // ---- the hunt's pods (kr0 2026-12-02, report 6a714ddf)

        [Test] public void TheHuntLaysOverclockPodsRoundTheMap_SpacedApart()
        {
            var r = Hunt(); Run(r, 0.2f);
            int od = 0; var xs = new List<Pod>();
            foreach (var o in r.Pods) if (o.Type == PodType.Overclock) { od++; xs.Add(o); }
            Assert.AreEqual(FlTune.OverdrivePods, od); Assert.AreEqual(FlTune.OverdrivePods, r.FlOverdriveLaid);
            for (int i = 0; i < xs.Count; i++) for (int j = i + 1; j < xs.Count; j++) Assert.GreaterOrEqual(Plan(xs[i].X, xs[i].Z, xs[j].X, xs[j].Z), FlTune.OverdriveApart - 0.1f);
        }

        [Test] public void TheHunt_DropsARepairPodEveryHalfMinute_UpToTheCap()
        {
            var r = Hunt(); Run(r, 0.2f);
            var ev = Run(r, FlTune.PodEvery + 1f);
            Assert.GreaterOrEqual(Count(ev, HlEv.PodMarker), 1, "a pod lands in the hunt");
            int repairs = 0; foreach (var o in r.Pods) if (o.Type == PodType.Repair) repairs++;
            Assert.AreEqual(1, repairs);
            Run(r, FlTune.PodEvery * 6f); repairs = 0; foreach (var o in r.Pods) if (o.Type == PodType.Repair) repairs++;
            Assert.LessOrEqual(repairs, FlTune.PodCap, "never above the cap");
        }

        [Test] public void APlainLiberation_LaysNoHuntPods()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; Run(r, 3f);
            Assert.AreEqual(0, r.FlOverdriveLaid); Assert.AreEqual(0, r.FlWalkersTotal);
        }

        // ---- the snipers (kr0 2026-12-02: "when there are 2 cameras left lets start introducing the sniper")

        [Test] public void WithTwoCamerasLeft_SnipersDropInOnce_AwayFromTheZoneAndTheDrop_AndSayWatchOut()
        {
            var r = Hunt(); Run(r, 3f);
            float dx = r.Mechs[0].X, dz = r.Mechs[0].Z;
            int first = FlTune.Cams - FlTune.SniperAtCamsLeft - 1;   // GDD-D267: 4 cameras: one more than the sniper count stands
            for (int i = 0; i < first; i++) r.DevLibCamBreak(i, 0);
            var ev = Run(r, 0.3f);
            Assert.AreEqual(FlTune.SniperAtCamsLeft + 1, r.FlCamsLeft); Assert.AreEqual(0, Count(ev, HlEv.FlSnipers), "not before two are left"); Assert.AreEqual(0, r.FlSnipersTotal);
            r.DevLibCamBreak(first, 0); ev = Run(r, 0.3f);
            Assert.AreEqual(2, r.FlCamsLeft); Assert.AreEqual(1, Count(ev, HlEv.FlSnipers)); Assert.AreEqual(FlTune.Snipers, r.FlSnipersTotal);
            int n = 0;
            foreach (var e in r.Enemies)
                if (e.Alive && e.Kind == EnemyKind.Sniper)
                {
                    n++; Assert.IsTrue(e.Trickle); Assert.IsFalse(Raid.isWaveUnit(e));
                    Assert.GreaterOrEqual(Plan(e.X, e.Z, r.LibX, r.LibZ), FlTune.SniperFromZone - 1f, "not by the zone");
                    Assert.GreaterOrEqual(Plan(e.X, e.Z, dx, dz), FlTune.SniperFromDrop - 1f, "not by the drop");
                }
            Assert.AreEqual(FlTune.Snipers, n);
            r.DevLibCamBreak(4, 0); ev = Run(r, 0.3f);
            Assert.AreEqual(0, Count(ev, HlEv.FlSnipers), "once");
            Assert.AreEqual(FlTune.PatrolDrones * FlTune.PatrolGroups, r.FlDronesLeft, "snipers are no drones for the hunt's count");
        }

        [Test] public void TheHuntsSnipers_LiftOffUnpaid_WhenTheHuntIsCleared()
        {
            var r = Hunt(); Run(r, 2f);
            for (int i = 0; i < FlTune.Cams - FlTune.SniperAtCamsLeft; i++) r.DevLibCamBreak(i, 0);
            Run(r, 0.3f); Assert.Greater(r.FlSnipersTotal, 0);
            r.DevLibCamBreak(-1, 0); KillPatrols(r); Run(r, 0.3f);
            Assert.AreEqual(FlPhase.Waves, r.FlPhase);
            foreach (var e in r.Enemies) Assert.IsFalse(e.Alive && e.Kind == EnemyKind.Sniper && e.Patrol > 0);
        }

        // ---- the vault by a camera (kr0 2026-12-02: "so the players learn what a vault is")

        [Test] public void CameraZero_StandsByABandTwoVault_WhichOpensInTheHunt()
        {
            var r = Hunt(); Run(r, 0.2f);
            if (r.FlVaultMark < 0) { var sb = new System.Text.StringBuilder(); foreach (var q in r.Level.Marks) if (q.Kind == MarkKind.Vault) sb.Append(q.X + "," + q.Z + " y" + q.Y + " b" + (q.Holds != null && q.Holds.Length > 0 ? q.Holds[0] : -1) + " d" + (int)Plan(q.X, q.Z, r.LibX, r.LibZ) + "; "); Assert.Fail("none: " + sb); }
            var m = r.Level.Marks[r.FlVaultMark]; var c = r.LibCameras[0];
            Assert.LessOrEqual(Plan(c.X, c.Z, m.X + .5f, m.Z + .5f), FlTune.VaultCamHi * 1.6f + 1f, "the camera is by the vault");
            Vault v = null; foreach (var q in r.Vaults) if (q.Mark == r.FlVaultMark) v = q;
            Assert.IsNotNull(v); Assert.AreEqual(LibTune.VaultBand, v.Band); Assert.IsFalse(r.VaultShut(v.Index), "openable in the hunt");
        }

        [Test] public void TheVaultByTheCamera_IsShutDuringTheTraining()
        {
            var r = Train(); Run(r, 0.2f);
            foreach (var v in r.Vaults) Assert.IsTrue(r.VaultShut(v.Index), "every door is shut while the beats run");
        }

        // ---- the hunt's end

        [Test] public void AllButOneCamera_StartNoWaves_EvenWithEveryDroneDown()
        {
            var r = Hunt(); Run(r, 3f);
            for (int i = 0; i < FlTune.Cams - 1; i++) r.DevLibCamBreak(i, 0);
            KillPatrols(r); Run(r, 1f);
            Assert.AreEqual(1, r.FlCamsLeft); Assert.AreEqual(0, r.FlDronesLeft);
            Assert.AreEqual(FlPhase.Hunt, r.FlPhase); Assert.IsFalse(r.LibStarted);
            Run(r, 30f); Assert.IsFalse(r.LibStarted, "past the 12 s a wave waits on"); Assert.AreEqual(0, r.Wave);
        }

        [Test] public void AllSixCameras_WithADroneUp_EndTheHunt_AndTheDronesLiftOff()
        {
            var r = Hunt(); Run(r, 3f);
            Assert.Greater(r.FlDronesLeft, 0);
            r.DevLibCamBreak(-1, 0); Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Waves, r.FlPhase); Assert.AreEqual(0, r.FlDronesLeft);
        }

        [Test] public void TheLastCameraAndTheLastDrone_ClearTheHunt_AndTheWavesStart()
        {
            var r = Hunt(); Run(r, 3f);
            for (int i = 0; i < FlTune.Cams - 1; i++) r.DevLibCamBreak(i, 0);
            KillPatrols(r); Run(r, 0.1f);
            r.DevLibCamBreak(FlTune.Cams - 1, 0);
            var ev = Run(r, 0.1f);
            Assert.AreEqual(FlPhase.Waves, r.FlPhase); Assert.IsFalse(r.FlPre);
            Assert.AreEqual(1, Count(ev, HlEv.FlHuntCleared)); Assert.AreEqual(1, Count(ev, HlEv.FlPhase, (int)FlPhase.Waves));
            Run(r, LibTune.StartAfter + 1f);
            Assert.IsTrue(r.LibStarted, "wave 1 is called after the hunt, as after the beats"); Assert.AreEqual(3, r.LibWaveCount);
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
