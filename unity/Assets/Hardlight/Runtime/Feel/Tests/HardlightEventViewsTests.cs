using System;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Juggernaut event, round 2, feel layer (GDD-D116, D118, D119, D120, D128; juicer): the cue table, the INCOMING countdown, the smash ring and wave,
    // the sniper's body laser, the ricochet spray, caps and cleanup. Views only; the sim is stepped for real where timing matters.
    public class HardlightEventViewsTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0) => new HlEvent { Type = t, A = a, B = b, V = v };
        bool reducedBefore; GameObject host;
        [SetUp] public void Before() { reducedBefore = FeelSettings.Reduced; FeelSettings.Reduced = false; host = new GameObject("evt"); }
        [TearDown] public void After() { FeelSettings.Reduced = reducedBefore; HlRoster.RicochetSpray = 3; UnityEngine.Object.DestroyImmediate(host); }

        static PilotInput[] Stand(Raid r)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) { var m = r.Mechs[i]; Raid.Forward(m.Aim, out float fx, out float fz); f[i] = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }
            return f;
        }
        static PilotInput[] Hold(Raid r) { var f = Stand(r); for (int i = 0; i < f.Length; i++) f[i] = f[i].WithUse(true); return f; }

        // wave 4 cleared, the mech at the terminal, E held until the boss is called (god and freeze on, scripted input only)
        static Raid Activated(List<HlEvent> ev)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            r.Dev.God = true; r.Dev.Freeze = true; r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear(); r.Step(Stand(r)); r.Events.Clear();
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            for (int t = 0; t < 240 && r.Phase == ExtractPhase.Approach; t++) { r.Step(Hold(r)); ev.AddRange(r.Events); r.Events.Clear(); }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            return r;
        }

        // ---- cue table

        [Test]
        public void TheNewEvents_HaveDistinctSounds_WithinTheCaps()
        {
            var cues = new[]
            {
                FeelCues.For(Ev(HlEv.BossIncoming)), FeelCues.For(Ev(HlEv.SmashTell, 1, 0)), FeelCues.For(Ev(HlEv.Smash)), FeelCues.For(Ev(HlEv.Shockwave)),
                FeelCues.For(Ev(HlEv.Ricochet)), FeelCues.For(Ev(HlEv.ChargeStart, 0, 1)),
            };
            var seen = new HashSet<Sfx>();
            foreach (var c in cues)
            {
                Assert.AreNotEqual(Sfx.None, c.Sound); Assert.IsTrue(seen.Add(c.Sound), "distinct: " + c.Sound);
                Assert.LessOrEqual(c.Volume, 1f); Assert.LessOrEqual(c.Trauma, 0.5f); Assert.LessOrEqual(c.HitStop, 0.08f); Assert.LessOrEqual(Mathf.Abs(c.Punch), 6f); Assert.LessOrEqual(c.Flash, 1f);
                Assert.AreEqual(0f, c.HitStop, "no cue holds the frame: only the pilot the blow hit is held");
            }
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.SmashTell, 1, -2)).Sound, "the lock is a look, not a second sound");
            Assert.AreEqual(Sfx.SmashWarn, FeelCues.For(Ev(HlEv.Smash)).Stop, "the blow cuts the warning tone");
            Assert.Less(FeelCues.For(Ev(HlEv.Smash)).Trauma + SmashFeel.HitTrauma, 0.5001f, "blow + the pilot hit stays under the cap");
            Assert.Less(FeelCues.For(Ev(HlEv.Smash)).Trauma, FeelCues.For(Ev(HlEv.BossSlam)).Trauma);
            Assert.AreEqual(Sfx.ChargeUp, FeelCues.For(Ev(HlEv.ChargeStart, 0, 0)).Sound, "a charge that starts after the boss's death keeps its cue");
        }

        [Test]
        public void TheNewSounds_AreLazy_BuildTheSameEveryTime_AndTheIncomingDroneIsAsLongAsTheCountdown()
        {
            Assert.Less(Enum.GetValues(typeof(Sfx)).Length, 128, "the rate gate has 128 slots");
            foreach (var s in new[] { Sfx.IncomingDrone, Sfx.SmashWarn, Sfx.SmashBlow, Sfx.WaveRoll, Sfx.SprayZing })
            {
                Assert.IsTrue(HlSynth.IsLazy(s), s.ToString());
                var a = HlSynth.BuildLazy(s); var b = HlSynth.BuildLazy(s); Assert.Greater(a.samples, 100);
                var da = new float[a.samples]; var db = new float[b.samples]; a.GetData(da, 0); b.GetData(db, 0); CollectionAssert.AreEqual(da, db, s.ToString());
            }
            var inc = HlSynth.BuildLazy(Sfx.IncomingDrone); Assert.AreEqual(HlTune.BossLandDelay, inc.length, 0.05f);
            var w = HlSynth.BuildLazy(Sfx.SmashWarn); Assert.AreEqual(HlRoster.SmashTell, w.length, 0.05f, "the warning lasts the tell");
        }

        [Test]
        public void AWaveFiveGroupLandingInOneTick_IsOneThud_NotSix()
        {
            var gate = new RateGate(); int played = 0; float trauma = 0f;
            for (int i = 0; i < 6; i++)
            {
                var c = FeelCues.For(Ev(HlEv.EnemyLanded, 100 + i));
                if (c.Gap <= 0 || gate.Pass((int)c.Sound, 10f, c.Gap)) played++;
                trauma += c.Trauma;
            }
            Assert.AreEqual(1, played);
            Assert.Greater(FeelCues.For(Ev(HlEv.EnemyLanded)).Gap, 0f);
            var sk = new ShakeBudget(); sk.Add(trauma); Assert.LessOrEqual(sk.Trauma, 1f);
        }

        // ---- INCOMING

        [Test]
        public void TheIncomingCountdown_EqualsTheSimsLandingTick_AndTheStripSaysIt()
        {
            var ev = new List<HlEvent>(); var r = Activated(ev);
            var inc = ev.Find(e => e.Type == HlEv.BossIncoming);
            Assert.AreEqual(HlEv.BossIncoming, inc.Type);
            Assert.AreEqual(HlTune.BossLandDelay, IncomingFeel.Total); Assert.AreEqual(r.BossLandAt, inc.B);
            var m = r.Mechs[0]; bool sawLanding = false;
            for (int t = 0; t < 600 && !sawLanding; t++)
            {
                if (r.BossIncomingT > 0f)
                {
                    Assert.AreEqual(IncomingFeel.LeftAt(inc.B, r.Tick), r.BossIncomingT, 1e-4f, "the payload and the sim agree");
                    Assert.AreEqual(Mathf.CeilToInt((inc.B - r.Tick) / 60f - 1e-4f), IncomingFeel.Whole(r.BossIncomingT));
                    Assert.IsNull(ExtractHud.Strip(r, m), "no INCOMING words (kr0 2026-12-02)");
                }
                r.Step(Stand(r));
                foreach (var e in r.Events) if (e.Type == HlEv.ChargeStart && e.B == 1) { sawLanding = true; Assert.IsTrue(r.BossLanded); Assert.GreaterOrEqual(r.Tick, inc.B, "landing tick"); }
                r.Events.Clear();
            }
            Assert.IsTrue(sawLanding, "ChargeStart B 1 is the landing"); Assert.AreEqual(0f, r.BossIncomingT);
        }

        [Test]
        public void TheMarker_FallsAndGrowsAndPulsesOnlyInTheLastTwoSeconds()
        {
            Assert.AreEqual(IncomingFeel.SkyHeight, IncomingFeel.Head(IncomingFeel.Total), 1e-3f); Assert.AreEqual(0f, IncomingFeel.Head(0f), 1e-4f);
            Assert.Less(IncomingFeel.Head(4f), IncomingFeel.Head(7f));
            Assert.AreEqual(0f, IncomingFeel.InnerRadius(IncomingFeel.Total), 1e-4f); Assert.AreEqual(IncomingFeel.OuterRadius, IncomingFeel.InnerRadius(0f), 1e-4f);
            Assert.AreEqual(IncomingFeel.Pulse(5f, 0.1f, false), IncomingFeel.Pulse(5f, 0.37f, false), "steady before the last 2 s");
            Assert.AreNotEqual(IncomingFeel.Pulse(1f, 0.0f, false), IncomingFeel.Pulse(1f, 0.1f, false));
            Assert.AreEqual(IncomingFeel.Pulse(1f, 0.0f, true), IncomingFeel.Pulse(1f, 0.1f, true), "reduced effects: steady");
            Assert.LessOrEqual(IncomingFeel.Nudge(10f, false), 2f); Assert.Less(IncomingFeel.Nudge(10f, true), IncomingFeel.Nudge(10f, false)); Assert.AreEqual(0f, IncomingFeel.Nudge(120f, false));
            Assert.LessOrEqual(IncomingFeel.LandTrauma, 0.5f);
        }

        [Test]
        public void TheIncomingView_DrawsWhileStaged_HidesAtTheLanding_AllocatesNothing_AndClearsOnEnd()
        {
            var ev = new List<HlEvent>(); var r = Activated(ev);
            var v = host.AddComponent<IncomingView>();
            v.Tick(0.016f, r, null, 1f);
            Assert.IsTrue(v.Active); Assert.IsTrue(v.ShowingAnything);
            Assert.AreEqual(r.BossLandX, v.Spot.x, 1e-3f); Assert.AreEqual(r.BossLandZ, v.Spot.z, 1e-3f);
            for (int i = 0; i < 20; i++) v.Tick(0.016f, r, null, 1f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) v.Tick(0.016f, r, null, 1f + i * 0.016f);
            Assert.LessOrEqual(GC.GetAllocatedBytesForCurrentThread() - before, 256, "no per-frame allocation");
            for (int t = 0; t < 600 && r.BossIncomingT > 0f; t++) { r.Step(Stand(r)); r.Events.Clear(); }
            v.Tick(0.016f, r, null, 2f);
            Assert.IsFalse(v.Active); Assert.IsFalse(v.ShowingAnything, "gone the tick the boss lands");
        }

        // ---- the smash

        static Raid Smashing(out Enemy b, out Mech m)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 3);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            m = r.Mechs[0]; r.DevTeleport(m, r.ExtractX + 8f, r.ExtractZ);
            b = r.SpawnAt(EnemyKind.Boss, false, (float)Math.Round(m.X), (float)Math.Round(m.Z + 15f));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.SmashCd = 0; b.Hp = b.MaxHp = 100000f;
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z); r.Events.Clear();
            return r;
        }

        [Test]
        public void TheSmashRing_LocksWhenTheSimLocks_AndThickens()
        {
            Assert.AreEqual(HlRoster.SmashLock, SmashFeel.LockSeconds);
            Assert.IsTrue(SmashFeel.Locked(HlRoster.SmashLock)); Assert.IsFalse(SmashFeel.Locked(HlRoster.SmashLock + 0.01f));
            var open = SmashFeel.Ring(0.6f, HlRoster.SmashTell, 1f, false); var lk = SmashFeel.Ring(0.3f, HlRoster.SmashTell, 1f, false);
            Assert.Greater(lk.WidthBlow, open.WidthBlow); Assert.AreEqual(SmashFeel.BlowR, lk.Reticle); Assert.Greater(open.Reticle, SmashFeel.BlowR);
            var r = Smashing(out var b, out _); var tell = host.AddComponent<SmashTellView>();
            bool lockEvent = false, started = false; int locks = 0; tell.LockEdge += _ => locks++;
            for (int i = 0; i < 120 && !(started && b.State != EState.Smash); i++)
            {
                r.Step(Stand(r));
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.SmashTell && e.B >= 0) { tell.Begin(e.A); started = true; }
                    if (e.Type == HlEv.SmashTell && e.B == -2) lockEvent = true;
                }
                r.Events.Clear();
                if (!started) continue;
                tell.Tick(1f / 60f, r, null, 1f);
                if (b.State == EState.Smash) Assert.AreEqual(lockEvent, tell.Locked, "the ring is locked exactly from the sim's lock event (T " + b.T + ")");
            }
            Assert.IsTrue(started && lockEvent); Assert.AreEqual(1, locks); Assert.IsFalse(tell.Active, "ends with the beat");
        }

        [Test]
        public void TheShockwaveRadius_IsThirtyMetresASecond_CappedAt14_AndMatchesTheSim()
        {
            Assert.AreEqual(3f, SmashFeel.WaveRadius(0.1f), 1e-4f); Assert.AreEqual(7.5f, SmashFeel.WaveRadius(0.25f), 1e-4f);
            Assert.AreEqual(13.5f, SmashFeel.WaveRadius(0.45f), 1e-4f); Assert.AreEqual(18f, SmashFeel.WaveRadius(0.6f));   // kr0 2026-11-18: the wave reaches 18 m (was 14)
            Assert.AreEqual(0f, SmashFeel.WaveRadius(-1f));
            Assert.AreEqual(HlRoster.QuakeSpeed, SmashFeel.WaveSpeed); Assert.AreEqual(HlRoster.QuakeR, SmashFeel.WaveR);
            var r = Smashing(out var b, out _); bool seen = false; int age = 0;
            for (int i = 0; i < 200 && age < 30; i++)
            {
                r.Step(Stand(r));
                foreach (var e in r.Events) if (e.Type == HlEv.Shockwave) { seen = true; age = 0; }
                r.Events.Clear();
                if (seen) { if (r.Quakes.Count > 0) Assert.AreEqual(SmashFeel.WaveRadius(age / 60f), r.Quakes[0].R, HlRoster.QuakeSpeed / 60f + 1e-3f, "age " + age); age++; }
            }
            Assert.IsTrue(seen);
        }

        [Test]
        public void TheBlowHoldsTheFrame_OnlyForThePilotItHit_AndNeverForAMechInTheAir()
        {
            var smash = new HlEvent { Type = HlEv.Smash, X = 10, Y = 0, Z = 10, V = 5 };
            Func<int, float, float, float, HlEvent> hit = (a, x, z, y) => new HlEvent { Type = HlEv.MechHit, A = a, X = x, Y = y, Z = z };
            Assert.AreEqual(SmashFeel.HitStopSeconds, SmashFeel.HitStopFor(new[] { hit(0, 12, 10, 0) }, smash, 0), 1e-6f);
            Assert.AreEqual(0f, SmashFeel.HitStopFor(new[] { hit(1, 12, 10, 0) }, smash, 0), "a partner's hit holds the partner");
            Assert.AreEqual(0f, SmashFeel.HitStopFor(new[] { hit(0, 22, 10, 0) }, smash, 0), "the wave's hit (10 m out) is no blow");
            Assert.AreEqual(0f, SmashFeel.HitStopFor(new HlEvent[0], smash, 0), "no hit in the payload, no hold: a mech in the air is not hit");
            Assert.AreEqual(0f, SmashFeel.HitStopFor(null, smash, 0));
            Assert.LessOrEqual(SmashFeel.HitStopSeconds, 0.08f);
            // for real: a grounded mech inside the blow is held, the same mech 7 m up is not hit and so not held
            foreach (float up in new[] { 0f, 7f })
            {
                var r = Smashing(out var b, out var m); float held = -1f;
                for (int i = 0; i < 200 && held < 0f; i++)
                {
                    if (b.State == EState.Smash && b.T <= 2 * FixedClock.Dt) { r.DevTeleport(m, b.Ax + 2f, b.Az); if (up > 0f) { m.Y += up; m.Grounded = false; } }
                    r.Step(Stand(r)); if (up > 0f) m.Vy = Math.Max(m.Vy, 0f);
                    foreach (var e in r.Events) if (e.Type == HlEv.Smash) held = SmashFeel.HitStopFor(r.Events, e, 0);
                    r.Events.Clear();
                }
                if (up == 0f) Assert.AreEqual(SmashFeel.HitStopSeconds, held, 1e-6f); else Assert.AreEqual(0f, held);
            }
        }

        // ---- the sniper's body laser

        [Test]
        public void TheSniperLaser_EndsOnTheChest_WhenClear_AndAtTheWall_WhenBlocked()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            var chest = new Vector3(m.X, m.Y + r.Move.ChestY, m.Z); var tip = chest + new Vector3(0f, 6f, 25f);
            var end = SniperLaser.EndPoint(r, tip, chest, out bool blocked);
            if (!blocked) Assert.AreEqual(0f, Vector3.Distance(end, chest), 1e-4f, "clear: the dot is on the chest");
            var below = new Vector3(tip.x, r.FloorAt(tip.x, tip.z, 0.5f, tip.y) + 1f, tip.z);
            var e2 = SniperLaser.EndPoint(r, below, below + Vector3.down * 20f, out bool b2);
            Assert.IsTrue(b2, "a line into the ground is blocked"); Assert.Greater(e2.y, below.y - 20f + 1f); Assert.LessOrEqual(Vector3.Distance(e2, below), 20f);
        }

        [Test]
        public void TheSniperLock_ThickensTheBeamAndTheDot_ExactlyAtSniperLockAt()
        {
            float above = HlRoster.SniperLockAt + 0.02f, at = HlRoster.SniperLockAt;
            Assert.IsFalse(SniperLaser.Locked(above)); Assert.IsTrue(SniperLaser.Locked(at)); Assert.IsFalse(SniperLaser.Locked(0f));
            Assert.Greater(SniperLaser.Width(at, true), SniperLaser.Width(above, true)); Assert.Greater(SniperLaser.Width(at, false), SniperLaser.Width(above, false));
            Assert.AreEqual(SniperLaser.Width(at, true), SniperLaser.Width(at, false), "locked: steady, no flicker");
            Assert.Greater(SniperLaser.DotSize(at), SniperLaser.DotSize(above) * 1.5f);
            Assert.IsTrue(SniperLaser.DotOn(at, 0.123f) && SniperLaser.DotOn(at, 7.77f));
            Assert.AreNotEqual(Sfx.None, FeelCues.For(Ev(HlEv.SniperLock)).Sound);
            Assert.AreEqual(1f, FeelCues.For(Ev(HlEv.SniperLock)).Volume);
        }

        // ---- the ricochet spray

        static Raid Blocking(out Enemy b, out Mech m)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 3);
            m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            b = r.SpawnAt(EnemyKind.Boss, false, m.X + fx * 20f, m.Z + fz * 20f);
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.SmashCd = 999; b.Hp = b.MaxHp = 100000f;
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z); b.State = EState.Block; b.Guard = true; b.T = 999f; b.Ricochet = true; r.Events.Clear();
            return r;
        }

        [Test]
        public void TheSpray_DrawsThreeFanAngles_FromTheEventData_OnePlateBurstAVolley()
        {
            var r = Blocking(out var b, out _); r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            var evs = r.Events.FindAll(e => e.Type == HlEv.Ricochet); Assert.AreEqual(3, evs.Count);
            var fx = host.AddComponent<SprayFx>();
            foreach (var e in evs) fx.OnSim(e, r);
            Assert.AreEqual(3, fx.Active); Assert.AreEqual(1, fx.Volleys, "one plate burst for the three bolts");
            var yaws = new List<float>(); foreach (var e in evs) yaws.Add(SprayFeel.Yaw(e)); yaws.Sort();
            Assert.Greater(yaws[1] - yaws[0], 0.5f); Assert.Greater(yaws[2] - yaws[1], 0.5f);   // GDD-D263: one jittered spread inside the cone
            Assert.LessOrEqual(yaws[2] - yaws[0], HlRoster.RicochetConeDeg + 0.2f);
            var dirs = new HashSet<Vector3>(); for (int i = 0; i < 3; i++) dirs.Add(fx.DirOf(i)); Assert.AreEqual(3, dirs.Count, "three different directions");
            Assert.AreNotEqual(Sfx.None, FeelCues.For(evs[0]).Sound); Assert.Greater(FeelCues.For(evs[0]).Gap, 0f, "one zing a volley");
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) fx.Tick(0.016f);
            Assert.LessOrEqual(GC.GetAllocatedBytesForCurrentThread() - before, 256, "no per-frame allocation");
        }

        [Test]
        public void TheSpray_IsCappedAt24Trails_ReducedEffectsDropThem_AndClearEmptiesIt()
        {
            var r = Blocking(out var b, out _); r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            var e0 = r.Events.Find(e => e.Type == HlEv.Ricochet);
            var fx = host.AddComponent<SprayFx>();
            for (int i = 0; i < 40; i++) fx.OnSim(e0, r);
            Assert.AreEqual(SprayFeel.MaxBolts, fx.Active); Assert.AreEqual(24, SprayFeel.MaxBolts); Assert.AreEqual(16, fx.Dropped);
            fx.Clear(); Assert.AreEqual(0, fx.Active, "cleared on a raid change");
            FeelSettings.Reduced = true; fx.OnSim(e0, r); Assert.AreEqual(0, fx.Active, "reduced effects: no trails"); Assert.AreEqual(1, SprayFeel.Sparks(2, true));
        }

        [Test]
        public void ABoltsDeath_IsAtTheWall_OrWhenItsLifeRunsOut_AndTheTrailIsShort()
        {
            Assert.AreEqual(1f, SprayFeel.DeathAge(24f), 1e-4f); Assert.AreEqual(HlRoster.RicochetLife, SprayFeel.DeathAge(-1f)); Assert.AreEqual(HlRoster.RicochetLife, SprayFeel.DeathAge(500f));
            Assert.AreEqual(0f, SprayFeel.Alpha(SprayFeel.TrailLife)); Assert.AreEqual(1f, SprayFeel.Alpha(0.1f));
            Assert.AreEqual(Vector3.zero, SprayFeel.Tail(Vector3.zero, Vector3.forward, 0.05f), "never behind the plate");
        }

        [Test]
        public void TheEndViews_CleanUp()
        {
            var r = Smashing(out _, out _); var tell = host.AddComponent<SmashTellView>(); tell.Begin(1);
            Assert.IsTrue(tell.ShowingAnything); tell.End(); Assert.IsFalse(tell.ShowingAnything);
            var inc = host.AddComponent<IncomingView>(); inc.End(); Assert.IsFalse(inc.Active);
            Assert.IsNotNull(r);
        }
    }
}
