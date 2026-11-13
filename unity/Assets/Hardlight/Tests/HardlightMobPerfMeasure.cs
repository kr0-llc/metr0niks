using System.Diagnostics;
using System.Text;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // A measure, not a rule (research/2026-11-13-mob-performance.md): the sim's cost per tick with N extra enemies landed 20 m to 80 m ahead
    // of a godded autopilot mech on level 3, seed 4242. Run it with: unity command test run --mode EditMode --filter HardlightMobPerfMeasure
    public class HardlightMobPerfMeasure
    {
        static double MsPerTick(int mobs, int ticks, out int alive)
        {
            var r = new Raid(4242, 1, true, 4242, null, null, 3);
            r.Dev.God = true;
            var ap = new HlAutopilot(0); var f = new PilotInput[1];
            Raid.Forward(r.Mechs[0].Aim, out float fx, out float fz);
            var kinds = new[] { EnemyKind.Walker, EnemyKind.Drone, EnemyKind.Tick, EnemyKind.Sniper };
            var share = new[] { 0.4, 0.3, 0.2, 0.1 };
            int k = 0;
            for (int ki = 0; ki < kinds.Length; ki++)
            {
                int n = (int)System.Math.Round(mobs * share[ki]);
                for (int i = 0; i < n; i++, k++)
                {
                    float off = (i - (n - 1) / 2f) * 3.5f, ahead = 20f + ki * 8f + (i / 40) * 8f;
                    r.SpawnAt(kinds[ki], false, r.Mechs[0].X + fx * ahead + fz * (off % 70f), r.Mechs[0].Z + fz * ahead - fx * (off % 70f));
                }
            }
            for (int t = 0; t < 120; t++) { f[0] = ap.Next(r); r.Step(f); r.Events.Clear(); }   // let them land
            var sw = Stopwatch.StartNew();
            for (int t = 0; t < ticks; t++) { f[0] = ap.Next(r); r.Step(f); r.Events.Clear(); }
            alive = 0; foreach (var e in r.Enemies) if (e.Alive) alive++;
            return sw.Elapsed.TotalMilliseconds / ticks;
        }

        [Explicit("a measure for the plan")]
        [Test]
        public void SimMsPerTickByMobCount()
        {
            var sb = new StringBuilder("[MobPerf] sim ms per tick (1 mech, god on, level 3, seed 4242, 600 ticks after 120 of landing)\n");
            MsPerTick(10, 200, out _);   // JIT warm-up
            foreach (int n in new[] { 25, 50, 100, 200, 400, 0 })
            {
                double a = MsPerTick(n, 600, out int alive), b = MsPerTick(n, 600, out alive), c = MsPerTick(n, 600, out alive); b = System.Math.Min(b, c);
                sb.AppendLine($"mobs {n}: {System.Math.Min(a, b):0.000} ms/tick (best of 2; {alive} enemies alive at the end)");
            }
            UnityEngine.Debug.Log(sb.ToString());
            Assert.Pass(sb.ToString());
        }
    }
}
