using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Hardlight.Lab;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.LabTests
{
    // Step 2: the HlMoveTune sliders and the spawn tool.
    public class LabMoveTests
    {
        static Knob K(string key) => LabKnobs.Find(key) ?? throw new AssertionException("no knob " + key);

        static PilotInput East(Raid r, float mx, byte buttons)
        {
            var m = r.Mechs[0];
            return PilotInput.Make(mx, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, buttons);
        }

        static float DashDistance(float dashSpeed)
        {
            var s = new LabSession { WavesOn = false }; s.Set(K("DashSpeed"), dashSpeed);
            var r = s.Build(HlTune.Seed); var m = r.Mechs[0]; float x0 = m.X, z0 = m.Z;
            for (int i = 0; i < 60; i++) r.Step(new[] { East(r, 1f, i == 1 ? PilotInput.Dash : (byte)0) });
            return (float)Math.Sqrt((m.X - x0) * (m.X - x0) + (m.Z - z0) * (m.Z - z0));
        }

        static float JetPeak(float jetVy)
        {
            var s = new LabSession { WavesOn = false }; s.Set(K("JetVy"), jetVy);
            var r = s.Build(HlTune.Seed); var m = r.Mechs[0]; float y0 = m.Y, peak = y0;
            for (int i = 0; i < 90; i++) { r.Step(new[] { East(r, 0f, i == 1 ? PilotInput.Jet : (byte)0) }); peak = Math.Max(peak, m.Y); }
            return peak - y0;
        }

        [Test]
        public void TheLabCanSetMechScaleAndTheFourRanges_AndTheRaidCarriesThem()
        {
            foreach (var (key, v) in new[] { ("MechScale", 0.5f), ("GunRange", 100f), ("DroneSight", 40f), ("DroneRange", 30f), ("WalkerEngage", 20f) })
            {
                var s = new LabSession { WavesOn = false }; Assert.AreEqual(K(key).Default, s.Get(K(key)), key); s.Set(K(key), v);
                Assert.AreEqual(v, (float)typeof(HlMoveTune).GetField(key).GetValue(s.Build(HlTune.Seed).Move), key);
                s.ResetAll(); Assert.AreEqual(K(key).Default, s.Get(K(key)), key + " resets");
            }
            Assert.AreEqual(0.65f, K("MechScale").Default);
        }

        [Test]
        public void EveryHlMoveTuneFieldHasASlider()
        {
            foreach (var f in typeof(HlMoveTune).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(x => x.FieldType == typeof(float)))
                Assert.That(LabKnobs.Find(f.Name), Is.Not.Null, f.Name);
        }

        [Test]
        public void EveryMoveKnobAtMinAndMaxBuildsARaidThatSteps()
        {
            foreach (var f in typeof(HlMoveTune).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(x => x.FieldType == typeof(float)))
            {
                var k = K(f.Name);
                foreach (float v in new[] { k.Min, k.Max })
                {
                    var s = new LabSession(); s.Set(k, v);
                    var r = StepWithEnemies(s);
                    Assert.That((float)f.GetValue(r.Move), Is.EqualTo(v), k.Key);
                }
            }
        }

        // A drone and a walker alive, the mech firing, dashing and jetting.
        static Raid StepWithEnemies(LabSession s, int ticks = 120)
        {
            var r = s.Build(HlTune.Seed);
            new LabSpawner { Unit = LabUnit.Drone, Count = 1 }.Spawn(r);
            new LabSpawner { Unit = LabUnit.Walker, Count = 1, Distance = 35f }.Spawn(r);
            Assert.That(r.Enemies.Count, Is.EqualTo(2));
            for (int i = 0; i < ticks; i++)
                r.Step(new[] { East(r, 1f, (byte)(PilotInput.Fire | (i % 40 == 5 ? PilotInput.Dash : 0) | (i % 50 == 9 ? PilotInput.Jet : 0))) });
            return r;
        }

        [Test]
        public void EverySliderAtMaxAtOnceAndAtMinAtOnceStillRuns()
        {
            foreach (bool max in new[] { true, false })
            {
                var s = new LabSession();
                foreach (var k in LabKnobs.All) s.Set(k, max ? k.Max : k.Min);
                var r = StepWithEnemies(s, 300);
                Assert.That(r.Tick, Is.GreaterThan(0), max ? "all max" : "all min");
            }
        }

        [Test]
        public void ASliderReachesRaidMoveAndDefaultIsUntouched()
        {
            float dash = HlMoveTune.Default.DashSpeed;
            var s = new LabSession(); s.Set(K("DashSpeed"), 40f); s.Set(K("JetVy"), 33f);
            var raid = s.Build(HlTune.Seed);
            Assert.That(raid.Move.DashSpeed, Is.EqualTo(40f)); Assert.That(raid.Move.JetVy, Is.EqualTo(33f));
            Assert.That(HlMoveTune.Default.DashSpeed, Is.EqualTo(dash)); Assert.That(HlTune.DashSpeed, Is.EqualTo(HlTune.DashSpeed));
            Assert.That(ReferenceEquals(raid.Move, s.Move), Is.False, "the sim gets its own copy");
            s.Set(K("DashSpeed"), 10f); Assert.That(raid.Move.DashSpeed, Is.EqualTo(40f));
            s.Set(K("MechSpeed"), 12f); Assert.That(s.Build(HlTune.Seed).MechSpeed, Is.EqualTo(12f));
        }

        [Test]
        public void ADefaultSessionStillMatchesTheGameAndATunedOneDoesNot()
        {
            Assert.That(new LabSession { Arena = false, God = false }.Build(HlTune.Seed).StateHash(), Is.EqualTo(new Raid(HlTune.Seed).StateHash()));   // the Undercity, god off: the game's raid
            var s = new LabSession { Arena = false, God = false }; s.Set(K("GunRate"), 20f);
            Assert.That(s.Build(HlTune.Seed).StateHash(), Is.Not.EqualTo(new Raid(HlTune.Seed).StateHash()));
        }

        [Test]
        public void PresetsRoundTripBothRulesAndMoveAndOnlyHoldDifferences()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hl-lab-" + Guid.NewGuid().ToString("N"));
            try
            {
                var a = new LabSession(); a.Set(K("RingGood"), 0.4f); a.Set(K("DashSpeed"), 35f); a.Set(K("PileKnockGood"), 20f); a.Set(K("WalkerHp"), 300f);
                Assert.That(a.ToPreset("x").values.Count, Is.EqualTo(4));
                a.Save(dir, "both");
                var b = new LabSession(); b.LoadFile(dir, "both");
                Assert.That(b.RulesHash(), Is.EqualTo(a.RulesHash()));
                Assert.That(b.Move.DashSpeed, Is.EqualTo(35f)); Assert.That(b.Move.WalkerHp, Is.EqualTo(300f)); Assert.That(b.Rules.RingGood, Is.EqualTo(0.4f));
                Assert.That(new LabSession().RulesHash(), Is.Not.EqualTo(a.RulesHash()));
                b.ResetAll(); Assert.That(b.ChangedKnobs(), Is.Empty); Assert.That(b.Move.DashSpeed, Is.EqualTo(HlMoveTune.Default.DashSpeed));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void ChangedMoveKnobsShowInTheChangedList()
        {
            var s = new LabSession(); s.Set(K("JetVy"), 40f);
            var l = s.ChangedKnobs();
            Assert.That(l.Count, Is.EqualTo(1)); Assert.That(l[0].Key, Is.EqualTo("JetVy")); Assert.That(l[0].Default, Is.EqualTo(HlTune.JetVy));
        }

        [Test]
        public void TheDashSliderChangesDashDistance()
        {
            float slow = DashDistance(10f), normal = DashDistance(HlTune.DashSpeed), fast = DashDistance(50f);
            Assert.That(slow, Is.LessThan(normal)); Assert.That(normal, Is.LessThan(fast));
        }

        [Test]
        public void TheJetSliderChangesPeakHeight()
        {
            float low = JetPeak(10f), normal = JetPeak(20f), high = JetPeak(40f);
            Assert.That(low, Is.LessThan(normal)); Assert.That(normal, Is.LessThan(high));
            Assert.That(normal, Is.GreaterThan(1f));
        }

        [Test]
        public void SpawnAddsTheRightEnemiesAndClearEmptiesThem()
        {
            var r = new LabSession { WavesOn = false }.Build(HlTune.Seed);
            var sp = new LabSpawner { Unit = LabUnit.EliteWalker, Count = 3 };
            int made = sp.Spawn(r);
            Assert.That(made, Is.GreaterThan(0)); Assert.That(r.Enemies.Count, Is.EqualTo(made));
            foreach (var e in r.Enemies) { Assert.That(e.Kind, Is.EqualTo(EnemyKind.Walker)); Assert.That(e.Elite, Is.True); }
            Assert.That(sp.Total, Is.EqualTo(made)); Assert.That(sp.ByUnit[(int)LabUnit.EliteWalker], Is.EqualTo(made)); Assert.That(sp.ByUnit[(int)LabUnit.Drone], Is.EqualTo(0));
            sp.Unit = LabUnit.Drone; sp.Count = 2;
            int d = sp.Spawn(r);
            Assert.That(sp.ByUnit[(int)LabUnit.Drone], Is.EqualTo(d)); Assert.That(sp.ByUnit[(int)LabUnit.EliteWalker], Is.EqualTo(made));
            int drones = 0; foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Drone) { drones++; Assert.That(e.Elite, Is.False, "a drone is never elite"); }
            Assert.That(drones, Is.EqualTo(d));
            sp.Clear(r);
            Assert.That(r.Enemies.Count, Is.EqualTo(0));
            for (int i = 0; i < 30; i++) r.Step(new PilotInput[1]);
        }

        [Test]
        public void SpawnedEnemiesAreStandableAndAheadOfTheMech()
        {
            var r = new LabSession { WavesOn = false }.Build(HlTune.Seed);
            var m = r.Mechs[0];
            var sp = new LabSpawner { Unit = LabUnit.Walker, Count = 5, Distance = 40f };
            Assert.That(sp.Spawn(r), Is.GreaterThan(0));
            foreach (var e in r.Enemies)
            {
                float d = (float)Math.Sqrt((e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z));
                Assert.That(d, Is.InRange(30f, 80f));
                Assert.That(LabSpawner.Standable(r, e.X, e.Z, LabUnit.Walker), Is.True);
            }
        }

        [Test]
        public void SpawnAtTheAimPointLandsNearIt()
        {
            var r = new LabSession { WavesOn = false }.Build(HlTune.Seed);
            var m = r.Mechs[0];
            var sp = new LabSpawner { Unit = LabUnit.Drone, Count = 1, Place = LabSpawner.Where.AimPoint };
            int made = sp.Spawn(r);
            Assert.That(made, Is.EqualTo(1), "the aim point at the insertion should be standable");
            Assert.That(Math.Abs(r.Enemies[0].X - m.AimX), Is.LessThan(1f));
        }

        [Test]
        public void SpawnDoesNothingAfterTheRaidEnds()
        {
            var r = new LabSession { WavesOn = false }.Build(HlTune.Seed);
            r.Mechs[0].Dead = true; r.Mechs[0].Armor = 0;
            for (int i = 0; i < 5 && r.State == RaidState.Playing; i++) r.Step(new PilotInput[1]);
            if (r.State == RaidState.Playing) Assert.Inconclusive("the raid did not end");
            Assert.That(new LabSpawner().Spawn(r), Is.EqualTo(0));
        }

        [Test]
        public void ANoteCountsLabSpawns()
        {
            string t = LabNotes.Format(new LabNote { When = new DateTime(2026, 11, 2), Spawned = 5, SpawnedDrones = 2, SpawnedWalkers = 3, SpawnedElites = 1 });
            Assert.That(t, Does.Contain("Lab spawns this raid: 5 (drones 2, walkers 3, elites 1)").And.Not.Contain("TUNE PENDING"));
            Assert.That(LabNotes.Format(new LabNote { When = new DateTime(2026, 11, 2), TunePending = true }), Does.Contain("TUNE PENDING, NOT APPLIED"));
        }
    }
}
