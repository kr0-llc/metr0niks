using System.Text;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The pause (UI review pick A, kr0 2026-11-07: "we should be able to see the current contract when pressing esc"): ink paper over
    // a dimmed raid. Left: Resume, Settings, Abandon (with its warning). Right: the contract card (name, what to do, progress n of goal,
    // reward, DONE or FAILED), then level, condition and seed, then the keys for the fitted parts. Settings still opens the IMGUI drawer
    // (HlGame.SettingsGui) until the Settings B slice. A plain view: it reads the raid and never writes a rule.
    public sealed class PauseScreen : MonoBehaviour
    {
        HlGame game;
        public RectTransform Root { get; private set; }     // the juicer slides this in
        public RectTransform Card { get; private set; }     // the contract card
        public Text ContractName, ContractDesc, ContractStatus, Reward, LevelLine, Controls, Warning, NetLine;
        public Image Shade { get; private set; }
        public const float ShadeSolo = 0.55f, ShadeNet = 0.22f;   // co-op keeps running under the menu: a lighter dim
        public HlUi.Bar Progress;
        Button resume, settings, abandon, confirm, keep;
        public Button TipsToggle { get; private set; }
        public Button TipsReset { get; private set; }
        public GameObject Default => resume.gameObject;
        public bool Confirming { get; private set; }

        public static PauseScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlPause", 40);
            if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<PauseScreen>(); s.game = g; s.Build(); s.Show(false); return s;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "Pause");
            Shade = HlUi.Img(root, "Shade", null, new Color(0.06f, 0.05f, 0.13f, ShadeSolo), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            Root = HlUi.Node(root, "Panels");
            // left: the menu
            var menu = HlUi.Img(Root, "Menu", HlUi.Panel, HlUi.Paper, new Vector2(-520, 40), new Vector2(560, 640), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Label(menu, "PAUSED", 84, HlUi.Ink0, new Vector2(0, 236), new Vector2(520, 100), TextAnchor.MiddleCenter, true);
            NetLine = HlUi.Label(menu, "", 26, PInk.Pink, new Vector2(0, 182), new Vector2(520, 34), TextAnchor.MiddleCenter, true);
            resume = HlUi.Button(menu, "RESUME", new Vector2(0, 110), new Vector2(440, 84), PInk.Pink, () => game?.SetPaused(false), 44);
            settings = HlUi.Button(menu, "SETTINGS", new Vector2(0, 10), new Vector2(440, 72), HlUi.Dark, () => { if (game != null) game.SettingsOpen = true; }, 34);
            abandon = HlUi.Button(menu, "ABANDON RAID", new Vector2(0, -86), new Vector2(440, 72), HlUi.Dark, () => SetConfirm(true), 34);
            Warning = HlUi.Label(menu, "Abandon counts as a death: the raid's scrap is lost and the climb drops back.", 26, HlUi.Ink0, new Vector2(0, -96), new Vector2(480, 80));
            confirm = HlUi.Button(menu, "ABANDON", new Vector2(-112, -190), new Vector2(210, 66), PInk.Pink, () => game?.Abandon(), 30);
            keep = HlUi.Button(menu, "KEEP FIGHTING", new Vector2(112, -190), new Vector2(210, 66), HlUi.Dark, () => SetConfirm(false), 24);

            // right: the contract card, the level line, the controls
            Card = HlUi.Img(Root, "Contract", HlUi.Panel, HlUi.Paper, new Vector2(330, 140), new Vector2(980, 440), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Label(Card, "CONTRACT", 30, HlUi.Dark, new Vector2(-330, 172), new Vector2(280, 40), TextAnchor.MiddleLeft, true);
            ContractStatus = HlUi.Label(Card, "", 40, PInk.Pink, new Vector2(300, 172), new Vector2(320, 50), TextAnchor.MiddleRight, true);
            ContractName = HlUi.Label(Card, "", 64, HlUi.Ink0, new Vector2(0, 106), new Vector2(920, 80), TextAnchor.MiddleLeft, true);
            ContractDesc = HlUi.Label(Card, "", 34, HlUi.Ink0, new Vector2(0, 20), new Vector2(920, 90), TextAnchor.UpperLeft);
            Progress = HlUi.MakeBar(Card, "PROGRESS", new Vector2(0, -76), 920);
            // the progress text sat inside the 46 px bar, behind its fill and clipped (QA UX-3): it hangs under the bar now, full width
            { var v = Progress.Value; v.rectTransform.SetParent(Card, false); v.rectTransform.anchoredPosition = new Vector2(0, -112); v.rectTransform.sizeDelta = new Vector2(920, 34); v.alignment = TextAnchor.MiddleLeft; }
            Reward = HlUi.Label(Card, "", 30, HlUi.Ink0, new Vector2(0, -164), new Vector2(920, 50), TextAnchor.MiddleLeft);
            var lv = HlUi.Img(Root, "Level", HlUi.Panel, HlUi.Paper, new Vector2(330, -180), new Vector2(980, 160), new Vector2(0.5f, 0.5f)).rectTransform;
            LevelLine = HlUi.Label(lv, "", 28, HlUi.Ink0, Vector2.zero, new Vector2(930, 140), TextAnchor.MiddleLeft);
            var keys = HlUi.Img(Root, "Keys", HlUi.Panel, HlUi.Paper, new Vector2(330, -330), new Vector2(980, 100), new Vector2(0.5f, 0.5f)).rectTransform;
            Controls = HlUi.Label(keys, "", 24, HlUi.Ink0, Vector2.zero, new Vector2(930, 90), TextAnchor.MiddleLeft);
            // Teaching (GDD-D90): "Show tips" switches the first-raid cards and the moment tips; "Reset tips" lets the seen ones show again
            TipsToggle = HlUi.Button(menu, "", new Vector2(-112, -190), new Vector2(210, 66), HlUi.Dark, () => { TipSettings.Show = !TipSettings.Show; RefreshTips(); }, 24);
            TipsReset = HlUi.Button(menu, "RESET TIPS", new Vector2(112, -190), new Vector2(210, 66), HlUi.Dark, () => { TipSettings.ResetSeen(); RefreshTips(true); }, 24);
            SetConfirm(false);
        }

        public static string TipsLabel(bool on) => on ? "SHOW TIPS: ON" : "SHOW TIPS: OFF";

        void RefreshTips(bool reset = false)
        {
            HlUi.SetText(TipsToggle, TipsLabel(TipSettings.Show));
            HlUi.SetText(TipsReset, reset ? "TIPS RESET" : "RESET TIPS");
        }

        public void Show(bool on)
        {
            if (on) RefreshTips();
            if (on && !gameObject.activeSelf) SetConfirm(false);
            gameObject.SetActive(on);
        }

        void SetConfirm(bool on)
        {
            Confirming = on;
            abandon.gameObject.SetActive(!on); settings.gameObject.SetActive(!on);
            TipsToggle.gameObject.SetActive(!on); TipsReset.gameObject.SetActive(!on);
            Warning.gameObject.SetActive(on); confirm.gameObject.SetActive(on); keep.gameObject.SetActive(on);
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.SetSelectedGameObject(on ? keep.gameObject : resume.gameObject);
        }

        // Reads the live raid for the local pilot.
        public void Fill(Raid r, int localIdx, bool net = false)
        {
            var rules = r.Rules;
            int me = Mathf.Clamp(localIdx, 0, r.Mechs.Count - 1);
            var sc = Shade.color; sc.a = net ? ShadeNet : ShadeSolo; Shade.color = sc;
            NetLine.text = net ? $"The raid keeps running · armour {r.Mechs[me].Armor:0}" : "";
            if (r.Plan != null)
            {
                var c = r.Plan.Contract; int goal = LevelPlan.Goal(rules, c);
                ContractName.text = LevelPlan.Name(c);
                ContractDesc.text = LevelPlan.Desc(rules, c);
                ContractStatus.text = r.ContractDone ? "DONE" : ContractFailed(r) ? "FAILED" : "";
                ContractStatus.color = r.ContractDone ? PInk.Hex("1aa89c") : PInk.Pink;
                Progress.Set(r.ContractProgress, r.ContractProgress, Mathf.Max(1, goal), true, LevelPlan.Progress(c, r.ContractProgress, goal));
                int pay = LevelPlan.Pay(rules, r.LevelNo), paidMe = me < r.Stats.Players.Length ? r.Stats.Total(me).ScrapContract : 0;
                Reward.text = r.ContractDone && paidMe > 0 ? $"Paid: +{paidMe} scrap into your raid scrap." : r.ContractDone ? "Done: paid to the pilots who were standing." : $"Reward: +{pay} scrap into this raid's scrap, kept only if you extract.";
                LevelLine.text = $"<b>LEVEL {r.LevelNo}</b>  ·  wave {Mathf.Max(1, r.Wave)}  ·  seed {r.Seed}\n<b>{LevelPlan.Name(r.Plan.Condition)}</b>: {LevelPlan.Desc(r.Plan.Condition)}\n<b>Twist</b>: {LevelPlan.Desc(r.Plan.Twist)}";
            }
            else
            {
                ContractName.text = "No contract"; ContractDesc.text = "This raid carries no contract."; ContractStatus.text = ""; Reward.text = "";
                Progress.Set(0, 0, 1, true, "");
                LevelLine.text = $"<b>LEVEL {r.LevelNo}</b>  ·  wave {Mathf.Max(1, r.Wave)}  ·  seed {r.Seed}";
            }
            var m = r.Mechs[me];
            Controls.text = ControlsLine(m.Loadout);
        }

        static bool ContractFailed(Raid r) => false;   // commit 3b adds the failed state

        // "LMB Minigun · RMB Pile-bunker (on the ATB ring) · Q Siege mortar · Shift dash · Space jets · Tab Netsight, 1 and 2 cast, R Trace"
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
            sb.Append("\n<b>Tab</b> Netsight  ·  <b>1</b>, <b>2</b> cast  ·  <b>R</b> Trace  ·  <b>Esc</b> resume");
            return sb.ToString();
        }
    }
}
