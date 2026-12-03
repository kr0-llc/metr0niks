using System;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // M3, Netsight: one rule per test (BOARD.md "Hardlight M3, Netsight: plan").
    public class HardlightNetsightTests
    {
        // GDD-D267: Bandwidth now refills and drains over time, so the rule tests below count exact costs and gains on a flat, empty meter; Live() is the real thing
        static Raid Quiet(int players = 1) { var r = RaidFixtures.Quiet(players); r.BwFlat = true; foreach (var m in r.Mechs) m.Bw.Value = 0f; return r; }
        static Raid Live() => RaidFixtures.Quiet();
        static int Count(Raid r, HlEv type, System.Predicate<HlEvent> also = null) { int n = 0; foreach (var e in r.Events) if (e.Type == type && (also == null || also(e))) n++; return n; }

        static Enemy Drone(int id, float x, float y, float z, float hp = HlTune.DroneHp) =>
            new Enemy { Id = id, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 0 };

        static Chunk FirstPillar(Raid r) { foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar && c.State == ChunkState.Standing) return c; return null; }

        // Opens the overlay for pilot `who`, presses the slot that holds `p` in that pilot's hand (default hand: Blackout 1, Decoy 2; Ping is R), casts at the point, lets go. For a power outside the default hand, set the hand first (Hand()).
        static void Cast(Raid r, Power p, float x, float y, float z, int who = 0) => CastSlot(r, SlotOf(r, who, p), x, y, z, who, true);

        static int SlotOf(Raid r, int who, Power p) { var h = r.Mechs[who].Loadout.Hand; for (int i = 0; i < h.Length; i++) if (h[i] == (byte)p) return i + 1; return 1; }

        static void Hand(Raid r, Power a, Power b, Power c, int who = 0) { r.Mechs[who].Loadout.Hand = new[] { (byte)a, (byte)b, (byte)c }; }

        static void CastSlot(Raid r, int slot, float x, float y, float z, int who = 0, bool open = true)
        {
            var inputs = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < inputs.Length; i++) inputs[i] = Idle(r.Mechs[i]);
            inputs[who] = Idle(r.Mechs[who]).WithVision(open).WithSlot(slot, x, y, z);
            r.Step(inputs);
            for (int i = 0; i < inputs.Length; i++) inputs[i] = Idle(r.Mechs[i]);
            r.Step(inputs);   // the press tick is over
        }

        [Test]
        public void TheMeter_FillsOnAKillAPerfectAndAChunkBreak_AndCapsAt100()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var d = Drone(1, 30, 9, 140, hp: 1); r.Enemies.Add(d);
            r.hitEnemy(d, 4, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(HlTune.BwDrone, r.Mechs[0].Bw.Value, 1e-4f, "a credited drone kill");
            Assert.AreEqual(3f, HlTune.BwDrone); Assert.AreEqual(8f, HlTune.BwWalker); Assert.AreEqual(15f, HlTune.BwPerfect); Assert.AreEqual(3f, HlTune.BwChunk);
            var w = new Enemy { Id = 2, Kind = EnemyKind.Walker, X = 40, Y = 1, Z = 140, Hp = 1, MaxHp = 1, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight };
            r.Enemies.Add(w); float before = r.Mechs[0].Bw.Value;
            r.hitEnemy(w, 40, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(HlTune.BwWalker, r.Mechs[0].Bw.Value - before, 1e-4f, "a credited walker kill");
            r.Mechs[0].Bw.Value = HlTune.BwDrone;
            Raid.Forward(m.Aim, out float pfx, out float pfz);   // GDD-D77: the Perfect pays only when the heavy hits something
            var tgt = new Enemy { Id = 3, Kind = EnemyKind.Walker, X = m.X + pfx * 4f, Y = m.Y, Z = m.Z + pfz * 4f, Hp = 9999, MaxHp = 9999, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight };
            r.Enemies.Add(tgt);
            m.Atb = RulesProfile.Default.AtbFill;
            for (int t = 0; t < 60; t++) { tgt.X = m.X + pfx * 4f; tgt.Y = m.Y; tgt.Z = m.Z + pfz * 4f; r.Step(new[] { Idle(m, PilotInput.Heavy) }); }   // hold the target in front of the muzzle
            tgt.X = m.X + pfx * 4f; tgt.Y = m.Y; tgt.Z = m.Z + pfz * 4f;
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(Grade.Perfect, m.LastGrade);
            Assert.AreEqual(HlTune.BwDrone + HlTune.BwPerfect, r.Mechs[0].Bw.Value, 1e-4f, "a Perfect");
            var p = FirstPillar(r); int i = p.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i % W, i / (W * D), (i / W) % D, p.Hp + 1, 0);
            Assert.AreEqual(HlTune.BwDrone + HlTune.BwPerfect + HlTune.BwChunk, r.Mechs[0].Bw.Value, 1e-4f, "a credited chunk break");
            r.Mechs[0].Bw.Add(1000);
            Assert.AreEqual(HlTune.BandwidthMax, r.Mechs[0].Bw.Value);
        }

        [Test]
        public void APowerShortOfItsCost_IsDeniedAndSpendsNothing()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = HlTune.BlackoutCost - 1;
            Cast(r, Power.Blackout, m.X + 20, m.Y, m.Z);
            Assert.AreEqual(1, Count(r, HlEv.PowerDenied)); Assert.AreEqual(0, Count(r, HlEv.PowerCast));
            Assert.AreEqual(HlTune.BlackoutCost - 1, r.Mechs[0].Bw.Value, 1e-4f); Assert.AreEqual(0, r.Blackouts.Count);
        }

        [Test]
        public void ABlackoutCircle_CostsFortyAndLastsTenSeconds()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100;
            float cx = m.X + 40, cz = m.Z;
            Cast(r, Power.Blackout, cx, m.Y, cz);
            Assert.AreEqual(HlTune.BlackoutCost, 100 - r.Mechs[0].Bw.Value, 1e-4f);
            Assert.AreEqual(1, r.Blackouts.Count); Assert.IsTrue(r.InBlackout(cx + 10, cz)); Assert.IsFalse(r.InBlackout(cx + HlTune.BlackoutRadius + 2, cz));
            for (int t = 0; t < (int)(HlTune.BlackoutTime * FixedClock.Hz) - 4; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(1, r.Blackouts.Count, "still on just before 10 s");
            for (int t = 0; t < 6; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(0, r.Blackouts.Count);
        }

        [Test]
        public void ADroneInsideACircle_HoldsItsFire()
        {
            int Shots(bool brownout)
            {
                var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100;
                float dx = 30; var d = Drone(1, m.X + dx, m.Y + HlTune.DroneHover, m.Z); d.Head = -(float)Math.PI / 2; r.Enemies.Add(d);
                if (brownout) Cast(r, Power.Blackout, d.X, d.Y, d.Z);
                int n = 0;
                for (int t = 0; t < 180; t++) { r.Step(new[] { Idle(m) }); n += Count(r, HlEv.EnemyShot); r.Events.Clear(); }
                return n;
            }
            Assert.That(Shots(false), Is.GreaterThan(0), "a drone 30 m out fires");
            Assert.AreEqual(0, Shots(true), "shut off, it cannot fire");
        }

        [Test]
        public void NetsightViews_MoveButNeverFire_AndTakeFullDamage()
        {
            // GDD-D267: no brace. The map (M) and vision (X) let the mech move, but its weapons are off; damage is not halved
            var r = Live(); var a = r.Mechs[0];
            float x0 = a.X;
            var inA = PilotInput.Make(1, 0, a.X + 40, a.Y + 7, a.Z, (byte)(PilotInput.Netsight | PilotInput.Fire));
            for (int t = 0; t < 30; t++) r.Step(new[] { inA });
            Assert.IsTrue(a.InMap); Assert.Greater(a.X, x0 + 1f, "the map does not hold the mech");
            Assert.AreEqual(0, Count(r, HlEv.Shot), "no shot from the map");
            Assert.IsFalse(a.Firing);
            var inV = PilotInput.Make(1, 0, a.X + 40, a.Y + 7, a.Z, PilotInput.Fire).WithVision(true);
            r.Step(new[] { inV });
            Assert.IsTrue(a.InVision); Assert.IsFalse(a.Firing, "no fire in vision");
            float arm = a.Armor;
            r.Orbs.Add(new Orb { X = a.X, Y = a.Y + 5, Z = a.Z, Life = 1, Dmg = 20 });
            r.Step(new[] { inV });
            Assert.AreEqual(arm - 20, a.Armor, 1e-3f, "full damage");
        }

        [Test]
        public void Bandwidth_StartsAt50_DrainsInNetsight_RefillsOutsideIt()
        {
            var r = Live(); var m = r.Mechs[0];
            Assert.AreEqual(HlTune.BwStart, m.Bw.Value, 1e-3f);
            int sec = (int)FixedClock.Hz;
            var vis = Idle(m).WithVision(true);
            for (int t = 0; t < sec * 2; t++) r.Step(new[] { vis });
            Assert.AreEqual(HlTune.BwStart - 2 * HlTune.VisionDrain, m.Bw.Value, 0.2f, "vision drains");
            var map = Idle(m, PilotInput.Netsight);
            float b0 = m.Bw.Value;
            for (int t = 0; t < sec * 2; t++) r.Step(new[] { map });
            Assert.AreEqual(b0 - 2 * HlTune.MapDrain, m.Bw.Value, 0.2f, "the map drains");
            b0 = m.Bw.Value;
            for (int t = 0; t < sec * 3; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(b0 + (3 - HlTune.BwRegenDelay) * HlTune.BwRegen, m.Bw.Value, 0.2f, "refills after the pause");
        }

        [Test]
        public void AnEmptyMeter_NeverOpensAView_AndBothViewsDrainTogether()
        {
            var r = Live(); var m = r.Mechs[0]; m.Bw.Value = 0f;
            r.Step(new[] { Idle(m).WithVision(true) });
            Assert.IsFalse(m.InVision); Assert.IsTrue(m.NetOut); Assert.AreEqual(1, Count(r, HlEv.NetsightOut));
            r.Step(new[] { Idle(m) }); r.Events.Clear();
            m.Bw.Value = 50f; int sec = (int)FixedClock.Hz;
            var both = Idle(m, PilotInput.Netsight).WithVision(true);
            for (int t = 0; t < sec; t++) r.Step(new[] { both });
            Assert.AreEqual(50f - HlTune.VisionDrain - HlTune.MapDrain, m.Bw.Value, 0.2f, "map and vision add up");
        }

        [Test]
        public void ACast_PastVisionFar_LandsAtVisionFar()
        {
            var r = Live(); var m = r.Mechs[0]; m.Bw.Value = 100f;
            r.Step(new[] { Idle(m).WithVision(true).WithSlot(1, m.X + 400f, m.Y, m.Z) });
            Assert.AreEqual(1, r.Blackouts.Count);
            Assert.AreEqual(m.X + HlTune.VisionFar, r.Blackouts[0].X, 1f, "clamped to the vision range");
        }

        [Test]
        public void Bandwidth_RunsDry_ClosesNetsightUntilLetGo()
        {
            var r = Live(); var m = r.Mechs[0]; m.Bw.Value = 0.5f;
            var vis = Idle(m).WithVision(true);
            bool outEv = false;
            for (int t = 0; t < 30; t++) { r.Step(new[] { vis }); if (Count(r, HlEv.NetsightOut) > 0) outEv = true; r.Events.Clear(); }
            Assert.IsTrue(outEv); Assert.IsFalse(m.InVision); Assert.IsTrue(m.NetOut);
            r.Step(new[] { Idle(m) });
            Assert.IsFalse(m.NetOut, "letting go clears it");
        }

        [Test]
        public void TheSameInputLog_GivesTheSameHash_WhateverTheRunnerStepRate()
        {
            // the slowdown is the runner's cadence only: 1,200 ticks of one log hash the same however they were paced
            var log = new InputLog(HlTune.Seed, 1);
            var r = new Raid(HlTune.Seed, 1); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
            for (int t = 0; t < 1200; t++)
            {
                inp[0] = ap.Next(r);
                if (t % 300 < 120) inp[0] = inp[0].WithVision(true);                     // the map open in stretches
                if (t == 50) inp[0] = inp[0].WithSlot(1, r.Mechs[0].X + 20, r.Mechs[0].Y, r.Mechs[0].Z);
                log.Record(inp); r.Step(inp); r.Events.Clear();
            }
            ulong full = r.StateHash();
            var slow = new Raid(HlTune.Seed, 1);
            for (int t = 0; t < 1200; t++) { slow.Step(new[] { log.Inputs[t] }); if (t % 5 == 0) slow.Events.Clear(); }   // paced differently, same ticks
            Assert.AreEqual(full, slow.StateHash());
            Assert.AreEqual(full, log.Replay().StateHash());
        }

        [Test]
        public void ATwoPlayerLogWithPowers_ReplaysToTheSameHash()
        {
            var r = new Raid(HlTune.Seed, 2); r.Mechs[0].Bw.Value = 100;
            var log = new InputLog(HlTune.Seed, 2);
            var a = new HlAutopilot(0); var b = new HlAutopilot(1); var inp = new PilotInput[2];
            for (int t = 0; t < 900; t++)
            {
                inp[0] = a.Next(r); inp[1] = b.Next(r);
                if (t == 100) { inp[1] = inp[1].WithVision(true); inp[1] = inp[1].WithSlot(2, 70, 1, 130); }
                if (t == 700) { inp[0] = inp[0].WithVision(true); inp[0] = inp[0].WithSlot(1, r.Mechs[0].X + 25, r.Mechs[0].Y, r.Mechs[0].Z); }
                log.Record(inp); r.Step(inp); r.Events.Clear();
            }
            // the replay starts from the same preset meter (a Replay() alone would start it at 0 and deny both casts)
            var back = new Raid(HlTune.Seed, 2); back.Mechs[0].Bw.Value = 100; var frame = new PilotInput[2];
            for (int t = 0; t < log.Ticks; t++) { frame[0] = log.Inputs[t * 2]; frame[1] = log.Inputs[t * 2 + 1]; back.Step(frame); }
            Assert.That(back.Blackouts.Count + back.Decoys.Count, Is.GreaterThan(0), "a power fired");
            Assert.AreEqual(r.StateHash(), back.StateHash());
        }

        // ---- the hand and the Tab toggle (netsight redesign, 2026-11-02)

        [Test]
        public void ASlotKey_CastsOnlyWhileTheOverlayIsOpen()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100;
            CastSlot(r, 1, m.X + 20, m.Y, m.Z, open: false);
            Assert.AreEqual(0, Count(r, HlEv.PowerCast) + Count(r, HlEv.PowerDenied), "a slot key with the overlay closed does nothing");
            Assert.AreEqual(100f, r.Mechs[0].Bw.Value);
            CastSlot(r, 1, m.X + 20, m.Y, m.Z, open: true);
            Assert.AreEqual(1, Count(r, HlEv.PowerCast), "and casts with it open");
        }

        [Test]
        public void ASlotKey_CastsThePowerThatSlotHolds()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100;
            Hand(r, Power.Supply, Power.Decoy, Power.Blackout);
            CastSlot(r, 2, m.X + 20, m.Y, m.Z);
            Assert.AreEqual(1, r.Decoys.Count, "slot 2 held Decoy");
            Assert.AreEqual(100f - HlTune.DecoyCost, r.Mechs[0].Bw.Value, 1e-4f);
            CastSlot(r, 5, m.X + 20, m.Y, m.Z);
            Assert.AreEqual(1, r.Decoys.Count, "there is no slot 5");
        }

        [Test]
        public void EachPower_HasItsCost()
        {
            Assert.AreEqual(40f, Bandwidth.Cost(Power.Blackout, 1)); Assert.AreEqual(0f, Bandwidth.Cost(Power.Retired2, 1), "the Structural mark was removed: id 2 is never cast");
            Assert.AreEqual(20f, Bandwidth.Cost(Power.Trace, 1)); Assert.AreEqual(25f, Bandwidth.Cost(Power.Decoy, 1)); Assert.AreEqual(50f, Bandwidth.Cost(Power.Supply, 1));
        }

        // R (slot 4) casts Ping with no map open
        static void PressPing(Raid r, bool open = false) => CastSlot(r, HlTune.PingSlot, 0, 0, 0, 0, open);

        [Test]
        public void Ping_OnR_RevealsAndMarksEveryEnemyInTheDistrict_ForEightSeconds_WithTheMapShut()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100;
            var near = Drone(1, m.X + 20, m.Y + HlTune.DroneHover, m.Z); var far = Drone(2, m.X + 70, m.Y + HlTune.DroneHover, m.Z); var beyond = Drone(5, m.X + 150, m.Y + HlTune.DroneHover, m.Z);   // GDD-D267: Trace reaches 80 m
            r.Enemies.Add(near); r.Enemies.Add(far); r.Enemies.Add(beyond);
            PressPing(r);
            Assert.AreEqual(100f - HlTune.PingCost, r.Mechs[0].Bw.Value, 1e-4f);
            Assert.That(near.Ping, Is.GreaterThan(HlTune.PingTime - 0.1f)); Assert.That(far.Ping, Is.GreaterThan(HlTune.PingTime - 0.1f), "70 m away is inside Trace's 80 m"); Assert.AreEqual(0f, beyond.Ping, "150 m away is beyond it");
            Assert.AreEqual(1, Count(r, HlEv.PingStart, e => e.B == 2), "the two within 80 m");
            // a marked enemy takes PingDmg times the damage
            var a = Drone(3, 0, 0, 0, hp: 1000); a.Ping = 1; var b = Drone(4, 0, 0, 0, hp: 1000);
            r.Enemies.Add(a); r.Enemies.Add(b);
            r.hitEnemy(a, 40, 0, HitKind.Light, Grade.None); r.hitEnemy(b, 40, 0, HitKind.Light, Grade.None);
            Assert.AreEqual((1000f - b.Hp) * HlTune.PingDmg, 1000f - a.Hp, 1.01f);
            for (int t = 0; t < (int)(HlTune.PingTime * FixedClock.Hz) + 4; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(0f, near.Ping, "it wears off");
        }

        [Test]
        public void Ping_AlsoWorksInsideTheMap_AndIsRefusedOnItsCooldownAndWithoutBandwidth()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100;
            r.Enemies.Add(Drone(1, m.X + 20, m.Y + HlTune.DroneHover, m.Z));
            PressPing(r, true); Assert.AreEqual(1, Count(r, HlEv.PowerCast, e => e.B == (int)Power.Trace), "cast with the map open");
            r.Events.Clear(); PressPing(r);
            Assert.AreEqual(1, Count(r, HlEv.PowerDenied, e => e.V >= 2), "the cooldown holds a second press");
            Assert.AreEqual(100f - HlTune.PingCost, r.Mechs[0].Bw.Value, 1e-4f, "and costs nothing");
            for (int t = 0; t < (int)((HlTune.PingCooldown + 0.2f) * FixedClock.Hz); t++) r.Step(new[] { Idle(m) });
            r.Mechs[0].Bw.Value = 5; r.Events.Clear(); PressPing(r);
            Assert.AreEqual(1, Count(r, HlEv.PowerDenied, e => e.V < 2), "not enough Bandwidth");
        }

        [Test]
        public void PingIsNotInTheHand_AndTheRemovedPowersMigrateToTheNextOne()
        {
            Assert.IsFalse(Loadout.HandValid(new byte[] { 1, 2, 3 }), "Structural mark and Ping are not hand powers");
            CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, Loadout.MigrateHand(new byte[] { 1, 2, 3 }));
            CollectionAssert.AreEqual(new byte[] { 1, 4, 5 }, Loadout.MigrateHand(new byte[] { 3, 4, 5 }));
            CollectionAssert.AreEqual(new byte[] { 5, 4, 0 }, Loadout.MigrateHand(new byte[] { 5, 4, 2 }), "a valid-looking hand with one removed power keeps the rest");
            var save = CampaignSave.NewCampaign(5); save.Hand = new byte[] { 2, 3, 5 }; save.Migrate();
            Assert.IsNull(save.Validate(RulesProfile.Default)); CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, save.Hand, "Supply and slot 3 are locked, so the hand falls back");
        }

        [Test]
        public void Decoy_PullsADroneToTheHologram_AndItHoldsItsFire()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100; Hand(r, Power.Decoy, Power.Blackout, Power.Supply);
            var d = Drone(1, m.X + 30, m.Y + HlTune.DroneHover, m.Z); d.Head = -(float)Math.PI / 2; r.Enemies.Add(d);
            float dx = m.X + 30, dz = m.Z + 40;     // the hologram is 40 m to the side of the drone, away from the mech
            Cast(r, Power.Decoy, dx, m.Y, dz);
            Assert.AreEqual(1, r.Decoys.Count);
            float d0 = Math.Abs(d.Z - dz); int shots = 0;
            for (int t = 0; t < 180; t++) { r.Step(new[] { Idle(m) }); shots += Count(r, HlEv.EnemyShot); r.Events.Clear(); }
            Assert.Less(Math.Abs(d.Z - dz), d0 - 3f, "the drone flew toward the decoy");
            Assert.AreEqual(0, shots, "and shot nobody");
            for (int t = 0; t < (int)(HlTune.DecoyTime * FixedClock.Hz); t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(0, r.Decoys.Count, "the hologram ends");
        }

        [Test]
        public void Supply_DropsAPodAtThePoint_WithAMarker()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100; Hand(r, Power.Supply, Power.Blackout, Power.Decoy);
            int n0 = r.Pods.Count;
            Cast(r, Power.Supply, m.X + 12, m.Y, m.Z);
            Assert.AreEqual(n0 + 1, r.Pods.Count); Assert.AreEqual(100f - HlTune.SupplyCost, r.Mechs[0].Bw.Value, 1e-4f);
            var pod = r.Pods[r.Pods.Count - 1];
            Assert.That(Math.Abs(pod.X - (m.X + 12)) + Math.Abs(pod.Z - m.Z), Is.LessThan(8f), "on the nearest node to the point");
        }

        [Test]
        public void TheFillTable_GivesAboutTwoHundredToTwoEightyOverTheFiveWaves_ForAGoodRun()
        {
            // the wave table: 22 drones, 4 walkers and 2 elite walkers; a good run lands 7 Perfects and breaks 12 chunks
            int drones = 0, walkers = 0;
            foreach (var w in RulesProfile.Default.Waves) { drones += w[0]; walkers += w[1] + w[2]; }
            float good = drones * HlTune.BwDrone + walkers * HlTune.BwWalker + 7 * HlTune.BwPerfect + 12 * HlTune.BwChunk;
            Assert.That(good, Is.InRange(200f, 280f), "4 to 6 casts a raid (GDD-D99)");
            Assert.Greater(7 * HlTune.BwPerfect + 12 * HlTune.BwChunk, 100f, "Perfects and chunk breaks alone fill the meter once");
        }

        [Test]
        public void TheHand_IsHashed_AndADefaultHandHashesAsBefore()
        {
            var a = Loadout.Starter(); var b = Loadout.Starter(); b.Hand = new byte[] { 4, 1, 5 };
            Assert.AreNotEqual(a.Hash(), b.Hash(), "a different hand is a different loadout");
            var c = Loadout.Starter(); c.Hand = new byte[] { 1, 4, 0 };
            Assert.AreEqual(a.Hash(), c.Hash());
            var r1 = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { a }); var r2 = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { b });
            Assert.AreNotEqual(r1.StateHash(), r2.StateHash());
        }

        [Test]
        public void TheSave_ValidatesTheHand_AndAnOldSaveGetsTheDefault()
        {
            var s = CampaignSave.NewCampaign(5);
            Assert.IsNull(s.Validate(RulesProfile.Default)); CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, s.Hand);
            s.Hand = new byte[] { 1, 1, 4 }; Assert.IsNotNull(s.Validate(RulesProfile.Default), "a repeat");
            s.Hand = new byte[] { 1, 4, 6 }; Assert.IsNotNull(s.Validate(RulesProfile.Default), "an unknown power");
            s.Hand = new byte[] { 1, 4 }; Assert.IsNotNull(s.Validate(RulesProfile.Default), "wrong size");
            // a save written before the hand has no Hand field: it reads as the default hand and validates
            var json = UnityEngine.JsonUtility.ToJson(CampaignSave.NewCampaign(5));
            json = System.Text.RegularExpressions.Regex.Replace(json, "\"Hand\":\\[[^\\]]*\\],?", "");
            StringAssert.DoesNotContain("\"Hand\":", json);
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); old.Migrate();
            CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, old.Hand); Assert.IsNull(old.Validate(RulesProfile.Default));
        }

        [Test]
        public void SetHand_SwapsARepeat_AndTheHandReachesTheLoadout()
        {
            var c = new Campaign(CampaignSave.NewCampaign(5));
            Assert.IsNull(c.SetHand(1, 1));
            CollectionAssert.AreEqual(new byte[] { 4, 1, 0 }, c.Save.Hand, "picking a power already in hand swaps the two");
            Assert.AreEqual("locked", c.SetHand(2, 1), "slot 3 is locked"); Assert.AreEqual("locked", c.SetHand(0, 5), "Supply is locked");
            Assert.IsNotNull(c.SetHand(3, 1)); Assert.IsNotNull(c.SetHand(0, 0)); Assert.IsNotNull(c.SetHand(0, 2), "Structural mark is gone"); Assert.IsNotNull(c.SetHand(0, 3), "and Ping is on R");
            CollectionAssert.AreEqual(new byte[] { 4, 1, 0 }, c.ToLoadout().Hand);
        }


        void Unused()
        {
        }
    }

    // A whole autopilot raid (up to 14,400 ticks; it timed out at 180 s under load on 2026-12-01): nightly, since the autopilot is not used
    // for per-slice checks (kr0 2026-11-29). Runs with `utest -- --final --nightly` or by --class.
    [Category("Nightly")]
    public class HardlightNetsightAutopilotTests
    {
        [Test]
        public void AnAutopilotRaid_EarnsLessThanAGoodRun_ButSomething()
        {
            var r = new Raid(HlTune.Seed, 1); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
            for (int t = 0; t < 14400 && !r.Done; t++) { inp[0] = ap.Next(r); r.Step(inp); r.Events.Clear(); }
            UnityEngine.Debug.Log($"[bandwidth] offered {r.Mechs[0].Bw.Offered} state {r.State} wave {r.Wave} tick {r.Tick}");
            Assert.That(r.Mechs[0].Bw.Offered, Is.InRange(90f, 285f));
        }
    }
}
