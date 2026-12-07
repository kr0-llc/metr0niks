using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Video;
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

    /// <summary>GDD-D153: the Defector's and the Night Bazaar's words on the stop screen. LORE-WRITER: placeholders in the game's voice; the deal
    /// names are Expunge records and Stolen plans (GDD-D154; GDD-D233 brought Stolen plans back after GDD-D224 cut them).</summary>
    public static class StopText
    {
        public const string DefectorPrompt = "A State officer under a cheap umbrella. Wants out, needs scrap.\nOne deal, or walk on.";   // LORE-WRITER
        // GDD-D158 (kr0 2026-11-21): the deals are Expunge records and Stolen plans, and both move this op's Crackdown meter. kr0: the
        // player must understand the trade-off, so each card ends on the move in tiers, and the confirm line (the second press) repeats it.
        public const string ExpungeName = "EXPUNGE RECORDS", PlansName = "STOLEN PLANS";
        public static readonly string ExpungeLine = $"The officer burns your file: Alert Level {Signed(-Stops.ExpungeCrack)} at once.";
        public const string ExpungeNone = "Nothing to expunge: Alert Level is at 0.";
        public const string WarnHex = "e0263f";   // State red (HlPalette.GovRed): the warning is the State's
        static string Pts(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        static string Signed(int n) => (n >= 0 ? "+" : "-") + Pts(System.Math.Abs(n));
        /// <summary>GF-6, Stolen plans: "WARNING: Alert Level a -> b (+1,250) for this op." from the op's meter now (GDD-D158: no top
        /// tier). Plain text (the card and the prompt colour it).</summary>
        public static string PlansWarning(int now, int add = Stops.PlansCrack)
        {
            int a = Hardlight.Sim.HlTune.CrackTierOf(System.Math.Max(0, now));
            int b = Hardlight.Sim.HlTune.CrackTierOf((int)System.Math.Min(CampaignSave.MaxCrack, (long)System.Math.Max(0, now) + add));
            string move = b > a ? $"{a} -> {b}" : $"stays {a}";
            return $"WARNING: Alert Level {move} ({Signed(add)}) for this op.";   // GDD-D158 (5): the plans belong to this op
        }
        /// <summary>GF-6, Expunge records mirrors it: "Alert Level a -> b (-1,000)." or "Alert Level stays a (-1,000)."; at 0, ExpungeNone.</summary>
        public static string ExpungeWarning(int now, int take = Stops.ExpungeCrack)
        {
            if (now <= 0) return ExpungeNone;
            int a = Hardlight.Sim.HlTune.CrackTierOf(now), b = Hardlight.Sim.HlTune.CrackTierOf(System.Math.Max(0, now - take));
            string move = b < a ? $"{a} -> {b}" : $"stays {a}";
            return $"Alert Level {move} ({Signed(-take)}).";
        }
        /// <summary>A warning line set in State red and bold, as the card and the confirm line show it.</summary>
        public static string Red(string line) => $"<color=#{WarnHex}><b>{line}</b></color>";
        public static string ExpungeCard(int price, int now) => $"<size=24><b>{ExpungeName}</b></size>   <b>{price} scrap</b>\n{ExpungeLine}\n<b>{ExpungeWarning(now)}</b>";
        // GDD-D153 (8) reworked (kr0 2026-11-20): what a Plans card says BEFORE the choice: the mob, 1 in 10, the damage, the price, and (GDD-D154)
        // the Crackdown warning in State red as its last line. A boss has one weak point of its own, so it is not "1 in 10".
        public static string PlansTitle(int unit, int price) => $"<size=24><b>{PlansName}: {Stops.UnitName(unit).ToUpperInvariant()}</b></size>   <b>{price} scrap</b>";
        public static string PlansLine(int unit) => unit == (int)Stops.Unit.Juggernaut || unit == (int)Stops.Unit.Warden
            ? $"Its weak point takes x{Stops.PlansDamage:0.#} more."
            : $"1 in {Stops.PlansOneIn} carry a yellow weak point: hits on it do x{Stops.PlansDamage:0.#}.";
        public static string PlansCard(int unit, int price, int now) => PlansTitle(unit, price) + "\n" + PlansLine(unit) + "\n" + Red(PlansWarning(now));
        /// <summary>The line over the cards while a deal is selected (the first press): what it costs and how to confirm or back out.</summary>
        public static string PayLine(string what, int price) => $"PAY {price} SCRAP FOR {what.ToUpperInvariant()}? Pick it again to pay.";   // 77e888aa: no key names in the words
        /// <summary>The second press's line: the price and how to confirm, then the card's Crackdown line again (State red for Stolen plans).</summary>
        public static string ConfirmLine(string what, int price, string warning, bool red) => PayLine(what, price) + "\n" + (red ? Red(warning) : $"<b>{warning}</b>");
        public const string DealDone = "The officer is gone. The rain isn't.";   // LORE-WRITER

        /// <summary>77e888aa (GDD-D153 (5)): the Repair card at a Chapel (free) or the Night Bazaar (the stall's rate). Its brief is the price and the
        /// armour now; the hover detail says how it mends (and, when the bank is short, that it repairs what the bank pays for).</summary>
        public static string RepairCard(int now, int max, int want, int price, bool bazaar, int perScrap, bool bankShort)
        {
            string cost = want <= 0 ? "FULL" : bazaar ? price + " scrap" : "FREE";
            string head = $"<size=24><b>REPAIR TO FULL</b></size>   <b>{cost}</b>\nArmour {now} / {max}.";
            if (want <= 0) return head + "\nArmour is full: nothing to mend.";
            if (!bazaar) return head + "\nThe Chapel mends you to full, free.";
            return head + "\n" + (bankShort ? "Your bank pays for part of it: repair takes what it can." : $"The stall mends {perScrap} armour a scrap.");
        }

        // GDD-D224, GDD-D222: the stall is not Dao's (Dao does not sell); the screen names it the Night Bazaar stall. LORE-WRITER may reword.
        public const string BazaarPrompt = "A Night Bazaar stall under the El. One weapon on the rack, a quarter under the garage price, and a Relink spike under the counter.\nWhat you buy is yours now. Or walk on.";   // GDD-D241 (75%) with GDD-D240 (the Relink spike)
        public const string StallShut = "The shutter's down: no more sales this visit.";
        public const string StallEmpty = "The stall has nothing you lack. Repair's still open.";   // GF-9: every weapon owned
        /// GDD-D240: the Relink spike's card (LORE-D9: a fixer's chip that forces one cold reboot through the kill-code, then burns out). LORE-WRITER may reword.
        public static string RelinkCard(int price, bool carried) =>
            $"<size=24><b>RELINK SPIKE</b></size>   <b>{(carried ? "CARRIED" : price + " scrap")}</b>\nOnce, solo: when you go down, stand up with half armour.\nA 1.5 s reboot where you fell. Burns out when it fires. One carried.";   // 77e888aa: the second line is the card's brief, the third its hover detail
        /// One stall card (GDD-D224: weapons only): the weapon's name, its price (or SOLD), and what it does once fitted. fitted: the pilot's fitted
        /// parts (CampaignSave.Fitted), so the card names its slot and the part it replaces (GF-4); null leaves that out.
        /// GDD-D241: garage, the garage's price, is shown struck through after the stall's price with the discount ("-25%"); 0 leaves it out.
        public static string GoodCard(int good, int price, bool sold, string[] fitted = null, int garage = 0) =>
            $"<size=24><b>{Stops.GoodName(good).ToUpperInvariant()}</b></size>   <b>{(sold ? "SOLD" : price + " scrap")}</b>{(sold || garage <= price ? "" : "  " + WasPrice(garage))}\n{PartLine(good, fitted)}";
        /// GDD-D241: the garage price struck through (a combining long stroke over each digit: the UI Text has no strike tag) and the discount.
        public static string WasPrice(int garage) => $"<color=#7a6e8a>{Struck(garage.ToString())}</color> <b><color=#e0457b>{Discount}</color></b>";
        public static string Discount => "-" + (100 - Stops.BazaarPercent) + "%";
        public static string Struck(string s)
        {
            var sb = new StringBuilder(s.Length * 2);
            foreach (char ch in s) sb.Append(ch).Append('\u0336');
            return sb.ToString();
        }
        static readonly string[] SlotWords = { "core", "light arm", "heavy arm", "shoulder", "legs", "reactor" };   // as the garage says them
        /// GF-4: "Light arm: replaces your Minigun. <verb>"; the old part stays owned.
        public static string PartLine(int good, string[] fitted)
        {
            var part = Parts.Get(Stops.BazaarWeapons[good]);
            string verb = string.IsNullOrEmpty(part.Verb) ? "Fitted now, the old part stays yours." : part.Verb;
            int slot = (int)part.Slot;
            string word = slot >= 0 && slot < SlotWords.Length ? SlotWords[slot] : "slot";
            var old = fitted != null && slot < fitted.Length ? Parts.Get(fitted[slot]) : null;
            string head = char.ToUpperInvariant(word[0]) + word.Substring(1) + (old != null ? $": replaces your {old.Name} (kept)." : ": fitted now.");
            return head + " " + verb;
        }
    }

    /// <summary>The chapel's motion, pure (EditMode reads it): which ASSET-077 poster a stop shows, the slow drift of the picture, candle flicker,
    /// the lamp's breath and the dust in its light. Every curve is smooth and under 2 Hz (never a strobe) and still under reduced effects.</summary>
    public static class ChapelFeel
    {
        /// The ASSET-077 posters (Resources, Texture2D; the art thread's chapel loops a, b, c). Missing ones fall to the code-drawn chapel.
        public static readonly string[] Posters = { "Ui/Safehouse/chapel-a-poster", "Ui/Safehouse/chapel-b-poster", "Ui/Safehouse/chapel-c-poster" };
        public const float DriftPeriodX = 30f, DriftPeriodY = 22f, ScalePeriod = 26f, DriftX = 14f, DriftY = 8f, ScaleBase = 1.03f, ScaleSwing = 0.012f;
        public const float BreathHz = 0.2f, BreathSwing = 0.12f, FlickerMin = 0.7f;
        public const int Motes = 14;
        public const float MoteLeft = -620f, MoteSpan = 480f, MoteBottom = -300f, MoteRise = 560f, MoteSpeed = 16f;

        /// The seed a Safehouse visit picks its chapel scene by (ChapelLoops.Pick): the campaign's seed base, the op and the step, so a stop keeps its scene
        /// across a quit and a resume, and the next stop or op shows another.
        public static int Seed(int seedBase, int opId, int step) => unchecked(seedBase + opId * 31 + step);

        /// The poster for a stop (before ChapelLoops; kept for its test): the same op seed and step always give the same scene; -1 when there are none.
        public static int Pick(int seed, int step, int count)
        {
            if (count <= 0) return -1;
            unchecked { uint h = (uint)seed * 2654435761u ^ (uint)(step + 1) * 40503u; h ^= h >> 15; return (int)(h % (uint)count); }
        }

        /// The picture's drift: an offset in canvas px and a scale that always covers the offset (no edge shows). Still (0, 1) when reduced.
        public static void Drift(float t, bool reduced, out Vector2 offset, out float scale)
        {
            if (reduced) { offset = Vector2.zero; scale = 1f; return; }
            const float Tau = 2f * Mathf.PI;
            offset = new Vector2(Mathf.Sin(t * Tau / DriftPeriodX) * DriftX, Mathf.Sin(t * Tau / DriftPeriodY) * DriftY);
            scale = ScaleBase + Mathf.Sin(t * Tau / ScalePeriod) * ScaleSwing;
        }

        /// A candle's brightness (FlickerMin..1): two slow sines, about 1.2 and 1.9 Hz, offset by the candle's phase; 1 when reduced.
        public static float Flicker(float t, float phase, bool reduced)
        {
            if (reduced) return 1f;
            float n = 0.6f * Mathf.Sin(t * 7.3f + phase) + 0.4f * Mathf.Sin(t * 11.9f + phase * 1.7f);   // -1..1
            return Mathf.Lerp(FlickerMin, 1f, 0.5f + 0.5f * n);
        }

        /// The lamp, halo and glow's alpha multiplier: a 5 s swell of +-12%; 1 when reduced.
        public static float Breath(float t, bool reduced) => reduced ? 1f : 1f + BreathSwing * Mathf.Sin(t * 2f * Mathf.PI * BreathHz);

        /// Mote i at time t: rising slowly through the lamp light and wrapping at the top; false (hidden) when reduced.
        public static bool Mote(float t, int i, bool reduced, out Vector2 at)
        {
            float x = MoteLeft + (i * 137 % (int)MoteSpan) + Mathf.Sin(t * 0.6f + i) * 12f;
            float y = MoteBottom + Mathf.Repeat(t * MoteSpeed + i * 97f, MoteRise);
            at = new Vector2(x, y);
            return !reduced;
        }
    }

    // The Unknown stop's screen (slice 6b; GDD-D153): the checkpoint is already written on arrival (Campaign.CompleteRaid). The stop's
    // type titles it and picks its art and its choice cards: a Chapel's vows and repair, the Defector's two deals (slice 2), the Night
    // Bazaar's goods and repair (slice 3). Continue moves on to the next step (leaving a Defector or a Bazaar walks on), Quit here saves and
    // goes to the title (the op resumes at this stop). Implementer's plain view; the juicer polishes it.
    // kr0 report 77e888aa (2026-12-07: "noisy ... keep it simple like slay the spire. use on hover. have less buttons. make it useable."): no side
    // panel; over the art sit the stop's name, one flavour line, and its choices as big cards in one row (an emblem, the name and price, one line
    // of effect), Repair the last card where the stop repairs. Hover or focus raises a card and opens its full detail; a click picks it. The op
    // and step are a small corner tag, the bank a small status line; under the row only a small WALK ON (while a vow waits), the pink CONTINUE
    // and a small SAVE & QUIT, both shown once the vow is answered.
    public sealed class SafehouseScreen : MonoBehaviour
    {
        HlGame game; string msg = "";
        public Text Title { get; private set; }
        /// <summary>The corner tag: OP n · NAME · STEP a OF b, and the armour under it.</summary>
        public Text Sub { get; private set; }
        public Text RouteText { get; private set; }
        /// <summary>The status line (top right): progress saved, and the bank.</summary>
        public Text Info { get; private set; }
        public Text Note { get; private set; }
        public Text Msg { get; private set; }
        /// <summary>The Repair card (the Chapel and the Night Bazaar), the last card of the row.</summary>
        public Button Repair { get; private set; }
        public Button Continue { get; private set; }
        public Button Quit { get; private set; }
        /// <summary>The focus a pad or the keyboard lands on: CONTINUE once it shows, else the first live card, else WALK ON.</summary>
        public GameObject Default
        {
            get
            {
                if (Continue.gameObject.activeInHierarchy) return Continue.gameObject;
                foreach (var b in Cards) if (b.gameObject.activeInHierarchy && b.interactable) return b.gameObject;
                if (Repair.gameObject.activeInHierarchy && Repair.interactable) return Repair.gameObject;
                return WalkOn.gameObject.activeInHierarchy ? WalkOn.gameObject : Continue.gameObject;
            }
        }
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
        /// <summary>GDD-D233 (4): each card's vow face (name, lore and icon stat rows), shown only while the card holds a vow.</summary>
        public VowCardFace[] Faces { get; private set; }
        public Button WalkOn { get; private set; }
        public Image Art { get; private set; }
        VowDef[] shown = new VowDef[0];
        readonly System.Collections.Generic.List<(RectTransform rt, float phase, float amp, float lean)> blades = new System.Collections.Generic.List<(RectTransform, float, float, float)>();
        static readonly Color Gunmetal = PInk.Hex("1b2128"), Bone = PInk.Hex("e8e0cc"), BoneShade = PInk.Hex("b9b09a"), Sodium = PInk.Hex("ffb347");
        static readonly Color StateRed = PInk.Hex(StopText.WarnHex);

        // ---- the row of cards (77e888aa): every card is CardW x CardH, CardGap apart, centred on the screen at CardRowY. A hovered or focused
        // card rises by CardLift and grows to CardGrow (its bottom edge stays put, so the pointer never slips off it).
        public const float CardW = 330f, CardH = 380f, CardGap = 30f, CardRowY = -40f, CardLift = 10f, CardGrow = 1.06f;
        public const float EmblemY = 124f, EmblemSize = 92f, LabelTop = 66f, LabelH = 240f;
        /// <summary>The slot of the Repair card in the hover and text arrays (after the three choice cards).</summary>
        public const int RepairSlot = 3;
        /// <summary>The x of card i when n cards show: the row is centred on the screen.</summary>
        public static float CardXFor(int i, int n) => (i - (System.Math.Max(1, n) - 1) * 0.5f) * (CardW + CardGap);

        Button[] row;   // the three choice cards and Repair (RepairSlot)
        readonly Image[] chips = new Image[RepairSlot + 1], icons = new Image[RepairSlot + 1];
        readonly Text[] marks = new Text[RepairSlot + 1];
        readonly Vector2[] home = new Vector2[RepairSlot + 1];

        void Build()
        {
            var root = HlUi.Node(transform, "Safehouse");
            BuildArt(root);   // the stop's art fills the screen; a shade keeps the words readable over it
            HlUi.Img(root, "Dim", null, new Color(0.02f, 0.03f, 0.06f, 0.4f), Vector2.zero, new Vector2(1920, 1080), new Vector2(0.5f, 0.5f));
            var p = HlUi.Img(root, "Panel", null, new Color(0f, 0f, 0f, 0f), Vector2.zero, new Vector2(1920, 1080), new Vector2(0.5f, 0.5f)).rectTransform;   // a clear layer: the intro fades it as one
            panel = p; panelHome = p.anchoredPosition;
            panelGroup = p.gameObject.AddComponent<CanvasGroup>();
            veil = HlUi.Img(root, "Veil", null, new Color(0.02f, 0.02f, 0.04f, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(veil.rectTransform); veil.raycastTarget = false; veil.transform.SetSiblingIndex(p.GetSiblingIndex()); veil.gameObject.SetActive(false);
            Sub = HlUi.Label(p, "", 20, HlUi.Paper, new Vector2(-700, 492), new Vector2(480, 60), TextAnchor.UpperLeft, false, 1.5f);   // the corner tag
            Info = HlUi.Label(p, StopFeel.SavedWords, 20, HlUi.Paper, new Vector2(440, 505), new Vector2(StopFeel.InfoW, 32), TextAnchor.MiddleRight, false, 1.5f);   // the status line
            Title = HlUi.Label(p, "SAFEHOUSE", 76, HlUi.Paper, new Vector2(0, 410), new Vector2(1400, 96), TextAnchor.MiddleCenter, true, 3f);
            RouteText = HlUi.Label(p, "", 20, HlUi.Paper, new Vector2(0, 360), new Vector2(1200, 30), TextAnchor.MiddleCenter);
            RouteText.gameObject.SetActive(false);   // kr0 77e888aa (2026-12-02): less text; the corner tag says where this is (the text is still set)
            Prompt = HlUi.Label(p, VowText.Prompt, 26, HlUi.Paper, new Vector2(0, 312), new Vector2(1200, 84), TextAnchor.MiddleCenter, false, 1.5f);
            VowsLine = HlUi.Label(p, "", 26, HlUi.Paper, new Vector2(0, 312), new Vector2(1200, 84), TextAnchor.MiddleCenter, false, 1.5f);
            Cards = new Button[3]; Faces = new VowCardFace[3];
            for (int i = 0; i < 3; i++) { int at = i; Cards[i] = MakeCard(p, "Card " + (i + 1), i, () => DoTake(at)); }
            Repair = MakeCard(p, "Repair", RepairSlot, () => DoRepair());
            row = new[] { Cards[0], Cards[1], Cards[2], Repair };
            for (int i = 0; i < 3; i++) { Faces[i] = VowCardFace.Card((RectTransform)Cards[i].transform, CardW, CardH); Faces[i].SetActive(false); }   // GDD-D233 (4): built after the label, so HlUi.SetText still finds the label first
            float under = CardRowY - CardH * 0.5f;
            WalkOn = Link(p, VowText.WalkOn, new Vector2(0, under - 42), () => DoWalkOn());   // a small text link, only while a vow waits
            Note = HlUi.Label(p, "", 22, HlUi.Paper, new Vector2(0, under - 42), new Vector2(1200, 32), TextAnchor.MiddleCenter, false, 1.5f);
            Msg = HlUi.Label(p, "", 22, PInk.Pink, new Vector2(0, under - 78), new Vector2(1200, 32), TextAnchor.MiddleCenter, false, 1.5f);
            CoopLine = HlUi.Label(p, VowText.CoopSleeps, 18, HlUi.Paper, new Vector2(0, under - 108), new Vector2(1200, 26), TextAnchor.MiddleCenter, false, 1.5f);
            Continue = HlUi.Button(p, "CONTINUE", new Vector2(0, -430), new Vector2(560, 80), PInk.Pink, () => DoContinue(), 38);
            Quit = Link(p, "SAVE & QUIT", new Vector2(0, -495), () => DoQuit());   // kr0 2026-11-30: Esc abandons, the title then reads CONTINUE: <next step>; 77e888aa: a text link under CONTINUE
            BuildFeel(root, p);
        }

        // One stop card: the paper card (the label is its first Text, so HlUi.SetText and the tests read it), its label under the emblem, the emblem
        // (a dark ink chip with a glyph icon or a big letter), and the hover that raises it and opens its detail.
        Button MakeCard(RectTransform p, string name, int slot, System.Action click)
        {
            var b = HlUi.Button(p, name, Vector2.zero, new Vector2(CardW, CardH), HlUi.Paper, () => click(), 20, false);
            b.gameObject.name = name;
            var label = b.GetComponentInChildren<Text>(true);
            label.rectTransform.anchoredPosition = new Vector2(0, LabelTop - LabelH * 0.5f); label.rectTransform.sizeDelta = new Vector2(CardW - 36, LabelH);
            label.alignment = TextAnchor.UpperCenter; label.text = "";
            var mid = new Vector2(0.5f, 0.5f);
            chips[slot] = HlUi.Img(b.transform, "Emblem", HlUi.Panel, HlUi.Dark, new Vector2(0, EmblemY), new Vector2(EmblemSize, EmblemSize), mid);
            icons[slot] = HlUi.Img(chips[slot].rectTransform, "Icon", null, Color.white, Vector2.zero, new Vector2(62, 62), mid); icons[slot].preserveAspect = true;
            marks[slot] = HlUi.Label(chips[slot].rectTransform, "", 60, HlUi.Paper, Vector2.zero, new Vector2(EmblemSize, EmblemSize), TextAnchor.MiddleCenter, true);
            AddHover(b.gameObject, slot);
            return b;
        }

        /// The card's emblem: a VowGlyphs icon (tinted as the vow rows tint it), or a big letter in its colour when icon is null.
        void SetEmblem(int slot, string icon, string mark, Color colour)
        {
            bool glyph = icon != null;
            icons[slot].gameObject.SetActive(glyph); marks[slot].gameObject.SetActive(!glyph);
            if (glyph) { icons[slot].sprite = VowGlyphs.Get(icon); icons[slot].color = VowGlyphs.Tint(icon); }
            else { marks[slot].text = mark ?? ""; marks[slot].color = colour; }
        }

        static Button Link(Transform parent, string text, Vector2 pos, System.Action click)
        {
            var b = HlUi.Word(parent, text, pos, () => click(), 26, HlUi.Paper, false);
            ((RectTransform)b.transform).sizeDelta = new Vector2(200, 40);
            var t = b.GetComponentInChildren<Text>(true); var o = t.gameObject.AddComponent<Outline>(); o.effectColor = HlUi.Ink0; o.effectDistance = new Vector2(1.5f, -1.5f);   // paper words read over the art
            HlUi.FitWord(b); return b;
        }
        public static readonly Color LinkDim = new Color(HlUi.Paper.r, HlUi.Paper.g, HlUi.Paper.b, 0.35f);
        /// <summary>A text link that cannot be used is dimmed, not boxed.</summary>
        static void GreyLink(Button b)
        {
            if (b == null) return;
            var t = b.GetComponentInChildren<Text>(true); if (t != null) t.color = b.interactable ? HlUi.Paper : LinkDim;
            HlUi.FitWord(b);
        }
        /// <summary>A card that cannot be taken (the bank is short, SOLD, CARRIED, armour full) greys its words; its button tint greys the paper.</summary>
        public static readonly Color CardDim = new Color(HlUi.Ink0.r, HlUi.Ink0.g, HlUi.Ink0.b, 0.5f);

        readonly string[] cardHead = new string[RepairSlot + 1], cardFull = new string[RepairSlot + 1];
        int hover = -1;
        /// <summary>The card the pointer or focus is on (-1 none, RepairSlot the Repair card); it rises and its details show.</summary>
        public int HoveredCard => hover;
        /// <summary>The card's first line: its name and price.</summary>
        public static string Head(string full) { if (full == null) return ""; int n = full.IndexOf('\n'); return n < 0 ? full : full.Substring(0, n); }
        /// <summary>77e888aa: what a closed card says: its first two lines (the name and price, then one line of effect). The rest (a warning,
        /// a reason it is greyed, the repair rate) opens on hover or focus.</summary>
        public static string Brief(string full)
        {
            if (full == null) return "";
            int a = full.IndexOf('\n'); if (a < 0) return full;
            int b = full.IndexOf('\n', a + 1);
            return b < 0 ? full : full.Substring(0, b);
        }

        void AddHover(GameObject go, int i)
        {
            var tr = go.AddComponent<EventTrigger>();
            void On(EventTriggerType t, System.Action a) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(_ => a()); tr.triggers.Add(e); }
            On(EventTriggerType.PointerEnter, () => HoverCard(i)); On(EventTriggerType.Select, () => HoverCard(i));
            On(EventTriggerType.PointerExit, () => { if (hover == i) HoverCard(-1); }); On(EventTriggerType.Deselect, () => { if (hover == i) HoverCard(-1); });
        }

        /// <summary>The pointer or focus moved onto card i (-1: off every card; RepairSlot: the Repair card): it rises and opens its details, the others settle.</summary>
        public void HoverCard(int i) { hover = i; PaintCards(); }

        void PaintCards()
        {
            if (row == null) return;
            for (int i = 0; i < row.Length; i++)
            {
                var b = row[i]; if (!b.gameObject.activeSelf) continue;
                bool open = hover == i || (i < RepairSlot && pending == i);   // a selected deal stays raised with its details up
                var rt = (RectTransform)b.transform;
                rt.anchoredPosition = home[i] + (open ? new Vector2(0, CardLift) : Vector2.zero);
                float k = open ? CardGrow : 1f; rt.localScale = new Vector3(k, k, 1f);
                if (cardFull[i] != null) HlUi.SetText(b, open ? cardFull[i] : cardHead[i]);
                var label = b.GetComponentInChildren<Text>(true); if (label != null) label.color = b.interactable ? HlUi.Ink0 : CardDim;
            }
        }

        // ---- the chapel, full screen behind the panel (kr0 2026-11-20: "full screen and animated like the start screen. Cyber punk Catholic. Friendly.")
        // Two layers in one drifting Scene node: the ASSET-077 chapel (a RawImage, full-bleed like TitleBackdrop: a ChapelLoops poster, then its loop) when one loads,
        // else the code-drawn chapel: a warm nave under a bone arch, a neon halo window, a sodium lamp, candles, a votive wall, plants, dust in the light.
        // Both drift slowly (the start screen's moving picture); the drawn one also sways, flickers and breathes. Reduced effects: all still.
        RectTransform scene, drawn; RawImage poster; AspectRatioFitter posterFit;
        // the ASSET-077 loop (ChapelLoops): poster first, then a VideoPlayer into a RenderTexture, exactly as TitleBackdrop; the poster stays under
        // TitleBackdrop.KeepPoster (reduced effects, batch mode, a player error, not prepared in time), and the drawn chapel shows when neither loads
        VideoPlayer player; RenderTexture target; Texture2D posterTex; float waited; int visitKey; bool visitShown;
        public VideoPlayer ChapelPlayer => player;
        /// <summary>The ChapelLoops scene behind the panel (-1: none loaded, the drawn chapel; 11 the Night Bazaar stall, 12 the Defector's alley).</summary>
        public int ChapelScene { get; private set; } = -1;
        /// <summary>True from the clip's prepare until it starts (the poster, or the drawn chapel, shows meanwhile).</summary>
        public bool ChapelPreparing { get; private set; }
        /// <summary>True while the chapel loop, not its poster, is on screen.</summary>
        public bool ChapelPlaying { get; private set; }
        /// <summary>Why the poster stayed (null while the clip plays or prepares in time): reduced, batch, error, timeout, missing.</summary>
        public string ChapelFallback { get; private set; }
        /// <summary>Tests set this to run the player in batch mode (where the poster otherwise stays).</summary>
        public bool ForceVideo;
        readonly System.Collections.Generic.List<(Image flame, float phase, Vector2 size)> flames = new System.Collections.Generic.List<(Image, float, Vector2)>();
        readonly System.Collections.Generic.List<(Image img, float alpha)> breathers = new System.Collections.Generic.List<(Image, float)>();
        RectTransform[] motes = new RectTransform[0];
        public RawImage Poster => poster;
        /// <summary>True while an ASSET-077 poster, not the code-drawn chapel, is behind the panel.</summary>
        public bool PosterShown => poster != null && poster.gameObject.activeSelf && poster.enabled;
        public RectTransform Scene => scene;
        static readonly Color Wall = PInk.Hex("2a2030"), Apse = PInk.Hex("4a3222"), Night = PInk.Hex("17203a"), Leaf1 = PInk.Hex("2f7a45"), Leaf2 = PInk.Hex("45a35c"), Wax = PInk.Hex("f3e7c9");
        const float FocusX = -380f, FloorY = -330f;

        void BuildArt(Transform root)
        {
            scene = HlUi.Node(root, "Chapel");
            // the poster slot (ASSET-077 loops' posters): full-bleed, filled from Refresh when a poster exists
            var pg = new GameObject("Poster", typeof(RectTransform), typeof(RawImage));
            pg.transform.SetParent(scene, false);
            { var r = (RectTransform)pg.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            poster = pg.GetComponent<RawImage>(); poster.raycastTarget = false;
            posterFit = pg.AddComponent<AspectRatioFitter>(); posterFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; posterFit.aspectRatio = 16f / 9f;
            // the loop's player (ChapelLoops, ASSET-077), set up as TitleBackdrop's; it renders into a RenderTexture made per visit
            player = pg.AddComponent<VideoPlayer>();
            player.playOnAwake = false; player.isLooping = true; player.skipOnDrop = true; player.waitForFirstFrame = true;
            player.renderMode = VideoRenderMode.RenderTexture; player.audioOutputMode = VideoAudioOutputMode.None; player.source = VideoSource.VideoClip;
            player.errorReceived += (vp, m) => { Debug.LogWarning("[Hardlight] chapel loop: " + m); ChapelFallbackTo("error"); };
            player.prepareCompleted += vp => { if (ChapelPreparing) vp.Play(); };
            player.started += vp =>
            {
                if (!ChapelPreparing) return;
                if (Hardlight.Runtime.Feel.FeelSettings.Reduced) { ChapelFallbackTo("reduced"); return; }   // reduced effects came on while it prepared: the poster stays
                ChapelPreparing = false; ChapelPlaying = true; ChapelFallback = null;
                poster.texture = target; poster.enabled = true; posterFit.aspectRatio = TitleBackdrop.Width / (float)TitleBackdrop.Height; drawn.gameObject.SetActive(false);
            };
            pg.SetActive(false);

            drawn = HlUi.Node(scene, "Drawn");
            var c = new Vector2(0.5f, 0.5f);
            Art = HlUi.Img(drawn, "Wall", null, Wall, Vector2.zero, Vector2.zero, c);
            { var r = Art.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            var rt = drawn;
            breathers.Add((HlUi.Img(rt, "Glow", Glow(), Tint(Sodium, 0.42f), new Vector2(FocusX, 40), new Vector2(1100, 1000), c), 0.42f));
            // the city beyond the side arches: night blue, a few lit windows
            for (int side = -1; side <= 1; side += 2)
            {
                float ax = FocusX + side * 400f;
                Arch(rt, "Night", new Vector2(ax, -20f), 120f, 0f, -20f - FloorY, Night);
                for (int i = 0; i < 9; i++)
                    HlUi.Img(rt, "Window", null, Tint(i % 3 == 0 ? PInk.Cyan : Sodium, 0.55f), new Vector2(ax - 80f + (i * 53 % 160), -60f + (i * 71 % 200)), new Vector2(6, 10), c);
            }
            // the apse: a warm half-dome over the altar, the neon halo window in it, the lamp hanging in front
            Arch(rt, "Apse", new Vector2(FocusX, 60f), 240f, 0f, 60f - FloorY, Apse);
            var halo = HlUi.Img(rt, "Halo", HlUi.Ring, Tint(PInk.Cyan, 0.85f), new Vector2(FocusX, 210f), new Vector2(170, 170), c);
            breathers.Add((halo, 0.85f));
            breathers.Add((HlUi.Img(rt, "HaloGlow", Glow(), Tint(PInk.Cyan, 0.25f), new Vector2(FocusX, 210f), new Vector2(300, 300), c), 0.25f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var pane = HlUi.Img(rt, "Pane", null, Tint(i % 3 == 0 ? Sodium : i % 3 == 1 ? PInk.Cyan : PInk.Pink, 0.8f), new Vector2(FocusX + Mathf.Cos(a) * 44f, 210f + Mathf.Sin(a) * 44f), new Vector2(26, 26), c);
                pane.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            }
            HlUi.Img(rt, "Pane", null, Tint(Sodium, 0.9f), new Vector2(FocusX, 210f), new Vector2(30, 30), c).rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            HlUi.Img(rt, "Chain", null, Gunmetal, new Vector2(FocusX, 250f), new Vector2(3, 220), c);
            breathers.Add((HlUi.Img(rt, "LampGlow", Glow(), Tint(Sodium, 0.6f), new Vector2(FocusX, 130f), new Vector2(300, 300), c), 0.6f));
            HlUi.Img(rt, "Lamp", null, Sodium, new Vector2(FocusX, 130f), new Vector2(34, 26), c);
            // the arches: bone, a cyan neon line up each pillar
            Arch(rt, "Arch", new Vector2(FocusX, 60f), 300f, 240f, 60f - FloorY, Bone);
            for (int side = -1; side <= 1; side += 2)
            {
                Arch(rt, "Arch", new Vector2(FocusX + side * 400f, -20f), 160f, 120f, -20f - FloorY, BoneShade);
                HlUi.Img(rt, "Neon", null, Tint(PInk.Cyan, 0.7f), new Vector2(FocusX + side * 236f, (60f + FloorY) * 0.5f), new Vector2(4, 60f - FloorY), c);
            }
            // the floor (full width), its warm pool of light
            var floor = HlUi.Img(rt, "Floor", null, PInk.Hex("6e6250"), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f));
            { var r = floor.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1f, 0f); r.pivot = new Vector2(0.5f, 0f); r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(0f, 540f + FloorY); }
            breathers.Add((HlUi.Img(rt, "FloorGlow", Glow(), Tint(Sodium, 0.35f), new Vector2(FocusX, FloorY - 40f), new Vector2(900, 200), c), 0.35f));
            // the altar, its candles; a votive rack in each side arch; hand-left tokens on the left pillar
            HlUi.Img(rt, "Altar", null, Bone, new Vector2(FocusX, FloorY + 35f), new Vector2(280, 70), c);
            HlUi.Img(rt, "Cloth", null, PInk.Cyan, new Vector2(FocusX, FloorY + 50f), new Vector2(60, 40), c);
            for (int i = 0; i < 5; i++) Candle(rt, new Vector2(FocusX - 100f + 50f * i, FloorY + 70f), 26f + (i * 7 % 3) * 9f, i * 1.3f);
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 5; i++)
                        Candle(rt, new Vector2(FocusX + side * 400f - 80f + 40f * i, FloorY + 20f + 50f * row), 14f + (i + row) % 3 * 5f, side * 2.1f + row * 0.7f + i * 0.9f);
            for (int i = 0; i < 18; i++)
            {
                var tok = HlUi.Img(rt, "Token", null, i % 4 == 0 ? PInk.Pink : i % 4 == 1 ? Sodium : i % 4 == 2 ? PInk.Cyan : Bone, new Vector2(FocusX - 270f + (i % 3) * 14f, -40f + (i / 3) * 34f), new Vector2(8, 14 + (i * 5 % 3) * 4), c);
                tok.rectTransform.localRotation = Quaternion.Euler(0, 0, (i * 37 % 21) - 10f);
            }
            // plants: pots on the floor either side of the altar and at the far left, trailing green on the arch's shoulders
            Plant(rt, new Vector2(FocusX - 230f, FloorY), 7, 1f, 0f);
            Plant(rt, new Vector2(FocusX + 230f, FloorY), 7, 1f, 1.7f);
            Plant(rt, new Vector2(-880f, FloorY), 5, 1.2f, 3.1f);
            Plant(rt, new Vector2(FocusX - 270f, 76f), 5, -0.6f, 4.4f);
            Plant(rt, new Vector2(FocusX + 270f, 76f), 5, -0.6f, 5.2f);
            // dust in the lamp light
            motes = new RectTransform[ChapelFeel.Motes];
            for (int i = 0; i < motes.Length; i++)
            {
                ChapelFeel.Mote(0f, i, false, out var at);
                motes[i] = HlUi.Img(rt, "Mote", null, Tint(Sodium, 0.5f), at, new Vector2(4, 4), c).rectTransform;
            }
        }

        static Color Tint(Color c, float a) { c.a = a; return c; }

        // An arch of bone strips (8 px rows) on two legs; r = 0 draws a filled half-dome on a filled block (the apse, the night behind a side arch).
        static void Arch(RectTransform rt, string name, Vector2 at, float R, float r, float legH, Color colour)
        {
            var c = new Vector2(0.5f, 0.5f); const float step = 8f;
            for (float dy = 0; dy < R; dy += step)
            {
                float outer = Mathf.Sqrt(R * R - dy * dy), inner = dy < r ? Mathf.Sqrt(r * r - dy * dy) : 0f;
                if (inner <= 0f) HlUi.Img(rt, name, null, colour, new Vector2(at.x, at.y + dy + step * 0.5f), new Vector2(outer * 2f, step + 0.5f), c);
                else for (int side = -1; side <= 1; side += 2) HlUi.Img(rt, name, null, colour, new Vector2(at.x + side * (inner + outer) * 0.5f, at.y + dy + step * 0.5f), new Vector2(outer - inner, step + 0.5f), c);
            }
            if (r <= 0f) HlUi.Img(rt, name, null, colour, new Vector2(at.x, at.y - legH * 0.5f), new Vector2(R * 2f, legH), c);
            else for (int side = -1; side <= 1; side += 2) HlUi.Img(rt, name, null, colour, new Vector2(at.x + side * (r + R) * 0.5f, at.y - legH * 0.5f), new Vector2(R - r, legH), c);
        }

        // A candle: wax standing on `foot`, a soft sodium flame that flickers.
        void Candle(RectTransform rt, Vector2 foot, float h, float phase)
        {
            var c = new Vector2(0.5f, 0.5f);
            HlUi.Img(rt, "Candle", null, Wax, new Vector2(foot.x, foot.y + h * 0.5f), new Vector2(8, h), c);
            var size = new Vector2(16, 26);
            var flame = HlUi.Img(rt, "Flame", Glow(), Tint(Sodium, 1f), new Vector2(foot.x, foot.y + h + 9f), size, c);
            flames.Add((flame, phase, size));
        }

        // A pot and its blades; up = 1 grows up from the pot, a negative up trails down over a ledge.
        void Plant(RectTransform rt, Vector2 pot, int n, float up, float phase)
        {
            var c = new Vector2(0.5f, 0.5f);
            HlUi.Img(rt, "Pot", null, PInk.Hex("5a4636"), new Vector2(pot.x, pot.y + 22f), new Vector2(70, 44), c);
            for (int i = 0; i < n; i++)
            {
                float lean = (i - (n - 1) * 0.5f) * 13f, len = (120f + (i * 37 % 5) * 20f) * Mathf.Abs(up);
                float y = up > 0 ? pot.y + 44f + len * 0.5f - 10f : pot.y - len * 0.5f + 10f;
                var leaf = HlUi.Img(rt, "Leaf", null, i % 2 == 0 ? Leaf1 : Leaf2, new Vector2(pot.x + lean * 0.4f, y), new Vector2(up > 0 ? 15 : 10, len), c);
                leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, -lean);
                blades.Add((leaf.rectTransform, phase + i * 0.9f, 1.5f + (i % 3), -lean));
            }
        }

        // The chapel for this visit (ChapelLoops.Pick by the visit's seed, the Foundry Belt leaning to its furnace chapel): its poster first, then its loop.
        // A scene whose poster and clip are both missing falls to the next; none at all: the drawn chapel. A Refresh in the same visit keeps what plays.
        void ShowBackdrop(int seed, bool foundry, StopType stop = StopType.Chapel)
        {
            int key = unchecked((seed * 2 + (foundry ? 1 : 0)) * 4 + (int)stop);
            if (visitShown && key == visitKey) return;
            visitKey = key; visitShown = true;
            StopChapel();
            int at = ChapelLoops.Pick(seed, foundry), sceneAt = -1; Texture2D tex = null; VideoClip clip = null;
            if (stop != StopType.Chapel)   // GDD-D153: the Night Bazaar stall (ASSET-083) or the Defector's alley (ASSET-084); scene index 10 + type
            {
                var path = ChapelLoops.StopPosterPath(stop);
                tex = path != null ? LoadPoster(path) : null; clip = ChapelLoops.StopClipFor(stop);
                if (tex != null || clip != null) sceneAt = 10 + (int)stop;
            }
            for (int k = 0; k < ChapelLoops.Count && sceneAt < 0; k++)   // the Chapel, or a stop whose own art is missing: a chapel scene
            {
                int s = (at + k) % ChapelLoops.Count;
                tex = LoadPoster(ChapelLoops.PosterPath(s)); clip = ChapelLoops.ClipFor(s);
                if (tex != null || clip != null) sceneAt = s;
            }
            ChapelScene = sceneAt; posterTex = tex; ChapelFallback = null; waited = 0f;
            ShowPoster();
            bool reduced = Hardlight.Runtime.Feel.FeelSettings.Reduced, batch = Application.isBatchMode && !ForceVideo;
            if (TitleBackdrop.KeepPoster(reduced, batch, false, 0f, false)) { ChapelFallbackTo(reduced ? "reduced" : "batch"); return; }
            if (clip == null) { ChapelFallbackTo("missing"); return; }
            target = new RenderTexture(TitleBackdrop.Width, TitleBackdrop.Height, 0, RenderTextureFormat.ARGB32) { name = "ChapelLoop" };
            target.Create();
            player.clip = clip; player.targetTexture = target;
            ChapelPreparing = true;
            poster.gameObject.SetActive(true);   // a VideoPlayer on an inactive object does not prepare (no poster: the RawImage stays off, the drawn chapel shows)
            player.Prepare();
        }

        // A poster imported as a Sprite or as a plain texture.
        static Texture2D LoadPoster(string path)
        {
            var sp = Resources.Load<Sprite>(path);
            return sp != null ? sp.texture : Resources.Load<Texture2D>(path);
        }

        // The poster when there is one, else the drawn chapel; the poster's object stays live while a clip prepares.
        void ShowPoster()
        {
            poster.texture = posterTex; poster.enabled = posterTex != null;
            if (posterTex != null) posterFit.aspectRatio = posterTex.width / (float)Mathf.Max(1, posterTex.height);
            poster.gameObject.SetActive(posterTex != null || ChapelPreparing);
            drawn.gameObject.SetActive(posterTex == null);
        }

        void ChapelFallbackTo(string why)
        {
            ChapelFallback = why;
            StopChapel();
            ShowPoster();
        }

        // The stop closes (or the visit changes): the player stops and its RenderTexture is released.
        void StopChapel()
        {
            ChapelPreparing = false; ChapelPlaying = false;
            if (player != null) { player.Stop(); player.targetTexture = null; }
            if (target != null)
            {
                if (poster != null && poster.texture == target) poster.texture = posterTex;
                target.Release();
                if (Application.isPlaying) Destroy(target); else DestroyImmediate(target);
                target = null;
            }
        }

        // The prepare timeout (unscaled; a hitch counts as at most TitleBackdrop.MaxTickDt): past it the poster stays, but the player keeps preparing and the
        // loop still comes in when ready (TitleBackdrop's verifier F3 rule).
        void TickChapel(float dt)
        {
            if (!ChapelPreparing) return;
            waited += Mathf.Min(dt, TitleBackdrop.MaxTickDt);
            if (ChapelFallback == null && TitleBackdrop.KeepPoster(false, false, false, waited, player != null && player.isPrepared)) ChapelFallback = "timeout";
        }

        void OnDestroy() { StopChapel(); }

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

        // The chapel breathes: a slow drift of the whole picture, plants sway under 1 Hz, candles flicker, the lamp and halo swell, dust rises.
        // All still with reduced effects.
        void Update()
        {
            if (scene == null) return;
            TickChapel(Time.unscaledDeltaTime);
            TickFeel(Time.unscaledDeltaTime);
            { var kb = Keyboard.current; if (introT >= 0f && kb != null && kb.spaceKey.wasPressedThisFrame) SkipIntro(); }
            TickIntro(Time.unscaledDeltaTime);
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced; float t = Time.unscaledTime;
            ChapelFeel.Drift(t, calm, out var off, out var k);
            scene.anchoredPosition = off; scene.localScale = new Vector3(k, k, 1f);
            if (!drawn.gameObject.activeSelf) return;
            foreach (var (rt, phase, amp, lean) in blades)
                if (rt != null) rt.localRotation = Quaternion.Euler(0, 0, lean + (calm ? 0f : Mathf.Sin(t * 2.4f + phase) * amp));
            foreach (var (flame, phase, size) in flames)
            {
                float f = ChapelFeel.Flicker(t, phase, calm);
                var col = flame.color; col.a = f; flame.color = col;
                flame.rectTransform.sizeDelta = new Vector2(size.x, size.y * (0.85f + 0.15f * f));
            }
            float b = ChapelFeel.Breath(t, calm);
            foreach (var (img, alpha) in breathers) { var col = img.color; col.a = alpha * b; img.color = col; }
            for (int i = 0; i < motes.Length; i++)
            {
                bool show = ChapelFeel.Mote(t, i, calm, out var at);
                if (motes[i].gameObject.activeSelf != show) motes[i].gameObject.SetActive(show);
                if (show) motes[i].anchoredPosition = at;
            }
        }

        public void Show(bool on)
        {
            pending = -1; hover = -1;
            if (on) { msg = ""; if (!gameObject.activeSelf) { StartReveal(); StartIntro(); } }   // the "?" opens once a visit, not on every Phase set
            if (!on) { StopChapel(); visitShown = false; EndFeel(); EndIntro(); }   // the next visit starts its chapel afresh
            gameObject.SetActive(on);
            if (on) Refresh();
        }

        public void Refresh()
        {
            var c = game != null ? game.Campaign : null;
            if (c == null || c.CurrentOp == null || !c.AtRestStop) return;
            var p = c.Progress; var op = c.CurrentOp; var k = c.CurrentStep.Value;
            var stop = game.CurrentStop;   // GDD-D153: the stop's type shows on arrival (implementer compile fix: the juicer owns this screen)
            stopNow = stop ?? StopType.Chapel;
            ShowBackdrop(ChapelFeel.Seed(p.SeedBase, op.Id, p.Step), op.District == DistrictId.FoundryBelt, stopNow);
            Title.text = stop.HasValue ? Stops.Title(stop.Value) : OpFlow.Name(k).ToUpperInvariant();
            int now = c.ArmorNow(), max = c.MaxArmorNow();
            Sub.text = CornerTag(op.Id, OpFlow.OpName(op.Id), p.Step, op.Route.Length, now, max);
            RouteText.text = Route(op, p.Step);
            Info.text = StopFeel.InfoLine(countT >= 0f ? countShown : c.Save.Bank);   // during a buy's count-down the line shows the counted bank
            bool safehouse = stop == StopType.Chapel;
            shown = game.StopVowOffer() ?? new VowDef[0];   // GDD-D144: the offer, until it is answered; only a solo Chapel has one (GDD-D153 (10): none in co-op)
            bool asking = shown.Length > 0;   // only a vow holds Continue back; a deal or a good never does (leaving walks on)
            int cards = 0; bool open = false;
            if (stop == StopType.Bazaar)   // GDD-D153 (7), GDD-D224: the Night Bazaar stall, one weapon, bought once; SOLD stays on its card
            {
                open = c.StallOpen;
                stock = c.StallStock();
                if (open) for (int i = 0; i < stock.Length; i++) { bool sold = c.StallSold(stock[i]); SetCard(cards++, StopText.GoodCard(stock[i], c.StallPrice(stock[i]), sold, c.Save.Fitted, Stops.GarageGoodPrice(c.Rules, stock[i])), !sold && c.Progress.StallBought == 0 && c.Save.Bank >= c.StallPrice(stock[i]), "scrap", null, Bone); }
                if (open && c.RelinkOnSale) SetCard(cards++, StopText.RelinkCard(c.RelinkPrice, c.CarriesRelink), !c.CarriesRelink && c.Save.Bank >= c.RelinkPrice, "charge", null, Bone);   // GDD-D240: the fixed Relink card beside the weapon
                Prompt.text = StopText.BazaarPrompt;
                VowsLine.text = stock.Length == 0 ? StopText.StallEmpty : BoughtText(c, stock);   // GF-9: nothing left to sell says so plainly
                if (cards == 0) open = false;   // no cards, no buy prompt: repair only
            }
            else if (stop == StopType.Defector)   // GDD-D153 (8), GDD-D154, GDD-D233: Expunge records, and Stolen plans while a type is left to expose
            {
                open = c.DefectorOpen;
                if (open)
                {
                    plans = c.PlansOffer();
                    if (pending > plans.Length) pending = -1;
                    SetCard(cards++, StopText.ExpungeCard(c.WipePrice(), c.Progress.Crack), c.Save.Bank >= c.WipePrice() && c.Progress.Crack > 0, null, "X", Sodium);   // greyed at 0: nothing to expunge
                    foreach (int unit in plans) SetCard(cards++, StopText.PlansCard(unit, c.PlansPrice(), c.Progress.Crack), c.Save.Bank >= c.PlansPrice(), null, "!", StateRed);
                    if (pending >= 0 && !Cards[pending].interactable) pending = -1;   // the bank fell short while it was selected
                }
                else { pending = -1; plans = new int[0]; }
                Prompt.text = pending < 0 ? StopText.DefectorPrompt
                    : pending == 0 ? StopText.ConfirmLine(StopText.ExpungeName, DealPrice(0), StopText.ExpungeWarning(c.Progress.Crack), false)
                    : StopText.ConfirmLine(StopText.PlansName + " " + Stops.UnitName(plans[pending - 1]), DealPrice(pending), StopText.PlansWarning(c.Progress.Crack), true);   // GF-6: the warning again before the pay
                VowsLine.text = DealsText(p, c.Progress.Crack);
            }
            else
            {
                for (int i = 0; i < shown.Length && i < Cards.Length; i++)
                {
                    var v = shown[i];
                    SetCard(cards++, "", true, v.Stats != null && v.Stats.Length > 0 ? v.Stats[0].Icon : null, "+", Sodium);
                    Faces[i].Show(v);   // GDD-D233 (4): the face draws the vow (name, lore, stat rows), always open
                }
                open = asking;
                Prompt.text = VowText.Prompt;
                VowsLine.text = HeldText(c.Save.Vows);
            }
            for (int i = cards; i < Cards.Length; i++) Cards[i].gameObject.SetActive(false);
            if (stop != StopType.Defector) pending = -1; else for (int i = 0; i < cards; i++) MarkSelected(Cards[i], i == pending);

            // Repair (GDD-D153 (5): only the Chapel and the Night Bazaar repair) is the row's last card, shown once the vow is answered (the vow comes first)
            bool bazaar = stop == StopType.Bazaar;
            bool repairs = (safehouse || bazaar) && !asking;
            Repair.gameObject.SetActive(repairs);
            int want = max - p.CarriedArmor;
            if (safehouse || bazaar)
            {
                int price = bazaar ? c.StallRepairPrice(want) : c.SafehouseRepairPrice(want);
                Repair.interactable = want > 0 && (bazaar ? c.Save.Bank > 0 : true) && !asking;
                SetRow(RepairSlot, StopText.RepairCard(now, max, want, price, bazaar, c.StallArmourPerScrap, bazaar && c.Save.Bank < price), "armour", null, Bone);
                Note.text = bazaar && !open && stock.Length > 0 ? StopText.StallShut : "";
            }
            else { Repair.interactable = false; Note.text = stop == StopType.Defector && !open ? StopText.DealDone : ""; }

            int n = cards + (repairs ? 1 : 0);
            for (int i = 0; i < cards; i++) home[i] = new Vector2(CardXFor(i, n), CardRowY);
            home[RepairSlot] = new Vector2(CardXFor(cards, n), CardRowY);
            if (hover >= 0 && (hover >= row.Length || !row[hover].gameObject.activeSelf)) hover = -1;
            PaintCards();

            Prompt.gameObject.SetActive(open); WalkOn.gameObject.SetActive(asking);   // 77e888aa: WALK ON only while a vow waits; CONTINUE walks on from a deal or a stall
            VowsLine.gameObject.SetActive(!open);
            CoopLine.gameObject.SetActive(game.InCoop || (game.Link != null && game.Link.Feed != null));
            Note.gameObject.SetActive(!asking && Note.text.Length > 0);
            Continue.interactable = !asking; Quit.interactable = !asking;
            Continue.gameObject.SetActive(!asking); Quit.gameObject.SetActive(!asking);   // 77e888aa: no grey button while the vow waits: the cards and WALK ON are the only choices
            Grey(Continue, PInk.Pink); GreyLink(Quit); GreyLink(WalkOn);
            Msg.text = msg;
            HlUi.SetText(Continue, $"CONTINUE: {StopFeel.RouteName(op.Route[System.Math.Min(p.Step + 1, op.Route.Length - 1)]).ToUpperInvariant()}");
            HlUi.SetText(Quit, "SAVE & QUIT"); HlUi.FitWord(Quit);
        }

        /// <summary>77e888aa: the small corner tag: "OP 1 · UNDERCITY · STEP 2 OF 3" and, under it, "ARMOUR 40 / 100".</summary>
        public static string CornerTag(int opId, string opName, int step, int steps, int armour, int max) =>
            $"OP {opId} · {(opName ?? "").ToUpperInvariant()} · STEP {step + 1} OF {steps}\nARMOUR {armour} / {max}";

        /// The route as text with the current step in brackets and an Unknown step as "?", e.g. "Convoy > [?] > Sabotage > ? > Uplink raid".
        public static string Route(OpDef op, int at)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < op.Route.Length; i++)
            {
                if (i > 0) sb.Append(" > ");
                if (i == at) sb.Append('[');
                sb.Append(StopFeel.RouteName(op.Route[i]));
                if (i == at) sb.Append(']');
            }
            return sb.ToString();
        }

        /// The "YOUR VOWS" line: the names held, or none.
        public static string HeldText(int mask)
        {
            var sb = new StringBuilder("YOUR VOWS: ");
            bool any = false;
            foreach (var v in Vows.All) if (Vows.Kept(v.Id) && Vows.Holds(mask, v.Id)) { if (any) sb.Append(", "); sb.Append(v.Name); any = true; }   // GDD-D224, GDD-D233: a cut vow is never named
            if (!any) sb.Append("none");
            return sb.ToString();
        }

        StopType stopNow = StopType.Chapel;
        int[] stock = new int[0];
        int[] plans = new int[0];   // the Plans cards on offer (Stops.Unit types), after the Expunge card

        /// The Bazaar met again (or shut): what this visit bought.
        static string BoughtText(Campaign c, int[] stock)
        {
            var sb = new StringBuilder("BOUGHT HERE: ");
            bool any = false;
            foreach (int g in stock) if (c.StallSold(g)) { if (any) sb.Append(", "); sb.Append(Stops.GoodName(g)); any = true; }
            if (!any) sb.Append("nothing");
            return sb.ToString();
        }

        // A choice card: its words (closed: Brief; open: all of it), whether it can be taken, and its emblem.
        void SetCard(int i, string text, bool live, string icon, string mark, Color colour)
        {
            if (i < 0 || i >= Cards.Length) return;
            Cards[i].gameObject.SetActive(true); Cards[i].interactable = live;   // greyed when the bank is short; the details open on hover (PaintCards)
            SetRow(i, text, icon, mark, colour);
            if (Faces != null && Faces[i] != null) Faces[i].SetActive(false);   // a vow card turns its face back on after this
        }

        void SetRow(int i, string text, string icon, string mark, Color colour)
        {
            cardFull[i] = text; cardHead[i] = Brief(text); HlUi.SetText(row[i], cardHead[i]);
            SetEmblem(i, icon, mark, colour);
        }

        /// The Defector met again (or answered): this op's Crackdown tier now (GDD-D158) and the types exposed this op.
        public static string DealsText(OpProgress p, int crack)
        {
            var sb = new StringBuilder(CrackdownStrip.CampaignLine(crack)).Append(" · EXPOSED: ");
            bool any = false;
            for (int u = 0; u < Stops.ExposedTypes; u++) if ((p.Exposed >> u & 1) != 0) { if (any) sb.Append(", "); sb.Append(Stops.UnitName(u)); any = true; }
            if (!any) sb.Append("none");
            return sb.ToString();
        }

        // ---- the Defector's two presses (GDD-D153 (8), kr0: "the player must clearly know before choosing"): the first press selects a deal and shows
        // what it costs, the second on the same card pays; another card moves the selection, Esc or walking on cancels it.
        int pending = -1;
        /// <summary>The deal card selected by the first press (0 Expunge records, 1.. the Plans on offer), -1 none.</summary>
        public int PendingDeal => pending;
        /// <summary>The price the card asks (Expunge records, or any Plans: flat).</summary>
        public int DealPrice(int card) { var c = game != null ? game.Campaign : null; return c == null ? 0 : card == 0 ? c.WipePrice() : c.PlansPrice(); }
        /// <summary>Esc: backs out of a selected deal (nothing paid). True when a selection was cleared.</summary>
        public bool CancelDeal() { if (pending < 0) return false; pending = -1; msg = ""; Refresh(); return true; }
        static void MarkSelected(Button b, bool on)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>(); if (img != null && b.interactable) img.color = on ? Sodium : HlUi.Paper;
        }

        /// A card press: a vow at the Chapel, a deal at the Defector (card 0 Expunge records, then the Plans on offer; two presses), a weapon at the Bazaar.
        public string DoTake(int card)
        {
            string err;
            int bankBefore = game != null && game.Campaign != null ? game.Campaign.Save.Bank : 0;
            if (stopNow == StopType.Bazaar)
            {
                err = card >= stock.Length ? game.BuyRelink() : game.BuyAtStall(card, out _);   // GDD-D224: weapons only, so nothing malfunctions; GDD-D240: the card after them is the Relink spike
                msg = err ?? "";
                if (err == null) Bought(bankBefore, StopFeel.Sold, CardAt(card));
                Refresh(); return err;
            }
            if (stopNow == StopType.Defector)
            {
                if (!game.Campaign.DefectorOpen) { pending = -1; return "no deal is offered here"; }
                if (card < 0 || card > plans.Length) return "no such deal";
                if (game.Campaign.Save.Bank < DealPrice(card)) { msg = "not enough scrap"; Refresh(); return msg; }
                if (card == 0 && game.Campaign.Progress.Crack <= 0) { msg = "no records to expunge"; Refresh(); return msg; }   // greyed: never selects
                if (pending != card) { pending = card; msg = ""; Refresh(); return null; }   // the first press only selects: the card shows its price and asks again
                pending = -1;
                err = card == 0 ? game.TakeExpunge() : game.TakePlans(plans[card - 1]);
            }
            else
            {
                if (card < 0 || card >= shown.Length) return "no such vow";
                err = game.TakeVow(shown[card].Id);
            }
            msg = err ?? ""; Refresh();
            if (err == null) Bought(bankBefore, StopFeel.Taken, VowsLine.rectTransform.anchoredPosition);   // the cards are gone: the stamp lands by the line that names what was taken
            return err;
        }
        // ---- the feel (juicer, GDD-D153; StopFeel holds the numbers). Views only: every beat follows a call that already succeeded.

        RectTransform panel; Vector2 panelHome;
        Text stamp; Image revealCover; Text revealMark;
        float revealT = -1f, stampT = -1f, countT = -1f; bool revealSounded;
        int countFrom, countTo, countShown; float lastCountTick = -99f;
        /// <summary>The stamp on screen (SOLD, TAKEN; null when none) and the reveal's cover alpha, for the tests.</summary>
        public string StampShown => stamp != null && stamp.gameObject.activeSelf ? stamp.text : null;
        public float RevealCoverShown => revealCover != null && revealCover.gameObject.activeSelf ? revealCover.color.a : 0f;
        public Vector2 PanelOffset => panel != null ? panel.anchoredPosition - panelHome : Vector2.zero;
        public bool Counting => countT >= 0f;

        void BuildFeel(RectTransform root, RectTransform p)
        {
            stamp = HlUi.Label(p, "", 60, StopFeel.StampColour, Vector2.zero, new Vector2(560, 96), TextAnchor.MiddleCenter, true, 3f);
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, StopFeel.StampTilt); stamp.gameObject.SetActive(false);
            revealCover = HlUi.Img(root, "Reveal", null, new Color(0.04f, 0.035f, 0.07f, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(revealCover.rectTransform);
            revealMark = HlUi.Label(revealCover.rectTransform, StopFeel.UnknownMark, 320, PanelBack, Vector2.zero, new Vector2(600, 520), TextAnchor.MiddleCenter, true, 4f);
            revealCover.gameObject.SetActive(false);
        }

        // ---- the slow intro (StopFeel.SceneFade / PanelAt): the picture rises out of black, then the panel fades in; Space skips the wait.
        CanvasGroup panelGroup; Image veil; Text introHint;
        float introT = -1f, veilA; bool introSkipped; int skipFrame = -1;
        /// <summary>Tests (batch mode skips the intro) run it anyway when this is set before Show(true).</summary>
        public bool ForceIntro;
        /// <summary>True while the stop is still fading in (the panel is not yet fully there).</summary>
        public bool Introducing => introT >= 0f;
        public float PanelAlphaShown => panelGroup != null ? panelGroup.alpha : 1f;
        /// <summary>True when the panel's buttons take input (false while the stop fades in, and on the frame a Space skipped it).</summary>
        public bool PanelLive => panelGroup == null || panelGroup.interactable;
        public float VeilShown => veil != null && veil.gameObject.activeSelf ? veil.color.a : 0f;

        void StartIntro()
        {
            if (panelGroup == null || (Application.isBatchMode && !ForceIntro)) return;
            introT = 0f; veilA = 1f; introSkipped = false; skipFrame = -1;
            veil.gameObject.SetActive(true); SetAlpha(veil, 1f);
            panelGroup.alpha = 0f; panelGroup.interactable = false; panelGroup.blocksRaycasts = false;
            if (introHint == null)
            {
                introHint = HlUi.Label(veil.rectTransform.parent as RectTransform, "SPACE", 22, PInk.Hex("e8e0cc"), new Vector2(-380f, -480f), new Vector2(300, 34), TextAnchor.MiddleCenter);
                introHint.transform.SetAsLastSibling();
            }
            introHint.gameObject.SetActive(false);
        }

        /// <summary>Space: the panel comes now; the picture finishes lifting quickly rather than jumping.</summary>
        public void SkipIntro()
        {
            if (introT < 0f) return;
            float at = StopFeel.PanelAtFor(Hardlight.Runtime.Feel.FeelSettings.Reduced);
            if (introT < at) { introT = at; introSkipped = true; }
            skipFrame = Time.frameCount;   // the same Space must not also press the button under it: the group stays shut for this frame
        }

        /// <summary>Advances the intro by dt seconds of unscaled time (Update calls it; tests step it).</summary>
        public void TickIntro(float dt)
        {
            if (introT < 0f || panelGroup == null) return;
            bool reduced = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            introT += dt;
            float target = StopFeel.SceneVeil(introT, reduced);
            veilA = Mathf.MoveTowards(veilA, target, dt * (introSkipped ? 4f : 10f));
            SetAlpha(veil, veilA);
            float a = StopFeel.PanelAlpha(introT, reduced);
            panelGroup.alpha = a;
            bool live = a > 0.2f && Time.frameCount > skipFrame;
            panelGroup.interactable = live; panelGroup.blocksRaycasts = live;
            if (introHint != null) introHint.gameObject.SetActive(introT > 1.2f && a <= 0f && !reduced);
            if (introT >= StopFeel.IntroEnd(reduced) && veilA <= 0.001f && Time.frameCount > skipFrame) EndIntro();
        }

        void EndIntro()
        {
            introT = -1f; introSkipped = false; skipFrame = -1;
            if (panelGroup != null) { panelGroup.alpha = 1f; panelGroup.interactable = true; panelGroup.blocksRaycasts = true; }
            if (veil != null) veil.gameObject.SetActive(false);
            if (introHint != null) introHint.gameObject.SetActive(false);
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        // The "?" opens: the ink cover with its mark, lifting off the stop (it never blocks a click: raycasts pass through).
        void StartReveal()
        {
            if (revealCover == null) return;
            revealT = 0f; revealSounded = false;
            revealCover.gameObject.SetActive(true); SetAlpha(revealCover, 1f); SetAlpha(revealMark, 1f); revealMark.rectTransform.localScale = Vector3.one;
        }

        void EndFeel()
        {
            revealT = stampT = countT = -1f;
            if (revealCover != null) revealCover.gameObject.SetActive(false);
            if (stamp != null) stamp.gameObject.SetActive(false);
            if (panel != null) panel.anchoredPosition = panelHome;
        }

        // A buy, a deal or a vow went through: the register, the stamp, the bank's count.
        void Bought(int bankBefore, string word, Vector2 at)
        {
            var c = game != null ? game.Campaign : null; int bankNow = c != null ? c.Save.Bank : bankBefore;
            if (bankNow < bankBefore) { var gfx = Hardlight.Runtime.Feel.GarageFx.Instance; if (gfx != null) gfx.Play(Hardlight.Runtime.Feel.GarageSound.Register, 0.85f, 1f); }   // the stall rings it up
            if (bankNow != bankBefore) { countFrom = bankBefore; countTo = bankNow; countShown = bankBefore; countT = 0f; Info.text = StopFeel.InfoLine(countShown); }
            stamp.text = word; stamp.color = StopFeel.StampColour;
            stamp.rectTransform.anchoredPosition = at;
            stamp.gameObject.SetActive(true); stampT = 0f;
            Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.UiCues.Stamp(true));
            TickFeel(0f);
        }

        // Where a stall stamp lands: on its own card (the row's home, not the raised spot); a vow or a deal's stamp lands by the line naming it.
        Vector2 CardAt(int card) => card >= 0 && card < Cards.Length ? home[card] : VowsLine.rectTransform.anchoredPosition;

        static void SetAlpha(Graphic g, float a) { var col = g.color; if (Mathf.Abs(col.a - a) < 0.002f) return; col.a = a; g.color = col; }

        /// <summary>Advances the stop's feel by dt seconds of unscaled time (Update calls it; tests call it to step the beats).</summary>
        public void TickFeel(float dt)
        {
            bool reduced = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            if (revealT >= 0f && revealCover != null)
            {
                revealT += dt;
                SetAlpha(revealCover, StopFeel.RevealCover(revealT, reduced)); SetAlpha(revealMark, StopFeel.RevealCover(revealT, reduced));
                float k = StopFeel.MarkScale(revealT, reduced); revealMark.rectTransform.localScale = new Vector3(k, k, 1f);
                if (!revealSounded && StopFeel.Revealed(revealT, reduced)) { revealSounded = true; Hardlight.Runtime.Feel.UiSfx.Play(StopFeel.RevealCue(stopNow)); }
                if (StopFeel.Revealed(revealT, reduced)) { revealT = -1f; revealCover.gameObject.SetActive(false); }
            }
            if (stampT >= 0f && stamp != null)
            {
                stampT += dt;
                float k = StopFeel.StampScale(stampT, reduced); stamp.rectTransform.localScale = new Vector3(k, k, 1f);
                SetAlpha(stamp, StopFeel.StampAlpha(stampT, reduced));
                if (stampT >= StopFeel.StampHold + StopFeel.StampFade) { stampT = -1f; stamp.gameObject.SetActive(false); }
            }
            if (countT >= 0f)
            {
                countT += dt;
                int v = Hardlight.Runtime.Feel.GarageCues.CountShown(countFrom, countTo, countT);
                if (v != countShown)
                {
                    countShown = v; Info.text = StopFeel.InfoLine(v);
                    float progress = countFrom == countTo ? 1f : (countFrom - v) / (float)(countFrom - countTo);
                    var tick = Hardlight.Runtime.Feel.UiCues.CountTick(progress);
                    if (v != countTo && Time.unscaledTime - lastCountTick >= tick.Gap) { lastCountTick = Time.unscaledTime; Hardlight.Runtime.Feel.UiSfx.Play(tick); }
                }
                if (countT >= Hardlight.Runtime.Feel.GarageCues.CountTime) { countT = -1f; countShown = countTo; Info.text = StopFeel.InfoLine(countTo); }
            }
        }

        public string DoWalkOn() { pending = -1; var err = stopNow == StopType.Bazaar ? game.WalkOnFromStall() : stopNow == StopType.Defector ? game.WalkOnFromDefector() : game.SkipVow(); msg = err ?? ""; Refresh(); return err; }

        static readonly Color Off = new Color(0.22f, 0.22f, 0.24f, 1f), OffText = new Color(1f, 1f, 1f, 0.35f);
        static void Grey(Button b, Color live, bool darkText = false)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>(); if (img != null) img.color = b.interactable ? live : Off;
            var t = b.GetComponentInChildren<Text>(true); if (t != null) t.color = b.interactable ? (darkText ? HlUi.Ink0 : Color.white) : OffText;
        }

        public string DoRepair() { var err = game.RepairAtSafehouse(); msg = err ?? ""; Refresh(); return err; }
        public string DoContinue() { var err = game.ContinueFromRestStop(); if (err != null) { msg = err; Refresh(); } return err; }
        public string DoQuit() { var err = game.QuitAtRestStop(); if (err != null) { msg = err; Refresh(); } return err; }
    }
}
