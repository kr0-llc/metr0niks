using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // G review 4 and 8: a scripted co-op raid reaches a Tandem and a revive through inputs alone, so an InputLog replay must land on the same
    // hash, and the hash is pinned. Level 3, seed 7 (seed 4 until GDD-D105): two autopilots fight until the first Tandem (tick 6340); then the guest stands
    // still and is killed, and the host, holding the price, revives it at a clear (tick 9658).
    public class HardlightCoopReplayTests
    {
        public const int Seed = 7, Level = 3;
        // Recorded 2026-11-11 in the Editor (headless): the first golden that runs through a Tandem and a revive.
        // Re-recorded 2026-11-11 as an Editor value (the Editor in -batchmode, Mono): the 16 m extraction ring (kr0 after playing D) moves the
        // district grid the run plays on. Same end tick; no other rule moved it.
        // Re-recorded 2026-11-12 in the Editor (GDD-D102): no Overtime flag or Vote in the hash, the charge trickle at 8 s and cap 4, a Perfect pays Bandwidth only on an enemy.
        // Re-recorded 2026-11-12 in the Editor (GDD-D103): the 64 m zone reserve and the terminal's pad move the district grid. Same end tick.
        // Re-recorded 2026-11-13 in the Editor (GDD-D105): the wave-3 Juggernaut now blocks and ricochets, and the autopilots (which flank a
        // block) no longer reach a Tandem on seed 4 (levels 3, seeds 1 to 12 scanned: 6 and 11 give a Tandem then a revive); seed 6, Tandem at
        // tick 7700, revive at 11473.
        // Re-recorded 2026-11-13 (GDD-D105 review round 1: a stagger or Blackout breaks a block, the core and hold run in real time): seed 6 no
        // longer revives; seeds 1 to 14 scanned, only 7 gives a Tandem (tick 6340) then a revive (tick 9658).
        const ulong TandemRevivePair = 11644826910513263701UL;   // ends at tick 9718

        static Raid Scripted(InputLog log, out int tandem, out int revive)
        {
            var r = new Raid(Seed, 2, true, HlTune.Seed, null, null, Level);
            var a = new HlAutopilot(0); var b = new HlAutopilot(1);
            var f = new PilotInput[2];
            tandem = -1; revive = -1;
            for (int t = 0; t < 14000 && r.State == RaidState.Playing; t++)
            {
                f[0] = a.Next(r);
                var g = r.Mechs[1];
                if (tandem < 0) f[1] = b.Next(r);
                else { Raid.Forward(g.Aim, out float fx, out float fz); f[1] = PilotInput.Make(0, 0, g.X + fx * 40, g.Y + HlTune.EyeHeight, g.Z + fz * 40, 0); }
                log.Record(f); r.Step(f);
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.Tandem && tandem < 0) tandem = r.Tick;
                    if (e.Type == HlEv.Revived && revive < 0) revive = r.Tick;
                }
                r.Events.Clear();
                if (revive > 0 && r.Tick >= revive + 60) break;
            }
            return r;
        }

        [Test]
        public void ATandemAndARevive_ThroughInputsAlone_ReplayToTheSameHash()
        {
            var log = new InputLog(Seed, 2, null, Level);
            var r = Scripted(log, out int tandem, out int revive);
            Assert.Greater(tandem, 0, "a Tandem happened"); Assert.Greater(revive, tandem, "then a revive");
            Assert.IsFalse(r.Mechs[1].Dead);
            var replay = log.Replay();
            Assert.AreEqual(r.Tick, replay.Tick);
            Assert.AreEqual(r.StateHash(), replay.StateHash(), "the replayed log rebuilds the same raid");
        }

        [Test]
        public void TandemRevivePairKeepsItsStateHash()
        {
            var r = Scripted(new InputLog(Seed, 2, null, Level), out _, out _);
            Assert.AreEqual(TandemRevivePair, r.StateHash(), "tick " + r.Tick);
        }
    }
}
