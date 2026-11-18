using System.Text;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The rest stop (slice 6b; replaces the 6a IMGUI placeholder, same behaviour): the checkpoint is already written on arrival
    // (Campaign.CompleteRaid). A Safehouse repairs armour to full as far as the bank pays; a Bazaar stall or Salvage yard is not built yet
    // and says so. Continue moves on to the next step, Quit here saves and goes to the title (the op resumes at this stop).
    public sealed class SafehouseScreen : MonoBehaviour
    {
        HlGame game; string msg = "";
        public Text Title { get; private set; }
        public Text Sub { get; private set; }
        public Text RouteText { get; private set; }
        public Text Info { get; private set; }
        public Text Note { get; private set; }
        public Text Msg { get; private set; }
        public Button Repair { get; private set; }
        public Button Continue { get; private set; }
        public Button Quit { get; private set; }
        public GameObject Default => Continue.gameObject;
        HlUi.Bar armour; Button codeButton;
        static readonly Color PanelBack = PInk.Hex("f4ecdc");

        public static SafehouseScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlSafehouse", 30); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<SafehouseScreen>(); s.game = g; s.Build();
            c.gameObject.SetActive(false);
            return s;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "Safehouse");
            HlUi.Img(root, "Dim", null, new Color(0.02f, 0.03f, 0.06f, 0.55f), Vector2.zero, new Vector2(1920, 1080), new Vector2(0.5f, 0.5f));
            var p = HlUi.Img(root, "Panel", HlUi.Panel, PanelBack, Vector2.zero, new Vector2(780, 840), new Vector2(0.5f, 0.5f)).rectTransform;
            Title = HlUi.Label(p, "SAFEHOUSE", 60, HlUi.Ink0, new Vector2(0, 322), new Vector2(700, 70), TextAnchor.MiddleCenter, true);
            Sub = HlUi.Label(p, "", 24, HlUi.Ink0, new Vector2(0, 262), new Vector2(700, 36), TextAnchor.MiddleCenter);
            RouteText = HlUi.Label(p, "", 20, PInk.Hex("6a5a8a"), new Vector2(0, 218), new Vector2(720, 56), TextAnchor.MiddleCenter);
            Info = HlUi.Label(p, "Checkpoint saved here.", 22, HlUi.Ink0, new Vector2(0, 158), new Vector2(700, 32), TextAnchor.MiddleCenter);
            armour = HlUi.MakeBar(p, "ARMOUR", new Vector2(0, 90), 620);
            Note = HlUi.Label(p, "", 22, HlUi.Ink0, new Vector2(0, 30), new Vector2(700, 40), TextAnchor.MiddleCenter);
            Repair = HlUi.Button(p, "REPAIR", new Vector2(0, -40), new Vector2(460, 76), HlUi.Dark, () => DoRepair(), 26, false);
            Msg = HlUi.Label(p, "", 22, PInk.Pink, new Vector2(0, -112), new Vector2(700, 36), TextAnchor.MiddleCenter);
            Continue = HlUi.Button(p, "CONTINUE", new Vector2(0, -220), new Vector2(560, 100), PInk.Pink, () => DoContinue(), 44);
            codeButton = HlUi.Button(p, PlayerWords.SaveCodeCaps, new Vector2(0, -385), new Vector2(560, 40), HlUi.Paper, () => { if (game != null) { game.CopyResumeCode(); msg = "Save code copied."; Msg.text = msg; } }, 18, false);
            Quit = HlUi.Button(p, "QUIT HERE", new Vector2(0, -318), new Vector2(560, 56), HlUi.Paper, () => DoQuit(), 20, false);
        }

        public void Show(bool on)
        {
            if (on) msg = "";
            gameObject.SetActive(on);
            if (on) Refresh();
        }

        public void Refresh()
        {
            var c = game != null ? game.Campaign : null;
            if (c == null || c.CurrentOp == null || !c.AtRestStop) return;
            var p = c.Progress; var op = c.CurrentOp; var k = c.CurrentStep.Value;
            Title.text = OpFlow.Name(k).ToUpperInvariant();
            Sub.text = $"OP {op.Id} · {OpFlow.OpName(op.Id).ToUpperInvariant()} · STEP {p.Step + 1} OF {op.Route.Length}";
            RouteText.text = Route(op, p.Step);
            int now = c.ArmorNow(), max = c.MaxArmorNow();
            armour.Set(now, now, max, true, $"{now} / {max}");
            Info.text = $"Checkpoint saved here.   Bank {c.Save.Bank} scrap";
            bool safehouse = k == StepKind.Safehouse;
            Repair.gameObject.SetActive(safehouse);
            if (safehouse)
            {
                int want = max - p.CarriedArmor;
                Repair.interactable = want > 0 && c.Save.Bank > 0;
                HlUi.SetText(Repair, want > 0 ? $"Repair to full ({c.SafehouseRepairPrice(want)} scrap)" : "Armour is full");
                Note.text = want > 0 && c.Save.Bank < c.SafehouseRepairPrice(want) ? "Your bank pays for part of it: repair takes what it can." : "";
            }
            else Note.text = $"The {OpFlow.Name(k)} isn't built yet: nothing to buy here.";
            Msg.text = msg;
            HlUi.SetText(Continue, $"CONTINUE: {OpFlow.Name(op.Route[System.Math.Min(p.Step + 1, op.Route.Length - 1)]).ToUpperInvariant()}");
            { var code = game.ResumeCode(); codeButton.gameObject.SetActive(code != null); if (code != null) HlUi.SetText(codeButton, "COPY " + PlayerWords.SaveCodeCaps + " · " + HlGame.ShortCode(code)); }
            HlUi.SetText(Quit, "QUIT HERE (the op resumes at this stop)");
        }

        /// The route as text with the current step in brackets, e.g. "Convoy > [Safehouse] > Strike".
        public static string Route(OpDef op, int at)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < op.Route.Length; i++)
            {
                if (i > 0) sb.Append(" > ");
                if (i == at) sb.Append('[');
                sb.Append(OpFlow.Name(op.Route[i]));
                if (i == at) sb.Append(']');
            }
            return sb.ToString();
        }

        public string DoRepair() { var err = game.RepairAtSafehouse(); msg = err ?? ""; Refresh(); return err; }
        public string DoContinue() { var err = game.ContinueFromRestStop(); if (err != null) { msg = err; Refresh(); } return err; }
        public string DoQuit() { var err = game.QuitAtRestStop(); if (err != null) { msg = err; Refresh(); } return err; }
    }
}
