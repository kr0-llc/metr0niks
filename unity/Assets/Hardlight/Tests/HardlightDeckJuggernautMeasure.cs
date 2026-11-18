using System;
using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D134 probe, not a rule (BOARD plan "Juggernaut on the overpass, wave 3", fun criterion (c) and the review's fun risk): a level-1 pair (and a solo
    // for comparison) against the wave-3 deck Juggernaut alone. Scripted PilotInput only, no autopilot: each mech walks straight at the boss until it is
    // within Keep metres on the floor plan, aims at its centre and holds fire (light gun; no heavy, no Netsight, no dash). God on, so the kill time is
    // the guns' time, not a survival time. Reports per seed: when the smash came after the landing, whether the boss died before it (on the deck),
    // and the kill time from the landing. Targets: pair 35 to 60 s at level 1, solo about 90 s.
    // Run: unity command test run --mode EditMode --filter HardlightDeckJuggernautMeasure. Output: Assert.Pass text.
    public class HardlightDeckJuggernautMeasure
    {
        const int Hz = BossStage.Hz;
        const float Keep = 20f, Cap = 180f;

        static PilotInput Chase(Raid r, Mech m, Enemy b)
        {
            if (b == null || !b.Alive) return BossStage.Idle(m);
            float dx = b.X - m.X, dz = b.Z - m.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            float mx = d > Keep ? dx / d : 0f, mz = d > Keep ? dz / d : 0f;
            return PilotInput.Make(mx, mz, b.X, b.CentreY, b.Z, PilotInput.Fire);
        }

        // One run: (smash seconds after landing or -1, died on the deck before the smash, kill seconds after landing or -1).
        static (float smash, bool deckKill, float kill) Run(int seed, int players)
        {
            var lo = new Loadout[players]; for (int i = 0; i < players; i++) lo[i] = Loadout.Starter();
            var r = new Raid(seed, players, true, seed, HlTune.MechSpeed, lo, 1, null, RulesProfile.WardenUplink);
            r.Dev.God = true;
            r.DevJumpWave(3); r.Events.Clear();
            Enemy b = null;
            for (int i = 0; i < 2 * Hz && b == null; i++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); b = BossStage.Boss(r); }
            if (b == null) return (-1, false, -1);
            r.Queue.Clear(); foreach (var e in r.Enemies) if (e != b) e.Alive = false;
            for (int i = 0; i < 10 * Hz && b.Dropping; i++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            int land = r.Tick; float smash = -1, kill = -1;
            var f = new PilotInput[players];
            for (int t = 0; t < Cap * Hz && kill < 0; t++)
            {
                for (int i = 0; i < players; i++) f[i] = Chase(r, r.Mechs[i], b);
                r.Step(f);
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.DeckSmash && smash < 0) smash = (r.Tick - land) / (float)Hz;
                    if (e.Type == HlEv.EnemyKilled && e.A == b.Id) kill = (r.Tick - land) / (float)Hz;
                }
                r.Events.Clear();
            }
            return (smash, kill >= 0 && smash < 0, kill);
        }

        [Test, Explicit("probe: kill times and deck kills, no assertion")]
        public void KillTimes_Level1_PairAndSolo()
        {
            var sb = new StringBuilder();
            foreach (int players in new[] { 2, 1 })
            {
                int deckKills = 0, kills = 0; float sum = 0, min = float.MaxValue, max = 0;
                sb.AppendLine(players == 2 ? "Level 1 pair:" : "Level 1 solo:");
                for (int seed = 1; seed <= 10; seed++)
                {
                    var (smash, deckKill, kill) = Run(seed, players);
                    sb.AppendLine($"  seed {seed}: smash {(smash < 0 ? "none" : smash.ToString("0.0") + " s")}, kill {(kill < 0 ? "not within " + Cap + " s" : kill.ToString("0.0") + " s")}{(deckKill ? ", died on the deck before the smash" : "")}");
                    if (deckKill) deckKills++;
                    if (kill >= 0) { kills++; sum += kill; min = Math.Min(min, kill); max = Math.Max(max, kill); }
                }
                sb.AppendLine($"  died before the smash: {deckKills} of 10; kills {kills} of 10" + (kills > 0 ? $", kill time mean {sum / kills:0.0} s, min {min:0.0} s, max {max:0.0} s" : ""));
            }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass(sb.ToString());
        }
    }
}
