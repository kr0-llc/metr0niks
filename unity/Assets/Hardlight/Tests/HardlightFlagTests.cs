using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The crew Flag (GDD-D91, middle mouse; not the Ping ability): bytes on the wire, never in the sim, and the FlagBoard's rules.
    public class HardlightFlagTests
    {
        static PilotInput Here(float x, float y, float z) => PilotInput.Make(0, 0, x, y, z, 0).WithFlag((byte)FlagKind.Here, 0);
        static PilotInput OnEnemy(Enemy e) => PilotInput.Make(0, 0, e.X, e.CentreY, e.Z, 0).WithFlag((byte)FlagKind.Enemy, (short)e.Id);

        static Raid Quiet() => new Raid(77, 1, false);

        // feed one frame of the given pilot inputs at the raid's next tick (the raid is not stepped: board rules only)
        static int t0 = 1000;
        static void Feed(FlagBoard b, Raid r, ref int tick, params PilotInput[] frame) { tick++; b.Feed(tick, frame, r); }

        static Pod AddPod(Raid r, float x, float y, float z, int id = 900) { var p = new Pod { Id = id, X = x, Y = y, Z = z, Landed = true }; r.Pods.Add(p); return p; }

        [Test]
        public void Bytes_RoundTripThroughTheWire()
        {
            var inp = PilotInput.Make(0.5f, 0, 10, 2, 10, PilotInput.Fire).WithFlag((byte)((byte)FlagKind.Enemy | PilotInput.FlagFromMap | PilotInput.FlagAtP | (7 << PilotInput.FlagCountShift)), 1234);
            Assert.AreEqual(7, FlagBoard.CountOf(inp.Flag)); Assert.AreEqual(FlagKind.Enemy, FlagBoard.KindOf(inp.Flag), "the counter's 3 bits never touch the kind or the point bit");
            inp.Px = 160; inp.Py = 16; inp.Pz = -320;
            var back = new R(new W(MsgKind.Input).Input(inp).Done()).Input();
            Assert.AreEqual(inp, back);
            Assert.AreEqual(inp.Flag, back.Flag); Assert.AreEqual((short)1234, back.FlagId);
            Assert.AreEqual(29, HlBuild.Protocol, "29 GDD-D154; the flag bytes are a message change (6; 5 was the crate pool; 7 the Ext byte; 8 the boss switch bit; 9 DetMath; 10 the Warden; 11 the spec and MissionTune bits)");
        }

        [Test]
        public void Flags_NeverChangeTheStateHash()
        {
            var a = new Raid(77, 1); var b = new Raid(77, 1);
            var pa = new HlAutopilot(0); var pb = new HlAutopilot(0);
            var ia = new PilotInput[1]; var ib = new PilotInput[1];
            for (int t = 0; t < 600; t++)
            {
                ia[0] = pa.Next(a); ib[0] = pb.Next(b);
                if (t % 30 == 0) { ib[0].Flag = (byte)((t / 30) % 2 == 0 ? FlagKind.Here : FlagKind.Enemy | (FlagKind)PilotInput.FlagFromMap); ib[0].FlagId = (short)(t / 30); }
                a.Step(ia); a.Events.Clear(); b.Step(ib); b.Events.Clear();
            }
            Assert.AreEqual(a.StateHash(), b.StateHash(), "a raid with a flag every 30 ticks hashes the same as one without");
        }

        [Test]
        public void Flag_ExpiresAfter480Ticks()
        {
            var r = Quiet(); var b = new FlagBoard(); int tick = t0; var ended = new List<FlagEnd>(); b.Ended += (f, w) => ended.Add(w);
            Feed(b, r, ref tick, Here(50, 0, 50));
            Assert.AreEqual(1, b.Count);
            int placed = tick;
            while (tick < placed + FlagBoard.Life - 1) Feed(b, r, ref tick, default(PilotInput));
            Assert.AreEqual(1, b.Count, "still up on tick 479");
            Feed(b, r, ref tick, default(PilotInput));
            Assert.AreEqual(0, b.Count, "gone at 480 ticks (8 s)");
            CollectionAssert.AreEqual(new[] { FlagEnd.Expired }, ended);
        }

        [Test]
        public void EnemyFlag_FollowsAndEndsOnTheKill()
        {
            var r = Quiet(); var e = r.SpawnAt(EnemyKind.Walker, false, 60, 60);
            var b = new FlagBoard(); int tick = t0; FlagEnd? why = null; b.Ended += (f, w) => why = w;
            Feed(b, r, ref tick, OnEnemy(e));
            Assert.AreEqual(FlagKind.Enemy, b.Live[0].Kind); Assert.AreEqual(e.Id, b.Live[0].TargetId);
            e.X += 5; Feed(b, r, ref tick, default(PilotInput));
            Assert.AreEqual(e.X, b.Live[0].X, 1e-4f, "it follows the enemy");
            e.Alive = false; Feed(b, r, ref tick, default(PilotInput));
            Assert.AreEqual(0, b.Count); Assert.AreEqual(FlagEnd.TargetGone, why);
        }

        [Test]
        public void PodFlag_EndsWhenThePodIsTaken()
        {
            var r = Quiet(); var p = AddPod(r, 70, 0, 70);
            var b = new FlagBoard(); int tick = t0; FlagEnd? why = null; b.Ended += (f, w) => why = w;
            Feed(b, r, ref tick, PilotInput.Make(0, 0, 70, 0, 70, 0).WithFlag((byte)FlagKind.Pod, (short)p.Id));
            Assert.AreEqual(FlagKind.Pod, b.Live[0].Kind);
            r.Pods.Remove(p); Feed(b, r, ref tick, default(PilotInput));
            Assert.AreEqual(0, b.Count); Assert.AreEqual(FlagEnd.TargetGone, why);
        }

        [Test]
        public void FourthFlag_ReplacesTheOldest()
        {
            var r = Quiet(); var b = new FlagBoard(); int tick = t0; var ended = new List<FlagEnd>(); b.Ended += (f, w) => ended.Add(w);
            for (int i = 0; i < 4; i++) { Feed(b, r, ref tick, Here(20 + i * 10, 0, 20)); for (int k = 0; k < FlagBoard.RepeatGap; k++) Feed(b, r, ref tick, default(PilotInput)); }
            Assert.AreEqual(FlagBoard.PerPilot, b.Count);
            Assert.AreEqual(30f, b.Live[0].X, 1e-4f, "the first (x 20) went");
            CollectionAssert.AreEqual(new[] { FlagEnd.Replaced }, ended);
        }

        [Test]
        public void ReFlag_Within3m_RemovesIt()
        {
            var r = Quiet(); var b = new FlagBoard(); int tick = t0; FlagEnd? why = null; b.Ended += (f, w) => why = w;
            Feed(b, r, ref tick, Here(40, 0, 40));
            for (int k = 0; k < FlagBoard.RepeatGap; k++) Feed(b, r, ref tick, default(PilotInput));
            Feed(b, r, ref tick, Here(42, 0, 41));
            Assert.AreEqual(0, b.Count); Assert.AreEqual(FlagEnd.Removed, why);
        }

        [Test]
        public void ReFlag_ByTheOtherPilot_DoesNotRemoveMine()
        {
            var r = Quiet(); var b = new FlagBoard(); int tick = t0;
            Feed(b, r, ref tick, Here(40, 0, 40), default(PilotInput));
            Feed(b, r, ref tick, default(PilotInput), Here(41, 0, 40));
            Assert.AreEqual(2, b.Count); Assert.AreEqual(0, b.Live[0].Slot); Assert.AreEqual(1, b.Live[1].Slot);
        }

        [Test]
        public void FrameGap_DropsAGuestsPressInside7FrameTicks()
        {
            // the sender's own gap is 15 ticks (Echo_RefusesInside15Ticks_OnTheSendersClock); the frame only stops a hacked guest's spam
            var r = Quiet(); var b = new FlagBoard(); int tick = t0;
            Feed(b, r, ref tick, Here(20, 0, 20));
            for (int k = 0; k < FlagBoard.FrameGap - 2; k++) Feed(b, r, ref tick, default(PilotInput));
            Feed(b, r, ref tick, Here(80, 0, 80));
            Assert.AreEqual(1, b.Count, "6 frame ticks later: dropped");
            Feed(b, r, ref tick, Here(80, 0, 80));
            Assert.AreEqual(2, b.Count, "7 frame ticks later: placed");
        }

        [Test]
        public void Echo_ThenFrame_IsOneFlagAndOnePlaced()
        {
            var r = Quiet(); var b = new FlagBoard(); int tick = r.Tick; int placed = 0; b.Placed += f => placed++;
            var press = Here(30, 0, 30);
            Assert.IsTrue(b.Echo(0, press, r));
            Assert.AreEqual(1, b.Count); Assert.IsTrue(b.Live[0].Echo, "shown at once");
            int serial = b.Live[0].Serial;
            for (int k = 0; k < 6; k++) Feed(b, r, ref tick, default(PilotInput));   // the input delay
            Feed(b, r, ref tick, press);
            Assert.AreEqual(1, b.Count); Assert.IsFalse(b.Live[0].Echo, "the frame copy replaced it");
            Assert.AreEqual(serial, b.Live[0].Serial, "same flag for the view");
            Assert.AreEqual(1, placed, "one Placed, from the echo");
        }

        [Test]
        public void Echo_WithNoFrame_IsTakenBack()
        {
            var r = Quiet(); var b = new FlagBoard(); int tick = r.Tick; var ended = new List<FlagEnd>(); b.Ended += (f, w) => ended.Add(w);
            b.Echo(0, Here(30, 0, 30), r);
            for (int k = 0; k < FlagBoard.EchoWait; k++) Feed(b, r, ref tick, default(PilotInput));
            Assert.AreEqual(0, b.Count); CollectionAssert.AreEqual(new[] { FlagEnd.Lost }, ended);
        }

        [Test]
        public void EchoRemoval_HidesAtOnce_AndTheFrameRemovesItQuietly()
        {
            var r = Quiet(); var b = new FlagBoard(); int tick = r.Tick; int ends = 0; b.Ended += (f, w) => ends++;
            Feed(b, r, ref tick, Here(30, 0, 30));
            for (int k = 0; k < FlagBoard.RepeatGap; k++) Feed(b, r, ref tick, default(PilotInput));
            r.Tick = tick;
            var again = Here(31, 0, 30);
            b.Echo(0, again, r);
            Assert.AreEqual(0, b.Count, "my re-flag takes it off at once"); Assert.AreEqual(1, ends);
            Feed(b, r, ref tick, default(PilotInput)); Feed(b, r, ref tick, again);
            Assert.AreEqual(0, b.Count); Assert.AreEqual(1, ends, "no second Ended");
        }

        [Test]
        public void Silent_IsReadableWhileFastForwarding()
        {
            var b = new FlagBoard(); bool heard = true; b.Placed += f => heard = b.Silent;
            var r = Quiet(); int tick = t0;
            b.Silent = true; Feed(b, r, ref tick, Here(10, 0, 10)); b.Silent = false;
            Assert.IsTrue(heard, "a view can tell a fast-forward placement and stay quiet");
        }

        [Test]
        public void Resolve_FromTheCrosshair_EnemyPodOrHere()
        {
            var r = Quiet(); var e = r.SpawnAt(EnemyKind.Walker, false, 60, 60); var p = AddPod(r, 100, 0, 100);
            Assert.AreEqual(FlagKind.Enemy, FlagBoard.Resolve(r, e.X, e.CentreY, e.Z, e.Id, false, out int id)); Assert.AreEqual(e.Id, id);
            Assert.AreEqual(FlagKind.Pod, FlagBoard.Resolve(r, 101.5f, 0.5f, 100, 0, false, out id)); Assert.AreEqual(p.Id, id);
            Assert.AreEqual(FlagKind.Here, FlagBoard.Resolve(r, 104f, 0, 100, 0, false, out id), "pods snap within 2.5 m only"); Assert.AreEqual(0, id);
            Assert.AreEqual(FlagKind.Here, FlagBoard.Resolve(r, 20, 0, 20, 0, false, out _), "ground");
        }

        [Test]
        public void Resolve_FromTheMap_SnapsWithin4mAcrossTheGround()
        {
            var r = Quiet(); var e = r.SpawnAt(EnemyKind.Walker, false, 60, 60); AddPod(r, 100, 0, 100);
            Assert.AreEqual(FlagKind.Enemy, FlagBoard.Resolve(r, e.X + 3f, 0, e.Z, 0, true, out int id)); Assert.AreEqual(e.Id, id);
            Assert.AreEqual(FlagKind.Pod, FlagBoard.Resolve(r, 103.5f, 0, 100, 0, true, out _));
            Assert.AreEqual(FlagKind.Here, FlagBoard.Resolve(r, 150, 0, 150, 0, true, out _));
            var inp = FlagBoard.Stamp(default, r, 150, 2, 150, 0, true);
            Assert.AreEqual((byte)FlagKind.Here | PilotInput.FlagFromMap | PilotInput.FlagAtP, inp.Flag); Assert.AreEqual(150f, inp.Pxf, 1e-3f);
            Assert.AreEqual(0, inp.Power, "a map flag never casts a hand slot");
        }

        // ---- review round 1 (R1-1 to R1-4)

        [Test]
        public void MapFlagsInPx_AndAFlagOnACastTick_NeverChangeTheHash_AndTheCastKeepsItsCursor()
        {
            var a = new Raid(77, 1); var b = new Raid(77, 1);
            var pa = new HlAutopilot(0); var pb = new HlAutopilot(0);
            var ia = new PilotInput[1]; var ib = new PilotInput[1];
            for (int t = 0; t < 600; t++)
            {
                ia[0] = pa.Next(a); ib[0] = pb.Next(b);
                if (t == 300) { ia[0] = ia[0].WithSlot(HlTune.PingSlot, 40, 0, 60); ib[0] = ib[0].WithSlot(HlTune.PingSlot, 40, 0, 60); }
                if (t % 30 == 0 && t != 300) ib[0] = FlagBoard.Stamp(ib[0], b, 20 + t % 97, 3, 30 + t % 53, 0, true, t / 30);   // Power 0: Px..Pz rewritten
                if (t == 300)
                {
                    var cast = ib[0];
                    ib[0] = FlagBoard.Stamp(ib[0], b, 150, 0, 150, 0, true, 1);
                    Assert.AreEqual(cast.Px, ib[0].Px); Assert.AreEqual(cast.Pz, ib[0].Pz, "the cast keeps its cursor");
                    Assert.AreEqual(PilotInput.FlagAtP, ib[0].Flag & PilotInput.FlagAtP, "a map flag shares the cast's map cursor");
                    var aimFlag = FlagBoard.Stamp(cast, b, 150, 0, 150, 0, false, 2);
                    Assert.AreEqual(0, aimFlag.Flag & PilotInput.FlagAtP, "a crosshair flag rides the aim point on a cast tick"); Assert.AreEqual(cast.Px, aimFlag.Px);
                }
                a.Step(ia); a.Events.Clear(); b.Step(ib); b.Events.Clear();
            }
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void DelayDropsFrom12To4_TwoPresses16TicksApart_AreTwoFlagsAndNoLost()
        {
            var r = Quiet(); var b = new FlagBoard(); int placed = 0; var ended = new List<FlagEnd>();
            b.Placed += f => placed++; b.Ended += (f, w) => ended.Add(w);
            var p1 = FlagBoard.Stamp(default, r, 20, 0, 20, 0, false, 0);
            var p2 = FlagBoard.Stamp(default, r, 80, 0, 80, 0, false, 1);
            int tick = 0;
            r.Tick = 0; Assert.IsTrue(b.Echo(0, p1, r));
            while (tick < 12) { tick++; b.Feed(tick, new[] { tick == 12 ? p1 : default(PilotInput) }, r); }   // delay 12: frame tick 12
            r.Tick = 16; Assert.IsTrue(b.Echo(0, p2, r), "16 ticks after: the sender accepts");
            while (tick < 20) { tick++; b.Feed(tick, new[] { tick == 20 ? p2 : default(PilotInput) }, r); }   // delay 4: frame tick 20, 8 after
            for (int k = 0; k < FlagBoard.EchoWait; k++) { tick++; b.Feed(tick, new[] { default(PilotInput) }, r); }
            Assert.AreEqual(2, b.Count); Assert.AreEqual(2, placed);
            foreach (var f in b.Live) Assert.IsFalse(f.Echo);
            CollectionAssert.IsEmpty(ended, "no Lost, no second marker");
        }

        [Test]
        public void Echo_RefusesInside15Ticks_OnTheSendersClock()
        {
            var r = Quiet(); var b = new FlagBoard();
            r.Tick = 100; Assert.IsTrue(b.Echo(0, FlagBoard.Stamp(default, r, 20, 0, 20, 0, false, 0), r));
            r.Tick = 114; Assert.IsFalse(b.Echo(0, FlagBoard.Stamp(default, r, 80, 0, 80, 0, false, 1), r));
            r.Tick = 115; Assert.IsTrue(b.Echo(0, FlagBoard.Stamp(default, r, 80, 0, 80, 0, false, 1), r));
            var cfg = new Hardlight.Netplay.NetConfig();
            Assert.LessOrEqual(FlagBoard.FrameGap, FlagBoard.RepeatGap - (cfg.MaxDelay - cfg.MinDelay), "a press the sender accepted is never dropped by the frame");
        }

        [Test]
        public void Echo_MatchesItsFrameByThePressCounter()
        {
            var r = Quiet(); var b = new FlagBoard(); int placed = 0; b.Placed += f => placed++;
            var p1 = FlagBoard.Stamp(default, r, 20, 0, 20, 0, false, 2);
            var p2 = FlagBoard.Stamp(default, r, 80, 0, 80, 0, false, 3);
            r.Tick = 0; b.Echo(0, p1, r); int s1 = b.Live[0].Serial;
            r.Tick = 15; b.Echo(0, p2, r); int s2 = b.Live[1].Serial;
            b.Feed(20, new[] { p2 }, r);   // p1's frame was lost; p2's frame must not take p1's echo
            Flag f2 = null; foreach (var f in b.Live) if (!f.Echo) f2 = f;
            Assert.IsNotNull(f2); Assert.AreEqual(s2, f2.Serial); Assert.AreEqual(80f, f2.X, 1e-3f);
            Assert.AreEqual(2, placed, "no extra Placed");
            for (int t = 21; t <= 60; t++) b.Feed(t, new[] { default(PilotInput) }, r);
            Assert.AreEqual(1, b.Count, "p1's echo was taken back"); Assert.AreNotEqual(s1, b.Live[0].Serial);
        }

        [Test]
        public void ACrosshairFlag_LandsAtThePressPoint_NotTheLaterAim()
        {
            var r = Quiet(); var b = new FlagBoard();
            var press = FlagBoard.Stamp(PilotInput.Make(0, 0, 20, 0, 20, 0), r, 20, 0, 20, 0, false, 0);
            var sent = PilotInput.Make(0, 0, 60, 0, 60, 0); sent.Flag = press.Flag; sent.FlagId = press.FlagId; sent.Px = press.Px; sent.Py = press.Py; sent.Pz = press.Pz;   // the mouse moved before Read
            b.Feed(1, new[] { sent }, r);
            Assert.AreEqual(20f, b.Live[0].X, 1e-3f); Assert.AreEqual(20f, b.Live[0].Z, 1e-3f);
        }

        [Test]
        public void ADeadPilotsMiddleClick_IsNeverPending()
        {
            var r = new Raid(77, 1); r.Mechs[0].Dead = true;
            var input = new HlInput(); input.OpenNetsight();
            input.PressFlag(r, 0);
            Assert.AreEqual(0, input.PendingFlag.Flag, "nothing to send after a revive");
            Assert.IsFalse(input.TakeFlagEcho(out _));
        }
    }
}
