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
        static ulong Script(Raid r, Action<Raid> at40 = null)
        {
            var m = r.Mechs[0];
            r.Enemies.Add(Drone(900, m.X + 20, m.Y + HlTune.DroneHover, m.Z));
            for (int t = 0; t < 40; t++) r.Step(new[] { Idle(m).WithVision(true) });
            at40?.Invoke(r);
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

        // ---- fix pass (reviewer minors, exploit-hunter EX-2): one read per field, the mid-run push, and the wire refuses bad numbers

        // The play state without the tune's own hash term: every power field back at its default before hashing.
        static ulong PlayHash(Raid r) { foreach (var f in Fields) r.Move.TrySet(f, Get(HlMoveTune.Default, f)); return r.StateHash(); }
        static ulong PlayScript(Raid r, Action<Raid> at40 = null) { Script(r, at40); return PlayHash(r); }

        [Test]
        public void ALivePushMidRun_IsReadFromThatTickOn_NotCachedAtTheBuildOrTheFirstTick()
        {
            // pushed after the first 40 ticks of Script (mid-drain, before the casts). A: a default raid pushed at 40. B: never pushed. C: built tuned,
            // pushed to the default right after the build and back to the tuned value at 40. A equals C (nothing cached at the build) and differs from
            // B (the push is read after it lands). The values are picked to change the Script; TraceHold is a view number (no play change), BwStart a
            // Restart knob, MapDrain is only read in ticks 40 to 70 and the fill is reset after (its own test below). NotInScript: the Script's end state
            // does not show them; ThreeReads_PushedAfterTheCast_AreReadLive covers them.
            var push = new System.Collections.Generic.Dictionary<string, float> {
                ["BlackoutCost"] = 70f, ["BlackoutRadius"] = 4f, ["BlackoutTime"] = 1f, ["PingCost"] = 60f, ["PingTime"] = 0.5f, ["PingDmg"] = 3f, ["TraceRadius"] = 10f,
                ["DecoyCost"] = 70f, ["DecoyTime"] = 0.5f, ["DecoyRange"] = 5f, ["SupplyCost"] = 70f, ["BwRegen"] = 20f, ["BwRegenDelay"] = 0f, ["VisionDrain"] = 40f };
            var notRead = new System.Collections.Generic.List<string>(); var cached = new System.Collections.Generic.List<string>();
            foreach (var kv in push)
            {
                string f = kv.Key; float v = kv.Value, d = Get(HlMoveTune.Default, f);
                ulong a = PlayScript(new Raid(HlTune.Seed, 1, waves: false, move: new HlMoveTune()), r => r.Move.TrySet(f, v));
                ulong b = PlayScript(new Raid(HlTune.Seed, 1, waves: false, move: new HlMoveTune()));
                var c = Tuned(With(f, v)); c.Move.TrySet(f, d);
                ulong cc = PlayScript(c, r => r.Move.TrySet(f, v));
                if (!NotInScript.Contains(f) && a == b) notRead.Add(f);
                if (a != cc) cached.Add(f);
            }
            Assert.That(cached, Is.Empty, "cached at the build");
            Assert.That(notRead, Is.Empty, "a push at tick 40 changed nothing");
        }

        static readonly string[] NotInScript = { "SupplyCost", "BlackoutRadius", "PingDmg", "DecoyRange" };

        [Test]
        public void ThreeReads_PushedAfterTheCast_AreReadLive()
        {
            // a circle, a mark and a lure already on the field follow a push (the Sandbox's Live sliders)
            var r = Flat(new HlMoveTune()); var me = r.Mechs[0]; float cx = me.X + 20, cz = me.Z;
            CastSlot(r, 1, cx, me.Y, cz, true); CastSlot(r, 2, cx, me.Y, cz, true);
            Assert.IsFalse(r.InBlackout(cx + 35f, cz)); Assert.IsTrue(r.DecoyFor(cx + 50f, cz, out _));
            r.Move.BlackoutRadius = 40f; r.Move.DecoyRange = 40f;
            Assert.IsTrue(r.InBlackout(cx + 35f, cz), "the circle grew to the pushed 40 m");
            Assert.IsFalse(r.DecoyFor(cx + 50f, cz, out _), "the lure shrank to the pushed 40 m");
            var a = Drone(3, 0, 0, 0, hp: 1000); a.Ping = 1; var b = Drone(4, 0, 0, 0, hp: 1000); r.Enemies.Add(a); r.Enemies.Add(b);
            r.Move.PingDmg = 3f;
            r.hitEnemy(a, 40, 0, HitKind.Light, Grade.None); r.hitEnemy(b, 40, 0, HitKind.Light, Grade.None);
            Assert.AreEqual((1000f - b.Hp) * 3f, 1000f - a.Hp, 1.01f, "a mark already on takes the pushed x3");
        }

        [Test]
        public void MapDrain_IsWhatTheMapCostsASecond()
        {
            var r = Tuned(With("MapDrain", 10f)); var me = r.Mechs[0];
            for (int i = 0; i < FixedClock.Hz; i++) r.Step(new[] { Idle(me, PilotInput.Netsight) });
            Assert.AreEqual(HlTune.BwStart - 10f, me.Bw.Value, 0.3f, "10 a second (the default is 1)");
        }

        [Test]
        public void DecoyRange_IsHowFarTheLureReaches()
        {
            var r = Flat(With("DecoyRange", 40f)); var me = r.Mechs[0]; float cx = me.X + 20, cz = me.Z;
            CastSlot(r, 2, cx, me.Y, cz, true);
            Assert.AreEqual(1, r.Decoys.Count);
            Assert.IsTrue(r.DecoyFor(cx + 35f, cz, out _), "35 m is inside 40");
            Assert.IsFalse(r.DecoyFor(cx + 50f, cz, out _), "50 m is past a 40 m lure (the default 60 reaches it)");
        }

        [Test]
        public void DecoyTime_IsHowLongTheHologramStands()
        {
            var r = Flat(With("DecoyTime", 2f)); var me = r.Mechs[0];
            CastSlot(r, 2, me.X + 20, me.Y, me.Z, true);
            Assert.AreEqual(1, r.Decoys.Count); Assert.That(r.Decoys[0].T, Is.GreaterThan(1.9f).And.LessThanOrEqualTo(2f));
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.DecoyStart && e.V == 2f), "the event carries the tuned time");
            for (int i = 0; i < 2 * FixedClock.Hz + 2; i++) r.Step(new[] { Idle(me) });
            Assert.AreEqual(0, r.Decoys.Count, "gone after 2 s (the default stands 8)");
        }

        [Test]
        public void SupplyCost_IsWhatASupplySpends()
        {
            var r = Flat(With("SupplyCost", 30f)); var me = r.Mechs[0];
            r.DevCast(me, Power.Supply, me.X + 30, me.Y, me.Z);
            Assert.AreEqual(1, r.Pods.Count);
            Assert.AreEqual(70f, me.Bw.Value, 1e-4f, "30, not the default 50");
        }

        static Enemy Landed(Raid r, EnemyKind kind, float dx)
        {
            var m = r.Mechs[0]; float x = m.X + dx, z = m.Z;
            var e = r.SpawnAt(kind, false, x, z);
            e.Dropping = false; e.Vy = 0; e.Cd = 0; e.Head = 0; e.Y = r.FloorAt(x, z, e.R, m.Y + 1.5f); e.Hp = e.MaxHp = 5000f;
            return e;
        }

        [Test]
        public void TheBossClamp_IsItsShareOfTheTunedBlackoutTime()
        {
            var r = Flat(With("BlackoutTime", 20f)); r.Dev.God = true; var b = Landed(r, EnemyKind.Boss, 20f);
            CastSlot(r, 1, b.X, r.Mechs[0].Y, b.Z, true);
            Assert.AreEqual(HlTune.BossBlackoutFrac * 20f, b.Off, 0.05f, "30% of 20 s (the default is 3 s)");
        }

        [Test]
        public void AnEnemyThatLands_IsShutOffWithinTheTunedRadius()
        {
            var r = Flat(With("BlackoutRadius", 40f)); r.Dev.God = true; var m = r.Mechs[0];
            CastSlot(r, 1, m.X + 12f, m.Y, m.Z, true);
            var w = r.SpawnAt(EnemyKind.Walker, false, m.X + 12f + 32f, m.Z);   // 32 m from the centre: outside the default 24, inside 40
            Assert.IsTrue(w.Dropping);
            for (int i = 0; i < 400 && w.Dropping; i++) r.Step(new[] { Idle(m) });
            Assert.IsFalse(w.Dropping);
            Assert.Greater(w.Off, 0f, "shut off on landing");
            Assert.LessOrEqual(w.Off, HlTune.BlackoutLandCap + 1e-4f, "by the landing rule (at most BlackoutLandCap), not the circle's tick");
        }

        [Test]
        public void TheConvoyRingsTrace_MarksForTheTunedPingTime()
        {
            var r = ConvoyFixtures.Stage(1, 2); var c = r.Level.Mission.Stops[1].Controls[0]; ConvoyFixtures.Put(r, 0, c[0], c[2]);
            r.Move.PingTime = 3f;   // a Live push, as the Sandbox writes it
            var e = ConvoyFixtures.Dummy(r, c[0] + 3, c[2]);
            var ev = ConvoyFixtures.Run(r, 46);
            Assert.That(e.Ping, Is.GreaterThan(0f).And.LessThanOrEqualTo(3f), "the ring's Trace marks for the tuned 3 s (the default is 8)");
            Assert.IsTrue(ev.Any(x => x.Type == HlEv.Pinged && x.V == 3f));
        }

        // ---- EX-2: bad numbers

        static float[] WireWith(string f, float v) { var a = HlMoveTune.Default.ToArray(); a[HlMoveTune.WireNames.ToList().IndexOf(f)] = v; return a; }

        [Test]
        public void TheDefaultTune_PassesItsOwnChecks()
        {
            var back = HlMoveTune.FromArray(HlMoveTune.Default.ToArray());
            Assert.IsNotNull(back); Assert.IsTrue(back.SameAs(HlMoveTune.Default)); Assert.IsTrue(back.IsDefault);
            foreach (var f in HlMoveTune.WireNames) Assert.IsNull(HlMoveTune.CheckValue(f, Get(HlMoveTune.Default, f)), f);
        }

        [Test]
        public void FromArray_RefusesNaNNegativeAndHugeNumbers()
        {
            foreach (var f in new[] { "PingCost", "BwStart", "BwRegen", "BlackoutRadius", "PingDmg", "GunDmg", "DroneHp", "JetCooldown" })
                foreach (var v in new[] { float.NaN, -50f, float.PositiveInfinity })
                    Assert.IsNull(HlMoveTune.FromArray(WireWith(f, v)), f + " " + v);
            foreach (var f in new[] { "PingCost", "BwStart", "BwRegen", "BlackoutRadius", "PingDmg", "TraceRadius", "BlackoutTime" })
                Assert.IsNull(HlMoveTune.FromArray(WireWith(f, 1e6f)), f + " 1e6");
            Assert.IsNotNull(HlMoveTune.FromArray(WireWith("GunDmg", 1e6f)), "a field with no range of its own only has to be finite and not negative");
        }

        [Test]
        public void TheSetupWire_RefusesATuneWithNaNNegativeOrHugeNumbers()
        {
            foreach (var (f, v) in new[] { ("BwStart", float.NaN), ("PingCost", -50f), ("BwStart", 1e6f), ("BwRegen", 1e6f), ("GunDmg", -5f) })
            {
                var t = new HlMoveTune(); typeof(HlMoveTune).GetField(f).SetValue(t, v);   // a patched host: no CheckValue on its side
                var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, Move = t };
                var bytes = new W(MsgKind.Start).Setup(s).Done();
                Assert.Throws<System.IO.InvalidDataException>(() => new R(bytes).Setup(), f + " " + v);
            }
        }

        [Test]
        public void Spend_RefusesANegativeOrNaNCost_AndANaNMeter()
        {
            var b = new Bandwidth { Value = 50f };
            Assert.IsFalse(b.Spend(-49f)); Assert.AreEqual(50f, b.Value);
            Assert.IsFalse(b.Spend(float.NaN)); Assert.AreEqual(50f, b.Value);
            Assert.IsTrue(b.Spend(0f)); Assert.IsTrue(b.Spend(20f)); Assert.AreEqual(30f, b.Value, 1e-4f);
            b.Value = float.NaN; Assert.IsFalse(b.Spend(10f), "a NaN meter casts nothing");
        }

        [Test]
        public void ATraceThatCostsNothingOrLess_IsNeverCast()
        {
            var r = Flat(new HlMoveTune()); var me = r.Mechs[0];
            r.Move.PingCost = -50f;   // past every check (a field set directly): castPing still refuses it
            CastSlot(r, HlTune.PingSlot, 0, 0, 0, false);
            Assert.AreEqual(100f, me.Bw.Value, 1e-4f, "no Bandwidth gained");
            Assert.IsFalse(r.Events.Any(e => e.Type == HlEv.PowerCast), "no cast");
        }

        [Test]
        public void TheDropFill_IsClampedToTheMeter()
        {
            foreach (var (v, want) in new[] { (1e6f, HlTune.BandwidthMax), (-50f, 0f), (float.NaN, 0f), (75f, 75f) })
            {
                var t = new HlMoveTune { BwStart = v };
                Assert.AreEqual(want, new Raid(HlTune.Seed, 1, waves: false, move: t).Mechs[0].Bw.Value, v.ToString());
            }
        }

        [Test]
        public void SameAs_ComparesEveryFieldBitForBit()
        {
            Assert.IsTrue(new HlMoveTune().SameAs(HlMoveTune.Default));
            Assert.IsFalse(HlMoveTune.Default.With(m => m.PingDmg = 2f).SameAs(HlMoveTune.Default));
            Assert.IsFalse(HlMoveTune.Default.With(m => m.TraceHold = 13f).SameAs(HlMoveTune.Default));
            Assert.IsFalse(new HlMoveTune().SameAs(null));
        }

        [Test]
        public void TheRangeTable_CoversEveryPowerField_WithTheDefaultInsideAndPingDmgAtLeastOne()
        {
            CollectionAssert.AreEquivalent(Fields, HlMoveTune.PowerFields);
            foreach (var f in Fields)
            {
                Assert.IsTrue(HlMoveTune.PowerRange(f, out var r), f);
                Assert.That(Get(HlMoveTune.Default, f), Is.InRange(r.SliderMin, r.SliderMax), f + " default inside the slider");
                Assert.That(r.SliderMin, Is.GreaterThanOrEqualTo(r.Min), f); Assert.That(r.SliderMax, Is.LessThanOrEqualTo(r.Max), f);
            }
            Assert.IsNotNull(HlMoveTune.CheckValue("PingDmg", 0.99f), "below 1 a mark would make an enemy tougher");
            Assert.IsNull(HlMoveTune.CheckValue("PingDmg", 1f));
            StringAssert.Contains("1 to 100", HlMoveTune.CheckValue("SupplyCost", 101f));
            Assert.IsNotNull(HlMoveTune.CheckValue("GunDmg", -5f)); Assert.IsNotNull(HlMoveTune.CheckValue("JetCooldown", -1f));
            Assert.IsFalse(HlMoveTune.PowerRange("GunDmg", out _));
        }
    }
}
