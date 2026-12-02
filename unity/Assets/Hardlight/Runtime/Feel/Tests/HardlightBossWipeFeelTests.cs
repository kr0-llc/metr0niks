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
        public void BurstCount_EqualsWipeEvents()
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
    }
}
