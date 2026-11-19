using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Investigation, not a rule (GDD-D142): the plain autopilot over level-1 solo seeds with the Riot Captain's kit on and off: outcomes, the
    // wave each raid ended on, and the damage the mech took by source (MechHit B: 0 orbs and bolts, 1 rams, 4 spear, 5 wall slam, 6 surge slam).
    // Run: unity command test run --mode EditMode --filter HardlightEliteKitMeasure (Explicit).
    public class HardlightEliteKitMeasure
    {
        const int Hz = (int)FixedClock.Hz;

        static string Row(bool kit, int seeds, int level)
        {
            int extracted = 0; var sb = new StringBuilder(); var dmg = new float[8]; float bolts = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var rules = RulesProfile.Default.With(p => p.EliteKit = kit);
                var r = new Raid(seed, 1, true, HlTune.Seed, null, null, level, null, rules); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
                bool prompt = false;
                for (int t = 0; t < 40 * 60 * Hz && r.State == RaidState.Playing && !prompt; t++)
                {
                    inp[0] = ap.Next(r); r.Step(inp);
                    foreach (var e in r.Events)
                        if (e.Type == HlEv.MechHit && e.B >= 0 && e.B < dmg.Length) dmg[e.B] += e.V;
                    r.Events.Clear();
                    if (r.Phase == ExtractPhase.Choose) prompt = true;
                }
                if (prompt) extracted++;
                sb.Append($" {seed}:{(prompt ? "X" : r.State.ToString()[0].ToString())}w{r.Wave}");
            }
            return $"kit {(kit ? "on " : "off")} L{level}: {extracted}/{seeds} reach the prompt;{sb}\n  dmg orbs+bolts {dmg[0]:0} rams {dmg[1]:0} collapse {dmg[2]:0} drop {dmg[3]:0} spear {dmg[4]:0} slam {dmg[5]:0} surge {dmg[6]:0}\n";
        }

        [Test, Explicit]
        public void Level1Solo_KitOnVsOff()
        {
            Assert.Pass("\n" + Row(false, 16, 1) + Row(true, 16, 1));
        }
    }
}
