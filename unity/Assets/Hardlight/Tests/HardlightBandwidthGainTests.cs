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

        static Raid OneMech() => new Raid(HlTune.Seed, 1, false);

        [Test] public void TheGain_IsTheSameForAMovingAndAStillMech()
        {
            // D97 has no Bandwidth part: a Still mech and a walking mech on the same seed earn the same from the same Perfect and the same kill
            var still = OneMech(); var moving = OneMech();
            for (int t = 0; t < 240; t++)
            {
                var a = still.Mechs[0]; var b = moving.Mechs[0];
                Raid.Forward(a.Aim, out float fx, out float fz);
                still.Step(new[] { PilotInput.Make(0, 0, a.X + fx * 40, a.Y + HlTune.EyeHeight, a.Z + fz * 40, 0) });
                float yaw = t * 0.005f;   // it walks a wide arc, so a wall ahead on the hand-made map never stops it (and a stopped mech would be Still)
                float gx = (float)System.Math.Sin(yaw), gz = (float)System.Math.Cos(yaw);
                moving.Step(new[] { PilotInput.Make(0, 1, b.X + gx * 40, b.Y + HlTune.EyeHeight, b.Z + gz * 40, 0) });
            }
            Assert.IsTrue(still.Mechs[0].Still, "the idle mech is Still"); Assert.IsFalse(moving.Mechs[0].Still, "the walking mech is not");
            float s0 = still.Mechs[0].Bw.Value, m0 = moving.Mechs[0].Bw.Value;
            still.perfectPays(still.Mechs[0], true, true); moving.perfectPays(moving.Mechs[0], true, true);
            Assert.AreEqual(HlTune.BwPerfect, still.Mechs[0].Bw.Value - s0, 1e-4f);
            Assert.AreEqual(still.Mechs[0].Bw.Value - s0, moving.Mechs[0].Bw.Value - m0, 1e-4f, "same Perfect, same gain, still or moving");
            float k = Raid.KillBandwidth(EnemyKind.Walker);
            still.Mechs[0].Bw.Add(k); moving.Mechs[0].Bw.Add(k);
            Assert.AreEqual(still.Mechs[0].Bw.Value - s0, moving.Mechs[0].Bw.Value - m0, 1e-4f, "and the same walker kill");
        }

        [Test] public void ThePowerIds_AreSaved_SoTraceKeepsThree()
        {
            Assert.AreEqual(1, (int)Power.Blackout); Assert.AreEqual(3, (int)Power.Trace, "was Ping; saved hands and the hash depend on it");
            Assert.AreEqual(4, (int)Power.Decoy); Assert.AreEqual(5, (int)Power.Supply);
        }

        [Test] public void TheOverflow_IsStillWasted()
        {
            var b = new Bandwidth { Value = 95f };
            Assert.AreEqual(5f, b.Add(HlTune.BwPerfect), 1e-4f); Assert.AreEqual(HlTune.BandwidthMax, b.Value);
        }

        static readonly string[] Scanned = { "Runtime/Ui", "Runtime/Garage", "Runtime/Feel", "Runtime/HlHud.cs", "Runtime/NetsightView.cs", "Runtime/Flags", "Runtime/FirstRaidTip.cs", "Runtime/TipNudges.cs", "Dev/DevConsole.cs" };
        // The only places "Ping" may appear in player text: the middle-click marker, by exact phrase.
        static readonly string[] MarkerPhrases = { "<b>MIDDLE</b> ping", "PING  ·  middle click", "Middle click drops a Ping", "Ping (middle mouse)" };   // the last: PlayerWords.Ping (UI build S3)

        // True when a player string names the R ability "Ping" or the marker "Flag". Object and clip names ("hl ", "flag ", "ping ") are not player text.
        internal static bool IsBad(string s)
        {
            if (Regex.IsMatch(s, @"^[a-z]+(\.[a-z0-9_]+)+$")) return false;   // a Loc key ("pw.ping"), not player text: the words live in the language file
            if (s.StartsWith("hl ") || s.StartsWith("flag ") || s.StartsWith("ping ") || s == "flag" || s == "ping" || s.Contains("\\\"") || Regex.IsMatch(s, @"(?i)\bms\b")) return false;
            foreach (var ph in MarkerPhrases) s = s.Replace(ph, "");
            return Regex.IsMatch(s, @"(?i)\bflags?\b") || Regex.IsMatch(s, @"(?i)\bping(ed|s)?\b");
        }

        // Cut a trailing // comment, but not a // inside a string literal.
        internal static string StripComment(string line)
        {
            bool q = false;
            for (int i = 0; i < line.Length - 1; i++)
            {
                if (line[i] == '\\' && q) { i++; continue; }
                if (line[i] == '"') q = !q;
                else if (!q && line[i] == '/' && line[i + 1] == '/') return line.Substring(0, i);
            }
            return line;
        }

        [Test] public void TheStringScan_FailsOnAPlantedPing_AndPassesTheRealPhrases()
        {
            Assert.IsTrue(IsBad("R: Ping")); Assert.IsTrue(IsBad("R Ping marker")); Assert.IsTrue(IsBad("Ping: middle of the screen")); Assert.IsTrue(IsBad("FLAG  ·  middle click"));
            Assert.IsFalse(IsBad("Trace")); Assert.IsFalse(IsBad("<b>R</b> trace      <b>MIDDLE</b> ping      <b>TAB</b> closes")); Assert.IsFalse(IsBad("PING  ·  middle click")); Assert.IsFalse(IsBad("32 ms"));
            Assert.AreEqual("x = \"http://y\" ", StripComment("x = \"http://y\" // note"));
            Assert.IsTrue(IsBad(Regex.Match("a = \"R Ping\"; // note", "\"((?:[^\"\\\\]|\\\\.)*)\"").Groups[1].Value));
        }

        [Test] public void NoPlayerString_NamesTheRAbilityPing_OrTheMarkerFlag()
        {
            var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            var bad = new System.Collections.Generic.List<string>();
            foreach (var rel in Scanned)
            {
                string path = Path.Combine(Application.dataPath, "Hardlight", rel);
                Assert.IsTrue(Directory.Exists(path) || File.Exists(path), rel + " exists");
                var files = Directory.Exists(path) ? Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories) : new[] { path };
                foreach (var f in files)
                {
                    if (f.Replace('\\', '/').Contains("/Tests/")) continue;
                    foreach (var line in File.ReadAllLines(f))
                        foreach (Match m in lit.Matches(StripComment(line)))
                            if (IsBad(m.Groups[1].Value)) bad.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
