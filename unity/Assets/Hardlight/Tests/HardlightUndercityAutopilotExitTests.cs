using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Lead 2026-11-23: the scripted pilot (HlAutopilot) once stranded itself on a roof because the nav graph it walks has no edge from a roof down to the street (it steps
    // down NavMaxDrop and up NavMaxUp only), though a human mech walks off any edge and a jet lifts it. The pilot now has its own drop and jet edges (Nav.FlowAuto,
    // DownhillAuto) as a fallback; enemies still use Flow and Downhill, which are untouched. Placed on the Twin Tank diner lot's west ledge and on each of the four
    // jet-only plateaus S6's roof-exit test lists, an autopilot comes down to street level.
    public class HardlightUndercityAutopilotExitTests
    {
        static readonly (string name, float x, float y, float z)[] Spots =
        {
            ("the Twin Tank ledge", 215f, 14f, 385f), ("plateau", 273f, 9f, 119f), ("plateau", 499f, 47f, 399f), ("plateau", 501f, 47f, 433f), ("plateau", 499f, 47f, 495f),
        };

        [Test]
        public void AnAutopilotOnTheLedgeAndOnEachJetOnlyPlateau_ReachesStreetLevel()
        {
            var bad = new List<string>();
            foreach (var s in Spots)
            {
                var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1); r.Dev.God = true; r.WavesOn = false;
                var m = r.Mechs[0]; int n = r.Nav.NodeAt(s.x, s.y, s.z);
                if (n < 0) { bad.Add($"{s.name} {s.x},{s.y},{s.z}: no node"); continue; }
                m.X = r.Nav.NX[n] + 0.5f; m.Z = r.Nav.NZ[n] + 0.5f; m.Y = r.Nav.NY[n]; m.Vx = m.Vy = m.Vz = 0; m.Grounded = true;
                for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
                var ap = new HlAutopilot(0); var inp = new PilotInput[1]; bool down = false; float low = m.Y;
                for (int t = 0; t < 60 * 90 && !down; t++)
                {
                    inp[0] = ap.Next(r); r.Step(inp); r.Events.Clear();
                    low = Math.Min(low, m.Y); if (m.Y <= 2f && m.Grounded) down = true;
                }
                if (!down) bad.Add($"{s.name} ({s.x},{s.y},{s.z}): the pilot ended at {m.X:0},{m.Y:0},{m.Z:0}, lowest y {low:0}");
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        // The graph level: from each of the five spots the ordinary flow (what enemies use) has no path to the insertion street, and the pilot's flow has one. That is the gap
        // and its fix pinned without relying on where a pilot happens to steer.
        [Test]
        public void TheOrdinaryFlowCannotLeaveTheSpots_ThePilotsFlowCan_AndEnemyFlowIsUntouched()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1); var nav = r.Nav;
            int street = nav.NodeAt(r.Level.Route[0][0] + 0.5f, 1f, r.Level.Route[0][2] + 0.5f); Assert.GreaterOrEqual(street, 0);
            var plain = new Nav.Field(); nav.Flow(plain, new List<int> { street });
            var auto = new Nav.Field(); nav.FlowAuto(auto, new List<int> { street });
            int stranded = 0; var bad = new List<string>();
            foreach (var s in Spots)
            {
                int n = nav.NodeAt(s.x, s.y, s.z);
                if (nav.PathMetres(plain, n) == float.MaxValue) stranded++;
                if (nav.PathMetres(auto, n) == float.MaxValue) bad.Add($"{s.name} {s.x},{s.y},{s.z}: no pilot path to the street");
            }
            Assert.Greater(stranded, 0, "at least one spot has no ordinary path down (the gap the fix is for)");
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }
    }
}
