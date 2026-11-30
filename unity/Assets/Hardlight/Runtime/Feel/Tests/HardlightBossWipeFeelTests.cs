using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace Hardlight.Tests
{
    // GDD-D221 (kr0 2026-11-30): the boss fight says what dies with it. The view's rules: tethers, the wipe ripple, the toast and the
    // banner line. One rule per test.
    public class HardlightBossWipeFeelTests
    {
        static Raid NewRaid() => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);

        static Enemy Put(Raid r, EnemyKind k, float x, int owner = 0)
        {
            var e = r.SpawnAt(k, false, x, 300f); e.Dropping = false;
            if (owner != 0) { e.Owner = owner; e.Called = true; }
            return e;
        }

        static HlEvent Wipe(int unit, int boss, float ux, float bx) => new HlEvent { Type = HlEv.BossWipe, A = unit, B = boss, X = ux, Z = 300f, X2 = bx, Z2 = 300f };

        [Test]
        public void OneTetherPerCalledUnit_NoneOnWaveUnits()
        {
            var r = NewRaid(); r.Enemies.Clear();
            var b = Put(r, EnemyKind.Boss, 100f);
            var d1 = Put(r, EnemyKind.Drone, 120f, b.Id); var t1 = Put(r, EnemyKind.Tick, 110f, b.Id);
            Put(r, EnemyKind.Drone, 130f); Put(r, EnemyKind.Tick, 90f);
            var pack = Put(r, EnemyKind.Drone, 140f); pack.Owner = -1; pack.Called = true;   // a walker pack's drone: no boss
            var list = new List<(int unit, int boss)>();
            BossWipeLook.Tethers(r, list);
            Assert.AreEqual(2, list.Count);
            Assert.IsTrue(list.Contains((d1.Id, b.Id))); Assert.IsTrue(list.Contains((t1.Id, b.Id)));
        }

        [Test]
        public void NoTether_OnceTheBossIsDown()
        {
            var r = NewRaid(); r.Enemies.Clear();
            var b = Put(r, EnemyKind.Boss, 100f); Put(r, EnemyKind.Drone, 120f, b.Id);
            b.Alive = false;
            var list = new List<(int unit, int boss)>();
            BossWipeLook.Tethers(r, list);
            Assert.AreEqual(0, list.Count);
        }

        [Test]
        public void TheRipple_GoesNearestFirst_InsideOneSecond()
        {
            Assert.AreEqual(BossWipeLook.Lead + 0.05f, BossWipeLook.Delay(Wipe(1, 9, 110f, 100f)), 1e-5f);
            Assert.Less(BossWipeLook.Delay(Wipe(1, 9, 110f, 100f)), BossWipeLook.Delay(Wipe(2, 9, 140f, 100f)));
            Assert.Less(BossWipeLook.Delay(Wipe(3, 9, 5000f, 100f)), 1f);
        }

        [Test]
        public void BurstCount_EqualsWipeEvents_AndOneToast()
        {
            var r = NewRaid();
            var go = new GameObject("boss wipe fx test");
            try
            {
                var fx = go.AddComponent<BossWipeFx>();
                fx.OnSim(Wipe(1, 9, 110f, 100f), r); fx.OnSim(Wipe(2, 9, 130f, 100f), r); fx.OnSim(Wipe(3, 9, 160f, 100f), r);
                fx.OnSim(new HlEvent { Type = HlEv.BossDown, A = 9 }, r);
                fx.Tick(0.01f, r, 0f);
                Assert.Less(fx.Bursts, 3, "staggered, not all at once");
                fx.Tick(1f, r, 0f);
                Assert.AreEqual(3, fx.Bursts);
                Assert.AreEqual(1, fx.Toasts); Assert.AreEqual("3 OF ITS DRONES DOWN WITH IT", fx.LastToast);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void NoToast_WhenTheBossCalledNothing()
        {
            Assert.IsNull(BossWipeLook.Toast(0, 0, false));
            var r = NewRaid(); var go = new GameObject("boss wipe fx test");
            try { var fx = go.AddComponent<BossWipeFx>(); fx.OnSim(new HlEvent { Type = HlEv.BossDown }, r); Assert.AreEqual(0, fx.Toasts); }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheToast_NamesTheUnits()
        {
            Assert.AreEqual("2 OF ITS DRONES DOWN WITH IT", BossWipeLook.Toast(2, 0, false));
            Assert.AreEqual("4 OF ITS SWARMS DOWN WITH IT", BossWipeLook.Toast(4, 4, false));
            Assert.AreEqual("5 OF ITS DRONES AND SWARMS DOWN WITH IT", BossWipeLook.Toast(5, 3, false));
            Assert.AreEqual("6 OF ITS TICKS DOWN WITH IT", BossWipeLook.Toast(6, 6, true));
        }

        [Test]
        public void TheToast_CountsTicksFromTheirKills()
        {
            var r = NewRaid(); var go = new GameObject("boss wipe toast test");
            try
            {
                var fx = go.AddComponent<BossWipeFx>();
                fx.OnSim(Wipe(1, 9, 110f, 100f), r); fx.OnSim(new HlEvent { Type = HlEv.EnemyKilled, A = 1, B = (int)EnemyKind.Drone }, r);
                fx.OnSim(Wipe(2, 9, 120f, 100f), r); fx.OnSim(new HlEvent { Type = HlEv.EnemyKilled, A = 2, B = (int)EnemyKind.Tick }, r);
                fx.OnSim(new HlEvent { Type = HlEv.EnemyKilled, A = 77, B = (int)EnemyKind.Tick }, r);   // a wave tick dying the same tick: not its
                fx.OnSim(new HlEvent { Type = HlEv.BossDown, A = 9 }, r);
                Assert.AreEqual("2 OF ITS DRONES AND SWARMS DOWN WITH IT", fx.LastToast);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheWords_NameTheCalledUnits()
        {
            Assert.AreEqual("ITS DRONES AND TICK SWARMS DIE WITH IT", BossWipeWords.Juggernaut);
            Assert.AreEqual("ITS TICKS DIE WITH IT", BossWipeWords.Warden);
            Assert.AreEqual(BossWipeWords.Juggernaut, BossWipeWords.For(new Enemy { Kind = EnemyKind.Boss }));
        }

        [Test]
        public void TheCallout_ShowsOncePerBoss_For3s_AfterTheNameCard()
        {
            var r = NewRaid(); r.Enemies.Clear(); r.State = RaidState.Playing;
            var go = new GameObject("boss wipe callout test");
            try
            {
                var c = go.AddComponent<BossWipeCallout>(); c.Init(null);
                var bar = new Rect(550f, 728f, 820f, 130f);
                c.Tick(0.1f, r, bar); Assert.AreEqual("", c.Text, "no boss, no line");
                var b = Put(r, EnemyKind.Boss, 100f);
                c.Tick(0.1f, r, bar); Assert.AreEqual("", c.Text, "the boss's name card is up first");
                for (int i = 0; i < 16; i++) c.Tick(0.1f, r, bar);
                Assert.AreEqual(BossWipeWords.Juggernaut, c.Text, "once the card (BossBanner.Seconds) has cleared");
                for (int i = 0; i < 31; i++) c.Tick(0.1f, r, bar);
                Assert.AreEqual("", c.Text, "gone after 3 s");
                c.Tick(0.1f, r, bar); Assert.AreEqual(1, c.Shows, "never again for the same boss");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheCallout_HoldsWhilePaused()
        {
            var r = NewRaid(); r.Enemies.Clear(); r.State = RaidState.Playing;
            var go = new GameObject("boss wipe pause test");
            try
            {
                var c = go.AddComponent<BossWipeCallout>(); c.Init(null);
                var bar = new Rect(550f, 728f, 820f, 130f);
                Put(r, EnemyKind.Boss, 100f);
                c.Tick(0.1f, r, bar); for (int i = 0; i < 16; i++) c.Tick(0.1f, r, bar);
                for (int i = 0; i < 100; i++) c.Tick(0f, r, bar);   // paused: Update passes 0
                Assert.AreEqual(BossWipeWords.Juggernaut, c.Text);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheBossCollapseBurst_IsHalved()
        {
            Assert.AreEqual(60, RosterCues.For(new HlEvent { Type = HlEv.BossDown }).Count);
        }

        [Test]
        public void TheRipple_WaitsOutTheBossCollapse()
        {
            Assert.GreaterOrEqual(BossWipeLook.Delay(Wipe(1, 9, 100f, 100f)), 0.2f, "the boss's hit-stop and red glow come first");
        }

        [Test]
        public void ThePopCore_IsNotTheBossRed()
        {
            var c = BossWipeLook.PopCore; var red = HlPalette.GovGlow;
            Assert.Greater(Mathf.Abs(c.r - red.r) + Mathf.Abs(c.g - red.g) + Mathf.Abs(c.b - red.b), 0.6f);
        }

        [Test]
        public void ThePopTick_ClimbsAndCaps()
        {
            Assert.Less(BossWipeLook.PopPitch(0), BossWipeLook.PopPitch(1));
            Assert.AreEqual(BossWipeLook.PopPitchMax, BossWipeLook.PopPitch(100), 1e-5f);
        }

        [Test]
        public void PopSounds_CappedPerFall()
        {
            var r = NewRaid(); var go = new GameObject("boss wipe pop test");
            try
            {
                var fx = go.AddComponent<BossWipeFx>();
                for (int i = 0; i < 20; i++) fx.OnSim(Wipe(i + 1, 99, 100f + i, 100f), r);
                fx.OnSim(new HlEvent { Type = HlEv.BossDown, A = 99 }, r);
                fx.Tick(2f, r, 0f);
                Assert.AreEqual(20, fx.Bursts);
                Assert.AreEqual(BossWipeLook.PopVoices, fx.PopSounds);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheCallout_HasABackingPlate_OnlyWhileTheLineShows()
        {
            var r = NewRaid(); r.Enemies.Clear(); r.State = RaidState.Playing;
            var go = new GameObject("boss wipe plate test");
            try
            {
                var c = go.AddComponent<BossWipeCallout>(); c.Init(null);
                var bar = new Rect(550f, 728f, 820f, 130f);
                c.Tick(0.1f, r, bar); Assert.IsFalse(c.PlateShown);
                Put(r, EnemyKind.Boss, 100f);
                c.Tick(0.1f, r, bar); Assert.IsFalse(c.PlateShown, "not under the name card");
                for (int i = 0; i < 16; i++) c.Tick(0.1f, r, bar);
                Assert.IsTrue(c.PlateShown);
                for (int i = 0; i < 31; i++) c.Tick(0.1f, r, bar);
                Assert.IsFalse(c.PlateShown);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
