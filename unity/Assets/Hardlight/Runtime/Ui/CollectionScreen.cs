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
    // The collection (GDD-D140 posters, GDD-D141 monsters, TDD-D45; all Proposed. BOARD.md "Collection: poster art and monster discovery",
    // plan item 4). One uGUI screen built with HlUi, as the garage and the city map are: a paper wall over the dark garage with two tabs.
    //   POSTERS   the 14 cuts, pinned up in two captioned sections, STATE (8) on top and MEGACORP (6) under it (collection round 2, kr0
    //             2026-11-20: "Mega Corp ads are propaganda and show up in collection"): a collected cut shows its picture from its family's
    //             boards atlas (BoardRefs.TryUv by the cut's id and its Pic rect, the drawn lettering cropped off: never image-model words);
    //             one not yet torn is its own dark shadow with a "?"
    //   MONSTERS  the 7 bestiary cards: a discovered monster (one the pilot has killed) shows its canon portrait (Resources/Ui/Portraits/
    //             enemies), its name and one line from its lore entry (Resources/Text/bestiary.json); one not yet killed is a dark
    //             silhouette with "?", the name "???" and the line "Defeat one to file it."
    //   VOWS      GDD-D144 (kr0 2026-11-20): the Safehouse chapel arts seen on top (one today), then the 10 vow cards: a vow the pilot has
    //             been shown (taken or not) shows its name, its kind and its exact text; one never shown is a "?" card. Reads
    //             Records.VowsSeen and .Chapels (Campaign.SeeSafehouse sets them the moment a Safehouse is shown, never at a bank).
    // Cuts and monsters banked in the last raid wear a pink NEW sticker until the screen has been seen once (HlGame.AckCollection).
    // Views only (TDD-D16): reads Campaign.Save.Records.Posters and .Bestiary, never writes a rule. Esc and BACK return to where it was opened.
    // Feel: the tiles deal in one after another (a short scale and fade, staggered), a NEW sticker lands with one pulse; reduced effects:
    // everything at rest at once. No flash, no strobe. Keys: Q, E and R (or 1, 2 and 3) switch tabs.
    public sealed class CollectionScreen : MonoBehaviour
    {
        public enum Tab { Posters, Monsters, Vows }

        // ---- text the lore-writer owns (BOARD.md plan: "Lore-writer lines wanted"). Blank until written: nothing on screen is invented here.
        /// LORE-WRITER: Dao's one line on the collection screen (grounded in char.dao-mandela). Blank: the line is hidden.
        public const string DaoLine = "";

        // ---- layout, in the 1920 x 1080 reference (canvas centre 0, 0); the test holds every tile and card inside it
        public const float TileW = 190f, TileH = 270f, TileGap = 16f, CardW = 360f, CardH = 400f, CardGap = 30f;
        public static readonly Vector2 WallCentre = new Vector2(0, -40), WallSize = new Vector2(1720, 880);
        const float PicW = 166f, PicH = 200f, Portrait = 220f;

        /// Where poster tile i sits: the State cuts (0..7) in one row of eight on top, the megacorp ads (8..13) in a row of six under them.
        public static Vector2 TilePos(int i) => i < Collection.StateCuts
            ? new Vector2((i - (Collection.StateCuts - 1) * 0.5f) * (TileW + TileGap), WallCentre.y + 220f)
            : new Vector2((i - Collection.StateCuts - (Collection.AdCuts - 1) * 0.5f) * (TileW + TileGap), WallCentre.y - 140f);
        /// The section captions, STATE over the top row and MEGACORP over the bottom one.
        public const string StateCaption = "STATE", AdCaption = "MEGACORP";
        public static Vector2 SectionPos(bool ads) => new Vector2(0, (ads ? TilePos(Collection.StateCuts) : TilePos(0)).y + TileH * 0.5f + 24f);
        /// Where monster card i (0..6) sits: four on top, three under.
        public static Vector2 CardPos(int i) => i < 4
            ? new Vector2((i - 1.5f) * (CardW + CardGap), WallCentre.y + (CardH + CardGap) * 0.5f)
            : new Vector2((i - 5f) * (CardW + CardGap), WallCentre.y - (CardH + CardGap) * 0.5f);

        // the Vows tab: the chapel arts in a row on top, the vow cards five across, two down
        public const float VowW = 300f, VowH = 290f, ChapelW = 520f, ChapelH = 170f;
        const float ChapelPicW = 500f, ChapelPicH = 120f;
        /// Where chapel art i sits (centred in a row along the top of the wall).
        public static Vector2 ChapelPos(int i) => new Vector2((i - (Collection.ChapelArts - 1) * 0.5f) * (ChapelW + CardGap), WallCentre.y + 330f);
        /// Where vow card i (0..9) sits: five on top, five under, below the chapel row.
        public static Vector2 VowPos(int i) => new Vector2((i % 5 - 2f) * (VowW + CardGap), WallCentre.y + (i < 5 ? 80f : -240f));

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

        public static readonly Color Wall = PInk.Hex("efe6d2"), Shadow = PInk.Hex("2a2838"), ShadowTint = new Color(0.13f, 0.12f, 0.19f, 1f), Caption = PInk.Hex("6a6488"), ChapelWarm = PInk.Hex("e8b46a");

        // ---- the bestiary text (Resources/Text/bestiary.json)
        [Serializable] public class Entry { public string id, lore, name, status, line; public bool byPlay = true; }
        [Serializable] class EntryFile { public string hint; public Entry[] entries; }
        public const string BestiaryResource = "Text/bestiary", PortraitFolder = "Ui/Portraits/enemies/";
        static Entry[] bestiary; static string hint;
        /// The line an undiscovered card shows: bestiary.json's hint, else UndiscoveredLine.
        public static string Hint { get { var _ = Bestiary; return string.IsNullOrEmpty(hint) ? UndiscoveredLine : hint; } }
        /// The bestiary entries in Collection.MonsterIds order (a missing entry is a blank card with the id as its name).
        public static Entry[] Bestiary
        {
            get
            {
                if (bestiary != null) return bestiary;
                var parsed = new Dictionary<string, Entry>();
                var ta = Resources.Load<TextAsset>(BestiaryResource);
                if (ta != null) { var f = JsonUtility.FromJson<EntryFile>(ta.text); if (f != null) hint = f.hint; if (f != null && f.entries != null) foreach (var e in f.entries) if (e != null && e.id != null) parsed[e.id] = e; }
                bestiary = new Entry[Collection.Monsters];
                for (int i = 0; i < Collection.Monsters; i++)
                {
                    string id = Collection.MonsterIds[i];
                    bestiary[i] = parsed.TryGetValue(id, out var e) ? e : new Entry { id = id, name = id, line = "" };
                }
                return bestiary;
            }
        }
        // ---- the Stolen plans' weak-point lore (GDD-D158 (5), juicer 2026-11-21): once Records.PlansLore has a type, its monster card wears a
        // hazard-yellow STOLEN PLANS chip and its line becomes the plans' page (title, then the weak-point text). Keys lore.plans.<unit>
        // (Collection.PlansLoreKey). PLACEHOLDER until kr0 picks: each key shows the first kept candidate of
        // content/text/_proposed/2026-11-21-stolen-plans-lore.yaml (proposed, not canon; its ids in the comments). The Riot Captain has no
        // monster card yet, so its page waits for one.
        public static readonly Dictionary<string, (string title, string text)> PlansLorePlaceholder = new Dictionary<string, (string, string)>
        {
            ["lore.plans.police-walker"] = ("Walker Leg Reset, Service Bulletin (Restricted)", "The flaw sits where the back strip meets the hips. A fix meant a slower charge, and nobody signs for slower."),   // codex.stolen-plans-police-walker.1
            ["lore.plans.bulwark"] = ("Shield Arm Mount, Torque Table", "The shield hangs on one mount beside the spine. It turns slow because the mount was rated for the shield, not the turn."),   // codex.stolen-plans-bulwark.1
            ["lore.plans.rooftop-sniper"] = ("Sniper Perch Clamp, Field Manual", "The perch clamp bites the roof edge with one jaw. Hopping is fast because the jaw is thin. Thin breaks."),   // codex.stolen-plans-rooftop-sniper.1
            ["lore.plans.riot-captain"] = ("Riot Gun Forearm, Thermal Annex", "The heat vent on the gun arm opens after every burst. Officers asked for more bolts, not a cooler. The vent stayed."),   // codex.stolen-plans-riot-captain.1
            ["lore.plans.juggernaut"] = ("Juggernaut Chest Core, Factory Drawing", "The core has to breathe, so the chest opens after every block. The factory chose power over a lid. These plans show the seam."),   // codex.stolen-plans-juggernaut.1
            ["lore.plans.riot-drone"] = ("Riot Drone Rotor Duct, Bulk Order", "Four rotors, one shared power ring under the hull. Built to be replaced, so nobody shielded the ring."),   // codex.stolen-plans-riot-drone.1
            ["lore.plans.tick-drone"] = ("Crawler Latch Mechanism, Parts List", "Latch on the belly, charge on the back, nothing between. Nobody pays to protect a bomb."),   // codex.stolen-plans-tick-drone.2
            ["lore.plans.warden"] = ("Command Walker Platform Mounts, Restricted", "Each rider platform hangs on a mount bolted through the body. The riders were the armour. The mounts were not."),   // codex.stolen-plans-warden.1
        };
        /// <summary>The Stops.Unit whose plans belong on monster card i (Collection.MonsterIds order: drone, walker, sniper, tick, bulwark, juggernaut, warden).</summary>
        public static readonly int[] PlansUnitOfMonster = { (int)Stops.Unit.Drone, (int)Stops.Unit.Walker, (int)Stops.Unit.Sniper, (int)Stops.Unit.Tick, (int)Stops.Unit.Bulwark, (int)Stops.Unit.Juggernaut, (int)Stops.Unit.Warden };
        public const string PlansChip = "STOLEN PLANS";
        public const int LineSize = 22, PlansLineSize = 15;
        public const float LineY = -141f, LineH = 96f, PlansLineY = -145f, PlansLineH = 110f;   // the plans page takes the card's foot down to its edge
        public static readonly Color PlansChipColour = HlHud.Hazard;   // weak-point yellow, as the weak-point diamond in a fight
        /// <summary>A unit's plans page (title, text) by its lore key; null when the key has no text yet.</summary>
        public static (string title, string text)? PlansLore(int unit)
        {
            var key = Collection.PlansLoreKey(unit);
            return key != null && PlansLorePlaceholder.TryGetValue(key, out var v) ? v : ((string, string)?)null;
        }
        /// <summary>The card's plans section: the document's title in bold, then the weak-point text; "" when there is none.</summary>
        public static string PlansSection(int unit) { var l = PlansLore(unit); return l.HasValue ? $"<b>{l.Value.title}</b>\n{l.Value.text}" : ""; }

        /// The monster's name as its card prints it (the lore entry's name).
        public static string MonsterName(int bit) => bit >= 0 && bit < Collection.Monsters ? Bestiary[bit].name : "";

        static readonly Texture2D[] portraits = new Texture2D[Collection.Monsters];
        /// The canon portrait crop (256 px, from the monster's canon turnaround); null when missing (the card draws its shadow only).
        public static Texture2D PortraitOf(int bit)
        {
            if (bit < 0 || bit >= Collection.Monsters) return null;
            return portraits[bit] != null ? portraits[bit] : (portraits[bit] = Resources.Load<Texture2D>(PortraitFolder + Collection.MonsterIds[bit]));
        }

        // ---- the blur of undiscovered art (kr0 report 82cb9409: "blur undiscovered art more"): the picture is shrunk on the GPU to a few
        // pixels and stretched back with smooth filtering, so only a soft shape and its colours are left, never the drawing. The dark tint stays.
        /// The blurred picture's long side in pixels: small enough that nothing is readable, big enough that the shape still is.
        public const int BlurSide = 12;
        static readonly Dictionary<string, RenderTexture> blurred = new Dictionary<string, RenderTexture>();
        /// A cached, blurred copy of the region uv of src (aspect w/h); null when src is missing or no GPU is up (the caller keeps its tint).
        public static Texture Blurred(string key, Texture src, Rect uv, float aspect)
        {
            if (src == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
            int w = aspect >= 1f ? BlurSide : Mathf.Max(2, Mathf.RoundToInt(BlurSide * aspect)), h = aspect >= 1f ? Mathf.Max(2, Mathf.RoundToInt(BlurSide / aspect)) : BlurSide;
            if (!blurred.TryGetValue(key, out var rt) || rt == null)
            {
                rt = new RenderTexture(w, h, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                blurred[key] = rt;
            }
            var mid = RenderTexture.GetTemporary(64, Mathf.Max(2, Mathf.RoundToInt(64f / Mathf.Max(0.1f, aspect))), 0); mid.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, mid, new Vector2(uv.width, uv.height), new Vector2(uv.x, uv.y));   // the picture's region down to 64 px
            Graphics.Blit(mid, rt);                                                                   // then to a handful of pixels
            RenderTexture.ReleaseTemporary(mid);
            return rt;
        }

        // ---- the state shown (pure)
        public static bool Collected(int mask, int bit) => Collection.Has(mask, bit);
        /// An undiscovered monster's card: "???" and this line (kr0 2026-11-20: a kill discovers it).
        public const string UnknownName = "???", UndiscoveredLine = "Defeat one to file it.";
        /// The tab's count line: "POSTERS 3 OF 14".
        public static string TabLabel(Tab t, int mask) => t == Tab.Posters
            ? $"POSTERS {Collection.Count(mask & Collection.PosterMaskAll)} OF {Collection.PosterCuts}"
            : t == Tab.Monsters ? $"MONSTERS {Collection.Count(mask & Collection.MonsterMaskAll)} OF {Collection.MonsterTotal(mask)}"
            : $"VOWS {Collection.Count(mask & Vows.AllMask)} OF {Vows.All.Length}";

        /// A vow's kind as its card prints it.
        public static string KindWord(VowKind k) => k == VowKind.Buff ? "BUFF" : k == VowKind.Price ? "PRICE" : "MIX";
        /// The chapel art's caption once seen.
        public const string ChapelCaption = "SAFEHOUSE CHAPEL";

        HlGame game;
        public Tab Current { get; private set; }
        public Button PostersTab { get; private set; }
        public Button MonstersTab { get; private set; }
        public Button VowsTab { get; private set; }
        public Button BackButton { get; private set; }
        public Text DaoText { get; private set; }
        public GameObject Default => BackButton.gameObject;
        RectTransform postersRoot, monstersRoot, vowsRoot;
        /// Tests: the Posters tab's two section captions.
        public Text StateSection { get; private set; }
        public Text AdSection { get; private set; }
        float openT;

        sealed class Tile
        {
            public RectTransform Rt; public CanvasGroup Group; public RawImage Pic; public Text Mark, Name, Line, Kind; public Image Card, Sticker, Plans; public float Rot; public VowCardFace Face;
        }
        readonly Tile[] tiles = new Tile[Collection.PosterCuts];
        readonly Tile[] cards = new Tile[Collection.Monsters];
        readonly Tile[] vowCards = new Tile[Vows.All.Length];
        readonly Tile[] chapels = new Tile[Collection.ChapelArts];

        /// Tests: whether poster tile i shows its picture (collected) or its shadow, and whether it wears NEW.
        public bool TileShowsPicture(int i) => tiles[i].Mark.text.Length == 0;
        public bool TileIsNew(int i) => tiles[i].Sticker.gameObject.activeSelf;
        public bool CardShowsPortrait(int i) => cards[i].Mark.text.Length == 0;
        public string CardName(int i) => cards[i].Name.text;
        public string CardLine(int i) => cards[i].Line.text;
        public bool CardIsNew(int i) => cards[i].Sticker.gameObject.activeSelf;
        /// Tests: whether monster card i shows its Stolen plans section (chip and page).
        public bool CardShowsPlans(int i) => cards[i].Plans.gameObject.activeSelf;
        public Text CardLineText(int i) => cards[i].Line;
        public RectTransform TileRect(int i) => tiles[i].Rt;
        public RectTransform CardRect(int i) => cards[i].Rt;
        public int TileCount => tiles.Length;
        public int CardCount => cards.Length;
        /// Tests: the Vows tab. A vow card shows its name, kind and text once seen, else "?"; a chapel tile its picture once seen.
        public bool VowShown(int i) => vowCards[i].Mark.text.Length == 0;
        public string VowName(int i) => vowCards[i].Name.text;
        public string VowKindText(int i) => vowCards[i].Kind.text;
        public string VowText(int i) => vowCards[i].Line.text;
        /// GDD-D233 (4): a kept vow's face on its card (lore, icon stat rows); inactive on an unseen or cut vow.
        public VowCardFace VowFace(int i) => vowCards[i].Face;
        public string VowMark(int i) => vowCards[i].Mark.text;
        public bool ChapelShown(int i) => chapels[i].Mark.text.Length == 0;
        public RectTransform VowRect(int i) => vowCards[i].Rt;
        public RectTransform ChapelRect(int i) => chapels[i].Rt;
        public int VowCount => vowCards.Length;
        public int ChapelCount => chapels.Length;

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

            HlUi.Label(root, "COLLECTION", 64, HlUi.Paper, new Vector2(-690, 470), new Vector2(500, 90), TextAnchor.MiddleLeft, true, 3f);
            PostersTab = HlUi.Button(root, TabLabel(Tab.Posters, 0), new Vector2(-250, 470), new Vector2(330, 66), PInk.Pink, () => SetTab(Tab.Posters), 30);
            MonstersTab = HlUi.Button(root, TabLabel(Tab.Monsters, 0), new Vector2(110, 470), new Vector2(360, 66), HlUi.Dark, () => SetTab(Tab.Monsters), 30);
            VowsTab = HlUi.Button(root, TabLabel(Tab.Vows, 0), new Vector2(460, 470), new Vector2(310, 66), HlUi.Dark, () => SetTab(Tab.Vows), 30);
            BackButton = HlUi.Button(root, "BACK", new Vector2(810, 470), new Vector2(200, 66), HlUi.Dark, () => { if (game != null) game.CloseCollection(); }, 30);
            DaoText = HlUi.Label(root, DaoLine, 28, HlUi.Paper, new Vector2(0, -508), new Vector2(1600, 44), TextAnchor.MiddleCenter, false, 1.5f);

            postersRoot = HlUi.Node(root, "Posters");
            monstersRoot = HlUi.Node(root, "Monsters");
            vowsRoot = HlUi.Node(root, "Vows");
            StateSection = HlUi.Label(postersRoot, StateCaption, 30, Caption, SectionPos(false), new Vector2(800, 40), TextAnchor.MiddleCenter, true, 2f);
            AdSection = HlUi.Label(postersRoot, AdCaption, 30, Caption, SectionPos(true), new Vector2(800, 40), TextAnchor.MiddleCenter, true, 2f);
            for (int i = 0; i < tiles.Length; i++) tiles[i] = BuildTile(i);
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(i);
            for (int i = 0; i < chapels.Length; i++) chapels[i] = BuildChapel(i);
            for (int i = 0; i < vowCards.Length; i++) vowCards[i] = BuildVow(i);
            BuildDetail(root);
        }

        // feedback a6026d0a: click a collected poster for a large view (full picture, its number, click or Esc to close). Built last so it sits on top.
        RectTransform detail; RawImage detailPic; Text detailName, detailText; Button detailBack;
        public bool DetailOpen => detail != null && detail.gameObject.activeSelf;
        public Text DetailName => detailName;
        /// The details view's words under the name (a monster's line; empty for a poster).
        public Text DetailLine => detailText;
        public Button DetailBack => detailBack;
        public Texture DetailTexture => detailPic != null ? detailPic.texture : null;
        void BuildDetail(RectTransform root)
        {
            var back = HlUi.Img(root, "Detail", null, new Color(0.02f, 0.015f, 0.05f, 0.92f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            detail = back.rectTransform; back.raycastTarget = true;
            var b = back.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => CloseDetail());
            var pic = new GameObject("DetailPicture", typeof(RectTransform), typeof(RawImage)); pic.transform.SetParent(detail, false);
            var rt = (RectTransform)pic.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(0, 30);
            detailPic = pic.GetComponent<RawImage>(); detailPic.raycastTarget = false;
            detailName = HlUi.Label(detail, "", 44, Color.white, new Vector2(0, -490), new Vector2(900, 60), TextAnchor.MiddleCenter, true, 2f);
            detailText = HlUi.Label(detail, "", 30, Color.white, new Vector2(0, -400), new Vector2(1100, 120), TextAnchor.UpperCenter);
            HlUi.Label(detail, "CLICK OR ESC TO CLOSE", 22, Caption, new Vector2(0, -535), new Vector2(900, 30), TextAnchor.MiddleCenter, false, 1.5f);
            detailBack = HlUi.Button(detail, "BACK", new Vector2(810, 470), new Vector2(200, 66), HlUi.Dark, () => CloseDetail(), 30);
            detail.gameObject.SetActive(false);
        }

        /// Opens poster i large; a poster not collected yet opens as its shadow with a line saying so. False only when no art is loaded.
        public bool OpenDetail(int i)
        {
            if (i < 0 || i >= tiles.Length || tiles[i].Pic.texture == null) return false;
            bool seen = tiles[i].Mark.text.Length == 0;   // kr0 2026-12-02 (367b2e00, 28f59145): every tile opens; one not collected yet shows its dark shadow and says so
            var refs = BoardRefs.Load(); string id = Collection.PosterIds[i];
            int cut = Array.FindIndex(BoardRefs.Cuts, c => c.Id == id);
            float aspect = cut >= 0 ? BoardRefs.Cuts[cut].PicAspect : PicW / PicH;
            detailPic.texture = tiles[i].Pic.texture; detailPic.uvRect = PictureUv(refs, i, aspect); detailPic.color = seen ? Color.white : ShadowTint; detailText.text = "";
            if (!seen) { var bl = Blurred("posterD" + i, AtlasOf(refs, i), PictureUv(refs, i, aspect), aspect); if (bl != null) { detailPic.texture = bl; detailPic.uvRect = new Rect(0, 0, 1, 1); } }
            const float maxW = 1300f, maxH = 880f;
            float w = Mathf.Min(maxW, maxH * aspect), h = w / aspect;
            detailPic.rectTransform.sizeDelta = new Vector2(w, h);
            detailName.text = seen ? tiles[i].Name.text : $"No. {(i < Collection.StateCuts ? i + 1 : i - Collection.StateCuts + 1)} · NOT COLLECTED YET";
            detailPic.rectTransform.anchoredPosition = new Vector2(0, 30);
            detail.gameObject.SetActive(true);
            return true;
        }

        /// kr0 report 82cb9409: a click on a monster card opens its details view: the portrait large, the name and its line. An undiscovered one
        /// opens locked (a blurred shape, "???" and the hint). False when the card has no portrait art.
        public bool OpenMonsterDetail(int i)
        {
            if (i < 0 || i >= cards.Length) return false;
            var c = cards[i]; bool seen = c.Mark.text.Length == 0;
            if (c.Pic.texture == null) return false;
            detailPic.texture = c.Pic.texture; detailPic.uvRect = new Rect(0, 0, 1, 1); detailPic.color = seen ? Color.white : ShadowTint;
            if (!seen) { var bl = Blurred("monster" + i, c.Pic.texture, new Rect(0, 0, 1, 1), 1f); if (bl != null) detailPic.texture = bl; }
            detailPic.rectTransform.sizeDelta = new Vector2(620f, 620f); detailPic.rectTransform.anchoredPosition = new Vector2(0, 110);
            detailName.text = c.Name.text;
            detailText.text = c.Line.text; detailText.supportRichText = true;
            detail.gameObject.SetActive(true);
            return true;
        }

        /// Closes the large view; true if one was open (Esc uses it to close this before leaving the collection).
        public bool CloseDetail() { bool was = DetailOpen; if (was) detail.gameObject.SetActive(false); return was; }

        Tile BuildChapel(int i)
        {
            var card = HlUi.Img(vowsRoot, "Chapel " + Collection.ChapelIds[i], HlUi.Panel, HlUi.Paper, ChapelPos(i), new Vector2(ChapelW, ChapelH), new Vector2(0.5f, 0.5f));
            var t = new Tile { Rt = card.rectTransform, Card = card, Rot = Tilt(i + 1) * 0.5f };
            t.Group = card.gameObject.AddComponent<CanvasGroup>();
            t.Pic = Raw(t.Rt, "Picture", new Vector2(0, 14), new Vector2(ChapelPicW, ChapelPicH));
            HlUi.Img(t.Rt, "Pin", HlUi.Ring, PInk.Pink, new Vector2(0, ChapelH / 2 - 12), new Vector2(20, 20), new Vector2(0.5f, 0.5f));
            t.Mark = HlUi.Label(t.Rt, "", 96, HlUi.Paper, new Vector2(0, 14), new Vector2(ChapelPicW, ChapelPicH), TextAnchor.MiddleCenter, true, 3f);
            t.Name = HlUi.Label(t.Rt, "", 22, Caption, new Vector2(0, -ChapelH / 2 + 18), new Vector2(ChapelW - 30, 30));
            t.Sticker = Sticker(t.Rt, new Vector2(ChapelW / 2 - 40, ChapelH / 2 - 26));
            return t;
        }

        Tile BuildVow(int i)
        {
            var card = HlUi.Img(vowsRoot, "Vow " + Vows.All[i].Name, HlUi.Panel, HlUi.Paper, VowPos(i), new Vector2(VowW, VowH), new Vector2(0.5f, 0.5f));
            var t = new Tile { Rt = card.rectTransform, Card = card, Rot = Tilt(i + 5) };
            t.Group = card.gameObject.AddComponent<CanvasGroup>();
            t.Mark = HlUi.Label(t.Rt, "", 130, HlUi.Paper, new Vector2(0, 10), new Vector2(VowW - 40, VowH - 60), TextAnchor.MiddleCenter, true, 3f);
            t.Name = HlUi.Label(t.Rt, "", 32, HlUi.Ink0, new Vector2(0, 104), new Vector2(VowW - 30, 44), TextAnchor.MiddleCenter, true);
            t.Kind = HlUi.Label(t.Rt, "", 20, Caption, new Vector2(0, 70), new Vector2(VowW - 30, 28), TextAnchor.MiddleCenter, true);
            t.Line = HlUi.Label(t.Rt, "", 21, HlUi.Ink0, new Vector2(0, -50), new Vector2(VowW - 34, 190), TextAnchor.UpperCenter);
            t.Line.verticalOverflow = VerticalWrapMode.Truncate;
            t.Face = VowCardFace.Tall(t.Rt, VowW); t.Face.SetActive(false);   // GDD-D233 (4): a kept vow reads lore first, then its icon stat rows
            t.Sticker = Sticker(t.Rt, new Vector2(VowW / 2 - 40, VowH / 2 - 26));
            return t;
        }

        static readonly Texture2D[] chapelArt = new Texture2D[Collection.ChapelArts];
        /// The chapel art (ASSET-077): chapel i is the Safehouse's ChapelLoops scene i, shown by its poster (imported as a Sprite); null when the poster is
        /// missing (the tile draws a warm candle-lit plate).
        public static Texture2D ChapelArtOf(int i)
        {
            if (i < 0 || i >= Collection.ChapelArts) return null;
            if (chapelArt[i] != null) return chapelArt[i];
            var sp = Resources.Load<Sprite>(ChapelLoops.PosterPath(i));
            return chapelArt[i] = sp != null ? sp.texture : Resources.Load<Texture2D>(ChapelLoops.PosterPath(i));
        }

        Tile BuildTile(int i)
        {
            var card = HlUi.Img(postersRoot, "Poster " + Collection.PosterIds[i], HlUi.Panel, HlUi.Paper, TilePos(i), new Vector2(TileW, TileH), new Vector2(0.5f, 0.5f));
            var t = new Tile { Rt = card.rectTransform, Card = card, Rot = Tilt(i) };
            t.Group = card.gameObject.AddComponent<CanvasGroup>();
            t.Pic = Raw(t.Rt, "Picture", new Vector2(0, 22), new Vector2(PicW, PicH));
            { var tb = card.gameObject.AddComponent<Button>(); tb.transition = Selectable.Transition.None; tb.navigation = new Navigation { mode = Navigation.Mode.None }; int k = i; tb.onClick.AddListener(() => OpenDetail(k)); }
            HlUi.Img(t.Rt, "Pin", HlUi.Ring, PInk.Pink, new Vector2(0, TileH / 2 - 14), new Vector2(22, 22), new Vector2(0.5f, 0.5f));
            t.Mark = HlUi.Label(t.Rt, "", 110, HlUi.Paper, new Vector2(0, 22), new Vector2(PicW, PicH), TextAnchor.MiddleCenter, true, 3f);
            t.Name = HlUi.Label(t.Rt, "", 20, Caption, new Vector2(0, -TileH / 2 + 22), new Vector2(TileW - 20, 30));
            t.Sticker = Sticker(t.Rt, new Vector2(TileW / 2 - 30, TileH / 2 - 24));
            return t;
        }

        Tile BuildCard(int i)
        {
            var card = HlUi.Img(monstersRoot, "Monster " + Collection.MonsterIds[i], HlUi.Panel, HlUi.Paper, CardPos(i), new Vector2(CardW, CardH), new Vector2(0.5f, 0.5f));
            var t = new Tile { Rt = card.rectTransform, Card = card, Rot = Tilt(i + 3) };
            t.Group = card.gameObject.AddComponent<CanvasGroup>();
            t.Pic = Raw(t.Rt, "Portrait", new Vector2(0, 72), new Vector2(Portrait, Portrait));
            { var mb = card.gameObject.AddComponent<Button>(); mb.transition = Selectable.Transition.None; mb.navigation = new Navigation { mode = Navigation.Mode.None }; int k = i; mb.onClick.AddListener(() => OpenMonsterDetail(k)); }
            t.Mark = HlUi.Label(t.Rt, "", 130, HlUi.Paper, new Vector2(0, 72), new Vector2(Portrait, Portrait), TextAnchor.MiddleCenter, true, 3f);
            t.Name = HlUi.Label(t.Rt, "", 34, HlUi.Ink0, new Vector2(0, -68), new Vector2(CardW - 30, 44), TextAnchor.MiddleCenter, true);
            t.Line = HlUi.Label(t.Rt, "", LineSize, HlUi.Ink0, new Vector2(0, LineY), new Vector2(CardW - 36, LineH), TextAnchor.UpperCenter);
            t.Line.verticalOverflow = VerticalWrapMode.Truncate;
            t.Sticker = Sticker(t.Rt, new Vector2(CardW / 2 - 40, CardH / 2 - 30));
            // GDD-D158 (5): the STOLEN PLANS chip, top left, hazard yellow with ink letters, tilted the other way from NEW
            t.Plans = HlUi.Img(t.Rt, "Plans", HlUi.Panel, PlansChipColour, new Vector2(-CardW / 2 + 92, CardH / 2 - 30), new Vector2(170, 40), new Vector2(0.5f, 0.5f));
            t.Plans.rectTransform.localRotation = Quaternion.Euler(0, 0, 6f);
            HlUi.Label(t.Plans.rectTransform, PlansChip, 22, HlUi.Ink0, Vector2.zero, new Vector2(164, 36), TextAnchor.MiddleCenter, true);
            t.Plans.gameObject.SetActive(false);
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
            if (!on) CloseDetail();
            if (on && !was) { Current = Tab.Posters; Refresh(); UiSfx.Play(Sfx.Whoosh, 0.25f, 1.5f); }   // a paper slide in, as the garage's tabs
        }

        public void SetTab(Tab t)
        {
            if (Current != t) UiSfx.Play(Sfx.Whoosh, 0.2f, t == Tab.Posters ? 1.6f : t == Tab.Monsters ? 1.8f : 2.0f);
            Current = t; Refresh();
        }

        /// Redraws from the campaign (the dev console's RefreshUi calls it too). Restarts the deal.
        public void Refresh()
        {
            var rec = game != null && game.Campaign != null ? game.Campaign.Save.Records : null;
            int posters = rec != null ? rec.Posters : 0, beasts = rec != null ? rec.Bestiary : 0;
            int vowsSeen = rec != null ? rec.VowsSeen : 0, chapelsSeen = rec != null ? rec.Chapels : 0, plansLore = rec != null ? rec.PlansLore : 0;
            int newPosters = game != null ? game.UnseenPosters : 0, newBeasts = game != null ? game.UnseenMonsters : 0;
            HlUi.SetText(PostersTab, TabLabel(Tab.Posters, posters));
            HlUi.SetText(MonstersTab, TabLabel(Tab.Monsters, beasts));
            HlUi.SetText(VowsTab, TabLabel(Tab.Vows, vowsSeen));
            PostersTab.image.color = Current == Tab.Posters ? PInk.Pink : HlUi.Dark;
            MonstersTab.image.color = Current == Tab.Monsters ? PInk.Pink : HlUi.Dark;
            VowsTab.image.color = Current == Tab.Vows ? PInk.Pink : HlUi.Dark;
            postersRoot.gameObject.SetActive(Current == Tab.Posters);
            monstersRoot.gameObject.SetActive(Current == Tab.Monsters);
            vowsRoot.gameObject.SetActive(Current == Tab.Vows);
            DaoText.text = DaoLine; DaoText.gameObject.SetActive(DaoLine.Length > 0);

            var refs = BoardRefs.Load();
            for (int i = 0; i < tiles.Length; i++)
            {
                var t = tiles[i]; bool have = Collected(posters, i);
                Texture atlas = AtlasOf(refs, i);
                t.Pic.texture = atlas;
                t.Pic.uvRect = PictureUv(refs, i, PicW / PicH);
                { int sgCut = Array.FindIndex(BoardRefs.Cuts, x => x.Id == Collection.PosterIds[i]); t.Pic.rectTransform.sizeDelta = sgCut >= 0 && BoardRefs.Cuts[sgCut].Slogan ? BoardRefs.Contain(BoardRefs.Cuts[sgCut], new Vector2(PicW, PicH)) : new Vector2(PicW, PicH); }   // the whole poster, slogan and all, letterboxed in its tile
                t.Pic.color = atlas == null ? Shadow : have ? Color.white : ShadowTint;   // the cut's own shadow: a hint of the picture, never readable
                if (!have && atlas != null) { var bl = Blurred("poster" + i, atlas, t.Pic.uvRect, PicW / PicH); if (bl != null) { t.Pic.texture = bl; t.Pic.uvRect = new Rect(0, 0, 1, 1); } }   // kr0 report 82cb9409: blurred hard
                t.Card.color = have ? HlUi.Paper : PInk.Hex("d8d0be");
                t.Mark.text = have ? "" : "?";
                t.Name.text = have ? $"No. {(i < Collection.StateCuts ? i + 1 : i - Collection.StateCuts + 1)}" : "";   // numbered within its section
                t.Sticker.gameObject.SetActive(have && Collection.Has(newPosters, i));
            }
            for (int i = 0; i < cards.Length; i++)
            {
                var t = cards[i]; bool seen = Collected(beasts, i); var e = Bestiary[i];
                t.Rt.gameObject.SetActive(Collection.MonsterShown(i, beasts));   // GDD-D190: no card for a Bulwark while it is off, unless one is filed
                var tex = PortraitOf(i);
                t.Pic.texture = tex; t.Pic.uvRect = new Rect(0, 0, 1, 1);
                t.Pic.color = tex == null ? Shadow : seen ? Color.white : ShadowTint;
                if (!seen && tex != null) { var bl = Blurred("monster" + i, tex, new Rect(0, 0, 1, 1), 1f); if (bl != null) t.Pic.texture = bl; }   // kr0 report 82cb9409: blurred hard
                t.Card.color = seen ? HlUi.Paper : PInk.Hex("d8d0be");
                t.Mark.text = seen ? "" : "?";
                t.Name.text = seen ? (e.name ?? "").ToUpperInvariant() : UnknownName;
                int unit = PlansUnitOfMonster[i]; bool plans = Collection.Has(plansLore, unit) && PlansLore(unit).HasValue;   // the plans page outranks the bestiary line (the pilot read the plans, killed or not)
                t.Line.text = plans ? PlansSection(unit) : seen ? e.line ?? "" : Hint;
                t.Line.fontSize = plans ? PlansLineSize : LineSize;
                t.Line.rectTransform.anchoredPosition = new Vector2(0, plans ? PlansLineY : LineY); t.Line.rectTransform.sizeDelta = new Vector2(CardW - 36, plans ? PlansLineH : LineH);
                t.Plans.gameObject.SetActive(plans);
                t.Sticker.gameObject.SetActive(seen && Collection.Has(newBeasts, i));
            }
            for (int i = 0; i < chapels.Length; i++)
            {
                var t = chapels[i]; bool seen = Collected(chapelsSeen, i); var tex = ChapelArtOf(i);
                t.Pic.texture = tex; t.Pic.uvRect = new Rect(0, 0, 1, 1);
                t.Pic.color = !seen ? ShadowTint : tex != null ? Color.white : ChapelWarm;   // no art yet: a warm candle-lit plate
                if (!seen && tex != null) { var bl = Blurred("chapel" + i, tex, new Rect(0, 0, 1, 1), ChapelPicW / ChapelPicH); if (bl != null) t.Pic.texture = bl; }
                t.Card.color = seen ? HlUi.Paper : PInk.Hex("d8d0be");
                t.Mark.text = seen ? "" : "?";
                t.Name.text = seen ? ChapelCaption : "";
            }
            for (int i = 0; i < vowCards.Length; i++)
            {
                var t = vowCards[i]; bool seen = Collected(vowsSeen, i); var v = Vows.All[i];
                t.Card.color = seen ? HlUi.Paper : PInk.Hex("d8d0be");
                t.Mark.text = seen ? "" : "?";
                t.Name.text = seen ? v.Name.ToUpperInvariant() : "";
                t.Kind.text = seen ? KindWord(v.Kind) : "";
                t.Kind.color = v.Kind == VowKind.Price ? PInk.Pink : Caption;
                bool face = seen && !string.IsNullOrEmpty(v.Lore);   // GDD-D233 (4): a kept vow's card; a cut one keeps its plain line
                if (face) t.Face.Show(v); else t.Face.SetActive(false);
                t.Line.text = seen && !face ? v.Text : "";
            }
            openT = 0f; Pose(0f);
        }

        /// The atlas UV of poster i inside a slot of the given aspect: the cut's picture rect (Pic: the whole poster with its slogan for a Slogan cut, the lettering cropped off the others), centred to
        /// the slot, half a texel in. A zero rect with no atlas.
        public static Rect PictureUv(BoardRefs refs, int i, float aspect)
        {
            if (refs == null || i < 0 || i >= Collection.PosterCuts) return new Rect(0, 0, 0.001f, 0.001f);
            string id = Collection.PosterIds[i];
            int cut = Array.FindIndex(BoardRefs.Cuts, c => c.Id == id);
            if (cut < 0 || !refs.TryUv(id, out var uv)) return new Rect(0, 0, 0.001f, 0.001f);
            var atlas = AtlasOf(refs, i);
            float texel = atlas != null ? 0.5f / Mathf.Max(1, atlas.width) : 0.5f / 2048f;
            return BoardRefs.Into(uv, BoardRefs.Fit(BoardRefs.Cuts[cut], aspect), texel);
        }

        /// The atlas poster i is drawn from, found by its cut id: the State atlas for a State cut, the Commerce one for a megacorp ad.
        public static Texture2D AtlasOf(BoardRefs refs, int i)
        {
            if (refs == null || i < 0 || i >= Collection.PosterCuts) return null;
            string id = Collection.PosterIds[i];
            int cut = Array.FindIndex(BoardRefs.Cuts, c => c.Id == id);
            return cut >= 0 && BoardRefs.Cuts[cut].Fac == Faction.Commerce ? refs.commerce : refs.state;
        }

        void Pose(float t)
        {
            bool reduced = FeelSettings.Reduced;
            var set = Current == Tab.Posters ? tiles : Current == Tab.Monsters ? cards : VowSet();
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

        Tile[] vowSet;
        // the Vows tab deals the chapel row first, then the vow cards
        Tile[] VowSet()
        {
            if (vowSet != null) return vowSet;
            vowSet = new Tile[chapels.Length + vowCards.Length];
            chapels.CopyTo(vowSet, 0); vowCards.CopyTo(vowSet, chapels.Length);
            return vowSet;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && game != null && !game.KeysTaken)
            {
                if (k.qKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame) SetTab(Tab.Posters);
                else if (k.eKey.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame) SetTab(Tab.Monsters);
                else if (k.rKey.wasPressedThisFrame || k.digit3Key.wasPressedThisFrame) SetTab(Tab.Vows);
            }
            float end = (Mathf.Max(Mathf.Max(tiles.Length, cards.Length), chapels.Length + vowCards.Length) - 1) * DealStagger + DealTime + StickerPulse;
            if (openT <= end) { openT += Time.unscaledDeltaTime; Pose(openT); }
        }
    }
}
