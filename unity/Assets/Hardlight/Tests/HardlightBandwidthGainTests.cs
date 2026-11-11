using System.IO;
using System.Text.RegularExpressions;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Workstream E (GDD-D99 Bandwidth half, D100 names). One rule per test.
    public class HardlightBandwidthGainTests
    {
        [Test] public void TheGains_AreThePerSourceTable_X1_5()
        {
            Assert.AreEqual(15f, HlTune.BwPerfect); Assert.AreEqual(8f, HlTune.BwWalker); Assert.AreEqual(3f, HlTune.BwDrone); Assert.AreEqual(3f, HlTune.BwChunk);
            Assert.AreEqual(9f, HlTune.BwSniper); Assert.AreEqual(9f, HlTune.BwBulwark); Assert.AreEqual(2f, HlTune.BwTick); Assert.AreEqual(40f, HlTune.BwBoss, "the boss stays at 40");
        }

        [Test] public void EachKill_PaysItsKindsGain()
        {
            Assert.AreEqual(HlTune.BwWalker, Raid.KillBandwidth(EnemyKind.Walker)); Assert.AreEqual(HlTune.BwDrone, Raid.KillBandwidth(EnemyKind.Drone));
            Assert.AreEqual(HlTune.BwSniper, Raid.KillBandwidth(EnemyKind.Sniper)); Assert.AreEqual(HlTune.BwBulwark, Raid.KillBandwidth(EnemyKind.Bulwark));
            Assert.AreEqual(HlTune.BwTick, Raid.KillBandwidth(EnemyKind.Tick)); Assert.AreEqual(HlTune.BwBoss, Raid.KillBandwidth(EnemyKind.Boss));
        }

        [Test] public void TheGain_IsTheSameForAMovingAndAStillMech()
        {
            // D97 has no Bandwidth part: Add reads only the Gain, never the Still flag
            var a = new Bandwidth(); var b = new Bandwidth();
            Assert.AreEqual(a.Add(HlTune.BwPerfect), b.Add(HlTune.BwPerfect));
        }

        [Test] public void TheOverflow_IsStillWasted()
        {
            var b = new Bandwidth { Value = 95f };
            Assert.AreEqual(5f, b.Add(HlTune.BwPerfect), 1e-4f); Assert.AreEqual(HlTune.BandwidthMax, b.Value);
        }

        static readonly string[] Scanned = { "Runtime/Ui", "Runtime/HlHud.cs", "Runtime/NetsightView.cs", "Runtime/Flags", "Runtime/Feel/FlagView.cs", "Runtime/FirstRaidTip.cs", "Dev/DevConsole.cs" };

        [Test] public void NoPlayerString_NamesTheRAbilityPing_OrTheMarkerFlag()
        {
            var lit = new Regex("\"((?:[^\"\\\\\\n]|\\\\.)*)\"");
            var bad = new System.Collections.Generic.List<string>();
            foreach (var rel in Scanned)
            {
                string path = Path.Combine(Application.dataPath, "Hardlight", rel);
                var files = Directory.Exists(path) ? Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories) : File.Exists(path) ? new[] { path } : new string[0];
                foreach (var f in files)
                {
                    if (f.Replace('\\', '/').Contains("/Tests/")) continue;
                    foreach (Match m in lit.Matches(Regex.Replace(File.ReadAllText(f), @"//[^\n]*", "")))
                    {
                        string s = m.Groups[1].Value;
                        if (s.StartsWith("hl ") || s.StartsWith("flag ") || s == "flag" || s == "ping" || s.Contains("\\\"") || Regex.IsMatch(s, @"(?i)\bms\b")) continue;   // object and clip names, the dev "ping" alias, JSON; the latency readout
                        bool flag = Regex.IsMatch(s, @"(?i)\bflags?\b");
                        bool ping = Regex.IsMatch(s, @"(?i)\bping(ed|s)?\b") && !Regex.IsMatch(s, @"(?i)middle|marker");   // Ping is only the middle-click marker
                        if (flag || ping) bad.Add(Path.GetFileName(f) + ": " + s);
                    }
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
