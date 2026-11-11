using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Workstream G: co-op revive at a wave's end (GDD Co-op "Partner down and revive"; sim.js revive()). One rule per test. God and freeze are
    // on so nothing the waves do moves the numbers; the partner is put down by hand.
    public class HardlightReviveTests
    {
        static PilotInput Idle(Mech m, byte buttons = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, buttons);
        }

        static List<HlEvent> Step(Raid r, byte b0 = 0, byte b1 = 0)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) f[i] = Idle(r.Mechs[i], i == 0 ? b0 : b1);
            r.Step(f);
            var got = new List<HlEvent>(r.Events); r.Events.Clear();
            return got;
        }

        static Raid Pair(int level = 1)
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, level);
            r.Dev.God = true; r.Dev.Freeze = true;
            return r;
        }

        static void Down(Mech m) { m.Dead = true; m.Armor = 0; m.Ring = -1; }

        // Wave n is running with nothing left: the next tick clears it.
        static void EmptyWave(Raid r, int n) { r.DevJumpWave(n); r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear(); }

        static HlEvent? Find(List<HlEvent> evs, HlEv t) { foreach (var e in evs) if (e.Type == t) return e; return null; }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void Clear_OfWaves1To4_RevivesTheDownPartnerWhenTheSurvivorHoldsThePrice(int wave)
        {
            var r = Pair(); EmptyWave(r, wave);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            var evs = Step(r);
            Assert.IsNotNull(Find(evs, HlEv.WaveCleared), "the wave cleared this tick");
            Assert.IsFalse(r.Mechs[1].Dead, "back up at the clear of wave " + wave);
            var ev = Find(evs, HlEv.Revived); Assert.IsNotNull(ev);
            Assert.AreEqual(1, ev.Value.A); Assert.AreEqual(0, ev.Value.B); Assert.AreEqual(40f, ev.Value.V);
        }

        [Test]
        public void Revive_TakesExactlyThePriceFromThePayersWallet()
        {
            var r = Pair(2); EmptyWave(r, 1);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100; r.Mechs[1].Scrap = 7;
            Step(r);
            Assert.AreEqual(100 - Revive.Price(r.Rules, 2), r.Mechs[0].Scrap, "44 at level 2");
            Assert.AreEqual(7, r.Mechs[1].Scrap, "the revived pilot's own scrap is untouched");
            Assert.AreEqual(44, r.Stats.Total(0).ReviveSpent); Assert.AreEqual(1, r.Stats.Total(0).Revives);
        }

        [Test]
        public void Revive_ArmourIs30PercentOfMaxRounded()
        {
            var r = Pair(); EmptyWave(r, 2);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 50;
            Step(r);
            Assert.AreEqual((float)System.Math.Round(r.Mechs[1].MaxArmor * 0.3f), r.Mechs[1].Armor);
        }

        [Test]
        public void Revive_StandsWithin3mOfThePayerOnAStandableSpot()
        {
            var r = Pair(); EmptyWave(r, 1);
            var d = r.Mechs[1]; Down(d); r.DevTeleport(d, d.X + 60, d.Z); d.Dead = true;   // it fell far away
            r.Mechs[0].Scrap = 50;
            Step(r);
            var s = r.Mechs[0];
            float dx = d.X - s.X, dz = d.Z - s.Z;
            Assert.LessOrEqual(System.Math.Sqrt(dx * dx + dz * dz), HlTune.ReviveNear + 0.75f, "beside the payer (the mechs may push apart a little)");
            Assert.AreEqual(r.FloorAt(d.X, d.Z, HlTune.MechRadius, d.Y), d.Y, 0.01f, "on a floor");
            Assert.IsFalse(r.Blocked(d.X, d.Z, d.Y, HlTune.MechRadius, HlTune.MechHeight), "with room for the body");
        }

        [Test]
        public void Revive_WhenThePayerIsInTheAir_StandsOnTheFloorBelow()
        {
            var r = Pair(); EmptyWave(r, 1);
            var d = r.Mechs[1]; Down(d); r.Mechs[0].Scrap = 50;
            var s = r.Mechs[0]; float floor = s.Y; s.Y = floor + 6f; s.Grounded = false;   // mid-jet when the wave clears
            r.reviveCheck();
            Assert.IsFalse(d.Dead);
            Assert.AreEqual(r.FloorAt(d.X, d.Z, HlTune.MechRadius, d.Y), d.Y, 0.01f, "on a floor, not in the air");
            Assert.Less(System.Math.Abs(d.Y - floor), HlTune.ReviveFloor + 0.01f, "the floor under the payer, not 6 m up");
            Assert.IsFalse(r.Blocked(d.X, d.Z, d.Y, HlTune.MechRadius, HlTune.MechHeight));
            float dx = d.X - s.X, dz = d.Z - s.Z;
            Assert.LessOrEqual(System.Math.Sqrt(dx * dx + dz * dz), HlTune.ReviveNear + 0.01f);
        }

        [Test]
        public void ShortWallet_PartnerStaysDown_ReviveShort_WalletUntouched()
        {
            var r = Pair(); EmptyWave(r, 1);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 39;
            var evs = Step(r);
            Assert.IsTrue(r.Mechs[1].Dead);
            Assert.AreEqual(39, r.Mechs[0].Scrap);
            var ev = Find(evs, HlEv.ReviveShort); Assert.IsNotNull(ev);
            Assert.AreEqual(1, ev.Value.A); Assert.AreEqual(0, ev.Value.B); Assert.AreEqual(40f, ev.Value.V); Assert.AreEqual(39f, ev.Value.X, "the wallet it is measured against");
            Assert.IsNull(Find(evs, HlEv.Revived));
        }

        [Test]
        public void ShortWallet_TheNextClearRevivesOnceThePriceIsHeld()
        {
            var r = Pair(); EmptyWave(r, 1);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 39;
            Step(r); Assert.IsTrue(r.Mechs[1].Dead);
            r.Mechs[0].Scrap = 40; EmptyWave(r, 2);
            Step(r);
            Assert.IsFalse(r.Mechs[1].Dead, "back at the next clear");
            Assert.AreEqual(0, r.Mechs[0].Scrap);
        }

        [Test]
        public void Wave5Clear_And_TheChargesEnd_NeverRevive()
        {
            var r = Pair(); EmptyWave(r, 5);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            var evs = Step(r);
            Assert.AreEqual(ExtractPhase.Charge, r.Phase, "wave 5 cleared with no boss down: the charge starts");
            Assert.IsTrue(r.Mechs[1].Dead, "no revive on the wave-5 clear"); Assert.IsNull(Find(evs, HlEv.Revived));
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ); r.Charge = 0.9999f;
            for (int i = 0; i < 3 && !r.Choosing; i++) evs.AddRange(Step(r));
            Assert.IsTrue(r.Choosing, "100%: the prompt");
            Assert.IsTrue(r.Mechs[1].Dead, "no revive at the charge's end"); Assert.IsNull(Find(evs, HlEv.Revived));
            Assert.AreEqual(100, r.Mechs[0].Scrap);
        }

        [Test]
        public void MechDownInWave5_IsStillDownAtTheExtract()
        {
            var r = Pair(); EmptyWave(r, 5);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            Step(r);
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ); r.Charge = 0.9999f;
            for (int i = 0; i < 3 && !r.Choosing; i++) Step(r);
            Step(r, PilotInput.Extract);
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.IsTrue(r.Mechs[1].Dead);
        }

        [Test]
        public void CallingOvertime_RevivesBeforeWave6()
        {
            var r = Pair(); r.Enemies.Clear(); r.Queue.Clear(); r.Wave = r.Rules.Waves.Length; r.Breather = 0;
            Step(r); Assert.IsTrue(r.Choosing, "the prompt is open");
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            var evs = Step(r, PilotInput.Overtime);
            Assert.IsTrue(r.Overtime); Assert.AreEqual(r.Rules.Waves.Length + 1, r.Wave);
            Assert.IsFalse(r.Mechs[1].Dead, "the Overtime call runs the check");
            int revived = evs.FindIndex(e => e.Type == HlEv.Revived), start = evs.FindIndex(e => e.Type == HlEv.WaveStart);
            Assert.GreaterOrEqual(revived, 0); Assert.Less(revived, start, "before wave 6 begins");
        }

        [Test]
        public void OvertimeClear_NeverRevives()
        {
            var r = Pair(); EmptyWave(r, r.Rules.Waves.Length + 1);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            var evs = Step(r);
            Assert.IsNotNull(Find(evs, HlEv.WaveCleared));
            Assert.IsTrue(r.Mechs[1].Dead); Assert.IsNull(Find(evs, HlEv.Revived)); Assert.AreEqual(100, r.Mechs[0].Scrap);
        }

        [Test]
        public void DownMech_BanksItsScrapAtTheExtract_AndKeepsItsDamageForWear()
        {
            var r = Pair(); r.Enemies.Clear(); r.Queue.Clear(); r.Wave = r.Rules.Waves.Length; r.Breather = 0;
            Step(r);
            Down(r.Mechs[1]); r.Mechs[1].Scrap = 30; r.Mechs[1].Taken = 55; r.Mechs[0].Scrap = 12;
            Step(r, PilotInput.Extract);
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(42, r.Banked, "the down mech's 30 is in the bank");
            Assert.AreEqual(55f, r.Mechs[1].Taken, "its damage still counts for wear");
        }

        [Test]
        public void Solo_NeverRevives()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed); r.Dev.God = true;
            Down(r.Mechs[0]); r.Mechs[0].Scrap = 100;
            r.reviveCheck();
            Assert.IsTrue(r.Mechs[0].Dead); Assert.AreEqual(100, r.Mechs[0].Scrap); Assert.AreEqual(0, r.Events.Count);
        }

        [Test]
        public void Revive_ClearsHeatRingAndCombo_KeepsBandwidth()
        {
            var r = Pair(); EmptyWave(r, 1);
            var d = r.Mechs[1];
            d.Heat = 80; d.Over = 2; d.Ring = 0.5f; d.Atb = 0.7f; d.Retract = 0.4f; d.Combo = 3; d.ComboT = 5; d.PingCd = 4; d.Overclock = 9; d.Bw.Value = 42;
            Down(d); d.Ring = 0.5f; r.Mechs[0].Scrap = 50;
            Step(r);
            Assert.IsFalse(d.Dead);
            Assert.AreEqual(0f, d.Heat); Assert.AreEqual(0f, d.Over); Assert.AreEqual(-1f, d.Ring); Assert.AreEqual(0f, d.Atb); Assert.AreEqual(0f, d.Retract);
            Assert.AreEqual(1, d.Combo, "combo x1"); Assert.AreEqual(0f, d.PingCd); Assert.AreEqual(0f, d.Overclock, "no Overclock carried through the death");
            Assert.AreEqual(42f, d.Bw.Value, 1e-4f, "Bandwidth kept (open question 3)");
        }

        [Test]
        public void Revive_LetsGoOfAnyTickStillRidingIt()
        {
            var r = Pair(); EmptyWave(r, 1);
            var d = r.Mechs[1];
            var t = r.SpawnAt(EnemyKind.Tick, false, d.X + 2, d.Z); t.Dropping = false; t.Latch = d.Idx;
            Down(d); r.Mechs[0].Scrap = 50;
            r.reviveCheck();
            Assert.IsFalse(d.Dead); Assert.AreEqual(-1, t.Latch);
        }

        [Test]
        public void TheRichestLivingPilotPays()
        {
            var r = new Raid(HlTune.Seed, 3, true, HlTune.Seed); r.Dev.God = true; r.Dev.Freeze = true; EmptyWave(r, 1);
            Down(r.Mechs[0]); r.Mechs[1].Scrap = 45; r.Mechs[2].Scrap = 60;
            Step(r);
            Assert.IsFalse(r.Mechs[0].Dead);
            Assert.AreEqual(45, r.Mechs[1].Scrap); Assert.AreEqual(20, r.Mechs[2].Scrap);
        }

        [Test]
        public void SameRevive_SameHash_OnTwoMachines()
        {
            ulong Run()
            {
                var r = Pair(); EmptyWave(r, 2);
                Down(r.Mechs[1]); r.Mechs[0].Scrap = 50;
                for (int i = 0; i < 120; i++) Step(r);
                Assert.IsFalse(r.Mechs[1].Dead);
                return r.StateHash();
            }
            Assert.AreEqual(Run(), Run());
        }
    }
}
