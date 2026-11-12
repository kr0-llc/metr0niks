using System.IO;
using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests.QA
{
    // G's verifier measure: two autopilot pilots (the coop persona's builds, no drop-out) through full raids; one JSON line per raid
    // in tuning-runs/<HLG_OUT or 2026-11-12-g-loopback.jsonl>. Seeds 4..7 at levels 1 and 3.
    public class HardlightCoopLoopMeasure
    {
        [Test, Explicit("a measure for the G verification, a few minutes"), Timeout(1800000)]
        public void CoopRaids_DeathsRevivesTandems()
        {
            var persona = QaRunner.Find("coop");
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tuning-runs", "2026-11-12-g-loopback.jsonl"));
            var sb = new StringBuilder();
            foreach (int level in new[] { 1, 3 })
                foreach (int seed in new[] { 4, 5, 6, 7 })
                {
                    const int np = 2;
                    var camps = new Campaign[np]; var loadouts = new Loadout[np]; var pilots = new IQaPolicy[np];
                    for (int i = 0; i < np; i++)
                    {
                        var save = CampaignSave.NewCampaign(seed * 10 + i); save.Level = level; save.Highest = level; save.Bank = QaRunner.EntryBank(level);
                        camps[i] = new Campaign(save); persona.Garage(camps[i], i, seed);
                        loadouts[i] = camps[i].ToLoadout();
                        pilots[i] = i == 0 ? new OptimizerPolicy(0, false) : new OptimizerPolicy(1, true);
                    }
                    var plan = camps[0].PlanFor(seed);
                    foreach (var c in camps) c.BeginRaid(seed);
                    var raid = new Raid(seed, np, true, HlTune.Seed, HlTune.MechSpeed, loadouts, level, plan);
                    var inp = new PilotInput[np];
                    int deaths = 0, revived = 0, short_ = 0, tandem = 0, cap = (int)(QaRunner.MaxSeconds * FixedClock.Hz);
                    while (raid.State == RaidState.Playing && raid.Tick < cap)
                    {
                        for (int i = 0; i < np; i++) inp[i] = pilots[i].Next(raid);
                        raid.Step(inp);
                        foreach (var e in raid.Events)
                            switch (e.Type) { case HlEv.MechDead: deaths++; break; case HlEv.Revived: revived++; break; case HlEv.ReviveShort: short_++; break; case HlEv.Tandem: tandem++; break; }
                        raid.Events.Clear();
                    }
                    int st = 0; for (int i = 0; i < np; i++) st += raid.Stats.Total(i).Tandems;
                    sb.Append($"{{\"run\":\"g-loopback\",\"seed\":{seed},\"level\":{level},\"seconds\":{raid.Tick / (float)FixedClock.Hz:F0},\"deaths\":{deaths},\"revives\":{revived},\"reviveShort\":{short_},\"tandems\":{tandem},\"tandemsStats\":{st},\"outcome\":\"{raid.State}\"}}\n");
                }
            File.WriteAllText(path, sb.ToString());
            TestContext.Out.WriteLine(sb.ToString());
        }
    }
}
