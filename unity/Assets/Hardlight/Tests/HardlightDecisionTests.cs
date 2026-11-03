using System;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // kr0's four calls of 2026-11-02, one rule per test: a new seed every game, half scrap for a normal kill, the air dash,
    // and a mech at 80% size.
    public class HardlightDecisionTests
    {
        static Raid Quiet() => new Raid(HlTune.Seed, 1, waves: false);
        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7));

        static PilotInput In(Mech m, byte b = 0, float mx = 0, float mz = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(mx, mz, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }
        static void Run(Raid r, int ticks, byte b = 0, float mx = 0, float mz = 0) { for (int t = 0; t < ticks; t++) r.Step(new[] { In(r.Mechs[0], b, mx, mz) }); }
        static int Count(Raid r, HlEv type, Predicate<HlEvent> also = null) { int n = 0; foreach (var e in r.Events) if (e.Type == type && (also == null || also(e))) n++; return n; }
        static Enemy Drone(int id, float x, float y, float z, float hp = HlTune.DroneHp) =>
            new Enemy { Id = id, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 99, Stag = 100 };

        // ---- 1. a new seed every game

        [Test]
        public void ARolledSeed_AlwaysFitsTheSaveRange_AndDiffersWithTheEntropy()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 500; i++) { int s = SeedCode.Roll(i * 977, i * 31 + 5); Assert.IsTrue(SeedCode.IsValid(s)); seen.Add(s); }
            Assert.That(seen.Count, Is.GreaterThan(490), "fresh seeds, not a short cycle");
            Assert.AreNotEqual(SeedCode.Roll(1, 2), SeedCode.Roll(1, 3));
        }

        [Test]
        public void ABlankSeedField_MeansRandom_AndTypedTextIsAStableSeed()
        {
            Assert.IsFalse(SeedCode.TryParse("", out _)); Assert.IsFalse(SeedCode.TryParse("   ", out _)); Assert.IsFalse(SeedCode.TryParse(null, out _));
            Assert.IsTrue(SeedCode.TryParse(" 4242 ", out int n)); Assert.AreEqual(4242, n);
            Assert.IsTrue(SeedCode.TryParse("alpha", out int a)); Assert.IsTrue(SeedCode.TryParse("alpha", out int a2));
            Assert.AreEqual(a, a2); Assert.IsTrue(SeedCode.IsValid(a));
            Assert.IsTrue(SeedCode.TryParse("99999999999999999999", out int big)); Assert.IsTrue(SeedCode.IsValid(big));
            Assert.IsTrue(SeedCode.TryParse("0", out int zero)); Assert.IsTrue(SeedCode.IsValid(zero), "0 is not a valid seed, so it is hashed");
            Assert.IsTrue(SeedCode.TryParse("-5", out int neg)); Assert.IsTrue(SeedCode.IsValid(neg));
        }

        [Test]
        public void TheSeed_DrivesThePlan_AndTheRaid_AndIsSavedAtDropIn()
        {
            var c = Fresh();
            Assert.AreEqual(c.PlanFor(1234).Contract, c.PlanFor(1234).Contract);
            bool differs = false;
            for (int s = 2; s < 40 && !differs; s++) differs = c.PlanFor(s).Contract != c.PlanFor(1).Contract || c.PlanFor(s).Condition != c.PlanFor(1).Condition;
            Assert.IsTrue(differs, "other seeds give other contracts and conditions");
            c.BeginRaid(31337);
            Assert.AreEqual(31337, c.Save.ClimbSeed); Assert.IsNull(c.Save.Validate(RulesProfile.Default), "the saved seed fits Validate");
            ulong H(int seed) { var r = new Raid(seed, 1); var ap = new HlAutopilot(0); var inp = new PilotInput[1]; for (int t = 0; t < 600; t++) { inp[0] = ap.Next(r); r.Step(inp); r.Events.Clear(); } return r.StateHash(); }
            Assert.AreEqual(H(77), H(77), "the same seed replays");
            Assert.AreNotEqual(H(77), H(78));
        }

        [Test]
        public void ASeedThatDoesNotFitValidate_IsNotSaved()
        {
            var c = Fresh(); c.BeginRaid(77);
            c.BeginRaid(0); c.BeginRaid(-3); c.BeginRaid(CampaignSave.MaxSeed + 1);
            Assert.AreEqual(77, c.Save.ClimbSeed); Assert.IsNull(c.Save.Validate(RulesProfile.Default));
        }

        [Test]
        public void ADeath_NoLongerKeepsTheSeed_AndStillResetsTheClimb()
        {
            var c = Fresh(); c.Save.Bank = 300; c.Buy("shotgun"); c.Save.Level = 3; c.BeginRaid(555); int bank = c.Save.Bank;
            c.Lose();
            Assert.AreEqual(RulesProfile.Default.DeathResetLevel, c.Save.Level); Assert.IsTrue(c.Owns("shotgun")); Assert.AreEqual(bank, c.Save.Bank);
            Assert.AreEqual(555, c.Save.ClimbSeed, "Lose leaves the file's last seed alone; the next drop-in rolls or reads a new one");
        }

        [Test]
        public void TheReportLine_NamesTheSeed()
        {
            StringAssert.Contains("424242-L3", Hardlight.Runtime.Ui.ReportScreen.SeedLine(424242, 3));
        }

        // ---- answers review R1: a replay code is seed and level

        [Test]
        public void AReplayCode_ParsesSeedAndLevel_AndPlainTextStillWorks()
        {
            Assert.IsTrue(SeedCode.TryParseCode(RulesProfile.Default, " 1234-L2 ", out int s, out int l)); Assert.AreEqual(1234, s); Assert.AreEqual(2, l);
            Assert.IsTrue(SeedCode.TryParseCode(RulesProfile.Default, "77-l5", out s, out l)); Assert.AreEqual(77, s); Assert.AreEqual(5, l);
            Assert.AreEqual("1234-L2", SeedCode.Code(1234, 2));
            Assert.IsTrue(SeedCode.TryParseCode(RulesProfile.Default, "1234", out s, out l)); Assert.AreEqual(1234, s); Assert.AreEqual(0, l, "no level typed");
            foreach (var bad in new[] { "1234-L6", "1234-L0", "-5", "-L2", "abc-L2x" })
            { Assert.IsTrue(SeedCode.TryParseCode(RulesProfile.Default, bad, out s, out l)); Assert.AreEqual(0, l, bad); Assert.IsTrue(SeedCode.IsValid(s)); }
            Assert.IsTrue(SeedCode.TryParseCode(RulesProfile.Default, "alpha-L3", out s, out l)); Assert.AreEqual(3, l, "a word can carry a level too");
            Assert.IsFalse(SeedCode.TryParseCode(RulesProfile.Default, "  ", out _, out _));
        }

        [Test]
        public void TheSameReplayCode_GivesTheSamePlanAndTheSameStateHash_FromAnyClimbLevel()
        {
            string code = SeedCode.Code(1234, 3);
            ulong Play(int startLevel)
            {
                var c = Fresh(); c.Save.Level = startLevel;
                Assert.IsTrue(c.ApplyCode(code, 99)); Assert.AreEqual(1234, c.Save.ClimbSeed); Assert.AreEqual(3, c.Save.Level);
                var plan = c.PlanFor(c.Save.ClimbSeed);
                var r = new Raid(c.Save.ClimbSeed, 1, true, HlTune.Seed, HlTune.MechSpeed, null, c.Save.Level, plan);
                var ap = new HlAutopilot(0); var inp = new PilotInput[1];
                for (int t = 0; t < 900; t++) { inp[0] = ap.Next(r); r.Step(inp); r.Events.Clear(); }
                return r.StateHash() ^ (ulong)((int)plan.Contract * 31 + (int)plan.Condition * 7 + (int)plan.Twist);
            }
            Assert.AreEqual(Play(1), Play(5), "the report's code replays the raid whatever level the climb is at now");
            var d = Fresh(); Assert.IsFalse(d.ApplyCode("", 4321)); Assert.AreEqual(4321, d.Save.ClimbSeed); Assert.AreEqual(1, d.Save.Level, "blank text keeps the rolled seed and the level");
        }

        // ---- answers review R2: opening grace

        [Test]
        public void AWave1Drone_HoldsFireForTheOpeningGrace_AfterItsOwnLanding()
        {
            var r = new Raid(HlTune.Seed, 1, true); var m = r.Mechs[0];
            m.Armor = m.MaxArmor = 1000f;
            var idle = new PilotInput[1]; float landedAt = -1, firstShot = -1;
            for (int t = 0; t < 60 * 40 && firstShot < 0; t++)
            {
                idle[0] = In(m);
                r.Step(idle);
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.EnemyLanded && e.A >= 0 && landedAt < 0 && r.Wave == 1) landedAt = r.Tick * FixedClock.Dt;
                    if (e.Type == HlEv.EnemyShot && firstShot < 0) firstShot = r.Tick * FixedClock.Dt;
                }
                r.Events.Clear();
            }
            Assert.GreaterOrEqual(landedAt, 0f, "a drone landed"); Assert.GreaterOrEqual(firstShot, 0f, "and still shoots in the end");
            Assert.GreaterOrEqual(firstShot - landedAt, HlTune.OpeningGrace - 0.05f, "no orb inside the grace after the first landing");
        }

        [Test]
        public void TheOpeningGrace_IsWave1Only()
        {
            var r = new Raid(HlTune.Seed, 1, false); r.Wave = 2;
            var b = new Enemy { Id = 1, Kind = EnemyKind.Drone, X = r.Mechs[0].X + 20, Y = r.Mechs[0].Y + 30, Z = r.Mechs[0].Z, Hp = 60, MaxHp = 60, R = HlTune.DroneRadius, H = 2, Dropping = true, Cd = 0 };
            r.Enemies.Add(b);
            for (int t = 0; t < 600 && b.Dropping; t++) r.Step(new[] { In(r.Mechs[0]) });
            Assert.IsFalse(b.Dropping, "landed");
            Assert.Less(b.Cd, HlTune.OpeningGrace - 0.5f, "wave 2 gets no grace");
        }

        // ---- 2. scrap

        [Test]
        public void ANormalKill_PaysHalfItsScrap()
        {
            Assert.AreEqual(0.5f, RulesProfile.Default.NormalKillScrap);
            var r = Quiet(); var d = Drone(1, 30, 9, 140, hp: 1); r.Enemies.Add(d);
            r.hitEnemy(d, HlTune.GunDmg, 0, HitKind.Light, Grade.None);
            int n = 0; foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) n = (int)e.V;
            Assert.That(n, Is.InRange((int)Math.Round(HlTune.DroneScrapMin * 0.5f), (int)Math.Round(HlTune.DroneScrapMax * 0.5f)));
            Assert.AreEqual(n, r.Scraps.Count);
        }

        [Test]
        public void APerfectHeavyKill_PaysWhatItPaidBefore_AndAnythingElsePaysHalf()
        {
            int Pay(HitKind k, Grade g)
            {
                var r = Quiet(); var w = new Enemy { Id = 1, Kind = EnemyKind.Walker, X = 30, Y = 9, Z = 140, Hp = 1, MaxHp = 1, R = 2.6f, H = 7 }; r.Enemies.Add(w);
                r.hitEnemy(w, 500, 0, k, g);
                int n = 0; foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) n = (int)e.V; return n;
            }
            Assert.That(Pay(HitKind.Heavy, Grade.Perfect), Is.InRange(HlTune.WalkerScrapMin * 2, HlTune.WalkerScrapMax * 2), "x2 on the base, as before");
            Assert.That(Pay(HitKind.Heavy, Grade.Good), Is.InRange((int)Math.Round(HlTune.WalkerScrapMin * 0.5f), (int)Math.Round(HlTune.WalkerScrapMax * 0.5f)), "a Good heavy is a normal kill");
            Assert.That(Pay(HitKind.Light, Grade.None), Is.LessThanOrEqualTo((int)Math.Round(HlTune.WalkerScrapMax * 0.5f)));
        }

        // ---- 3. the air dash

        // Jets straight up and lets a few ticks pass: returns with the mech airborne and the events cleared.
        static Raid InAir()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Run(r, 5);
            Run(r, 1, PilotInput.Jet); Run(r, 12);
            Assert.IsFalse(m.Grounded, "up in the air"); r.Events.Clear();
            return r;
        }

        [Test]
        public void Shift_InTheAir_DashesAlongTheMoveInput_WithNoVerticalGain()
        {
            var r = InAir(); var m = r.Mechs[0]; float vy0 = m.Vy, x0 = m.X;
            Run(r, 1, PilotInput.Dash, 1f, 0);
            Assert.AreEqual(1, Count(r, HlEv.Dash, e => e.B == 1), "one air dash event");
            Assert.AreEqual(HlTune.DashSpeed, m.Speed, 0.5f); Assert.Greater(m.Vx, HlTune.DashSpeed * 0.9f, "east, the way the stick points");
            Assert.LessOrEqual(m.Vy, vy0 + 1e-3f, "no vertical gain");
            Run(r, (int)(HlTune.DashTime * FixedClock.Hz) + 2, 0, 1f, 0);
            Assert.Greater(m.X - x0, HlTune.DashSpeed * HlTune.DashTime * 0.8f, "it covered the dash distance");
        }

        [Test]
        public void WithoutTheAirDashFeature_ShiftInTheAirDoesNothing()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(p => p.Features = Features.None));
            var m = r.Mechs[0];
            Run(r, 5); Run(r, 1, PilotInput.Jet); Run(r, 12);
            Assert.IsFalse(m.Grounded, "up in the air"); r.Events.Clear();
            Run(r, 1, PilotInput.Dash, 1f, 0);
            Assert.AreEqual(0, Count(r, HlEv.Dash), "the profile has no air dash");
        }

        [Test]
        public void TheAirDash_WithNoMoveInput_GoesTheWayTheLegsFace()
        {
            var r = InAir(); var m = r.Mechs[0];
            float fx = (float)Math.Sin(m.Leg), fz = (float)Math.Cos(m.Leg);
            Run(r, 1, PilotInput.Dash);
            Assert.AreEqual(fx * HlTune.DashSpeed, m.Vx, 0.5f); Assert.AreEqual(fz * HlTune.DashSpeed, m.Vz, 0.5f);
        }

        [Test]
        public void OnlyOneAirDash_PerAirtime_EvenWithTheCooldownBack()
        {
            var r = InAir(); var m = r.Mechs[0];
            Run(r, 1, PilotInput.Dash, 1f, 0); Run(r, 1, 0, 1f, 0);
            m.DashCd = 0; r.Events.Clear();
            Run(r, 1, PilotInput.Dash, 1f, 0);
            Assert.IsFalse(m.Grounded, "still airborne");
            Assert.AreEqual(0, Count(r, HlEv.Dash), "the second air dash in one airtime is refused");
        }

        [Test]
        public void TheAirDash_ComesBackOnLanding()
        {
            var r = InAir(); var m = r.Mechs[0];
            Run(r, 1, PilotInput.Dash, 1f, 0);
            Assert.IsFalse(m.AirDashReady);
            for (int t = 0; t < 600 && !m.Grounded; t++) Run(r, 1);
            Assert.IsTrue(m.Grounded); Assert.IsTrue(m.AirDashReady, "landing resets it");
        }

        [Test]
        public void TheAirDash_SharesTheDashCooldown_AndAddsHeat()
        {
            var r = InAir(); var m = r.Mechs[0]; float heat0 = m.Heat;
            Run(r, 1, PilotInput.Dash, 1f, 0);
            Assert.AreEqual(m.Stats.DashCooldown, m.DashCd, FixedClock.Dt * 2, "the same cooldown as a ground dash");
            Assert.AreEqual(heat0 + HlTune.DashHeat * m.Stats.DashHeatMul * m.Stats.HeatMul, m.Heat, 1f, "the dash's heat");
        }

        [Test]
        public void ADashOnCooldown_DoesNothingInTheAirEither()
        {
            var r = InAir(); var m = r.Mechs[0];
            m.DashCd = 1f;
            Run(r, 1, PilotInput.Dash, 1f, 0);
            Assert.AreEqual(0, Count(r, HlEv.Dash)); Assert.IsTrue(m.AirDashReady, "a refused press does not spend it");
        }

        [Test]
        public void TheAirDash_EndsBackAtTopSpeed_NotAGlideAt22()
        {
            var r = InAir(); var m = r.Mechs[0];
            Run(r, 1, PilotInput.Dash, 1f, 0);
            Run(r, (int)(HlTune.DashTime * FixedClock.Hz) + 3, 0, 1f, 0);
            if (!m.Grounded) Assert.LessOrEqual(m.Speed, HlTune.MechSpeed * m.Stats.TopSpeedMul + 0.5f);
        }

        [Test]
        public void TheGroundDash_IsUnchanged()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Run(r, 3); Run(r, 1, PilotInput.Dash, 1f, 0);
            Assert.AreEqual(1, Count(r, HlEv.Dash, e => e.B == 0)); Assert.AreEqual(HlTune.DashSpeed, m.Speed, 0.5f);
        }

        [Test]
        public void TheJet_StillGoesUp()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Run(r, 3); Run(r, 1, PilotInput.Jet);
            Assert.AreEqual(HlTune.JetVy, m.Vy, 1f, "Space is the vertical jet");
        }

        // ---- 4. mechs a little smaller

        [Test]
        public void TheMech_IsSixtyFivePercent_OneKnob()
        {
            Assert.AreEqual(0.65f, HlTune.MechScale);
            Assert.AreEqual(6.5f, HlTune.MechHeight, 1e-4f); Assert.AreEqual(2.4f * 0.65f, HlTune.MechRadius, 1e-4f);
            Assert.AreEqual(7f * 0.65f, HlTune.EyeHeight, 1e-4f); Assert.AreEqual(1.4f * HlTune.LenK * 0.65f, HlTune.PileReach, 1e-4f);
            Assert.AreEqual(HlTune.MechHeight / ActorViews.BreakerHeight, ActorViews.MechScale, 1e-4f, "the view's model follows MechHeight");
        }

        [Test]
        public void Enemies_KeepTheirSize()
        {
            Assert.AreEqual(1.6f, HlTune.DroneRadius); Assert.AreEqual(2.6f, HlTune.WalkerRadius); Assert.AreEqual(7f, HlTune.WalkerHeight);
        }

        [Test]
        public void ThePileReach_ScalesWithTheMech()
        {
            bool Hits(float gap)
            {
                var r = Quiet(); var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
                float d = HlTune.PileReach + 2.6f + HlTune.MechRadius + gap;
                var w = new Enemy { Id = 1, Kind = EnemyKind.Walker, X = m.X + fx * d, Y = m.Y, Z = m.Z + fz * d, Hp = 1000, MaxHp = 1000, R = 2.6f, H = 7, Cd = 99 };
                r.Enemies.Add(w); r.firePile(m, Grade.Good);
                return w.Hp < 1000;
            }
            Assert.IsTrue(Hits(-0.3f), "just inside the shorter reach"); Assert.IsFalse(Hits(0.3f), "just outside it");
        }
    }
}
