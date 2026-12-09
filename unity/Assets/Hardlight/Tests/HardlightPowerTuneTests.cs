using System;
using System.Linq;
using Hardlight.Netplay;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // Sandbox seam 8a (kr0 2026-12-09, protocol 152): the Netsight power numbers are HlMoveTune fields, so a raid (the Sandbox's sliders, a dev
    // `tune`, a co-op Setup) can carry its own. Defaults are the HlTune constants, so no golden moves; hashed only when the tune is not the default.
    // Engine-free (sim tier). One rule per test.
    public class HardlightPowerTuneTests
    {
        static readonly string[] Fields = {
            "BlackoutCost", "BlackoutRadius", "BlackoutTime", "PingCost", "PingTime", "PingDmg", "TraceRadius", "TraceHold",
            "DecoyCost", "DecoyTime", "DecoyRange", "SupplyCost", "BwStart", "BwRegen", "BwRegenDelay", "VisionDrain", "MapDrain" };

        static float Get(HlMoveTune t, string f) => (float)typeof(HlMoveTune).GetField(f).GetValue(t);
        static HlMoveTune With(string f, float v) { var t = HlMoveTune.Default.With(_ => { }); Assert.IsTrue(t.TrySet(f, v), f); return t; }
        // A value other than the default that every rule still takes: 0.8 of it (a cost stays a whole number at least 1).
        static float Other(string f) => (float)Math.Round(Get(HlMoveTune.Default, f) * 0.8f, 2);

        static Raid Tuned(HlMoveTune t) { var r = new Raid(HlTune.Seed, 1, waves: false, move: t); return r; }
        static Raid Flat(HlMoveTune t) { var r = Tuned(t); r.BwFlat = true; r.Mechs[0].Bw.Value = 100f; return r; }

        static void CastSlot(Raid r, int slot, float x, float y, float z, bool vision)
        {
            var m = r.Mechs[0];
            r.Step(new[] { Idle(m).WithVision(vision).WithSlot(slot, x, y, z) });
            r.Step(new[] { Idle(m) });
        }

        // A short run that touches every power rule: vision and map drain, the refill after the pause, a Trace (R) over a drone, a Blackout on it, then a Decoy.
        static ulong Script(Raid r)
        {
            var m = r.Mechs[0];
            r.Enemies.Add(Drone(900, m.X + 20, m.Y + HlTune.DroneHover, m.Z));
            for (int t = 0; t < 40; t++) r.Step(new[] { Idle(m).WithVision(true) });
            for (int t = 0; t < 30; t++) r.Step(new[] { Idle(m, PilotInput.Netsight) });
            for (int t = 0; t < 90; t++) r.Step(new[] { Idle(m) });
            m.Bw.Value = 100f;
            CastSlot(r, HlTune.PingSlot, 0, 0, 0, false);
            CastSlot(r, 1, m.X + 20, m.Y, m.Z, true);   // the default hand: Blackout in slot 1, Decoy in 2
            CastSlot(r, 2, m.X + 10, m.Y, m.Z + 10, true);
            for (int t = 0; t < 120; t++) r.Step(new[] { Idle(m) });
            return r.StateHash();
        }

        [Test]
        public void Defaults_EqualTheHlTuneConstants()
        {
            var t = new HlMoveTune();
            Assert.AreEqual(HlTune.BlackoutCost, t.BlackoutCost); Assert.AreEqual(HlTune.BlackoutRadius, t.BlackoutRadius); Assert.AreEqual(HlTune.BlackoutTime, t.BlackoutTime);
            Assert.AreEqual(HlTune.PingCost, t.PingCost); Assert.AreEqual(HlTune.PingTime, t.PingTime); Assert.AreEqual(HlTune.PingDmg, t.PingDmg);
            Assert.AreEqual(HlTune.TraceRadius, t.TraceRadius); Assert.AreEqual(HlTune.PingRange, t.TraceRadius, "Trace's reach was PingRange, an alias of TraceRadius"); Assert.AreEqual(HlTune.TraceHold, t.TraceHold);
            Assert.AreEqual(HlTune.DecoyCost, t.DecoyCost); Assert.AreEqual(HlTune.DecoyTime, t.DecoyTime); Assert.AreEqual(HlTune.DecoyRange, t.DecoyRange); Assert.AreEqual(HlTune.SupplyCost, t.SupplyCost);
            Assert.AreEqual(HlTune.BwStart, t.BwStart); Assert.AreEqual(HlTune.BwRegen, t.BwRegen); Assert.AreEqual(HlTune.BwRegenDelay, t.BwRegenDelay);
            Assert.AreEqual(HlTune.VisionDrain, t.VisionDrain); Assert.AreEqual(HlTune.MapDrain, t.MapDrain);
        }

        [Test]
        public void TheDefaultCosts_AreTheOldCosts_AtEveryMk()
        {
            foreach (Power p in new[] { Power.Blackout, Power.Trace, Power.Decoy, Power.Supply, Power.Retired2 })
                for (int mk = 1; mk <= 3; mk++)
                    foreach (bool up in new[] { false, true })
                        Assert.AreEqual(Bandwidth.Cost(p, mk, up), Bandwidth.Cost(p, mk, up, new HlMoveTune()), p + " Mk " + mk + (up ? " uplink" : ""));
            Assert.AreEqual(40f, Bandwidth.Cost(Power.Blackout, 1, false, null), "a null tune is the default");
        }

        [Test]
        public void EveryPowerField_IsAWireField()
        {
            var names = HlMoveTune.WireNames;
            foreach (var f in Fields) Assert.That(names, Does.Contain(f), f);
        }

        [Test]
        public void ADefaultTune_PlaysAndHashesLikeNoTune()
        {
            Assert.IsTrue(new HlMoveTune().IsDefault);
            Assert.AreEqual(Script(new Raid(HlTune.Seed, 1, waves: false)), Script(Tuned(new HlMoveTune())));
        }

        [Test]
        public void EachPowerField_ChangesTheRaidHash()
        {
            var r = Quiet(); ulong def = r.StateHash();
            foreach (var f in Fields)
            {
                float d = Get(r.Move, f);
                Assert.IsTrue(r.Move.TrySet(f, Other(f)), f);
                Assert.IsFalse(r.Move.IsDefault, f);
                Assert.AreNotEqual(def, r.StateHash(), f + " is in the tune's hash term");
                r.Move.TrySet(f, d);
                Assert.AreEqual(def, r.StateHash(), f + " back at its default hashes as before");
            }
        }

        [Test]
        public void EachPowerField_RoundTripsThroughTheSetupWire()
        {
            foreach (var f in Fields)
            {
                var tune = With(f, Other(f));
                var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, Move = tune };
                var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
                Assert.IsNotNull(s2.Move, f);
                Assert.AreEqual(Other(f), Get(s2.Move, f), f);
                CollectionAssert.AreEqual(tune.ToArray(), s2.Move.ToArray(), f);
                Assert.AreEqual(1, s2.NewLog().Flags, f + ": the log carries it too");
            }
        }

        [Test]
        public void ASetupWithPowerNumbers_BuildsTheSameRaidOnBothMachines()
        {
            var tune = HlMoveTune.Default.With(_ => { });
            foreach (var f in Fields) tune.TrySet(f, Other(f));
            var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Plan = LevelPlan.For(5, 1), Loadouts = new[] { Loadout.Starter() }, Move = tune };
            var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            var guest = s2.Build();
            Assert.AreEqual(s.Build().StateHash(), guest.StateHash());
            Assert.AreEqual(Other("BwStart"), guest.Mechs[0].Bw.Value, 1e-4f, "the guest's mech starts at the tuned fill");
        }

        [Test]
        public void ATunedCost_IsWhatACastSpends()
        {
            var r = Flat(With("BlackoutCost", 30f)); var m = r.Mechs[0];
            CastSlot(r, 1, m.X + 20, m.Y, m.Z, true);
            Assert.AreEqual(1, r.Blackouts.Count);
            Assert.AreEqual(70f, m.Bw.Value, 1e-4f, "30, not the default 40");
            r = Flat(With("PingCost", 12f)); m = r.Mechs[0];
            CastSlot(r, HlTune.PingSlot, 0, 0, 0, false);
            Assert.AreEqual(88f, m.Bw.Value, 1e-4f, "Trace spends the tuned 12");
            r = Flat(With("DecoyCost", 10f)); m = r.Mechs[0];
            CastSlot(r, 2, m.X + 20, m.Y, m.Z, true);
            Assert.AreEqual(1, r.Decoys.Count); Assert.AreEqual(90f, m.Bw.Value, 1e-4f);
        }

        [Test]
        public void ATunedCost_KeepsTheMkAndUplinkDiscounts_AndRoundsToAWholeNumber()
        {
            var t = With("BlackoutCost", 30f);
            Assert.AreEqual(NetsightRules.Cost(30, 2, false), Bandwidth.Cost(Power.Blackout, 2, false, t));
            Assert.AreEqual(NetsightRules.Cost(30, 3, true), Bandwidth.Cost(Power.Blackout, 3, true, t));
            Assert.AreEqual(41f, Bandwidth.Cost(Power.Blackout, 1, false, With("BlackoutCost", 40.6f)));
            Assert.AreEqual(40f, Bandwidth.Cost(Power.Blackout, 1, false, With("BlackoutCost", 40.4f)));
        }

        [Test]
        public void ATunedBlackout_HasItsRadiusAndTime()
        {
            var t = HlMoveTune.Default.With(m => { m.BlackoutRadius = 40f; m.BlackoutTime = 2f; });
            var r = Flat(t); var me = r.Mechs[0]; float cx = me.X + 30, cz = me.Z;
            CastSlot(r, 1, cx, me.Y, cz, true);
            Assert.IsTrue(r.InBlackout(cx + 35f, cz), "35 m is inside a 40 m circle (the default is 24)");
            Assert.IsFalse(r.InBlackout(cx + 45f, cz));
            for (int i = 0; i < (int)(2f * FixedClock.Hz) + 2; i++) r.Step(new[] { Idle(me) });
            Assert.AreEqual(0, r.Blackouts.Count, "a 2 s circle is gone after 2 s (the default lasts 10)");
        }

        [Test]
        public void ATunedTrace_MarksForItsTimeWithinItsReach_AndScalesTheDamage()
        {
            var t = HlMoveTune.Default.With(m => { m.TraceRadius = 30f; m.PingTime = 3f; m.PingDmg = 2f; });
            var r = Flat(t); var me = r.Mechs[0];
            var near = Drone(1, me.X + 20, me.Y + HlTune.DroneHover, me.Z); var far = Drone(2, me.X + 50, me.Y + HlTune.DroneHover, me.Z);
            r.Enemies.Add(near); r.Enemies.Add(far);
            CastSlot(r, HlTune.PingSlot, 0, 0, 0, false);
            Assert.That(near.Ping, Is.GreaterThan(2.9f).And.LessThanOrEqualTo(3f)); Assert.AreEqual(0f, far.Ping, "50 m is past a 30 m Trace (the default reaches 80)");
            var a = Drone(3, 0, 0, 0, hp: 1000); a.Ping = 1; var b = Drone(4, 0, 0, 0, hp: 1000);
            r.Enemies.Add(a); r.Enemies.Add(b);
            r.hitEnemy(a, 40, 0, HitKind.Light, Grade.None); r.hitEnemy(b, 40, 0, HitKind.Light, Grade.None);
            Assert.AreEqual((1000f - b.Hp) * 2f, 1000f - a.Hp, 1.01f, "a marked enemy takes PingDmg x2");
        }

        [Test]
        public void ATunedBandwidthPace_StartsDrainsAndRefillsByTheTune()
        {
            var t = HlMoveTune.Default.With(m => { m.BwStart = 20f; m.VisionDrain = 5f; m.BwRegen = 10f; m.BwRegenDelay = 0.5f; });
            var r = Tuned(t); var me = r.Mechs[0]; int sec = FixedClock.Hz;
            Assert.AreEqual(20f, me.Bw.Value, 1e-4f, "the drop fill");
            for (int i = 0; i < sec; i++) r.Step(new[] { Idle(me).WithVision(true) });
            Assert.AreEqual(15f, me.Bw.Value, 0.2f, "vision drains 5 a second");
            float b0 = me.Bw.Value;
            for (int i = 0; i < sec * 2; i++) r.Step(new[] { Idle(me) });
            Assert.AreEqual(b0 + (2f - 0.5f) * 10f, me.Bw.Value, 0.3f, "refills 10 a second after a 0.5 s pause");
        }

        [Test]
        public void ALivePush_EqualsARebuild_ForEveryPowerFieldButTheStartFill()
        {
            // the Sandbox writes a Live slider into the running raid's Move between ticks (LabSession.PushLive); BwStart is read when the raid is built (LabKnobs.RestartKeys)
            var bad = Fields.Where(f => f != "BwStart").Where(f =>
            {
                var pushed = new Raid(HlTune.Seed, 1, waves: false, move: new HlMoveTune()); pushed.Move.TrySet(f, Other(f));
                return Script(pushed) != Script(Tuned(With(f, Other(f))));
            }).ToList();
            Assert.That(bad, Is.Empty);
            var live = new Raid(HlTune.Seed, 1, waves: false, move: new HlMoveTune()); live.Move.TrySet("BwStart", Other("BwStart"));
            Assert.AreEqual(HlTune.BwStart, live.Mechs[0].Bw.Value, "BwStart is read at the drop: a push leaves the meter (a Restart knob)");
            Assert.AreEqual(Other("BwStart"), Tuned(With("BwStart", Other("BwStart"))).Mechs[0].Bw.Value, 1e-4f, "a rebuild starts at it");
        }

        [Test]
        public void TheTuneCommand_RefusesPowerNumbersOutOfRange()
        {
            Assert.IsNull(HlMoveTune.CheckValue("BlackoutCost", 30f)); Assert.IsNotNull(HlMoveTune.CheckValue("BlackoutCost", 0f), "a free power is never cast");
            Assert.IsNotNull(HlMoveTune.CheckValue("SupplyCost", 101f)); Assert.IsNull(HlMoveTune.CheckValue("BwStart", 0f));
            Assert.IsNotNull(HlMoveTune.CheckValue("TraceRadius", 0f)); Assert.IsNotNull(HlMoveTune.CheckValue("BwRegen", -1f));
            Assert.IsNotNull(HlMoveTune.CheckValue("PingDmg", float.NaN));
        }
    }
}
