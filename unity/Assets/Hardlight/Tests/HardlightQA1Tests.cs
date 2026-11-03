using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // QA-1 (feedback/synthetic/qa/2026-11-03-playtester-run2.md): a wave stalled for 7 minutes with no damage; snipers hopped and never engaged.
    public class HardlightQA1Tests
    {
        [Test]
        public void ASniperThatHasLeapedTwiceWithoutAShot_StopsHopping_AndFiresFromWhereItStands()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false); r.Spawn(3); var s = r.Enemies[0];
            for (int i = 0; i < 600 && s.Dropping; i++) r.Step(null);
            s.Cd = 0; s.JumpIn = 0; s.Retry = 0; s.Hops = HlRoster.SniperMaxHops; r.Events.Clear();
            bool crouched = false, shot = false;
            for (int i = 0; i < 60 * 8 && !shot; i++)
            {
                r.Step(null);
                foreach (var e in r.Events) { if (e.Type == HlEv.SniperCrouch) crouched = true; if (e.Type == HlEv.SniperShot) shot = true; }
                r.Events.Clear();
            }
            Assert.IsFalse(crouched, "committed: no more leaps until it has shot");
            Assert.IsTrue(shot, "it fired");
            Assert.AreEqual(0, s.Hops, "a shot clears the count");
        }

        [Test]
        public void ALoneMarkedBulwark_CracksItsOwnShield_EveryFewSeconds()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false); var m = r.Mechs[0]; var b = r.SpawnAt(EnemyKind.Bulwark, false, m.X + 14f, m.Z); b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0; b.Cd = 999;
            b.Marked = true; bool cracked = false;
            for (int i = 0; i < 60 * (int)(HlRoster.BulwarkCrackEvery + 2) && !cracked; i++) { r.Step(null); foreach (var e in r.Events) if (e.Type == HlEv.ShieldBreak) cracked = true; r.Events.Clear(); }
            Assert.IsTrue(cracked);
        }

        [Test, Timeout(300000)]
        public void TheAutopilotOnSeed5Level1_NeverGoesQuietForMoreThan30Seconds_WithEnemiesAlive()
        {
            var r = new Raid(5, 1); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
            int last = 0, worst = 0;
            for (int t = 0; t < 60 * 600 && r.State == RaidState.Playing; t++)
            {
                inp[0] = ap.Next(r); r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyHit || e.Type == HlEv.MechHit) last = r.Tick;
                if (r.Enemies.Count == 0 || r.Choosing) last = r.Tick;
                worst = System.Math.Max(worst, r.Tick - last);
                r.Events.Clear();
            }
            Assert.Less(worst / 60f, 30f, "a wave stalled with enemies alive");
        }
    }
}
