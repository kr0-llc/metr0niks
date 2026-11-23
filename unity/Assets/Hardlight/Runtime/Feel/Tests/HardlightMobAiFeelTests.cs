using System;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Smarter mobs, feel layer (GDD-D145, D146, D147; juicer 2026-11-19): the cue map, the ground tells, the poses and the caps. View rules only: nothing here steps the
    // sim for its own sake; the tests hand the views the sim's events and states. One rule per test.
    public class HardlightMobAiFeelTests
    {
        GameObject go; GroundTells tells; Raid raid;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("tells"); tells = go.AddComponent<GroundTells>();
            raid = new Raid(HlTune.Seed, 1, waves: false);
        }

        [TearDown]
        public void TearDown() { UnityEngine.Object.DestroyImmediate(go); }

        Enemy Add(EnemyKind kind, EState state, float t, float head = 0f, float x = 10f, float z = 10f)
        {
            var e = new Enemy { Id = 900 + raid.Enemies.Count, Kind = kind, Alive = true, State = state, T = t, R = 2.7f, H = kind == EnemyKind.Boss ? 20f : 7f, X = x, Y = 0f, Z = z, Head = head };
            raid.Enemies.Add(e); return e;
        }
        static HlEvent Ev(HlEv type, Enemy e, int b = 0, float v = 0f, float x2 = 0f) => new HlEvent { Type = type, A = e.Id, B = b, X = e.X, Y = e.Y, Z = e.Z, V = v, X2 = x2 };

        // ---- the cue map and the sounds

        [Test]
        public void TheSfxEnumStaysInsideTheRateGateAndTheNewSoundIsAppended()
        {
            Assert.LessOrEqual(Enum.GetValues(typeof(Sfx)).Length, 128, "the rate gate has 128 slots");
            Assert.Greater((int)Sfx.SprintRev, (int)Sfx.PropRip, "appended: earlier indices did not move");
            var c = HlSynth.Build(Sfx.SprintRev);
            Assert.IsNotNull(c);
            Assert.AreEqual(HlTune.SprintTell + HlTune.SprintTime, c.length, 0.15f, "one clip spans the tell and the run");
            UnityEngine.Object.DestroyImmediate(c);
        }

        [Test]
        public void TheGenericTableIsSilentForTheEventsMobAiFxOwns_AndKeepsTheOlderRoars()
        {
            var owned = new[]
            {
                new HlEvent { Type = HlEv.SquadMove, B = 2 }, new HlEvent { Type = HlEv.Camping, B = 1 }, new HlEvent { Type = HlEv.WalkerSprintTell }, new HlEvent { Type = HlEv.WalkerSprint },
                new HlEvent { Type = HlEv.WalkerStompTell }, new HlEvent { Type = HlEv.BossHurlTell, B = 0 }, new HlEvent { Type = HlEv.BossHurlTell, B = -2 }, new HlEvent { Type = HlEv.BossHurl },
                new HlEvent { Type = HlEv.BossTell, B = 6 }, new HlEvent { Type = HlEv.BossCall, X2 = 1f },
            };
            foreach (var e in owned) { Assert.IsTrue(MobCues.Owns(e), e.Type + " " + e.B); Assert.AreEqual(Sfx.None, FeelCues.For(e).Sound, e.Type + " " + e.B); }
            Assert.IsFalse(MobCues.Owns(new HlEvent { Type = HlEv.BossTell, B = 3 }), "the tick swarm's roar is the roster's");
            Assert.AreEqual(Sfx.BossRoar, FeelCues.For(new HlEvent { Type = HlEv.BossTell, B = 3 }).Sound);
            Assert.AreEqual(Sfx.BossRoar, FeelCues.For(new HlEvent { Type = HlEv.BossCall, X2 = 0f }).Sound, "the enraged swarm still roars");
            Assert.AreEqual(Sfx.BossRoar, FeelCues.For(new HlEvent { Type = HlEv.BossTell, B = 4 }).Sound, "the quake ring's roar is the roster's");
        }

        [Test]
        public void EveryTellIsAsLoudAsItsHit_AndADuckOrAPeekIsABreath()
        {
            Assert.GreaterOrEqual(MobCues.SprintTell.Volume, 0.8f); Assert.GreaterOrEqual(MobCues.StompTell.Volume, TellLoud.Bash); Assert.GreaterOrEqual(MobCues.HurlTell.Volume, 0.9f);
            Assert.Less(MobCues.Duck.Volume, 0.2f); Assert.Less(MobCues.Peek.Volume, 0.2f);
            Assert.Less(MobCues.Duck.Trauma + MobCues.Peek.Trauma, 0.01f, "a drone's duck and peek shake nothing");
            Assert.AreEqual(Sfx.SprintRev, MobCues.SprintTell.Sound);
            Assert.AreEqual(HlRoster.HurlTell, HlRoster.ThrowTell / MobFeel.HurlPitch, 1e-4f, "ThrowWarn is stretched to the hurl's whole tell, so its lock chirp lands on the ring's lock");
            Assert.AreEqual(HlTune.StompTell, HlWarden.StompTell / MobFeel.StompPitch, 1e-4f, "StompWarn is squeezed into the stomp's tell");
        }

        [Test]
        public void ARepeatedPlayOfOneToneIsGated()
        {
            Assert.Greater(MobCues.SprintTell.Gap, 0f); Assert.Greater(MobCues.StompTell.Gap, 0f); Assert.Greater(MobCues.CampOnset.Gap, 0f);
            var gate = new RateGate();
            Assert.IsTrue(gate.Pass((int)Sfx.SprintRev, 1f, MobCues.SprintTell.Gap)); Assert.IsFalse(gate.Pass((int)Sfx.SprintRev, 1.01f, MobCues.SprintTell.Gap));
        }

        [Test]
        public void TheWalkersStompHasItsOwnBlowUnderTheBossWave()
        {
            var stomp = FeelCues.For(new HlEvent { Type = HlEv.Shockwave, B = 2 }); var quake = FeelCues.For(new HlEvent { Type = HlEv.Shockwave, B = 1 });
            Assert.AreEqual(Sfx.Boom, stomp.Sound); Assert.AreEqual(Sfx.WaveRoll, quake.Sound, "the quake ring keeps its roll");
            Assert.Less(stomp.Trauma, quake.Trauma); Assert.Greater(stomp.Trauma, 0f); Assert.IsTrue(stomp.World);
            Assert.Less(stomp.Count, 20, "EventViewsFx adds its own dust ring on top");
        }

        [Test]
        public void TheSlabsLandingIsTheThrowsBoomPitchedLower()
        {
            var drone = ThrowCues.For(new HlEvent { Type = HlEv.LobImpact, B = 0 }); var slab = ThrowCues.For(new HlEvent { Type = HlEv.LobImpact, B = 1 });
            Assert.AreEqual(Sfx.LobBoom, slab.Sound); Assert.AreEqual(drone.Sound, slab.Sound);
            Assert.Less(slab.Pitch, drone.Pitch); Assert.AreEqual(drone.Trauma, slab.Trauma, "the held beat adds its 0.2 on top, under the 0.5 cap");
            Assert.LessOrEqual(slab.Trauma + ThrowFeel.HitTrauma, ThrowFeel.MaxTrauma);
        }

        // ---- the ground tells

        [Test]
        public void TheSprintLaneIsAmberAndItsOwn_NotARamLane()
        {
            var w = Add(EnemyKind.Walker, EState.Sprint, HlTune.SprintTell + HlTune.SprintTime);
            tells.OnSim(Ev(HlEv.WalkerSprintTell, w), raid);
            Assert.AreEqual(1, tells.Runs); Assert.AreEqual(0, tells.Lanes, "the red ram lane is for the ram, which the sprint ends in");
            tells.OnSim(Ev(HlEv.WalkerSprintTell, w), raid);
            Assert.AreEqual(1, tells.Runs, "a tell delivered twice draws one lane");
            tells.Tick(0.1f, raid);
            Assert.AreEqual(1, tells.Runs, "still there through the tell");
        }

        [Test]
        public void TheSprintLaneStaysThroughTheRunAndGoesWhenTheSprintDoes()
        {
            var w = Add(EnemyKind.Walker, EState.Sprint, HlTune.SprintTell + HlTune.SprintTime);
            tells.OnSim(Ev(HlEv.WalkerSprintTell, w), raid);
            w.T = HlTune.SprintTime - 0.5f; tells.Tick(0.05f, raid);
            Assert.AreEqual(1, tells.Runs, "running");
            w.State = EState.Recover; w.T = HlTune.SprintRecover; tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.Runs, "it ended in a recover or a ram tell: the lane is gone");
            var v = Add(EnemyKind.Walker, EState.Sprint, HlTune.SprintTell + HlTune.SprintTime);
            tells.OnSim(Ev(HlEv.WalkerSprintTell, v), raid); v.Alive = false; tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.Runs, "a killed walker draws nothing");
        }

        [Test]
        public void TheSprintLaneIsTheRunStillToCome()
        {
            float whole = HlTune.SprintTime * HlTune.SprintSpeed;
            Assert.AreEqual(whole, GroundTells.RunLengthAt(HlTune.SprintTell + HlTune.SprintTime), 1e-3f, "the whole run through the tell");
            Assert.AreEqual(whole, GroundTells.RunLengthAt(HlTune.SprintTime + 0.01f), 0.1f);
            Assert.AreEqual(HlTune.SprintTime * 0.5f * HlTune.SprintSpeed, GroundTells.RunLengthAt(HlTune.SprintTime * 0.5f), 1e-3f, "what is left of it while it runs");
            Assert.GreaterOrEqual(GroundTells.RunLengthAt(0.01f), 2f, "never a speck");
        }

        [Test]
        public void TheStompArcLeavesTheSafeFrontOpen()
        {
            var pts = new Vector3[GroundTells.StompArcPoints]; float head = 1.2f; var fwd = new Vector3(Mathf.Sin(head), 0f, Mathf.Cos(head));
            GroundTells.StompArc(Vector3.zero, head, HlTune.StompR, HlTune.StompFront, pts);
            foreach (var p in pts)
            {
                Assert.AreEqual(HlTune.StompR, p.magnitude, 1e-3f);
                Assert.GreaterOrEqual(Vector3.Angle(fwd, p), HlTune.StompFront - 0.5f, "no point inside the front cone the stomp does not hit");
            }
            Assert.AreEqual(HlTune.StompFront, Vector3.Angle(fwd, pts[0]), 0.5f, "it starts at the cone's edge"); Assert.AreEqual(HlTune.StompFront, Vector3.Angle(fwd, pts[pts.Length - 1]), 0.5f, "and ends at the other");
        }

        [Test]
        public void TheStompDrawsTwoArcsForItsTellAndEndsOnTheBlow()
        {
            var w = Add(EnemyKind.Walker, EState.Stomp, HlTune.StompTell);
            tells.OnSim(Ev(HlEv.WalkerStompTell, w, 0, HlTune.StompTell, HlTune.StompR), raid);
            Assert.AreEqual(2, tells.Grows, "the whole reach and the one growing out to it"); Assert.AreEqual(0, tells.Lanes);
            tells.OnSim(Ev(HlEv.WalkerStompTell, w, 0, HlTune.StompTell, HlTune.StompR), raid);
            Assert.AreEqual(2, tells.Grows, "once");
            tells.Tick(0.3f, raid); Assert.AreEqual(2, tells.Grows);
            w.State = EState.Recover; w.T = HlTune.StompRecover; tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.Grows, "the blow lands: the arcs go");
        }

        [Test]
        public void TheDroneCallDrawsTheTwoBandsAndTheyGoWithTheRoar()
        {
            var b = Add(EnemyKind.Boss, EState.Roar, HlRoster.CallTell);
            tells.OnSim(Ev(HlEv.BossTell, b, 6, HlRoster.CallTell), raid);
            Assert.AreEqual(2, tells.Rings, "the 20 m and the 30 m the drones land between");
            tells.Tick(HlRoster.CallTell + 0.2f, raid);
            Assert.AreEqual(0, tells.Rings);
        }

        [Test]
        public void GroundTellsMakesTheMobPieceOnInit_AndItCountsTheEvents()
        {
            Assert.IsNull(tells.Mobs, "no Init, no piece (the older tests build GroundTells bare)");
            tells.Init(null);
            Assert.IsNotNull(tells.Mobs);
            var w = Add(EnemyKind.Walker, EState.Sprint, HlTune.SprintTell + HlTune.SprintTime);
            tells.OnSim(Ev(HlEv.WalkerSprintTell, w), raid); tells.OnSim(Ev(HlEv.WalkerSprint, w), raid); tells.OnSim(Ev(HlEv.WalkerStompTell, w, 0, HlTune.StompTell, HlTune.StompR), raid);
            Assert.AreEqual(1, tells.Mobs.SprintTells); Assert.AreEqual(1, tells.Mobs.SprintStarts); Assert.AreEqual(1, tells.Mobs.StompTells);
            var boss = Add(EnemyKind.Boss, EState.Hurl, HlRoster.HurlTell);
            tells.OnSim(Ev(HlEv.BossHurlTell, boss, 0, HlRoster.HurlTell), raid); tells.OnSim(Ev(HlEv.BossHurlTell, boss, -2, 0.3f), raid); tells.OnSim(Ev(HlEv.BossHurl, boss), raid);
            Assert.AreEqual(1, tells.Mobs.HurlTells, "the lock (B -2) is not a second tell"); Assert.AreEqual(1, tells.Mobs.Hurls);
        }

        // ---- camping, the flanker, the peek

        [Test]
        public void TheCampRingShowsWhileAMechCampsAndFadesOutAfter()
        {
            bool was = MobFeel.CampRingVisible; MobFeel.CampRingVisible = true;   // hidden by default since kr0's call of 2026-11-21
            try
            {
                tells.Init(null); var mobs = tells.Mobs; var m = raid.Mechs[0];
                mobs.Tick(0.1f, raid); Assert.AreEqual(0, mobs.ActiveCampRings);
                m.Camping = true; m.CampX = m.X; m.CampZ = m.Z;
                mobs.Tick(0.1f, raid); Assert.AreEqual(1, mobs.ActiveCampRings, "up the frame the sim says camping");
                for (int i = 0; i < 6; i++) mobs.Tick(0.1f, raid);
                m.Camping = false;
                mobs.Tick(0.1f, raid); Assert.AreEqual(1, mobs.ActiveCampRings, "it fades, it does not blink off");
                for (int i = 0; i < 12; i++) mobs.Tick(0.1f, raid);
                Assert.AreEqual(0, mobs.ActiveCampRings, "gone in about a second");
            }
            finally { MobFeel.CampRingVisible = was; }
        }

        [Test]
        public void TheCampRingIsHiddenFromThePlayerByDefault()
        {
            Assert.IsFalse(MobFeel.CampRingVisible);
            tells.Init(null); var mobs = tells.Mobs; var m = raid.Mechs[0];
            m.Camping = true; m.CampX = m.X; m.CampZ = m.Z;
            for (int i = 0; i < 5; i++) mobs.Tick(0.1f, raid);
            Assert.AreEqual(0, mobs.ActiveCampRings, "the sim still flags the camper; the view draws nothing");
        }

        [Test]
        public void TheCampRingIsTheBoxTheSimReadsACamperIn()
        {
            Assert.AreEqual(HlTune.CampBox, MobFeel.CampRingR);
            Assert.Less(MobFeel.CampAlpha(0f, false), 0.5f, "a faint ring, never a wall"); Assert.Less(MobFeel.CampAlpha(1.3f, false), 0.5f);
            Assert.AreEqual(MobFeel.CampAlpha(0f, true), MobFeel.CampAlpha(7f, true), "reduced effects: no breathing");
        }

        [Test]
        public void TheFlankersChevronShowsOnlyForMyCampingMechAndOnlyForASlotDrone()
        {
            tells.Init(null); var mobs = tells.Mobs; var m = raid.Mechs[0];
            var d = Add(EnemyKind.Drone, EState.Hunt, 0f, 0f, m.X + 3f, m.Z - 4f); d.Sq = 4; d.Dropping = false;
            mobs.Tick(0.1f, raid); Assert.AreEqual(0, mobs.ActiveChevrons, "not camping: no chevron");
            m.Camping = true; m.CampX = m.X; m.CampZ = m.Z;
            mobs.Tick(0.1f, raid); Assert.AreEqual(1, mobs.ActiveChevrons);
            d.Sq = 3; mobs.Tick(0.1f, raid); Assert.AreEqual(0, mobs.ActiveChevrons, "an ordinary slot is not a flank");
            d.Sq = 4; d.Marked = true; mobs.Tick(0.1f, raid); Assert.AreEqual(0, mobs.ActiveChevrons, "a marked drone has no slot");
            d.Marked = false; d.X = m.X + 900f; mobs.Tick(0.1f, raid); Assert.AreEqual(0, mobs.ActiveChevrons, "out of range");
        }

        [Test]
        public void TheChevronPointsOutwardAtTheBearing()
        {
            var p = new Vector3[3]; var c = new Vector3(5f, 1f, 7f);
            MobFeel.ChevronPoints(c, 0f, 3f, p);
            Assert.Greater(p[1].z, p[0].z); Assert.Greater(p[1].z, p[2].z, "the tip is the outermost point");
            Assert.AreEqual(c.x, p[1].x, 1e-4f); Assert.AreEqual(p[0].x - c.x, -(p[2].x - c.x), 1e-4f, "symmetric about the bearing");
            MobFeel.ChevronPoints(c, Mathf.PI * 0.5f, 3f, p);
            Assert.Greater(p[1].x, c.x + 2.9f, "bearing +x points along +x");
            Assert.Greater(MobFeel.ChevronAlpha(true, 0.01f, false), MobFeel.ChevronAlpha(false, 0.01f, false) - 1e-4f);
            Assert.AreEqual(MobFeel.ChevronAlpha(false, 0.3f, true), MobFeel.ChevronAlpha(true, 0.3f, true), "reduced effects: no beat");
        }

        [Test]
        public void ThePeekIsTwoBlinksAtMostAndNeverAStrobe()
        {
            int rises = 0; bool was = false; float max = 0f;
            for (float t = 0f; t < MobFeel.PeekSeconds + 0.2f; t += 0.005f)
            {
                float f = MobFeel.PeekFlash(t, false); max = Mathf.Max(max, f);
                bool high = f >= MobFeel.PeekMax - 1e-4f;
                if (high && !was) rises++;
                was = high;
            }
            Assert.LessOrEqual(rises, 2, "two blinks"); Assert.LessOrEqual(max, 0.4f + 1e-4f, "never a full flash");
            Assert.LessOrEqual(MobFeel.PeekHz, 5f, "under the strobe rate");
            Assert.AreEqual(0f, MobFeel.PeekFlash(MobFeel.PeekSeconds, false)); Assert.AreEqual(0f, MobFeel.PeekFlash(-1f, false));
            Assert.LessOrEqual(MobFeel.PeekFlash(0.05f, true), 0.2f, "reduced effects: a dim steady glint");
        }

        [Test]
        public void ADuckAndAPeekAreCountedAndAPeekEndsItself()
        {
            tells.Init(null); var mobs = tells.Mobs; var d = Add(EnemyKind.Drone, EState.Hunt, 0f);
            mobs.Tick(0f, raid);                                                                // the first frame of a raid clears the piece
            tells.OnSim(Ev(HlEv.SquadMove, d, 1), raid); Assert.AreEqual(1, mobs.Ducks); Assert.AreEqual(0, mobs.Peeking);
            tells.OnSim(Ev(HlEv.SquadMove, d, 2), raid); Assert.AreEqual(1, mobs.Peeks); Assert.AreEqual(1, mobs.Peeking);
            mobs.Tick(MobFeel.PeekSeconds + 0.05f, raid); Assert.AreEqual(0, mobs.Peeking, "the lamp is back to itself");
            for (int i = 0; i < MobFeel.MaxPeekers + 4; i++) tells.OnSim(Ev(HlEv.SquadMove, d, 2), raid);
            Assert.LessOrEqual(mobs.Peeking, MobFeel.MaxPeekers, "capped");
        }

        // ---- the poses

        [Test]
        public void TheWalkerRocksBackAndPawsForTheSprintsTellThenLeansIntoTheRun()
        {
            var start = RamPose.Of(EState.Sprint, HlTune.SprintTell + HlTune.SprintTime); var late = RamPose.Of(EState.Sprint, HlTune.SprintTime + 0.01f); var run = RamPose.Of(EState.Sprint, 1.5f);
            Assert.AreEqual(0f, start.Pitch, 1e-3f); Assert.Less(late.Pitch, -8f, "rocked back by the end of the tell"); Assert.Greater(late.Paw, 20f, "the forelegs paw"); Assert.AreEqual(0f, late.GaitMul);
            Assert.Greater(late.Lamp, start.Lamp, "the back strip flares through the tell");
            Assert.Greater(run.Pitch, 8f, "nose down for the run"); Assert.Greater(run.GaitMul, 1.2f, "a longer stride than a walk"); Assert.AreEqual(0f, run.Paw);
        }

        [Test]
        public void TheWalkerRearsUpForTheStompAndHoldsItForTheBlow()
        {
            var start = RamPose.Of(EState.Stomp, HlTune.StompTell); var top = RamPose.Of(EState.Stomp, 0.01f);
            Assert.AreEqual(0f, start.Lift, 1e-3f); Assert.Greater(top.Lift, 40f, "the forelegs are up at the blow"); Assert.Less(top.Pitch, -20f, "the hull is rocked up"); Assert.Less(top.Drop, 0f, "and rises");
            Assert.AreEqual(0f, top.GaitMul);
            var after = RamPose.Of(EState.Recover, HlTune.StompRecover);
            Assert.Greater(after.Pitch, 0f, "the recover slumps it forward: the slam reads");
        }

        [Test]
        public void TheOlderRamPosesAreUntouched()
        {
            Assert.AreEqual(0f, RamPose.Of(EState.Tell, HlTune.WalkerTell).Pitch, 1e-4f); Assert.AreEqual(22f, RamPose.Of(EState.Charge, 1f).Pitch);
            Assert.AreEqual(1f, RamPose.Of(EState.Hunt, 0f).GaitMul); Assert.AreEqual(0f, RamPose.Of(EState.Charge, 1f).Paw); Assert.AreEqual(0f, RamPose.Of(EState.Charge, 1f).Lift);
        }

        [Test]
        public void TheEliteRaisesItsFistsForTheStompAndLeansIntoTheSprint()
        {
            var stomp = ElitePose.Of(EState.Stomp, 0.01f, 0f, 0f); var tell = ElitePose.Of(EState.Sprint, HlTune.SprintTime + 0.01f, 0f, 0f); var run = ElitePose.Of(EState.Sprint, 1f, 0f, 0f);
            Assert.Less(stomp.ArmRaise, -90f, "both fists overhead"); Assert.Less(stomp.TorsoPitch, -15f);
            Assert.Less(tell.TorsoPitch, 0f); Assert.Greater(run.TorsoPitch, 15f); Assert.Greater(run.GaitMul, 1.2f);
        }

        [Test]
        public void TheBossHoldsTheSlabOverheadOnTheThrowsOwnBeat()
        {
            var b = Add(EnemyKind.Boss, EState.Hurl, HlRoster.HurlTell - 0.5f);
            var c = JuggernautPose.ClocksOf(b);
            Assert.AreEqual(Mathf.RoundToInt(0.5f * JuggernautPose.Hz), c.Throw, "the hold's clock runs on the hurl's own timer");
            Assert.AreEqual(JuggernautPose.Never, c.Grab);
            Assert.IsTrue(Raid.HurlTelling(b));
        }

        [Test]
        public void TheRecoverRiseIsNoLongerThanTheChargesRecover()
        {
            Assert.AreEqual(Mathf.RoundToInt(HlRoster.BossRecover * JuggernautPose.Hz), JuggernautPose.RecoverRise, "BossRecover is 0.7 s, 42 ticks: the legacy gait's rise ends with it");
        }

        // ---- the hurl's ring and the slab

        [Test]
        public void TheHurlRingIsTheThrowRingOnTheHurlsOwnStateAndClock()
        {
            var b = Add(EnemyKind.Boss, EState.Hurl, HlRoster.HurlTell); b.Ax = 40f; b.Ay = 0f; b.Az = 40f;
            var rgo = new GameObject("ring"); var ring = rgo.AddComponent<ThrowTellView>();
            try
            {
                ring.Begin(b.Id, true); Assert.IsTrue(ring.Hurl);
                ring.Tick(FixedClock.Dt, raid, null, 0f);
                Assert.IsTrue(ring.Active); Assert.IsFalse(ring.Locked, "unlocked 1.2 s out");
                Assert.Greater(ring.ReticleRadius, HlRoster.LobFar);
                b.T = HlRoster.LobLock - 0.05f; ring.Tick(FixedClock.Dt, raid, null, 0f);
                Assert.IsTrue(ring.Locked, "it locks on the sim's last 0.35 s"); Assert.AreEqual(HlRoster.LobFar, ring.ReticleRadius, 1e-3f);
                Assert.AreEqual(new Vector3(40f, 0.2f, 40f), ring.AimAt, "on the boss's aim point");
                b.State = EState.Throw; ring.Tick(FixedClock.Dt, raid, null, 0f);
                Assert.IsFalse(ring.Active, "a hurl ring ends when the boss leaves the Hurl state");
                ring.Begin(b.Id); ring.Tick(FixedClock.Dt, raid, null, 0f); Assert.IsTrue(ring.Active, "the drone throw's ring still reads the Throw state"); Assert.IsFalse(ring.Hurl);
            }
            finally { UnityEngine.Object.DestroyImmediate(rgo); }
        }

        [Test]
        public void ASlabLobGetsASlabViewAndADroneLobDoesNot()
        {
            var b = Add(EnemyKind.Boss, EState.Recover, 0.3f);
            var lgo = new GameObject("lobs"); var lv = lgo.AddComponent<LobView>();
            try
            {
                raid.Lobs.Clear();
                raid.Lobs.Add(new Lob { X = 100, Y = 20, Z = 100, Vx = 10, Vy = 0, Vz = 0, T = 1f, Ax = 120, Az = 100, From = b.Id, Slab = true });
                raid.Lobs.Add(new Lob { X = 100, Y = 20, Z = 160, Vx = 10, Vy = 0, Vz = 0, T = 1f, Ax = 120, Az = 160, From = b.Id, Slab = false });
                lv.Tick(FixedClock.Dt, raid, 0f);
                Assert.AreEqual(2, lv.Active);
                int slabs = 0; for (int i = 0; i < lv.Active; i++) if (lv.IsSlab(i)) slabs++;
                Assert.AreEqual(1, slabs, "one slab, one drone");
                raid.Lobs.Clear(); lv.Tick(FixedClock.Dt, raid, 0f); Assert.AreEqual(0, lv.Active, "gone the frame the lobs land");
            }
            finally { UnityEngine.Object.DestroyImmediate(lgo); }
        }

        [Test]
        public void TheNewSoundsGoThroughTheAudioSoNothingPlaysInAnAutomatedRun()
        {
            // The rule: every sound is HlAudio.Play (AudioGate.Muted silences the voice) and MobAiFx owns no AudioSource and no music.
            var src = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Hardlight/Runtime/Feel", "MobAiFx.cs"));
            Assert.IsFalse(src.Contains("AddComponent<AudioSource>"), "no source of its own");
            Assert.IsFalse(src.Contains("HlMusic"), "no music");
            Assert.IsTrue(src.Contains("feel.Audio.Play"));
        }

        // ---- the Crackdown strip's juice (kr0 2026-11-20, BOARD Review Desk rulings item 6): view curves only, the sim's tier is read as is

        [Test]
        public void ACrackdownTierUp_PulsesTheStripTo1point3_AndSettlesIn0point6s()
        {
            Assert.AreEqual(1.3f, Hardlight.Runtime.Ui.CrackdownStrip.Pulse(0f, false), 1e-4f);
            Assert.Greater(Hardlight.Runtime.Ui.CrackdownStrip.Pulse(0.3f, false), 1f);
            Assert.AreEqual(1f, Hardlight.Runtime.Ui.CrackdownStrip.Pulse(0.6f, false), 1e-4f);
        }

        [Test]
        public void ReducedEffects_KeepTheCrackdownStripStill()
        {
            Assert.AreEqual(1f, Hardlight.Runtime.Ui.CrackdownStrip.Pulse(0f, true), "no pulse");
            Assert.AreEqual(0f, Hardlight.Runtime.Ui.CrackdownStrip.Shimmer(0.2f, true, true), "no shimmer");
            Assert.AreEqual(Hardlight.Runtime.Ui.CrackdownStrip.Red, Hardlight.Runtime.Ui.CrackdownStrip.TickFlash(0f, true), "no white flash");
            Assert.AreEqual(0.7f, Hardlight.Runtime.Ui.CrackdownStrip.Ease(0.2f, 0.7f, 0.016f, true), 1e-5f, "the fill snaps");
            Assert.LessOrEqual(Hardlight.Runtime.Ui.CrackdownStrip.Glow(0f, true), Hardlight.Runtime.Ui.CrackdownStrip.GlowPeak * 0.35f + 1e-4f, "the edge glow at a third");
        }

        [Test]
        public void TheTopEdgeGlow_LastsFourTenthsOfASecond()
        {
            Assert.Greater(Hardlight.Runtime.Ui.CrackdownStrip.Glow(0f, false), 0.4f);
            Assert.AreEqual(0f, Hardlight.Runtime.Ui.CrackdownStrip.Glow(0.4f, false));
            Assert.AreEqual(0f, Hardlight.Runtime.Ui.CrackdownStrip.Glow(99f, false), "nothing before the first tier");
        }

        [Test]
        public void TheCrackdownBar_ShimmersOnlyInTheLast10PercentBeforeTheNextTier()
        {
            int t1 = HlTune.CrackTierAt(1), t2 = HlTune.CrackTierAt(2);   // GDD-D158: no top tier (implementer compile fix)
            Assert.IsFalse(Hardlight.Runtime.Ui.CrackdownStrip.NearNext(t1 / 2, 0));
            Assert.IsTrue(Hardlight.Runtime.Ui.CrackdownStrip.NearNext(t1 - 1, 0));
            Assert.IsFalse(Hardlight.Runtime.Ui.CrackdownStrip.NearNext(t1 + 1, 1), "just past a tier is calm again");
            Assert.IsTrue(Hardlight.Runtime.Ui.CrackdownStrip.NearNext(t2 - 1, 1));
            Assert.IsTrue(Hardlight.Runtime.Ui.CrackdownStrip.NearNext(HlTune.CrackTierAt(41) - 1, 40), "there is always a next tier");
            Assert.AreEqual(0f, Hardlight.Runtime.Ui.CrackdownStrip.Shimmer(0.2f, false, false));
        }

        [Test]
        public void TheCrackdownFill_EasesToTheMeter_WithoutOvershoot()
        {
            float f = 0f;
            for (int i = 0; i < 120; i++) { f = Hardlight.Runtime.Ui.CrackdownStrip.Ease(f, 0.5f, 1f / 60f, false); Assert.LessOrEqual(f, 0.5f + 1e-5f); }
            Assert.AreEqual(0.5f, f, 0.01f, "there in about a second");
            Assert.Less(Hardlight.Runtime.Ui.CrackdownStrip.Ease(0f, 0.5f, 1f / 60f, false), 0.1f, "not a jump");
        }

        [Test]
        public void ACrackdownTierUp_PlaysAShortSirenSting_NotAShake()
        {
            var cue = RosterCues.For(new HlEvent { Type = HlEv.CrackdownTier, A = 2 });
            Assert.AreEqual(Sfx.FarSiren, cue.Sound, "the city's siren, the State answering");
            Assert.Greater(cue.Pitch, 1.4f, "sped up into a sting");
            Assert.IsFalse(cue.World); Assert.AreEqual(0f, cue.Trauma); Assert.AreEqual(0f, cue.Flash);
            Assert.Greater(cue.Gap, 1f, "a jump over several tiers sounds once");
        }

        // ---- the Juggernaut's shoulder bash (GDD-D147 (7); juicer 2026-11-20)

        Enemy ShoulderBoss(float left)
        {
            var b = Add(EnemyKind.Boss, EState.Hunt, 0f); b.ShoulderT = left; b.BlockCd = 30f; b.Aux = 30f; b.Phase = 1; return b;
        }

        [Test]
        public void TheShoulderTellDrawsItsRingAndAClosingRing_AndBothGoOnTheBash()
        {
            var b = ShoulderBoss(HlRoster.ShoulderTell);
            tells.OnSim(Ev(HlEv.BossTell, b, 7, HlRoster.ShoulderTell, HlRoster.ShoulderR), raid);
            Assert.AreEqual(2, tells.ShoulderRings, "the bash's reach and the ring closing on the boss");
            tells.OnSim(Ev(HlEv.BossTell, b, 7, HlRoster.ShoulderTell, HlRoster.ShoulderR), raid);
            Assert.AreEqual(2, tells.ShoulderRings, "a tell delivered twice draws one pair");
            b.ShoulderT = 0.3f; tells.Tick(0.4f, raid);
            Assert.AreEqual(2, tells.ShoulderRings, "still telling");
            b.ShoulderT = 0f; tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.ShoulderRings, "the bash lands: the rings go");
        }

        [Test]
        public void ACancelledShoulderTell_TakesItsRingsAtOnce()
        {
            var b = ShoulderBoss(HlRoster.ShoulderTell);
            tells.OnSim(Ev(HlEv.BossTell, b, 7, HlRoster.ShoulderTell, HlRoster.ShoulderR), raid);
            b.ShoulderT = 0f;
            tells.OnSim(Ev(HlEv.BossTell, b, 7, 0f, HlRoster.ShoulderR), raid);
            Assert.AreEqual(0, tells.ShoulderRings, "V 0 is the stagger's or the Blackout's cancel");
        }

        [Test]
        public void TheClosingRing_RunsFromTheReachOntoTheBody_FasterAtTheEnd()
        {
            float reach = HlRoster.ShoulderR, body = 4f;
            Assert.AreEqual(reach, GroundTells.ShoulderClose(reach, body, 0f), 1e-4f);
            Assert.AreEqual(body, GroundTells.ShoulderClose(reach, body, 1f), 1e-4f);
            float last = reach + 1f, lastStep = 0f;
            for (int i = 0; i <= 10; i++)
            {
                float r = GroundTells.ShoulderClose(reach, body, i / 10f), step = last - r;
                Assert.Less(r, last); if (i > 1) Assert.GreaterOrEqual(step, lastStep - 1e-4f, "it closes faster as the bash nears");
                last = r; lastStep = step;
            }
        }

        [Test]
        public void TheShoulderTell_IsTheBashWindUpOverItsTell_NotARoar_AndItsCancelCutsIt()
        {
            var tell = FeelCues.For(new HlEvent { Type = HlEv.BossTell, B = 7, V = HlRoster.ShoulderTell, X2 = HlRoster.ShoulderR });
            Assert.AreEqual(Sfx.BashWind, tell.Sound); Assert.AreEqual(HlRoster.ShoulderTell, HlRoster.BashTell / tell.Pitch, 1e-4f, "stretched over the 0.7 s drop");
            Assert.GreaterOrEqual(tell.Volume, TellLoud.Bash); Assert.AreEqual(0f, tell.Trauma, "a tell, not a hit: no shake"); Assert.AreEqual(0f, tell.Punch);
            var cancel = FeelCues.For(new HlEvent { Type = HlEv.BossTell, B = 7, V = 0f });
            Assert.AreEqual(Sfx.BashWind, cancel.Stop, "the cancel only cuts the growl"); Assert.AreEqual(Sfx.None, cancel.Sound); Assert.AreEqual(0f, cancel.Trauma); Assert.AreEqual(Burst.None, cancel.Burst);
        }

        [Test]
        public void TheJuggernautsBash_IsHeavierThanABulwarks_AndStillUnderTheSlam()
        {
            var jug = FeelCues.For(new HlEvent { Type = HlEv.BulwarkBash, B = 1, V = 1, X2 = HlRoster.ShoulderR });
            var bul = FeelCues.For(new HlEvent { Type = HlEv.BulwarkBash, B = 1 });
            Assert.IsTrue(ShoulderCue.IsShoulder(new HlEvent { Type = HlEv.BulwarkBash, X2 = HlRoster.ShoulderR })); Assert.IsFalse(ShoulderCue.IsShoulder(new HlEvent { Type = HlEv.BulwarkBash }));
            Assert.Greater(jug.Trauma, bul.Trauma); Assert.Greater(jug.Count, bul.Count); Assert.Less(jug.Pitch, bul.Pitch);
            Assert.Less(jug.Trauma, FeelCues.For(new HlEvent { Type = HlEv.BossSlam }).Trauma, "the slam stays the loudest thing in the raid");
            Assert.AreEqual(Sfx.BulwarkBash, bul.Sound); Assert.AreEqual(1f, bul.Pitch, "the Bulwark's own bash is untouched");
        }

        [Test]
        public void ABashedPilot_GetsALensKick_AndAPartnersBashDoesNot()
        {
            var mine = FeelCues.For(new HlEvent { Type = HlEv.MechHit, A = 0, B = 7, V = 16f }, 0);
            var plain = FeelCues.For(new HlEvent { Type = HlEv.MechHit, A = 0, B = 1, V = 16f }, 0);
            Assert.Greater(mine.Punch, 0f, "the lens kicks wide as the mech is thrown"); Assert.Greater(mine.Trauma, plain.Trauma); Assert.AreEqual(0f, plain.Punch);
            var theirs = FeelCues.For(new HlEvent { Type = HlEv.MechHit, A = 1, B = 7, V = 16f }, 0);
            Assert.AreEqual(0f, theirs.Punch); Assert.AreEqual(0f, theirs.Trauma);
        }

        [Test]
        public void TheBossDropsItsShoulderThroughTheTell_AndLungesAtTheEnd()
        {
            var d = JuggernautPose.DimsFor(4f);
            var b = ShoulderBoss(0f);
            var calm = JuggernautPose.Compute(b, 100, d);
            Assert.AreEqual(0f, calm.Bash, "no tell, no drop");
            b.ShoulderT = HlRoster.ShoulderTell - 0.3f;
            var mid = JuggernautPose.Compute(b, 100, d);
            Assert.AreEqual(1f, mid.Bash, 1e-4f, "in over ShoulderIn ticks");
            Assert.Less(mid.Roll, calm.Roll - JuggernautPose.ShoulderRoll * 0.9f, "rolled onto the super shoulder");
            b.ShoulderT = 1f / JuggernautPose.Hz;
            var lunge = JuggernautPose.Compute(b, 100, d);
            Assert.Greater(lunge.Lean, mid.Lean, "it lunges into the bash");
        }

        [Test]
        public void TheViewsBossSpeedsAreTheSims()
        {
            Assert.AreEqual(HlRoster.BossSpeed, JuggernautPose.WalkRef, 0.01f); Assert.AreEqual(HlRoster.BossChargeSpeed, JuggernautPose.ChargeRef, 0.01f);   // the frozen JuggernautPoseMain follows (GorillaOff_IsMainsPoseTickForTick)
        }

        // ---- the walker pack (GDD-D149)

        [Test]
        public void ALurkIsABreathVoicedOncePerLurk_AndARushIsCounted()
        {
            tells.Init(null); var mobs = tells.Mobs;
            var w = Add(EnemyKind.Walker, EState.Hunt, 0f); w.Pk = 3;
            tells.OnSim(Ev(HlEv.SquadMove, w, 5), raid); tells.OnSim(Ev(HlEv.SquadMove, w, 5), raid);
            Assert.AreEqual(1, mobs.Lurks, "a new spot in the same lurk is the same slink");
            Assert.Less(MobCues.Lurk.Volume, 0.2f); Assert.Less(MobCues.Lurk.Trauma, 0.01f);
            w.Pk = 0; mobs.Tick(0.1f, raid); w.Pk = 3;
            tells.OnSim(Ev(HlEv.SquadMove, w, 5), raid);
            Assert.AreEqual(2, mobs.Lurks, "a fresh lurk is voiced again");
            tells.OnSim(Ev(HlEv.SquadMove, w, 6), raid);
            Assert.AreEqual(1, mobs.Rushes);
            Assert.AreEqual(Sfx.None, FeelCues.For(new HlEvent { Type = HlEv.SquadMove, B = 5 }).Sound, "the generic table stays silent");
        }

        [Test]
        public void ThePacksCall_IsAShortRadioCue_AndTheBossesLandingIsNotOne()
        {
            tells.Init(null); var mobs = tells.Mobs;
            var w = Add(EnemyKind.Walker, EState.Hunt, 0f); w.Pk = 3;
            tells.OnSim(Ev(HlEv.BossCall, w, 2, 0f, 2f), raid);
            Assert.AreEqual(1, mobs.PackCalls);
            tells.OnSim(Ev(HlEv.BossCall, w, 2, 0f, 1f), raid);
            Assert.AreEqual(1, mobs.PackCalls, "X2 1 is the Juggernaut's drones landing");
            Assert.AreEqual(Sfx.None, FeelCues.For(new HlEvent { Type = HlEv.BossCall, X2 = 2f }).Sound, "MobAiFx voices it at the walker");
            Assert.AreEqual(Sfx.CommsClick, MobCues.PackCall.Sound); Assert.Greater(MobCues.PackCall.Gap, 0.5f); Assert.Less(MobCues.PackCall.Trauma, 0.05f);
        }
    }
}
