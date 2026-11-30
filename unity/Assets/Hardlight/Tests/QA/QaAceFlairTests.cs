using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // The ace's skills layer (QaFlair.cs): a fast Nightly check that it jumps, dashes, heavies, scores a Perfect, fires on the move and casts; the
    // before/after against the old ace (PT_OLDACE); and the campaign run with garage visits (QaCampaignRun.cs).
    //   npm run simtest -- --class QaAceFlairTests                                   # AceShowsItsSkills (Nightly, a class run names it)
    //   npm run simtest -- --class QaAceFlairTests -- --filter "Name=AceBeforeAfter"  # [Explicit] tests run only when a filter names them
    //   HLQA_SEEDS=4,5 npm run simtest -- --class QaAceFlairTests -- --filter "Name=CampaignAce"
    [Category("Nightly")]
    public class QaAceFlairTests
    {
        public static string OutDir => Environment.GetEnvironmentVariable("HLQA_OUT") ?? Environment.GetEnvironmentVariable("PT_OUT")
            ?? Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "feedback", "synthetic", "qa", "runs", "ace"));   // tests/qa/qa-report-check.mjs reads every runs/*.json as a run file, so these go one folder down; the run's working folder is unity/ (sim tier and Editor)

        public static object Find(JObj o, params string[] path)
        {
            object cur = o;
            foreach (var k in path)
            {
                var j = cur as JObj; if (j == null) return null; object nxt = null;
                foreach (var kv in j) if (kv.Key == k) { nxt = kv.Value; break; }
                cur = nxt;
            }
            return cur;
        }
        static double Num(JObj o, params string[] path) { var v = Find(o, path); return v == null ? 0 : Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture); }

        static JObj PlayOne(int seed, int level, float cap, bool off)
        {
            bool was = QaFlair.Off; QaFlair.Off = off;
            try
            {
                var r = new Raid(seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { QaOpRun.LoadoutFor(QaStyle.Ace, seed, level) }, level);
                return QaOpRun.Play(r, QaStyle.Ace, seed, cap);
            }
            finally { QaFlair.Off = was; }
        }

        // The numbers a before/after reads, off one QaOpRun.Play result.
        static JObj Skills(JObj run)
        {
            return new JObj().Put("outcome", Find(run, "outcome")).Put("seconds", Num(run, "seconds")).Put("kills", Num(run, "kills")).Put("armourLostPerMin", Num(run, "armourLostPerMin"))
                .Put("jets", Num(run, "tally", "jetsTotal")).Put("jetsByReason", Find(run, "tally", "jets"))
                .Put("dashes", Num(run, "tally", "dashesTotal")).Put("dashesByReason", Find(run, "tally", "dashes"))
                .Put("heavyPresses", Num(run, "tally", "heavyPresses")).Put("perfect", Num(run, "flair", "perfect")).Put("good", Num(run, "flair", "good")).Put("miss", Num(run, "flair", "miss"))
                .Put("peakCombo", Num(run, "tally", "peakCombo")).Put("secondsComboX2Plus", Num(run, "flair", "secondsComboX2Plus")).Put("secondsComboX4", Num(run, "flair", "secondsComboX4"))
                .Put("secondsFiringWhileMoving", Num(run, "flair", "secondsFiringWhileMoving")).Put("secondsMoving", Num(run, "flair", "secondsMoving"))
                .Put("casts", Find(run, "tally", "casts")).Put("castsTotal", Num(run, "tally", "castsTotal")).Put("traceR", Num(run, "tally", "traceR")).Put("qPresses", Num(run, "flair", "qPresses"))
                .Put("exception", Find(run, "exception"));
        }

        [Test, Timeout(1200000)]
        public void AceShowsItsSkills()
        {
            var run = PlayOne(4, 1, 150f, false);
            Assert.IsNull(Find(run, "exception"), "the run threw");
            var s = Skills(run);
            TestContext.Out.WriteLine(QaJson.Write(s));
            Assert.Greater(Num(s, "jets"), 0, "jets");
            double nonDodge = 0; var d = Find(s, "dashesByReason") as JObj; if (d != null) foreach (var kv in d) if (kv.Key != "dodge") nonDodge += Convert.ToDouble(kv.Value);
            Assert.Greater(nonDodge, 0, "dashes that are not telegraph dodges (gapclose, strafe, shake)");
            Assert.Greater(Num(s, "heavyPresses"), 0, "heavy presses");
            Assert.GreaterOrEqual(Num(s, "perfect"), 1, "a Perfect");
            Assert.Greater(Num(s, "secondsFiringWhileMoving"), 10, "seconds firing while moving");
            Assert.GreaterOrEqual(Num(s, "castsTotal") + Num(s, "traceR"), 1, "a Netsight cast or Trace");
        }

        // The same short Uplink raids (seeds 4 and 5, level 1, 240 s) with the old ace (QaFlair.Off) and the new.
        [Test, Explicit, Timeout(3000000)]
        public void AceBeforeAfter()
        {
            var rows = new List<object>();
            foreach (int seed in new[] { 4, 5 })
            {
                var old = PlayOne(seed, 1, 240f, true); var now = PlayOne(seed, 1, 240f, false);
                Assert.IsNull(Find(old, "exception"), "old ace threw"); Assert.IsNull(Find(now, "exception"), "new ace threw");
                rows.Add(new JObj().Put("seed", seed).Put("level", 1).Put("capSec", 240).Put("old", Skills(old)).Put("new", Skills(now)));
            }
            var o = new JObj().Put("what", "the ace on the same Uplink raids, QaFlair.Off (PT_OLDACE=1: today's ace) against the skills layer").Put("runs", rows);
            Directory.CreateDirectory(OutDir); File.WriteAllText(Path.Combine(OutDir, "ace-before-after.json"), QaJson.Write(o));
            TestContext.Out.WriteLine(QaJson.Write(o));
        }

        // The ace through a campaign with garage visits (QaCampaignRun): one JSON per seed.
        [Test, Explicit, Timeout(6000000)]
        public void CampaignAce()
        {
            var seeds = new List<int>(); foreach (var t in (Environment.GetEnvironmentVariable("HLQA_SEEDS") ?? "4").Split(',')) if (int.TryParse(t.Trim(), out int v)) seeds.Add(v);
            foreach (int seed in seeds)
            {
                var run = QaCampaignRun.Run(seed);
                Directory.CreateDirectory(OutDir); File.WriteAllText(Path.Combine(OutDir, $"campaign-ace-{seed}.json"), QaJson.Write(run));
                Assert.IsNull(Find(run, "exception"), "campaign seed " + seed + " threw: " + Find(run, "exception"));
            }
        }
    }
}
