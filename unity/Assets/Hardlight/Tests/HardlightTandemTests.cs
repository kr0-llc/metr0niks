using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Workstream G: Tandem (GDD-D98). A Perfect heavy on an enemy within 1.5 s of the partner's Perfect on the same enemy chains: x1.5 damage
    // after the timing grade, the stagger holds 1 s longer, +5 Bandwidth to both; one chain per stagger; co-op only. One rule per test; the hits
    // go straight through Raid.hitEnemy on a walker with a deep health pool, the clock moved by hand.
    public class HardlightTandemTests
    {
        static Raid Pair() => new Raid(HlTune.Seed, 2, false, HlTune.Seed);

        static Enemy Walker(Raid r, float dx = 30)
        {
            var e = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + dx, r.Mechs[0].Z);
            e.Dropping = false; e.Hp = e.MaxHp = 100000; r.Events.Clear();
            return e;
        }

        static float Perfect(Raid r, Enemy e, int by, Grade g = Grade.Perfect) => r.hitEnemy(e, r.Move.PileDmg, by, HitKind.Heavy, g);

        static int Tandems(Raid r) { int n = 0; foreach (var ev in r.Events) if (ev.Type == HlEv.Tandem) n++; return n; }

        static void Wait(Raid r, float s) => r.Tick += (int)Math.Round(s * FixedClock.Hz);

        [Test]
        public void Chains_InsideTheWindow()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); Wait(r, 1.5f); Perfect(r, e, 1);
            Assert.AreEqual(1, Tandems(r));
        }

        [Test]
        public void DoesNotChain_JustPastTheWindow()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); r.Tick += 91; Perfect(r, e, 1);   // 90 ticks is 1.5 s; one tick past it
            Assert.AreEqual(0, Tandems(r));
        }

        [Test]
        public void SameEnemyOnly()
        {
            var r = Pair(); var a = Walker(r, 30); var b = Walker(r, -30);
            Perfect(r, a, 0); Perfect(r, b, 1);
            Assert.AreEqual(0, Tandems(r));
        }

        [Test]
        public void Damage_x1_5OnTheChainedPerfectOnly()
        {
            var r = Pair(); var e = Walker(r);
            var m0 = r.Mechs[0]; var m1 = r.Mechs[1];
            float first = Perfect(r, e, 0);
            Assert.AreEqual((float)Math.Round(r.Move.PileDmg * m0.Stats.DmgMul * m0.Stats.HeavyUp * r.Move.PileMult(Grade.Perfect)), first, "the anchoring Perfect is a plain Perfect");
            float chained = Perfect(r, e, 1);
            float plain = r.Move.PileDmg * m1.Stats.DmgMul * m1.Stats.HeavyUp * r.Move.PileMult(Grade.Perfect) * (1 + HlTune.StaggerTaken);   // the first Perfect staggered it
            Assert.AreEqual((float)Math.Round(plain * 1.5f), chained, "x1.5 on the chained hit");
        }

        [Test]
        public void Stagger_HoldsOneSecondLonger()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); Assert.AreEqual(HlTune.StaggerTime, e.Stag, 1e-5f);
            Perfect(r, e, 1); Assert.AreEqual(HlTune.StaggerTime + 1f, e.Stag, 1e-5f, "2 s");
        }

        [Test]
        public void Bandwidth_Plus5ToBothPilots()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0);
            float a = r.Mechs[0].Bw.Value, b = r.Mechs[1].Bw.Value;
            Perfect(r, e, 1);
            Assert.AreEqual(a + 5f, r.Mechs[0].Bw.Value, 1e-4f, "the anchoring partner");
            Assert.AreEqual(b + 5f, r.Mechs[1].Bw.Value, 1e-4f, "the chaining pilot");
        }

        [Test]
        public void OnePerStagger_TheThirdPerfectDoesNotChain()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); Perfect(r, e, 1); Perfect(r, e, 0);
            Assert.AreEqual(1, Tandems(r), "A, B chains; A again does not");
        }

        [Test]
        public void AfterAChain_TheNextPerfectAnchorsAfresh()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); Perfect(r, e, 1); Perfect(r, e, 0);
            Assert.AreEqual(0, e.PerfBy); Assert.IsFalse(e.Chained, "open question 4: a fresh anchor");
            Perfect(r, e, 1);
            Assert.AreEqual(2, Tandems(r), "alternating Perfects chain every other hit");
        }

        [Test]
        public void OwnPerfects_NeverChain()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); Perfect(r, e, 0); Perfect(r, e, 0);
            Assert.AreEqual(0, Tandems(r));
        }

        [Test]
        public void AGood_NeverChains()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); Perfect(r, e, 1, Grade.Good);
            Assert.AreEqual(0, Tandems(r));
        }

        [Test]
        public void AGood_NeverAnchors()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0, Grade.Good); Perfect(r, e, 1);
            Assert.AreEqual(0, Tandems(r)); Assert.AreEqual(1, e.PerfBy, "the Perfect anchors, the Good did not");
        }

        [Test]
        public void ALightHit_NeverAnchors()
        {
            var r = Pair(); var e = Walker(r);
            r.hitEnemy(e, 10, 0, HitKind.Light, Grade.Perfect);
            Assert.AreEqual(-1, e.PerfBy);
        }

        [Test]
        public void Solo_NeverAnchorsOrChains()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed); var e = Walker(r);
            Perfect(r, e, 0); Perfect(r, e, 0);
            Assert.AreEqual(-1, e.PerfBy, "nothing to hash"); Assert.AreEqual(0, Tandems(r));
        }

        [Test]
        public void Event_NamesTheEnemyTheChainerAndTheAnchor()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 1); r.Events.Clear(); float d = Perfect(r, e, 0);
            var ev = r.Events.Find(x => x.Type == HlEv.Tandem);
            Assert.AreEqual(e.Id, ev.A); Assert.AreEqual(0, ev.B); Assert.AreEqual(1f, ev.X2, "the partner whose Perfect came first"); Assert.AreEqual(d, ev.V);
            Assert.AreEqual(1, r.Stats.Total(0).Tandems);
        }

        [Test]
        public void Kill_IsCreditedToTheChainingPilot()
        {
            var r = Pair(); var e = Walker(r);
            Perfect(r, e, 0); e.Hp = 1; Perfect(r, e, 1);
            Assert.IsFalse(e.Alive); Assert.AreEqual(1, e.LastBy); Assert.AreEqual(1, Tandems(r), "the killing blow still chains");
        }

        [Test]
        public void Hash_CoversTheAnchor()
        {
            var a = Pair(); var ea = Walker(a); var b = Pair(); Walker(b);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            ea.PerfBy = 1; ea.PerfTick = a.Tick;
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        // The fun criterion with numbers that need the feature: a level-4 walker (256 hp) outlives a plain Perfect pair (90 + 135 = 225) and
        // dies to a Tandem pair (90 + 203 = 293). At level 1 (160 hp) any Perfect pair folds it, Tandem or not.
        static Enemy Level4Walker(Raid r)
        {
            var e = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 30, r.Mechs[0].Z); e.Dropping = false;
            e.Hp = e.MaxHp = r.Move.WalkerHp * LevelScale.WalkerHp(r.Rules, 4);
            return e;
        }

        [Test]
        public void ALevel4Walker_OutlivesAPlainPerfectPair()
        {
            var r = Pair(); var e = Level4Walker(r);
            Perfect(r, e, 0); r.Tick += 91; Perfect(r, e, 1);   // outside the window: no chain (the stagger is still on: nothing steps)
            Assert.AreEqual(0, Tandems(r)); Assert.IsTrue(e.Alive, "plain Perfect pair on " + e.MaxHp + " hp");
        }

        [Test]
        public void ALevel4Walker_FallsToATandemPair()
        {
            var r = Pair(); var e = Level4Walker(r);
            Perfect(r, e, 0); Wait(r, 0.5f); Perfect(r, e, 1);
            Assert.AreEqual(1, Tandems(r)); Assert.IsFalse(e.Alive, "Tandem pair on " + e.MaxHp + " hp");
        }

        // A Perfect heavy is never shield-blocked: it always breaks a standing Bulwark shield (shieldStops) and gets through, so it anchors.
        // The plan's "a shield-blocked Perfect does not anchor" cannot happen; what the shield does stop is a Good from the front, which never anchors.
        [Test]
        public void Bulwark_APerfectBreaksTheShieldAndAnchors()
        {
            var r = Pair(); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Bulwark, false, m.X + 20, m.Z); e.Dropping = false; e.Hp = e.MaxHp = 100000;
            e.Head = (float)Math.Atan2(m.X - e.X, m.Z - e.Z);   // facing the mech
            Perfect(r, e, 0);
            Assert.Greater(e.Shield, 0f, "the shield broke"); Assert.AreEqual(0, e.PerfBy, "and the Perfect anchored");
        }

        [Test]
        public void Bulwark_AGoodTheShieldStopsNeverAnchors()
        {
            var r = Pair(); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Bulwark, false, m.X + 20, m.Z); e.Dropping = false; e.Hp = e.MaxHp = 100000;
            e.Head = (float)Math.Atan2(m.X - e.X, m.Z - e.Z);
            float hp = e.Hp;
            Assert.AreEqual(0f, Perfect(r, e, 0, Grade.Good), "blocked");
            Assert.AreEqual(hp, e.Hp); Assert.AreEqual(-1, e.PerfBy);
        }
    }
}
