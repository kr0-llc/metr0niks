using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Evidence for "a solo raid hashes the same before wave 5 whatever the generator does" (reviewer round 1, item 4): the state hash every 60 ticks of a long autopilot raid
    // on districts 4 and 42, up to the wave-4 clear. Run it on two commits and diff the lines. Explicit: a measure, not a rule.
    public class HardlightHashTraceMeasure
    {
        [Test, Explicit("a measure: run by name on two builds and diff the message")]
        public void HashTrace_Districts4And42_UpToTheWaveFourClear()
        {
            var sb = new StringBuilder();
            foreach (int s in new[] { 4, 42 })
            {
                var r = new Raid(s, 1, true, s); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
                for (int t = 1; t <= 30000 && r.State == RaidState.Playing && r.Phase == ExtractPhase.Waves; t++)
                {
                    inp[0] = ap.Next(r); r.Step(inp); r.Events.Clear();
                    if (t % 60 == 0) sb.Append($"d{s} {t} w{r.Wave} {r.StateHash()}\n");
                }
                sb.Append($"d{s} end tick {r.Tick} wave {r.Wave} phase {r.Phase} state {r.State} hash {r.StateHash()}\n");
            }
            Assert.Pass(sb.ToString());
        }
    }
}
