using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // Workstream G: co-op revive (GDD Co-op "Partner down and revive"; sim.js revive()). GDD-D209 (S2): the Uplink raid has no counted waves, so the
    // revive that came at the clears of waves 1 to 3 comes at each splice (off by default, GDD-D152; the rule path is kept). One rule per test. God
    // and freeze are on so nothing the responses do moves the numbers; the partner is put down by hand.
    public class HardlightReviveTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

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
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, level, null, ReviveOn);   // GDD-D152: the rule path, on
            r.Dev.God = true; r.Dev.Freeze = true;
            return r;
        }

        static void Down(Mech m) { m.Dead = true; m.Armor = 0; m.Ring = -1; }

        // The terminal is lit (the drop has happened), nothing is on the street, and `spliced` relays are spliced already.
        static void Ready(Raid r, int spliced)
        {
            Step(r); Step(r);
            r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            for (int i = 0; i < spliced; i++) r.DevSpliceRelay(i, 0);
            r.Events.Clear();
        }

        // The next relay is spliced by pilot 0 now; its events.
        static List<HlEvent> Splice(Raid r)
        {
            r.DevSpliceRelay(r.RelaysSpliced, 0);
            var got = new List<HlEvent>(r.Events); r.Events.Clear();
            return got;
        }

        // Wave 5 is running with nothing left: the next tick clears it.
        static void EmptyWave5(Raid r) { r.DevJumpWave(r.Rules.Waves.Length); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear(); }

        static HlEvent? Find(List<HlEvent> evs, HlEv t) { foreach (var e in evs) if (e.Type == t) return e; return null; }

        // GDD-D152: with the default rules there is no revive; a down partner stays down even when the survivor holds the price.
        [TestCase(1)] [TestCase(3)]
        public void DefaultRules_ASpliceNeverRevives_EvenWhenTheSurvivorHoldsThePrice(int splice)
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            Assert.IsFalse(r.Rules.ReviveAtClear, "off by default");
            Ready(r, splice - 1);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            var evs = Splice(r);
            Assert.AreEqual(splice, r.RelaysSpliced, "the splice happened");
            Assert.IsTrue(r.Mechs[1].Dead, "still down after splice " + splice);
            Assert.AreEqual(100, r.Mechs[0].Scrap, "nobody paid");
            Assert.IsNull(Find(evs, HlEv.Revived)); Assert.IsNull(Find(evs, HlEv.ReviveShort), "no revive line either");
            Assert.AreEqual(0, r.Stats.Total(0).Revives);
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void ASplice_RevivesTheDownPartnerWhenTheSurvivorHoldsThePrice(int splice)
        {
            var r = Pair(); Ready(r, splice - 1);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            var evs = Splice(r);
            Assert.AreEqual(splice, r.RelaysSpliced, "the splice happened");
            Assert.IsFalse(r.Mechs[1].Dead, "back up at splice " + splice);
            var ev = Find(evs, HlEv.Revived); Assert.IsNotNull(ev);
            Assert.AreEqual(1, ev.Value.A); Assert.AreEqual(0, ev.Value.B); Assert.AreEqual(40f, ev.Value.V);
        }

        [Test]
        public void Revive_TakesExactlyThePriceFromThePayersWallet()
        {
            var r = Pair(2); Ready(r, 0);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100; r.Mechs[1].Scrap = 7;
            Splice(r);
            Assert.AreEqual(100 - Revive.Price(r.Rules, 2), r.Mechs[0].Scrap, "44 at level 2");
            Assert.AreEqual(7, r.Mechs[1].Scrap, "the revived pilot's own scrap is untouched");
            Assert.AreEqual(44, r.Stats.Total(0).ReviveSpent); Assert.AreEqual(1, r.Stats.Total(0).Revives);
        }

        [Test]
        public void Revive_ArmourIs30PercentOfMaxRounded()
        {
            var r = Pair(); Ready(r, 1);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 50;
            Splice(r);
            Assert.AreEqual((float)System.Math.Round(r.Mechs[1].MaxArmor * 0.3f), r.Mechs[1].Armor);
        }

        [Test]
        public void Revive_StandsWithin3mOfThePayerOnAStandableSpot()
        {
            var r = Pair(); Ready(r, 0);
            var d = r.Mechs[1]; Down(d); r.DevTeleport(d, d.X + 60, d.Z); d.Dead = true;   // it fell far away
            r.Mechs[0].Scrap = 50;
            Splice(r);
            var s = r.Mechs[0];
            float dx = d.X - s.X, dz = d.Z - s.Z;
            Assert.LessOrEqual(System.Math.Sqrt(dx * dx + dz * dz), HlTune.ReviveNear + 0.75f, "beside the payer (the mechs may push apart a little)");
            Assert.AreEqual(r.FloorAt(d.X, d.Z, HlTune.MechRadius, d.Y), d.Y, 0.01f, "on a floor");
            Assert.IsFalse(r.Blocked(d.X, d.Z, d.Y, HlTune.MechRadius, HlTune.MechHeight), "with room for the body");
        }

        [Test]
        public void Revive_WhenThePayerIsInTheAir_StandsOnTheFloorBelow()
        {
            var r = Pair(); Ready(r, 0);
            var d = r.Mechs[1]; Down(d); r.Mechs[0].Scrap = 50;
            var s = r.Mechs[0]; float floor = s.Y; s.Y = floor + 6f; s.Grounded = false;   // mid-jet at the splice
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
            var r = Pair(); Ready(r, 0);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 39;
            var evs = Splice(r);
            Assert.IsTrue(r.Mechs[1].Dead);
            Assert.AreEqual(39, r.Mechs[0].Scrap);
            var ev = Find(evs, HlEv.ReviveShort); Assert.IsNotNull(ev);
            Assert.AreEqual(1, ev.Value.A); Assert.AreEqual(0, ev.Value.B); Assert.AreEqual(40f, ev.Value.V); Assert.AreEqual(39f, ev.Value.X, "the wallet it is measured against");
            Assert.IsNull(Find(evs, HlEv.Revived));
        }

        [Test]
        public void ShortWallet_TheNextSpliceRevivesOnceThePriceIsHeld()
        {
            var r = Pair(); Ready(r, 0);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 39;
            Splice(r); Assert.IsTrue(r.Mechs[1].Dead);
            r.Mechs[0].Scrap = 40;
            Splice(r);
            Assert.IsFalse(r.Mechs[1].Dead, "back at the next splice");
            Assert.AreEqual(0, r.Mechs[0].Scrap);
        }

        [Test]
        public void Wave5Clear_And_TheChargesEnd_NeverRevive()
        {
            var r = Pair(); EmptyWave5(r);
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
            var r = Pair(); EmptyWave5(r);
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            Step(r);
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ); r.Charge = 0.9999f;
            for (int i = 0; i < 3 && !r.Choosing; i++) Step(r);
            Step(r, PilotInput.Extract);
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.IsTrue(r.Mechs[1].Dead);
        }

        [Test]
        public void DownMech_BanksNothingAtTheExtract_AndKeepsItsDamageForWear()
        {
            var r = Pair(); EmptyWave5(r);
            Step(r);
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ); r.Charge = 0.9999f;
            for (int i = 0; i < 3 && !r.Choosing; i++) Step(r);
            Assert.IsTrue(r.Choosing, "the prompt");
            Down(r.Mechs[1]); r.Mechs[1].Scrap = 30; r.Mechs[1].Taken = 55; r.Mechs[0].Scrap = 12;
            Step(r, PilotInput.Extract);
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(12, r.Banked, "GDD-D136: the down mech's 30 is not banked, only the living pilot's 12");
            Assert.AreEqual(55f, r.Mechs[1].Taken, "its damage still counts for wear");
        }

        [Test]
        public void Solo_NeverRevives()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, rules: ReviveOn); r.Dev.God = true;
            Down(r.Mechs[0]); r.Mechs[0].Scrap = 100;
            r.reviveCheck();
            Assert.IsTrue(r.Mechs[0].Dead); Assert.AreEqual(100, r.Mechs[0].Scrap); Assert.AreEqual(0, r.Events.Count);
        }

        [Test]
        public void Revive_ClearsHeatRingAndCombo_KeepsBandwidth()
        {
            var r = Pair(); Ready(r, 0);
            var d = r.Mechs[1];
            d.Heat = 80; d.Over = 2; d.Ring = 0.5f; d.Atb = 0.7f; d.Retract = 0.4f; d.Combo = 3; d.ComboT = 5; d.PingCd = 4; d.Overclock = 9; d.Bw.Value = 42;
            Down(d); d.Ring = 0.5f; r.Mechs[0].Scrap = 50;
            Splice(r);
            Assert.IsFalse(d.Dead);
            Assert.AreEqual(0f, d.Heat); Assert.AreEqual(0f, d.Over); Assert.AreEqual(-1f, d.Ring); Assert.AreEqual(0f, d.Atb); Assert.AreEqual(0f, d.Retract);
            Assert.AreEqual(1, d.Combo, "combo x1"); Assert.AreEqual(0f, d.PingCd); Assert.AreEqual(0f, d.Overclock, "no Overclock carried through the death");
            Assert.AreEqual(42f, d.Bw.Value, 1e-4f, "Bandwidth kept (open question 3)");
        }

        [Test]
        public void Revive_LetsGoOfAnyTickStillRidingIt()
        {
            var r = Pair(); Ready(r, 0);
            var d = r.Mechs[1];
            var t = r.SpawnAt(EnemyKind.Tick, false, d.X + 2, d.Z); t.Dropping = false; t.Latch = d.Idx;
            Down(d); r.Mechs[0].Scrap = 50;
            r.reviveCheck();
            Assert.IsFalse(d.Dead); Assert.AreEqual(-1, t.Latch);
        }

        [Test]
        public void TheRichestLivingPilotPays()
        {
            var r = new Raid(HlTune.Seed, 3, true, HlTune.Seed, rules: ReviveOn); r.Dev.God = true; r.Dev.Freeze = true; Ready(r, 0);
            Down(r.Mechs[0]); r.Mechs[1].Scrap = 45; r.Mechs[2].Scrap = 60;
            r.DevSpliceRelay(0, 1);
            Assert.IsFalse(r.Mechs[0].Dead);
            Assert.AreEqual(45, r.Mechs[1].Scrap); Assert.AreEqual(20, r.Mechs[2].Scrap);
        }

        [Test]
        public void SameRevive_SameHash_OnTwoMachines()
        {
            ulong Run()
            {
                var r = Pair(); Ready(r, 1);
                Down(r.Mechs[1]); r.Mechs[0].Scrap = 50;
                Splice(r);
                for (int i = 0; i < 120; i++) Step(r);
                Assert.IsFalse(r.Mechs[1].Dead);
                return r.StateHash();
            }
            Assert.AreEqual(Run(), Run());
        }
    }
}
