using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
namespace Hardlight.Tests
{
    static class ZZScan
    {
        public static void Run(int lo, int hi)
        {
            var sb = new System.Text.StringBuilder();
            for (int seed = lo; seed <= hi; seed++)
            {
                var r = new Raid(seed, 2, true, HlTune.Seed, null, null, 3, null, RaidFixtures.ReviveOn);
                var a = new HlAutopilot(0); var b = new HlAutopilot(1); var f = new PilotInput[2]; int tandem = -1, revive = -1;
                for (int t = 0; t < 40000 && r.State == RaidState.Playing; t++)
                {
                    f[0] = a.Next(r); var g = r.Mechs[1];
                    if (tandem < 0) f[1] = b.Next(r);
                    else { Enemy near = null; float nd = float.MaxValue; foreach (var e in r.Enemies) { if (!e.Alive || e.Dropping) continue; float d2 = (e.X - g.X) * (e.X - g.X) + (e.Z - g.Z) * (e.Z - g.Z); if (d2 < nd) { nd = d2; near = e; } }
                        if (near == null) { Raid.Forward(g.Aim, out float fx, out float fz); f[1] = PilotInput.Make(0, 0, g.X + fx * 40, g.Y + HlTune.EyeHeight, g.Z + fz * 40, 0); }
                        else { float dx = near.X - g.X, dz = near.Z - g.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz)); f[1] = PilotInput.Make(dx / l, dz / l, near.X, near.CentreY, near.Z, 0); } }
                    r.Step(f);
                    foreach (var e in r.Events) { if (e.Type == HlEv.Tandem && tandem < 0) tandem = r.Tick; if (e.Type == HlEv.Revived && revive < 0) revive = r.Tick; }
                    r.Events.Clear();
                    if (revive > 0 && r.Tick >= revive + 60) break;
                    if (tandem < 0 && r.Wave >= 5 && r.Phase == ExtractPhase.Boss && t > 30000) break;
                }
                sb.Append($"SCAN seed {seed}: tandem {tandem} revive {revive} ends {r.Tick} state {r.State}\n");
            }
            Assert.Fail(sb.ToString());
        }
    }
    public class HardlightZZScan0 { [Test] public void Scan() => ZZScan.Run(1, 10); }
    public class HardlightZZScan1 { [Test] public void Scan() => ZZScan.Run(11, 20); }
    public class HardlightZZScan2 { [Test] public void Scan() => ZZScan.Run(21, 30); }
    public class HardlightZZScan3 { [Test] public void Scan() => ZZScan.Run(31, 40); }
    public class HardlightZZScan4 { [Test] public void Scan() => ZZScan.Run(41, 50); }
    public class HardlightZZScan5 { [Test] public void Scan() => ZZScan.Run(51, 60); }
}
