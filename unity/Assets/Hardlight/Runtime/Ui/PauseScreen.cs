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
        public bool TwistRowShown => TwistName != null && TwistName.transform.parent.gameObject.activeSelf;
        public Image Shade { get; private set; }
        public const float ShadeSolo = 0.55f, ShadeNet = 0.22f;   // co-op keeps running under the menu: a lighter dim
        public HlUi.Bar Progress;
        Button resume, settings, abandon, confirm, keep;
        public Button SaveCode { get; private set; }
        public Button TipsToggle { get; private set; }
        public Button TipsReset { get; private set; }
        public Button SettingsButton => settings;
        public GameObject Default => resume.gameObject;
        public bool Confirming { get; private set; }
        RectTransform keysList; Loadout shownLoadout; int shownCast = -1;

        public static PauseScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlPause", 40);
            if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<PauseScreen>(); s.game = g; s.Build(); s.Show(false); return s;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        void Build()
        {
            var root = HlUi.Node(transform, "Pause");
            Shade = HlUi.Img(root, "Shade", null, new Color(0.06f, 0.05f, 0.13f, ShadeSolo), Vector2.zero, new Vector2(4000, 3000), Mid);
            Root = HlUi.Node(root, "Panels");

            // left: the menu
            var menu = HlUi.Img(Root, "Menu", HlUi.Panel, HlUi.Paper, new Vector2(-600, 70), new Vector2(560, 700), Mid).rectTransform;
            HlUi.Label(menu, "PAUSED", 110, HlUi.Ink0, new Vector2(0, 250), new Vector2(520, 130), TextAnchor.MiddleCenter, true);
            NetLine = HlUi.Label(menu, "", 26, PInk.Pink, new Vector2(0, 172), new Vector2(520, 36), TextAnchor.MiddleCenter, true);
            resume = HlUi.Button(menu, "RESUME", new Vector2(0, 90), new Vector2(440, 96), PInk.Pink, () => game?.SetPaused(false), 52);
            settings = HlUi.Button(menu, "SETTINGS", new Vector2(0, -26), new Vector2(440, 84), HlUi.Dark, () => { if (game != null) game.SettingsOpen = true; }, 44);
            abandon = HlUi.Button(menu, "ABANDON MISSION", new Vector2(0, -136), new Vector2(440, 84), HlUi.Dark, () => SetConfirm(true), 44);
            Warning = HlUi.Label(menu, "Counts as a death: this mission's scrap is lost.", 30, HlUi.Ink0, new Vector2(0, -40), new Vector2(480, 120));
            confirm = HlUi.Button(menu, "ABANDON", new Vector2(-112, -150), new Vector2(210, 72), PInk.Pink, () => game?.Abandon(), 32);
            keep = HlUi.Button(menu, "KEEP FIGHTING", new Vector2(112, -150), new Vector2(210, 72), HlUi.Dark, () => SetConfirm(false), 26);
            // Teaching (GDD-D90): "Show tips" switches the moment tips; "Reset tips" lets the seen ones show again
            TipsToggle = HlUi.Word(menu, "", new Vector2(-110, -262), () => { TipSettings.Show = !TipSettings.Show; RefreshTips(); }, 30, HlUi.Ink0, false);
            TipsReset = HlUi.Word(menu, "RESET TIPS", new Vector2(120, -262), () => { TipSettings.ResetSeen(); RefreshTips(true); }, 30, PInk.Pink, false);

            // middle: the contract note and the save code
            Card = HlUi.Img(Root, "Contract", HlUi.Panel, HlUi.Note, new Vector2(20, 205), new Vector2(580, 430), Mid).rectTransform;
            HlUi.Label(Card, "CONTRACT", 40, PInk.Pink, new Vector2(-110, 168), new Vector2(320, 50), TextAnchor.MiddleLeft, true);
            ContractStatus = HlUi.Label(Card, "", 40, PInk.Pink, new Vector2(150, 168), new Vector2(220, 50), TextAnchor.MiddleRight, true);
            ContractName = HlUi.Label(Card, "", 46, HlUi.Ink0, new Vector2(0, 112), new Vector2(530, 60), TextAnchor.MiddleLeft, true);
            ContractDesc = HlUi.Label(Card, "", 28, HlUi.Ink0, new Vector2(0, 46), new Vector2(530, 76), TextAnchor.UpperLeft);
            Progress = HlUi.MakeBar(Card, "", new Vector2(0, -28), 530);
            Progress.Now.color = HlUi.Done;
            { var v = Progress.Value; v.rectTransform.SetParent(Card, false); v.rectTransform.anchoredPosition = new Vector2(0, -70); v.rectTransform.sizeDelta = new Vector2(530, 34); v.alignment = TextAnchor.MiddleLeft; }
            Reward = HlUi.Label(Card, "", 26, HlUi.Ink0, new Vector2(0, -112), new Vector2(530, 44), TextAnchor.MiddleLeft);
            LevelLine = HlUi.Label(Card, "", 26, HlUi.Ink0, new Vector2(0, -170), new Vector2(530, 70), TextAnchor.UpperLeft);
            Modifiers = HlUi.Img(Root, "Modifiers", HlUi.Panel, HlUi.Paper, new Vector2(20, -128), new Vector2(580, 236), Mid).rectTransform;
            ModRow(Modifiers, "ConditionRow", "CONDITION", 62, out ConditionName, out ConditionDesc);
            ModRow(Modifiers, "TwistRow", "TWIST", -56, out TwistName, out TwistDesc);
            var code = HlUi.Img(Root, "Code", HlUi.Panel, HlUi.Dark, new Vector2(20, -334), new Vector2(580, 150), Mid).rectTransform;
            SaveCode = HlUi.Button(code, "SAVE CODE", new Vector2(0, 22), new Vector2(360, 72), PInk.Pink, CopyCode, 40);
            CodeLine = HlUi.Label(code, "", 24, PInk.Cyan, new Vector2(0, -42), new Vector2(540, 36));

            // right: the keys
            var keys = HlUi.Img(Root, "Controls", HlUi.Panel, HlUi.Paper, new Vector2(600, 70), new Vector2(560, 700), Mid).rectTransform;
            HlUi.Label(keys, "CONTROLS", 56, HlUi.Ink0, new Vector2(-40, 290), new Vector2(440, 70), TextAnchor.MiddleLeft, true);
            keysList = HlUi.Node(keys, "Keys"); keysList.offsetMin = new Vector2(36, 30); keysList.offsetMax = new Vector2(-30, -110);
            var col = keysList.gameObject.AddComponent<VerticalLayoutGroup>(); col.spacing = 10; col.childAlignment = TextAnchor.UpperLeft;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            SetConfirm(false);
        }

        // One modifier row: a pink header, the name beside it, and the line under (up to two lines).
        static void ModRow(RectTransform panel, string id, string head, float y, out Text name, out Text desc)
        {
            var row = HlUi.Node(panel, id); row.anchorMin = row.anchorMax = Mid; row.pivot = Mid; row.anchoredPosition = new Vector2(0, y); row.sizeDelta = new Vector2(560, 110);
            HlUi.Label(row, head, 24, PInk.Pink, new Vector2(-170, 40), new Vector2(200, 34), TextAnchor.MiddleLeft, true);
            name = HlUi.Label(row, "", 38, HlUi.Ink0, new Vector2(90, 40), new Vector2(360, 44), TextAnchor.MiddleLeft, true);
            desc = HlUi.Label(row, "", 26, HlUi.Ink0, new Vector2(0, -18), new Vector2(530, 64), TextAnchor.UpperLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// The line under PAUSED in a paused co-op raid: who paused it (either pilot resumes).
        public static string NetLineFor(string pausedBy) => string.IsNullOrEmpty(pausedBy) ? "" : "PAUSED BY " + pausedBy;

        public static string TipsLabel(bool on) => on ? "SHOW TIPS: ON" : "SHOW TIPS: OFF";

        void RefreshTips(bool reset = false)
        {
            HlUi.SetText(TipsToggle, TipsLabel(TipSettings.Show)); HlUi.FitWord(TipsToggle);
            HlUi.SetText(TipsReset, reset ? "TIPS RESET" : "RESET TIPS"); HlUi.FitWord(TipsReset);
        }

        void CopyCode()
        {
            if (game == null) return;
            game.CopyResumeCode();
            CodeLine.text = "copied " + HlGame.ShortCode(game.ResumeCode());
            HlUi.SetText(SaveCode, "COPIED");
        }

        public void Show(bool on)
        {
            if (on) RefreshTips();
            if (on && !gameObject.activeSelf) { SetConfirm(false); CodeLine.text = ""; HlUi.SetText(SaveCode, "SAVE CODE"); }
            gameObject.SetActive(on);
        }

        public void SetConfirm(bool on)
        {
            Confirming = on;
            abandon.gameObject.SetActive(!on); settings.gameObject.SetActive(!on);
            TipsToggle.gameObject.SetActive(!on); TipsReset.gameObject.SetActive(!on);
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
            var sc = Shade.color; sc.a = net ? ShadeNet : ShadeSolo; Shade.color = sc;
            NetLine.text = net ? $"The mission keeps running · armour {r.Mechs[me].Armor:0}" : NetLineFor(pausedBy);
            string where = WhereLine(r, game != null ? game.RaidOp : OpStamp.None);   // canon pause-v1: no seed
            if (r.Plan != null)
            {
                var c = r.Plan.Contract; int goal = LevelPlan.Goal(rules, c);
                ContractName.text = LevelPlan.Name(c);
                ContractDesc.text = LevelPlan.Desc(rules, c);
                ContractStatus.text = r.ContractDone ? "DONE" : ContractFailed(r) ? "FAILED" : "";
                ContractStatus.color = r.ContractDone ? HlUi.Done : PInk.Pink;
                Progress.Set(r.ContractProgress, r.ContractProgress, Mathf.Max(1, goal), true, LevelPlan.Progress(c, r.ContractProgress, goal));
                int pay = LevelPlan.Pay(rules, r.LevelNo), paidMe = me < r.Stats.Players.Length ? r.Stats.Total(me).ScrapContract : 0;
                Reward.text = r.ContractDone && paidMe > 0 ? $"Paid: +{paidMe} scrap into your mission scrap" : r.ContractDone ? "Done: paid to the pilots who were standing" : $"Reward: +{pay} scrap, kept only if you extract";
                LevelLine.text = where;
                ConditionName.text = LevelPlan.Name(r.Plan.Condition); ConditionDesc.text = SplashWords.ConditionLine(r.Plan);
                TwistName.text = SplashWords.TwistName(r.Plan.Twist); TwistDesc.text = SplashWords.TwistLine(r.Plan);
            }
            else
            {
                ContractName.text = "No contract"; ContractDesc.text = "This mission carries no contract."; ContractStatus.text = ""; Reward.text = "";
                Progress.Set(0, 0, 1, true, "");
                LevelLine.text = where;
                ConditionName.text = "None"; ConditionDesc.text = ""; TwistName.text = "None"; TwistDesc.text = "";
            }
            // GDD-D185 (2): a Convoy or a Sabotage has no twist, so its row is not shown (a climb or no op is an Uplink raid)
            var stamp = game != null ? game.RaidOp : OpStamp.None;
            TwistName.transform.parent.gameObject.SetActive(SplashWords.TwistShown(kind ?? (stamp.IsOp ? stamp.Kind : StepKind.Uplink)));
            int cast = PlayerWords.CastSlots(game != null && game.Campaign != null ? game.Campaign.Save : null);
            var l = r.Mechs[me].Loadout;
            if (!ReferenceEquals(l, shownLoadout) || cast != shownCast) { shownLoadout = l; shownCast = cast; BuildKeys(l, cast); }
        }

        /// The pause's where line (in the raid, so ALERT as the GDD glossary has it): "ALERT 2 · FOUNDRY BELT · Convoy" in an op, the district
        /// from the op the raid belongs to (DropSplash.Title) and the step's mission type; outside an op (the dev climb, a co-op climb room) the
        /// raid's own district alone. Never the old per-level names (DropSplash.DistrictName printed "Freight Yard" on op 2).
        public static string WhereLine(Raid r, OpStamp s)
        {
            string alert = $"<b>ALERT {r.LevelNo}</b> · ";
            if (s.IsOp && Ops.Get(s.OpId) != null) return alert + DropSplash.Title(s) + " · " + OpFlow.Name(s.Kind);
            var d = r.Spec != null && r.Spec.Profile == Hardlight.Gen.ProfileId.FoundryBelt ? DistrictId.FoundryBelt : DistrictId.Undercity;
            return alert + OpFlow.Name(d).ToUpperInvariant();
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
            Row(("WASD", "walk"));
            if (gun != null) Row(("LMB", gun.Name));
            if (heavy != null) Row(("RMB", heavy.Name + (heavy.Heavy == HeavyKind.Plasma ? " (hold)" : " on the ring")));
            if (sh != null && sh.Active != ActiveKind.None) Row(("Q", sh.Name));
            if (legs != null && legs.NoDash) Row((null, "no dash or jets on " + legs.Name));
            else Row(("SHIFT", "dash"), ("SPACE", "jets"));
            Row(("TAB", "Netsight"), (PlayerWords.CastCap(castSlots), "cast"));
            Row(("R", "Trace"), (null, PlayerWords.Ping));   // the crew Ping is taught here and in the map legend (S3 review S1)
            Row(("E", "use"), ("ESC", "resume"));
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
