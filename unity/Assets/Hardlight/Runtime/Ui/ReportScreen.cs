using System.Text;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The report (M2 plan): this raid's scrap counting up into the bank (display only: the bank is already on disk),
    // skippable and under 6 s; the contract done or failed with its progress; the condition; a per-wave table; highlights;
    // and "affordable now" for parts the new bank can buy. A death says "Climb lost: 4 to 1".
    public sealed class ReportScreen : MonoBehaviour
    {
        HlGame game; Text title, sub, bank, contract, highlights, afford, seed, codeText; Button cont;
        readonly Text[] cols = new Text[7];
        float t; int from, to; bool counting;
        public GameObject Default => cont.gameObject;
        public const float CountTime = 3.5f;
        public int ShownBank { get; private set; }

        public static ReportScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlReport", 30); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<ReportScreen>(); s.game = g; s.Build(); return s;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "Report");
            HlUi.Img(root, "Shade", null, new Color(0.06f, 0.05f, 0.13f, 0.6f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, new Vector2(0, 10), new Vector2(1500, 920), new Vector2(0.5f, 0.5f)).rectTransform;
            var click = card.gameObject.AddComponent<Button>(); click.onClick.AddListener(Skip); card.GetComponent<Image>().raycastTarget = true;
            title = HlUi.Label(card, "", 96, PInk.Cyan, new Vector2(0, 380), new Vector2(1400, 110), TextAnchor.MiddleCenter, true, 4f);
            sub = HlUi.Label(card, "", 38, HlUi.Ink0, new Vector2(0, 300), new Vector2(1400, 50));
            bank = HlUi.Label(card, "", 64, HlUi.Ink0, new Vector2(0, 225), new Vector2(1400, 80), TextAnchor.MiddleCenter, true);
            contract = HlUi.Label(card, "", 32, HlUi.Ink0, new Vector2(-350, 120), new Vector2(700, 110), TextAnchor.UpperLeft);
            highlights = HlUi.Label(card, "", 30, HlUi.Ink0, new Vector2(370, 120), new Vector2(660, 110), TextAnchor.UpperLeft);
            for (int i = 0; i < cols.Length; i++) cols[i] = HlUi.Label(card, "", 28, HlUi.Ink0, new Vector2(-540 + i * 180, -110), new Vector2(170, 330), TextAnchor.UpperCenter);
            // top-anchored under the table and capped to two lines, so it can never run under the button
            afford = HlUi.Label(card, "", 28, PInk.Pink, new Vector2(0, -312), new Vector2(1400, 64), TextAnchor.UpperCenter);
            seed = HlUi.Label(card, "", 30, HlUi.Ink0, new Vector2(-520, -400), new Vector2(360, 80), TextAnchor.MiddleLeft);   // left of the button: type it in the garage to replay this raid
            HlUi.Button(card, "COPY RESUME CODE", new Vector2(520, -385), new Vector2(380, 56), HlUi.Dark, () => { game.CopyResumeCode(); codeText.text = "copied " + HlGame.ShortCode(game.ResumeCode()); }, 22, false);
            codeText = HlUi.Label(card, "", 20, HlUi.Ink0, new Vector2(520, -428), new Vector2(380, 30));
            cont = HlUi.Button(card, "BACK TO THE GARAGE", new Vector2(0, -400), new Vector2(620, 92), PInk.Pink, Continue, 44);
        }

        public void Show(bool on) { gameObject.SetActive(on); }

        public void Open(Raid r)
        {
            var g = game; var s = g.Campaign.Save; var m = r.Mechs[0];
            bool died = g.LastWasDeath;
            title.text = died ? "MECH DESTROYED" : g.LastClimbComplete ? "CLIMB COMPLETE" : "EXTRACTED";
            title.color = died ? PInk.Pink : PInk.Cyan;
            sub.text = died ? $"{(g.LevelBefore == g.LevelAfter ? $"Back at level {g.LevelAfter}." : $"Climb lost: {g.LevelBefore} to {g.LevelAfter}.")} The raid's scrap is gone; parts, upgrades and the bank stay."
                : g.LastClimbComplete ? "Level 5 cleared: the climb starts again at level 1, keeping everything."
                : $"Level {g.LevelBefore} cleared. Next: level {g.LevelAfter}.";
            from = g.BankBefore; to = s.Bank; t = 0; counting = !died && to != from; ShownBank = counting ? from : to;
            bank.text = $"BANK {ShownBank}";
            codeText.text = HlGame.ShortCode(game.ResumeCode());
            seed.text = SeedLine(g.RaidSeed, g.LevelBefore);
            var pl = g.LastPlan;
            if (pl != null)
            {
                int goal = LevelPlan.Goal(r.Rules, pl.Contract);   // the rules the raid ran on
                contract.text = $"<b>Contract</b> {(r.ContractDone ? "<color=#1aa89c>DONE</color>" : Brand.PinkTag + "FAILED</color>")}: {LevelPlan.Progress(pl.Contract, r.ContractProgress, r.ContractGoal > 0 ? r.ContractGoal : goal)}\n" +
                                $"<b>Condition:</b> {LevelPlan.Name(pl.Condition)}\n{LevelPlan.Desc(pl.Twist)}";
            }
            var snap = g.LastReport ?? Snapshot(r.Stats, g.LocalSlot);   // taken when the raid ended (round 2): my waves in co-op, never P1's after a teardown
            var tot = snap.Total;
            highlights.text = Highlights(tot, died ? 0 : g.LastCrateItem, !died && g.LastCrateLeft, died ? 0 : g.LastCubesLost);
            // the per-wave table, one column per stat so the numbers line up in a proportional font
            string[] head = { "WAVE", "KILLS", "DEALT", "TAKEN", "PERFECT", "SCRAP", "TIME" };
            var sbs = new StringBuilder[cols.Length];
            for (int c = 0; c < cols.Length; c++) sbs[c] = new StringBuilder("<b>" + head[c] + "</b>\n");
            foreach (var w in snap.Rows)
            {
                sbs[0].Append(w.Wave > RulesProfile.Default.Waves.Length ? "OT" : w.Wave.ToString()).Append('\n');
                sbs[1].Append(w.Kills).Append('\n'); sbs[2].Append(w.Dealt.ToString("0")).Append('\n'); sbs[3].Append(w.Taken.ToString("0")).Append('\n');
                sbs[4].Append(w.Perfect).Append('\n'); sbs[5].Append(w.Scrap).Append('\n'); sbs[6].Append(w.Time.ToString("0")).Append(" s\n");
            }
            for (int c = 0; c < cols.Length; c++) cols[c].text = sbs[c].ToString();
            var names = new System.Collections.Generic.List<string>();
            foreach (var p in Parts.All) if (!g.Campaign.Owns(p.Id) && Parts.Price(p, g.Campaign.Rules) is var price && price > 0 && price <= s.Bank) names.Add(p.Name);
            afford.text = AffordLine(names);
        }

        public struct WaveRow { public int Wave, Kills, Perfect, Scrap; public float Dealt, Taken, Time; }

        /// The report's numbers for one pilot, copied out of the raid (Total is a fresh record, Rows a fresh list).
        public sealed class Snap { public int Slot; public WaveStats Total; public System.Collections.Generic.List<WaveRow> Rows; }
        public static Snap Snapshot(RaidStats stats, int slot)
        {
            int me = stats == null || stats.Players.Length == 0 ? 0 : Mathf.Clamp(slot, 0, stats.Players.Length - 1);
            return new Snap { Slot = me, Total = stats != null && stats.Players.Length > 0 ? stats.Total(me) : new WaveStats(), Rows = WaveRows(stats, me) };
        }

        /// The report's wave rows for one pilot (U1). The sim keeps the wave clock on player 0 only (Raid.updateWave), so every pilot's TIME
        /// comes from there; kills, damage, Perfect and scrap are the pilot's own. A wave that never ran (a dev jump or a scenario that starts
        /// at wave 5 back-fills empty records: the "0 for waves 1 to 4" capture) has no row: no time and nothing done in it.
        public static System.Collections.Generic.List<WaveRow> WaveRows(RaidStats stats, int slot)
        {
            var rows = new System.Collections.Generic.List<WaveRow>();
            if (stats == null || stats.Players.Length == 0) return rows;
            slot = Mathf.Clamp(slot, 0, stats.Players.Length - 1);
            var mine = stats.Players[slot]; var clock = stats.Players[0];
            int n = Mathf.Max(mine.Count, clock.Count);
            for (int i = 0; i < n; i++)
            {
                var w = i < mine.Count ? mine[i] : null;
                float time = i < clock.Count ? clock[i].Time : 0f;
                var row = new WaveRow { Wave = i + 1, Time = time };
                if (w != null) { row.Kills = w.Kills; row.Dealt = w.Dealt; row.Taken = w.Taken; row.Perfect = w.Perfect; row.Scrap = w.ScrapKills + w.ScrapCollapse + w.ScrapContract; }
                bool ran = time > 0f || row.Kills > 0 || row.Dealt > 0f || row.Taken > 0f || row.Scrap > 0;
                if (ran) rows.Add(row);
            }
            return rows;
        }

        // The salvage crate in the report (GDD-D88): the item carried out (kept in the garage, marked New) and a crate left on the street.
        /// The highlights block: kills, combo, Perfect, chunks, spans and pods, then the salvage crate lines, then what was left on the floor
        /// at the extract (GDD-D101: floor cubes are lost), when anything was.
        public static string Highlights(WaveStats tot, int crateItem, bool crateLeft, int cubesLost)
        {
            string lost = HlGame.CubesLostLine(cubesLost);
            return $"<b>Highlights</b>\n{tot.Kills} kills ({tot.KillsHeavy} heavy, {tot.KillsCollapse} by collapse) · best combo x{tot.BestCombo}\n" +
                   $"{tot.Perfect} Perfect · {tot.Chunks} chunks · {tot.Spans} spans · pods {tot.PodsTaken} (lost {tot.PodsStolen})" +
                   SalvageLines(crateItem, crateLeft) + (lost != null ? "\n" + lost : "");
        }

        public static string SalvageLines(int item, bool left)
        {
            string s = "";
            if (item != 0) s += $"\n{Brand.PinkTag}<b>Salvage crate: {ItemInfo.ItemName(item)}</b></color>, yours in the garage.";
            if (left) s += "\n<color=#c07a10>Salvage crate left behind.</color>";
            return s;
        }

        // "SEED 123456" plus how to replay it.
        public static string SeedLine(int seed, int level) => $"<b>REPLAY {SeedCode.Code(seed, level)}</b>\ntype it in the garage to replay";

        public const int MaxAffordNames = 4;

        // "Affordable now: a, b, c, d and 3 more": short enough to stay on two lines above the Back button.
        public static string AffordLine(System.Collections.Generic.IReadOnlyList<string> names)
        {
            if (names.Count == 0) return "";
            var sb = new StringBuilder("Affordable now: ");
            int shown = Mathf.Min(names.Count, MaxAffordNames);
            for (int i = 0; i < shown; i++) sb.Append(i > 0 ? ", " : "").Append(names[i]);
            if (names.Count > shown) sb.Append(" and ").Append(names.Count - shown).Append(" more");
            return sb.ToString();
        }

        void Update()
        {
            if (!counting) return;
            t += Time.unscaledDeltaTime;
            ShownBank = (int)Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / CountTime));
            if (t >= CountTime) { counting = false; ShownBank = to; }
            bank.text = $"BANK {ShownBank}";
        }

        public void Skip() { if (counting) { counting = false; ShownBank = to; bank.text = $"BANK {ShownBank}"; } }
        void Continue() { Skip(); game.ShowGarage(); }
    }
}
