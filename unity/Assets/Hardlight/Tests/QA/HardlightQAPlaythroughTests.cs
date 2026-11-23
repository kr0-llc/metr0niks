using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests.QA
{
    // The QA pass's headless runner (npm run qa). Plays each persona over N seeds and levels with no rendering and writes
    // one JSON per run to feedback/synthetic/qa/runs/. Reader agents read those files (tools/qa/README.md).
    //   HLQA_SEEDS=4,5,6   HLQA_LEVELS=1,3   HLQA_OUT=<folder>   (defaults below)
    [Category("Nightly")]   // test pyramid: autopilot playthroughs
    public class HardlightQAPlaythroughTests
    {
        // The Editor is already running, so env vars of the calling shell do not reach it: tools/qa/qa.mjs writes
        // tools/qa/.qa-config.json ({"seeds":[4,5,6],"levels":[1,3],"outDir":"..."}). HLQA_* env vars win when the Editor was started with them.
        [Serializable] class Cfg { public int[] seeds; public int[] levels; public string outDir; public string personas; }
        static Cfg LoadCfg()
        {
            try
            {
                var f = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "qa", ".qa-config.json"));
                return File.Exists(f) ? JsonUtility.FromJson<Cfg>(File.ReadAllText(f)) ?? new Cfg() : new Cfg();
            }
            catch (Exception) { return new Cfg(); }
        }

        static int[] Ints(string env, params int[] def)
        {
            var s = Environment.GetEnvironmentVariable(env);
            if (!string.IsNullOrWhiteSpace(s))
            {
                var l = new List<int>(); foreach (var p in s.Split(',')) if (int.TryParse(p.Trim(), out int v)) l.Add(v);
                if (l.Count > 0) return l.ToArray();
            }
            var c = LoadCfg(); var fromFile = env == "HLQA_SEEDS" ? c.seeds : c.levels;
            return fromFile != null && fromFile.Length > 0 ? fromFile : def;
        }

        static string OutDir()
        {
            var o = Environment.GetEnvironmentVariable("HLQA_OUT");
            if (string.IsNullOrWhiteSpace(o)) o = LoadCfg().outDir;
            if (!string.IsNullOrWhiteSpace(o)) return o;
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "feedback", "synthetic", "qa", "runs"));
        }

        [Test, Timeout(900000)]
        public void Playthrough([Values("rookie", "optimizer", "coop", "feel")] string persona, [Values(1, 3, 5)] int level)
        {
            if (Array.IndexOf(Ints("HLQA_LEVELS", 1, 3), level) < 0) Assert.Ignore("level not selected by HLQA_LEVELS");
            var only = Environment.GetEnvironmentVariable("HLQA_PERSONAS"); if (string.IsNullOrWhiteSpace(only)) only = LoadCfg().personas;   // e.g. "rookie,optimizer"; empty = all
            if (!string.IsNullOrWhiteSpace(only) && Array.IndexOf(only.Split(','), persona) < 0) Assert.Ignore("persona not selected by HLQA_PERSONAS");
            var who = QaRunner.Find(persona); var dir = OutDir();
            foreach (int seed in Ints("HLQA_SEEDS", 4, 5, 6))
            {
                var run = QaRunner.Run(who, seed, level);
                string path = QaRunner.Write(dir, run);
                string err = null, outcome = null;
                foreach (var kv in run) { if (kv.Key == "exception") err = kv.Value as string; if (kv.Key == "outcome") outcome = kv.Value as string; }
                Assert.IsNull(err, $"{persona} seed {seed} L{level}: {err}");
                Assert.AreNotEqual("timeout", outcome, $"{path}: the raid did not end in {QaRunner.MaxSeconds} s");
                if (who.VerifyReplay) foreach (var kv in run) if (kv.Key == "replayHashMatch") Assert.IsTrue((bool)kv.Value, $"{persona} seed {seed} L{level}: the replay hash differs");
            }
        }

        // ---- the harness itself

        [Test]
        public void ARun_IsDeterministic_SamePersonaAndSeedGiveTheSameHash()
        {
            string Hash(JObj o) { foreach (var kv in o) if (kv.Key == "stateHash") return (string)kv.Value; return null; }
            var a = QaRunner.Run(QaRunner.Find("feel"), 4, 1, 60); var b = QaRunner.Run(QaRunner.Find("feel"), 4, 1, 60);
            Assert.IsNotNull(Hash(a)); Assert.AreEqual(Hash(a), Hash(b));
        }

        [Test]
        public void TheJson_HasTheFieldsTheReaderPromptsRelyOn()
        {
            var text = QaJson.Write(QaRunner.Run(QaRunner.Find("rookie"), 4, 1, 60));
            foreach (var key in new[] { "\"persona\"", "\"outcome\"", "\"timeToFirstContactSec\"", "\"longestQuietGapSec\"", "\"deaths\"", "\"damageTakenBySource\"", "\"kills\"", "\"ring\"",
                "\"scrap\"", "\"pods\"", "\"bandwidth\"", "\"powers\"", "\"heatLockouts\"", "\"waves\"", "\"events\"", "\"feelTiming\"", "\"exception\"" })
                StringAssert.Contains(key, text);
        }

        // The end-state dump (2026-11-16, the coop 3 timeout): a recorder that saw one scripted step reports every pilot's place and the last events. No policy runs.
        [Test]
        public void TheJson_HasAnEndStateWithEveryPilotAndTheLastEvents()
        {
            var r = new Raid(4, 2, true, HlTune.Seed, HlTune.MechSpeed, null, 1, null); var rec = new QaRecorder(2);
            var idle = new PilotInput[2]; rec.Before(r, idle); r.Step(idle); rec.After(r, idle);
            var text = QaJson.Write(rec.Finish(r, 0f));
            foreach (var key in new[] { "\"endState\"", "\"phase\"", "\"pilots\"", "\"distToTerminal\"", "\"inReach\"", "\"inZone\"", "\"dead\"", "\"lastEvents\"" }) StringAssert.Contains(key, text);
        }

        [Test]
        public void Rookie_StandsStillForTheFirstTenSeconds()
        {
            var r = new Raid(4, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 1, null);
            var p = new RookiePolicy(0, 4); float x0 = r.Mechs[0].X, z0 = r.Mechs[0].Z;
            for (int t = 0; t < RookiePolicy.StandStillTicks - 1; t++) { var i = p.Next(r); Assert.AreEqual(0, i.MoveX); Assert.AreEqual(0, i.MoveZ); Assert.AreEqual(0, i.Buttons); r.Step(new[] { i }); }
            Assert.AreEqual(x0, r.Mechs[0].X, 0.5f); Assert.AreEqual(z0, r.Mechs[0].Z, 0.5f);
        }

        [Test]
        public void Rookie_NeverCastsAPower()
        {
            var r = new Raid(4, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 1, null); var p = new RookiePolicy(0, 4);
            for (int t = 0; t < 60 * 60; t++) { r.Mechs[0].Bw.Value = 100f; var i = p.Next(r); Assert.AreEqual(0, i.Power); r.Step(new[] { i }); r.Events.Clear(); }
        }

        [Test]
        public void Optimizer_SpendsBandwidth_WhenItIsFullAndTheFightIsOn()
        {
            var r = new Raid(4, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 1, null); var p = new OptimizerPolicy(0, true); int casts = 0;
            for (int t = 0; t < 60 * 120 && r.State == RaidState.Playing; t++)
            {
                if (t % 60 == 0) r.Mechs[0].Bw.Value = 100f;
                r.Step(new[] { p.Next(r) });
                foreach (var e in r.Events) if (e.Type == HlEv.PowerCast) casts++;
                r.Events.Clear();
            }
            Assert.That(casts, Is.GreaterThan(0));
        }

        [Test]
        public void Optimizer_TriesFourBuilds_AndEachIsBuyableFromTheEntryBank()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 4; seed++)
            {
                var c = new Campaign(CampaignSave.NewCampaign(1)); c.Save.Bank = QaRunner.EntryBank(3);
                new OptimizerPersona().Garage(c, 0, seed);
                Assert.That(c.Save.Owned.Count, Is.GreaterThan(4), $"seed {seed} bought nothing");
                seen.Add(string.Join(",", c.Save.Fitted));
            }
            Assert.That(seen.Count, Is.GreaterThan(1));
        }

        [Test]
        public void DropOut_LeavesTheMechIdleAfterTheTick()
        {
            var r = new Raid(4, 2, true, HlTune.Seed, HlTune.MechSpeed, null, 1, null); var p = new DropOutPolicy(new AutopilotPolicy(1), 1, 10);
            for (int t = 0; t < 30; t++) r.Step(new[] { default(PilotInput), p.Next(r) });
            var late = p.Next(r); Assert.AreEqual(0, late.Buttons); Assert.AreEqual(0, late.MoveX);
        }

        [Test]
        public void Coop_ReplayHashMatches_OnTheRunnerPath()
        {
            var run = QaRunner.Run(QaRunner.Find("coop"), 4, 1, 120);
            bool found = false; foreach (var kv in run) if (kv.Key == "replayHashMatch") { found = true; Assert.IsTrue((bool)kv.Value); }
            Assert.IsTrue(found);
        }
    }
}
