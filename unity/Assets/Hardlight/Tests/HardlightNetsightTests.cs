using System;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // M3, Netsight: one rule per test (BOARD.md "Hardlight M3, Netsight: plan").
    public class HardlightNetsightTests
    {
        static Raid Quiet(int players = 1) => new Raid(HlTune.Seed, players, waves: false);

        static PilotInput Idle(Mech m, byte b = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }

        static int Count(Raid r, HlEv type) { int n = 0; foreach (var e in r.Events) if (e.Type == type) n++; return n; }

        static Enemy Drone(int id, float x, float y, float z, float hp = HlTune.DroneHp) =>
            new Enemy { Id = id, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 0 };

        static Chunk FirstPillar(Raid r) { foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar && c.State == ChunkState.Standing) return c; return null; }

        static void Cast(Raid r, Power p, float x, float y, float z, int who = 0)
        {
            var inputs = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < inputs.Length; i++) inputs[i] = Idle(r.Mechs[i]);
            inputs[who] = inputs[who].WithPower(p, x, y, z);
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
            Assert.AreEqual(HlTune.BwKill, r.Bandwidth.Value, 1e-4f, "a credited kill");
            m.Atb = RulesProfile.Default.AtbFill;
            for (int t = 0; t < 60; t++) r.Step(new[] { Idle(m, PilotInput.Heavy) });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(Grade.Perfect, m.LastGrade);
            Assert.AreEqual(HlTune.BwKill + HlTune.BwPerfect, r.Bandwidth.Value, 1e-4f, "a Perfect");
            var p = FirstPillar(r); int i = p.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i % W, i / (W * D), (i / W) % D, p.Hp + 1, 0);
            Assert.AreEqual(HlTune.BwKill + HlTune.BwPerfect + HlTune.BwChunk, r.Bandwidth.Value, 1e-4f, "a credited chunk break");
            r.Bandwidth.Add(1000);
            Assert.AreEqual(HlTune.BandwidthMax, r.Bandwidth.Value);
        }

        [Test]
        public void APowerShortOfItsCost_IsDeniedAndSpendsNothing()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Bandwidth.Value = HlTune.BlackoutCost - 1;
            Cast(r, Power.Blackout, m.X + 20, m.Y, m.Z);
            Assert.AreEqual(1, Count(r, HlEv.PowerDenied)); Assert.AreEqual(0, Count(r, HlEv.PowerCast));
            Assert.AreEqual(HlTune.BlackoutCost - 1, r.Bandwidth.Value, 1e-4f); Assert.AreEqual(0, r.Blackouts.Count);
        }

        [Test]
        public void Brownout_ClampsSightInsideItsCircleForTenSeconds_NotOutside()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Bandwidth.Value = 100;
            float cx = m.X + 40, cz = m.Z;
            Cast(r, Power.Blackout, cx, m.Y, cz);
            Assert.AreEqual(HlTune.BlackoutCost, 100 - r.Bandwidth.Value, 1e-4f);
            Assert.AreEqual(HlTune.BlackoutSight, r.SightAt(cx + 10, cz, HlTune.DroneSight), "inside");
            Assert.AreEqual(HlTune.DroneSight, r.SightAt(cx + HlTune.BlackoutRadius + 2, cz, HlTune.DroneSight), "outside");
            for (int t = 0; t < (int)(HlTune.BlackoutTime * FixedClock.Hz) - 4; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(1, r.Blackouts.Count, "still on just before 10 s");
            for (int t = 0; t < 6; t++) r.Step(new[] { Idle(m) });
            Assert.AreEqual(0, r.Blackouts.Count); Assert.AreEqual(HlTune.DroneSight, r.SightAt(cx, cz, HlTune.DroneSight));
        }

        [Test]
        public void ABlindedDrone_HoldsItsFire()
        {
            int Shots(bool brownout)
            {
                var r = Quiet(); var m = r.Mechs[0]; r.Bandwidth.Value = 100;
                float dx = 30; var d = Drone(1, m.X + dx, m.Y + HlTune.DroneHover, m.Z); d.Head = -(float)Math.PI / 2; r.Enemies.Add(d);
                if (brownout) Cast(r, Power.Blackout, d.X, d.Y, d.Z);
                int n = 0;
                for (int t = 0; t < 180; t++) { r.Step(new[] { Idle(m) }); n += Count(r, HlEv.EnemyShot); r.Events.Clear(); }
                return n;
            }
            Assert.That(Shots(false), Is.GreaterThan(0), "a drone 30 m out fires");
            Assert.AreEqual(0, Shots(true), "blinded to 15 m, it holds");
        }

        [Test]
        public void AMarkedPillar_IsAtMost40_AndOneMissGradeHeavyBreaksIt()
        {
            var r = Quiet(); var m = r.Mechs[0]; r.Bandwidth.Value = 100;
            var p = FirstPillar(r);
            Cast(r, Power.StructuralMark, p.CentreX + 3, p.CentreY, p.CentreZ);
            Assert.AreEqual(1, Count(r, HlEv.ChunkMarked)); Assert.IsTrue(p.Marked);
            Assert.That(p.Hp, Is.LessThanOrEqualTo(HlTune.MarkHp));
            Assert.That(HlTune.PileStructMiss, Is.GreaterThanOrEqualTo(p.Hp), "a Miss-grade heavy's structural damage covers a marked pillar");
            int i = p.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i % W, i / (W * D), (i / W) % D, HlTune.PileStructMiss, 0);
            Assert.AreEqual(ChunkState.Gone, p.State);
            Assert.That(HlTune.GunRate * HlTune.GunStruct * 2f, Is.GreaterThanOrEqualTo(HlTune.MarkHp), "or about 2 s of minigun");
        }

        [Test]
        public void AMark_NeverRaisesHealth()
        {
            var r = Quiet(); r.Bandwidth.Value = 100;
            var p = FirstPillar(r); p.Hp = 12;
            Cast(r, Power.StructuralMark, p.CentreX, p.CentreY, p.CentreZ);
            Assert.AreEqual(12f, p.Hp);
            r.Bandwidth.Value = 100; p.Hp = 30;
            Cast(r, Power.StructuralMark, p.CentreX, p.CentreY, p.CentreZ);   // a second mark on the same pillar changes nothing
            Assert.AreEqual(30f, p.Hp);
        }

        [Test]
        public void ABracedMech_TakesHalfDamageAndDoesNotMove()
        {
            var r = Quiet(2); var a = r.Mechs[0]; var b = r.Mechs[1];
            float x0 = a.X;
            var inA = PilotInput.Make(1, 0, a.X + 40, a.Y + 7, a.Z, PilotInput.Netsight);   // Tab held, pushing east
            for (int t = 0; t < 30; t++) r.Step(new[] { inA, Idle(b) });
            Assert.IsTrue(a.Braced); Assert.AreEqual(x0, a.X, 0.01f);
            r.Orbs.Add(new Orb { X = a.X, Y = a.Y + 5, Z = a.Z, Life = 1, Dmg = 20 });
            r.Step(new[] { inA, Idle(b) });
            Assert.AreEqual(a.MaxArmor - 20 * HlTune.BraceDamage, a.Armor, 1e-3f);
            var solo = Quiet(); var s = solo.Mechs[0];
            solo.Step(new[] { PilotInput.Make(1, 0, s.X + 40, s.Y + 7, s.Z, PilotInput.Netsight) });
            Assert.IsTrue(s.Braced, "solo braces too: no slowdown");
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
                if (t % 300 < 120) inp[0].Buttons |= PilotInput.Netsight;                     // the map open in stretches
                if (t == 500) inp[0] = inp[0].WithPower(Power.Blackout, r.Mechs[0].X + 20, r.Mechs[0].Y, r.Mechs[0].Z);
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
            var r = new Raid(HlTune.Seed, 2); r.Bandwidth.Value = 100;
            var log = new InputLog(HlTune.Seed, 2);
            var a = new HlAutopilot(0); var b = new HlAutopilot(1); var inp = new PilotInput[2];
            for (int t = 0; t < 900; t++)
            {
                inp[0] = a.Next(r); inp[1] = b.Next(r);
                if (t == 100) { inp[1] = inp[1].WithPower(Power.StructuralMark, 70, 1, 130); }
                if (t == 300) { inp[0].Buttons |= PilotInput.Netsight; inp[0] = inp[0].WithPower(Power.Blackout, r.Mechs[0].X + 25, r.Mechs[0].Y, r.Mechs[0].Z); }
                log.Record(inp); r.Step(inp); r.Events.Clear();
            }
            // the replay starts from the same preset meter (a Replay() alone would start it at 0 and deny both casts)
            var back = new Raid(HlTune.Seed, 2); back.Bandwidth.Value = 100; var frame = new PilotInput[2];
            for (int t = 0; t < log.Ticks; t++) { frame[0] = log.Inputs[t * 2]; frame[1] = log.Inputs[t * 2 + 1]; back.Step(frame); }
            Assert.That(back.Blackouts.Count + CountMarked(back), Is.GreaterThan(0), "a power fired");
            Assert.AreEqual(r.StateHash(), back.StateHash());
        }

        static int CountMarked(Raid r) { int n = 0; foreach (var c in r.District.Chunks) if (c.Marked) n++; return n; }

        void Unused()
        {
        }
    }
}
