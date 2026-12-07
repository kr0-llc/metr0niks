using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D264 (kr0 accepted 2026-12-07, report c0d5e441: "a rating of 'good' should also stun but for less time"). A Good heavy that connects staggers
    // GoodStun 0.5 s (a pile-bunker Good 0.75 s), never a boss, never longer than a stagger already running. One rule per test, through hitEnemy.
    public class HardlightGoodStunTests
    {
        static Raid Quiet()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            r.Enemies.Clear(); r.Events.Clear();
            return r;
        }

        static Enemy Near(Raid r, EnemyKind kind)
        {
            var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            var e = r.SpawnAt(kind, false, m.X + fx * 6f, m.Z + fz * 6f);
            e.Dropping = false; e.Cd = 999; e.Hp = e.MaxHp = 100000f; r.Events.Clear();
            return e;
        }

        [Test]
        public void AGoodHeavy_StaggersAWalker_HalfASecond()
        {
            var r = Quiet(); var w = Near(r, EnemyKind.Walker);
            r.hitEnemy(w, 10f, 0, HitKind.Heavy, Grade.Good);
            Assert.AreEqual(HlTune.GoodStun, w.Stag, 1e-5f); Assert.AreEqual(0.5f, HlTune.GoodStun);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.Stagger && Math.Abs(e.V - HlTune.GoodStun) < 1e-4f), "the Stagger event carries the shorter length");
        }

        [Test]
        public void APileBunkerGood_Staggers0_75()
        {
            var r = Quiet(); var w = Near(r, EnemyKind.Walker);
            r.hitEnemy(w, 10f, 0, HitKind.Heavy, Grade.Good, false, HlTune.PileStun);
            Assert.AreEqual(HlTune.GoodPileStun, w.Stag, 1e-5f);
        }

        [Test]
        public void APerfect_StillStaggersOneSecond()
        {
            var r = Quiet(); var w = Near(r, EnemyKind.Walker);
            r.hitEnemy(w, 10f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.GreaterOrEqual(w.Stag, HlTune.StaggerTime - 1e-5f);
        }

        [Test]
        public void AGood_OnTheBoss_OnlyDamages()
        {
            var r = Quiet(); var b = Near(r, EnemyKind.Boss); b.Phase = 1; b.State = EState.Hunt;
            float hp = b.Hp;
            r.hitEnemy(b, 10f, 0, HitKind.Heavy, Grade.Good);
            Assert.AreEqual(0f, b.Stag); Assert.Less(b.Hp, hp);
        }

        [Test]
        public void AGood_NeverShortensALongerStagger()
        {
            var r = Quiet(); var w = Near(r, EnemyKind.Walker); w.Stag = 0.9f;
            r.hitEnemy(w, 10f, 0, HitKind.Heavy, Grade.Good);
            Assert.AreEqual(0.9f, w.Stag, 1e-5f);
        }

        [Test]
        public void ALightShot_StillStaggersNothing()
        {
            var r = Quiet(); var w = Near(r, EnemyKind.Walker);
            r.hitEnemy(w, 10f, 0, HitKind.Light, Grade.Good);
            Assert.AreEqual(0f, w.Stag);
        }

        [Test]
        public void AGood_CancelsAWalkersTell()
        {
            var r = Quiet(); var w = Near(r, EnemyKind.Walker); w.State = EState.Tell; w.T = 1f;
            r.hitEnemy(w, 10f, 0, HitKind.Heavy, Grade.Good);
            Assert.AreEqual(EState.Recover, w.State);
        }
    }
}
