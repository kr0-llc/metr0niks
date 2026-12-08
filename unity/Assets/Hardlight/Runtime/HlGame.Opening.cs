using Hardlight.Runtime.Intro;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The new campaign's opening (GDD-D181; script https://claude.ai/artifact/P7ksu1cDwyWHa5xPBFDKiF). NEW CAMPAIGN goes dark and Dz33 makes
    // contact; the city map plays as a short cinematic (no card, back button, Dao feed or bank: the camera eases in, the garage pulses amber, it
    // zooms in and cuts to the garage, kr0 2026-12-01); Dao greets the pilot on the first TO METR0NIKS map (GDD-D222 (3), once; no scrap, kr0 2026-11-30);
    // in the garage Spooky J has the pilot pick a frame and EQUIP it, Dz33 has them calibrate each Netsight power; then TO METR0NIKS opens the
    // city map with the Undercity next. Every Krew line is a Transmission. Each beat plays once a campaign (CampaignSave.Opening) and none
    // can be skipped (GDD-D249: Esc only hurries a line). The lines are drafts in kr0's words (the lore writer owns them).
    public sealed partial class HlGame
    {
        public static class OpeningLines
        {
            public const string Contact = "... yo? You there? I'm patching you into the map now. Spooky J is at the garage. Get in your mech, we're going on a raid.";
            public const string NoMech = "No mech? I got a few spare frames. Pick one and hit EQUIP.";
            public const string GoodChoice = "Good choice. Talk to Dz33 to get your Netsight calibrated.";
            public const string Netsight = "Your AI implant is weak sauce. This is all I got for you. Equip all the powers you can — pick a slot on the left, then click a power to fit it. Press Tab in your mech to use them.";
            /// GDD-D222 (3): kr0's exact line (2026-11-30), on the first city map of a campaign.
            public const string Dao = "This is the city map, where we plan our operations against the oppress1ve State.";
        }

        Transmission transmission;
        public Transmission Transmission => transmission != null ? transmission : transmission = Transmission.Create(transform);
        GarageOpening garageOpening;
        float introBlackUntil = -1f; bool introOn;
        /// Read by HlGame's menu Esc (it skips a running intro first): also true while the credits roll is up (GDD-D223), so Esc skips the
        /// roll instead of leaving the city map.
        bool introRunning => introOn || CreditsScreen.Up(this);

        /// The opening is running for this campaign (a solo campaign whose garage beats are not done).
        public bool OpeningActive => MapOpening(Campaign, InCoop);

        /// The city map's opening lock (GDD-D181: every district locked until the garage beats are done). A pilot who already has an op in
        /// progress or taken is past it: a fresh campaign can reach op 1 through a co-op room (InCoop lifts the lock there), and after the
        /// room its solo map must show that op where it stands (kr0's report 2026-12-01: Liberation done, the ? next), not lock it.
        public static bool MapOpening(Metr0niks.Core.Campaign c, bool coop) =>
            c != null && !coop && !c.OpeningGarageDone && !(c.Progress != null && (c.Progress.InOp || c.Progress.Done != 0));

        /// The title's NEW CAMPAIGN (and a fresh save from the console): a player's campaign starts with every opening beat to play.
        public void StartNewCampaign()
        {
            NewCampaign();
            Campaign.Save.Opening = 0; Save(Campaign.Save);
            PlayIntro(true);
        }

        /// kr0 2026-12-02: the opening's own music plays from NEW CAMPAIGN until the pilot first opens the city map after the garage beats.
        public bool IntroMusic { get; private set; }
        /// The track's life: on at NEW CAMPAIGN (or a resumed opening); off once the first real city map is up, or the pilot leaves the opening's screens.
        public static bool IntroMusicStays(bool on, Phase phase, bool openingActive, bool introRunning) =>
            on && (phase == Phase.Garage || phase == Phase.Collection || (phase == Phase.CityMap && (openingActive || introRunning)));
        Intro.IntroReel introReel;
        /// The intro reel (built on first use); null until NEW CAMPAIGN plays it.
        public Intro.IntroReel IntroReel => introReel;
        /// The opening's intro is up (the reel, the dark second or Dz33's contact): the map behind takes no key.
        public bool IntroUp => introOn;
        /// After the reel lets go: the black holds this long before Dz33's glitched transmission breaks in.
        public const float AfterReel = 0.35f;

        /// Beat 1: NEW CAMPAIGN plays the intro reel (kr0 2026-12-02: the Metr0niks world, then the Krew's signal breaks in); then dark for a
        /// moment, Dz33 makes contact (her window glitches in), then the city map with only the garage open. A resumed campaign (CONTINUE
        /// on one quit during the contact) skips the reel and plays from the dark second.
        public void PlayIntro(bool reel = false)
        {
            introOn = true; IntroMusic = true;
            ShowCityMap();
            var t = Transmission; t.Black.color = Color.black; t.Black.raycastTarget = true;
            if (!reel) { introBlackUntil = Time.unscaledTime + 1f; return; }
            introBlackUntil = -1f;
            if (introReel == null) introReel = Intro.IntroReel.Create(transform);
            introReel.Play(() => { if (introOn) introBlackUntil = Time.unscaledTime + AfterReel; });
        }

        void IntroTick()
        {
            if (IntroMusic && !IntroMusicStays(true, Phase, OpeningActive, introRunning)) IntroMusic = false;
            DaoGreetTick();
            if (!introOn || transmission == null) return;
            if (introBlackUntil > 0f && Time.unscaledTime >= introBlackUntil)
            {
                introBlackUntil = -1f;
                transmission.Say(KrewSpeaker.Dz33, OpeningLines.Contact, EndIntro);
            }
        }

        void EndIntro()
        {
            if (!introOn) return;
            introOn = false;
            if (Campaign != null) { Campaign.MarkOpening(Opening.Intro); Save(Campaign.Save); }
            if (transmission != null) { transmission.Black.color = new Color(0, 0, 0, 0); transmission.Black.raycastTarget = false; }
            if (Phase != Phase.CityMap) return;
            if (OpeningActive) cityMap.PlayCinema(() => { if (Phase == Phase.CityMap) ShowGarage(); });   // kr0 2026-12-01 (c486cf57): the map as a cinematic, then the garage
            else cityMap.Refresh();
        }

        // ---- GDD-D249: the onboarding cannot be skipped or entered out of order

        /// CO-OP (the title's word, a web ?join= link) opens once this pilot's onboarding is done: the garage beats and First Light's training.
        public static bool CoopOpen(Metr0niks.Core.Campaign c) => c != null && Opening.Done(c.Save.Opening);
        public const string CoopLockedNote = "Finish First Light's training to unlock CO-OP.";
        public const string CoopLinkHeldNote = "Finish First Light's training to unlock CO-OP, then open the invite link again.";

        /// The title's CO-OP: the lobby, or (onboarding not done) a note on the title saying why not.
        public void TryOpenLobby()
        {
            if (CoopOpen(Campaign)) { if (Toast == CoopLockedNote || Toast == CoopLinkHeldNote) Toast = null; OpenLobby(); return; }
            Toast = CoopLockedNote; ShowTitle();
        }

        /// CONTINUE or a loaded code on a campaign whose Dz33 contact never closed (the game quit during it) plays the opening from the contact.
        public static bool ResumePlaysIntro(Metr0niks.Core.Campaign c) => c != null && !Opening.Has(c.Save.Opening, Opening.Intro);

        // ---- Dao's greeting on the city map (GDD-D222 (3))

        bool daoGreeting;
        /// Dao greets now: the city map is up in a solo campaign, Dz33's contact and the garage beats are done, Dao has not met the pilot this
        /// campaign, and no transmission is up. So it plays the first time TO METR0NIKS opens the map (kr0 2026-12-01, c486cf57: the opening's
        /// first map is a cinematic with no Dao), once a campaign.
        public static bool DaoGreetDue(bool cityMap, bool coop, int opening, bool introRunning, bool transmissionBusy) =>
            cityMap && !coop && Opening.Has(opening, Opening.Intro) && Opening.GarageDone(opening) && !Opening.Has(opening, Opening.DaoMet) && !introRunning && !transmissionBusy;

        void DaoGreetTick() => TryGreetDao(Phase == Phase.CityMap);

        /// Starts Dao's greeting when it is due (DaoGreetDue); it is marked met (Opening.DaoMet) when the line closes. kr0 2026-11-30: no scrap
        /// with it (Campaign.MeetDao's 30 is no longer paid; the Core method stays unused). True when it started now.
        public bool TryGreetDao(bool onCityMap)
        {
            if (daoGreeting || Campaign == null) return false;
            if (!DaoGreetDue(onCityMap, InCoop, Campaign.Save.Opening, introOn, transmission != null && transmission.Busy)) return false;
            daoGreeting = true;
            Transmission.Say(KrewSpeaker.Dao, OpeningLines.Dao, () =>
            {
                daoGreeting = false;
                if (Campaign != null && !Campaign.OpeningHas(Opening.DaoMet)) { Campaign.MarkOpening(Opening.DaoMet); Save(Campaign.Save); }   // once a campaign, no scrap (kr0 2026-11-30)
                if (Phase == Phase.CityMap) cityMap.Refresh();
            });
            return true;
        }

        // ---- Dao's briefings from his feed (GDD-D231)

        DaoBriefing daoBrief;
        /// A click on Dao's feed (DaoFeed, wired by CityMapScreen): his briefing on what the map has selected (DaoBrief).
        public void ReplayDao() => DaoBrief();
        /// The last feed click gave a joke (a juicer cue can hang on it).
        public bool DaoJoked => daoBrief != null && daoBrief.LastWasJoke;

        /// GDD-D231: a click on Dao's feed. Clicks 1 to 3 of a run (20 s with no click starts a new one) give the next useful line for what is selected (the orbit's op, the
        /// viewed step, a ?, the garage), the 4th on a joke (DaoBriefing, Core); a click while a transmission is up does nothing. Every line
        /// is a Transmission from Dao; no scrap, and the once-a-campaign greeting stays TryGreetDao's. Briefings are local to the clicker
        /// (co-op map, slice D). With no line file the greeting line plays, as before. The line said, or null.
        public string DaoBrief() => DaoBrief(Time.unscaledTime);

        /// DaoBrief at a given clock (tests drive the 20 s window with it).
        public string DaoBrief(float now)
        {
            if (daoBrief == null) daoBrief = new DaoBriefing(Campaign != null ? Campaign.Save.ClimbSeed : 0);
            bool busy = Transmission.Busy;
            var lines = DaoMapLines.Load();
            string line = lines == null ? (busy ? null : OpeningLines.Dao) : daoBrief.Click(now, busy, DaoMapState(), lines);
            if (line != null) Transmission.Say(KrewSpeaker.Dao, line);
            return line;
        }

        /// What the map has selected: the city map's own state, or (no map built, as in tests) a fresh map at its default district.
        CityMapState DaoMapState()
        {
            if (cityMap != null) return cityMap.Map;
            var m = new CityMapState { Progress = Campaign != null ? Campaign.Progress : null, Opening = OpeningActive };
            m.Open();
            return m;
        }

        /// DROP IN with no op in progress (and no stop to resume) opens the city map: the op is picked there (GDD-D181).
        public bool DropOpensMap() => Campaign != null && !InCoop && Campaign.Progress != null && !Campaign.Progress.InOp && !Campaign.AtRestStop;

        /// The garage just opened: the opening's garage beats (Spooky J, the frame, Dz33's powers, Dao) hang on it.
        void OpeningOnGarage()
        {
            if (garageOpening == null) garageOpening = GarageOpening.Attach(this, garage);
            garageOpening.OnShown();
        }

        internal void SaveCampaignNow() { if (Campaign != null) Save(Campaign.Save); }
        internal void RefreshGarage() { if (Phase == Phase.Garage) garage.Refresh(); }
    }

    /// Dao's city map lines (GDD-D231): `Resources/Text/dao-map.json`, keys (DaoBriefing.KeysFor) to [Draft] lines, and his jokes. Loaded
    /// once; null when the file is missing or unreadable. The lines keep their [Draft] tag in the file; Transmission strips it on screen.
    public static class DaoMapLines
    {
        public const string ResourcePath = "Text/dao-map";
        [System.Serializable] sealed class FileJson { public bool proposed = false; public SetJson[] sets = null; public string[] jokes = null; }
        [System.Serializable] sealed class SetJson { public string key = null; public string[] lines = null; }
        static DaoLines loaded; static bool tried;

        public static DaoLines Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            FileJson f;
            try { f = JsonUtility.FromJson<FileJson>(json); } catch (System.ArgumentException) { return null; }
            if (f == null || f.sets == null) return null;
            var d = new DaoLines();
            foreach (var s in f.sets) if (s != null) d.Set(s.key, s.lines);
            if (f.jokes != null) d.Jokes = f.jokes;
            return d;
        }

        public static DaoLines Load()
        {
            if (tried) return loaded;
            tried = true;
            var t = Resources.Load<TextAsset>(ResourcePath);
            return loaded = Parse(t != null ? t.text : null);
        }
    }

    /// The garage's opening beats (GDD-D181): EQUIP in TO METR0NIKS's place until a frame is on, the mech hidden until then, the powers to
    /// calibrate, TO METR0NIKS held until the garage beats are done (Dao greets on the city map now, GDD-D222). View and flow only; the rules are Campaign's.
    public sealed class GarageOpening : MonoBehaviour
    {
        HlGame game; GarageScreen g; bool noMechQueued, powersBeforeFrame;
        Button equip; RectTransform calCard; Text calText;
        public Button EquipButton => equip;
        public RectTransform CalibrateCard => calCard;

        public static GarageOpening Attach(HlGame game, GarageScreen g)
        {
            var o = g.gameObject.AddComponent<GarageOpening>(); o.game = game; o.g = g; o.Build();
            return o;
        }

        Campaign C => game.Campaign;
        bool Solo => game.Campaign != null && !game.InCoop;

        /// The garage's whole UI (the screen's one root node): hidden on the first visit until Spooky J's line closes.
        public RectTransform UiRoot => (RectTransform)g.transform.GetChild(0);
        /// The UI is hidden for the first visit's reveal (kr0 2026-12-02).
        public bool UiHidden => UiRoot.GetComponent<GlitchFx>() is GlitchFx fx && !fx.Playing && fx.Alpha <= 0f;

        /// The canon plate backdrop lives in the UI root; it keeps showing while the rest is hidden (its own group ignores the root's).
        static void KeepBackdrop(RectTransform ui)
        {
            var plate = ui.Find("Plate"); if (plate == null) return;
            var cg = plate.GetComponent<CanvasGroup>(); if (cg == null) cg = plate.gameObject.AddComponent<CanvasGroup>();
            cg.ignoreParentGroups = true; cg.blocksRaycasts = false; cg.interactable = false;
        }

        void Build()
        {
            var root = g.transform.GetChild(0);
            equip = HlUi.Button(root, "EQUIP", new Vector2(GarageScreen.ColX, GarageScreen.DropY), new Vector2(GarageScreen.ColW - 20f, GarageScreen.DropH), PInk.Pink, PressEquip, 64);
            calCard = HlUi.Img(root, "Calibrate", HlUi.Panel, HlUi.Paper, new Vector2(-30, 420), new Vector2(560, 110), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Label(calCard, "CALIBRATE NETSIGHT", 26, HlUi.Ink0, new Vector2(0, 28), new Vector2(520, 34), TextAnchor.MiddleCenter, true);
            calText = HlUi.Label(calCard, "", 20, HlUi.Ink0, new Vector2(0, -18), new Vector2(520, 50), TextAnchor.MiddleCenter);
            calCard.gameObject.SetActive(false);   // F3 feedback: remove top banner; Dz33 voice + empty slots guide the player
            g.DropBlocker = DropHeld;
            g.AfterRefresh += Restyle;
            g.OnTab += OnTab;
            for (int i = 0; i < 2; i++) { int k = i; g.PowerSlotTile(k).onClick.AddListener(() => Calibrate(k)); }
            g.PowerSlotTile(3).onClick.AddListener(() => Calibrate(2));
            foreach (var (power, k) in new[] { (NetsightRules.Blackout, 0), (NetsightRules.Decoy, 1) })
            { int kk = k; var card = g.PowerCard(power); if (card != null) card.onClick.AddListener(() => Calibrate(kk)); }
            Restyle();
        }

        public void OnShown()
        {
            if (!Solo) { Restyle(); return; }
            if (!C.OpeningHas(Opening.GarageMet) && !noMechQueued)
            {
                noMechQueued = true;
                g.OpenTab(GarageScreen.Tab.Parts); g.PickFrame();
                // kr0 2026-12-02: the first visit shows no UI, only the bay; Spooky J speaks; when the line closes the UI glitches in
                var ui = UiRoot; KeepBackdrop(ui); GlitchFx.On(ui).Hide();
                game.Transmission.Say(KrewSpeaker.SpookyJ, HlGame.OpeningLines.NoMech, () =>
                {
                    C.MarkOpening(Opening.GarageMet); game.SaveCampaignNow();
                    if (ui != null) { GlitchFx.On(ui).Play(GlitchKind.In); Feel.UiSfx.Play(Feel.Sfx.NetIn); }
                });
            }
            Restyle();
        }

        /// What still holds DROP IN in the opening, in a short line; null once the garage beats are done (or outside the solo opening).
        string DropHeld()
        {
            if (!Solo || C.OpeningGarageDone) return null;
            if (!C.OpeningHas(Opening.FrameEquipped)) return "Pick a frame and press EQUIP first.";
            return "Open POWERS and equip your Netsight powers first.";
        }

        void PressEquip()
        {
            if (!Solo || C.OpeningHas(Opening.FrameEquipped)) return;
            C.EquipFirstFrame();
            // F1 feedback: start with empty power slots during onboarding so the player chooses and fits powers into the two open slots.
            // QA U1 (2026-12-07): a pilot who opened POWERS before EQUIP keeps the hand fitted there; EQUIP no longer clears it.
            if (!powersBeforeFrame && C.Save.Hand != null && C.Save.Hand.Length >= 2) { C.Save.Hand[0] = 0; C.Save.Hand[1] = 0; }
            C.MarkOpening(Opening.CalTrace);
            game.SaveCampaignNow();
            game.RefreshGarage(); Restyle();   // QA U1: a hand kept from POWERS counts at once (the gate opens)
            if (game.GarageMech != null) game.GarageMech.Show(C.ToLoadout(), Slot.ArmR, false);
            game.Transmission.Say(KrewSpeaker.SpookyJ, HlGame.OpeningLines.GoodChoice, () => { C.MarkOpening(Opening.EquipSaid); game.SaveCampaignNow(); Restyle(); });
        }

        void OnTab(GarageScreen.Tab t)
        {
            if (!Solo) return;
            if (t == GarageScreen.Tab.Powers && !C.OpeningHas(Opening.FrameEquipped)) powersBeforeFrame = true;
            if (t == GarageScreen.Tab.Powers && C.OpeningHas(Opening.FrameEquipped) && !C.OpeningHas(Opening.PowersMet))
            {
                if (!C.OpeningHas(Opening.CalBlackout) && !C.OpeningHas(Opening.CalDecoy) && C.Save.Hand != null && C.Save.Hand.Length >= 2)
                {
                    C.Save.Hand[0] = 0; C.Save.Hand[1] = 0;
                    C.MarkOpening(Opening.CalTrace);
                    game.SaveCampaignNow();
                    g.RefreshHand();
                }
                game.Transmission.Say(KrewSpeaker.Dz33, HlGame.OpeningLines.Netsight, () => { C.MarkOpening(Opening.PowersMet); game.SaveCampaignNow(); });
            }
            Restyle();
        }

        /// Beat 5: a power clicked in the powers tab is calibrated (0 Blackout, 1 Decoy, 2 Trace on R).
        public void Calibrate(int i)
        {
            if (!Solo || !C.OpeningHas(Opening.FrameEquipped) || C.OpeningGarageDone) return;
            C.MarkOpening(Opening.CalBit(i)); game.SaveCampaignNow();
            if (C.OpeningGarageDone) game.RefreshGarage(); else Restyle();
        }

        void Restyle()
        {
            if (C == null) return;
            bool solo = Solo, framed = !solo || C.OpeningHas(Opening.FrameEquipped), done = !solo || C.OpeningGarageDone;
            // Completing both open power slots in the Powers holo finishes Netsight onboarding without the old top banner.
            if (solo && framed && !done && C.Save.Hand != null)
            {
                var h = C.Save.Hand;
                bool changed = false;
                if (System.Array.IndexOf(h, (byte)NetsightRules.Blackout) >= 0 && !C.OpeningHas(Opening.CalBlackout)) { C.MarkOpening(Opening.CalBlackout); changed = true; }
                if (System.Array.IndexOf(h, (byte)NetsightRules.Decoy) >= 0 && !C.OpeningHas(Opening.CalDecoy)) { C.MarkOpening(Opening.CalDecoy); changed = true; }
                if (h.Length >= 2 && h[0] != 0 && h[1] != 0 && !C.OpeningHas(Opening.CalAll)) { C.MarkOpening(Opening.CalAll); changed = true; }
                if (changed) { game.SaveCampaignNow(); done = C.OpeningGarageDone; }
            }
            calCard.gameObject.SetActive(false);
            if (done) { equip.gameObject.SetActive(false); pulsePowers = false; g.PowersLink.transform.localScale = Vector3.one; return; }   // past the opening: the garage's own rules
            equip.gameObject.SetActive(!framed && g.Current == GarageScreen.Tab.Parts);
            // QA U1: EQUIP takes TO METR0NIKS's place on the parts tab only; on another tab before EQUIP the button stays, and pressing it says what is missing
            g.DropButton.gameObject.SetActive(framed || g.Current != GarageScreen.Tab.Parts);
            g.DropButton.interactable = true;   // cfc7b895: never a dead button; DropBlocker says what is missing
            // kr0 2026-12-02 (176c516e): the Breaker is chosen by default, so it stands on the pad from the start; EQUIP still equips (its fitted parts)
            if (game.GarageMech != null) { game.GarageMech.gameObject.SetActive(true); if (!framed) game.GarageMech.Show(Loadout.Starter(), Slot.ArmR, false); }
            if (g.Rail != null && !framed) g.Rail.gameObject.SetActive(false);   // no mech yet: no parts on the rail, only the FRAME tile
            else if (g.Rail != null) g.Rail.gameObject.SetActive(g.Current == GarageScreen.Tab.Parts);
            g.PowersLink.transform.localScale = Vector3.one;
            pulsePowers = solo && framed && !C.OpeningHas(Opening.PowersMet) && g.Current != GarageScreen.Tab.Powers;
        }

        static string Mark(int bits, int b) => Opening.Has(bits, b) ? "<color=#b0256a>DONE</color>" : "[ ]";

        bool pulsePowers;
        void Update()
        {
            if (pulsePowers && g != null) g.PowersLink.transform.localScale = Vector3.one * (1f + 0.06f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)));
        }
    }
}
