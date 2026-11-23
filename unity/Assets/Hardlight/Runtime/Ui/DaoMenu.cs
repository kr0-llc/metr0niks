using System;
using System.Collections.Generic;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // Dao's shop (GDD-D184, Proposed; plan design/plans/2026-11-23-dao-shop-mission-modifiers.md slice C): the garage's Dao tab. The pilot's
    // inventory on the left (the bank on top, every owned part in slot order, FITTED on the ones on the mech, SELL · n on the rest, a second
    // press to confirm) and Dao's store on the right (every part for sale today, by slot, at today's garage prices: OWNED, NEED n MORE or
    // BUY · n). A plain, readable view: the rules are Campaign.Buy and Campaign.Sell; this only shows them and calls them.
    public sealed class DaoMenu : MonoBehaviour
    {
        /// The inventory panel (left, where the slot rail stands on PARTS): centre, size. Clear of the scrap chip above and Dao's counter below.
        public const float InvX = -700f, InvY = 20f, InvW = 420f, InvH = 720f;   // y -340 to 380: under the first-visit tip's band, over Dao's counter
        /// A row in either list: its height and the step between rows.
        public const float RowH = 50f, RowStep = 56f, HeadH = 34f;
        public const float ListTop = 230f;   // the lists' top edge inside each panel (under the heads and the bank)

        Func<Campaign> source; Action changed;
        RectTransform invContent, storeContent;
        Text bankText, msg, emptyLine;
        readonly List<Row> invRows = new List<Row>();
        readonly List<Row> storeRows = new List<Row>();
        readonly List<string> invIds = new List<string>();
        string pending;   // the part whose SELL waits for its confirm press

        sealed class Row { public string Id; public Text Name; public Button Button; public Text State; }

        public RectTransform Inventory { get; private set; }
        public RectTransform Store { get; private set; }
        public string Message => msg.text;
        public string Bank => bankText.text;
        /// The part whose sale waits for the confirm press (null: none).
        public string PendingSell => pending;
        public IReadOnlyList<string> InventoryIds => invIds;
        public int StoreRowCount => storeRows.Count;
        public string StoreId(int i) => storeRows[i].Id;
        /// The words on a row's button (or its mark): FITTED, SELL · 17, CONFIRM · 17 on the left; OWNED, NEED n MORE, BUY · 44 on the right.
        public string InventoryState(string id) { var r = invRows.Find(x => x.Id == id); return r == null ? null : r.State.text; }
        public string StoreState(string id) { var r = storeRows.Find(x => x.Id == id); return r == null ? null : r.State.text; }
        public Button InventoryButton(string id) => invRows.Find(x => x.Id == id)?.Button;
        public Button StoreButton(string id) => storeRows.Find(x => x.Id == id)?.Button;

        public static DaoMenu Build(RectTransform root, Func<Campaign> source, Action changed)
        {
            var go = new GameObject("DaoMenu", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var m = go.AddComponent<DaoMenu>(); m.source = source; m.changed = changed; m.BuildPanels(rt);
            m.Show(false);
            return m;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        void BuildPanels(RectTransform root)
        {
            // left: the inventory, the bank on top
            Inventory = HlUi.Img(root, "Inventory", HlUi.Panel, GarageScreen.TermPanel, new Vector2(InvX, InvY), new Vector2(InvW, InvH), Mid).rectTransform;
            HlUi.Img(Inventory, "Rim", HlUi.Border, GarageScreen.TermCyan, Vector2.zero, new Vector2(InvW, InvH), Mid).raycastTarget = false;
            HlUi.Label(Inventory, PlayerWords.InventoryHead, 34, HlUi.Paper, new Vector2(0, InvH / 2 - 36), new Vector2(InvW - 40, 44), TextAnchor.MiddleLeft, true, 1.5f).name = "Head";
            bankText = HlUi.Label(Inventory, "", 30, GarageScreen.TermCyan, new Vector2(0, InvH / 2 - 80), new Vector2(InvW - 40, 36), TextAnchor.MiddleLeft, true);
            bankText.name = "Bank";
            emptyLine = HlUi.Label(Inventory, PlayerWords.NothingToSell, GarageScreen.MinText, GarageScreen.TermCyanSoft, new Vector2(0, -InvH / 2 + 40), new Vector2(InvW - 40, 56), TextAnchor.MiddleLeft);
            emptyLine.name = "Empty";
            invContent = List(Inventory, InvW, InvH - 130f - 80f, InvH / 2 - 110f);

            // right: Dao's store, in the data column
            float w = GarageScreen.ColW, h = GarageScreen.ColH;
            Store = HlUi.Img(root, "Store", HlUi.Panel, GarageScreen.TermPanel, new Vector2(GarageScreen.ColX, GarageScreen.ColY), new Vector2(w, h), Mid).rectTransform;
            HlUi.Img(Store, "Rim", HlUi.Border, GarageScreen.TermCyan, Vector2.zero, new Vector2(w, h), Mid).raycastTarget = false;
            HlUi.Label(Store, PlayerWords.StoreHead, 34, HlUi.Paper, new Vector2(0, h / 2 - 36), new Vector2(w - 40, 44), TextAnchor.MiddleLeft, true, 1.5f).name = "Head";
            msg = HlUi.Label(Store, "", GarageScreen.MinText, HlUi.Done, new Vector2(0, -h / 2 + 36), new Vector2(w - 40, 56), TextAnchor.MiddleLeft, false, 1f);
            msg.name = "Message"; msg.verticalOverflow = VerticalWrapMode.Overflow;   // the line under the list: a buy's answer, else the hovered or selected row's blurb
            storeContent = List(Store, w, h - 76f - 64f, h / 2 - 66f);
            BuildStore(w);
        }

        // A clipped, scrolling list under the head: its viewport's top edge at `top` (panel space), the rows' content returned.
        static RectTransform List(RectTransform panel, float w, float listH, float top)
        {
            var vp = HlUi.Img(panel, "List", null, new Color(1, 1, 1, 0), new Vector2(0, top - listH / 2), new Vector2(w - 24, listH), Mid).rectTransform;
            vp.gameObject.AddComponent<RectMask2D>(); vp.GetComponent<Image>().raycastTarget = true;
            var content = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(vp, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0, RowStep);
            var sr = vp.gameObject.AddComponent<ScrollRect>(); sr.content = content; sr.viewport = vp; sr.vertical = true; sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f;
            return content;
        }

        /// True while Dao trades (Campaign.CanRefit): mid-op the shop shows its stock and the inventory with BUY and SELL shut.
        public bool Open { get { var c = source != null ? source() : null; return c != null && c.CanRefit(); } }

        /// Every part Dao sells today, in slot order then table order: every part with a price (the starter parts are never for sale).
        public static List<PartDef> ForSale()
        {
            var l = new List<PartDef>();
            for (int s = 0; s < Parts.SlotCount; s++) foreach (var p in Parts.All) if ((int)p.Slot == s && p.Cost > 0) l.Add(p);
            return l;
        }

        void BuildStore(float w)
        {
            float y = 0f; int lastSlot = -1;
            foreach (var p in ForSale())
            {
                if ((int)p.Slot != lastSlot)
                {
                    lastSlot = (int)p.Slot;
                    var head = HlUi.Label(storeContent, GarageScreen.SlotNames[lastSlot], GarageScreen.MinText, GarageScreen.TermCyan, Vector2.zero, new Vector2(w - 60, HeadH), TextAnchor.MiddleLeft, true);
                    Place(head.rectTransform, y, HeadH); head.name = "Slot " + GarageScreen.SlotNames[lastSlot];
                    y += HeadH + 4f;
                }
                string id = p.Id;
                var sr = MakeRow(storeContent, id, p.Name, w - 60, 215f, y, () => PressBuy(id));
                var hv = sr.Button.transform.parent.gameObject.AddComponent<RowHover>(); hv.On = () => ShowBlurb(id);   // pointer over the row, or the keyboard on its button
                sr.Button.gameObject.AddComponent<RowHover>().On = hv.On;
                storeRows.Add(sr);
                y += RowStep;
            }
            storeContent.sizeDelta = new Vector2(0, y + 4f);
        }

        static void Place(RectTransform r, float y, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f); r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0, -y); r.sizeDelta = new Vector2(r.sizeDelta.x, h);
        }

        Row MakeRow(RectTransform content, string id, string name, float w, float bw, float y, Action press)
        {
            var back = HlUi.Img(content, "Row " + id, HlUi.Panel, new Color(1f, 1f, 1f, 0.06f), Vector2.zero, new Vector2(w, RowH), Mid).rectTransform;
            Place(back, y, RowH);
            var row = new Row { Id = id };
            row.Name = HlUi.Label(back, name, 24, HlUi.Paper, new Vector2(-bw / 2 - 6, 0), new Vector2(w - bw - 24, RowH - 6), TextAnchor.MiddleLeft);
            row.Name.name = "Name";
            row.Button = HlUi.Button(back, "", new Vector2(w / 2 - bw / 2 - 4, 0), new Vector2(bw, RowH - 8), PInk.Pink, press, GarageScreen.MinText);
            row.State = row.Button.GetComponentInChildren<Text>(); row.State.name = "State"; row.State.horizontalOverflow = HorizontalWrapMode.Overflow;
            return row;
        }

        /// Pointer or keyboard focus on a store row.
        sealed class RowHover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.ISelectHandler
        {
            public Action On;
            public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { On?.Invoke(); }
            public void OnSelect(UnityEngine.EventSystems.BaseEventData e) { On?.Invoke(); }
        }

        string blurbId; bool blurbOn;
        /// The words for a store row's blurb: the part's name, then its one line (its verb, or its description).
        public static string BlurbFor(PartDef p) => p == null ? "" : p.Name + ": " + GarageScreen.PartLine(p, p.Slot);
        /// Shows the row's blurb on the line under the list, unless a buy's answer or the between-ops note is on it.
        public void ShowBlurb(string id)
        {
            blurbId = id;
            if (msg.text.Length > 0 && !blurbOn) return;
            msg.text = BlurbFor(Parts.Get(id)); msg.color = GarageScreen.TermCyanSoft; blurbOn = true;
        }

        public void Show(bool on)
        {
            if (Inventory == null) return;
            Inventory.gameObject.SetActive(on); Store.gameObject.SetActive(on);
            if (!on) { ResetConfirm(); msg.text = ""; blurbOn = false; }
        }

        /// Any press but the confirm takes a waiting sale back to SELL · n.
        public void ResetConfirm() { pending = null; }

        // ---- the words (static, so tests read them without a screen)

        /// The store's button: OWNED, NEED n MORE · price, or BUY · price.
        public static string StoreLabel(Campaign c, PartDef p)
        {
            if (c.Owns(p.Id)) return PlayerWords.Owned;
            int price = Parts.Price(p, c.Rules);
            return c.Save.Bank >= price ? PlayerWords.BuyFor(price) : PlayerWords.NeedMoreFor(price - c.Save.Bank, price);
        }

        /// The inventory's button: FITTED on the mech, STARTER for a starter part off it (never sold), else SELL · n, or CONFIRM · n once pressed.
        public static string InventoryLabel(Campaign c, string id, string pendingId)
        {
            if (c.IsFitted(id)) return PlayerWords.Fitted;
            if (Parts.IsStarter(id)) return StarterWord;
            int price = c.SellPrice(id);
            return id == pendingId ? PlayerWords.ConfirmSell(price) : PlayerWords.SellFor(price);
        }
        public static string StarterWord => PlayerWords.StarterWord;

        // ---- the presses

        /// Buys the part (Campaign.Buy): it goes to the inventory, marked New. Then the garage writes the save and refreshes.
        public void PressBuy(string id)
        {
            var c = source(); if (c == null) return;
            pending = null;
            var p = Parts.Get(id);
            string err = c.Buy(id);
            Said(err, err == null ? PlayerWords.Bought(p != null ? p.Name : id) : null);
            if (err == null) changed?.Invoke(); else Refresh();
        }

        /// The first press asks (CONFIRM · n), the second sells (Campaign.Sell). A starter or fitted part never sells: its row says so.
        public void PressSell(string id)
        {
            var c = source(); if (c == null) return;
            string why = c.CanRefit() ? c.SellRefusal(id) : Campaign.DaoClosed;
            if (why != null) { pending = null; Said(why, null); Refresh(); return; }
            if (pending != id) { pending = id; msg.text = ""; Refresh(); return; }
            pending = null;
            int price = c.SellPrice(id); var p = Parts.Get(id);
            string err = c.Sell(id);
            Said(err, err == null ? PlayerWords.Sold(p != null ? p.Name : id, price) : null);
            if (err == null) changed?.Invoke(); else Refresh();
        }

        void Said(string err, string ok)
        {
            msg.text = err ?? ok ?? ""; blurbOn = false;
            msg.color = err == null ? HlUi.Done : PInk.Pink;
        }

        // ---- refresh

        /// Owned parts in slot order, then table order.
        public static List<string> OwnedInOrder(Campaign c)
        {
            var l = new List<string>();
            for (int s = 0; s < Parts.SlotCount; s++) foreach (var p in Parts.All) if ((int)p.Slot == s && c.Owns(p.Id)) l.Add(p.Id);
            return l;
        }

        public void Refresh()
        {
            var c = source != null ? source() : null; if (c == null || Inventory == null) return;
            bankText.text = PlayerWords.ScrapChip(c.Save.Bank);
            bool open = c.CanRefit();   // GDD-D184 (2): Dao trades between ops (and before an op's first mission)
            if (pending != null && (!open || !c.CanSell(pending))) pending = null;
            if (!open) { msg.text = PlayerWords.DaoBetweenOps; msg.color = PInk.Pink; blurbOn = false; }
            else if (msg.text == PlayerWords.DaoBetweenOps) msg.text = "";
            if (open && blurbOn && blurbId != null) msg.text = BlurbFor(Parts.Get(blurbId));   // the blurb follows its row

            // the inventory: rebuilt when the owned set changes, updated in place otherwise
            var ids = OwnedInOrder(c);
            bool same = ids.Count == invIds.Count; for (int i = 0; same && i < ids.Count; i++) same = ids[i] == invIds[i];
            if (!same)
            {
                foreach (var r in invRows) { if (Application.isPlaying) Destroy(r.Button.transform.parent.gameObject); else DestroyImmediate(r.Button.transform.parent.gameObject); }
                invRows.Clear(); invIds.Clear(); invIds.AddRange(ids);
                for (int i = 0; i < ids.Count; i++) { string id = ids[i]; invRows.Add(MakeRow(invContent, id, "", InvW - 60, 170f, i * RowStep, () => PressSell(id))); }
                invContent.sizeDelta = new Vector2(0, ids.Count * RowStep + 4f);
            }
            bool anySellable = false;
            foreach (var r in invRows)
            {
                var p = Parts.Get(r.Id); var o = c.Owned(r.Id);
                int worn = o != null ? Mathf.RoundToInt(o.Wear * 100f) : 0;
                r.Name.text = (SalvageRules.IsNew(c.Save, r.Id) ? "<color=#ff4f9a>NEW</color> " : "") + PlayerWords.InventoryName(p.Name, o != null ? o.Mk : 1, worn);
                r.State.text = InventoryLabel(c, r.Id, pending);
                bool sellable = open && c.CanSell(r.Id); anySellable |= c.CanSell(r.Id);
                r.Button.interactable = sellable;
                r.Button.image.color = !sellable ? (c.IsFitted(r.Id) ? HlUi.Done : GarageScreen.ActionGrey) : r.Id == pending ? PInk.Pink : GarageScreen.TermMetal;
            }
            emptyLine.gameObject.SetActive(!anySellable);

            // the store
            foreach (var r in storeRows)
            {
                var p = Parts.Get(r.Id);
                r.Name.text = p.Name;
                r.State.text = StoreLabel(c, p);
                bool can = open && c.CanBuy(r.Id);
                r.Button.interactable = can;
                r.Button.image.color = can ? PInk.Pink : c.Owns(r.Id) ? HlUi.Done : GarageScreen.ActionGrey;
            }
        }
    }
}
