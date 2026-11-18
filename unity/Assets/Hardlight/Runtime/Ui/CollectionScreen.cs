using System;
using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The collection (GDD-D139 posters, GDD-D140 monsters, TDD-D45; all Proposed. BOARD.md "Collection: poster art and monster discovery",
    // plan item 4). One uGUI screen built with HlUi, as the garage and the city map are: a paper wall over the dark garage with two tabs.
    //   POSTERS   the 8 State cuts, pinned up: a collected cut shows its picture from the boards atlas (BoardRefs.TryUv and the cut's
    //             Pic rect, the drawn lettering cropped off: never image-model words); one not yet torn is its own dark shadow with a "?"
    //   MONSTERS  the 7 bestiary cards: a discovered monster shows its canon portrait (Resources/Ui/Portraits/enemies), its name and one
    //             line from its lore entry (Resources/Text/bestiary.json); one not yet seen is a dark silhouette with "?"
    // Cuts and monsters banked in the last raid wear a pink NEW sticker until the screen has been seen once (HlGame.AckCollection).
    // Views only (TDD-D16): reads Campaign.Save.Records.Posters and .Bestiary, never writes a rule. Esc and BACK return to where it was opened.
    // Feel: the tiles deal in one after another (a short scale and fade, staggered), a NEW sticker lands with one pulse; reduced effects:
    // everything at rest at once. No flash, no strobe. Keys: Q and E (or 1 and 2) switch tabs.
    public sealed class CollectionScreen : MonoBehaviour
    {
        public enum Tab { Posters, Monsters }

        // ---- text the lore-writer owns (BOARD.md plan: "Lore-writer lines wanted"). Blank until written: nothing on screen is invented here.
        /// LORE-WRITER: Dao's one line on the collection screen (grounded in char.dao-mandela). Blank: the line is hidden.
        public const string DaoLine = "";

        // ---- layout, in the 1920 x 1080 reference (canvas centre 0, 0); the test holds every tile and card inside it
        public const float TileW = 330f, TileH = 400f, TileGap = 30f, CardW = 360f, CardH = 400f;
        public static readonly Vector2 WallCentre = new Vector2(0, -40), WallSize = new Vector2(1720, 880);
        const float PicW = 290f, PicH = 320f, Portrait = 220f;

        /// Where poster tile i (0..7) sits: four across, two down.
        public static Vector2 TilePos(int i) => new Vector2((i % 4 - 1.5f) * (TileW + TileGap), WallCentre.y + (i < 4 ? 1 : -1) * (TileH + TileGap) * 0.5f);
        /// Where monster card i (0..6) sits: four on top, three under.
        public static Vector2 CardPos(int i) => i < 4
            ? new Vector2((i - 1.5f) * (CardW + TileGap), WallCentre.y + (CardH + TileGap) * 0.5f)
            : new Vector2((i - 5f) * (CardW + TileGap), WallCentre.y - (CardH + TileGap) * 0.5f);

        /// A slight hand-pinned tilt per tile (never the same twice in a row), in degrees.
        public static float Tilt(int i) => ((i * 7 + 3) % 5 - 2) * 0.8f;

        // ---- the feel numbers (pure; the tests and the Feedback map read them)
        public const float DealTime = 0.18f, DealStagger = 0.035f, DealFrom = 0.9f, StickerPulse = 0.25f, StickerFrom = 1.3f;

        /// A dealt tile's progress (0 before its turn, 1 at rest) at time t since the tab opened; reduced effects: always 1.
        public static float Deal(float t, int index, bool reduced) => reduced ? 1f : Mathf.Clamp01((t - index * DealStagger) / DealTime);
        /// The scale of a tile at deal progress p (ease out from DealFrom).
        public static float DealScale(float p) => Mathf.Lerp(DealFrom, 1f, 1f - (1f - p) * (1f - p));
        /// The NEW sticker's scale at age (one pulse from StickerFrom down to 1 after the tile lands; reduced: 1).
        public static float StickerScale(float age, bool reduced) => reduced ? 1f : Mathf.Lerp(StickerFrom, 1f, Mathf.Clamp01(age / StickerPulse));

        public static readonly Color Wall = PInk.Hex("efe6d2"), Shadow = PInk.Hex("2a2838"), ShadowTint = new Color(0.13f, 0.12f, 0.19f, 1f), Caption = PInk.Hex("6a6488");

        // ---- the bestiary text (Resources/Text/bestiary.json)
        [Serializable] public class Entry { public string id, lore, name, status, line; public bool byPlay = true; }
        [Serializable] class EntryFile { public Entry[] entries; }
        public const string BestiaryResource = "Text/bestiary", PortraitFolder = "Ui/Portraits/enemies/";
        static Entry[] bestiary;
        /// The bestiary entries in Collection.MonsterIds order (a missing entry is a blank card with the id as its name).
        public static Entry[] Bestiary
        {
            get
            {
                if (bestiary != null) return bestiary;
                var parsed = new Dictionary<string, Entry>();
                var ta = Resources.Load<TextAsset>(BestiaryResource);
                if (ta != null) { var f = JsonUtility.FromJson<EntryFile>(ta.text); if (f != null && f.entries != null) foreach (var e in f.entries) if (e != null && e.id != null) parsed[e.id] = e; }
                bestiary = new Entry[Collection.Monsters];
                for (int i = 0; i < Collection.Monsters; i++)
                {
                    string id = Collection.MonsterIds[i];
                    bestiary[i] = parsed.TryGetValue(id, out var e) ? e : new Entry { id = id, name = id, line = "" };
                }
                return bestiary;
            }
        }
        /// The monster's name as its card prints it (the lore entry's name).
        public static string MonsterName(int bit) => bit >= 0 && bit < Collection.Monsters ? Bestiary[bit].name : "";

        static readonly Texture2D[] portraits = new Texture2D[Collection.Monsters];
        /// The canon portrait crop (256 px, from the monster's canon turnaround); null when missing (the card draws its shadow only).
        public static Texture2D PortraitOf(int bit)
        {
            if (bit < 0 || bit >= Collection.Monsters) return null;
            return portraits[bit] != null ? portraits[bit] : (portraits[bit] = Resources.Load<Texture2D>(PortraitFolder + Collection.MonsterIds[bit]));
        }

        // ---- the state shown (pure)
        public static bool Collected(int mask, int bit) => Collection.Has(mask, bit);
        /// The tab's count line: "POSTERS 3 OF 8".
        public static string TabLabel(Tab t, int mask) => t == Tab.Posters
            ? $"POSTERS {Collection.Count(mask & Collection.PosterMaskAll)} OF {Collection.PosterCuts}"
            : $"MONSTERS {Collection.Count(mask & Collection.MonsterMaskAll)} OF {Collection.Monsters}";

        HlGame game;
        public Tab Current { get; private set; }
        public Button PostersTab { get; private set; }
        public Button MonstersTab { get; private set; }
        public Button BackButton { get; private set; }
        public Text DaoText { get; private set; }
        public GameObject Default => BackButton.gameObject;
        RectTransform postersRoot, monstersRoot;
        float openT;

        sealed class Tile
        {
            public RectTransform Rt; public CanvasGroup Group; public RawImage Pic; public Text Mark, Name, Line; public Image Card, Sticker; public float Rot;
        }
        readonly Tile[] tiles = new Tile[Collection.PosterCuts];
        readonly Tile[] cards = new Tile[Collection.Monsters];

        /// Tests: whether poster tile i shows its picture (collected) or its shadow, and whether it wears NEW.
        public bool TileShowsPicture(int i) => tiles[i].Mark.text.Length == 0;
        public bool TileIsNew(int i) => tiles[i].Sticker.gameObject.activeSelf;
        public bool CardShowsPortrait(int i) => cards[i].Mark.text.Length == 0;
        public string CardName(int i) => cards[i].Name.text;
        public string CardLine(int i) => cards[i].Line.text;
        public bool CardIsNew(int i) => cards[i].Sticker.gameObject.activeSelf;
        public RectTransform TileRect(int i) => tiles[i].Rt;
        public RectTransform CardRect(int i) => cards[i].Rt;
        public int TileCount => tiles.Length;
        public int CardCount => cards.Length;

        public static CollectionScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlCollection", 31); if (g != null) c.transform.SetParent(g.transform, false);   // over the garage's 30
            var s = c.gameObject.AddComponent<CollectionScreen>(); s.game = g; s.Build();
            c.gameObject.SetActive(false);
            return s;
        }

        /// The garage's hook (GarageScreen belongs to the garage-hub thread): one button line calls this. Opens the collection from wherever the game is.
        public static void Open(HlGame g) { if (g != null) g.ShowCollection(); }

        void Build()
        {
            var root = HlUi.Node(transform, "Collection");
            var plate = HlUi.Img(root, "Plate", null, new Color(0.04f, 0.035f, 0.09f, 0.94f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            plate.raycastTarget = true;   // nothing behind it takes a click
            var wall = HlUi.Img(root, "Wall", HlUi.Panel, Wall, WallCentre, WallSize, new Vector2(0.5f, 0.5f));
            HlUi.Img(wall.rectTransform, "Hatch", HlUi.Hatch, new Color(1f, 1f, 1f, 0.35f), Vector2.zero, WallSize - new Vector2(40, 40), new Vector2(0.5f, 0.5f)).type = Image.Type.Tiled;

            HlUi.Label(root, "COLLECTION", 72, HlUi.Paper, new Vector2(-560, 470), new Vector2(760, 90), TextAnchor.MiddleLeft, true, 3f);
            PostersTab = HlUi.Button(root, TabLabel(Tab.Posters, 0), new Vector2(110, 470), new Vector2(360, 66), PInk.Pink, () => SetTab(Tab.Posters), 30);
            MonstersTab = HlUi.Button(root, TabLabel(Tab.Monsters, 0), new Vector2(490, 470), new Vector2(380, 66), HlUi.Dark, () => SetTab(Tab.Monsters), 30);
            BackButton = HlUi.Button(root, "BACK", new Vector2(810, 470), new Vector2(200, 66), HlUi.Dark, () => { if (game != null) game.CloseCollection(); }, 30);
            DaoText = HlUi.Label(root, DaoLine, 28, HlUi.Paper, new Vector2(0, -508), new Vector2(1600, 44), TextAnchor.MiddleCenter, false, 1.5f);

            postersRoot = HlUi.Node(root, "Posters");
            monstersRoot = HlUi.Node(root, "Monsters");
            for (int i = 0; i < tiles.Length; i++) tiles[i] = BuildTile(i);
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(i);
        }

        Tile BuildTile(int i)
        {
            var card = HlUi.Img(postersRoot, "Poster " + Collection.PosterIds[i], HlUi.Panel, HlUi.Paper, TilePos(i), new Vector2(TileW, TileH), new Vector2(0.5f, 0.5f));
            var t = new Tile { Rt = card.rectTransform, Card = card, Rot = Tilt(i) };
            t.Group = card.gameObject.AddComponent<CanvasGroup>();
            t.Pic = Raw(t.Rt, "Picture", new Vector2(0, 22), new Vector2(PicW, PicH));
            HlUi.Img(t.Rt, "Pin", HlUi.Ring, PInk.Pink, new Vector2(0, TileH / 2 - 14), new Vector2(22, 22), new Vector2(0.5f, 0.5f));
            t.Mark = HlUi.Label(t.Rt, "", 150, HlUi.Paper, new Vector2(0, 22), new Vector2(PicW, PicH), TextAnchor.MiddleCenter, true, 3f);
            t.Name = HlUi.Label(t.Rt, "", 24, Caption, new Vector2(0, -TileH / 2 + 26), new Vector2(TileW - 30, 34));
            t.Sticker = Sticker(t.Rt, new Vector2(TileW / 2 - 40, TileH / 2 - 30));
            return t;
        }

        Tile BuildCard(int i)
        {
            var card = HlUi.Img(monstersRoot, "Monster " + Collection.MonsterIds[i], HlUi.Panel, HlUi.Paper, CardPos(i), new Vector2(CardW, CardH), new Vector2(0.5f, 0.5f));
            var t = new Tile { Rt = card.rectTransform, Card = card, Rot = Tilt(i + 3) };
            t.Group = card.gameObject.AddComponent<CanvasGroup>();
            t.Pic = Raw(t.Rt, "Portrait", new Vector2(0, 72), new Vector2(Portrait, Portrait));
            t.Mark = HlUi.Label(t.Rt, "", 130, HlUi.Paper, new Vector2(0, 72), new Vector2(Portrait, Portrait), TextAnchor.MiddleCenter, true, 3f);
            t.Name = HlUi.Label(t.Rt, "", 34, HlUi.Ink0, new Vector2(0, -68), new Vector2(CardW - 30, 44), TextAnchor.MiddleCenter, true);
            t.Line = HlUi.Label(t.Rt, "", 22, HlUi.Ink0, new Vector2(0, -141), new Vector2(CardW - 36, 96), TextAnchor.UpperCenter);
            t.Line.verticalOverflow = VerticalWrapMode.Truncate;
            t.Sticker = Sticker(t.Rt, new Vector2(CardW / 2 - 40, CardH / 2 - 30));
            return t;
        }

        static RawImage Raw(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
            var r = go.GetComponent<RawImage>(); r.raycastTarget = false;
            return r;
        }

        static Image Sticker(RectTransform parent, Vector2 pos)
        {
            var s = HlUi.Img(parent, "New", HlUi.Panel, PInk.Pink, pos, new Vector2(96, 44), new Vector2(0.5f, 0.5f));
            s.rectTransform.localRotation = Quaternion.Euler(0, 0, -8f);
            HlUi.Label(s.rectTransform, "NEW", 28, Color.white, Vector2.zero, new Vector2(90, 40), TextAnchor.MiddleCenter, true, 2f);
            s.gameObject.SetActive(false);
            return s;
        }

        public void Show(bool on)
        {
            bool was = gameObject.activeSelf;
            gameObject.SetActive(on);
            if (on && !was) { Current = Tab.Posters; Refresh(); UiSfx.Play(Sfx.Whoosh, 0.25f, 1.5f); }   // a paper slide in, as the garage's tabs
        }

        public void SetTab(Tab t)
        {
            if (Current != t) UiSfx.Play(Sfx.Whoosh, 0.2f, t == Tab.Posters ? 1.6f : 1.8f);
            Current = t; Refresh();
        }

        /// Redraws from the campaign (the dev console's RefreshUi calls it too). Restarts the deal.
        public void Refresh()
        {
            var rec = game != null && game.Campaign != null ? game.Campaign.Save.Records : null;
            int posters = rec != null ? rec.Posters : 0, beasts = rec != null ? rec.Bestiary : 0;
            int newPosters = game != null ? game.UnseenPosters : 0, newBeasts = game != null ? game.UnseenMonsters : 0;
            HlUi.SetText(PostersTab, TabLabel(Tab.Posters, posters));
            HlUi.SetText(MonstersTab, TabLabel(Tab.Monsters, beasts));
            PostersTab.image.color = Current == Tab.Posters ? PInk.Pink : HlUi.Dark;
            MonstersTab.image.color = Current == Tab.Monsters ? PInk.Pink : HlUi.Dark;
            postersRoot.gameObject.SetActive(Current == Tab.Posters);
            monstersRoot.gameObject.SetActive(Current == Tab.Monsters);
            DaoText.text = DaoLine; DaoText.gameObject.SetActive(DaoLine.Length > 0);

            var refs = BoardRefs.Load();
            Texture atlas = refs != null ? refs.state : null;
            for (int i = 0; i < tiles.Length; i++)
            {
                var t = tiles[i]; bool have = Collected(posters, i);
                t.Pic.texture = atlas;
                t.Pic.uvRect = PictureUv(refs, i, PicW / PicH);
                t.Pic.color = atlas == null ? Shadow : have ? Color.white : ShadowTint;   // the cut's own shadow: a hint of the picture, never readable
                t.Card.color = have ? HlUi.Paper : PInk.Hex("d8d0be");
                t.Mark.text = have ? "" : "?";
                t.Name.text = have ? $"No. {i + 1}" : "";
                t.Sticker.gameObject.SetActive(have && Collection.Has(newPosters, i));
            }
            for (int i = 0; i < cards.Length; i++)
            {
                var t = cards[i]; bool seen = Collected(beasts, i); var e = Bestiary[i];
                var tex = PortraitOf(i);
                t.Pic.texture = tex; t.Pic.uvRect = new Rect(0, 0, 1, 1);
                t.Pic.color = tex == null ? Shadow : seen ? Color.white : ShadowTint;
                t.Card.color = seen ? HlUi.Paper : PInk.Hex("d8d0be");
                t.Mark.text = seen ? "" : "?";
                t.Name.text = seen ? (e.name ?? "").ToUpperInvariant() : "???";
                t.Line.text = seen ? e.line ?? "" : "";
                t.Sticker.gameObject.SetActive(seen && Collection.Has(newBeasts, i));
            }
            openT = 0f; Pose(0f);
        }

        /// The atlas UV of poster i inside a slot of the given aspect: the cut's picture rect (Pic, the lettering cropped off), centred to
        /// the slot, half a texel in. A zero rect with no atlas.
        public static Rect PictureUv(BoardRefs refs, int i, float aspect)
        {
            if (refs == null || i < 0 || i >= Collection.PosterCuts) return new Rect(0, 0, 0.001f, 0.001f);
            string id = Collection.PosterIds[i];
            int cut = Array.FindIndex(BoardRefs.Cuts, c => c.Id == id);
            if (cut < 0 || !refs.TryUv(id, out var uv)) return new Rect(0, 0, 0.001f, 0.001f);
            float texel = refs.state != null ? 0.5f / Mathf.Max(1, refs.state.width) : 0.5f / 2048f;
            return BoardRefs.Into(uv, BoardRefs.Fit(BoardRefs.Cuts[cut], aspect), texel);
        }

        void Pose(float t)
        {
            bool reduced = FeelSettings.Reduced;
            var set = Current == Tab.Posters ? tiles : cards;
            for (int i = 0; i < set.Length; i++)
            {
                var tl = set[i]; float p = Deal(t, i, reduced);
                tl.Group.alpha = p;
                tl.Rt.localScale = Vector3.one * DealScale(p);
                tl.Rt.localRotation = Quaternion.Euler(0, 0, tl.Rot);
                if (tl.Sticker.gameObject.activeSelf)
                {
                    float landed = t - (i * DealStagger + DealTime);   // the sticker pulses once its tile is at rest
                    tl.Sticker.rectTransform.localScale = Vector3.one * StickerScale(Mathf.Max(0f, landed), reduced);
                }
            }
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && game != null && !game.SettingsOpen)
            {
                if (k.qKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame) SetTab(Tab.Posters);
                else if (k.eKey.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame) SetTab(Tab.Monsters);
            }
            float end = (Mathf.Max(tiles.Length, cards.Length) - 1) * DealStagger + DealTime + StickerPulse;
            if (openT <= end) { openT += Time.unscaledDeltaTime; Pose(openT); }
        }
    }
}
