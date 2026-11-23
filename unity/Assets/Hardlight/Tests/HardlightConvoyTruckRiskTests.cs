using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 (9), Convoy round 2 step 4: the truck is at risk. Half of each leg's door walkers run for the truck until a pilot hurts them or comes near, so a
    // solo pilot who stands off still sees the truck lose armour (deep playtest: the truck never fell under 987/1200 while the pilot died). One rule per test.
    public class HardlightConvoyTruckRiskTests
    {
        // A drop out of one door 60 m ahead: act 2's three bodies are a drone and two walkers, so one runner.
        static Raid Drop()
        {
            var r = HardlightConvoyDoorTests.WithDoors(60f); r.Act = 2;
            r.segmentDrop();
            return r;
        }

        static Enemy Runner(Raid r) => r.Enemies.First(e => e.Runner);

        [Test]
        public void EveryOtherDoorWalker_IsARunner_AndTheClamperIsNot()
        {
            var r = Drop();
            var walkers = r.Enemies.Where(e => e.Kind == EnemyKind.Walker).ToList();
            Assert.AreEqual(2, walkers.Count);
            Assert.AreEqual(1, walkers.Count(w => w.Runner), "share 0.5: every other one");
            Assert.IsTrue(walkers[1].Runner, "the second");
            r.Enemies.Clear(); r.dropClamper(0);
            Assert.IsFalse(r.Enemies.Any(e => e.Runner), "the clamper already hunts the truck and takes no share");
        }

        [Test]
        public void ARunner_HuntsTheTruck_UntilAPilotComes()
        {
            var r = Drop(); var e = Runner(r);
            Assert.AreSame(r.TruckMech, r.huntTarget(e));
            // a pilot nearer the runner than the truck would normally draw it; the flag keeps it on the truck
            Put(r, 0, e.X + 15f, e.Z); Assert.AreSame(r.TruckMech, r.huntTarget(e), "the pilot is 15 m off, beyond the peel");
        }

        [Test]
        public void ARunnerAPilotShoots_SwitchesToThatPilot()
        {
            var r = Drop(); var e = Runner(r);
            Put(r, 0, e.X + 15f, e.Z);
            r.hitEnemy(e, 1f, 0, HitKind.Light, Grade.None);
            Assert.IsFalse(e.Runner);
            Assert.AreSame(r.Mechs[0], r.huntTarget(e), "the shooter is the nearer body now");
        }

        [Test]
        public void ARunnerHitByAnEnemy_StaysOnTheTruck()
        {
            var r = Drop(); var e = Runner(r);
            r.hitEnemy(e, 1f, -1, HitKind.Collapse, Grade.None);
            Assert.IsTrue(e.Runner, "only a pilot's hit peels it");
        }

        [Test]
        public void ARunnerAPilotWalksUpTo_DoesNotPeel_UnderNineC()   // GDD-D195 (9c), Proposed: only a hit peels (TruckRunPeel 0)
        {
            var r = Drop(); var e = Runner(r); r.Tune.TruckRunPeel = 0f;
            Put(r, 0, e.X + 2f, e.Z); r.Mechs[0].Y = e.Y; r.peelRunners(); Assert.IsTrue(e.Runner, "2 m on its floor, no hit: still running for the truck");
        }

        [Test]
        public void WithTheAcceptedPeel_ARunnerAPilotWalksUpTo_Peels_At10m_OnItsLevel()   // (9) and (9b) as kr0 accepted them: TruckRunPeel 10, the one-line revert
        {
            var r = Drop(); var e = Runner(r);
            Put(r, 0, e.X + 10.5f, e.Z); r.peelRunners(); Assert.IsTrue(e.Runner, "10.5 m: still running");
            Put(r, 0, e.X + 9.5f, e.Z); r.Mechs[0].Y = e.Y + 10f; r.peelRunners(); Assert.IsTrue(e.Runner, "9.5 m but 10 m up (a roof, the crane deck): still running");
            Put(r, 0, e.X + 9.5f, e.Z); r.Mechs[0].Y = e.Y; r.peelRunners(); Assert.IsFalse(e.Runner, "9.5 m on its floor: peeled");
        }

        [Test]
        public void AnIdleSoloPilot40mFromTheTruck_SeesTheTruckLoseArmourWithin60s()
        {
            var r = Stage(1, 1); r.DevConvoyLeave(); r.Act = 2; r.Truck.Shield = 0f;
            var t = r.Truck; Put(r, 0, t.X - t.Dx * 40f, t.Z - t.Dz * 40f);
            float full = t.Armor; int tick = 0;
            Run(r, 60f, each: d => { if (tick % 1200 == 0) d.segmentDrop(); tick++; });
            Assert.Less(r.Truck.Armor, full, "the runners reached it");
            Assert.AreEqual(RaidState.Playing, r.State);
        }

        [Test]
        public void TheRunnerFlagIsHashed_AndHostAndReplayAgree()
        {
            Raid Play()
            {
                var r = Drop(); var e = Runner(r);
                for (int i = 0; i < 600 && r.State == RaidState.Playing; i++)
                {
                    var inp = new PilotInput[r.Mechs.Count];
                    for (int k = 0; k < inp.Length; k++) { r.Mechs[k].Heat = 0; inp[k] = RaidFixtures.Idle(r.Mechs[k]); }
                    r.Step(inp);
                }
                return r;
            }
            var a = Play(); var b = Play();
            Assert.AreEqual(a.StateHash(), b.StateHash(), "host and replay");
            var c = Drop(); var h0 = c.StateHash(); var e0 = Runner(c);
            e0.Runner = false; Assert.AreNotEqual(h0, c.StateHash(), "the flag is part of the state");
        }

        [Test]
        public void TheNewKnobs_RideTheWire()
        {
            var t = MissionTune.Default; Assert.AreEqual(0.5f, t.TruckRunShare); Assert.AreEqual(10f, t.TruckRunPeel, "GDD-D195 (9)/(9b) as accepted; (9c) would set 0");
            var back = MissionTune.FromArray(t.With(x => x.TruckRunShare = 1f).ToArray());
            Assert.AreEqual(1f, back.TruckRunShare);
        }

        [Test]
        public void ARamOnTheTruck_NamesItsAttacker_AndTheStateHashDoesNotCareWho()   // stats attribution only (the sweep's runner share)
        {
            Raid Hit(int by)
            {
                var r = Stage(1, 1); r.Truck.Shield = 0f; r.Events.Clear();
                r.hitMech(r.TruckMech, 5f, 1, r.Truck.X, r.Truck.Y + 2f, r.Truck.Z, by);
                return r;
            }
            var a = Hit(-1); var b = Hit(77);
            var ev = b.Events.First(e => e.Type == HlEv.TruckHit);
            Assert.AreEqual(77, ev.A, "the TruckHit names the attacker");
            Assert.AreEqual(a.Truck.Armor, b.Truck.Armor, "the same damage");
            Assert.AreEqual(a.StateHash(), b.StateHash(), "who hit it is not state");
        }
    }
}
