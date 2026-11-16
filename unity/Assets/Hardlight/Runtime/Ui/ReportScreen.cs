using System.Collections.Generic;
using System.Text;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The report (ASSET-061 r1-a, kept simple: kr0 2026-11-16 "keep this screen simple", "in multiplayer it should work too", "save code ...
    // a clickable button"): one page. EXTRACTED / MECH DESTROYED / CLIMB COMPLETE with the bank counting up (display only: the bank is
    // already written), a contract stamp (DONE +N or FAILED), one best moment, the salvage crate and what was left on the floor, up to
    // three parts the bank can buy now, a SAVE CODE button and TO THE GARAGE (Enter). Co-op: this pilot's numbers (LocalSlot, from the
    // end snapshot) and one line per partner. The wave table and the seed line are gone from the screen (their helpers stay for tests).
    public sealed class ReportScreen : MonoBehaviour
    {
        HlGame game; Text title, sub, bank, stamp, stampLine, best, bestLine, salvage, partner, codeText, buyHead; Button cont;
        RectTransform stampBox; readonly Text[] buyName = new Text[MaxBuy], buyPrice = new Text[MaxBuy]; readonly GameObject[] buyCard = new GameObject[MaxBuy];
        public Button SaveCode { get; private set; }
        public Text Stamp => stamp;
        public Text Partner => partner;
        public RectTransform StampBox => stampBox;     // the juicer slams this
        float t; int from, to; bool counting;
        public GameObject Default => cont.gameObject;
        public const float CountTime = 3.5f;
        public const int MaxBuy = 3;
        public int ShownBank { get; private set; }

        public static ReportScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlReport", 30); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<ReportScreen>(); s.game = g; s.Build(); return s;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        void Build()
        {
            var root = HlUi.Node(transform, "Report");
            var page = HlUi.Img(root, "Page", null, PInk.Hex("f1e8d6"), Vector2.zero, new Vector2(4000, 3000), Mid);
            page.raycastTarget = true;
            { var skip = page.gameObject.AddComponent<Button>(); skip.onClick.AddListener(Skip); skip.navigation = new Navigation { mode = Navigation.Mode.None }; skip.transition = Selectable.Transition.None; }   // a click on the page skips the count; never a focus target
            // the bank
            var head = HlUi.Img(root, "Bank", HlUi.Panel, HlUi.Paper, new Vector2(-560, 225), new Vector2(700, 540), Mid).rectTransform;
            title = HlUi.Label(head, "", 96, PInk.Cyan, new Vector2(0, 180), new Vector2(660, 120), TextAnchor.MiddleCenter, true, 4f);
            bank = HlUi.Label(head, "", 120, HlUi.Ink0, new Vector2(0, 20), new Vector2(660, 150), TextAnchor.MiddleCenter, true);
            sub = HlUi.Label(head, "", 32, HlUi.Ink0, new Vector2(0, -160), new Vector2(640, 150), TextAnchor.UpperCenter);
            // the best moment
            var bm = HlUi.Img(root, "Best", HlUi.Panel, HlUi.Paper, new Vector2(400, 360), new Vector2(1000, 270), Mid).rectTransform;
            best = HlUi.Label(bm, "", 72, HlUi.Ink0, new Vector2(0, 50), new Vector2(920, 90), TextAnchor.MiddleLeft, true);
            bestLine = HlUi.Label(bm, "", 34, HlUi.Ink0, new Vector2(0, -50), new Vector2(920, 100), TextAnchor.UpperLeft);
            // the contract stamp
            var st = HlUi.Img(root, "Contract", HlUi.Panel, HlUi.Paper, new Vector2(150, 70), new Vector2(500, 270), Mid).rectTransform;
            stampBox = HlUi.Img(st, "Stamp", HlUi.Border, HlUi.Done, new Vector2(0, 30), new Vector2(400, 130), Mid).rectTransform;
            stampBox.localRotation = Quaternion.Euler(0, 0, 5f);
            stamp = HlUi.Label(stampBox, "", 80, HlUi.Done, Vector2.zero, new Vector2(390, 120), TextAnchor.MiddleCenter, true);
            stampLine = HlUi.Label(st, "", 30, HlUi.Ink0, new Vector2(0, -95), new Vector2(460, 60));
            // the salvage
            var sv = HlUi.Img(root, "Salvage", HlUi.Panel, HlUi.Paper, new Vector2(650, 70), new Vector2(500, 270), Mid).rectTransform;
            HlUi.Label(sv, "SALVAGE", 40, HlUi.Ink0, new Vector2(0, 92), new Vector2(440, 56), TextAnchor.MiddleLeft, true);
            salvage = HlUi.Label(sv, "", 30, HlUi.Ink0, new Vector2(0, -20), new Vector2(440, 160), TextAnchor.UpperLeft);
            // you can buy now
            buyHead = HlUi.Label(root, "YOU CAN BUY NOW", 52, HlUi.Ink0, new Vector2(-610, -150), new Vector2(700, 70), TextAnchor.MiddleLeft, true);
            for (int i = 0; i < MaxBuy; i++)
            {
                var c = HlUi.Img(root, "Buy" + i, HlUi.Panel, HlUi.Paper, new Vector2(-780 + i * 290, -290), new Vector2(270, 190), Mid).rectTransform;
                buyName[i] = HlUi.Label(c, "", 30, HlUi.Ink0, new Vector2(0, 30), new Vector2(240, 100), TextAnchor.MiddleCenter);
                buyPrice[i] = HlUi.Label(c, "", 48, PInk.Pink, new Vector2(0, -55), new Vector2(240, 60), TextAnchor.MiddleCenter, true);
                buyCard[i] = c.gameObject;
            }
            partner = HlUi.Label(root, "", 32, HlUi.Ink0, new Vector2(-480, -462), new Vector2(900, 80), TextAnchor.MiddleLeft);
            // the save code and the way on
            var code = HlUi.Img(root, "Code", HlUi.Panel, HlUi.Dark, new Vector2(500, -190), new Vector2(820, 120), Mid).rectTransform;
            SaveCode = HlUi.Button(code, "SAVE CODE", new Vector2(-220, 0), new Vector2(320, 76), PInk.Pink, CopyCode, 40);
            codeText = HlUi.Label(code, "", 26, PInk.Cyan, new Vector2(170, 0), new Vector2(420, 90), TextAnchor.MiddleLeft);
            cont = HlUi.Button(root, "TO THE GARAGE", new Vector2(500, -380), new Vector2(820, 130), PInk.Pink, Continue, 64);
        }

        public void Show(bool on) { gameObject.SetActive(on); }

        void CopyCode() { game.CopyResumeCode(); codeText.text = "copied " + HlGame.ShortCode(game.ResumeCode()); HlUi.SetText(SaveCode, "COPIED"); }

        public void Open(Raid r)
        {
            var g = game; var s = g.Campaign.Save;
            bool died = g.LastWasDeath;
            title.text = died ? "MECH DESTROYED" : g.LastClimbComplete ? "CLIMB COMPLETE" : "EXTRACTED";
            title.color = died ? PInk.Pink : PInk.Cyan;
            sub.text = SubLine(died, g.LastClimbComplete, g.LevelBefore, g.LevelAfter);
            from = g.BankBefore; to = s.Bank; t = 0; counting = !died && to != from; ShownBank = counting ? from : to;
            bank.text = $"BANK {ShownBank}";
            codeText.text = ""; HlUi.SetText(SaveCode, "SAVE CODE");
            var snap = g.LastReport ?? Snapshot(r, g.LocalSlot);   // taken when the raid ended (round 2): my numbers in co-op, never P1's after a teardown
            var tot = snap.Total;
            var pl = g.LastPlan;
            stampBox.gameObject.SetActive(pl != null);
            if (pl != null)
            {
                int goal = snap.ContractGoal > 0 ? snap.ContractGoal : LevelPlan.Goal(r.Rules, pl.Contract);   // from the end snapshot (round 2), the rules the raid ran on
                stamp.text = StampText(snap.ContractDone, tot.ScrapContract);
                var col = snap.ContractDone ? HlUi.Done : PInk.Pink; stamp.color = col; stampBox.GetComponent<Image>().color = col;
                stampLine.text = $"{LevelPlan.Name(pl.Contract)} · {LevelPlan.Progress(pl.Contract, snap.ContractProgress, goal)}";
            }
            else stampLine.text = "No contract";
            var (head, line) = BestMoment(tot);
            best.text = head; bestLine.text = line;
            string sal = SalvageLines(died ? 0 : g.LastCrateItem, !died && g.LastCrateLeft).TrimStart('\n');
            string lost = HlGame.CubesLostLine(died ? 0 : g.LastCubesLost);
            salvage.text = (sal.Length > 0 ? sal : "No crate this raid") + (lost != null ? "\n" + lost : "");
            var buy = new List<(string, int)>();
            foreach (var p in Parts.All) if (!g.Campaign.Owns(p.Id) && Parts.Price(p, g.Campaign.Rules) is var price && price > 0 && price <= s.Bank) buy.Add((p.Name, price));
            var shown = BuyNow(buy);
            buyHead.gameObject.SetActive(shown.Count > 0);
            for (int i = 0; i < MaxBuy; i++)
            {
                buyCard[i].SetActive(i < shown.Count);
                if (i < shown.Count) { buyName[i].text = shown[i].name; buyPrice[i].text = shown[i].price.ToString(); }
            }
            var sb = new StringBuilder();
            if (snap.Partners != null) foreach (var p in snap.Partners) sb.Append(sb.Length > 0 ? "\n" : "").Append(PartnerLine(p, g.PilotLabel(p.Slot)));
            partner.text = sb.ToString();
        }

        public static string SubLine(bool died, bool climbComplete, int before, int after)
            => died ? (before == after ? $"Back at level {after}. The raid's scrap is gone; parts and the bank stay." : $"Climb lost: {before} to {after}. The raid's scrap is gone; parts and the bank stay.")
             : climbComplete ? "Level 5 cleared: the climb starts again at level 1, keeping everything."
             : $"Banked · {DropSplash.DistrictName(before)} cleared · next: {DropSplash.DistrictName(after)}";

        /// The contract stamp: "DONE +N" (N is what this pilot was paid, if anything) or "FAILED".
        public static string StampText(bool done, int paid) => done ? (paid > 0 ? $"DONE +{paid}" : "DONE") : "FAILED";

        /// One best moment: a big combo, else spans dropped, else a run of Perfect hits, else the kills; the line under it gives the rest.
        public static (string head, string line) BestMoment(WaveStats tot)
        {
            string head = tot.BestCombo >= 4 ? $"BEST: COMBO x{tot.BestCombo}"
                        : tot.Spans > 0 ? $"BEST: {tot.Spans} SPAN{(tot.Spans == 1 ? "" : "S")} DROPPED"
                        : tot.Perfect >= 5 ? $"BEST: {tot.Perfect} PERFECT"
                        : $"{tot.Kills} KILLS";
            string line = $"{tot.Perfect} Perfect · {tot.Kills} kills" + (tot.Spans > 0 ? $" · {tot.Spans} spans dropped" : "") + (tot.BestCombo > 1 ? $" · best combo x{tot.BestCombo}" : "");
            return (head, line);
        }

        /// Up to three parts the bank can buy now, dearest first (the ones worth coming back for).
        public static List<(string name, int price)> BuyNow(List<(string name, int price)> affordable)
        {
            var l = new List<(string name, int price)>(affordable);
            l.Sort((a, b) => b.price.CompareTo(a.price));
            if (l.Count > MaxBuy) l.RemoveRange(MaxBuy, l.Count - MaxBuy);
            return l;
        }

        /// A partner's line in co-op: their colour and name, made it out, went down or still in the raid (I left), and the scrap they carried.
        public static string PartnerLine(PartnerRow p, string name)
            => $"<color=#{ColorUtility.ToHtmlStringRGB(PartnerCard.SlotColour(p.Slot))}><b>{name}</b></color> {(p.Down ? "went down" : p.Extracted ? "made it out" : "still in the raid")} · {p.Scrap} scrap carried";

        public struct WaveRow { public int Wave, Kills, Perfect, Scrap; public float Dealt, Taken, Time; }

        /// The report's numbers for one pilot, copied out of the raid (Total is a fresh record, Rows a fresh list).
        public struct PartnerRow { public int Slot; public bool Down, Extracted; public int Scrap; }
        public sealed class Snap { public int Slot; public WaveStats Total; public System.Collections.Generic.List<WaveRow> Rows; public List<PartnerRow> Partners = new List<PartnerRow>(); public bool ContractDone; public int ContractProgress, ContractGoal; }

        /// The end snapshot with the partners (co-op): this pilot's numbers at `slot` and one row for every other mech.
        public static Snap Snapshot(Raid r, int slot)
        {
            var s = Snapshot(r != null ? r.Stats : null, slot);
            if (r == null) return s;
            s.ContractDone = r.ContractDone; s.ContractProgress = r.ContractProgress; s.ContractGoal = r.ContractGoal;
            bool out_ = r.State == RaidState.Extracted;   // the team extracted (an abandon leaves the partner still fighting)
            for (int i = 0; i < r.Mechs.Count; i++) if (i != s.Slot) s.Partners.Add(new PartnerRow { Slot = i, Down = r.Mechs[i].Dead, Extracted = out_ && !r.Mechs[i].Dead, Scrap = r.Mechs[i].Scrap });
            return s;
        }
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
