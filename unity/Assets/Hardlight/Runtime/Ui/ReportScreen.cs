using System.Collections.Generic;
using System.Text;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The report (UI S4, kr0's 11-16 canon ASSET-061 report-receipt-v1 and report-destroyed-v1). Extracted and CLIMB COMPLETE are one
    // receipt over the dimmed street: the title, KREW GARAGE, the raid's scrap line by line from its sources (GDD
    // Economy: kills, spans dropped, the mission's pay, revives paid), what was left on the floor and the salvage crate, a dashed rule, BANKED
    // with a gear and the count-up, and a cyan BANKED stamp; a torn zigzag foot. BACK TO THE GARAGE (Enter) and SAVE CODE under it. A death is
    // the destroyed card: an ink black MECH DESTROYED stamp, what was lost, what was kept, how far the climb got, and NEW CLIMB; no count-up
    // and no code. Co-op: my receipt (LocalSlot, from the end snapshot) and one line per partner under it. Every word is in PlayerWords.
    public sealed class ReportScreen : MonoBehaviour
    {
        HlGame game; Text subLine, title, destroyedWord, bank, stamp, partner, codeText, lost, kept, reached; Button cont, newClimb;
        RectTransform stampBox, receipt, destroyed, destroyedStamp;
        readonly Text[] lineLabel = new Text[MaxLines], lineValue = new Text[MaxLines]; readonly GameObject[] lineRow = new GameObject[MaxLines]; readonly RectTransform[] leader = new RectTransform[MaxLines];
        public Button SaveCode { get; private set; }
        public Text Stamp => stamp;
        public Text Partner => partner;
        public RectTransform StampBox => stampBox;
        public bool SubLineUp => subLine != null && subLine.gameObject.activeSelf;                 // the juicer slams this (the BANKED stamp)
        public RectTransform ReceiptCard => receipt;               // the juicer feeds it down from the top
        public RectTransform DestroyedCard => destroyed;           // the destroyed card
        public RectTransform DestroyedStamp => destroyedStamp;     // the juicer slams this (MECH DESTROYED)
        public Text BankText => bank;                              // the count-up (the juicer pops it as it lands)
        public Button NewClimbButton => newClimb;
        public Button ContinueButton => cont;
        public bool ShowsReceipt => receipt.gameObject.activeSelf;
        float t; int from, to; bool counting;
        public GameObject Default => destroyed.gameObject.activeSelf ? newClimb.gameObject : cont.gameObject;
        public const float CountTime = 1.5f;   // review S7: BANKED settles well inside the 3 s read (the number is the raid's take, small)
        public const int MaxLines = 6;
        /// The bank as the count passes it (BankBefore to the bank; the juicer's tick reads it). BANKED prints the take: ShownBank - BankBefore.
        public int ShownBank { get; private set; }
        /// What BANKED prints: the raid's take, counting from 0 (review M1; canon BANKED 39 is the lines' sum, not the bank).
        public int ShownTake => ShownBank - from;
        /// The lines on screen, label and value (tests read them).
        public List<(string label, string value)> Shown { get; } = new List<(string, string)>();

        public static ReportScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlReport", 30); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<ReportScreen>(); s.game = g; s.Build(); return s;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        public static readonly Color ReceiptPaper = PInk.Hex("fdfbf4"), SubInk = PInk.Hex("7a6f9a"), PaidCyan = PInk.Hex("1a8fa0");
        /// kr0 2026-11-17: the MECH DESTROYED stamp is ink black (it was State red).
        public static readonly Color DestroyedInk = HlUi.Ink0;
        /// The BANKED stamp's width (six letters at 64 pt, kr0 2026-11-17: BANKED, not PAID).
        public const float StampW = 300f;
        const float RW = 620f, RH = 760f, LineTop = 172f, LineStep = 50f;
        public const int LineSize = 32; public const float LineW = 920f, LineH = 92f;   // the destroyed card's LOST and KEPT boxes
        public Text DestroyedWord => destroyedWord; public Text LostText => lost; public Text KeptText => kept; public Text ReachedText => reached;

        void Build()
        {
            var root = HlUi.Node(transform, "Report");
            var page = HlUi.Img(root, "Page", null, new Color(0.04f, 0.03f, 0.1f, 0.62f), Vector2.zero, new Vector2(4000, 3000), Mid);   // the street, dimmed
            page.raycastTarget = true;
            { var skip = page.gameObject.AddComponent<Button>(); skip.onClick.AddListener(Skip); skip.navigation = new Navigation { mode = Navigation.Mode.None }; skip.transition = Selectable.Transition.None; }   // a click on the page skips the count; never a focus target

            // the receipt
            receipt = HlUi.Img(root, "Receipt", null, ReceiptPaper, new Vector2(0, 120), new Vector2(RW, RH), Mid).rectTransform;
            receipt.localRotation = Quaternion.Euler(0, 0, -0.8f);
            HlUi.Strip(receipt, "Foot", HlUi.Zigzag, ReceiptPaper, new Vector2(0, -RH / 2 - 11), new Vector2(RW, 22), Mid);
            title = HlUi.Label(receipt, "", 76, HlUi.Ink0, new Vector2(0, 318), new Vector2(RW - 40, 90), TextAnchor.MiddleCenter, true);
            subLine = HlUi.Label(receipt, PlayerWords.ReceiptFrom, 26, SubInk, new Vector2(0, 262), new Vector2(RW - 40, 34));
            HlUi.Strip(receipt, "Rule", HlUi.Dashes, HlUi.Ink0, new Vector2(0, 228), new Vector2(RW - 70, 4), Mid);
            for (int i = 0; i < MaxLines; i++)
            {
                var row = HlUi.Node(receipt, "Line" + i); row.anchorMin = row.anchorMax = row.pivot = Mid; row.sizeDelta = new Vector2(RW - 70, 44); row.anchoredPosition = new Vector2(0, LineTop - i * LineStep);
                leader[i] = HlUi.Strip(row, "Leader", HlUi.Dots, PInk.Hex("9a94b0"), new Vector2(0, -12), new Vector2(RW - 70, 4), Mid).rectTransform;
                lineLabel[i] = HlUi.Label(row, "", 32, HlUi.Ink0, new Vector2(-60, 0), new Vector2(RW - 190, 44), TextAnchor.MiddleLeft);
                lineValue[i] = HlUi.Label(row, "", 32, HlUi.Ink0, new Vector2((RW - 70) / 2 - 90, 0), new Vector2(180, 44), TextAnchor.MiddleRight);
                lineRow[i] = row.gameObject;
            }
            var rule2 = HlUi.Strip(receipt, "Rule2", HlUi.Dashes, HlUi.Ink0, new Vector2(0, LineTop - MaxLines * LineStep + 6), new Vector2(RW - 70, 4), Mid).rectTransform;
            var bk = HlUi.Node(receipt, "Bank"); bk.anchorMin = bk.anchorMax = bk.pivot = Mid; bk.sizeDelta = new Vector2(RW - 70, 90); bk.anchoredPosition = new Vector2(0, -190);
            HlUi.Label(bk, PlayerWords.Banked, 64, HlUi.Ink0, new Vector2(-110, 0), new Vector2(330, 90), TextAnchor.MiddleLeft, true);
            HlUi.Img(bk, "Gear", HlUi.Gear, HlUi.Ink0, new Vector2(70, 0), new Vector2(54, 54), Mid);
            bank = HlUi.Label(bk, "", 72, HlUi.Ink0, new Vector2(185, 0), new Vector2(180, 90), TextAnchor.MiddleRight, true);
            stampBox = HlUi.Img(receipt, "Stamp", HlUi.Border, PaidCyan, new Vector2(0, -300), new Vector2(StampW, 96), Mid).rectTransform;
            stampBox.localRotation = Quaternion.Euler(0, 0, 6f);
            stamp = HlUi.Label(stampBox, PlayerWords.ReceiptStamp, 64, PaidCyan, Vector2.zero, new Vector2(StampW - 10, 90), TextAnchor.MiddleCenter, true);
            // pass 3: with fewer than six lines the paper closes up, so BANKED follows the last line; the receipt's centre stays put (the
            // feel layer feeds it from there), the pieces over the lines keep their distance from the top, the ones under them rise
            foreach (Transform c in receipt) { var rt = (RectTransform)c; (rt == rule2 || rt == bk || rt == stampBox || rt.name == "Foot" ? below : above).Add((rt, rt.anchoredPosition)); }

            partner = HlUi.Label(root, "", 28, HlUi.Paper, new Vector2(0, -322), new Vector2(1000, 70), TextAnchor.MiddleCenter, false, 1.5f);
            cont = HlUi.Button(root, PlayerWords.BackToGarage, new Vector2(-40, -432), new Vector2(560, 100), PInk.Pink, Continue, 52);
            SaveCode = HlUi.Button(root, PlayerWords.SaveCodeCaps, new Vector2(440, -432), new Vector2(300, 80), HlUi.Dark, CopyCode, 36);
            codeText = HlUi.Label(root, "", 24, PInk.Cyan, new Vector2(440, -494), new Vector2(420, 32), TextAnchor.MiddleCenter);

            // the destroyed card
            destroyed = HlUi.Img(root, "Destroyed", HlUi.Panel, PInk.Hex("faf5ea"), new Vector2(0, 20), new Vector2(1000, 740), Mid).rectTransform;
            destroyedStamp = HlUi.Img(destroyed, "DestroyedStamp", HlUi.Border, DestroyedInk, new Vector2(0, 236), new Vector2(720, 160), Mid).rectTransform;
            destroyedStamp.localRotation = Quaternion.Euler(0, 0, -3f);
            destroyedWord = HlUi.Label(destroyedStamp, PlayerWords.MechDestroyed, 104, DestroyedInk, Vector2.zero, new Vector2(700, 150), TextAnchor.MiddleCenter, true); destroyedWord.name = "DestroyedWord";
            // review S2: LOST and KEPT each get two lines' room (a named crate item, a five-digit bank)
            lost = HlUi.Label(destroyed, "", LineSize, HlUi.Ink0, new Vector2(0, 92), new Vector2(LineW, LineH));
            kept = HlUi.Label(destroyed, "", LineSize, HlUi.Ink0, new Vector2(0, -4), new Vector2(LineW, LineH));
            reached = HlUi.Label(destroyed, "", 46, HlUi.Ink0, new Vector2(0, -108), new Vector2(LineW, 60), TextAnchor.MiddleCenter, true);
            newClimb = HlUi.Button(destroyed, PlayerWords.NewClimb, new Vector2(0, -262), new Vector2(600, 100), PInk.Pink, Continue, 56);
            BuildNewStrip(root);
            BuildNewDetail(root);   // kr0 2026-12-01 (239269dd): click a new poster for a large view, on this screen (built last: on top)
            BuildCrack(root);
        }

        public void Show(bool on) { gameObject.SetActive(on); }

        void CopyCode() { game.CopyResumeCode(); codeText.text = "copied " + HlGame.ShortCode(game.ResumeCode()); HlUi.SetText(SaveCode, "COPIED"); }

        /// The receipt's title: MECH DESTROYED for a death that banked nothing (a dev raid, campaign or room), else CLIMB COMPLETE or EXTRACTED.
        /// The receipt's continue button names where it goes: the city map, the Unknown stop, else the garage.
        public static string ContinueLabel(bool cityMap, bool restStop) => cityMap ? PlayerWords.ToCityMap : restStop ? PlayerWords.ToStop : PlayerWords.BackToGarage;

        /// A Convoy's destroyed truck ends the raid with the mech alive: the line says the truck, not the mech (op 2 playthrough).
        public static string DestroyedWordFor(bool truckLost, bool impounded = false) => impounded ? PlayerWords.TruckImpounded : truckLost ? PlayerWords.TruckLost : PlayerWords.MechDestroyed;
        /// A Convoy's delivery says DELIVERED (op 2 playtest; GDD-D182: no bail-out); every other extract keeps EXTRACTED.
        public static string ReceiptTitle(bool climbComplete, bool nothingBankedDeath, bool truckLost = false, bool impounded = false, bool delivered = false)
            => nothingBankedDeath ? DestroyedWordFor(truckLost, impounded) : delivered ? PlayerWords.Delivered : climbComplete ? PlayerWords.ClimbComplete : PlayerWords.Extracted;

        public void Open(Raid r)
        {
            CloseDetail();
            var g = game; var s = g.Campaign.Save;
            bool died = g.LastWasDeath;
            var snap = g.LastReport ?? Snapshot(r, g.LocalSlot);   // taken when the raid ended (round 2): my numbers in co-op, never P1's after a teardown
            receipt.gameObject.SetActive(!died); destroyed.gameObject.SetActive(died);
            subLine.gameObject.SetActive(SubLineShown(g.RaidOp.IsOp));
            cont.gameObject.SetActive(!died); SaveCode.gameObject.SetActive(!died); codeText.gameObject.SetActive(!died);
            codeText.text = ""; HlUi.SetText(SaveCode, PlayerWords.SaveCodeCaps);
            Shown.Clear();
            if (died)
            {
                destroyedWord.text = DestroyedWordFor(snap.TruckLost, snap.Impounded);
                var op = g.RaidOp; var prog = g.Campaign.Progress;
                var d = op.IsOp   // release pass (run 2, finding 2): an op raid's death is not the climb's; it goes back to the op's last rest stop
                    ? OpDestroyedLines(snap, op, prog != null && prog.InOp && prog.Op == op.OpId ? prog.Step : 0, s.Bank, r != null ? r.CrackdownPts : 0, r != null && r.Rules != null && r.Rules.WeakPoints != 0, g.Campaign)   // GDD-D158: a lost op starts over at step 1
                    : DestroyedLines(snap, snap.Level > 0 ? snap.Level : g.LevelBefore, snap.Wave, s.Bank, g.LevelAfter);   // review S4: the raid's level (a co-op guest can play below its own)
                lost.text = d.lost; kept.text = d.kept; reached.text = d.reached;
                HlUi.SetText(newClimb, op.IsOp ? ContinueLabel(g.ReportGoesToCityMap, g.ReportGoesToRestStop) : PlayerWords.NewClimb);   // deep playtest 2026-11-23: a lost op goes on to the city map, so the button says so
                counting = false; from = to = s.Bank; ShownBank = to;
            }
            else
            {
                title.text = ReceiptTitle(g.LastClimbComplete, g.LastNothingBankedDeath, snap.TruckLost, snap.Impounded, snap.Delivered);   // review m1: a death that banked nothing is no extract
                HlUi.SetText(cont, ContinueLabel(g.ReportGoesToCityMap, g.ReportGoesToRestStop));   // release pass: an op extract goes on to the city map, so the button says so
                from = g.BankBefore; to = s.Bank; t = 0; counting = to != from; ShownBank = counting ? from : to;
                bank.text = ShownTake.ToString();
                int fresh = g.Campaign != null ? g.Campaign.LastBonusCuts : 0;   // GDD-D140: the cuts whose new-poster bonus this extract banked (I3: they joined the collection at the tear, maybe in a lost raid)
                var rc = Receipt(snap, to - from, g.LastCubesLost, g.LastCrateItem, Collection.Count(fresh), Collection.Count(g.NewMonstersLastRaid), g.LastBankedNothing || g.IsDevCampaign);   // GDD-D140 note: both collections on the paper
                CloseUp(rc.Lines.Count);
                stampBox.gameObject.SetActive(!rc.NotBanked);   // review S3: a dev raid banks nothing: no PAID
                for (int i = 0; i < MaxLines; i++)
                {
                    bool on = i < rc.Lines.Count; lineRow[i].SetActive(on);
                    if (!on) continue;
                    lineLabel[i].text = rc.Lines[i].Label; lineValue[i].text = rc.Lines[i].Value;
                    lineValue[i].color = rc.Lines[i].Signed < 0 ? PInk.Pink : HlUi.Ink0;   // GDD-D236: no FAILED contract line any more
                    Shown.Add((rc.Lines[i].Label, rc.Lines[i].Value));
                    FitLeader(i);
                }
            }
            var sb = new StringBuilder();
            if (snap.Partners != null) foreach (var p in snap.Partners) sb.Append(sb.Length > 0 ? "\n" : "").Append(PartnerLine(p, g.PilotLabel(p.Slot)));
            ShowNewStrip(died ? 0 : g.NewPostersLastRaid);
            if (!died) { var coll = CollectionLine(s.Records != null ? s.Records.Posters : 0, g.NewMonstersLastRaid, (snap.Total ?? new WaveStats()).Propaganda); if (coll != null) sb.Append(sb.Length > 0 ? "\n" : "").Append(coll); }   // GDD-D140/D141: where the collection stands now
            if (!died) { var torn = TornLine((snap.Total ?? new WaveStats()).Propaganda, s.Records != null ? s.Records.Torn : 0); if (torn != null) sb.Append(sb.Length > 0 ? "\n" : "").Append(torn); }   // GDD-D135: this pilot's tally, under the receipt
            partner.text = sb.ToString();
            OpenCrack(r, died);
        }

        readonly List<(RectTransform rt, Vector2 at)> above = new List<(RectTransform, Vector2)>(), below = new List<(RectTransform, Vector2)>();

        /// How far the paper closes up for n lines (pass 3: three lines left a tall gap before BANKED).
        public static float CloseBy(int lines) => Mathf.Max(0, MaxLines - Mathf.Max(1, lines)) * LineStep;

        void CloseUp(int lines)
        {
            float s = CloseBy(lines);
            receipt.sizeDelta = new Vector2(RW, RH - s);
            foreach (var (rt, at) in above) rt.anchoredPosition = at - new Vector2(0, s * 0.5f);
            foreach (var (rt, at) in below) rt.anchoredPosition = at + new Vector2(0, s * 0.5f);
        }

        // The dotted leader runs only between the words and the number (canon), not under them.
        void FitLeader(int i)
        {
            float w = RW - 70, left = -w / 2 + Mathf.Min(lineLabel[i].preferredWidth, RW - 190) + 6f, right = w / 2 - Mathf.Min(lineValue[i].preferredWidth, 180f) - 6f;
            var l = leader[i]; float len = Mathf.Max(0f, right - left);
            l.sizeDelta = new Vector2(len, 4); l.anchoredPosition = new Vector2((left + right) * 0.5f, -12);
            l.gameObject.SetActive(len > 8f);
        }

        // ---- the op's Crackdown line (GDD-D158, juicer 2026-11-21): what this mission added to the op's meter, never missed. A State-red
        // stamp beside the receipt: "+N ALERT" (GDD-D234) counting up once BANKED has settled, a low tick per 100 points, then "LEVEL a -> LEVEL b"
        // slamming in when the level moved ("LEVEL a", quiet, when it did not). A death loses the op and its meter, so the OP LOST card names the
        // tier lost instead; a raid that banks nothing (a dev raid, campaign or room) and a raid that gained nothing show no line. Reduced
        // effects: no count and no slam.
        public const float CrackCount = 0.8f;   // the count's length, after BANKED
        public const int CrackTickEvery = 100;
        public static readonly Color CrackRed = Hardlight.Runtime.Feel.HlPalette.GovRed;
        RectTransform crackBox; Text crackGain, crackTier; int crackGained, crackFrom, crackTo, crackTicks; float crackT = 99f, crackDelay; bool crackMoved;
        public RectTransform CrackStamp => crackBox;
        public Text CrackGainText => crackGain;
        public Text CrackTierText => crackTier;
        public bool CrackShown => crackBox != null && crackBox.gameObject.activeSelf;
        float CrackSettled => crackDelay + CrackCount + Feel.UiMotion.StampSlam;

        /// <summary>"+640 ALERT" (thousands with a comma; GDD-D234).</summary>
        public static string CrackGainLine(int n) => "+" + n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " ALERT";
        /// <summary>"LEVEL 3 -> LEVEL 4" when the mission moved the op's Alert Level, else "LEVEL 3".</summary>
        public static string CrackTierLine(int before, int after)
        {
            int a = HlTune.CrackTierOf(before), b = HlTune.CrackTierOf(after);
            return b != a ? $"LEVEL {a} -> LEVEL {b}" : $"LEVEL {a}";
        }
        /// <summary>The count's value t seconds after the report opened: 0 until delay, then linear to gained over CrackCount (so the ticks
        /// come evenly, one per CrackTickEvery); the whole gain at once under reduced effects.</summary>
        public static int CrackShownAt(float t, float delay, int gained, bool reduced)
            => reduced || gained <= 0 ? System.Math.Max(0, gained) : t - delay >= CrackCount - 1e-4f ? gained : Mathf.FloorToInt(gained * Mathf.Clamp01((t - delay) / CrackCount));   // the end is exact: float error must not floor 640 to 639
        /// <summary>True when the report shows a Crackdown line: the raid banked (not a dev raid, campaign or room) and gained points.</summary>
        public static bool CrackLineShown(bool banked, int gained) => banked && gained > 0;

        // GDD-D208 (EX-5/GF-5) and game-feel 2026-11-30 GF-3: a LIBERATED extract resets the op's meter (Raid.CrackdownResets), and the
        // report says so as a reward: the same stamp reads "ALERT LEVEL RESET" over "LEVEL n -> 0" (n: the level the mission ended at).
        public const string CrackResetWords = "ALERT LEVEL RESET";   // GDD-D234
        /// <summary>"LEVEL 3 -> 0": the level the Liberation ended at, back to 0.</summary>
        public static string CrackResetTierLine(int endPts) => $"LEVEL {HlTune.CrackTierOf(System.Math.Max(0, endPts))} -> 0";
        /// <summary>True when the stamp shows the reset: a banked raid whose end actually reset this pilot's op meter (HlGame.LastCrackReset:
        /// a guest on another op takes no reset; a pilot down at a team extract does).</summary>
        public static bool CrackResetShown(bool banked, bool meterReset) => banked && meterReset;

        /// <summary>The stamp's centre: left of the receipt (QA 2026-11-30: at (560, 250) it sat on the NEW poster cards and lost its first letters).</summary>
        public static readonly Vector2 CrackPos = new Vector2(-600f, 250f);
        public static readonly Vector2 CrackSize = new Vector2(420f, 150f);

        void BuildCrack(Transform root)
        {
            crackBox = HlUi.Img(root, "CrackdownStamp", HlUi.Border, CrackRed, CrackPos, new Vector2(420, 150), Mid).rectTransform;
            crackBox.localRotation = Quaternion.Euler(0, 0, -4f);
            crackGain = HlUi.Label(crackBox, "", 50, CrackRed, new Vector2(0, 28), new Vector2(400, 66), TextAnchor.MiddleCenter, true);
            crackTier = HlUi.Label(crackBox, "", 36, CrackRed, new Vector2(0, -38), new Vector2(400, 50), TextAnchor.MiddleCenter, true);
            crackBox.gameObject.SetActive(false);
        }

        void OpenCrack(Raid r, bool died)
        {
            var g = game; int after = r != null ? r.CrackdownPts : 0;   // GDD-D158: the raid's end meter (a lost op starts its meter over)
            crackGained = r != null ? r.CrackdownGained : 0;
            bool devConvoy = r != null && r.Spec != null && r.Spec.Kind != RaidKind.Uplink && !g.RaidOp.IsOp;   // as HlGame.EndDevRaid reads it
            bool banked = r != null && HlGame.NothingBankedNote(r.Dev.Used || devConvoy, g.IsDevCampaign, g.RaidDevRoom) == null;
            bool reset = CrackResetShown(banked, g.LastCrackReset);   // GF-3: the Liberation's reward, shown at once (no count), only when this pilot's meter took it
            bool on = reset || (!died && CrackLineShown(banked, crackGained));   // GDD-D158: a death loses the op and its meter: OP LOST names it, no +N
            crackBox.gameObject.SetActive(on);
            if (!on) { crackT = 99f; return; }
            if (reset)
            {
                crackGain.text = CrackResetWords; crackTier.text = CrackResetTierLine(after); crackTier.gameObject.SetActive(true);
                crackTier.rectTransform.localScale = Vector3.one; crackTier.color = CrackRed;
                crackBox.anchoredPosition = CrackPos; crackBox.SetAsLastSibling();
                crackT = 99f; return;   // no count and no ticks: TickCrack leaves it as set
            }
            crackTo = after; crackFrom = System.Math.Max(0, after - crackGained);
            crackMoved = HlTune.CrackTierOf(crackFrom) != HlTune.CrackTierOf(crackTo);
            crackTier.text = CrackTierLine(crackFrom, crackTo);
            crackBox.anchoredPosition = CrackPos;   // left of the receipt, clear of the NEW poster strip on its right
            crackBox.SetAsLastSibling();
            crackDelay = CountTime; crackT = 0f; crackTicks = 0;
            PoseCrack();
        }

        void TickCrack(float dt)
        {
            if (crackBox == null || !crackBox.gameObject.activeSelf || crackT >= CrackSettled + 0.5f) return;
            crackT += dt; PoseCrack();
        }

        void PoseCrack()
        {
            bool reduced = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            int shown = CrackShownAt(crackT, crackDelay, crackGained, reduced);
            crackGain.text = CrackGainLine(shown);
            int ticks = shown / CrackTickEvery;
            if (ticks > crackTicks && !reduced && crackT < CrackSettled) Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.Sfx.UiClick, 0.25f, 0.7f);   // the State's low tick, one per 100
            crackTicks = ticks;
            float since = crackT - crackDelay - (reduced ? 0f : CrackCount);   // the tier line lands as the count ends
            bool tierIn = since >= 0f || reduced;
            if (crackTier.gameObject.activeSelf != tierIn)
            {
                crackTier.gameObject.SetActive(tierIn);
                if (tierIn && crackMoved && !reduced) Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.UiCues.Stamp(false));   // the stamp's thud, lower: the State's
            }
            float sc = tierIn && crackMoved ? StopFeel.StampScale(Mathf.Max(0f, since), reduced) : 1f;
            crackTier.rectTransform.localScale = new Vector3(sc, sc, 1f);
            var c = CrackRed; c.a = crackMoved ? 1f : 0.7f; if (crackTier.color != c) crackTier.color = c;   // no move: the tier reads quieter
        }

        // ---- the receipt (pure)

        /// One receipt line: Signed is what it adds to BANKED (0 for a line that is not scrap: the floor, the crate).
        public struct Line { public string Label, Value; public int Signed; public bool Summed; }
        public sealed class ReceiptData { public List<Line> Lines = new List<Line>(); public int Total; public bool NotBanked; }

        /// The receipt from the end snapshot (GDD Economy, scrap sources): Kills ×n (+ScrapKills, the Uplink trail's cubes too), Spans dropped ×n
        /// (+ScrapCollapse, only when a span fell), the Liberation bounty, Revives −N (co-op, only when this pilot
        /// paid), Left on the floor N LOST (only when cubes stayed; never subtracted: they were never carried, GDD-D101), Salvage crate: item
        /// KEPT (only with a crate), NEW IN BESTIARY · n (GDD-D141, kr0's note on GDD-D140: only when this extract banked a monster first
        /// seen; not scrap, so it sits under the scrap lines and above the floor and crate lines). At most six lines; Total is what the bank moved (bankDelta), which the summed lines add up to.
        public static ReceiptData Receipt(Snap s, int bankDelta, int cubesLost, int crate, int newPosters = 0, int newMonsters = 0, bool devMission = true)
        {
            var r = new ReceiptData { Total = bankDelta };
            var w = s.Total ?? new WaveStats();
            r.Lines.Add(new Line { Label = PlayerWords.KillsLine(w.Kills), Value = ScrapValue(w.ScrapKills), Signed = w.ScrapKills, Summed = true });
            if (w.Spans > 0 || w.ScrapCollapse > 0) r.Lines.Add(new Line { Label = PlayerWords.SpansLine(w.Spans), Value = ScrapValue(w.ScrapCollapse), Signed = w.ScrapCollapse, Summed = true });
            int bounty = Mathf.Clamp(s.Bounty, 0, Mathf.Max(0, w.ScrapPay));   // the bounty rides in ScrapPay (RaidLiberation.liberate); the rest of it (a Convoy's pay) is the mission pay line below
            if (bounty > 0) r.Lines.Add(new Line { Label = BountyLine, Value = "+" + bounty, Signed = bounty, Summed = true });
            if (w.ReviveSpent > 0) r.Lines.Add(new Line { Label = PlayerWords.RevivesLine(w.Revives), Value = "−" + w.ReviveSpent, Signed = -w.ReviveSpent, Summed = true });
            if (w.Propaganda > 0)   // Dao pays for propaganda (GDD-D135): one row, this pilot's own boards and the scrap they paid (every board counts; the pay stops at the cap)
                r.Lines.Add(new Line { Label = DaoLine(w.Propaganda), Value = "+" + w.ScrapPropaganda, Signed = w.ScrapPropaganda, Summed = true });
            if (newPosters > 0)   // GDD-D140: the new-poster bonus BankExtract paid (the tears' +1 are in Dao's row); a Sweep's share shows as the not-banked line
                r.Lines.Add(new Line { Label = NewPostersLine(newPosters), Value = "+" + newPosters * Collection.NewPosterBonus, Signed = newPosters * Collection.NewPosterBonus, Summed = true });
            int sum = Sum(r);
            if (sum != bankDelta)
            {   // review S3: the bank did not take the raid's scrap (a dev raid banks nothing): one line says so, so the receipt still adds up
                int d = bankDelta - sum;
                // op 2 playthrough: a Strike's charge and quiet-bonus pay is scrap the bank took that no stats line holds; that is pay, never "not banked"
                if (d > 0) r.Lines.Add(new Line { Label = PlayerWords.MissionPayLine, Value = "+" + d, Signed = d, Summed = true });
                else if (devMission) { r.NotBanked = true; r.Lines.Add(new Line { Label = PlayerWords.NotBanked, Value = "−" + Mathf.Abs(d), Signed = d, Summed = true }); }
                else r.Lines.Add(new Line { Label = PlayerWords.SweepShareLine, Value = "−" + Mathf.Abs(d), Signed = d, Summed = true });   // a Sweep pays part (Rules.SweepPay): not a dev mission
            }
            if (newMonsters > 0) r.Lines.Add(new Line { Label = NewMonstersLine(newMonsters), Value = "" });   // kr0 2026-11-20 on GDD-D140: "note this in the raid receipt"; a full receipt drops it after the floor and crate lines, never a scrap line
            if (cubesLost > 0 && !s.Liberation) r.Lines.Add(new Line { Label = PlayerWords.FloorLine, Value = $"{cubesLost} {PlayerWords.Lost}" });   // P2 (DP-12): no PODS LOST at LIBERATED
            if (crate != 0) r.Lines.Add(new Line { Label = PlayerWords.CrateLine(ItemInfo.ItemName(crate)), Value = PlayerWords.Kept });
            for (int i = r.Lines.Count - 1; i >= 0 && r.Lines.Count > MaxLines; i--) if (!r.Lines[i].Summed) r.Lines.RemoveAt(i);   // a full receipt drops the floor and crate lines before any scrap line
            if (r.Lines.Count > MaxLines) r.Lines.RemoveRange(MaxLines, r.Lines.Count - MaxLines);
            return r;
        }

        /// QA U7 (2026-12-06): a count line's scrap carries its sign like every other scrap line ("Kills ×17 ... +39"), so the value never reads as a second count.
        public static string ScrapValue(int n) => n > 0 ? "+" + n : n < 0 ? "−" + (-n) : "0";

        /// Dao's row: "DAO PAYS · 14 boards" (the value column carries "+X"); a single board is "1 board".
        public static string DaoLine(int boards) => $"DAO PAYS · {boards} {(boards == 1 ? "board" : "boards")}";

        /// The NEW row: "NEW · 2 posters" (the value column carries the bonus, "+18").
        /// The receipt line: the poster bonus this extract paid (it counts cuts filed in earlier lost raids too, which the NEW strip does not).
        public static string NewPostersLine(int n) => $"POSTER BONUS ×{n}";

        /// The bestiary row (not scrap): "NEW IN BESTIARY · 2", the monsters this extract banked for the first time.
        public static string NewMonstersLine(int n) => $"NEW IN BESTIARY · {n}";

        /// Under the receipt (GDD-D140/D141): "Collection: 3 of 14", and the monsters first killed this raid, by name; null when this raid tore
        /// no board and met no new monster (a quiet raid keeps the report as it was).
        public static string CollectionLine(int posters, int newMonsters, int boardsThisRaid)
        {
            if (boardsThisRaid <= 0 && (newMonsters & Collection.MonsterMaskAll) == 0) return null;
            var line = $"Collection: {Collection.Count(posters & Collection.PosterMaskAll)} of {Collection.PosterCuts}";
            if ((newMonsters & Collection.MonsterMaskAll) == 0) return line;
            var sb = new StringBuilder(line).Append(" · new in the bestiary: ");
            bool first = true;
            for (int i = 0; i < Collection.Monsters; i++) if (Collection.Has(newMonsters, i)) { sb.Append(first ? "" : ", ").Append(CollectionScreen.MonsterName(i)); first = false; }
            return sb.ToString();
        }

        // ---- the NEW strip (juicer, GDD-D140): the cuts this extract collected, pinned beside the receipt one by one once the count has
        // landed, each a small picture from the boards atlas (lettering cropped, as the collection shows them) with a sticker slap.

        public const int StripMax = 8; public const float StripW = 104f, StripH = 124f, StripDelay = CountTime + 0.15f, StripStagger = 0.12f, StripSlide = 0.22f, StripFrom = 90f;
        /// Where strip thumbnail j sits (two across, beside the receipt's right edge).
        public static Vector2 StripPos(int j) => new Vector2(420 + (j % 2) * (StripW + 14), 300 - (j / 2) * (StripH + 18));
        /// A thumbnail's progress (0 hidden, 1 pinned) at time t since the report opened; reduced effects: pinned at once.
        public static float StripIn(float t, int j, bool reduced) => reduced ? 1f : Mathf.Clamp01((t - StripDelay - j * StripStagger) / StripSlide);
        readonly RawImage[] strip = new RawImage[StripMax]; readonly CanvasGroup[] stripGroup = new CanvasGroup[StripMax];
        Text stripHead; float stripT; int stripN, stripSlapped;
        /// Tests: the thumbnails on the strip now.
        public int StripShown => stripN;

        // kr0 2026-12-01 (239269dd): "click on new art and get an enlarged preview without leaving this screen". The collection's large view, here.
        readonly int[] stripCut = new int[StripMax]; readonly Text[] stripNo = new Text[StripMax];   // 28f59145: the title card's number, shown when the picture cannot be drawn
        RectTransform newDetail, newDetailCard; RawImage newDetailPic; Text newDetailName, newDetailNo;
        /// The refs the strip draws from: the cached asset, else one fresh Resources.Load (a stale null must never leave a blank tile).
        static Dressing.BoardRefs RefsNow() { var r = Dressing.BoardRefs.Load(); return r != null ? r : Resources.Load<Dressing.BoardRefs>("HlBoardRefs"); }   // report 08484338: Unity's null check, never ?? (a destroyed asset is not C# null)
        /// True when poster i has a real picture to draw: the refs, its atlas texture and a UV rect that is not the empty one (28f59145: a blank tile has none of these).
        public static bool PictureDrawable(Dressing.BoardRefs refs, int i)
            => refs != null && CollectionScreen.AtlasOf(refs, i) != null && CollectionScreen.PictureUv(refs, i, (StripW - 16) / (StripH - 16)).width > 0.01f;
        /// The number a poster carries, as the collection numbers it ("No. 3").
        public static string PosterNo(int i) => $"No. {(i < Collection.StateCuts ? i + 1 : i - Collection.StateCuts + 1)}";
        /// Tests: whether strip tile j draws a picture (false: its title card shows).
        public bool StripHasPicture(int j) => j >= 0 && j < stripN && strip[j].enabled;
        public string StripNumber(int j) => j >= 0 && j < stripN && stripNo[j].gameObject.activeSelf ? stripNo[j].text : null;
        public bool NewDetailOpen => newDetail != null && newDetail.gameObject.activeSelf;
        void BuildNewDetail(RectTransform root)
        {
            var back = HlUi.Img(root, "NewDetail", null, new Color(0.02f, 0.015f, 0.05f, 0.92f), Vector2.zero, new Vector2(4000, 3000), Mid);
            newDetail = back.rectTransform; back.raycastTarget = true;
            var b = back.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => CloseDetail());
            var pic = new GameObject("NewDetailPicture", typeof(RectTransform), typeof(RawImage)); pic.transform.SetParent(newDetail, false);
            var rt = (RectTransform)pic.transform; rt.anchorMin = rt.anchorMax = rt.pivot = Mid; rt.anchoredPosition = new Vector2(0, 30);
            newDetailPic = pic.GetComponent<RawImage>(); newDetailPic.raycastTarget = false;
            newDetailCard = HlUi.Img(newDetail, "NewDetailCard", HlUi.Panel, HlUi.Paper, new Vector2(0, 30), new Vector2(620, 780), Mid).rectTransform; newDetailCard.GetComponent<Graphic>().raycastTarget = false;
            newDetailNo = HlUi.Label(newDetailCard, "", 96, HlUi.Ink0, Vector2.zero, new Vector2(560, 140), TextAnchor.MiddleCenter, true);
            newDetailCard.gameObject.SetActive(false);
            newDetailName = HlUi.Label(newDetail, "", 44, Color.white, new Vector2(0, -490), new Vector2(900, 60), TextAnchor.MiddleCenter, true, 2f);
            HlUi.Label(newDetail, "CLICK OR ESC TO CLOSE", 22, PInk.Hex("cfc8e0"), new Vector2(0, -535), new Vector2(900, 30), TextAnchor.MiddleCenter, false, 1.5f);
            newDetail.gameObject.SetActive(false);
        }

        /// Opens the strip's thumbnail j large; false when there is none.
        public bool OpenNew(int j)
        {
            if (j < 0 || j >= stripN || newDetail == null) return false;
            int i = stripCut[j]; var refs = RefsNow();
            bool pic = PictureDrawable(refs, i);
            newDetailPic.gameObject.SetActive(pic); newDetailCard.gameObject.SetActive(!pic); newDetailNo.text = PosterNo(i);
            int cut = System.Array.FindIndex(Dressing.BoardRefs.Cuts, c => c.Id == Collection.PosterIds[i]);
            float aspect = cut >= 0 ? Dressing.BoardRefs.Cuts[cut].PicAspect : (StripW - 16) / (StripH - 16);
            newDetailPic.texture = strip[j].texture; newDetailPic.uvRect = CollectionScreen.PictureUv(refs, i, aspect); newDetailPic.color = Color.white;
            float w = Mathf.Min(1300f, 880f * aspect), h = w / aspect;
            newDetailPic.rectTransform.sizeDelta = new Vector2(w, h);
            newDetailName.text = PosterNo(i);   // numbered as the collection numbers it
            newDetail.SetAsLastSibling(); newDetail.gameObject.SetActive(true);   // on top of the Crackdown stamp too
            return true;
        }

        /// Closes the large view; true if one was open (HlGame's Esc closes it before leaving the report).
        public bool CloseDetail() { bool was = NewDetailOpen; if (was) newDetail.gameObject.SetActive(false); return was; }

        void BuildNewStrip(RectTransform root)
        {
            stripHead = HlUi.Label(root, "NEW", 40, PInk.Pink, new Vector2(477, 405), new Vector2(240, 50), TextAnchor.MiddleCenter, true, 2.5f);
            for (int j = 0; j < StripMax; j++)
            {
                var card = HlUi.Img(root, "New poster " + j, HlUi.Panel, HlUi.Paper, StripPos(j), new Vector2(StripW, StripH), Mid);
                card.rectTransform.localRotation = Quaternion.Euler(0, 0, CollectionScreen.Tilt(j));
                card.raycastTarget = true;   // 28f59145: HlUi.Img draws with raycastTarget off, so the tile's Button never got a click
                stripGroup[j] = card.gameObject.AddComponent<CanvasGroup>();
                var go = new GameObject("Picture", typeof(RectTransform), typeof(RawImage)); go.transform.SetParent(card.rectTransform, false);
                var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = Mid; rt.sizeDelta = new Vector2(StripW - 16, StripH - 16);
                strip[j] = go.GetComponent<RawImage>(); strip[j].raycastTarget = false;
                stripNo[j] = HlUi.Label(card.rectTransform, "", 30, HlUi.Ink0, Vector2.zero, new Vector2(StripW - 12, 50), TextAnchor.MiddleCenter, true); stripNo[j].raycastTarget = false; stripNo[j].gameObject.SetActive(false);
                { int jj = j; var b = card.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => OpenNew(jj)); }   // 239269dd
                card.gameObject.SetActive(false);
            }
            stripHead.gameObject.SetActive(false);
        }

        void ShowNewStrip(int mask)
        {
            var refs = RefsNow();
            stripN = 0; stripT = 0f; stripSlapped = 0;
            for (int i = 0; i < Collection.PosterCuts && stripN < StripMax; i++)
            {
                if (!Collection.Has(mask, i)) continue;
                stripCut[stripN] = i;
                var img = strip[stripN];
                bool ok = PictureDrawable(refs, i);   // 28f59145: no picture, no blank tile: the poster's title card with its number
                if (!ok) Debug.LogWarning($"Hardlight: NEW poster {Collection.PosterIds[i]} has no picture (refs {(refs != null ? "ok" : "missing")}, atlas {(refs != null && CollectionScreen.AtlasOf(refs, i) != null ? "ok" : "missing")}); its title card shows");   // report 08484338: say why in the F2 logs
                img.enabled = ok; stripNo[stripN].text = PosterNo(i); stripNo[stripN].gameObject.SetActive(!ok);
                img.texture = CollectionScreen.AtlasOf(refs, i); img.color = refs != null ? Color.white : CollectionScreen.Shadow;   // an ad's thumbnail from the Commerce atlas
                img.uvRect = CollectionScreen.PictureUv(refs, i, (StripW - 16) / (StripH - 16));
                { int sgCut = System.Array.FindIndex(Dressing.BoardRefs.Cuts, x => x.Id == Collection.PosterIds[i]); img.rectTransform.sizeDelta = sgCut >= 0 && Dressing.BoardRefs.Cuts[sgCut].Slogan ? Dressing.BoardRefs.Contain(Dressing.BoardRefs.Cuts[sgCut], new Vector2(StripW - 16, StripH - 16)) : new Vector2(StripW - 16, StripH - 16); }
                stripN++;
            }
            for (int j = 0; j < StripMax; j++) stripGroup[j].gameObject.SetActive(j < stripN);
            stripHead.gameObject.SetActive(stripN > 0);
            PoseStrip();
        }

        void PoseStrip()
        {
            bool reduced = Feel.FeelSettings.Reduced;
            for (int j = 0; j < stripN; j++)
            {
                float p = StripIn(stripT, j, reduced), e = 1f - (1f - p) * (1f - p);
                stripGroup[j].alpha = p;
                ((RectTransform)stripGroup[j].transform).anchoredPosition = StripPos(j) + new Vector2((1f - e) * StripFrom, 0);
                if (p > 0f && j >= stripSlapped) { stripSlapped = j + 1; if (!reduced || j == 0) Feel.UiSfx.Play(Feel.UiCues.Sticker); }   // one slap per thumbnail as it starts in (reduced: one for the lot)
            }
        }

        /// The lifetime tally under the receipt (CampaignSave.Records.Torn, banked on extract); null when this raid tore nothing.
        public static string TornLine(int boardsThisRaid, int tornAllTime) => boardsThisRaid > 0 ? $"Torn, all time: {tornAllTime}" : null;

        /// The sum of the scrap lines (a receipt adds up: tests hold it to BANKED).
        public static int Sum(ReceiptData r) { int n = 0; foreach (var l in r.Lines) if (l.Summed) n += l.Signed; return n; }

        /// The destroyed card's three lines (ASSET-061 c, said plainly): LOST (the raid's scrap and the crate item, the climb back to resetTo),
        /// KEPT (every part, upgrade and the bank), and how far the climb got (LEVEL, the GDD's word; canon said RAID).
        public static (string lost, string kept, string reached) DestroyedLines(Snap s, int level, int wave, int bank, int resetTo = 1)
        {
            string lost = PlayerWords.DestroyedLost(Mathf.Max(0, s.Carried), Mathf.Max(1, resetTo), s.CrateItem != 0 ? ItemInfo.ItemName(s.CrateItem) : null);
            return (lost, PlayerWords.DestroyedKept(bank), s.Uplink ? PlayerWords.DestroyedReachedStage(s.Stage, s.Relays, s.Boss) : PlayerWords.DestroyedReached(Mathf.Max(1, level), Mathf.Max(1, wave)));   // GDD-D228 (5): an Uplink raid by stage
        }

        /// The OP LOST card (GDD-D158, Campaign.LoseOp; juicer 2026-11-21, fun criterion "OP LOST reads as fair: it shows what was kept"):
        /// LOST names the mission's scrap (and crate), the op's route, its Crackdown tier (crackLost: the raid's end meter, when above 0) and
        /// its Stolen plans (plans: the raid fought with exposed types); KEPT lists everything that stays: the bank, parts, vows, stall goods,
        /// unlocks and the collection. The big line says OP LOST and where the op starts again (stepNow: its step after the loss, step 1;
        /// a stop already met is named by its type through camp, never UNKNOWN). A wave count only for an Uplink raid (a Convoy or a Strike has no waves).
        public static (string lost, string kept, string reached) OpDestroyedLines(Snap s, OpStamp op, int stepNow, int bank, int crackLost = 0, bool plans = false, Campaign camp = null)
        {
            var def = Ops.Get(op.OpId);
            int to = def != null ? Mathf.Clamp(stepNow, 0, def.Route.Length - 1) : 0;
            string toName = def != null ? OpFlow.Name(def.Route[to]).ToUpperInvariant() : "?";
            var prog = camp != null ? camp.Progress : null;   // op 2 playthrough: a stop already met is named by its type (Night Bazaar), never UNKNOWN
            if (def != null && def.Route[to] == StepKind.Unknown && prog != null && prog.InOp && prog.Op == op.OpId)
            { var t = Stops.TypeAt(prog.OpSeed, prog.Run, def.Route, to); if (t.HasValue) toName = Stops.Title(t.Value).ToUpperInvariant(); }
            string wave = op.Kind == StepKind.Uplink && s.Uplink && s.Stage > 0 ? $" ({PlayerWords.StageWords(s.Stage, s.Relays, s.Boss).ToLowerInvariant()})"   // GDD-D228 (5): how far, by stage
                : op.Kind == StepKind.Uplink && !s.Uplink && s.Wave > 0 ? $" (wave {s.Wave})" : "";
            string lost = OpLostLine(Mathf.Max(0, s.Carried), s.CrateItem != 0 ? ItemInfo.ItemName(s.CrateItem) : null, wave, crackLost > 0 ? HlTune.CrackTierOf(crackLost) : 0, plans);
            string reached = $"{PlayerWords.OpLost} · BACK TO STEP {to + 1} {toName}";
            return (lost, OpLostKept(bank), reached);
        }

        /// <summary>The OP LOST card's LOST line as one clean list (QA 2026-11-30: "...and the salvage crate's the third Netsight slot, the op's route..."):
        /// "LOST: 102 mission scrap, the salvage crate's item (the third Netsight slot), the op's route (at the hack), its Alert Level 1 and its Stolen plans".</summary>
        public static string OpLostLine(int scrap, string crateItem, string routeSuffix, int alertLevel, bool plans)
        {
            var items = new List<string> { scrap + " mission scrap" };
            if (crateItem != null) items.Add($"the salvage crate's item ({crateItem})");
            items.Add("the op's route" + routeSuffix);
            if (alertLevel > 0) items.Add("its Alert Level " + alertLevel);
            if (plans) items.Add("its Stolen plans");
            string list = items.Count == 1 ? items[0] : string.Join(", ", items.GetRange(0, items.Count - 1)) + " and " + items[items.Count - 1];
            return "<b>LOST:</b> " + list;
        }

        /// <summary>What a lost op keeps (GDD-D158 (6)): "KEPT: 340 banked scrap, your parts, vows, stall goods, unlocks and collection".</summary>
        public static string OpLostKept(int bank) => $"<b>KEPT:</b> {bank} banked scrap, your parts, vows, stall goods, unlocks and collection";

        /// A partner's line in co-op: their colour and name, made it out, went down or still in the raid (I left), and the scrap they carried.
        public static string PartnerLine(PartnerRow p, string name)
            => $"<color=#{ColorUtility.ToHtmlStringRGB(PartnerCard.SlotColour(p.Slot))}><b>{name}</b></color> {PartnerState(p)} · {p.Scrap} scrap carried";

        /// Where a partner ended: down, out, or (the raid over for everyone, no extract) the kill switch fired or the mission lost; else still in it.
        public static string PartnerState(PartnerRow p) => p.Down ? "went down" : p.Extracted ? "made it out" : p.Impounded ? "kill switch fired" : p.RaidLost ? "mission lost" : "still in the mission";

        public struct WaveRow { public int Wave, Kills, Perfect, Scrap; public float Dealt, Taken, Time; }

        /// The report's numbers for one pilot, copied out of the raid (Total is a fresh record, Rows a fresh list).
        public struct PartnerRow { public int Slot; public bool Down, Extracted, RaidLost, Impounded; public int Scrap; }
        public sealed class Snap
        {
            public int Slot; public WaveStats Total; public List<WaveRow> Rows; public List<PartnerRow> Partners = new List<PartnerRow>();
            public bool Impounded, Delivered;   // a Convoy's clock ran out (GDD-D161), the truck got out
            public bool TruckLost;   // a Convoy's truck was destroyed (the raid is lost with the mech alive)
            public int Wave, Carried, CrateItem, Level;   // UI S4: the wave reached, the scrap this pilot carried and its crate item (the destroyed card)
            public bool Uplink; public int Stage, Relays; public string Boss;   // GDD-D228: an Uplink raid with splice responses, its stage reached (Raid.UplinkStage) and its relays
            public int Bounty; public bool Liberation;   // P2 (DP-12): a Liberation's bounty this pilot got (it rides in ScrapPay), and the mission was a Liberation
        }

        /// P2 (DP-12): the receipt's bounty line ("MISSION BOUNTY +30").
        public const string BountyLine = "MISSION BOUNTY";
        /// P2 (DP-12): the receipt's sub line, KREW GARAGE, only when the report goes back to the garage (an op's report goes to the map or a stop).
        public static bool SubLineShown(bool opRaid) => !opRaid;

        /// The end snapshot with the partners (co-op): this pilot's numbers at `slot` and one row for every other mech.
        public static Snap Snapshot(Raid r, int slot)
        {
            var s = Snapshot(r != null ? r.Stats : null, slot);
            if (r == null) return s;
            s.TruckLost = r.Truck != null && !r.Truck.Alive && r.State == RaidState.Lost;
            bool lost = r.State == RaidState.Lost, anyAlive = false; foreach (var m in r.Mechs) if (!m.Dead) anyAlive = true;
            s.Impounded = r.Truck != null && r.Truck.Alive && lost && r.RaceOn && !r.Delivered && anyAlive;   // the fuse or budget ran out: the truck lives, the mission is lost
            s.Delivered = r.Truck != null && r.Delivered && r.State == RaidState.Extracted;
            s.Wave = r.Wave; s.Uplink = r.Responses; s.Stage = r.UplinkStage; s.Relays = r.RelaysPlaced; s.Boss = ExtractHud.BossKindOf(r) == BossKind.Warden ? "WARDEN" : "JUGGERNAUT"; s.Level = r.LevelNo;
            s.Liberation = r.Spec != null && r.Spec.Kind == RaidKind.Liberation;
            s.Bounty = r.Liberated && s.Slot < r.Mechs.Count && !r.Mechs[s.Slot].Dead ? r.LibBounty : 0;
            if (s.Slot < r.Mechs.Count) { s.Carried = r.Mechs[s.Slot].Scrap; s.CrateItem = r.Mechs[s.Slot].CrateItem; }
            bool out_ = r.State == RaidState.Extracted;   // the team extracted (an abandon leaves the partner still fighting)
            for (int i = 0; i < r.Mechs.Count; i++) if (i != s.Slot) s.Partners.Add(new PartnerRow { Slot = i, Down = r.Mechs[i].Dead, Extracted = out_ && !r.Mechs[i].Dead, RaidLost = lost, Impounded = s.Impounded, Scrap = r.Mechs[i].Scrap });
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
        public static List<WaveRow> WaveRows(RaidStats stats, int slot)
        {
            var rows = new List<WaveRow>();
            if (stats == null || stats.Players.Length == 0) return rows;
            slot = Mathf.Clamp(slot, 0, stats.Players.Length - 1);
            var mine = stats.Players[slot]; var clock = stats.Players[0];
            int n = Mathf.Max(mine.Count, clock.Count);
            for (int i = 0; i < n; i++)
            {
                var w = i < mine.Count ? mine[i] : null;
                float time = i < clock.Count ? clock[i].Time : 0f;
                var row = new WaveRow { Wave = i + 1, Time = time };
                if (w != null) { row.Kills = w.Kills; row.Dealt = w.Dealt; row.Taken = w.Taken; row.Perfect = w.Perfect; row.Scrap = w.ScrapKills + w.ScrapCollapse + w.ScrapPay; }
                bool ran = time > 0f || row.Kills > 0 || row.Dealt > 0f || row.Taken > 0f || row.Scrap > 0;
                if (ran) rows.Add(row);
            }
            return rows;
        }

        // The salvage crate in the report (GDD-D88): the item carried out (kept in the garage, marked New) and a crate left on the street.
        /// The highlights block: kills, combo, Perfect, chunks, spans and pods, then the salvage crate lines, then what was left on the floor
        /// at the extract (GDD-D101: floor cubes are lost), when anything was. (Off the screen since S4; kept for its tests.)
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
        public static string AffordLine(IReadOnlyList<string> names)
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
            TickCrack(Time.unscaledDeltaTime);
            if (stripN > 0 && stripT <= StripDelay + StripMax * StripStagger + StripSlide) { stripT += Time.unscaledDeltaTime; PoseStrip(); }
            if (!counting) return;
            t += Time.unscaledDeltaTime;
            ShownBank = (int)Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / CountTime));
            if (t >= CountTime) { counting = false; ShownBank = to; }
            bank.text = ShownTake.ToString();
        }

        public void Skip() { if (crackT < CrackSettled) { crackT = CrackSettled; PoseCrack(); } if (counting) { counting = false; ShownBank = to; bank.text = ShownTake.ToString(); } if (stripN > 0 && stripT < StripDelay) { stripT = StripDelay; PoseStrip(); } }
        /// Where BACK TO THE GARAGE and NEW CLIMB go: the garage (a death already put the climb back to level 1); tests swap it.
        public System.Action Leave;
        void Continue() { Skip(); if (Leave != null) Leave(); else game.ShowGarage(); }
    }
}
