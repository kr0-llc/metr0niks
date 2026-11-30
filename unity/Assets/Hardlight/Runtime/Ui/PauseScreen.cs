using System.Collections.Generic;
using System.Text;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The pause as canon pause-v1 (ASSET-060 r1-a, kr0's keep 2026-11-14): three paper panels over the dimmed raid. Left: PAUSED with
    // RESUME, SETTINGS, ABANDON RAID (asks once: it counts as a death) and the tips row. Middle: the yellow contract note (name, what to
    // do, progress, pay, DONE or FAILED, then the level, district and condition) and one SAVE CODE button (kr0 2026-11-16: "hide it,
    // clickable button": it copies the code and shows it short). Right: CONTROLS as key caps for the fitted parts and the open cast slots.
    // A plain view: it reads the raid and never writes a rule.
    public sealed class PauseScreen : MonoBehaviour
    {
        HlGame game;
        public RectTransform Root { get; private set; }     // the juicer slides this in
        public RectTransform Card { get; private set; }     // the contract note
        public Text ContractName, ContractDesc, ContractStatus, Reward, LevelLine, Warning, NetLine, CodeLine;
        /// GDD-D185 (6): the mission's condition and twist under the contract note, each a name and its line. The twist row hides on a Convoy or a Sabotage.
        public Text ConditionName, ConditionDesc, TwistName, TwistDesc;
        public RectTransform Modifiers { get; private set; }
        public RectTransform CodePanel { get; private set; }
        public bool TwistRowShown => TwistName != null && TwistName.transform.parent.gameObject.activeSelf;
        public bool ConditionRowShown => ConditionName != null && ConditionName.transform.parent.gameObject.activeSelf;
        public bool ModifiersShown => Modifiers != null && Modifiers.gameObject.activeSelf;
        public Image Shade { get; private set; }
        public const float ShadeSolo = 0.55f, ShadeNet = 0.22f;   // co-op keeps running under the menu: a lighter dim
        public HlUi.Bar Progress;
        Button resume, settings, abandon, confirm, keep;
        public Button SaveCode { get; private set; }
        public Button TipsToggle { get; private set; }
        public Button TipsReset { get; private set; }
        /// GDD-D213 (4): SKIP TRAINING, shown only while First Light's beats run (HlGame.Training); ends them and marks the pilot trained.
        public Button SkipTraining { get; private set; }
        /// P2 (GF-5): the SKIP TRAINING button under ABANDON MISSION (to -178), and the tips row moved down under it.
        public const float SkipY = -222f, SkipH = 64f, TipsY = -294f;
        public bool SkipTrainingShown => SkipTraining != null && SkipTraining.gameObject.activeSelf;
        public Button SettingsButton => settings;
        public GameObject Default => resume.gameObject;
        public bool Confirming { get; private set; }
        RectTransform keysList; Loadout shownLoadout; int shownCast = -1;

        public static PauseScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlPause", 40);
            if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<PauseScreen>(); s.game = g; s.Build(); Loc.Follow(s, s.OnLang); s.Show(false); return s;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        // GDD-D192: a language switch rebuilds the key rows at the next Fill; the static words follow through LocBind
        void OnEnable() { OnLang(); }   // the switch itself reaches it through Loc.Follow (set in Create)
        void OnLang() { shownLoadout = null; if (TipsToggle != null) RefreshTips(); }

        void Build()
        {
            var root = HlUi.Node(transform, "Pause");
            Shade = HlUi.Img(root, "Shade", null, new Color(0.06f, 0.05f, 0.13f, ShadeSolo), Vector2.zero, new Vector2(4000, 3000), Mid);
            Root = HlUi.Node(root, "Panels");

            // left: the menu
            var menu = HlUi.Img(Root, "Menu", HlUi.Panel, HlUi.Paper, new Vector2(-600, 70), new Vector2(560, 700), Mid).rectTransform;
            LocBind.Bind(HlUi.Label(menu, Loc.T("pz.paused"), 110, HlUi.Ink0, new Vector2(0, 250), new Vector2(520, 130), TextAnchor.MiddleCenter, true), "pz.paused");
            NetLine = HlUi.Label(menu, "", 26, PInk.Pink, new Vector2(0, 172), new Vector2(520, 36), TextAnchor.MiddleCenter, true);
            resume = LocBind.Bind(HlUi.Button(menu, Loc.T("pz.resume"), new Vector2(0, 90), new Vector2(440, 96), PInk.Pink, () => game?.SetPaused(false), 52), "pz.resume");
            settings = LocBind.Bind(HlUi.Button(menu, Loc.T("pz.settings"), new Vector2(0, -26), new Vector2(440, 84), HlUi.Dark, () => { if (game != null) game.SettingsOpen = true; }, 44), "pz.settings");
            abandon = LocBind.Bind(HlUi.Button(menu, Loc.T("pz.abandon"), new Vector2(0, -136), new Vector2(440, 84), HlUi.Dark, () => SetConfirm(true), 44), "pz.abandon");
            Warning = LocBind.Bind(HlUi.Label(menu, Loc.T("pz.warning"), 30, HlUi.Ink0, new Vector2(0, -40), new Vector2(480, 120)), "pz.warning");
            confirm = LocBind.Bind(HlUi.Button(menu, Loc.T("pz.abandonyes"), new Vector2(-112, -150), new Vector2(210, 72), PInk.Pink, () => game?.Abandon(), 32), "pz.abandonyes");
            keep = LocBind.Bind(HlUi.Button(menu, Loc.T("pz.keep"), new Vector2(112, -150), new Vector2(210, 72), HlUi.Dark, () => SetConfirm(false), 26), "pz.keep");
            // Teaching (GDD-D90): "Show tips" switches the moment tips; "Reset tips" lets the seen ones show again
            TipsToggle = HlUi.Word(menu, "", new Vector2(-110, TipsY), () => { TipSettings.Show = !TipSettings.Show; RefreshTips(); }, 30, HlUi.Ink0, false);
            TipsReset = HlUi.Word(menu, Loc.T("pz.tipsreset"), new Vector2(120, TipsY), () => { TipSettings.ResetSeen(); RefreshTips(true); }, 30, PInk.Pink, false);
            // P2 (GF-5): SKIP TRAINING is a button like the others (it was a pale text link)
            SkipTraining = LocBind.Bind(HlUi.Button(menu, Loc.T("pz.skiptraining"), new Vector2(0, SkipY), new Vector2(440, SkipH), HlUi.Dark, () => game?.SkipTraining(), 36), "pz.skiptraining");
            SkipTraining.gameObject.SetActive(false);

            // middle: the contract note and the save code
            Card = HlUi.Img(Root, "Contract", HlUi.Panel, HlUi.Note, new Vector2(20, 205), new Vector2(580, 430), Mid).rectTransform;
            LocBind.Bind(HlUi.Label(Card, Loc.T("pz.contract"), 40, PInk.Pink, new Vector2(-110, 168), new Vector2(320, 50), TextAnchor.MiddleLeft, true), "pz.contract");
            ContractStatus = HlUi.Label(Card, "", 40, PInk.Pink, new Vector2(150, 168), new Vector2(220, 50), TextAnchor.MiddleRight, true);
            ContractName = HlUi.Label(Card, "", 46, HlUi.Ink0, new Vector2(0, 112), new Vector2(530, 60), TextAnchor.MiddleLeft, true);
            ContractDesc = HlUi.Label(Card, "", 28, HlUi.Ink0, new Vector2(0, 46), new Vector2(530, 76), TextAnchor.UpperLeft);
            Progress = HlUi.MakeBar(Card, "", new Vector2(0, -28), 530);
            Progress.Now.color = HlUi.Done;
            { var v = Progress.Value; v.rectTransform.SetParent(Card, false); v.rectTransform.anchoredPosition = new Vector2(0, -70); v.rectTransform.sizeDelta = new Vector2(530, 34); v.alignment = TextAnchor.MiddleLeft; }
            Reward = HlUi.Label(Card, "", 26, HlUi.Ink0, new Vector2(0, -112), new Vector2(530, 44), TextAnchor.MiddleLeft);
            LevelLine = HlUi.Label(Card, "", 26, HlUi.Ink0, new Vector2(0, -170), new Vector2(530, 70), TextAnchor.UpperLeft);
            Modifiers = HlUi.Img(Root, "Modifiers", HlUi.Panel, HlUi.Paper, new Vector2(20, ModTop - ModRows / 2f), new Vector2(580, ModRows), Mid).rectTransform;
            ModRow(Modifiers, "ConditionRow", "pz.condition", ModRowY, out ConditionName, out ConditionDesc);
            ModRow(Modifiers, "TwistRow", "pz.twist", -ModRowY, out TwistName, out TwistDesc);
            var code = CodePanel = HlUi.Img(Root, "Code", HlUi.Panel, HlUi.Dark, new Vector2(20, -334), new Vector2(580, 150), Mid).rectTransform;
            SaveCode = HlUi.Button(code, Loc.T("pz.savecode"), new Vector2(0, 22), new Vector2(360, 72), PInk.Pink, CopyCode, 40);
            CodeLine = HlUi.Label(code, "", 24, PInk.Cyan, new Vector2(0, -42), new Vector2(540, 36));

            // right: the keys
            var keys = HlUi.Img(Root, "Controls", HlUi.Panel, HlUi.Paper, new Vector2(600, 70), new Vector2(560, 700), Mid).rectTransform;
            LocBind.Bind(HlUi.Label(keys, Loc.T("pz.controls"), 56, HlUi.Ink0, new Vector2(-40, 290), new Vector2(440, 70), TextAnchor.MiddleLeft, true), "pz.controls");
            keysList = HlUi.Node(keys, "Keys"); keysList.offsetMin = new Vector2(36, 30); keysList.offsetMax = new Vector2(-30, -110);
            var col = keysList.gameObject.AddComponent<VerticalLayoutGroup>(); col.spacing = 10; col.childAlignment = TextAnchor.UpperLeft;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            SetConfirm(false);
        }

        // The Modifiers panel (slice A review items 2 and 3): its top ModGap under the contract note (whose bottom is at -10), two rows tall with
        // the twist, one row tall with one, hidden with none (ShowModRows), so the Code panel under it never touches it.
        public const float ModGap = 8f, ModTop = -10f - ModGap, ModRows = 230f, ModRow1 = 118f, ModRowY = 57f;

        // One modifier row: a pink header, the name beside it, and the line under (up to two lines, best-fit down to 20).
        static void ModRow(RectTransform panel, string id, string headKey, float y, out Text name, out Text desc)
        {
            var row = HlUi.Node(panel, id); row.anchorMin = row.anchorMax = Mid; row.pivot = Mid; row.anchoredPosition = new Vector2(0, y); row.sizeDelta = new Vector2(560, 110);
            LocBind.Bind(HlUi.Label(row, Loc.T(headKey), 24, PInk.Pink, new Vector2(-170, 40), new Vector2(200, 34), TextAnchor.MiddleLeft, true), headKey);
            name = HlUi.Label(row, "", 38, HlUi.Ink0, new Vector2(90, 40), new Vector2(360, 44), TextAnchor.MiddleLeft, true);
            desc = HlUi.Label(row, "", 26, HlUi.Ink0, new Vector2(0, -18), new Vector2(530, 64), TextAnchor.UpperLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.resizeTextForBestFit = true; desc.resizeTextMinSize = 20; desc.resizeTextMaxSize = 26;
        }

        // Shows or hides the condition and twist rows and sizes the panel to the rows it shows (a row alone is centred); with neither
        // (GDD-D215: none drawn for now) the panel itself is hidden, so no empty card shows.
        void ShowModRows(bool cond, bool twist)
        {
            ConditionName.transform.parent.gameObject.SetActive(cond);
            TwistName.transform.parent.gameObject.SetActive(twist);
            Modifiers.gameObject.SetActive(cond || twist);
            bool both = cond && twist;
            float h = both ? ModRows : ModRow1;
            Modifiers.sizeDelta = new Vector2(Modifiers.sizeDelta.x, h);
            Modifiers.anchoredPosition = new Vector2(Modifiers.anchoredPosition.x, ModTop - h / 2f);
            ((RectTransform)ConditionName.transform.parent).anchoredPosition = new Vector2(0, both ? ModRowY : 0f);
            ((RectTransform)TwistName.transform.parent).anchoredPosition = new Vector2(0, both ? -ModRowY : 0f);
        }

        /// The mission kind a raid plays, from its own spec (no spec: the plain Uplink raid). Slice A review item 1: never from the op stamp,
        /// so a dev Convoy or Sabotage outside an op hides its twist row too.
        public static StepKind KindOf(Raid r)
        {
            var k = r != null && r.Spec != null ? r.Spec.Kind : RaidKind.Uplink;
            return k == RaidKind.Convoy ? StepKind.Convoy : k == RaidKind.Strike ? StepKind.Strike : k == RaidKind.Liberation ? StepKind.Liberation : StepKind.Uplink;
        }

        /// The line under PAUSED in a paused co-op raid: who paused it (either pilot resumes).
        public static string NetLineFor(string pausedBy) => string.IsNullOrEmpty(pausedBy) ? "" : Loc.T("pz.pausedby", pausedBy);

        public static string TipsLabel(bool on) => Loc.T(on ? "pz.tipson" : "pz.tipsoff");

        void RefreshTips(bool reset = false)
        {
            HlUi.SetText(TipsToggle, TipsLabel(TipSettings.Show)); HlUi.FitWord(TipsToggle);
            HlUi.SetText(TipsReset, Loc.T(reset ? "pz.tipsdone" : "pz.tipsreset")); HlUi.FitWord(TipsReset);
        }

        void CopyCode()
        {
            if (game == null) return;
            game.CopyResumeCode();
            CodeLine.text = Loc.T("pz.copiedline", HlGame.ShortCode(game.ResumeCode()));
            HlUi.SetText(SaveCode, Loc.T("pz.copied"));
        }

        public void Show(bool on)
        {
            if (on) RefreshTips();
            if (on && !gameObject.activeSelf) { SetConfirm(false); CodeLine.text = ""; HlUi.SetText(SaveCode, Loc.T("pz.savecode")); }
            gameObject.SetActive(on);
        }

        public void SetConfirm(bool on)
        {
            Confirming = on;
            abandon.gameObject.SetActive(!on); settings.gameObject.SetActive(!on);
            TipsToggle.gameObject.SetActive(!on); TipsReset.gameObject.SetActive(!on);
            SkipTraining.gameObject.SetActive(!on && game != null && game.Training);
            Warning.gameObject.SetActive(on); confirm.gameObject.SetActive(on); keep.gameObject.SetActive(on);
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.SetSelectedGameObject(on ? keep.gameObject : resume.gameObject);
        }

        // Reads the live raid for the local pilot. net: the raid keeps running under the menu (a co-op pause the room refused, or my
        // partner resumed while my Settings were open); pausedBy: the co-op room is paused, by this name ("YOU" or the partner, GDD-D139).
        public void Fill(Raid r, int localIdx, bool net = false, string pausedBy = null, StepKind? kind = null)
        {
            var rules = r.Rules;
            int me = Mathf.Clamp(localIdx, 0, r.Mechs.Count - 1);
            { bool sk = !Confirming && !net && r.TutActive; if (SkipTraining.gameObject.activeSelf != sk) SkipTraining.gameObject.SetActive(sk); }   // GDD-D213: solo, while the beats run
            var sc = Shade.color; sc.a = net ? ShadeNet : ShadeSolo; Shade.color = sc;
            NetLine.text = net ? Loc.T("pz.keepsrunning", r.Mechs[me].Armor.ToString("0", System.Globalization.CultureInfo.InvariantCulture)) : NetLineFor(pausedBy);
            string where = WhereLine(r, game != null ? game.RaidOp : OpStamp.None);   // canon pause-v1: no seed
            if (r.Plan != null)
            {
                var c = r.Plan.Contract; int goal = LevelPlan.Goal(rules, c);
                ContractName.text = LevelPlan.Name(c);
                ContractDesc.text = LevelPlan.Desc(rules, c);
                ContractStatus.text = r.ContractDone ? Loc.T("pz.done") : ContractFailed(r) ? Loc.T("pz.failed") : "";
                ContractStatus.color = r.ContractDone ? HlUi.Done : PInk.Pink;
                Progress.Set(r.ContractProgress, r.ContractProgress, Mathf.Max(1, goal), true, LevelPlan.Progress(c, r.ContractProgress, goal));
                int pay = LevelPlan.Pay(rules, r.LevelNo), paidMe = me < r.Stats.Players.Length ? r.Stats.Total(me).ScrapContract : 0;
                Reward.text = r.ContractDone && paidMe > 0 ? Loc.T("pz.paid", paidMe) : r.ContractDone ? Loc.T("pz.paidall") : Loc.T("pz.reward", pay);
                LevelLine.text = where;
                ConditionName.text = LevelPlan.Name(r.Plan.Condition); ConditionDesc.text = SplashWords.ConditionLine(r.Plan, kind ?? KindOf(r));
                TwistName.text = SplashWords.TwistName(r.Plan.Twist); TwistDesc.text = SplashWords.TwistLine(r.Plan);
            }
            else
            {
                ContractName.text = Loc.T("pz.nocontract"); ContractDesc.text = Loc.T("pz.nocontractdesc"); ContractStatus.text = ""; Reward.text = "";
                Progress.Set(0, 0, 1, true, "");
                LevelLine.text = where;
                ConditionName.text = Loc.T("pz.none"); ConditionDesc.text = ""; TwistName.text = Loc.T("pz.none"); TwistDesc.text = "";
            }
            // GDD-D185 (2): a Convoy or a Sabotage has no twist, so its row is not shown; nor with no plan or Twist.None (review items 1, 5)
            ShowModRows(SplashWords.ConditionShown(r.Plan), SplashWords.TwistShown(kind ?? KindOf(r), r.Plan));   // GDD-D215: no condition, no row
            int cast = PlayerWords.CastSlots(game != null && game.Campaign != null ? game.Campaign.Save : null);
            var l = r.Mechs[me].Loadout;
            if (!ReferenceEquals(l, shownLoadout) || cast != shownCast) { shownLoadout = l; shownCast = cast; BuildKeys(l, cast); }
        }

        /// The pause's where line (GDD-D191, no alert text): "OP 2 · FOUNDRY BELT · Convoy" in an op, the district
        /// from the op the raid belongs to (DropSplash.Title) and the step's mission type; outside an op (the dev climb, a co-op climb room) the
        /// raid's own district alone. Never the old per-level names (DropSplash.DistrictName printed "Freight Yard" on op 2).
        public static string WhereLine(Raid r, OpStamp s)
        {
            if (s.IsOp && Ops.Get(s.OpId) != null) return DropSplash.Title(s) + " · " + OpFlow.Name(s.Kind);
            var d = r.Spec != null && r.Spec.Profile == Hardlight.Gen.ProfileId.FoundryBelt ? DistrictId.FoundryBelt : DistrictId.Undercity;
            return OpFlow.Name(d).ToUpperInvariant();
        }

        static bool ContractFailed(Raid r) => false;   // no contract fails mid-raid today: an unfinished one shows FAILED on the report only

        void BuildKeys(Loadout l, int cast)
        {
            for (int i = keysList.childCount - 1; i >= 0; i--) DestroyImmediate(keysList.GetChild(i).gameObject);
            foreach (var row in ControlRows(l, cast))
            {
                var line = HlUi.Node(keysList, "Row");
                var h = line.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 10; h.childAlignment = TextAnchor.MiddleLeft;
                h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
                line.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;
                foreach (var (key, word) in row)
                {
                    if (key != null) HlUi.KeyCap(line, key, 28);
                    var t = HlUi.Label(line, word, 30, HlUi.Ink0, Vector2.zero, new Vector2(10, 52), TextAnchor.MiddleLeft);
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
            }
        }

        /// The CONTROLS panel: rows of (key, word) pairs for the fitted parts and the open cast slots (2 or 3). A null key is a plain note.
        public static List<List<(string key, string word)>> ControlRows(Loadout l, int castSlots)
        {
            var rows = new List<List<(string, string)>>();
            void Row(params (string, string)[] pairs) => rows.Add(new List<(string, string)>(pairs));
            var gun = Parts.Get(l.Fitted[(int)Slot.ArmR]); var heavy = Parts.Get(l.Fitted[(int)Slot.ArmL]);
            var sh = Parts.Get(l.Fitted[(int)Slot.Shoulder]); var legs = Parts.Get(l.Fitted[(int)Slot.Legs]);
            Row(("WASD", Loc.T("pz.walk")));
            if (gun != null) Row(("LMB", gun.Name));
            if (heavy != null) Row(("RMB", heavy.Name + Loc.T(heavy.Heavy == HeavyKind.Plasma ? "pz.hold" : "pz.onring")));
            if (sh != null && sh.Active != ActiveKind.None) Row(("Q", sh.Name));
            if (legs != null && legs.NoDash) Row((null, Loc.T("pz.nodash", legs.Name)));
            else Row(("SHIFT", Loc.T("pz.dash")), ("SPACE", Loc.T("pz.jets")));
            Row(("TAB", Loc.T("pz.netsight")), (PlayerWords.CastCap(castSlots), Loc.T("pz.cast")));
            Row(("R", Loc.T("pz.trace")), (null, PlayerWords.Ping));   // the crew Ping is taught here and in the map legend (S3 review S1)
            Row(("E", Loc.T("pz.use")), ("ESC", Loc.T("pz.resumekey")));
            return rows;
        }

        // "LMB Minigun · RMB Pile-bunker (on the ATB ring) · Q Siege mortar · Shift dash · Space jets · Tab Netsight, 1 2 cast, R Trace" (keys from the loadout's slots)
        public static string ControlsLine(Loadout l)
        {
            var sb = new StringBuilder();
            var gun = Parts.Get(l.Fitted[(int)Slot.ArmR]); var heavy = Parts.Get(l.Fitted[(int)Slot.ArmL]);
            var sh = Parts.Get(l.Fitted[(int)Slot.Shoulder]); var legs = Parts.Get(l.Fitted[(int)Slot.Legs]);
            if (gun != null) sb.Append("<b>LMB</b> ").Append(gun.Name);
            if (heavy != null) sb.Append("  ·  <b>RMB</b> ").Append(heavy.Name).Append(heavy.Heavy == HeavyKind.Plasma ? " (hold)" : " (on the ATB ring)");
            if (sh != null && sh.Active != ActiveKind.None) sb.Append("  ·  <b>Q</b> ").Append(sh.Name);
            if (legs != null && legs.NoDash) sb.Append("  ·  no dash or jets (").Append(legs.Name).Append(')');
            else sb.Append("  ·  <b>Shift</b> dash  ·  <b>Space</b> jets");
            sb.Append("\n<b>Tab</b> Netsight  ·  <b>").Append(PlayerWords.CastKeyRow(PlayerWords.CastSlots(l))).Append("</b> cast  ·  <b>R</b> Trace  ·  <b>Esc</b> resume");
            return sb.ToString();
        }
    }
}
