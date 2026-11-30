using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // Dao pays for propaganda (GDD-D135, Proposed; BOARD.md plan item 5). A State board torn down is one sim event, HlEv.PropagandaDown (A target index, B the pilot
    // credited or -1, X..Z the board's centre, V the scrap paid, 0 past the cap). On the frame of that event, views only (TDD-D16):
    //   the board     leaves the dressing mesh (HlDressing.TearBoard, by its Billboards.Place index), a pole or roof board hides
    //   the burst     paper chips in State red and pale paper, pink sparks; reduced effects halve them
    //   the rip       FeelCues: a quiet paper rip, rate-limited so a raked row of posters is a ripple, not a wall
    //   the chip      a pink "+1" over the board for the pilot who was paid (a partner's chip is theirs, not drawn here); once a raid, at the cap, a grey "DAO'S PAID OUT"
    //   the coin      the scrap tick, local pilot only
    //   NEW POSTER    GDD-D140 (Proposed): a tear of a cut the local pilot has never collected shows a bigger, longer pink "NEW POSTER +10" in place
    //                 of the "+1" (the 9 lands on extract; past the cap "+9"), with a brighter coin and a confirm chime. New = not in the save's
    //                 Records.Posters and not torn earlier this raid (exploit-hunter EX-5: the raid's own tears are OR'd in, read before this
    //                 tear's bit, so a second tear of the same new cut shows a plain "+1"). Never in a dev raid (it banks nothing).
    //   ADDED TO BESTIARY  GDD-D141 (kr0 2026-11-20: a kill discovers; 2026-11-23: "Monsters follow posters too", filed at the kill): the frame the
    //                 local pilot first kills a kind the bestiary lacked when the raid dropped in, one small dark card eases in over the HUD
    //                 (upper middle, stacked above the ADDED TO COLLECTION card, off the top bars): the monster's portrait, "ADDED TO BESTIARY" and
    //                 "<NAME> · n OF m"; once per kind per raid, never for a repeat or a raid that files nothing (HlGame.FilesNothingNow), no
    //                 hit-stop, no sound beyond a soft paper tick. Polled from Raid.KilledMask(LocalIdx) (HlEv.EnemyKilled fires the same tick).
    //   ADDED TO COLLECTION  U4 (kr0's web report; I3 files the cut at the tear): a tear of a cut the local pilot's collection lacks (not in the save's
    //                 Records.Posters when the raid dropped in, not torn earlier this raid) shows one small dark card on the HUD under the ADDED TO BESTIARY
    //                 spot: the cut's picture from the board atlas, "ADDED TO COLLECTION" and "STATE POSTER" or "MEGACORP AD" with the count. Never
    //                 for a repeat, never in a raid that files nothing (HlGame.CollectsNothing). Eases in and fades like the monster card; a second
    //                 new cut while it is up takes the card over.
    // Pooled: at most MaxChips world chips (the oldest is reused), no allocation after the pool has been touched. Never strobes: one soft rise and fade, no flash.

    /// Pure numbers and the cue behind the tear; the EditMode tests read them.
    public static class PropagandaFeel
    {
        public const int MaxChips = 6, ChipSparks = 8, ChipPaper = 10, ChipPale = 6;
        public const float ChipLife = 1.1f, ChipRise = 2.2f, ChipHeight = 0.9f, ChipToward = 1.5f, RipGap = 0.04f, CoinVolume = 0.35f;
        public const string PaidText = "+", CapText = "DAO'S PAID OUT";
        /// LORE-WRITER: Dao's bark on a new poster (at most 8 words, char.dao-mandela). Blank: no bark is played or shown.
        public const string NewPosterBark = "";
        public const string NewPosterText = "NEW POSTER +";
        public const float NewChipScale = 1.35f, NewChipLife = 1.6f, NewCoinVolume = 0.5f, NewCoinPitch = 1.35f, NewChimeVolume = 0.35f;
        public const float MonsterLife = 2.2f, MonsterIn = 0.2f, MonsterOut = 0.6f;
        /// Where the ADDED TO BESTIARY card sits on the 1920 x 1080 HUD canvas (upper middle: under the top bars, stacked above the
        /// ADDED TO COLLECTION card with a gap, so both can be up at once) and its size (the collection card's).
        public static readonly Vector2 MonsterAt = new Vector2(0, 262), MonsterSize = new Vector2(560, 104);
        public const string BestiaryText = "ADDED TO BESTIARY";

        /// The bestiary card's second line: the monster's name and where the bestiary stands with it, e.g. "WALKER · 3 OF 7".
        public static string BestiaryLine(int bit, int bestiary) => CollectionScreen.MonsterName(bit).ToUpperInvariant() + " · " + Collection.Count(bestiary & Collection.MonsterMaskAll) + " OF " + Collection.Monsters;

        /// GDD-D140, EX-5: is this tear's cut new to the local pilot? cut is PropTarget.Cut (255: not a collection cut), saved the save's
        /// Records.Posters, before the cuts this pilot tore earlier this raid (read before this tear's bit is set).
        public static bool IsNewPoster(int cut, int saved, int before) => cut >= 0 && cut < Collection.PosterCuts && !Collection.Has(saved | before, cut);

        /// I3: the pay chip's "new": the cut's bonus is still to bank. posters and owed are the save's Records.Posters and .PostersOwed when the
        /// raid dropped in (a cut filed in a lost raid is collected but still owed, so its tear shows NEW POSTER +10 again), before as IsNewPoster.
        public static bool PaysNewBonus(int cut, int posters, int owed, int before) => IsNewPoster(cut, posters & ~owed, before);

        /// U4: does this tear add the cut to the collection? entries is Records.Posters when the raid dropped in, before as IsNewPoster.
        public static bool AddsToCollection(int cut, int entries, int before) => IsNewPoster(cut, entries, before);

        public const string AddedText = "ADDED TO COLLECTION", StateKind = "STATE POSTER", AdKind = "MEGACORP AD";
        /// Where the ADDED TO COLLECTION card sits on the 1920 x 1080 HUD canvas (under the NEW MONSTER card, above the crosshair) and its size.
        public static readonly Vector2 AddedAt = new Vector2(0, 150), AddedSize = new Vector2(560, 104);   // MonsterSize matches it

        /// The card's second line: the cut's family and where the collection stands with it, e.g. "STATE POSTER · 3 OF 14".
        public static string AddedLine(int cut, int collected) => (cut >= Collection.StateCuts ? AdKind : StateKind) + " · " + Collection.Count(collected & Collection.PosterMaskAll) + " OF " + Collection.PosterCuts;

        /// The NEW chip's text: the whole new-poster pay (PropNewPay) when the tear paid its +1, else only the bonus (past the cap).
        public static string NewPayText(float v) => NewPosterText + (v >= 1f ? HlTune.PropNewPay : Collection.NewPosterBonus);

        /// The monsters to announce now: killed by the local pilot this raid, not in the bestiary, not shown yet; the Warden only where its card fills
        /// (CampaignExtensions.WardenFiled: the Foundry Uplink, or the switch shipped; the bestiary cannot take it otherwise).
        public static int MonstersToAnnounce(int killed, int bestiary, int shown, bool wardenOn)
        {
            int m = killed & ~bestiary & ~shown & Collection.MonsterMaskAll;
            return wardenOn ? m : m & ~(1 << Collection.Warden);
        }

        /// The NEW MONSTER card's alpha at age: eases in, holds, fades out; 0 past MonsterLife. Never flashes.
        public static float MonsterAlpha(float age) => age < 0f || age >= MonsterLife ? 0f : Mathf.Min(Mathf.Clamp01(age / MonsterIn), Mathf.Clamp01((MonsterLife - age) / MonsterOut));

        /// The rip: quiet (a poster is not a kill), at the board, a hair of shake and nothing else; the burst is PropagandaFx's, so the cue carries none.
        public static Cue For(in HlEvent e) => new Cue { Sound = Sfx.PropRip, Volume = 0.55f, Pitch = 0.95f + (e.A % 5) * 0.025f, Trauma = 0.02f, World = true, Gap = RipGap };

        /// The text of the pay chip: "+1", or nothing when the board paid nothing (past the cap).
        public static string PayText(float v) => v >= 1f ? PaidText + Mathf.RoundToInt(v) : null;

        /// True once a pilot's paid scrap has reached the cap: the board that did it (or any after it) may show the PAID OUT chip, once.
        public static bool AtCap(int paid) => paid >= HlTune.PropCap;

        public static int Count(int n, bool reduced) => reduced ? Mathf.Max(1, n / 2) : n;

        /// A chip's alpha at age: full for the first 40 percent of its life, then fading out.
        public static float Alpha(float age) => age >= ChipLife ? 0f : 1f - Mathf.Clamp01((age - ChipLife * 0.4f) / (ChipLife * 0.6f));

        /// How far a chip has risen at age (ease out; steady and short with reduced effects).
        public static float Rise(float age, bool reduced) => (reduced ? 0.4f : 1f) * ChipRise * (1f - Mathf.Pow(1f - Mathf.Clamp01(age / ChipLife), 2f));
    }

    /// Draws the tear. Created by HlFeel after the dressing; cleared when the raid changes.
    public sealed class PropagandaFx : MonoBehaviour
    {
        sealed class Chip { public TextMesh Tm; public bool On; public float Age, Life = PropagandaFeel.ChipLife; public Vector3 At, Base; public Color Col; }
        readonly Chip[] chips = new Chip[PropagandaFeel.MaxChips];
        HlRunner runner; HlFeel feel; Raid seen; bool capShown; int next; Font font; Material mat;
        static readonly Color Pink = HlPalette.Hex("ff4f9a"), Pale = HlPalette.Hex("f0d6da"), PaidOut = HlPalette.Hex("b9b4c8");
        public int Torn { get; private set; }
        public int NewPosterChips { get; private set; }
        public int NewMonsterCards { get; private set; }
        public int AddedCards { get; private set; }
        RectTransform addedCard; Text addedLine; RawImage addedPic; CanvasGroup addedGroup; float addedAge = -1f;
        int raidCuts, monstersShown;                                  // this raid: the cuts the local pilot tore (seen through the events), the NEW MONSTER kinds shown
        RectTransform monsterCard; Text monsterLine; RawImage monsterPic; CanvasGroup monsterGroup; float monsterAge = -1f;
        public int ChipsShown { get; private set; }
        public int CapChips { get; private set; }
        public int ActiveChips { get { int n = 0; foreach (var c in chips) if (c != null && c.On) n++; return n; } }

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        void OnEnable() { if (runner != null) runner.SimEvent += OnSim; }
        void Start() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        public void Clear() { for (int i = 0; i < chips.Length; i++) Off(chips[i]); capShown = false; next = 0; raidCuts = 0; monstersShown = 0; monsterAge = -1f; if (monsterCard != null) monsterCard.gameObject.SetActive(false); addedAge = -1f; if (addedCard != null) addedCard.gameObject.SetActive(false); cardGen++; monsterPending = false; }

        // P2 (DP-14, GF-3): both cards take their turn in the HUD's centre lane (Ui.ToastLane): never under PERFECT or a toast, the bestiary
        // card held while First Light's beats run and while a prompt is up. No HUD (an EditMode rig): shown at once, as before.
        int cardGen; bool monsterPending;
        Ui.ToastLane Lane => runner != null && runner.Hud != null ? runner.Hud.Lane : null;
        /// Tests: a card waits in the lane.
        public bool MonsterPending => monsterPending;
        void Card(Ui.LaneKind kind, System.Action show, System.Action hide, System.Func<bool> ended)
        {
            var lane = Lane;
            if (lane == null) { show(); return; }
            int gen = cardGen;
            lane.Push(kind, on =>
            {
                if (gen != cardGen) return;                                 // a raid change cleared it
                if (on) { show(); return; }
                if (!ended()) hide();                                       // cut by a grade: it goes now and comes back whole
            });
        }

        /// The local pilot's save masks (0 with no game or campaign: an EditMode test, a lab scene).
        int SavedPosters => runner != null && runner.Game != null && runner.Game.Campaign != null ? runner.Game.Campaign.Save.Records.Posters : 0;
        int SavedBestiary => runner != null && runner.Game != null && runner.Game.Campaign != null ? runner.Game.Campaign.Save.Records.Bestiary : 0;
        bool HasSave => runner != null && runner.Game != null && runner.Game.Campaign != null;
        // kr0 2026-11-23: the kill files the monster into the save at once, so the card compares with the bestiary when the raid dropped in
        int BestiaryAtDrop => HasSave && runner.Game.BestiaryBefore >= 0 ? runner.Game.BestiaryBefore : SavedBestiary;
        // the masks when the raid dropped in (HlGame.SyncCollection): I3 files a cut into the save at the tear, so the live mask may already hold this one
        int PostersAtDrop => HasSave && runner.Game.PostersBefore >= 0 ? runner.Game.PostersBefore : SavedPosters;
        int OwedAtDrop => HasSave ? (runner.Game.OwedBefore >= 0 ? runner.Game.OwedBefore : runner.Game.Campaign.Save.Records.PostersOwed) : 0;
        bool Files(Raid raid) => HasSave && !HlGame.CollectsNothing(raid, runner.Game.RaidOp.IsOp, runner.Game.IsDevCampaign, runner.Game.RaidDevRoom);

        static void Off(Chip c) { if (c == null) return; c.On = false; if (c.Tm != null) c.Tm.gameObject.SetActive(false); }

        void OnSim(HlEvent e)
        {
            if (e.Type != HlEv.PropagandaDown || runner == null || runner.Raid == null) return;
            var raid = runner.Raid;
            if (!ReferenceEquals(seen, raid)) { seen = raid; Clear(); }
            Torn++;
            var at = new Vector3(e.X, e.Y, e.Z);
            if (feel == null) return;
            // the board leaves the wall on the frame of its shot event (Place index of the target)
            if (e.A >= 0 && e.A < raid.Propaganda.Count) feel.Dressing.TearBoard(raid.Propaganda[e.A].Place);
            bool reduced = FeelSettings.Reduced;
            feel.Bursts.Floor(at.y - 3f);
            feel.Bursts.Emit(Burst.Chips, at, PropagandaFeel.Count(PropagandaFeel.ChipPaper, reduced), Vector3.down, 1.6f, HlPalette.GovRed);
            feel.Bursts.Emit(Burst.Chips, at, PropagandaFeel.Count(PropagandaFeel.ChipPale, reduced), Vector3.down, 1.6f, Pale);
            feel.Bursts.Emit(Burst.Sparks, at, PropagandaFeel.Count(PropagandaFeel.ChipSparks, reduced), Vector3.up, 1.2f, Pink);
            if (e.B != runner.LocalIdx) return;                       // the chip and the coin belong to the pilot who was paid
            int cut = e.A >= 0 && e.A < raid.Propaganda.Count ? raid.Propaganda[e.A].Cut : 255;
            int bit = cut < Collection.PosterCuts ? 1 << cut : 0;
            int before = (raid.PropagandaCuts(e.B) & ~bit) | raidCuts;   // EX-5: the raid's own tears, without this tear's bit (the sim set it this tick)
            bool files = Files(raid);
            bool fresh = files && PropagandaFeel.PaysNewBonus(cut, PostersAtDrop, OwedAtDrop, before);
            if (files && PropagandaFeel.AddsToCollection(cut, PostersAtDrop, before))
            {
                int all = PostersAtDrop | before | bit;
                Card(Ui.LaneKind.Collection, () => ShowAdded(cut, all), () => { addedAge = -1f; if (addedCard != null) addedCard.gameObject.SetActive(false); }, () => addedAge < 0f || addedAge >= PropagandaFeel.MonsterLife - 0.25f);
            }
            raidCuts |= bit;
            string pay = PropagandaFeel.PayText(e.V);
            if (fresh)
            {
                NewPosterChips++;
                feel.Audio.Play(Sfx.Scrap, PropagandaFeel.NewCoinVolume, PropagandaFeel.NewCoinPitch, null);
                UiSfx.Play(Sfx.UiConfirm, PropagandaFeel.NewChimeVolume, 1.3f);       // the collection chime: brighter than a repeat's coin
                Show(at, PropagandaFeel.NewPayText(e.V), Pink, PropagandaFeel.NewChipScale, PropagandaFeel.NewChipLife);
            }
            else if (pay != null)
            {
                feel.Audio.Play(Sfx.Scrap, PropagandaFeel.CoinVolume, 1.15f, null);
                Show(at, pay, Pink);
            }
            if (!capShown && PropagandaFeel.AtCap(raid.PropagandaPaid(e.B)))
            {
                capShown = true; CapChips++;                          // once a raid, grey, a little higher than the +1 it follows
                Show(at + Vector3.up * (fresh ? 1.8f : 1.2f), PropagandaFeel.CapText, PaidOut);
            }
        }

        void Show(Vector3 at, string text, Color col, float scale = 1f, float life = PropagandaFeel.ChipLife)
        {
            if (runner.Cam != null) at += (runner.Cam.transform.position - at).normalized * PropagandaFeel.ChipToward;   // off the wall, toward the lens
            int slot = next; next = (next + 1) % chips.Length;                  // the oldest chip is reused when all are up
            var c = chips[slot] ?? (chips[slot] = Make());
            c.On = true; c.Age = 0f; c.At = at; c.Col = col; c.Life = life; ChipsShown++;
            c.Tm.transform.localScale = c.Base * scale;
            c.Tm.text = text; c.Tm.color = col; c.Tm.gameObject.SetActive(true);
            Place(c, 0f);
        }

        Chip Make()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("propaganda chip"); go.transform.SetParent(transform, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.fontStyle = FontStyle.Bold; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = 1f; tm.text = "Ag";
            var mr = go.GetComponent<MeshRenderer>();
            if (mat == null) { var sh = Shader.Find("GUI/Text Shader"); mat = sh != null ? new Material(sh) { name = "propaganda chip" } : font.material; if (sh != null) mat.mainTexture = font.material.mainTexture; }
            mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            float lineH = Mathf.Max(0.0001f, mr.bounds.size.y);       // size by measurement, as the garage tags do: one line is ChipHeight metres tall
            go.transform.localScale = Vector3.one * (PropagandaFeel.ChipHeight * 1.15f / lineH);
            return new Chip { Tm = tm, Base = go.transform.localScale };
        }

        void Place(Chip c, float age)
        {
            var t = c.Tm.transform; t.position = c.At + Vector3.up * PropagandaFeel.Rise(age, FeelSettings.Reduced);
            if (runner.Cam != null) t.rotation = runner.Cam.transform.rotation;
            var col = c.Col; col.a = PropagandaFeel.Alpha(age * PropagandaFeel.ChipLife / c.Life); c.Tm.color = col;   // a longer chip fades on the same curve
        }

        void Update()
        {
            if (runner != null && runner.Raid != null && !ReferenceEquals(seen, runner.Raid)) { seen = runner.Raid; Clear(); Torn = 0; }
            AnnounceMonsters();
            if (addedAge >= 0f)
            {
                addedAge += Time.unscaledDeltaTime;
                if (addedGroup != null) addedGroup.alpha = PropagandaFeel.MonsterAlpha(addedAge);
                if (addedAge >= PropagandaFeel.MonsterLife) { addedAge = -1f; if (addedCard != null) addedCard.gameObject.SetActive(false); }
            }
            for (int i = 0; i < chips.Length; i++)
            {
                var c = chips[i]; if (c == null || !c.On) continue;
                c.Age += Time.unscaledDeltaTime;
                if (c.Age >= c.Life) { Off(c); continue; }
                Place(c, c.Age);
            }
        }

        // GDD-D141: one card per new kind per raid (if two kinds arrive together, the second waits for the first card to finish)
        void AnnounceMonsters()
        {
            var raid = runner != null ? runner.Raid : null;
            if (monsterAge >= 0f)
            {
                monsterAge += Time.unscaledDeltaTime;
                if (monsterGroup != null) monsterGroup.alpha = PropagandaFeel.MonsterAlpha(monsterAge);
                if (monsterAge >= PropagandaFeel.MonsterLife) { monsterAge = -1f; if (monsterCard != null) monsterCard.gameObject.SetActive(false); }
                return;
            }
            if (monsterPending && Lane != null && !Lane.Has(Ui.LaneKind.Bestiary)) monsterPending = false;   // the HUD cleared the lane (a raid change, ClearToast): nothing waits any more
            if (monsterPending) return;                                     // one waits in the lane: the next kind waits behind it
            if (raid == null || !HasSave || raid.Dev.Any || raid.Dev.Used || runner.Game.FilesNothingNow || runner.Game.Phase != Phase.Raid) return;
            if (Mission.ConvoyRaceText.CardsHold(raid)) return;   // Convoy fun round 1 (finding 14): the card waits while a stop, a clamp or the last load is live, then shows
            int atDrop = BestiaryAtDrop;
            int fresh = PropagandaFeel.MonstersToAnnounce(raid.KilledMask(runner.LocalIdx), atDrop, monstersShown, CampaignExtensions.WardenFiled(raid));   // GDD-D187: the Foundry Uplink's Warden counts
            if (fresh == 0) return;
            int bit = 0; while ((fresh & (1 << bit)) == 0) bit++;
            monstersShown |= 1 << bit; NewMonsterCards++;
            int bestiary = atDrop | monstersShown;
            monsterPending = Lane != null;
            Card(Ui.LaneKind.Bestiary, () => { monsterPending = false; ShowMonsterCard(bit, bestiary); },
                () => { monsterAge = -1f; monsterPending = true; if (monsterCard != null) monsterCard.gameObject.SetActive(false); },
                () => monsterAge < 0f || monsterAge >= PropagandaFeel.MonsterLife - 0.25f);
        }

        // the ADDED TO BESTIARY card (one, reused): the portrait, the words, the name and the count. bestiary holds the monster.
        void ShowMonsterCard(int bit, int bestiary)
        {
            if (monsterCard == null)
            {
                var c = HlUi.Canvas("HlAddedToBestiary", 26); c.transform.SetParent(transform, false);
                var img = HlUi.Img(c.transform, "AddedToBestiary", HlUi.Panel, PInk_(0x2c2a3e, 0.92f), PropagandaFeel.MonsterAt, PropagandaFeel.MonsterSize, new Vector2(0.5f, 0.5f));
                monsterCard = img.rectTransform; monsterGroup = img.gameObject.AddComponent<CanvasGroup>(); monsterGroup.blocksRaycasts = false; monsterGroup.interactable = false;
                var picGo = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)); picGo.transform.SetParent(monsterCard, false);
                var prt = (RectTransform)picGo.transform; prt.sizeDelta = new Vector2(84, 84); prt.anchoredPosition = new Vector2(-PropagandaFeel.MonsterSize.x / 2 + 52, 0);
                monsterPic = picGo.GetComponent<RawImage>(); monsterPic.raycastTarget = false;
                HlUi.Label(monsterCard, PropagandaFeel.BestiaryText, 32, Pink, new Vector2(48, 18), new Vector2(440, 44), TextAnchor.MiddleLeft, true, 2f);
                monsterLine = HlUi.Label(monsterCard, "", 24, PaidOut, new Vector2(48, -24), new Vector2(440, 34), TextAnchor.MiddleLeft, true, 1f);
            }
            var tex = CollectionScreen.PortraitOf(bit);
            monsterPic.texture = tex; monsterPic.enabled = tex != null;
            monsterLine.text = PropagandaFeel.BestiaryLine(bit, bestiary);
            monsterAge = 0f; monsterGroup.alpha = 0f; monsterCard.gameObject.SetActive(true);
            UiSfx.Play(Sfx.UiClick, 0.35f, 0.85f);                                   // a soft paper tick: a note, not an alarm
        }

        // U4: the ADDED TO COLLECTION card (one, reused): the cut's picture, the words, the family and the count. collected holds the cut.
        void ShowAdded(int cut, int collected)
        {
            if (addedCard == null)
            {
                var c = HlUi.Canvas("HlAddedToCollection", 26); c.transform.SetParent(transform, false);
                var img = HlUi.Img(c.transform, "AddedToCollection", HlUi.Panel, PInk_(0x2c2a3e, 0.92f), PropagandaFeel.AddedAt, PropagandaFeel.AddedSize, new Vector2(0.5f, 0.5f));
                addedCard = img.rectTransform; addedGroup = img.gameObject.AddComponent<CanvasGroup>(); addedGroup.blocksRaycasts = false; addedGroup.interactable = false;
                var picGo = new GameObject("Thumb", typeof(RectTransform), typeof(RawImage)); picGo.transform.SetParent(addedCard, false);
                var prt = (RectTransform)picGo.transform; prt.sizeDelta = new Vector2(84, 84); prt.anchoredPosition = new Vector2(-PropagandaFeel.AddedSize.x / 2 + 52, 0);
                addedPic = picGo.GetComponent<RawImage>(); addedPic.raycastTarget = false;
                HlUi.Label(addedCard, PropagandaFeel.AddedText, 32, Pink, new Vector2(48, 18), new Vector2(440, 44), TextAnchor.MiddleLeft, true, 2f);
                addedLine = HlUi.Label(addedCard, "", 24, PaidOut, new Vector2(48, -24), new Vector2(440, 34), TextAnchor.MiddleLeft, true, 1f);
            }
            var refs = BoardRefs.Load();
            var atlas = CollectionScreen.AtlasOf(refs, cut);
            addedPic.texture = atlas; addedPic.enabled = atlas != null;
            if (atlas != null) addedPic.uvRect = CollectionScreen.PictureUv(refs, cut, 1f);
            { int sgCut = System.Array.FindIndex(Dressing.BoardRefs.Cuts, x => x.Id == Metr0niks.Core.Collection.PosterIds[cut]); addedPic.rectTransform.sizeDelta = sgCut >= 0 && Dressing.BoardRefs.Cuts[sgCut].Slogan ? Dressing.BoardRefs.Contain(Dressing.BoardRefs.Cuts[sgCut], new Vector2(84, 84)) : new Vector2(84, 84); }
            addedLine.text = PropagandaFeel.AddedLine(cut, collected);
            addedAge = 0f; addedGroup.alpha = 0f; addedCard.gameObject.SetActive(true); AddedCards++;
        }

        static Color PInk_(int rgb, float a) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        void OnDestroy() { if (mat != null && mat != (font != null ? font.material : null)) { if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat); } }
    }
}
