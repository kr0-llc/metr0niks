using System;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0's four calls of 2026-11-02, one rule per test: a new seed every game, half scrap for a normal kill, the air dash,
    // and a mech at 80% size.
    public class HardlightDecisionTests
    {
        static Raid Quiet() => new Raid(HlTune.Seed, 1, waves: false);
        static HlCampaign Fresh() => new HlCampaign(HlSave.NewCampaign(7));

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
            for (int i = 0; i < 500; i++) { int s = HlSeed.Roll(i * 977, i * 31 + 5); Assert.IsTrue(HlSeed.IsValid(s)); seen.Add(s); }
            Assert.That(seen.Count, Is.GreaterThan(490), "fresh seeds, not a short cycle");
            Assert.AreNotEqual(HlSeed.Roll(1, 2), HlSeed.Roll(1, 3));
        }

        [Test]
        public void ABlankSeedField_MeansRandom_AndTypedTextIsAStableSeed()
        {
            Assert.IsFalse(HlSeed.TryParse("", out _)); Assert.IsFalse(HlSeed.TryParse("   ", out _)); Assert.IsFalse(HlSeed.TryParse(null, out _));
            Assert.IsTrue(HlSeed.TryParse(" 4242 ", out int n)); Assert.AreEqual(4242, n);
            Assert.IsTrue(HlSeed.TryParse("alpha", out int a)); Assert.IsTrue(HlSeed.TryParse("alpha", out int a2));
            Assert.AreEqual(a, a2); Assert.IsTrue(HlSeed.IsValid(a));
            Assert.IsTrue(HlSeed.TryParse("99999999999999999999", out int big)); Assert.IsTrue(HlSeed.IsValid(big));
            Assert.IsTrue(HlSeed.TryParse("0", out int zero)); Assert.IsTrue(HlSeed.IsValid(zero), "0 is not a valid seed, so it is hashed");
            Assert.IsTrue(HlSeed.TryParse("-5", out int neg)); Assert.IsTrue(HlSeed.IsValid(neg));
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
            Assert.AreEqual(31337, c.Save.ClimbSeed); Assert.IsNull(c.Save.Validate(), "the saved seed fits Validate");
            ulong H(int seed) { var r = new Raid(seed, 1); var ap = new HlAutopilot(0); var inp = new PilotInput[1]; for (int t = 0; t < 600; t++) { inp[0] = ap.Next(r); r.Step(inp); r.Events.Clear(); } return r.StateHash(); }
            Assert.AreEqual(H(77), H(77), "the same seed replays");
            Assert.AreNotEqual(H(77), H(78));
        }

        [Test]
        public void ASeedThatDoesNotFitValidate_IsNotSaved()
        {
            var c = Fresh(); c.BeginRaid(77);
            c.BeginRaid(0); c.BeginRaid(-3); c.BeginRaid(HlSave.MaxSeed + 1);
            Assert.AreEqual(77, c.Save.ClimbSeed); Assert.IsNull(c.Save.Validate());
        }

        [Test]
        public void ADeath_NoLongerKeepsTheSeed_AndStillResetsTheClimb()
        {
            var c = Fresh(); c.Save.Bank = 300; c.Buy("shotgun"); c.Save.Level = 3; c.BeginRaid(555); int bank = c.Save.Bank;
            c.Lose();
            Assert.AreEqual(HlTune.DeathResetLevel, c.Save.Level); Assert.IsTrue(c.Owns("shotgun")); Assert.AreEqual(bank, c.Save.Bank);
            Assert.AreEqual(555, c.Save.ClimbSeed, "Lose leaves the file's last seed alone; the next drop-in rolls or reads a new one");
        }

        [Test]
        public void TheReportLine_NamesTheSeed()
        {
            StringAssert.Contains("424242", Hardlight.Runtime.Ui.ReportScreen.SeedLine(424242));
        }

        // ---- 2. scrap

        [Test]
        public void ANormalKill_PaysHalfItsScrap()
        {
            Assert.AreEqual(0.5f, HlTune.NormalKillScrap);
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
            Run(r, (int)(HlTune.DashTime * HlTune.Hz) + 2, 0, 1f, 0);
            Assert.Greater(m.X - x0, HlTune.DashSpeed * HlTune.DashTime * 0.8f, "it covered the dash distance");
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
            Assert.AreEqual(m.Stats.DashCooldown, m.DashCd, HlTune.Dt * 2, "the same cooldown as a ground dash");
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
            Run(r, (int)(HlTune.DashTime * HlTune.Hz) + 3, 0, 1f, 0);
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
        public void TheMech_IsEightyPercent_OneKnob()
        {
            Assert.AreEqual(0.8f, HlTune.MechScale);
            Assert.AreEqual(8f, HlTune.MechHeight, 1e-4f); Assert.AreEqual(2.4f * 0.8f, HlTune.MechRadius, 1e-4f);
            Assert.AreEqual(7f * 0.8f, HlTune.EyeHeight, 1e-4f); Assert.AreEqual(1.4f * HlTune.LenK * 0.8f, HlTune.PileReach, 1e-4f);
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
