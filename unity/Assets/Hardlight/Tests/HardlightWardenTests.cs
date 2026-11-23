using System;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D133 (Accepted 2026-11-18), with its switch on (RulesProfile.WardenUplink): the Warden is the Uplink boss (RaidWarden, HlWarden).
    // One rule per test. Scripted PilotInput only (idle frames from BossStage), no autopilot; dev calls set the stage and a test pins the
    // timers it is not about (Quiet) so one rule shows at a time.
    public class HardlightWardenTests
    {
        const int Hz = BossStage.Hz;
        const float Dt = 1f / Hz;
        static readonly RulesProfile Switch = RulesProfile.WardenUplink;

        static void Step(Raid r) => r.Step(BossStage.Frame(r));

        internal static Enemy Warden(Raid r) { foreach (var e in r.Enemies) if (e.Alive && e.W != null) return e; return null; }

        // Wave 4 is clear and the point lit, with the switch (or `rules`).
        internal static Raid AtApproach(int players = 1, int level = 1, bool god = true, RulesProfile rules = null, int seed = HlTune.Seed)
        {
            var l = new Loadout[players]; for (int i = 0; i < players; i++) l[i] = Loadout.Starter();
            var r = new Raid(seed, players, true, seed, HlTune.MechSpeed, l, level, null, rules ?? Switch);
            r.Dev.God = god;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Step(r);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4 is clear");
            r.Events.Clear();
            return r;
        }

        // Steps until wave 5's boss has touched down (the minors are taken out of the queue). Returns it.
        internal static Enemy LandBoss(Raid r)
        {
            Assert.AreEqual(6, r.Queue[0], "the boss drops first");
            r.Queue.RemoveRange(1, r.Queue.Count - 1);
            Enemy b = null;
            for (int t = 0; t < 14 * Hz; t++)
            {
                Step(r);
                b = BossStage.Boss(r);
                if (b != null && !b.Dropping) break;
            }
            Assert.IsNotNull(b, "the boss dropped"); Assert.IsFalse(b.Dropping, "and landed");
            r.Events.Clear();
            return b;
        }

        /// <summary>The real activation (staged landing, 8 s): the Warden down. Slow; most tests use Quick.</summary>
        static Raid Staged(out Enemy w, int players = 1, bool god = true)
        {
            var r = BossStage.Activate(AtApproach(players, 1, god));
            w = LandBoss(r);
            Assert.IsNotNull(w.W, "the Warden");
            return r;
        }

        /// <summary>A dev jump to wave 5 (no staging): the Warden lands at once by the terminal, alone. God on unless asked.</summary>
        internal static Raid Quick(out Enemy w, int players = 1, int level = 1, bool god = true)
        {
            var l = new Loadout[players]; for (int i = 0; i < players; i++) l[i] = Loadout.Starter();
            var r = new Raid(HlTune.Seed, players, true, HlTune.Seed, HlTune.MechSpeed, l, level, null, Switch);
            r.Dev.God = god;
            r.DevJumpWave(5); r.Events.Clear();
            w = LandBoss(r);
            Assert.IsNotNull(w.W, "the Warden");
            return r;
        }

        // Pins the timers a test is not about (the next tick's decrement leaves them huge).
        static void Quiet(Enemy w, bool barrage = true, bool claw = true, bool stomp = true, bool hatch = true)
        {
            if (barrage) w.W.BarrageCd = 1e6f;
            if (claw) w.W.ClawCd = 1e6f;
            if (stomp) w.W.StompCd = 1e6f;
            if (hatch) w.W.HatchCd = 1e6f;
        }

        static void KillRiders(Raid r, Enemy w)
        {
            foreach (var x in w.W.Riders) if (x != null) { x.Alive = false; x.Hp = 0; }
            Step(r); r.Events.Clear();
        }

        // Teleports the mech to (lx, lz) in the Warden's body frame (+z forward, +x its right).
        static void Put(Raid r, Mech m, Enemy w, float lx, float lz)
        {
            float fx = (float)Math.Sin(w.Head), fz = (float)Math.Cos(w.Head);
            r.DevTeleport(m, w.X + lx * fz + lz * fx, w.Z - lx * fx + lz * fz, w.Y + 1f);
        }

        // Steps `ticks` ticks; `each` runs before every step (a re-teleport); returns every event with its tick.
        static List<(int tick, HlEvent ev)> Run(Raid r, int ticks, Action each = null)
        {
            var got = new List<(int, HlEvent)>();
            for (int t = 0; t < ticks; t++)
            {
                each?.Invoke();
                Step(r);
                foreach (var e in r.Events) got.Add((r.Tick, e));
                r.Events.Clear();
            }
            return got;
        }

        static float Hit(Raid r, Enemy e, float dmg, int by = -1, HitKind kind = HitKind.Impact) => r.hitEnemy(e, dmg, by, kind, Grade.None);
        static void Break(Raid r, Enemy part, int by = 0) => r.hitEnemy(part, part.Hp + 1000f, by, HitKind.Impact, Grade.None);
        static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        // ---- the switch

        [Test]
        public void SwitchOff_TheUplinkBossIsStillTheJuggernaut()
        {
            var r = BossStage.Activate(AtApproach(rules: RulesProfile.Default));
            var b = LandBoss(r);
            Assert.IsNull(b.W); Assert.AreEqual(BossKind.Juggernaut, b.Boss);
            Assert.IsFalse(r.Enemies.Exists(e => e.Kind == EnemyKind.Part), "no Warden parts");
        }

        [Test]
        public void ThePreset_Wave5sBossIsTheWarden()
        {
            Quick(out var w);
            Assert.AreEqual(EnemyKind.Boss, w.Kind); Assert.AreEqual(BossKind.Warden, w.Boss);
        }

        // ---- arrival (GDD-D116 staging)

        [Test]
        public void TheMarker_Is30mFromTheTerminal_AwayFromTheActivator()
        {
            var ev = new List<HlEvent>();
            var r = BossStage.Activate(AtApproach(), ev, 3f);
            var inc = ev.Find(e => e.Type == HlEv.BossIncoming);
            Assert.AreEqual(HlEv.BossIncoming, inc.Type);
            Assert.AreEqual(HlWarden.LandFrom, Dist(inc.X, inc.Z, r.ExtractX, r.ExtractZ), 4f, "30 m out (to the nav grid)");
            var a = r.Mechs[r.Activator];
            float away = (inc.X - r.ExtractX) * (r.ExtractX - a.X) + (inc.Z - r.ExtractZ) * (r.ExtractZ - a.Z);
            Assert.Greater(away, 0f, "on the side away from the activator");
        }

        [Test]
        public void TheMarker_IsAtLeast20mFromEveryMech()
        {
            var ev = new List<HlEvent>();
            var r = BossStage.Activate(AtApproach(2), ev, 3f);
            var inc = ev.Find(e => e.Type == HlEv.BossIncoming);
            foreach (var m in r.Mechs) Assert.GreaterOrEqual(Dist(inc.X, inc.Z, m.X, m.Z), HlWarden.LandMechClear, "mech " + m.Idx);
        }

        [Test]
        public void ItLands8sAfterTheActivation()
        {
            var r = Staged(out var w);
            Assert.AreEqual(r.ActivatedAt + (int)Math.Round(HlTune.BossLandDelay * Hz), r.BossLandAt);
            Assert.GreaterOrEqual(r.Tick, r.BossLandAt); Assert.LessOrEqual(r.Tick, r.BossLandAt + 1);
            Assert.AreEqual(r.BossLandX, w.X, 1e-4f); Assert.AreEqual(r.BossLandZ, w.Z, 1e-4f);
        }

        // The landing stomp on a mech `off` metres from the marker: the damage it took.
        static float StompAt(float off)
        {
            var r = BossStage.Activate(AtApproach(god: false), null, 3f);
            Assert.AreEqual(6, r.Queue[0]); r.Queue.RemoveRange(1, r.Queue.Count - 1);
            var m = r.Mechs[0];
            while (r.Tick < r.BossLandAt - 3) { Step(r); r.Events.Clear(); }
            r.DevTeleport(m, r.BossLandX + off, r.BossLandZ);
            m.Armor = m.MaxArmor; float took = 0;
            foreach (var (_, e) in Run(r, 6)) if (e.Type == HlEv.MechHit && e.A == 0 && e.B == 3) took += e.V;
            return took;
        }

        [Test]
        public void TheLanding_Stomps18WithinSixteenMetres()
        {
            Assert.AreEqual(HlWarden.LandStompDmg * LevelScale.Dmg(Switch, 1), StompAt(12f), 0.6f);
        }

        [Test]
        public void TheLanding_SparesAMechSeventeenMetresOff()
        {
            Assert.AreEqual(0f, StompAt(HlWarden.LandStompR + 1f));
        }

        [Test]
        public void ExtractNeedsItDead_ItIsTheChargeBoss_AndItsDeathStartsTheCharge()
        {
            var r = Quick(out var w);
            Assert.AreEqual(w.Id, r.ChargeBossId);
            r.Charge = 1f;
            Run(r, 2 * Hz, () => r.DevTeleport(r.Mechs[0], r.ExtractX + 3f, r.ExtractZ));
            Assert.IsFalse(r.Choosing, "a full charge waits while it lives"); Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            Hit(r, w, w.Hp + 1e5f, 0);
            Assert.IsFalse(w.Alive); Assert.AreEqual(ExtractPhase.Charge, r.Phase);
        }

        // ---- health (base x level growth x the Juggernaut's ease)

        static readonly float[] HullHp = { 1500f, 2700f, 3570f, 4080f, 4590f }, LegHp = { 510f, 918f, 1213.8f, 1387.2f, 1560.6f }, PlatHp = { 225f, 405f, 535.5f, 612f, 688.5f };   // as tuned (GDD-D187: 3000 / 1020 / 450 x 0.5, 0.9, 1.19, 1.36, 1.53)

        [Test]
        public void HullHealth_Levels1To5()
        {
            for (int lv = 1; lv <= 5; lv++) { Quick(out var w, 1, lv); Assert.AreEqual(HullHp[lv - 1], w.MaxHp, 0.6f, "level " + lv); }
        }

        [Test]
        public void LegHealth_Levels1To5()
        {
            for (int lv = 1; lv <= 5; lv++) { Quick(out var w, 1, lv); foreach (var l in w.W.Legs) Assert.AreEqual(LegHp[lv - 1], l.MaxHp, 0.6f, "level " + lv); }
        }

        [Test]
        public void PlatformHealth_Levels1To5()
        {
            for (int lv = 1; lv <= 5; lv++) { Quick(out var w, 1, lv); foreach (var p in w.W.Plats) Assert.AreEqual(PlatHp[lv - 1], p.MaxHp, 0.6f, "level " + lv); }
        }

        // ---- the body: parts, riders, the cap

        [Test]
        public void ItHasFourLegsAndTwoPlatforms_AsPartsOfIt()
        {
            Quick(out var w);
            for (int l = 0; l < 4; l++) { var p = w.W.Legs[l]; Assert.AreEqual(EnemyKind.Part, p.Kind); Assert.AreEqual(w.Id, p.Host); Assert.AreEqual(l, p.Slot); }
            for (int k = 0; k < 2; k++) { var p = w.W.Plats[k]; Assert.AreEqual(EnemyKind.Part, p.Kind); Assert.AreEqual(w.Id, p.Host); Assert.AreEqual(4 + k, p.Slot); }
        }

        [Test]
        public void TwoRiders_SitOnThePlatforms_AtTheRigsRiderSockets()
        {
            var r = Quick(out var w);
            Step(r);
            for (int k = 0; k < 2; k++)
            {
                var x = w.W.Riders[k];
                Assert.AreEqual(EnemyKind.Sniper, x.Kind); Assert.AreEqual(w.Id, x.Host);
                Assert.AreEqual(w.Y + HlWarden.SeatY, x.Y, 1e-3f);
                Assert.AreEqual(Math.Sqrt(HlWarden.SeatX * HlWarden.SeatX + HlWarden.SeatZ * HlWarden.SeatZ), Dist(x.X, x.Z, w.X, w.Z), 1e-3f);
                Assert.AreEqual(w.W.Plats[k].X, x.X, 1e-4f); Assert.AreEqual(w.W.Plats[k].Z, x.Z, 1e-4f);
            }
        }

        [Test]
        public void ARider_HasTheLevelsSniperHealth()
        {
            var r = Quick(out var w, 1, 3);
            Assert.AreEqual(HlRoster.SniperHp * LevelScale.WalkerHp(Switch, 3) * HlTune.CrackHpMul(r.CrackdownScaleTier), w.W.Riders[0].MaxHp, 1e-3f);   // GDD-D179: a rider is a mob, not the boss
        }

        [Test]
        public void ItsLegsPlatformsAndRiders_AreOutsideTheWave5Cap()
        {
            var r = Quick(out var w);
            Assert.AreEqual(0, r.Wave5Minors());
        }

        [Test]
        public void ThePartsFollowTheBody_AsItWalksAndTurns()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w);
            Run(r, 4 * Hz, () => Put(r, r.Mechs[0], w, 30f, 30f));
            float fx = (float)Math.Sin(w.Head), fz = (float)Math.Cos(w.Head);
            for (int l = 0; l < 4; l++)
            {
                var p = w.W.Legs[l]; float lx = Raid.LegSideX(l) * HlWarden.LegX, lz = Raid.LegSideZ(l) * HlWarden.LegZ;
                Assert.AreEqual(w.X + lx * fz + lz * fx, p.X, 1e-2f, "leg " + l); Assert.AreEqual(w.Z - lx * fx + lz * fz, p.Z, 1e-2f, "leg " + l);
            }
        }

        // ---- walking

        [Test]
        public void ItWalksAt1Point5MetresASecond()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w);
            Run(r, 6 * Hz, () => Put(r, r.Mechs[0], w, 0f, 60f));   // straight ahead, far: it walks and never turns
            Assert.AreEqual(HlWarden.Speed, (float)Math.Sqrt(w.Vx * w.Vx + w.Vz * w.Vz), 0.01f);   // the heading's basis is DetMath's table sin/cos (TDD-D36), good to about 0.1%
        }

        [Test]
        public void ItTurns25DegreesASecond()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w);
            Run(r, 2 * Hz, () => Put(r, r.Mechs[0], w, 0f, -40f));   // always behind it: it keeps turning
            Assert.AreEqual(HlWarden.Turn, Math.Abs(w.W.TurnRate), 1e-3f);
        }

        [Test]
        public void ItStopsWalking_WhenTheNearestMechIs21mOrCloser()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w);
            Run(r, 2 * Hz, () => Put(r, r.Mechs[0], w, 0f, HlWarden.WalkNear - 1f));
            Assert.AreEqual(0f, w.Vx, 1e-6f); Assert.AreEqual(0f, w.Vz, 1e-6f);
        }

        [Test]
        public void TheGaitSnapshot_SumsTheDistanceWalked()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w);
            float x0 = w.X, z0 = w.Z, walked0 = w.W.Walked;
            Run(r, 3 * Hz, () => Put(r, r.Mechs[0], w, 0f, 60f));
            Assert.AreEqual(Dist(w.X, w.Z, x0, z0), w.W.Walked - walked0, 1e-2f, "a straight walk: walked = the distance");
        }

        [Test]
        public void ItStaysInsideTheClearDisc()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w);
            float disc = r.ZoneFull - HlWarden.DiscInset, max = 0f;
            Run(r, 40 * Hz, () => { r.DevTeleport(r.Mechs[0], r.ExtractX + 120f, r.ExtractZ); max = Math.Max(max, Dist(w.X, w.Z, r.ExtractX, r.ExtractZ)); });
            Assert.LessOrEqual(max, Math.Max(disc, HlWarden.LandFrom) + 0.05f);
        }

        // ---- damage

        [Test]
        public void TheHull_TakesHalf_WhileARiderRides()
        {
            var r = Quick(out var w);
            Assert.AreEqual(50f, Hit(r, w, 100f), 1e-3f);
        }

        [Test]
        public void TheHull_TakesFull_OnceNoRiderRides()
        {
            var r = Quick(out var w); KillRiders(r, w);
            Assert.AreEqual(100f, Hit(r, w, 100f), 1e-3f);
        }

        [Test]
        public void LightGuns_DoHalfOnTheHull()
        {
            var r = Quick(out var w); KillRiders(r, w);
            Assert.AreEqual(50f, Hit(r, w, 100f, -1, HitKind.Light), 1e-3f);
        }

        [Test]
        public void LegsAndPlatforms_TakeFullDamage_LightGunsToo()
        {
            var r = Quick(out var w);
            Assert.AreEqual(40f, Hit(r, w.W.Legs[0], 40f, -1, HitKind.Light), 1e-3f);
            Assert.AreEqual(40f, Hit(r, w.W.Plats[0], 40f, -1, HitKind.Light), 1e-3f);
        }

        [Test]
        public void APerfect_DoesNotStaggerIt()
        {
            var r = Quick(out var w);
            r.Events.Clear();
            r.hitEnemy(w, 10f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreEqual(0f, w.Stag);
            Assert.IsFalse(r.Events.Exists(e => e.Type == HlEv.Stagger));
        }

        // ---- legs

        [Test]
        public void ALegBreak_StaggersIt2Point5Seconds()
        {
            var r = Quick(out var w);
            Break(r, w.W.Legs[0]);
            Assert.AreEqual(HlWarden.LegStagger, w.Stag, 1e-4f);
            Assert.IsTrue(w.W.LegBroken(0)); Assert.IsNull(w.W.Legs[0]);
        }

        [Test]
        public void TheStagger_PausesItsTimers()
        {
            var r = Quick(out var w);
            w.W.BarrageCd = 5f; Break(r, w.W.Legs[1]);
            Run(r, Hz);
            Assert.AreEqual(5f, w.W.BarrageCd, 1e-4f);
        }

        [Test]
        public void TheStagger_OpensTheEye_DoubleDamageArmourIgnored()
        {
            var r = Quick(out var w); KillRiders(r, w);
            Break(r, w.W.Legs[2]);
            Assert.IsTrue(w.CoreOpen);
            Assert.AreEqual(100f * (1f + HlTune.StaggerTaken) * HlWarden.WeakMul, Hit(r, w, 100f, -1, HitKind.Light), 1e-3f, "x2, x1.5 staggered, no light-gun half");
        }

        [Test]
        public void ABrokenLeg_SlowsItsWalk20Percent()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w);
            Break(r, w.W.Legs[3]);
            Run(r, 5 * Hz, () => Put(r, r.Mechs[0], w, 0f, 60f));
            Assert.AreEqual(HlWarden.Speed * (1f - HlWarden.LegSlow), (float)Math.Sqrt(w.Vx * w.Vx + w.Vz * w.Vz), 0.01f);   // DetMath basis, about 0.1%
        }

        [Test]
        public void ALegOrAPlatform_Pays9Bandwidth()
        {
            var r = Quick(out var w); var m = r.Mechs[0];
            m.Bw.Value = 0f; Break(r, w.W.Legs[0], 0);
            Assert.AreEqual(HlWarden.PartBw, m.Bw.Value, 1e-4f);
            m.Bw.Value = 0f; Break(r, w.W.Plats[1], 0);
            Assert.AreEqual(HlWarden.PartBw, m.Bw.Value, 1e-4f);
        }

        [Test]
        public void ALegBreak_FiresWardenLegBreakAndStagger()
        {
            var r = Quick(out var w); r.Events.Clear();
            Break(r, w.W.Legs[2]);
            var lb = r.Events.Find(e => e.Type == HlEv.WardenLegBreak);
            Assert.AreEqual(w.Id, lb.A); Assert.AreEqual(2, lb.B); Assert.AreEqual(1f, lb.V);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.Stagger && e.A == w.Id));
        }

        // ---- the collapse

        static Raid Collapsed(out Enemy w, bool god = true, Action<Raid, Enemy> before = null)
        {
            var r = Quick(out w, 1, 1, god);
            before?.Invoke(r, w);
            for (int l = 0; l < 4; l++) Break(r, w.W.Legs[l]);
            return r;
        }

        [Test]
        public void FourLegs_BringItDown_CollapseTimeAfterTheFourthBreak()
        {
            var r = Collapsed(out var w);
            int broke = r.Tick;
            int down = -1;
            foreach (var (t, e) in Run(r, 3 * Hz)) if (e.Type == HlEv.WardenCollapse && e.B == 1) down = t;
            Assert.AreEqual(broke + (int)Math.Round(HlWarden.CollapseTime * Hz), down, 1);
            Assert.AreEqual(2, w.W.Down);
        }

        [Test]
        public void TheCollapse_TakesAQuarterOfItsFullHullHealth()
        {
            var r = Collapsed(out var w);
            float before = w.Hp;
            Run(r, 2 * Hz);
            UnityEngine.Debug.Log($"DBGCOLLAPSE max {w.MaxHp} before {before} after {w.Hp} alive {w.Alive}");
            Assert.AreEqual(Math.Round(HlWarden.CollapseHullCut * w.MaxHp), before - w.Hp, 1e-3f);
        }

        [Test]
        public void TheCollapse_Hits30ToAMechUnderTheHull()
        {
            var r = Collapsed(out var w, god: false, before: (rr, ww) => { Quiet(ww); KillRiders(rr, ww); });
            Put(r, r.Mechs[0], w, 2f, 2f);
            var hits = Run(r, 2 * Hz).FindAll(x => x.ev.Type == HlEv.MechHit && x.ev.B == 2);
            Assert.AreEqual(1, hits.Count); Assert.AreEqual(HlWarden.CollapseMechDmg, hits[0].ev.V, 1e-3f);
        }

        [Test]
        public void TheCollapse_Hits400ToAnEnemyUnderTheHull()
        {
            var r = Quick(out var w); Quiet(w); KillRiders(r, w);
            Put(r, r.Mechs[0], w, 0f, 0f);
            var walker = r.SpawnAt(EnemyKind.Walker, false, w.X + 2f, w.Z + 2f);
            for (int t = 0; t < 5 * Hz && walker.Dropping; t++) { Put(r, r.Mechs[0], w, 0f, 0f); Step(r); r.Events.Clear(); }
            for (int l = 0; l < 4; l++) Break(r, w.W.Legs[l]);
            float hit = 0f;
            foreach (var (_, e) in Run(r, 2 * Hz, () => Put(r, r.Mechs[0], w, 0f, 0f))) if (e.Type == HlEv.EnemyHit && e.A == walker.Id && e.B == -1) hit = Math.Max(hit, e.V);
            Assert.AreEqual(HlWarden.CollapseEnemyDmg, hit, 1e-3f);
        }

        [Test]
        public void Down_ItNoLongerWalksClawsOrStomps()
        {
            var r = Collapsed(out var w, before: (rr, ww) => { ww.Hp = 0.45f * ww.MaxHp; Quiet(ww, barrage: true, claw: false, stomp: false, hatch: true); });
            Run(r, 3 * Hz);
            float x = w.X, z = w.Z;
            var ev = Run(r, 8 * Hz, () => Put(r, r.Mechs[0], w, 0f, HlWarden.HullHalfD + 8f));
            Assert.AreEqual(x, w.X); Assert.AreEqual(z, w.Z);
            Assert.IsFalse(ev.Exists(e => e.ev.Type == HlEv.WardenClawTell || e.ev.Type == HlEv.WardenStompTell));
        }

        [Test]
        public void Down_ItsEyeStaysOpen()
        {
            var r = Collapsed(out var w);
            Run(r, 10 * Hz);
            Assert.IsTrue(w.CoreOpen);
        }

        // ---- the riders

        [Test]
        public void TheRiders_FireInTurn_AtLeast1Point5SecondsApart()
        {
            var r = Quick(out var w); Quiet(w);
            var ids = new HashSet<int> { w.W.Riders[0].Id, w.W.Riders[1].Id };
            var shots = Run(r, 20 * Hz, () => Put(r, r.Mechs[0], w, 0f, 40f)).FindAll(x => x.ev.Type == HlEv.SniperShot && ids.Contains(x.ev.A));
            Assert.GreaterOrEqual(shots.Count, 3);
            Assert.IsTrue(shots.Exists(x => x.ev.A == w.W.Riders[0].Id) && shots.Exists(x => x.ev.A == w.W.Riders[1].Id), "both fire");
            for (int i = 1; i < shots.Count; i++) Assert.GreaterOrEqual(shots[i].tick - shots[i - 1].tick, (int)(HlWarden.RiderGap * Hz) - 1, "shot " + i);
        }

        [Test]
        public void TheRiders_CannotSeeAMechUnderTheHull()
        {
            var r = Quick(out var w); Quiet(w);
            var ids = new HashSet<int> { w.W.Riders[0].Id, w.W.Riders[1].Id };
            var ev = Run(r, 10 * Hz, () => Put(r, r.Mechs[0], w, 3f, -2f));
            Assert.IsFalse(ev.Exists(x => x.ev.Type == HlEv.SniperTell && x.ev.B == 0 && ids.Contains(x.ev.A)));
        }

        [Test]
        public void BreakingAPlatform_DropsItsRiderToTheStreet_60AndA2sStun()
        {
            var r = Quick(out var w); Quiet(w);
            var x = w.W.Riders[0]; r.Events.Clear();
            Break(r, w.W.Plats[0]);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.RiderFall && e.A == x.Id && e.B == 0));
            Assert.AreEqual(0, x.Host); Assert.IsNull(w.W.Riders[0]);
            float hp = x.Hp; bool fell = false;
            for (int t = 0; t < 6 * Hz && !fell; t++)
            {
                Step(r);
                foreach (var e in r.Events) if (e.Type == HlEv.SniperFell && e.A == x.Id) fell = true;
                r.Events.Clear();
            }
            Assert.IsTrue(fell, "it lands");
            Assert.AreEqual(HlRoster.SniperFallDmg, hp - x.Hp, 1e-3f);
            Assert.AreEqual(HlRoster.SniperStun, x.Stag, 2 * Dt);
        }

        [Test]
        public void BreakingBothPlatforms_EndsTheHalfDamage()
        {
            var r = Quick(out var w);
            Break(r, w.W.Plats[0]); Break(r, w.W.Plats[1]);
            Assert.AreEqual(100f, Hit(r, w, 100f), 1e-3f);
        }

        [Test]
        public void ARiderShotDead_FiresRiderFall()
        {
            var r = Quick(out var w); var x = w.W.Riders[1];
            Hit(r, x, x.Hp + 100f, 0);
            Assert.IsTrue(Run(r, 1).Exists(e => e.ev.Type == HlEv.RiderFall && e.ev.A == x.Id && e.ev.B == 1));
            Assert.IsNull(w.W.Riders[1]);
        }

        // ---- Blackout

        [Test]
        public void Blackout_ShutsTheHullOff3s_AndTheRidersTheFullTime()
        {
            var r = Quick(out var w); var m = r.Mechs[0];
            m.Bw.Value = 100f;
            r.DevCast(m, Power.Blackout, w.X, w.Y, w.Z);
            Step(r);
            Assert.AreEqual(HlTune.BossBlackoutFrac * HlTune.BlackoutTime, w.Off, 2 * Dt);
            Assert.Greater(w.W.Riders[0].Off, HlTune.BlackoutTime - 3 * Dt);
        }

        // ---- the barrage

        // The first barrage after a quiet landing, the mech held `ahead` metres in front: the call, its rings, and the raid.
        static (Raid r, Enemy w, HlEvent call, List<HlEvent> rings) Barrage(float ahead = 40f, bool god = true)
        {
            var r = Quick(out var w, 1, 1, god); KillRiders(r, w); Quiet(w, barrage: false);
            HlEvent call = default; var rings = new List<HlEvent>();
            for (int t = 0; t < 10 * Hz && call.Type != HlEv.WardenBarrage; t++)
            {
                Put(r, r.Mechs[0], w, 0f, ahead);
                Step(r);
                foreach (var e in r.Events) { if (e.Type == HlEv.WardenBarrage) call = e; if (e.Type == HlEv.WardenShellRing) rings.Add(e); }
                r.Events.Clear();
            }
            Assert.AreEqual(HlEv.WardenBarrage, call.Type, "it fired");
            return (r, w, call, rings);
        }

        [Test]
        public void TheBarrage_FiresEvery9Seconds()
        {
            var (r, w, _, _) = Barrage();
            var calls = Run(r, 20 * Hz, () => Put(r, r.Mechs[0], w, 0f, 40f)).FindAll(x => x.ev.Type == HlEv.WardenBarrage);
            Assert.GreaterOrEqual(calls.Count, 2);
            Assert.AreEqual(HlWarden.BarrageEvery * Hz, calls[1].tick - calls[0].tick, 1);
        }

        [Test]
        public void TheBarrage_FiresEvery7Seconds_BelowHalf()
        {
            var (r, w, _, _) = Barrage();
            w.Hp = 0.45f * w.MaxHp; Quiet(w, barrage: false);
            var calls = Run(r, 20 * Hz, () => Put(r, r.Mechs[0], w, 0f, 40f)).FindAll(x => x.ev.Type == HlEv.WardenBarrage);
            Assert.GreaterOrEqual(calls.Count, 2);
            Assert.AreEqual(HlWarden.BarrageEveryHalf * Hz, calls[1].tick - calls[0].tick, 1);
        }

        [Test]
        public void TheBarrage_IsFourShells6mApart_AlongTheAim_CentredOnTheMech()
        {
            var (_, _, call, rings) = Barrage();
            Assert.AreEqual(HlWarden.Shells, rings.Count);
            for (int i = 0; i < rings.Count; i++)
            {
                float off = (i - 1.5f) * HlWarden.ShellGap;
                Assert.AreEqual(call.X + call.X2 * off, rings[i].X, 1e-3f, "shell " + i); Assert.AreEqual(call.Z + call.Z2 * off, rings[i].Z, 1e-3f, "shell " + i);
            }
        }

        [Test]
        public void TheBarrage_RingsShow2sAhead_Landing0Point15sApart()
        {
            var (r, w, _, rings) = Barrage();
            int call = r.Tick;
            var lands = Run(r, 3 * Hz).FindAll(x => x.ev.Type == HlEv.WardenShell);
            Assert.AreEqual(HlWarden.Shells, lands.Count);
            for (int i = 0; i < lands.Count; i++)
            {
                Assert.AreEqual(HlWarden.ShellRing + i * HlWarden.ShellStagger, rings[i].V, 1e-4f);
                Assert.AreEqual(call + rings[i].V * Hz, lands[i].tick, 1.01f, "shell " + i);
            }
        }

        [Test]
        public void TheBarrage_IsLockedAtTheCall()
        {
            var (r, w, _, rings) = Barrage();
            var lands = Run(r, 3 * Hz, () => Put(r, r.Mechs[0], w, 15f, 40f)).FindAll(x => x.ev.Type == HlEv.WardenShell);
            for (int i = 0; i < lands.Count; i++) { Assert.AreEqual(rings[i].X, lands[i].ev.X, 1e-4f); Assert.AreEqual(rings[i].Z, lands[i].ev.Z, 1e-4f); }
        }

        [Test]
        public void AShell_Hits20WithinFourMetres()
        {
            var (r, w, _, _) = Barrage(god: false);
            var ev = Run(r, 3 * Hz);   // the mech stays where it stood: 3 m from the two middle shells, 9 m from the outer two
            var shells = ev.FindAll(x => x.ev.Type == HlEv.WardenShell);
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 0 }, shells.ConvertAll(x => x.ev.B));
            foreach (var h in ev.FindAll(x => x.ev.Type == HlEv.MechHit)) Assert.AreEqual(HlWarden.ShellDmg * LevelScale.Dmg(Switch, 1), h.ev.V, 1e-3f);
        }

        [Test]
        public void AShell_Hits40ToAnEnemy()
        {
            var (r, w, _, rings) = Barrage();
            r.Dev.Freeze = true;
            var walker = r.SpawnAt(EnemyKind.Walker, false, rings[0].X, rings[0].Z);
            float hit = 0f;
            foreach (var (_, e) in Run(r, 3 * Hz)) if (e.Type == HlEv.EnemyHit && e.A == walker.Id) hit += e.V;
            Assert.AreEqual(HlWarden.ShellEnemyDmg, hit, 1e-3f);
        }

        [Test]
        public void TheBarrage_IgnoresAMechCloserThan18m()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w, barrage: false); w.W.BarrageCd = 0f;
            var ev = Run(r, 3 * Hz, () => Put(r, r.Mechs[0], w, HlWarden.HullHalfW + 2f, 0f));
            Assert.IsFalse(ev.Exists(x => x.ev.Type == HlEv.WardenBarrage));
        }

        // ---- the claws

        [Test]
        public void TheClaws_Tell0Point8s_ThenHit18AndShove()
        {
            var r = Quick(out var w, 1, 1, false); KillRiders(r, w); Quiet(w, claw: false); w.W.ClawCd = 0f;
            var m = r.Mechs[0];
            int tell = -1, strike = -1; float dmg = 0; bool shoved = false;
            for (int t = 0; t < 3 * Hz && strike < 0; t++)
            {
                if (tell < 0) Put(r, m, w, 0f, HlWarden.HullHalfD + 8f);
                Step(r);
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.WardenClawTell && tell < 0) tell = r.Tick;
                    if (e.Type == HlEv.WardenClaw) { strike = r.Tick; shoved = m.ShoveT > 0; }
                    if (e.Type == HlEv.MechHit && e.B == 1) dmg += e.V;
                }
                r.Events.Clear();
            }
            Assert.Greater(tell, 0, "a tell"); Assert.AreEqual(HlWarden.ClawTell * Hz, strike - tell, 1);
            Assert.AreEqual(HlWarden.ClawDmg * LevelScale.Dmg(Switch, 1), dmg, 1e-3f); Assert.IsTrue(shoved);
        }

        [Test]
        public void TheClaws_IgnoreAMechOutside50Degrees()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w, claw: false); w.W.ClawCd = 0f;
            var ev = Run(r, 4 * Hz, () => Put(r, r.Mechs[0], w, 30f, HlWarden.HullHalfD + 8f));
            Assert.IsFalse(ev.Exists(x => x.ev.Type == HlEv.WardenClawTell));
        }

        [Test]
        public void TheClaws_IgnoreAMechUnder4mBeyondTheFrontEdge()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w, claw: false); w.W.ClawCd = 0f;
            var ev = Run(r, 4 * Hz, () => Put(r, r.Mechs[0], w, 0f, HlWarden.HullHalfD + 2f));
            Assert.IsFalse(ev.Exists(x => x.ev.Type == HlEv.WardenClawTell));
        }

        [Test]
        public void TheClaws_StrikeEvery5Seconds()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w, claw: false); w.W.ClawCd = 0f;
            var tells = Run(r, 12 * Hz, () => Put(r, r.Mechs[0], w, 0f, HlWarden.HullHalfD + 8f)).FindAll(x => x.ev.Type == HlEv.WardenClawTell);
            Assert.GreaterOrEqual(tells.Count, 2);
            Assert.AreEqual(HlWarden.ClawEvery * Hz, tells[1].tick - tells[0].tick, 1);
        }

        // ---- below half: the stomp and the belly ticks

        [Test]
        public void TheStomp_NeverAboveHalfHealth()
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w, stomp: false); w.W.StompCd = 0f;
            var ev = Run(r, 8 * Hz, () => Put(r, r.Mechs[0], w, 2f, 0f));
            Assert.IsFalse(ev.Exists(x => x.ev.Type == HlEv.WardenStompTell));
        }

        [Test]
        public void TheStomp_BelowHalf_Tells1s_Then25Within13m()
        {
            var r = Quick(out var w, 2, 1, false); KillRiders(r, w); Quiet(w, stomp: false);
            w.Hp = 0.45f * w.MaxHp;
            int tell = -1, stomp = -1; var hit = new List<HlEvent>();
            for (int t = 0; t < 3 * Hz && stomp < 0; t++)
            {
                Put(r, r.Mechs[0], w, 2f, 0f); Put(r, r.Mechs[1], w, HlWarden.StompR + 1.5f, 0f);
                Step(r);
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.WardenStompTell && tell < 0) tell = r.Tick;
                    if (e.Type == HlEv.WardenStomp) stomp = r.Tick;
                    if (e.Type == HlEv.MechHit && e.B == 1) hit.Add(e);
                }
                r.Events.Clear();
            }
            Assert.Greater(tell, 0); Assert.AreEqual(HlWarden.StompTell * Hz, stomp - tell, 1);
            Assert.AreEqual(1, hit.Count, "the mech under it, not the one 14.5 m out"); Assert.AreEqual(0, hit[0].A);
            Assert.AreEqual(HlWarden.StompDmg * LevelScale.Dmg(Switch, 1), hit[0].V, 1e-3f);
        }

        // Below half with the mech far: the hatch events and the ticks it dropped.
        static (Raid r, Enemy w, List<(int tick, HlEvent ev)> ev) Hatch(int seconds)
        {
            var r = Quick(out var w); KillRiders(r, w); Quiet(w, hatch: false);
            w.Hp = 0.45f * w.MaxHp;
            var ev = Run(r, seconds * Hz, () => Put(r, r.Mechs[0], w, 0f, 60f));
            return (r, w, ev);
        }

        [Test]
        public void BelowHalf_ATickPackDropsFromTheBelly_AfterA1sHatchTell()
        {
            var (r, w, ev) = Hatch(6);
            var tell = ev.Find(x => x.ev.Type == HlEv.WardenHatch && x.ev.B == 0);
            var drop = ev.Find(x => x.ev.Type == HlEv.WardenHatch && x.ev.B > 0);
            Assert.AreEqual(HlWarden.HatchTell * Hz, drop.tick - tell.tick, 1);
            Assert.AreEqual(HlWarden.HatchCount(1), drop.ev.B);
            Assert.AreEqual(4, HlWarden.HatchCount(1)); Assert.AreEqual(6, HlWarden.HatchCount(5));
        }

        [Test]
        public void TheTickPacks_ComeEvery15Seconds()
        {
            var (r, w, ev) = Hatch(22);
            var tells = ev.FindAll(x => x.ev.Type == HlEv.WardenHatch && x.ev.B == 0);
            Assert.GreaterOrEqual(tells.Count, 2);
            Assert.AreEqual(HlWarden.HatchEvery * Hz, tells[1].tick - tells[0].tick, 1);
        }

        [Test]
        public void TheTickPacks_AreOutsideTheCap()
        {
            var (r, w, _) = Hatch(6);
            Assert.IsTrue(r.Enemies.Exists(e => e.Alive && e.Kind == EnemyKind.Tick && e.Owner == w.Id));
            Assert.AreEqual(0, r.Wave5Minors());
        }

        [Test]
        public void TheTickPacks_DieWithIt()
        {
            var (r, w, _) = Hatch(6);
            var ticks = r.Enemies.FindAll(e => e.Alive && e.Kind == EnemyKind.Tick && e.Owner == w.Id);
            Assert.IsNotEmpty(ticks);
            Hit(r, w, w.Hp + 1e5f, 0);
            foreach (var t in ticks) Assert.IsFalse(t.Alive);
        }

        // ---- the kill

        [Test]
        public void TheKill_Pays40Bandwidth()
        {
            var r = Quick(out var w); var m = r.Mechs[0];
            m.Bw.Value = 0f;
            Hit(r, w, w.Hp + 1e5f, 0);
            Assert.AreEqual(HlWarden.KillBw, m.Bw.Value, 1e-4f);
        }

        [Test]
        public void TheKill_PaysScrap1Point25TimesTheJuggernauts()
        {
            var r = Quick(out var w); var m = r.Mechs[0];
            var rng = r.Rng; int rolled = HlRoster.BossScrapMin + rng.Range(0, HlRoster.BossScrapMax - HlRoster.BossScrapMin + 1);
            int want = ScrapPayout.Cubes(Switch, new ScrapPayout.Kill { Rolled = rolled, EliteMul = HlRoster.BossScrapMul * HlRoster.BossEase(1) * HlWarden.ScrapMul, Level = 1, Combo = m.Combo });
            r.Events.Clear();
            Hit(r, w, w.Hp + 1e5f, 0);
            var k = r.Events.Find(e => e.Type == HlEv.EnemyKilled && e.A == w.Id);
            Assert.AreEqual(want, (int)k.V);
        }

        [Test]
        public void ItsDeath_TakesItsPartsWith_AndDropsItsRiders()
        {
            var r = Quick(out var w);
            var parts = r.Enemies.FindAll(e => e.Kind == EnemyKind.Part); var riders = new List<Enemy>(w.W.Riders);
            Hit(r, w, w.Hp + 1e5f, 0);
            foreach (var p in parts) Assert.IsFalse(p.Alive);
            foreach (var x in riders) { Assert.IsTrue(x.Alive, "it fights on"); Assert.AreEqual(0, x.Host); }
        }

        // ---- co-op: the same inputs give the same raid

        static PilotInput Fire(Mech m, Enemy w) => w == null || !w.Alive ? BossStage.Idle(m) : PilotInput.Make(0f, 0f, w.X, w.CentreY, w.Z, PilotInput.Fire);

        [Test]
        public void TwoMachines_StayHashEqual_ThroughTheFight()
        {
            var a = Quick(out var wa, 2); var b = Quick(out var wb, 2);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            for (int t = 0; t < 40 * Hz; t++)
            {
                a.Step(new[] { Fire(a.Mechs[0], wa.W.Legs[0] ?? wa), Fire(a.Mechs[1], wa) });
                b.Step(new[] { Fire(b.Mechs[0], wb.W.Legs[0] ?? wb), Fire(b.Mechs[1], wb) });
                a.Events.Clear(); b.Events.Clear();
                if (t % Hz == 0) Assert.AreEqual(a.StateHash(), b.StateHash(), "tick " + a.Tick);
            }
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

    }

    // The W1 view hookup (WardenView): the sim's body numbers match the canon rig, and the gait's input is a pure function of the snapshot.
    public class HardlightWardenHookupTests
    {
        [Test]
        public void TheSimsRiderSeats_AreTheRigsRiderSockets()
        {
            var rest = WardenRest.Standard;
            var right = WardenRigData.RiderPlatformR * rest.Mpu; var left = WardenRigData.RiderPlatformL * rest.Mpu;
            Assert.AreEqual(Raid.PlatSideX(0) * HlWarden.SeatX, right.x, 0.02f, "slot 0 is the rig's rider_platform_r");
            Assert.AreEqual(Raid.PlatSideX(1) * HlWarden.SeatX, left.x, 0.02f);
            Assert.AreEqual(HlWarden.SeatY, right.y + rest.HullY, 0.02f); Assert.AreEqual(HlWarden.SeatZ, right.z, 0.02f);
        }

        [Test]
        public void TheSimsFeet_AreTheRigsRestFeet()
        {
            var rest = WardenRest.Standard;
            for (int l = 0; l < WardenRigData.LegCount; l++)
            {
                Assert.AreEqual(Raid.LegSideX(l) * HlWarden.FootX, rest.Home[l].x, 0.15f, "leg " + l);
                Assert.AreEqual(Raid.LegSideZ(l) * HlWarden.FootZ, rest.Home[l].z, 0.15f, "leg " + l);
            }
            Assert.AreEqual(HlWarden.BellyY, rest.HullY, 0.05f);
        }

        [Test]
        public void TheGaitInput_IsTheSnapshot_TravelIsWalkedPlusTurnRadiusTimesTurned()
        {
            var e = new Enemy { Kind = EnemyKind.Boss, Boss = BossKind.Warden, W = new WardenState { Walked = 12f, Turned = 0.5f, TurnRate = 0.3f, Broken = 0b0101, Down = 2 }, Vx = 1f, Vz = 0f, Head = 0f };
            var g = WardenView.Input(e, UnityEngine.Vector3.zero, 0f, 0f);
            Assert.AreEqual(12f + WardenGait.TurnRadius * 0.5f, g.Travel, 1e-4f);
            Assert.AreEqual(0.3f, g.TurnRate); Assert.AreEqual(1f, g.Collapse);
            Assert.AreEqual(new UnityEngine.Vector4(1f, 0f, 1f, 0f), g.Broken);
            Assert.AreEqual(1f, g.Velocity.x, 1e-4f, "body x is its right"); Assert.AreEqual(0f, g.Velocity.y, 1e-4f);
        }

        [Test]
        public void ThePoseWeights_FollowTheTells()
        {
            var s = new WardenState { Act = WardenAct.Claw, ActT = HlWarden.ClawTell * 0.5f };
            Assert.AreEqual(0.5f, s.ClawOpen, 1e-4f); Assert.AreEqual(0f, s.Stomp);
            s.Act = WardenAct.Stomp; s.ActT = 0f; Assert.AreEqual(1f, s.Stomp, 1e-4f); Assert.AreEqual(0f, s.ClawOpen);
            s.Act = WardenAct.None; s.Down = 1; s.DownT = HlWarden.CollapseTime * 0.25f; Assert.AreEqual(0.75f, s.Collapse, 1e-4f);
        }
    }
}
