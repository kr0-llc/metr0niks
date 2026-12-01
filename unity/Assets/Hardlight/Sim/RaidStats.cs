using System.Collections.Generic;

namespace Hardlight.Sim
{
    // One player's record for one wave (M2 plan, the report).
    public sealed class WaveStats
    {
        public int KillsDrone, KillsWalker, KillsLight, KillsHeavy, KillsCollapse, KillsKnock;
        public float Dealt, Taken;
        public int Perfect, Good, Miss, BestCombo = 1;
        public int Chunks, Spans, PodsTaken, PodsStolen, Overheats;
        public int Blocks;                                  // blocks this pilot's damage shot out of chunks (Wrecking crew; sim.js stats.voxels)
        public int ScrapKills, ScrapCollapse, ScrapPay;   // ScrapPay: a mission's pay (the Convoy's checkpoint pay, the Liberation bounty)
        public int Propaganda, ScrapPropaganda;            // GDD-D135: State boards this pilot tore down (every one) and the scrap Dao paid for them (capped)
        public int ReviveSpent, Revives, Tandems;          // co-op (G): scrap this pilot paid to revive the partner and how many times; Tandem chains this pilot landed
        public int Vaults, ScrapVault;                     // GDD-D166: State vaults this pilot cracked, and vault cubes this pilot picked up
        public float Time;
        public int Kills => KillsDrone + KillsWalker;
    }

    // Per player per wave stats, sent out with WaveCleared and the end event (read by the report).
    public sealed class RaidStats
    {
        public readonly List<WaveStats>[] Players;
        public const byte SrcKill = 0, SrcCollapse = 1, SrcVault = 2;   // SrcVault: GDD-D166, a vault's stash

        public RaidStats(int players)
        {
            Players = new List<WaveStats>[players];
            for (int i = 0; i < players; i++) Players[i] = new List<WaveStats>();
        }

        // The record for player p in wave w (0 = before wave 1 counts as wave 1).
        public WaveStats At(int p, int wave)
        {
            if (p < 0 || p >= Players.Length) p = 0;
            var l = Players[p]; int i = System.Math.Max(0, wave - 1);
            while (l.Count <= i) l.Add(new WaveStats());
            return l[i];
        }

        public WaveStats Total(int p)
        {
            var t = new WaveStats();
            foreach (var w in Players[p])
            {
                t.KillsDrone += w.KillsDrone; t.KillsWalker += w.KillsWalker; t.KillsLight += w.KillsLight; t.KillsHeavy += w.KillsHeavy;
                t.KillsCollapse += w.KillsCollapse; t.KillsKnock += w.KillsKnock; t.Dealt += w.Dealt; t.Taken += w.Taken;
                t.Perfect += w.Perfect; t.Good += w.Good; t.Miss += w.Miss; if (w.BestCombo > t.BestCombo) t.BestCombo = w.BestCombo;
                t.Chunks += w.Chunks; t.Blocks += w.Blocks; t.Spans += w.Spans; t.PodsTaken += w.PodsTaken; t.PodsStolen += w.PodsStolen; t.Overheats += w.Overheats;
                t.ScrapKills += w.ScrapKills; t.ScrapCollapse += w.ScrapCollapse; t.ScrapPay += w.ScrapPay; t.Time += w.Time;
                t.Propaganda += w.Propaganda; t.ScrapPropaganda += w.ScrapPropaganda;
                t.ReviveSpent += w.ReviveSpent; t.Revives += w.Revives; t.Tandems += w.Tandems;
                t.Vaults += w.Vaults; t.ScrapVault += w.ScrapVault;
            }
            return t;
        }
    }
}
