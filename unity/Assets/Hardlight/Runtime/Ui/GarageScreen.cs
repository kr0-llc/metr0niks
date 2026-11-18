using System;
using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The garage after concept ASSET-044 r1 #1 (kr0 2026-11-08: "keep the three stats not five. keep this simple ... don't have multiple
    // workbenches"). The mech stands large in its one bay on the left and wears the selected part (GarageMech). Top left: scrap, and two
    // small links ("Netsight hand", "Replay a seed") that open one small panel. Right: one cream panel with six slot tabs with icons, a
    // short scrolling part list (name, owned or price), three bars with the change as + or -, and one button that says what it does
    // (FIT, BUY 79, NEED 30 MORE); upgrade and repair sit small under it. Pinned to the panel: the shared contract note. DROP IN bottom right.
    public sealed class GarageScreen : MonoBehaviour
    {
        // The stat bars, in order (GDD-D87, kr0 2026-11-08: three, not five). Power and Weight stay rules; to show them, add them here.
        public enum StatBar { Power, Armour, Speed, Weight, Heat }
        public static readonly StatBar[] Bars = { StatBar.Armour, StatBar.Speed, StatBar.Heat };

        HlGame game;
        Slot slot = Slot.ArmR; string selected;
        readonly List<Button> tabs = new List<Button>(); readonly List<Button> rows = new List<Button>();
        HlUi.Bar[] bars; Text[] signs; Text bank, hint, msg, line, noteName, noteLine, bwLine, noteGoal, notePay, noteLevel, seedLabel, codeText, handHint;
        Button action, upgrade, repair, drop, counter; Text opStatus;
        static readonly int[] NetCards = { NetsightRules.Blackout, NetsightRules.Decoy, NetsightRules.Supply, NetsightRules.Ping };
        readonly Button[] powerCards = new Button[NetCards.Length], slotButtons = new Button[Loadout.HandSize]; int handSlot, netSel = NetsightRules.Blackout; Button netUpgrade;
        InputField seedField; Image hintBack; RectTransform handPanel, seedPanel, listContent; ScrollRect list;
        public RectTransform Panel { get; private set; }            // the juicer slides the list in on a tab change
        public RectTransform Note { get; private set; }             // the pinned contract note
        public GameObject Default => drop.gameObject;
        public Button DropButton => drop;
        public Button ActionButton => action;   // tests read the refit greying
        public Button UpgradeButton => upgrade;
        public Button RepairButton => repair;
        public string Message => msg.text;
        public IReadOnlyList<Button> Rows => rows;
        public Text NoteHead { get; private set; }
        public Text Chips { get; private set; }                    // Power and Weight, only when the selected part changes them (GDD-D87)
        public string NoteName => noteName.text;
        public string NotePay => notePay.text;
        // In co-op the room plays the host's seed at the lobby's level (NetHost.EffectiveLevel), so the shared note reads those; tests set it.
        public Func<(int seed, int level)?> LobbySource;

        // the juicer's hooks (GarageFx): a part was picked (the mech previews it), a part was fitted or bought onto the mech
        public event Action<Slot, string> OnSelect, OnFit;

        public static readonly string[] SlotNames = { "CORE", "ARM R", "ARM L", "SHOULDER", "LEGS", "REACTOR" };
        static readonly string[] SlotWords = { "core", "light arm", "heavy arm", "shoulder", "legs", "reactor" };

        public static GarageScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlGarage", 30); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<GarageScreen>(); s.game = g; s.Build(); return s;
        }

        static readonly Color PanelBack = PInk.Hex("f4ecdc"), NoteBack = PInk.Hex("e9f6f7");
        const float PW = 540f, PH = 800f, RowH = 66f;

        void Build()
        {
            var root = HlUi.Node(transform, "Garage");
            // top left: the scrap, then the two small links
            var bk = HlUi.Img(root, "Bank", HlUi.Panel, HlUi.Dark, new Vector2(-800, 486), new Vector2(260, 72), new Vector2(0.5f, 0.5f));
            bank = HlUi.Label(bk.rectTransform, "", 44, HlUi.Paper, Vector2.zero, new Vector2(240, 66), TextAnchor.MiddleCenter, true);
            HlUi.Button(root, "Netsight hand", new Vector2(-848, 420), new Vector2(170, 40), HlUi.Paper, () => Fold(handPanel), 20, false);
            HlUi.Button(root, "Replay a seed", new Vector2(-670, 420), new Vector2(170, 40), HlUi.Paper, () => Fold(seedPanel), 20, false);
            // Dao's counter opens the city map once First Light is taken (slice 6b); a one-line status says where the campaign stands
            counter = HlUi.Button(root, "Opens after First Light", new Vector2(-420, 420), new Vector2(290, 40), HlUi.Paper, () => { if (game != null && CounterOpen(game.Campaign)) game.ShowCityMap(); }, 20, false);
            opStatus = HlUi.Label(root, "", 20, HlUi.Paper, new Vector2(140, 490), new Vector2(440, 36), TextAnchor.MiddleCenter, false, 1.5f);

            // the panel
            Panel = HlUi.Img(root, "Panel", HlUi.Panel, PanelBack, new Vector2(650, 130), new Vector2(PW, PH), new Vector2(0.5f, 0.5f)).rectTransform;
            var body = HlUi.Node(Panel, "Body"); body.offsetMin = body.offsetMax = new Vector2(0, -20);   // the panel's contents, its top kept where it was
            for (int i = 0; i < 6; i++)
            {
                int s = i;
                var tb = HlUi.Button(body, "", new Vector2(-PW / 2 + 50 + i * 88, 352), new Vector2(82, 92), HlUi.Paper, () => PickSlot((Slot)s), 15, false);
                tb.name = "Tab " + SlotNames[i];
                var ic = HlUi.Img(tb.transform, "Icon", SlotIcons.For((Slot)i), HlUi.Paper, new Vector2(0, 12), new Vector2(54, 54), new Vector2(0.5f, 0.5f));
                ic.preserveAspect = true;
                var tl = tb.GetComponentInChildren<Text>(); tl.text = SlotNames[i]; tl.alignment = TextAnchor.LowerCenter; tl.fontSize = 15;
                tabs.Add(tb);
            }
            // the part list: three rows show, the rest scroll
            var vp = HlUi.Img(body, "List", HlUi.Panel, Color.white, new Vector2(0, 186), new Vector2(PW - 40, 3 * RowH + 18), new Vector2(0.5f, 0.5f)).rectTransform;
            vp.gameObject.AddComponent<RectMask2D>(); vp.GetComponent<Image>().raycastTarget = true;
            listContent = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            listContent.SetParent(vp, false);
            listContent.anchorMin = new Vector2(0, 1); listContent.anchorMax = new Vector2(1, 1); listContent.pivot = new Vector2(0.5f, 1);
            listContent.anchoredPosition = Vector2.zero; listContent.sizeDelta = new Vector2(0, RowH);
            list = vp.gameObject.AddComponent<ScrollRect>(); list.content = listContent; list.viewport = vp; list.horizontal = false; list.movementType = ScrollRect.MovementType.Clamped; list.scrollSensitivity = 30f;
            line = HlUi.Label(body, "", 20, HlUi.Ink0, new Vector2(0, 62), new Vector2(PW - 50, 44), TextAnchor.MiddleLeft, false, 0f);
            Chips = HlUi.Label(body, "", 18, PInk.Hex("6a5a8a"), new Vector2(0, 26), new Vector2(PW - 50, 26), TextAnchor.MiddleLeft, true);
            // three bars with a + or - for the selected part's change
            bars = new HlUi.Bar[Bars.Length]; signs = new Text[Bars.Length];
            for (int i = 0; i < Bars.Length; i++)
            {
                float y = -10 - i * 70;
                HlUi.Label(body, Bars[i].ToString().ToUpperInvariant(), 24, HlUi.Ink0, new Vector2(-PW / 2 + 130, y), new Vector2(220, 30), TextAnchor.MiddleLeft, true);
                bars[i] = HlUi.MakeBar(body, "", new Vector2(-26, y - 30), PW - 130);
                var track = (RectTransform)bars[i].Now.transform.parent; track.sizeDelta = new Vector2(PW - 130, 30);
                bars[i].Value.fontSize = 18; bars[i].Value.rectTransform.anchoredPosition = new Vector2((PW - 130) / 2 - 116, 0);
                signs[i] = HlUi.Label(body, "", 44, HlUi.Ink0, new Vector2(PW / 2 - 40, y - 30), new Vector2(44, 44), TextAnchor.MiddleCenter, true);
            }
            float below = -10 - Bars.Length * 70;
            action = HlUi.Button(body, "FIT", new Vector2(0, below - 26), new Vector2(280, 76), PInk.Pink, Act, 40);
            upgrade = HlUi.Button(body, "UPGRADE", new Vector2(-110, below - 96), new Vector2(210, 40), HlUi.Paper, Upgrade, 18, false);
            repair = HlUi.Button(body, "REPAIR", new Vector2(110, below - 96), new Vector2(210, 40), HlUi.Paper, Repair, 18, false);
            msg = HlUi.Label(body, "", 20, PInk.Pink, new Vector2(0, below - 132), new Vector2(PW - 40, 26), TextAnchor.MiddleCenter, false, 0f);

            // the shared contract, pinned over the panel's lower left corner
            Note = HlUi.Img(root, "ContractNote", HlUi.Panel, NoteBack, new Vector2(470, -392), new Vector2(270, 232), new Vector2(0.5f, 0.5f)).rectTransform;
            Note.localRotation = Quaternion.Euler(0, 0, 2.5f);
            HlUi.Img(Note, "Pin", HlUi.Ring, PInk.Pink, new Vector2(0, 108), new Vector2(26, 26), new Vector2(0.5f, 0.5f));
            NoteHead = HlUi.Label(Note, "CONTRACT · SHARED", 20, PInk.Hex("1a7f86"), new Vector2(0, 80), new Vector2(250, 26), TextAnchor.MiddleCenter, true);
            noteName = HlUi.Label(Note, "", 30, HlUi.Ink0, new Vector2(0, 46), new Vector2(250, 36), TextAnchor.MiddleCenter, true);
            noteLine = HlUi.Label(Note, "", 16, HlUi.Ink0, new Vector2(0, 2), new Vector2(252, 62), TextAnchor.MiddleCenter);
            noteGoal = HlUi.Label(Note, "", 24, HlUi.Ink0, new Vector2(0, -44), new Vector2(250, 30), TextAnchor.MiddleCenter, true);
            notePay = HlUi.Label(Note, "", 22, HlUi.Ink0, new Vector2(0, -70), new Vector2(250, 28), TextAnchor.MiddleCenter);
            noteLevel = HlUi.Label(Note, "", 16, HlUi.Dark, new Vector2(0, -96), new Vector2(250, 22), TextAnchor.MiddleCenter);

            // DROP IN, big and pink, bottom right
            drop = HlUi.Button(root, "DROP IN", new Vector2(770, -432), new Vector2(330, 116), PInk.Pink, () => { if (game.InCoop) game.ReturnToLobby(); else game.ShowBriefing(); }, 64);   // co-op: back to the lobby, where Ready sends the loadout

            // the folds: one small panel each, off by default
            seedPanel = HlUi.Img(root, "SeedFold", HlUi.Panel, HlUi.Paper, new Vector2(-660, 300), new Vector2(520, 180), new Vector2(0.5f, 0.5f)).rectTransform;
            seedLabel = HlUi.Label(seedPanel, "", 20, HlUi.Ink0, new Vector2(0, 58), new Vector2(480, 28), TextAnchor.MiddleCenter, false, 0f);
            var sbg = HlUi.Img(seedPanel, "SeedField", HlUi.Panel, Color.white, new Vector2(0, 16), new Vector2(440, 44), new Vector2(0.5f, 0.5f));
            sbg.raycastTarget = true;
            var stext = HlUi.Label(sbg.rectTransform, "", 28, HlUi.Ink0, Vector2.zero, new Vector2(420, 46), TextAnchor.MiddleCenter);
            var sph = HlUi.Label(sbg.rectTransform, "blank = random", 24, new Color(0.35f, 0.33f, 0.45f), Vector2.zero, new Vector2(420, 46), TextAnchor.MiddleCenter);
            stext.horizontalOverflow = sph.horizontalOverflow = HorizontalWrapMode.Overflow;
            seedField = sbg.gameObject.AddComponent<InputField>();
            seedField.textComponent = stext; seedField.placeholder = sph; seedField.characterLimit = 24; seedField.lineType = InputField.LineType.SingleLine;
            seedField.onValueChanged.AddListener(t => game.SetSeedText(t));
            HlUi.Button(seedPanel, "COPY RESUME CODE", new Vector2(0, -36), new Vector2(300, 40), HlUi.Dark, () => { game.CopyResumeCode(); codeText.text = "copied " + HlGame.ShortCode(game.ResumeCode()); }, 18, false);
            codeText = HlUi.Label(seedPanel, "", 16, HlUi.Ink0, new Vector2(0, -72), new Vector2(480, 24), TextAnchor.MiddleCenter);

            handPanel = HlUi.Img(root, "HandFold", HlUi.Panel, HlUi.Paper, new Vector2(-560, 250), new Vector2(720, 290), new Vector2(0.5f, 0.5f)).rectTransform;
            handHint = HlUi.Label(handPanel, "", 17, HlUi.Ink0, new Vector2(0, 124), new Vector2(680, 26), TextAnchor.MiddleLeft, false, 0f);
            bwLine = HlUi.Label(handPanel, BandwidthLine, 15, PInk.Hex("6a5a8a"), new Vector2(0, 96), new Vector2(680, 24), TextAnchor.MiddleLeft, false, 0f);
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                int sl = i;
                slotButtons[i] = HlUi.Button(handPanel, "", new Vector2(-240 + i * 170, 64), new Vector2(160, 40), HlUi.Paper, () => { handSlot = sl; if (sl == 2) SeenNew(CampaignSave.NewSlot3); ShowHand(); }, 17, false);
            }
            netUpgrade = HlUi.Button(handPanel, "", new Vector2(0, -116), new Vector2(320, 36), HlUi.Dark, UpgradeNet, 16, false);
            for (int i = 0; i < NetCards.Length; i++)
            {
                int pw = NetCards[i];
                powerCards[i] = HlUi.Button(handPanel, "", new Vector2(-261 + i * 174, -26), new Vector2(166, 112), HlUi.Paper, () => PickPower(pw), 16, false);
            }
            seedPanel.gameObject.SetActive(false); handPanel.gameObject.SetActive(false);

            hintBack = HlUi.Img(root, "HintBack", HlUi.Panel, HlUi.Paper, new Vector2(-260, 486), new Vector2(560, 56), new Vector2(0.5f, 0.5f));
            hint = HlUi.Label(hintBack.rectTransform, "", 22, HlUi.Ink0, Vector2.zero, new Vector2(540, 52), TextAnchor.MiddleCenter, false, 0f);
        }

        public void Show(bool on) { gameObject.SetActive(on); }

        // ---- Dao's counter (slice 6b): the way to the city map. Hidden in the co-op garage (the room plays the host's op).

        public Button Counter => counter;
        public string StatusText => opStatus.text;
        /// True once First Light is taken: the counter opens the map.
        public static bool CounterOpen(Campaign c) => c != null && c.Progress != null && c.Progress.IsDone(Ops.FirstLight);

        public void RefreshCounter()
        {
            bool coop = game != null && game.InCoop; var c = game != null ? game.Campaign : null;
            counter.gameObject.SetActive(!coop); opStatus.gameObject.SetActive(!coop);
            bool open = CounterOpen(c);
            counter.interactable = open;
            HlUi.SetText(counter, open ? "DAO'S COUNTER: CITY MAP" : "Opens after First Light");
            opStatus.text = coop ? "" : StatusLine(c);
        }

        /// One line on the campaign: the op in progress with its step and alert, else what is next, else the nodes taken.
        public static string StatusLine(Campaign c)
        {
            var p = c != null ? c.Progress : null; if (p == null) return "";
            if (p.InOp)
            {
                var op = Ops.Get(p.Op);
                return $"OP {p.Op} {OpFlow.OpName(p.Op).ToUpperInvariant()} · STEP {p.Step + 1}/{op.Route.Length} · ALERT {op.Alert}{(p.Sweep ? " · SWEEP" : "")}";
            }
            if (!p.IsDone(Ops.FirstLight)) return $"NEXT: FIRST LIGHT · ALERT {Ops.Get(Ops.FirstLight).Alert}";
            int n = 0; for (int id = 1; id <= Ops.Count; id++) if (p.IsDone(id)) n++;
            return $"{n} OF {Ops.Count} NODES TAKEN";
        }

        void Fold(RectTransform p)
        {
            bool open = !p.gameObject.activeSelf;
            seedPanel.gameObject.SetActive(false); handPanel.gameObject.SetActive(false);
            p.gameObject.SetActive(open);
            if (open && p == handPanel) ShowHand();
        }

        void PickSlot(Slot s) { slot = s; selected = game.Campaign.FittedIn(slot); msg.text = ""; Refresh(); list.verticalNormalizedPosition = 1f; }

        void PickRow(string id) { selected = id; msg.text = ""; if (id != null && SalvageRules.IsNew(game.Campaign.Save, id)) { SalvageRules.MarkSeen(game.Campaign.Save, id); game.Save(game.Campaign.Save); } Refresh(); OnSelect?.Invoke(slot, id); }   // a crate item is New until the player looks at it

        public void Refresh()
        {
            HlUi.SetText(drop, game.InCoop ? "BACK TO LOBBY" : "DROP IN");
            RefreshCounter();
            var c = game.Campaign; var s = c.Save;
            if (selected == null && Parts.Starter[(int)slot] != null) selected = c.FittedIn(slot);
            for (int i = 0; i < tabs.Count; i++) tabs[i].GetComponent<Image>().color = i == (int)slot ? PInk.Hex("ff8cba") : HlUi.Paper;

            // the list: the slot's parts (Empty first for a slot with no starter part)
            foreach (var t in rows) Destroy(t.gameObject);
            rows.Clear();
            var parts = SlotParts(slot);
            for (int i = 0; i < parts.Count; i++) rows.Add(Row(parts[i], i));
            listContent.sizeDelta = new Vector2(0, Mathf.Max(1, parts.Count) * RowH + 8);

            // the preview: the loadout as it is against the loadout with the selected part fitted
            var now = c.ToLoadout(); var after = c.ToLoadout();
            after.Fitted[(int)slot] = selected;
            if (selected != null && !c.Owns(selected)) after.Wear[selected] = 0;
            var a = now.Derive(c.Rules); var b = after.Derive(c.Rules);
            // the mech in the bay wears the selected part before it is bought (kr0 2026-11-07)
            if (game.GarageMech != null) game.GarageMech.Show(after, slot, c.FittedIn(slot) != selected);
            for (int i = 0; i < Bars.Length; i++)
            {
                float va = Value(a, Bars[i]), vb = Value(b, Bars[i]);
                bars[i].Set(va, vb, MechStats.StatMax, HigherIsBetter(Bars[i]), $"{vb:0}");
                int sign = Change(va, vb, HigherIsBetter(Bars[i]));
                signs[i].text = sign > 0 ? "+" : sign < 0 ? "-" : "";
                signs[i].color = sign > 0 ? PInk.Hex("1aa89c") : PInk.Pink;
            }

            // the selected part: one plain line, then the one button
            var sel = Parts.Get(selected);
            Chips.text = ChipText(a, b);
            line.text = sel == null ? $"<b>Empty</b>: nothing on the {SlotWords[(int)slot]}." : $"<b>{sel.Name}</b>: {(string.IsNullOrEmpty(sel.Verb) ? sel.Desc : sel.Verb)}";
            bool owned = selected == null || c.Owns(selected), fitted = c.FittedIn(slot) == selected;
            bool refit = c.CanRefit();   // mid-op the garage is read only (Foundry rule, kr0 2026-11-18): grey the refit controls and say why
            action.interactable = refit && !fitted && (owned || c.CanBuy(selected));
            HlUi.SetText(action, ActionLabel(c, slot, selected));
            int up = selected != null ? c.UpgradePrice(selected) : 0; var o = c.Owned(selected ?? "");
            bool canUp = sel != null && sel.IsWeapon && owned && o != null;
            upgrade.gameObject.SetActive(canUp);
            if (canUp)
            {
                upgrade.interactable = refit && o.Mk < 3 && s.Bank >= up;
                HlUi.SetText(upgrade, o.Mk >= 3 ? "Mk III (max)" : $"Upgrade to Mk {Roman(o.Mk + 1)} · {up}");
            }
            int rep = c.RepairAllPrice();
            repair.gameObject.SetActive(rep > 0);
            repair.interactable = refit && rep > 0 && s.Bank > 0;
            if (!refit) msg.text = Campaign.RefitRefused;
            HlUi.SetText(repair, $"Repair all · {rep}");
            ShowPlan(); if (handPanel.gameObject.activeSelf) ShowHand();
            bank.text = $"{s.Bank}";
            codeText.text = HlGame.ShortCode(game.ResumeCode());
            if (seedField.text != game.SeedText) seedField.SetTextWithoutNotify(game.SeedText);
            bool first = s.Bank == 0 && s.Records.Extracts == 0;
            hint.text = first ? "Nothing to buy yet: drop in, extract, spend the scrap here." : "";
            hintBack.gameObject.SetActive(hint.text.Length > 0);
            if (first && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(drop.gameObject);
        }

        public const string BandwidthLine = "Bandwidth fills as you hit enemies and a cast spends it. A higher Mk costs less.";

        /// The range chip on an arm-R card: "30 m", and weak = true (shown red, "weak vs drones") when the gun reaches less than a drone's firing range. Null for other slots.
        public static (string text, bool weak)? RangeChip(PartDef p)
        {
            if (p == null || p.Slot != Slot.ArmR) return null;
            float m = p.Gun == GunKind.Shotgun ? HlTune.ShotgunRange : p.Gun == GunKind.Rail ? HlTune.RailRange : HlTune.GunRange;
            bool weak = m < HlTune.DroneRange;
            return ($"{m:0} m" + (weak ? " · weak vs drones" : ""), weak);
        }

        // The slot's parts in list order: Empty first for a slot with no starter, then the parts.
        public static List<PartDef> SlotParts(Slot s)
        {
            var l = new List<PartDef>();
            if (Parts.Starter[(int)s] == null) l.Add(null);
            foreach (var p in Parts.All) if (p.Slot == s) l.Add(p);
            return l;
        }

        public static float Value(MechStats s, StatBar b) => b == StatBar.Power ? s.Power : b == StatBar.Armour ? s.Armor : b == StatBar.Speed ? s.Speed : b == StatBar.Weight ? s.Weight : s.Heat;
        public static bool HigherIsBetter(StatBar b) => b != StatBar.Weight && b != StatBar.Heat;
        // +1 the selected part makes this bar better, -1 worse, 0 no change.
        public static int Change(float now, float after, bool higherIsBetter) => Mathf.Abs(after - now) < 0.5f ? 0 : (after > now) == higherIsBetter ? 1 : -1;

        // "+10 POWER  +18 WEIGHT": the two stats without a bar, shown only when the selected part changes them.
        public static string ChipText(MechStats now, MechStats after)
        {
            float dp = after.Power - now.Power, dw = after.Weight - now.Weight;
            string s = "";
            if (Mathf.Abs(dp) >= 0.5f) s += $"{(dp > 0 ? "+" : "")}{dp:0} POWER";
            if (Mathf.Abs(dw) >= 0.5f) s += (s.Length > 0 ? "   " : "") + $"{(dw > 0 ? "+" : "")}{dw:0} WEIGHT";
            return s;
        }

        (int seed, int level)? Lobby()
        {
            if (LobbySource != null) return LobbySource();
            if (game == null || !game.InCoop || game.Link == null) return null;
            var h = game.Link.Host; if (h != null) return (h.Seed, h.EffectiveLevel);
            var cl = game.Link.Client; if (cl != null && cl.SeedShown != 0) return (cl.SeedShown, cl.EffectiveLevelShown);
            return null;
        }

        // The one button says what it does: FITTED, FIT, BUY 79 or NEED 30 MORE.
        public static string ActionLabel(Campaign c, Slot slot, string id)
        {
            if (c.FittedIn(slot) == id) return "FITTED";
            if (id == null || c.Owns(id)) return "FIT";
            int price = Parts.Price(Parts.Get(id), c.Rules);
            return c.Save.Bank >= price ? $"BUY {price}" : $"NEED {price - c.Save.Bank} MORE";
        }

        // The note and the seed label for the seed the next drop-in will use (the field calls this on every keystroke, so it never steals focus).
        public void RefreshSeed() { ShowPlan(); }

        // The contract is the room's: both pilots' work counts and each living mech gets the pay (GDD Contracts).
        void ShowPlan()
        {
            var c = game.Campaign; var rules = c.Rules;
            int level = c.Save.Level; var pl = c.PlanFor(game.ChosenSeed);
            var next = game.NextRaidPreview();   // Foundry 6a review M6: an op step plays its own seed at the op's alert
            int seedShown = game.ChosenSeed; string opLine = null;
            if (next.HasValue) { seedShown = next.Value.seed; level = next.Value.level; pl = LevelPlan.For(seedShown, level); opLine = next.Value.what; }
            var lobby = Lobby();
            if (lobby.HasValue) { level = Math.Max(1, lobby.Value.level); pl = LevelPlan.For(lobby.Value.seed, level); }   // the room's raid, not this pilot's save
            noteName.text = LevelPlan.Name(pl.Contract);
            noteLine.text = LevelPlan.Desc(rules, pl.Contract) + (game.InCoop || lobby.HasValue ? " Both pilots' work counts." : "");
            noteGoal.text = $"0/{LevelPlan.Goal(rules, pl.Contract)}";
            notePay.text = $"+{LevelPlan.Pay(rules, level)} scrap each";
            noteLevel.text = $"LEVEL {level} · {LevelPlan.Name(pl.Condition).ToUpperInvariant()}";
            seedLabel.text = (opLine != null && !lobby.HasValue ? $"{opLine} · SEED {seedShown}" : game.SeedIsTyped ? $"SEED {game.ChosenSeed} (typed)" : $"SEED {game.ChosenSeed} (random)") + $" · twist: {LevelPlan.Desc(pl.Twist)}";
        }

        // ---- the Netsight hand (in its fold)

        void PickPower(int power)
        {
            var c = game.Campaign; netSel = power; msg.text = "";
            if (power == NetsightRules.Supply) SeenNew(CampaignSave.NewSupply);
            if (power != NetsightRules.Ping)
            {
                string err = c.SetHand(handSlot, power);
                if (err == null) game.Save(c.Save); else msg.text = err;
            }
            ShowHand();
        }

        public void RefreshHand() => ShowHand();   // tests read the hand fold's text

        void SeenNew(string id) { if (SalvageRules.IsNew(game.Campaign.Save, id)) { SalvageRules.MarkSeen(game.Campaign.Save, id); game.Save(game.Campaign.Save); } }

        void UpgradeNet() { Done(game.Campaign.UpgradeNet(netSel), false); }

        static string CostText(Power p, int mk, bool uplink) => mk >= 3 ? $"{Bandwidth.Cost(p, mk, uplink):0} Bandwidth" : $"Mk {Roman(mk + 1)}: {Bandwidth.Cost(p, mk, uplink):0} > {Bandwidth.Cost(p, mk + 1, uplink):0} Bandwidth";   // the fitted Uplink antenna cuts every cost

        void ShowHand()
        {
            var c = game.Campaign; var save = c.Save;
            var hand = save.Hand; if (!Loadout.HandValid(hand)) { save.Hand = Loadout.MigrateHand(hand); hand = save.Hand; }
            handHint.text = "<b>NETSIGHT HAND</b>: click a slot, then an ability. Tab opens the map; 1 and 2 cast. Trace is always on R. Middle click drops a Ping.";
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                bool open = i < save.HandOpen;
                slotButtons[i].GetComponentInChildren<Text>().text = open ? $"<b>[{i + 1}]</b> {NetsightView.Name((Power)hand[i])}" + (SalvageRules.IsNew(save, CampaignSave.NewSlot3) && i == 2 ? "  <color=#ff4f9a><b>NEW</b></color>" : "") : $"[{i + 1}] LOCKED: {ItemInfo.CrateGives}";
                slotButtons[i].interactable = open && c.CanRefit();
                slotButtons[i].GetComponent<Image>().color = open && i == handSlot ? PInk.Hex("ffd6e6") : open ? PInk.Hex("fff3d6") : PInk.Hex("cfc9bb");
            }
            for (int i = 0; i < powerCards.Length; i++)
            {
                int id = NetCards[i]; var p = (Power)id; int mk = c.NetMkOf(id); bool unlocked = c.NetUnlocked(id);
                int at = Array.IndexOf(hand, (byte)id);
                string head = (at >= 0 ? $"<color=#ff4f9a><b>[{at + 1}]</b></color> " : "") + $"<b>{NetsightView.Name(p)}</b>" + (unlocked ? $"  Mk {Roman(mk)}" : "") + (id == NetsightRules.Supply && SalvageRules.IsNew(save, CampaignSave.NewSupply) ? "  <color=#ff4f9a><b>NEW</b></color>" : "");
                string cost = unlocked ? CostText(p, mk, c.FittedIn(Slot.Shoulder) == "uplink") : "LOCKED";
                string verb = id == NetsightRules.Ping ? "always on R" : unlocked ? NetsightView.Verb(p) : ItemInfo.CrateGives;
                powerCards[i].GetComponentInChildren<Text>().text = $"{head}\n{cost}\n{verb}";
                powerCards[i].GetComponent<Image>().color = id == netSel ? PInk.Hex("ffd6e6") : at >= 0 ? PInk.Hex("fff3d6") : unlocked ? PInk.Hex("cfc9bb") : PInk.Hex("b7b1a3");
            }
            int price = c.NetUpgradePrice(netSel); int nmk = c.NetMkOf(netSel);
            netUpgrade.interactable = c.CanRefit() && c.NetUnlocked(netSel) && nmk < 3 && save.Bank >= price;
            HlUi.SetText(netUpgrade, !c.NetUnlocked(netSel) ? "LOCKED" : nmk >= 3 ? "MK III (MAX)" : $"{NetsightView.Name((Power)netSel)} MK {Roman(nmk + 1)} · {price}");
        }

        // ---- the rows

        static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

        // The part's card art (ASSET-034, Resources/HlItemCards/<id>), or null for a part with no card yet (ASSET-043 is a spec).
        public static Sprite CardArt(string id)
        {
            if (id == null) return null;
            if (art.TryGetValue(id, out var s) && s != null) return s;   // a sprite whose texture Unity unloaded (a scene change) is loaded again
            var tex = Resources.Load<Texture2D>("HlItemCards/" + id);
            s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
            art[id] = s;
            return s;
        }

        Button Row(PartDef p, int i)
        {
            var c = game.Campaign; var s = c.Save;
            string id = p?.Id;
            bool owned = p == null || c.Owns(id), fitted = c.FittedIn(slot) == id, sel = selected == id;
            var b = HlUi.Button(listContent, "", new Vector2(0, 0), new Vector2(PW - 64, RowH - 6), sel ? PInk.Hex("efe2cc") : HlUi.Paper, () => PickRow(id), 26, false);
            b.name = "Row " + (id ?? "empty");
            var rt = (RectTransform)b.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1); rt.anchoredPosition = new Vector2(-8, -6 - i * RowH);
            var cardArt = CardArt(id);
            var pic = HlUi.Img(b.transform, "Art", cardArt != null ? cardArt : HlUi.Panel, cardArt != null ? Color.white : PInk.Hex("d8cfba"), new Vector2(-(PW - 64) / 2 + 40, 0), new Vector2(64, 52), new Vector2(0.5f, 0.5f));
            pic.preserveAspect = cardArt != null;
            if (cardArt == null) HlUi.Label(pic.rectTransform, p == null ? "-" : Initials(p.Name), 20, HlUi.Ink0, Vector2.zero, new Vector2(60, 48), TextAnchor.MiddleCenter, true);
            var t = b.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; t.text = $"<b>{(p == null ? "Empty" : p.Name)}</b>";
            t.rectTransform.anchoredPosition = new Vector2(46, 0); t.rectTransform.sizeDelta = new Vector2(PW - 210, RowH - 10);
            string state = fitted ? "fitted" : owned && p != null && SalvageRules.IsNew(c.Save, p.Id) ? "<color=#ff4f9a><b>NEW</b></color>" : owned ? "owned" : s.Bank >= Parts.Price(p, c.Rules) ? $"<color=#ff4f9a><b>{Parts.Price(p, c.Rules)}</b></color>" : $"{Parts.Price(p, c.Rules)}";
            HlUi.Label(b.transform, state, 22, HlUi.Dark, new Vector2((PW - 64) / 2 - 86, 0), new Vector2(110, RowH - 10), TextAnchor.MiddleRight);
            var chip = RangeChip(p);
            if (chip.HasValue)
            {
                var cl = HlUi.Label(b.transform, chip.Value.text, 15, chip.Value.weak ? PInk.Pink : HlUi.Dark, Vector2.zero, new Vector2(PW - 210, 20), TextAnchor.MiddleLeft, chip.Value.weak);
                cl.name = "Range"; cl.rectTransform.anchoredPosition = new Vector2(46, -19);
                t.rectTransform.anchoredPosition = new Vector2(46, 9);
            }
            if (fitted && !sel) b.GetComponent<Image>().color = PInk.Hex("f6dfe8");
            return b;
        }

        static string Initials(string name)
        {
            string s = "";
            foreach (var w in name.Split(' ', '-')) if (w.Length > 0 && char.IsLetter(w[0])) s += char.ToUpperInvariant(w[0]);
            return s.Length > 3 ? s.Substring(0, 3) : s;
        }

        void Act()
        {
            var c = game.Campaign; string err;
            if (selected == null || c.Owns(selected)) err = c.Fit(slot, selected);
            else err = c.Buy(selected);
            Done(err, true);
        }

        void Upgrade() { Done(game.Campaign.Upgrade(selected), false); }
        void Repair() { int spent = game.Campaign.RepairAll(); Done(spent > 0 ? null : "not enough scrap to repair", false); }

        void Done(string err, bool fit)
        {
            msg.text = err ?? "";
            if (err == null) game.Save(game.Campaign.Save);   // a purchase is written at once
            Refresh();
            if (err == null && fit) OnFit?.Invoke(slot, selected);
        }

        static string Roman(int n) => n == 1 ? "I" : n == 2 ? "II" : "III";
    }

    // The six slot icons, drawn once in code as ink pictograms (no texture files): white fill (takes the tint), dark outline.
    public static class SlotIcons
    {
        static readonly Dictionary<Slot, Sprite> cache = new Dictionary<Slot, Sprite>();
        static float Circle(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        static float Box(float x, float y, float cx, float cy, float hx, float hy)
        {
            float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
            return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0);
        }
        static float U(float a, float b) => Mathf.Min(a, b);

        public static float Shape(Slot s, float x, float y)
        {
            switch (s)
            {
                case Slot.Core: return U(Mathf.Abs(Circle(x, y, 0, 0, 0.62f)) - 0.14f, Circle(x, y, 0, 0, 0.24f));                       // a ring round a core
                case Slot.ArmR: return U(Box(x, y, 0.1f, 0.12f, 0.78f, 0.13f), U(Box(x, y, -0.42f, -0.1f, 0.2f, 0.3f), Box(x, y, 0.1f, -0.12f, 0.6f, 0.08f)));   // a gun: barrel, grip
                case Slot.ArmL: return U(Box(x, y, -0.25f, 0, 0.45f, 0.32f), Box(x, y, 0.45f, 0, 0.42f, 0.09f));                          // a heavy: housing, spike
                case Slot.Shoulder: return U(Circle(x, y, 0, 0.05f, 0.5f), Box(x, y, 0, -0.45f, 0.62f, 0.16f));                          // a turret on its plate
                case Slot.Legs: return U(Box(x, y, -0.3f, 0.05f, 0.16f, 0.58f), U(Box(x, y, 0.3f, 0.05f, 0.16f, 0.58f), Box(x, y, 0, -0.66f, 0.62f, 0.12f)));   // two legs on feet
                default: return U(Mathf.Abs(Circle(x, y, 0, 0, 0.66f)) - 0.08f, U(Circle(x, y, 0, 0, 0.3f), Box(x, y, 0, 0, 0.7f, 0.06f)));   // a reactor
            }
        }

        public static Sprite For(Slot s)
        {
            if (cache.TryGetValue(s, out var sp) && sp != null) return sp;
            const int size = 64; float aa = 2.2f / size, outline = 0.1f;
            var px = new Color32[size * size];
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f, d = Shape(s, x, y);
                    float inside = Mathf.Clamp01(0.5f - d / aa), edge = Mathf.Clamp01(0.5f - (d - outline) / aa), ink = edge - inside;
                    byte v = (byte)(255 * (1f - ink));
                    px[j * size + i] = new Color32((byte)(v + 20 * ink), (byte)(v + 18 * ink), (byte)(v + 30 * ink), (byte)(255 * Mathf.Max(inside, edge)));
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "slot " + s, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply(false, false);
            return cache[s] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
