using System.Text;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    /// <summary>The Safehouse words. LORE-WRITER: the prompt and the coop line are placeholders for the lore-writer to replace.</summary>
    public static class VowText
    {
        public const string Prompt = "A chapel, a lamp, green things growing in the rust.\nTake a vow for the rest of the campaign, or walk on.";   // LORE-WRITER
        public const string WalkOn = "WALK ON";
        public const string CoopSleeps = "Vows sleep in co-op in this build";
    }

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

        // ---- GDD-D144 (Proposed): the chapel art, the prompt and the vow cards. Layout is 1920 x 1080 centre-anchored (Placed in the tests).
        public Text Prompt { get; private set; }
        public Text VowsLine { get; private set; }
        public Text CoopLine { get; private set; }
        public Button[] Cards { get; private set; }
        public Button WalkOn { get; private set; }
        public Image Art { get; private set; }
        VowDef[] shown = new VowDef[0];
        readonly System.Collections.Generic.List<(RectTransform rt, Vector2 home)> lower = new System.Collections.Generic.List<(RectTransform, Vector2)>();
        public const float CollapseBy = 300f;   // once the vow is answered the three cards are gone: the lower block rises by this much
        readonly System.Collections.Generic.List<(RectTransform rt, float phase, float amp, float lean)> blades = new System.Collections.Generic.List<(RectTransform, float, float, float)>();
        static readonly Color Gunmetal = PInk.Hex("1b2128"), Bone = PInk.Hex("e8e0cc"), BoneShade = PInk.Hex("b9b09a"), Sodium = PInk.Hex("ffb347");
        static readonly Color TagBuff = PInk.Hex("0b93a8"), TagPrice = PInk.Hex("d6334f"), TagMix = PInk.Hex("c27a00");
        const float PanelX = 450f, ArtX = -430f;

        void Build()
        {
            var root = HlUi.Node(transform, "Safehouse");
            HlUi.Img(root, "Dim", null, new Color(0.02f, 0.03f, 0.06f, 0.55f), Vector2.zero, new Vector2(1920, 1080), new Vector2(0.5f, 0.5f));
            BuildArt(root);
            var p = HlUi.Img(root, "Panel", HlUi.Panel, PanelBack, new Vector2(PanelX, 0), new Vector2(780, 1040), new Vector2(0.5f, 0.5f)).rectTransform;
            Title = HlUi.Label(p, "SAFEHOUSE", 60, HlUi.Ink0, new Vector2(0, 470), new Vector2(700, 70), TextAnchor.MiddleCenter, true);
            Sub = HlUi.Label(p, "", 24, HlUi.Ink0, new Vector2(0, 418), new Vector2(700, 36), TextAnchor.MiddleCenter);
            RouteText = HlUi.Label(p, "", 20, PInk.Hex("6a5a8a"), new Vector2(0, 372), new Vector2(720, 50), TextAnchor.MiddleCenter);
            Prompt = HlUi.Label(p, VowText.Prompt, 22, HlUi.Ink0, new Vector2(0, 300), new Vector2(700, 60), TextAnchor.MiddleCenter);
            VowsLine = HlUi.Label(p, "", 20, HlUi.Ink0, new Vector2(0, 300), new Vector2(700, 60), TextAnchor.MiddleCenter);
            Cards = new Button[3];
            for (int i = 0; i < 3; i++) { int at = i; Cards[i] = HlUi.Button(p, "Vow " + (i + 1), new Vector2(0, 215 - 104 * i), new Vector2(700, 100), HlUi.Paper, () => DoTake(at), 20, false); }
            WalkOn = HlUi.Button(p, VowText.WalkOn, new Vector2(0, -82), new Vector2(420, 50), HlUi.Paper, () => DoWalkOn(), 22, false);
            Info = HlUi.Label(p, "Checkpoint saved here.", 22, HlUi.Ink0, new Vector2(0, -120), new Vector2(700, 32), TextAnchor.MiddleCenter);
            armour = HlUi.MakeBar(p, "ARMOUR", new Vector2(0, -165), 620);
            Note = HlUi.Label(p, "", 22, HlUi.Ink0, new Vector2(0, -207), new Vector2(700, 36), TextAnchor.MiddleCenter);
            Repair = HlUi.Button(p, "REPAIR", new Vector2(0, -252), new Vector2(460, 60), HlUi.Dark, () => DoRepair(), 24, false);
            Msg = HlUi.Label(p, "", 22, PInk.Pink, new Vector2(0, -306), new Vector2(700, 34), TextAnchor.MiddleCenter);
            CoopLine = HlUi.Label(p, VowText.CoopSleeps, 18, PInk.Hex("6a5a8a"), new Vector2(0, -336), new Vector2(700, 26), TextAnchor.MiddleCenter);
            Continue = HlUi.Button(p, "CONTINUE", new Vector2(0, -388), new Vector2(560, 84), PInk.Pink, () => DoContinue(), 40);
            Quit = HlUi.Button(p, "QUIT HERE", new Vector2(0, -454), new Vector2(560, 44), HlUi.Paper, () => DoQuit(), 18, false);
            codeButton = HlUi.Button(p, PlayerWords.SaveCodeCaps, new Vector2(0, -495), new Vector2(560, 34), HlUi.Paper, () => { if (game != null) { game.CopyResumeCode(); msg = "Save code copied."; Msg.text = msg; } }, 16, false);
            foreach (var rt in new RectTransform[] { Info.rectTransform, (RectTransform)armour.Label.rectTransform.parent, Note.rectTransform, Repair.GetComponent<RectTransform>(), Msg.rectTransform, CoopLine.rectTransform, Continue.GetComponent<RectTransform>(), Quit.GetComponent<RectTransform>(), codeButton.GetComponent<RectTransform>() })
                lower.Add((rt, rt.anchoredPosition));
        }

        // The chapel, code-drawn: a gunmetal ground, a sodium lamp glow, a bone arch on two pillars, a floor, plants that sway under 1 Hz.
        // Resources/Ui/Safehouse/chapel (ASSET-077) replaces it when that sprite exists.
        void BuildArt(Transform root)
        {
            var c = new Vector2(0.5f, 0.5f);
            var panel = HlUi.Img(root, "Art", null, Gunmetal, new Vector2(ArtX, 0), new Vector2(760, 760), c);
            Art = panel;
            var file = Resources.Load<Sprite>("Ui/Safehouse/chapel");
            if (file != null) { panel.sprite = file; panel.color = Color.white; panel.preserveAspect = true; return; }
            var rt = panel.rectTransform;
            HlUi.Img(rt, "Glow", Glow(), new Color(Sodium.r, Sodium.g, Sodium.b, 0.55f), new Vector2(0, 90), new Vector2(620, 620), c);
            const float R = 210f, r = 165f, cy = 80f, step = 8f;
            for (float dy = 0; dy < R; dy += step)
            {
                float outer = Mathf.Sqrt(R * R - dy * dy), inner = dy < r ? Mathf.Sqrt(r * r - dy * dy) : 0f;
                if (inner <= 0f) HlUi.Img(rt, "Arch", null, Bone, new Vector2(0, cy + dy), new Vector2(outer * 2f, step + 0.5f), c);
                else for (int side = -1; side <= 1; side += 2) HlUi.Img(rt, "Arch", null, Bone, new Vector2(side * (inner + outer) * 0.5f, cy + dy), new Vector2(outer - inner, step + 0.5f), c);
            }
            for (int side = -1; side <= 1; side += 2) HlUi.Img(rt, "Pillar", null, BoneShade, new Vector2(side * (r + R) * 0.5f, cy - 150f - 0f), new Vector2(R - r, 300f), c);
            HlUi.Img(rt, "Floor", null, BoneShade, new Vector2(0, -250f), new Vector2(560, 40), c);
            HlUi.Img(rt, "Lamp", null, Sodium, new Vector2(0, 150), new Vector2(18, 18), c);
            for (int cluster = 0; cluster < 2; cluster++)
            {
                float cx = cluster == 0 ? -250f : 250f;
                HlUi.Img(rt, "Pot", null, PInk.Hex("5a4636"), new Vector2(cx, -255f), new Vector2(70, 44), c);
                for (int i = 0; i < 7; i++)
                {
                    float lean = (i - 3) * 13f, len = 120f + (i * 37 % 5) * 20f;
                    var leaf = HlUi.Img(rt, "Leaf", null, i % 2 == 0 ? PInk.Hex("2f7a45") : PInk.Hex("45a35c"), new Vector2(cx + lean * 0.4f, -222f + len * 0.5f), new Vector2(15, len), c);
                    leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, -lean);
                    blades.Add((leaf.rectTransform, cluster * 1.7f + i * 0.9f, 1.5f + (i % 3), -lean));
                }
            }
        }

        static Sprite glow;
        static Sprite Glow()
        {
            if (glow != null) return glow;
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "chapel glow", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f)); float a = (1f - d) * (1f - d); t.SetPixel(x, y, new Color(1, 1, 1, a)); }
            t.Apply();
            return glow = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        // Plants sway under 1 Hz (about 0.4 Hz); still with reduced effects.
        void Update()
        {
            if (blades.Count == 0) return;
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced; float t = Time.unscaledTime;
            foreach (var (rt, phase, amp, lean) in blades)
                if (rt != null) rt.localRotation = Quaternion.Euler(0, 0, lean + (calm ? 0f : Mathf.Sin(t * 2.4f + phase) * amp));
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
            shown = c.VowOffer() ?? new VowDef[0];   // GDD-D144: the offer, until it is answered; a Bazaar or Salvage stop never has one
            bool asking = shown.Length > 0;
            Prompt.gameObject.SetActive(asking); WalkOn.gameObject.SetActive(asking);
            for (int i = 0; i < Cards.Length; i++)
            {
                Cards[i].gameObject.SetActive(i < shown.Length);
                if (i < shown.Length) HlUi.SetText(Cards[i], CardText(shown[i]));
            }
            foreach (var (rt, home) in lower) rt.anchoredPosition = asking ? home : home + new Vector2(0, CollapseBy);
            VowsLine.gameObject.SetActive(!asking); VowsLine.text = HeldText(c.Save.Vows);
            CoopLine.gameObject.SetActive(game.InCoop || (game.Link != null && game.Link.Feed != null));
            Repair.gameObject.SetActive(safehouse);
            if (safehouse)
            {
                int want = max - p.CarriedArmor;
                Repair.interactable = want > 0 && c.Save.Bank > 0 && !asking;
                HlUi.SetText(Repair, want > 0 ? $"Repair to full ({c.SafehouseRepairPrice(want)} scrap)" : "Armour is full");
                Note.text = asking ? "Answer the vow first." : want > 0 && c.Save.Bank < c.SafehouseRepairPrice(want) ? "Your bank pays for part of it: repair takes what it can." : "";
            }
            else Note.text = $"The {OpFlow.Name(k)} isn't built yet: nothing to buy here.";
            Continue.interactable = !asking; Quit.interactable = !asking;
            Grey(Continue, PInk.Pink); Grey(Quit, HlUi.Dark); Grey(Repair, HlUi.Dark);   // a button that cannot be pressed looks it: flat grey, dim text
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

        static string TagOf(VowDef v) => v.Kind == VowKind.Buff ? "BUFF" : v.Kind == VowKind.Price ? "PRICE" : "MIX";
        static Color TagColour(VowDef v) => v.Kind == VowKind.Buff ? TagBuff : v.Kind == VowKind.Price ? TagPrice : TagMix;
        /// One vow card: its name, its kind tag in colour (BUFF cyan, PRICE red, MIX sodium) and the exact numbers.
        public static string CardText(VowDef v) => $"<size=24><b>{v.Name.ToUpperInvariant()}</b></size>   <color=#{ColorUtility.ToHtmlStringRGB(TagColour(v))}><b>{TagOf(v)}</b></color>\n{v.Text}";
        /// The "YOUR VOWS" line: the names held, or none.
        public static string HeldText(int mask)
        {
            var sb = new StringBuilder("YOUR VOWS: ");
            bool any = false;
            foreach (var v in Vows.All) if (Vows.Holds(mask, v.Id)) { if (any) sb.Append(", "); sb.Append(v.Name); any = true; }
            if (!any) sb.Append("none");
            return sb.ToString();
        }

        public string DoTake(int card)
        {
            if (card < 0 || card >= shown.Length) return "no such vow";
            var err = game.TakeVow(shown[card].Id); msg = err ?? ""; Refresh(); return err;
        }
        public string DoWalkOn() { var err = game.SkipVow(); msg = err ?? ""; Refresh(); return err; }

        static readonly Color Off = new Color(0.22f, 0.22f, 0.24f, 1f), OffText = new Color(1f, 1f, 1f, 0.35f);
        static void Grey(Button b, Color live)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>(); if (img != null) img.color = b.interactable ? live : Off;
            var t = b.GetComponentInChildren<Text>(); if (t != null) t.color = b.interactable ? Color.white : OffText;
        }

        public string DoRepair() { var err = game.RepairAtSafehouse(); msg = err ?? ""; Refresh(); return err; }
        public string DoContinue() { var err = game.ContinueFromRestStop(); if (err != null) { msg = err; Refresh(); } return err; }
        public string DoQuit() { var err = game.QuitAtRestStop(); if (err != null) { msg = err; Refresh(); } return err; }
    }
}
