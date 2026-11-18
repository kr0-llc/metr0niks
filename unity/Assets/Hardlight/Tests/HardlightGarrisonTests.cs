using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The shared garrison AI (GDD-D129, build plan slice 3). Guards are drones held still (Stag) so only the alert rules move; the Strike kind runs no waves,
    // so nothing else drops. One rule per test. Scripted frames only.
    public class HardlightGarrisonTests
    {
        const float Hz = 60f;

        static Raid Make(int players = 1)
        {
            var r = new Raid(RaidSpec.Uplink(1).With(s => s.Kind = RaidKind.Strike), 77, players);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;   // response drones shoot: nothing here is about armour
            return r;
        }

        // A site whose centre is (dx, dz) from the first mech, with n guards on the street floor, held still.
        static Garrison Site(Raid r, float dx, float dz, int n = 2)
        {
            var m = r.Mechs[0];
            var g = r.AddGarrison(m.X + dx, m.Z + dz);
            for (int i = 0; i < n; i++)
            {
                float x = g.X + i * 3, z = g.Z;
                var e = r.AddGuard(g, EnemyKind.Drone, false, x, r.FloorAt(x, z, 3f, 40), z, i);
                e.Cd = 99; e.Stag = 1e6f;
            }
            return g;
        }

        static void Run(Raid r, float seconds, byte buttons = 0, List<HlEvent> seen = null, System.Action<Raid> each = null)
        {
            var inp = new PilotInput[r.Mechs.Count];
            for (int t = 0; t < (int)(seconds * Hz); t++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = RaidFixtures.Idle(r.Mechs[i], i == 0 ? buttons : (byte)0);
                r.Step(inp); each?.Invoke(r);
                if (seen != null) seen.AddRange(r.Events);
                r.Events.Clear();
            }
        }

        static int Count(List<HlEvent> ev, HlEv t) => ev.Count(e => e.Type == t);

        [Test]
        public void TheRulesAreThePlans()
        {
            var t = new Raid(77, 1).Tune;
            Assert.AreEqual(25f, t.GuardSight); Assert.AreEqual(40f, t.GuardHear);
            Assert.AreEqual(15f, t.ResponseEvery); Assert.AreEqual(4, t.ResponseCap); Assert.AreEqual(20f, t.QuietAfter);
        }

        [Test]
        public void AGuardStaysAtItsPostWhileTheSiteIsQuiet()
        {
            var r = Make(); var g = Site(r, 60, 0, 1);
            var e = r.Enemies[0]; e.Stag = 0;   // free to move: only the guard rule holds it
            float x0 = e.X, y0 = e.Y, z0 = e.Z;
            var ev = new List<HlEvent>();
            Run(r, 6, 0, ev);
            Assert.AreEqual(x0, e.X); Assert.AreEqual(y0, e.Y); Assert.AreEqual(z0, e.Z);
            Assert.AreEqual(0, r.Orbs.Count, "a guard at its post does not shoot");
            Assert.IsFalse(g.Alerted);
        }

        [Test]
        public void ASiteSeesAMechInsideTwentyFiveMetresOnly()
        {
            var r = Make(); var g = Site(r, 31, 0, 1);   // the guard stands 31 m off (the mech's own spawn offset is part of the street)
            var ev = new List<HlEvent>();
            float d = r.Enemies[0].X - r.Mechs[0].X;
            Assert.Greater(d, 25f);
            Run(r, 3, 0, ev);
            Assert.IsFalse(g.Alerted, "beyond GuardSight and quiet: unseen");
            r.Mechs[0].X += d - 20f;   // now 20 m away on the same street
            r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 3f, 40);
            Run(r, 1, 0, ev);
            Assert.IsTrue(g.Alerted);
            var a = ev.First(e => e.Type == HlEv.SiteAlert);
            Assert.AreEqual(0, a.B, "cause: sight");
            Assert.AreEqual(g.Id, a.A);
        }

        [Test]
        public void GunfireWithinFortyMetresAlertsWithoutSight()
        {
            // the guard is 35 m off to the side (beyond sight), the mech fires away from it
            var r = Make(); var g = Site(r, 0, 35, 1);
            var ev = new List<HlEvent>();
            Run(r, 2, 0, ev); Assert.IsFalse(g.Alerted, "silent mech, 35 m: unseen, unheard");
            Run(r, 1, PilotInput.Fire, ev);
            Assert.IsTrue(g.Alerted);
            Assert.AreEqual(1, ev.First(e => e.Type == HlEv.SiteAlert).B, "cause: gunfire");
        }

        [Test]
        public void GunfireBeyondFortyMetresIsNotHeard()
        {
            var r = Make(); var g = Site(r, 0, 46, 1);
            Run(r, 3, PilotInput.Fire);
            Assert.IsFalse(g.Alerted);
        }

        [Test]
        public void AShutOffGuardNeitherSeesNorHears()
        {
            var r = Make(); var g = Site(r, 0, 35, 1);
            r.Enemies[0].Off = 100f;
            Run(r, 2, PilotInput.Fire);
            Assert.IsFalse(g.Alerted);
        }

        [Test]
        public void TheAlertSpreadsToItsOwnSiteOnly()
        {
            var r = Make(); var a = Site(r, 0, 35, 3); var b = Site(r, 0, -90, 2);
            Run(r, 1, PilotInput.Fire);
            Assert.IsTrue(a.Alerted);
            Assert.IsFalse(b.Alerted);
            foreach (var e in r.Enemies.Where(e => e.Site == a.Id)) Assert.IsTrue(e.Alerted, "every guard of the alerted site is up");
            foreach (var e in r.Enemies.Where(e => e.Site == b.Id)) Assert.IsFalse(e.Alerted, "the other site's guards are not");
        }

        [Test]
        public void AGuardKilledInOneBlowStillAlertsItsSite()
        {
            var r = Make(); var g = Site(r, 0, 90, 2);   // 90 m off: unseen, unheard
            Run(r, 1); Assert.IsFalse(g.Alerted);
            var e = r.Enemies[0]; e.Hp = 0; e.Alive = false;   // what a one-hit kill leaves in the list before the end of Step
            var ev = new List<HlEvent>(); Run(r, 1, 0, ev);
            Assert.IsTrue(g.Alerted); Assert.AreEqual(2, ev.First(x => x.Type == HlEv.SiteAlert).B);
        }

        [Test]
        public void AHeavyBlowIsGunfire()
        {
            var r = Make(); var g = Site(r, 0, 35, 1);
            r.Mechs[0].Atb = r.Rules.AtbFill;
            var ev = new List<HlEvent>();
            Run(r, 0.05f, PilotInput.Heavy, ev); Run(r, 1f, 0, ev);
            Assert.IsTrue(ev.Any(x => x.Type == HlEv.Heavy), "the blow landed");
            Assert.IsTrue(g.Alerted, "a heavy blow within GuardHear alerts without the gun firing");
        }

        [Test]
        public void AnUnalertedGuardFallsWhenItsFloorGoes()
        {
            var r = Make(); var m = r.Mechs[0];
            var g = r.AddGarrison(m.X, m.Z + 100);
            float fy = r.FloorAt(g.X, g.Z, 3f, 40);
            var e = r.AddGuard(g, EnemyKind.Walker, false, g.X, fy + 12f, g.Z);
            Run(r, 3f);
            Assert.IsFalse(g.Alerted);
            Assert.Less(e.Y, fy + 1f, "it came down to the street");
        }

        [Test]
        public void AGuardAddedToAnAlertedSiteStartsAlerted()
        {
            var r = Make(); var g = Site(r, 0, 35, 1);
            Run(r, 1, PilotInput.Fire); Assert.IsTrue(g.Alerted);
            var e = r.AddGuard(g, EnemyKind.Drone, false, g.X, r.FloorAt(g.X + 6, g.Z, 3f, 40), g.Z + 6);
            Assert.IsTrue(e.Alerted);
        }

        [Test]
        public void AGuardWhoIsHitAlertsItsSite()
        {
            var r = Make(); var g = Site(r, 0, 90, 2);
            Run(r, 1); Assert.IsFalse(g.Alerted);
            r.Enemies[0].Hp -= 5f;
            var ev = new List<HlEvent>(); Run(r, 1, 0, ev);
            Assert.IsTrue(g.Alerted); Assert.AreEqual(2, ev.First(e => e.Type == HlEv.SiteAlert).B);
        }

        [Test]
        public void TheResponseIsOneDroneEveryFifteenSecondsCappedAtFourFortyToSeventyMetresOut()
        {
            var r = Make(); var g = Site(r, 18, 0, 1);   // a guard in sight, held still: the alert never lapses
            var ev = new List<HlEvent>();
            Run(r, 14.5f, 0, ev); Assert.AreEqual(0, Count(ev, HlEv.ResponseDrop), "none before the first 15 s");
            Run(r, 1f, 0, ev); Assert.AreEqual(1, Count(ev, HlEv.ResponseDrop));
            Run(r, 14f, 0, ev); Assert.AreEqual(1, Count(ev, HlEv.ResponseDrop), "29.5 s: still one");
            Run(r, 1.5f, 0, ev); Assert.AreEqual(2, Count(ev, HlEv.ResponseDrop), "30 s: the second");
            Run(r, 40f, 0, ev);
            int alive = r.Enemies.Count(e => e.Alive && e.RespOf == g.Id);
            Assert.LessOrEqual(alive, 4);
            Assert.AreEqual(4, alive, "the cap is reached by 70 s and holds (the drones are not shot)");
            Assert.AreEqual(4, Count(ev, HlEv.ResponseDrop), "no fifth drone while four live");
            foreach (var d in ev.Where(e => e.Type == HlEv.ResponseDrop))
            {
                float dist = (float)System.Math.Sqrt((d.X - g.X) * (d.X - g.X) + (d.Z - g.Z) * (d.Z - g.Z));
                Assert.GreaterOrEqual(dist, 40f - 1e-3f); Assert.LessOrEqual(dist, 70f + 1e-3f);
            }
        }

        [Test]
        public void AKilledResponseDroneIsReplacedOnTheNextBeatNotAtOnce()
        {
            var r = Make(); var g = Site(r, 18, 0, 1);
            var ev = new List<HlEvent>();
            Run(r, 61f, 0, ev); Assert.AreEqual(4, Count(ev, HlEv.ResponseDrop));
            var d = r.Enemies.First(e => e.RespOf == g.Id); d.Alive = false;
            Run(r, 1f, 0, ev); Assert.AreEqual(4, Count(ev, HlEv.ResponseDrop), "the clock waited at the cap: the next beat is a full 15 s away");
            Run(r, 15f, 0, ev); Assert.AreEqual(5, Count(ev, HlEv.ResponseDrop));
        }

        [Test]
        public void TheSiteGoesQuietTwentySecondsAfterTheLastSightOrGunfire()
        {
            var r = Make(); var g = Site(r, 0, 35, 1);
            var ev = new List<HlEvent>();
            Run(r, 1, PilotInput.Fire, ev); Assert.IsTrue(g.Alerted);
            Run(r, 19f, 0, ev); Assert.IsTrue(g.Alerted, "19 s of silence: still up");
            Assert.AreEqual(0, Count(ev, HlEv.SiteQuiet));
            Run(r, 2f, 0, ev);
            Assert.IsFalse(g.Alerted);
            Assert.AreEqual(1, Count(ev, HlEv.SiteQuiet));
            Assert.IsFalse(r.Enemies.First(e => e.Site == g.Id).Alerted, "the guards stand down");
            int drops = Count(ev, HlEv.ResponseDrop);
            Run(r, 40f, 0, ev); Assert.AreEqual(drops, Count(ev, HlEv.ResponseDrop), "no response while quiet");
        }

        [Test]
        public void GunfireKeepsTheSiteUp()
        {
            var r = Make(); var g = Site(r, 0, 35, 1);
            Run(r, 30f, PilotInput.Fire); Assert.IsTrue(g.Alerted, "firing every tick for 30 s never lets it go quiet");
        }

        [Test]
        public void ASecondAlertCountsAndTheResponseScalesWithMul()
        {
            var r = Make(); var g = Site(r, 0, 35, 1);
            Run(r, 1, PilotInput.Fire); Assert.AreEqual(1, g.Alerts);
            Run(r, 21f); Assert.IsFalse(g.Alerted);
            g.Mul = 2f;   // the Strike sets this on a second alert
            Run(r, 1, PilotInput.Fire); Assert.AreEqual(2, g.Alerts);
            var ev = new List<HlEvent>(); Run(r, 8f, PilotInput.Fire, ev);
            Assert.GreaterOrEqual(Count(ev, HlEv.ResponseDrop), 1, "Mul 2 halves the beat: 7.5 s");
        }

        [Test]
        public void CoopRunsGiveTheSameHash()
        {
            ulong Go()
            {
                var r = Make(2); Site(r, 0, 35, 2);
                Run(r, 25f, PilotInput.Fire);
                return r.StateHash();
            }
            Assert.AreEqual(Go(), Go());
        }

        [Test]
        public void GarrisonStateIsHashedOnlyOnceASiteExists()
        {
            ulong none = Make().StateHash();
            var r = Make(); Site(r, 0, 90, 1);
            Assert.AreNotEqual(none, r.StateHash());
        }
    }
}
