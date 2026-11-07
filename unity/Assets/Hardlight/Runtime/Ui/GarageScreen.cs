using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The garage (M2 plan): slot tabs, the slot's parts as tiles (price, rarity, wear, Mk, "affordable now"), five stat
    // bars previewing the selected part (coloured better or worse), the derived numbers, Buy / Fit / Upgrade, Repair All,
    // the next level's contract, condition and twist, the bank, and Drop in. The frame turns on its plinth behind it.
    public sealed class GarageScreen : MonoBehaviour
    {
        HlGame game;
        Slot slot = Slot.ArmR; string selected;
        readonly List<Button> tabs = new List<Button>(); readonly List<Button> tiles = new List<Button>();
        HlUi.Bar[] bars; Text derived, plan, bank, hint, msg, desc, codeText;
        Button action, upgrade, repair, drop;
        // The Netsight hand (GDD-D79): four ability cards (Blackout, Decoy, Supply, Ping), two hand slots on keys 1 and 2 and a locked third.
        // Click a slot, then an ability to put there (a repeat swaps). Ping is always on R. One upgrade button takes the last-clicked ability up a level.
        static readonly int[] NetCards = { NetsightRules.Blackout, NetsightRules.Decoy, NetsightRules.Supply, NetsightRules.Ping };
        readonly Button[] powerCards = new Button[NetCards.Length], slotButtons = new Button[Loadout.HandSize]; Text handHint; int handSlot, netSel = NetsightRules.Blackout; Button netUpgrade;
        InputField seedField; Text seedLabel; Image hintBack;
        RectTransform tileRoot;
        public GameObject Default => drop.gameObject;
        static readonly string[] SlotNames = { "CORE", "ARM-R", "ARM-L", "SHOULDER", "LEGS", "REACTOR" };

        public static GarageScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlGarage", 30); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<GarageScreen>(); s.game = g; s.Build(); return s;
        }

        // Layout after the board's "REFIT CONFIGURATION" panel (ink-garage.jpg): the workshop fills the left, one cream panel with a
        // black outline holds the slot tabs, the part cards, the stats and the buttons on the right. Cards along the bottom left carry
        // the next level and the bank. Reference size 1920 x 1080, centre origin.
        static readonly Color PanelBack = PInk.Hex("e9e2d0");
        const float PX = 556f;            // the right panel's centre

        void Build()
        {
            var root = HlUi.Node(transform, "Garage");
            // top-left: the title strip over the workshop
            var strip = HlUi.Img(root, "TitleStrip", HlUi.Panel, HlUi.Paper, new Vector2(-640, 478), new Vector2(560, 84), new Vector2(0.5f, 0.5f));
            HlUi.Label(strip.rectTransform, "THE GARAGE", 58, HlUi.Ink0, Vector2.zero, new Vector2(520, 76), TextAnchor.MiddleCenter, true);
            // the right panel
            HlUi.Img(root, "PanelBack", HlUi.Panel, PanelBack, new Vector2(PX, 0), new Vector2(770, 1056), new Vector2(0.5f, 0.5f));
            HlUi.Label(root, "REFIT CONFIGURATION", 44, HlUi.Ink0, new Vector2(PX, 480), new Vector2(740, 56), TextAnchor.MiddleCenter, true);
            // slot tabs: one row
            for (int i = 0; i < 6; i++)
            {
                int s = i;
                tabs.Add(HlUi.Button(root, SlotNames[i], new Vector2(PX - 308 + i * 123, 418), new Vector2(117, 60), HlUi.Dark, () => { slot = (Slot)s; selected = game.Campaign.FittedIn(slot); Refresh(); }, 22));
            }
            tileRoot = HlUi.Node(root, "Tiles");
            desc = HlUi.Label(root, "", 26, HlUi.Ink0, new Vector2(PX, -50), new Vector2(720, 96), TextAnchor.MiddleLeft, false, 0f);
            action = HlUi.Button(root, "BUY", new Vector2(PX - 250, -130), new Vector2(230, 70), PInk.Pink, Act, 32);
            upgrade = HlUi.Button(root, "UPGRADE", new Vector2(PX, -130), new Vector2(230, 70), HlUi.Dark, Upgrade, 28);
            repair = HlUi.Button(root, "REPAIR ALL", new Vector2(PX + 250, -130), new Vector2(230, 70), HlUi.Dark, Repair, 26);
            msg = HlUi.Label(root, "", 26, PInk.Pink, new Vector2(PX, -180), new Vector2(720, 28), TextAnchor.MiddleCenter, false, 0f);

            // stats: five bars, as the board's POWER ARMOR SPEED WEIGHT HEAT
            string[] names = { "POWER", "ARMOUR", "SPEED", "WEIGHT", "HEAT" };
            bars = new HlUi.Bar[5];
            for (int i = 0; i < 5; i++)
            {
                bars[i] = HlUi.MakeBar(root, names[i], new Vector2(PX, -222 - i * 40), 720);
                ((RectTransform)bars[i].Now.transform.parent).sizeDelta = new Vector2(720, 36);
            }
            derived = HlUi.Label(root, "", 22, HlUi.Ink0, new Vector2(PX, -424), new Vector2(740, 50), TextAnchor.MiddleCenter);

            // seed and drop in
            seedLabel = HlUi.Label(root, "", 24, HlUi.Ink0, new Vector2(PX - 190, -464), new Vector2(330, 30), TextAnchor.MiddleCenter, false, 0f);
            var sbg = HlUi.Img(root, "SeedField", HlUi.Panel, HlUi.Paper, new Vector2(PX - 190, -498), new Vector2(330, 44), new Vector2(0.5f, 0.5f));
            sbg.raycastTarget = true;
            var stext = HlUi.Label(sbg.rectTransform, "", 30, HlUi.Ink0, Vector2.zero, new Vector2(310, 48), TextAnchor.MiddleCenter);
            var sph = HlUi.Label(sbg.rectTransform, "blank = random", 26, new Color(0.35f, 0.33f, 0.45f), Vector2.zero, new Vector2(310, 48), TextAnchor.MiddleCenter);
            stext.horizontalOverflow = sph.horizontalOverflow = HorizontalWrapMode.Overflow;
            seedField = sbg.gameObject.AddComponent<InputField>();
            seedField.textComponent = stext; seedField.placeholder = sph; seedField.characterLimit = 24; seedField.lineType = InputField.LineType.SingleLine;
            seedField.onValueChanged.AddListener(t => game.SetSeedText(t));
            drop = HlUi.Button(root, "DROP IN", new Vector2(PX + 180, -486), new Vector2(380, 74), PInk.Pink, () => { if (game.InCoop) game.ReturnToLobby(); else game.ShowBriefing(); }, 50);   // co-op: the garage returns to the lobby, where Ready sends the loadout

            // bottom left: the next level's card and the bank, over the workshop floor
            var pc = HlUi.Img(root, "Plan", HlUi.Panel, HlUi.Paper, new Vector2(-520, -452), new Vector2(880, 150), new Vector2(0.5f, 0.5f)).rectTransform;
            plan = HlUi.Label(pc, "", 22, HlUi.Ink0, new Vector2(0, 0), new Vector2(850, 140), TextAnchor.MiddleLeft);
            // the Netsight hand picker, above the plan card: three hand slots (the third locked), then the four abilities
            var hc = HlUi.Img(root, "Hand", HlUi.Panel, HlUi.Paper, new Vector2(-520, -300), new Vector2(880, 150), new Vector2(0.5f, 0.5f)).rectTransform;
            handHint = HlUi.Label(hc, "", 18, HlUi.Ink0, new Vector2(0, 58), new Vector2(850, 26), TextAnchor.MiddleLeft, false, 0f);
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                int sl = i;
                slotButtons[i] = HlUi.Button(hc, "", new Vector2(-330 + i * 185, 36), new Vector2(175, 34), HlUi.Paper, () => { handSlot = sl; ShowHand(); }, 17, false);
            }
            netUpgrade = HlUi.Button(hc, "", new Vector2(330, 36), new Vector2(190, 34), HlUi.Dark, UpgradeNet, 17, false);
            for (int i = 0; i < NetCards.Length; i++)
            {
                int pw = NetCards[i];
                powerCards[i] = HlUi.Button(hc, "", new Vector2(-322 + i * 215, -26), new Vector2(205, 82), HlUi.Paper, () => PickPower(pw), 17, false);
            }
            var bk = HlUi.Img(root, "Bank", HlUi.Panel, HlUi.Paper, new Vector2(-770, 478 - 100), new Vector2(300, 74), new Vector2(0.5f, 0.5f));
            bank = HlUi.Label(bk.rectTransform, "", 44, HlUi.Ink0, Vector2.zero, new Vector2(280, 66), TextAnchor.MiddleCenter, true);
            HlUi.Button(root, "COPY RESUME CODE", new Vector2(-770, 300), new Vector2(300, 56), HlUi.Dark, () => { game.CopyResumeCode(); codeText.text = "copied " + HlGame.ShortCode(game.ResumeCode()); }, 22, false);
            codeText = HlUi.Label(root, "", 20, HlUi.Ink0, new Vector2(-770, 252), new Vector2(300, 36));
            hintBack = HlUi.Img(root, "HintBack", HlUi.Panel, HlUi.Paper, new Vector2(-520, -190), new Vector2(880, 52), new Vector2(0.5f, 0.5f));
            hint = HlUi.Label(hintBack.rectTransform, "", 28, HlUi.Ink0, Vector2.zero, new Vector2(850, 46), TextAnchor.MiddleCenter, false, 0f);
        }

        public void Show(bool on) { gameObject.SetActive(on); }

        public void Refresh()
        {
            HlUi.SetText(drop, game.InCoop ? "BACK TO LOBBY" : "DROP IN");
            var c = game.Campaign; var s = c.Save;
            if (selected == null && Parts.Starter[(int)slot] != null) selected = c.FittedIn(slot);
            for (int i = 0; i < tabs.Count; i++) tabs[i].GetComponent<Image>().color = i == (int)slot ? PInk.Pink : HlUi.Dark;
            // tiles: the slot's parts (and Empty for a slot with no starter part)
            foreach (var t in tiles) Destroy(t.gameObject);
            tiles.Clear();
            var list = new List<PartDef>();
            foreach (var p in Parts.All) if (p.Slot == slot) list.Add(p);
            int row = 0;
            if (Parts.Starter[(int)slot] == null) tiles.Add(Tile(null, row++));
            foreach (var p in list) tiles.Add(Tile(p, row++));

            // stat preview: the loadout as it is against the loadout with the selected part fitted
            var now = c.ToLoadout(); var after = c.ToLoadout();
            after.Fitted[(int)slot] = selected;
            if (selected != null && !c.Owns(selected)) after.Wear[selected] = 0;
            var a = now.Derive(c.Rules); var b = after.Derive(c.Rules);
            // the mech on the gantry wears the selected part before it is bought (kr0 2026-11-07)
            if (game.GarageMech != null) game.GarageMech.Show(after, slot, c.FittedIn(slot) != selected);
            bars[0].Set(a.Power, b.Power, MechStats.StatMax, true, $"{a.Power:0} > {b.Power:0}");
            bars[1].Set(a.Armor, b.Armor, MechStats.StatMax, true, $"{a.Armor:0} > {b.Armor:0}");
            bars[2].Set(a.Speed, b.Speed, MechStats.StatMax, true, $"{a.Speed:0} > {b.Speed:0}");
            bars[3].Set(a.Weight, b.Weight, MechStats.StatMax, false, $"{a.Weight:0} > {b.Weight:0}");
            bars[4].Set(a.Heat, b.Heat, MechStats.StatMax, false, $"{a.Heat:0} > {b.Heat:0}");
            derived.text = $"Max armour {b.MaxArmor:0} · top speed {HlTune.MechSpeed * b.TopSpeedMul:0.0} m/s · damage x{b.DmgMul:0.00}\n" +
                           $"ATB {RulesProfile.Default.AtbFill / b.AtbRate:0.0} s · cooling {b.Drain:0}/s · pull {b.Magnet:0} m";

            // the selected part
            var sel = Parts.Get(selected);
            desc.text = sel != null ? ItemInfo.Describe(sel, c) : "<b>Empty</b>: nothing fitted, nothing carried.";
            bool owned = selected == null || c.Owns(selected), fitted = c.FittedIn(slot) == selected;
            action.interactable = !fitted && (owned || c.CanBuy(selected));
            HlUi.SetText(action, fitted ? "FITTED" : owned ? "FIT" : !c.Unlocked(selected) ? "LOCKED" : c.CanBuy(selected) ? $"BUY · {Parts.Price(sel, c.Rules)}" : $"NEED {Parts.Price(sel, c.Rules)}");
            int up = selected != null ? c.UpgradePrice(selected) : 0; var o = c.Owned(selected ?? "");
            upgrade.gameObject.SetActive(sel != null && sel.IsWeapon && owned);
            if (sel != null && sel.IsWeapon && owned)
            {
                upgrade.interactable = o != null && o.Mk < 3 && s.Bank >= up;
                HlUi.SetText(upgrade, o != null && o.Mk >= 3 ? "MK III (MAX)" : $"MK {Roman(o.Mk + 1)} · {up}");
            }
            int rep = c.RepairAllPrice();
            repair.interactable = rep > 0 && s.Bank > 0;
            HlUi.SetText(repair, rep > 0 ? $"REPAIR ALL · {rep}" : "NO WEAR");
            ShowPlan(); ShowHand();
            bank.text = $"SCRAP {s.Bank}";
            codeText.text = HlGame.ShortCode(game.ResumeCode());
            if (seedField.text != game.SeedText) seedField.SetTextWithoutNotify(game.SeedText);
            bool first = s.Bank == 0 && s.Records.Extracts == 0;
            hint.text = first ? "Nothing to buy yet: drop in, extract, and spend the scrap here." : "";
            hintBack.gameObject.SetActive(hint.text.Length > 0);
            if (first && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(drop.gameObject);
        }

        // The plan card and the seed label for the seed the next drop-in will use (the field calls this on every keystroke, so it never steals focus).
        public void RefreshSeed() { ShowPlan(); }

        // Click an ability: it becomes the one the upgrade button works on, and goes into the picked slot (an ability already in hand swaps places).
        // Supply and a locked slot answer "locked"; Ping is always on R, so it is only selected.
        void PickPower(int power)
        {
            var c = game.Campaign; netSel = power; msg.text = "";
            if (power != NetsightRules.Ping)
            {
                string err = c.SetHand(handSlot, power);
                if (err == null) game.Save(c.Save); else msg.text = err;
            }
            ShowHand();
        }

        void UpgradeNet() { Done(game.Campaign.UpgradeNet(netSel)); }

        // "40 > 34": the cost now, then the cost one level up (the saving shown before the buy); the plain cost at Mk III.
        static string CostText(Power p, int mk) => mk >= 3 ? $"{Bandwidth.Cost(p, mk):0} Bandwidth" : $"{Bandwidth.Cost(p, mk):0} > {Bandwidth.Cost(p, mk + 1):0} Bandwidth";

        void ShowHand()
        {
            var c = game.Campaign; var save = c.Save;
            var hand = save.Hand; if (!Loadout.HandValid(hand)) { save.Hand = Loadout.MigrateHand(hand); hand = save.Hand; }
            handHint.text = "<b>NETSIGHT HAND</b>: click a slot, then an ability. Tab opens the map; keys 1 and 2 cast. Ping is always on R.";
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                bool open = i < save.HandOpen;
                var st = slotButtons[i].GetComponentInChildren<Text>();
                st.text = open ? $"<b>[{i + 1}]</b> {NetsightView.Name((Power)hand[i])}" : $"[{i + 1}] LOCKED";
                slotButtons[i].interactable = open;
                slotButtons[i].GetComponent<Image>().color = open && i == handSlot ? PInk.Hex("ffd6e6") : open ? PInk.Hex("fff3d6") : PInk.Hex("cfc9bb");
            }
            for (int i = 0; i < powerCards.Length; i++)
            {
                int id = NetCards[i]; var p = (Power)id; int mk = c.NetMkOf(id); bool unlocked = c.NetUnlocked(id);
                int at = System.Array.IndexOf(hand, (byte)id);
                var t = powerCards[i].GetComponentInChildren<Text>();
                string head = (at >= 0 ? $"<color=#ff4f9a><b>[{at + 1}]</b></color> " : "") + $"<b>{NetsightView.Name(p)}</b>" + (unlocked ? $"  Mk {Roman(mk)}" : "");
                string cost = unlocked ? CostText(p, mk) : "LOCKED";
                string verb = id == NetsightRules.Ping ? "always on R" : unlocked ? NetsightView.Verb(p) : "later";
                t.text = $"{head}\n{cost}\n{verb}";
                powerCards[i].GetComponent<Image>().color = id == netSel ? PInk.Hex("ffd6e6") : at >= 0 ? PInk.Hex("fff3d6") : unlocked ? PInk.Hex("cfc9bb") : PInk.Hex("b7b1a3");
            }
            int price = c.NetUpgradePrice(netSel); int nmk = c.NetMkOf(netSel);
            netUpgrade.interactable = c.NetUnlocked(netSel) && nmk < 3 && save.Bank >= price;
            HlUi.SetText(netUpgrade, !c.NetUnlocked(netSel) ? "LOCKED" : nmk >= 3 ? "MK III (MAX)" : $"{NetsightView.Name((Power)netSel)} MK {Roman(nmk + 1)} · {price}");
        }

        void ShowPlan()
        {
            var c = game.Campaign; var s = c.Save;
            var pl = c.Plan;
            plan.text = $"<b>NEXT: LEVEL {s.Level}</b>\nContract: <b>{LevelPlan.Name(pl.Contract)}</b>, {LevelPlan.Desc(RulesProfile.Default, pl.Contract)} (+{System.Math.Round(RulesProfile.Default.ContractPay * LevelScale.Scrap(RulesProfile.Default, s.Level))})\n" +
                        $"Condition: <b>{LevelPlan.Name(pl.Condition)}</b>, {LevelPlan.Desc(pl.Condition)}\nTwist: {LevelPlan.Desc(pl.Twist)}";
            seedLabel.text = game.SeedIsTyped ? $"SEED {game.ChosenSeed} (typed)" : $"SEED {game.ChosenSeed} (random)";
        }

        Button Tile(PartDef p, int row)
        {
            var c = game.Campaign; var s = c.Save;
            string id = p?.Id;
            bool owned = p == null || c.Owns(id), fitted = c.FittedIn(slot) == id, sel = selected == id;
            string text;
            if (p == null) text = "<b>EMPTY</b>\n" + (fitted ? "FITTED" : "");
            else
            {
                var o = c.Owned(id);
                string rarity = p.Rarity == Rarity.Common ? "COMMON" : p.Rarity == Rarity.Rare ? "<color=#5fb7ff>RARE</color>" : "<color=#c58bff>EPIC</color>";
                string state = fitted ? "FITTED" : owned ? "OWNED" : !c.Unlocked(id) ? "<color=#ffb347>LOCKED</color> · " + ItemInfo.SourceText(p, c.Rules) : $"{Parts.Price(p, c.Rules)} scrap";
                string extra = owned && o != null ? $"{(o.Wear > 0 ? $" · wear {o.Wear * 100:0}%" : "")}{(p.IsWeapon ? $" · Mk {Roman(o.Mk)}" : "")}" : "";
                string afford = !owned && c.Unlocked(id) && s.Bank >= Parts.Price(p, c.Rules) ? "   <color=#ff4f9a>AFFORDABLE NOW</color>" : "";
                text = $"<b>{p.Name}</b>   {rarity}\n{state}{extra}{afford}";
            }
            var b = HlUi.Button(tileRoot, "", new Vector2(PX, 330 - row * 94), new Vector2(730, 86), sel ? PInk.Hex("fff3d6") : HlUi.Paper, () => { selected = id; Refresh(); }, 24, false);
            var t = b.GetComponentInChildren<Text>(); t.text = text; t.alignment = TextAnchor.MiddleLeft;
            if (fitted) b.GetComponent<Image>().color = sel ? PInk.Hex("ffd6e6") : PInk.Hex("f6dfe8");
            return b;
        }

        void Act()
        {
            var c = game.Campaign; string err;
            if (selected == null || c.Owns(selected)) err = c.Fit(slot, selected);
            else err = c.Buy(selected);
            Done(err);
        }

        void Upgrade() { Done(game.Campaign.Upgrade(selected)); }
        void Repair() { int spent = game.Campaign.RepairAll(); Done(spent > 0 ? null : "not enough scrap to repair"); }

        void Done(string err)
        {
            msg.text = err ?? "";
            if (err == null) game.Save(game.Campaign.Save);   // a purchase is written at once
            Refresh();
        }

        static string Roman(int n) => n == 1 ? "I" : n == 2 ? "II" : "III";
    }
}
