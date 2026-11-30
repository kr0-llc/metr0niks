using System;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GF-6 (2026-11-30 Crackdown pass): a still god-mode mech drifted about 160 m out of the Liberation zone over 100 s of wave 5.
    // The cause is the police walker's ram shove (GDD: "22 damage and a big shove", HlTune.WalkerShove = 1.5 x LenK = 9.4 m), landing
    // again and again from the same side as the pack hunts the mech down. Each shove is one fixed 0.3 s impulse that stops dead: no
    // accumulation, no missing friction. The rule test pins that; the measure reproduces the drift (a tuning question for kr0, not a bug).
    public class HardlightShoveDriftTests
    {
        const float Dt = 1f / 60f;

        // One ram moves a still mech one WalkerShove (plus the short stop from top speed) and the mech is at rest after: shoves do not stack or carry.
        [Test] public void OneWalkerRam_ShovesAStillMech_OneWalkerShove_ThenItStops()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1);
            r.Dev.God = true;
            var m = r.Mechs[0];
            r.DevTeleport(m, r.LibX, r.LibZ, r.LibY);
            r.SpawnAt(EnemyKind.Walker, false, r.LibX + 12f, r.LibZ);
            var inp = new PilotInput[1];
            float sx = 0, sz = 0; int hitTick = -1;
            for (int t = 0; t < 10 * 60 && hitTick < 0; t++)
            {
                float bx = m.X, bz = m.Z, st = m.ShoveT;
                r.Step(inp); r.Events.Clear();
                if (m.ShoveT > st + 0.01f) { hitTick = t; sx = bx; sz = bz; }
            }
            Assert.GreaterOrEqual(hitTick, 0, "the walker rams the still mech within 10 s");
            for (int t = 0; t < 90; t++) { r.Step(inp); r.Events.Clear(); }   // 1.5 s: less than the walker's recover + cooldown, so no second ram
            float moved = (float)Math.Sqrt((m.X - sx) * (m.X - sx) + (m.Z - sz) * (m.Z - sz));
            Assert.That(moved, Is.InRange(HlTune.WalkerShove * 0.8f, HlTune.WalkerShove + 2.5f), "one ram, one shove");
            Assert.LessOrEqual(Math.Abs(m.Vx) + Math.Abs(m.Vz), 0.01f, "the mech is at rest after the shove");
            Assert.LessOrEqual(m.ShoveT, 0f);
        }

        // The GF-6 repro: wave 5 of a Liberation, a still god-mode mech in the zone for 100 s. Prints how far it went and how much of it was shoves.
        [Test, Explicit("measure: GF-6 drift")] public void Measure_Wave5_StillMech_100s()
        {
            foreach (int alert in new[] { 1, 3, 5 })
            foreach (bool god in new[] { true, false })
            foreach (bool fire in new[] { false, true })
            {
                var r = new Raid(RaidSpec.Liberation(alert), 77, 1);
                r.Dev.God = god;
                var m = r.Mechs[0];
                r.DevTeleport(m, r.LibX, r.LibZ, r.LibY);
                r.DevLibJump(5);
                float x0 = m.X, z0 = m.Z, shove = 0, rest = 0, downAt = -1; int shoves = 0;
                var inp = new PilotInput[1];
                for (int t = 0; t < 100 * 60 && r.State == RaidState.Playing; t++)
                {
                    if (fire)
                    {
                        Enemy best = null; float bd = 1e9f;
                        foreach (var e in r.Enemies) if (e.Alive && !e.Dropping) { float d = (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z); if (d < bd) { bd = d; best = e; } }
                        inp[0] = best != null ? PilotInput.Make(0, 0, best.X, best.Y + 2, best.Z, PilotInput.Fire) : default;
                    }
                    float bx = m.X, bz = m.Z, st = m.ShoveT;
                    r.Step(inp); r.Events.Clear();
                    float dd = (float)Math.Sqrt((m.X - bx) * (m.X - bx) + (m.Z - bz) * (m.Z - bz));
                    if (m.ShoveT > st + 0.01f) shoves++;
                    if (m.ShoveT > 0 || st > 0) shove += dd; else rest += dd;
                    if (m.Dead && downAt < 0) { downAt = t * Dt; break; }
                }
                float net = (float)Math.Sqrt((m.X - x0) * (m.X - x0) + (m.Z - z0) * (m.Z - z0));
                float edge = (float)Math.Sqrt((m.X - r.LibX) * (m.X - r.LibX) + (m.Z - r.LibZ) * (m.Z - r.LibZ)) - r.LibR;
                Console.WriteLine($"GF6 alert {alert} god {god} fire {fire}: net {net:F1} m (past the edge {edge:F1}); {shoves} shoves moved it {shove:F1} m, the stop after {rest:F1} m" + (downAt >= 0 ? $"; down at {downAt:F1} s" : ""));
            }
        }
    }
}
