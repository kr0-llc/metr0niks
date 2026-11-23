using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The new campaign's opening (GDD-D181; script https://claude.ai/artifact/P7ksu1cDwyWHa5xPBFDKiF). NEW CAMPAIGN goes dark and Dz33 makes
    // contact; the city map opens with only the Krew's garage open; in the garage Spooky J has the pilot pick a frame and EQUIP it, Dz33 has them
    // calibrate each Netsight power, Dao greets them (30 scrap) on their first visit to his tab; then DROP IN opens the city map with the Undercity
    // next. Every Krew line is a Transmission. Each beat plays once a campaign (CampaignSave.Opening); Tab at the start skips the garage beats.
    // The lines are drafts in kr0's words (the lore writer owns them).
    public sealed partial class HlGame
    {
        public static class OpeningLines
        {
            public const string Contact = "... yo? You there? I'm patching you into the map now. Spooky J is at the garage. Get in your mech, we're going on an Uplink raid.";
            public const string NoMech = "No mech? I got a few spare frames. Pick one and hit EQUIP.";
            public const string GoodChoice = "Good choice. Talk to Dz33 to get your Netsight calibrated.";
            public const string Netsight = "Your AI implant is weak sauce. This is all I got for you. Click each power to calibrate it. Press Tab in your mech to use them.";
            public const string Dao = "[Draft] So you're Spooky's new pilot. Here's 30 scrap for showing up. My stall's still being built, come back later.";
            public const string SkipHint = "TAB · SKIP THE GARAGE INTRO";
        }

        Transmission transmission;
        public Transmission Transmission => transmission != null ? transmission : transmission = Transmission.Create(transform);
        GarageOpening garageOpening;
        float introBlackUntil = -1f; bool introRunning;

        /// The opening is running for this campaign (a solo campaign whose garage beats are not done).
        public bool OpeningActive => Campaign != null && !InCoop && !Campaign.OpeningGarageDone;

        /// The title's NEW CAMPAIGN (and a fresh save from the console): a player's campaign starts with every opening beat to play.
        public void StartNewCampaign()
        {
            NewCampaign();
            Campaign.Save.Opening = 0; Save(Campaign.Save);
            PlayIntro();
        }

        /// Beat 1: dark for a second, Dz33 makes contact, then the city map with only the garage open.
        public void PlayIntro()
        {
            introRunning = true;
            ShowCityMap();
            var t = Transmission; t.Black.color = Color.black; t.Black.raycastTarget = true;
            introBlackUntil = Time.unscaledTime + 1f;
        }

        void IntroTick()
        {
            if (!introRunning || transmission == null) return;
            var k = Keyboard.current;
            if (k != null && k.tabKey.wasPressedThisFrame) { SkipOpeningNow(); return; }
            if (introBlackUntil > 0f && Time.unscaledTime >= introBlackUntil)
            {
                introBlackUntil = -1f;
                transmission.Say(KrewSpeaker.Dz33, OpeningLines.Contact, EndIntro);
            }
        }

        void EndIntro()
        {
            if (!introRunning) return;
            introRunning = false;
            if (Campaign != null) { Campaign.MarkOpening(Opening.Intro); Save(Campaign.Save); }
            if (transmission != null) { transmission.Black.color = new Color(0, 0, 0, 0); transmission.Black.raycastTarget = false; }
            if (Phase == Phase.CityMap) cityMap.Refresh();
        }

        /// Tab at the start (kr0 2026-11-23): skip the first garage visit; the frame is equipped, the powers calibrated, the Undercity opens.
        public void SkipOpeningNow()
        {
            if (Campaign == null) return;
            Campaign.SkipOpening(); Save(Campaign.Save);
            introRunning = false; introBlackUntil = -1f;
            if (transmission != null) { while (transmission.Busy) transmission.Skip(); transmission.Black.color = new Color(0, 0, 0, 0); transmission.Black.raycastTarget = false; }
            if (Phase == Phase.CityMap) cityMap.Refresh(); else if (Phase == Phase.Garage) garage.Refresh();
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

    /// The garage's opening beats (GDD-D181): EQUIP in DROP IN's place until a frame is on, the mech hidden until then, the powers to calibrate,
    /// Dao's greeting and his tab under construction, DROP IN held until the garage beats are done. View and flow only; the rules are Campaign's.
    public sealed class GarageOpening : MonoBehaviour
    {
        HlGame game; GarageScreen g; bool noMechQueued;
        Button equip; RectTransform calCard, daoCard; Text calText;
        public Button EquipButton => equip;
        public RectTransform CalibrateCard => calCard;
        public RectTransform DaoCard => daoCard;

        public static GarageOpening Attach(HlGame game, GarageScreen g)
        {
            var o = g.gameObject.AddComponent<GarageOpening>(); o.game = game; o.g = g; o.Build();
            return o;
        }

        Campaign C => game.Campaign;
        bool Solo => game.Campaign != null && !game.InCoop;

        void Build()
        {
            var root = g.transform.GetChild(0);
            equip = HlUi.Button(root, "EQUIP", new Vector2(GarageScreen.ColX, GarageScreen.DropY), new Vector2(GarageScreen.ColW - 20f, GarageScreen.DropH), PInk.Pink, PressEquip, 64);
            calCard = HlUi.Img(root, "Calibrate", HlUi.Panel, HlUi.Paper, new Vector2(-30, 420), new Vector2(560, 110), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Label(calCard, "CALIBRATE NETSIGHT", 26, HlUi.Ink0, new Vector2(0, 28), new Vector2(520, 34), TextAnchor.MiddleCenter, true);
            calText = HlUi.Label(calCard, "", 20, HlUi.Ink0, new Vector2(0, -18), new Vector2(520, 50), TextAnchor.MiddleCenter);
            daoCard = HlUi.Img(root, "UnderConstruction", HlUi.Panel, HlUi.Paper, new Vector2(GarageScreen.NoteX, GarageScreen.NoteY), new Vector2(GarageScreen.ColW - 40f, 300f), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Label(daoCard, "DAO'S STALL", 40, HlUi.Ink0, new Vector2(0, 80), new Vector2(460, 50), TextAnchor.MiddleCenter, true);
            HlUi.Label(daoCard, "UNDER CONSTRUCTION", 34, PInk.Pink, new Vector2(0, 20), new Vector2(460, 44), TextAnchor.MiddleCenter, true);
            HlUi.Label(daoCard, "Buying and selling with Dao is coming.", 20, HlUi.Ink0, new Vector2(0, -50), new Vector2(460, 60), TextAnchor.MiddleCenter);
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
                game.Transmission.Say(KrewSpeaker.SpookyJ, HlGame.OpeningLines.NoMech, () => { C.MarkOpening(Opening.GarageMet); game.SaveCampaignNow(); });
            }
            Restyle();
        }

        /// What still holds DROP IN in the opening, in a short line; null once the garage beats are done (or outside the solo opening).
        string DropHeld()
        {
            if (!Solo || C.OpeningGarageDone) return null;
            if (!C.OpeningHas(Opening.FrameEquipped)) return "Pick a frame and press EQUIP first.";
            return "Open POWERS and click all three Netsight powers first.";
        }

        void PressEquip()
        {
            if (!Solo || C.OpeningHas(Opening.FrameEquipped)) return;
            C.EquipFirstFrame(); game.SaveCampaignNow();
            game.RefreshGarage();
            if (game.GarageMech != null) game.GarageMech.Show(C.ToLoadout(), Slot.ArmR, false);
            game.Transmission.Say(KrewSpeaker.SpookyJ, HlGame.OpeningLines.GoodChoice, () => { C.MarkOpening(Opening.EquipSaid); game.SaveCampaignNow(); Restyle(); });
        }

        void OnTab(GarageScreen.Tab t)
        {
            if (!Solo) return;
            if (t == GarageScreen.Tab.Powers && C.OpeningHas(Opening.FrameEquipped) && !C.OpeningHas(Opening.PowersMet))
                game.Transmission.Say(KrewSpeaker.Dz33, HlGame.OpeningLines.Netsight, () => { C.MarkOpening(Opening.PowersMet); game.SaveCampaignNow(); });
            if (t == GarageScreen.Tab.NextRaid && !C.OpeningHas(Opening.DaoMet))
                game.Transmission.Say(KrewSpeaker.Dao, HlGame.OpeningLines.Dao, () => { if (C.MeetDao()) game.SaveCampaignNow(); game.RefreshGarage(); });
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
            daoCard.gameObject.SetActive(g.Current == GarageScreen.Tab.NextRaid && solo);   // kr0 2026-11-23: Dao's tab is under construction after his greeting
            if (solo && game.DropOpensMap()) HlUi.SetText(g.DropButton, "DROP IN");
            if (done) { equip.gameObject.SetActive(false); calCard.gameObject.SetActive(false); pulsePowers = false; g.PowersLink.transform.localScale = Vector3.one; return; }   // past the opening: the garage's own rules
            equip.gameObject.SetActive(!framed && g.Current == GarageScreen.Tab.Parts);
            g.DropButton.gameObject.SetActive(framed);
            g.DropButton.interactable = true;   // cfc7b895: never a dead button; DropBlocker says what is missing
            if (game.GarageMech != null) game.GarageMech.gameObject.SetActive(framed);
            if (g.Rail != null && !framed) g.Rail.gameObject.SetActive(false);   // no mech yet: no parts on the rail, only the FRAME tile
            else if (g.Rail != null) g.Rail.gameObject.SetActive(g.Current == GarageScreen.Tab.Parts);
            bool calibrating = solo && framed && !done && g.Current == GarageScreen.Tab.Powers;
            calCard.gameObject.SetActive(calibrating);
            if (calibrating)
            {
                int b = C.OpeningBits;
                calText.text = $"{Mark(b, Opening.CalBlackout)} BLACKOUT (1)    {Mark(b, Opening.CalDecoy)} DECOY (2)    {Mark(b, Opening.CalTrace)} TRACE (R)";
            }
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
