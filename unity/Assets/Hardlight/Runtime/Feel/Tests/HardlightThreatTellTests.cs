using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Workstream B, readable threats (QA-2, QA-3): the walker ram, the sniper lock and the Bulwark bash are drawn before they land.
    // View rules only. A tell's view state begins on the sim's Tell event and ends on the strike; the ground lane is drawn on the
    // event's frame (well inside 0.1 s); the bash fan faces the Bulwark's heading. One rule per test.
    public class HardlightThreatTellTests
    {
        GameObject go; GroundTells tells; Raid raid;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("tells"); tells = go.AddComponent<GroundTells>();
            raid = new Raid(HlTune.Seed, 1, waves: false);
        }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(go); }

        Enemy Add(EnemyKind kind, EState state, float t, float head = 0f)
        {
            var e = new Enemy { Id = 900 + raid.Enemies.Count, Kind = kind, Alive = true, State = state, T = t, R = 2.7f, H = 7f, X = 10f, Y = 0f, Z = 10f, Head = head, Cx = Mathf.Sin(head), Cz = Mathf.Cos(head) };
            raid.Enemies.Add(e); return e;
        }
        static HlEvent Ev(HlEv type, Enemy e) => new HlEvent { Type = type, A = e.Id, X = e.X, Y = e.Y, Z = e.Z };

        // ---- walker ram

        [Test]
        public void TheRamLaneIsDrawnTheFrameWalkerTellLands()
        {
            var w = Add(EnemyKind.Walker, EState.Tell, HlTune.WalkerTell);
            Assert.AreEqual(0, tells.Lanes);
            tells.OnSim(Ev(HlEv.WalkerTell, w), raid);
            Assert.AreEqual(1, tells.Lanes, "the lane exists before any time passes; the tell is 0.5 s, the budget 0.1 s");
            tells.Tick(0.1f, raid);
            Assert.AreEqual(1, tells.Lanes);
        }

        [Test]
        public void TheRamLaneStaysThroughTheChargeAndEndsOnTheHit()
        {
            var w = Add(EnemyKind.Walker, EState.Tell, HlTune.WalkerTell);
            tells.OnSim(Ev(HlEv.WalkerTell, w), raid);
            w.State = EState.Charge; w.T = HlTune.WalkerCharge; w.HitDone = false;
            tells.Tick(0.05f, raid);
            Assert.AreEqual(1, tells.Lanes, "still on while it runs");
            w.HitDone = true;
            tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.Lanes, "gone on the strike");
        }

        [Test]
        public void TheRamLaneEndsWhenTheWalkerIsStaggeredOrKilled()
        {
            var w = Add(EnemyKind.Walker, EState.Tell, HlTune.WalkerTell);
            tells.OnSim(Ev(HlEv.WalkerTell, w), raid);
            w.State = EState.Recover; tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.Lanes);
            var v = Add(EnemyKind.Walker, EState.Tell, HlTune.WalkerTell);
            tells.OnSim(Ev(HlEv.WalkerTell, v), raid);
            v.Alive = false; tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.Lanes);
        }

        [Test]
        public void TheBossTellDoesNotDrawAWalkerLane()
        {
            var b = Add(EnemyKind.Boss, EState.Tell, 1f);
            tells.OnSim(Ev(HlEv.WalkerTell, b), raid);
            Assert.AreEqual(0, tells.Lanes, "the boss has its own tells");
        }

        [Test]
        public void TheLaneRunsTheLengthOfTheRamAlongItsLine()
        {
            var c = new Vector3[4];
            GroundTells.LaneCorners(new Vector3(5, 1, 5), 0f, 1f, 2f, GroundTells.RamLength, c);
            Assert.AreEqual(HlTune.WalkerChargeSpeed * HlTune.WalkerCharge, GroundTells.RamLength, 1e-4f);
            Assert.AreEqual(5f + GroundTells.RamLength, c[2].z, 1e-3f);
            Assert.AreEqual(4f, Mathf.Abs(c[0].x - c[1].x), 1e-3f, "twice the half width");
        }

        [Test]
        public void TheWalkerRamHasItsDrawnBeats()
        {
            var tellStart = RamPose.Of(EState.Tell, HlTune.WalkerTell);
            var tellEnd = RamPose.Of(EState.Tell, 0f);
            Assert.AreEqual(0f, tellStart.Drop, 1e-4f);
            Assert.Greater(tellEnd.Drop, 0.1f, "it crouches by the strike");
            Assert.Less(tellEnd.Pitch, -10f, "rocking back");
            Assert.Greater(tellEnd.Dig, tellStart.Dig, "the legs dig in");
            var ch = RamPose.Of(EState.Charge, 1f);
            Assert.Greater(ch.Pitch, 0f, "nose down in the run");
            Assert.Greater(ch.GaitMul, 1f);
            var rec0 = RamPose.Of(EState.Recover, HlTune.WalkerRecover); var rec1 = RamPose.Of(EState.Recover, 0f);
            Assert.Greater(rec0.Drop, rec1.Drop, "it rises out of the recovery");
            Assert.AreEqual(0f, RamPose.Of(EState.Hunt, 0f).Drop, 1e-5f);
        }

        // ---- Bulwark bash

        [Test]
        public void TheBashFanStartsOnTheTellAndFacesTheHeading()
        {
            float head = 1.1f;
            var b = Add(EnemyKind.Bulwark, EState.Tell, HlRoster.BashTell, head);
            tells.OnSim(Ev(HlEv.BulwarkTell, b), raid);
            Assert.AreEqual(1, tells.Arcs);
            Assert.IsTrue(tells.TryFacing(b, out var f));
            Assert.AreEqual(Mathf.Sin(head), f.x, 1e-4f); Assert.AreEqual(Mathf.Cos(head), f.y, 1e-4f);
        }

        [Test]
        public void TheBashFanFollowsAHeadingThatTurnsAndEndsWhenTheBlowLands()
        {
            var b = Add(EnemyKind.Bulwark, EState.Tell, HlRoster.BashTell, 0f);
            tells.OnSim(Ev(HlEv.BulwarkTell, b), raid);
            b.Head = 0.3f; tells.Tick(0.1f, raid);
            tells.TryFacing(b, out var f);
            Assert.AreEqual(Mathf.Sin(0.3f), f.x, 1e-4f, "the blow goes where it faces at the strike, so the fan turns with it");
            b.State = EState.Recover; tells.Tick(0.02f, raid);
            Assert.AreEqual(0, tells.Arcs);
        }

        [Test]
        public void TheFanPointsSweepTheShieldArcAboutTheHeading()
        {
            var p = new Vector3[GroundTells.ArcSegments + 2];
            GroundTells.ArcPoints(Vector3.zero, 0.5f, HlRoster.BashHitR, HlRoster.ShieldHalfAngle, p);
            var mid = Vector3.zero; for (int i = 1; i < p.Length; i++) mid += p[i]; mid /= p.Length - 1;
            Assert.AreEqual(0.5f, Mathf.Atan2(mid.x, mid.z), 1e-3f, "the centre of the fan is the heading");
            Assert.AreEqual(HlRoster.BashHitR, new Vector2(p[1].x, p[1].z).magnitude, 1e-3f);
            float ends = Vector3.Angle(p[1], p[p.Length - 1]);
            Assert.AreEqual(HlRoster.ShieldHalfAngle * 2f, ends, 0.5f);
        }

        [Test]
        public void ThePlatePullsBackFurtherThroughTheTellThanBefore()
        {
            float early = BulwarkView.PlateTarget(EState.Tell, HlRoster.BashTell, false), late = BulwarkView.PlateTarget(EState.Tell, 0f, false);
            Assert.Less(late, early);
            Assert.Less(late, -1.2f, "the old flat pull-back was 1.2 m");
            Assert.Greater(BulwarkView.PlateTarget(EState.Recover, 0.3f, false), 0f, "thrust on the blow");
            Assert.AreEqual(0f, BulwarkView.PlateTarget(EState.Recover, 0.3f, true), 1e-5f, "a broken plate does not thrust");
        }

        // ---- sniper lock

        [Test]
        public void TheSniperBeamThickensThroughTheWindUpAndIsFullBeforeTheLock()
        {
            float w0 = SniperView.BeamWidth(HlRoster.SniperWind, true), mid = SniperView.BeamWidth(1.1f, true);
            Assert.Greater(mid, w0);
            Assert.AreEqual(SniperView.ThickWidth, SniperView.BeamWidth(SniperView.ThickAt, true), 1e-4f);
            Assert.Greater(SniperView.ThickAt, HlRoster.SniperLockAt, "full width arrives before the aim locks");
            Assert.AreEqual(SniperView.ThickWidth, SniperView.BeamWidth(0.1f, false), 1e-4f, "no flicker at the end");
        }

        [Test]
        public void TheSniperRingStartsWideAndClosesOntoTheHitRadiusAtTheLock()
        {
            Assert.AreEqual(HlRoster.SniperHitR * SniperView.RingOpen, SniperView.RingRadius(HlRoster.SniperWind), 1e-3f);
            Assert.AreEqual(HlRoster.SniperHitR, SniperView.RingRadius(HlRoster.SniperLockAt), 1e-3f);
            Assert.Less(SniperView.RingRadius(1.0f), SniperView.RingRadius(1.4f));
            Assert.AreEqual(HlRoster.SniperHitR, SniperView.RingRadius(0.1f), 1e-3f, "it stays on the hit radius after the lock");
        }
    
        // ---- review round 1

        [Test]
        public void TheSniperDangerRingIsOnTheGroundWhileItTracks_NotOnlyOnceLocked()
        {
            var parent = new GameObject("p").transform;
            try
            {
                var e = new Enemy { Id = 1, Kind = EnemyKind.Sniper, Alive = true, R = 1f, H = 7.2f, State = EState.Hunt, X = 0, Y = 0, Z = 0, Ax = 0, Ay = 2, Az = 20 };
                var host = EnemyView.Make(parent, e); host.Last = e;
                var view = host.GetComponent<SniperView>();
                Assert.IsNotNull(view);
                e.Wind = HlRoster.SniperWind - 0.1f;
                Assert.Greater(e.Wind, HlRoster.SniperLockAt, "this frame is the tracking phase");
                view.Pose();
                Assert.IsTrue(view.BeamShown);
                Assert.IsTrue(view.RingShown, "the ring is drawn from the first tracking frame");
                e.Wind = 0f; view.Pose();
                Assert.IsFalse(view.RingShown, "and goes with the wind-up");
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        [Test]
        public void ATellDeliveredTwiceDrawsOneLaneAndOneFan()
        {
            var w = Add(EnemyKind.Walker, EState.Tell, HlTune.WalkerTell);
            var b = Add(EnemyKind.Bulwark, EState.Tell, HlRoster.BashTell);
            tells.OnSim(Ev(HlEv.WalkerTell, w), raid); tells.OnSim(Ev(HlEv.WalkerTell, w), raid);
            tells.OnSim(Ev(HlEv.BulwarkTell, b), raid); tells.OnSim(Ev(HlEv.BulwarkTell, b), raid);
            Assert.AreEqual(1, tells.Lanes); Assert.AreEqual(1, tells.Arcs);
        }

        [Test]
        public void LanesAndFansNeverPushOutARunningSlamRing()
        {
            tells.OnSim(new HlEvent { Type = HlEv.BossTell, B = 2, X = 10, Y = 0, Z = 10, X2 = 14, Y2 = 0, Z2 = 10, V = 1.3f }, raid);
            Assert.AreEqual(2, tells.Rings, "the slam ring and the pillar ring");
            for (int i = 0; i < GroundTells.MaxTells + 4; i++)
            {
                var w = Add(EnemyKind.Walker, EState.Tell, HlTune.WalkerTell);
                tells.OnSim(Ev(HlEv.WalkerTell, w), raid);
            }
            Assert.AreEqual(GroundTells.MaxTells, tells.Active);
            Assert.AreEqual(2, tells.Rings, "the oldest lanes went, not the slam");
        }

        [Test]
        public void TheLaneIsAsLongAsTheLiveTunesRam()
        {
            raid.Move.WalkerChargeSpeed = HlTune.WalkerChargeSpeed * 0.5f;
            var w = Add(EnemyKind.Walker, EState.Tell, HlTune.WalkerTell);
            w.Y = 400f;                                                           // above every building: nothing to stop it
            tells.OnSim(Ev(HlEv.WalkerTell, w), raid);
            Assert.IsTrue(tells.TryLength(w, out float len));
            Assert.AreEqual(GroundTells.RamLengthAt(raid.Move.WalkerChargeSpeed), len, 1e-3f);
            Assert.Less(len, GroundTells.RamLength);
        }

        [Test]
        public void TheLaneStopsAtAWall()
        {
            Chunk c = null;
            foreach (var k in raid.District.Chunks) if (k.Kind == ChunkKind.Block && k.MaxY - k.MinY > 4 && k.Cells.Count >= 400) { c = k; break; }   // a building, not a sparse prop (GDD-D121 props are chunks too)
            Assert.IsNotNull(c, "the district has a building");
            float x = c.MinX - 5f, z = c.CentreZ, y = c.MinY;
            float clipped = GroundTells.ClipToWall(raid.District, x, y, z, 1f, 0f, GroundTells.RamLength);
            Assert.Less(clipped, GroundTells.RamLength);
            Assert.LessOrEqual(clipped, 5.01f, "it ends at the wall the ram runs into, or sooner");
            Assert.AreEqual(GroundTells.RamLength, GroundTells.ClipToWall(raid.District, x, 400f, z, 1f, 0f, GroundTells.RamLength), 1e-4f, "open air: the full run");
        }
    }
}
