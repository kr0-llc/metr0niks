using System;

namespace Metr0niks.Core
{
    // The new campaign's opening (kr0 2026-11-23, script https://claude.ai/artifact/P7ksu1cDwyWHa5xPBFDKiF, GDD-D181): a bit per beat, kept in
    // CampaignSave.Opening so each beat plays once a campaign and CONTINUE never replays it. A fresh player campaign starts at 0 (HlGame.NewCampaign);
    // a save from before the opening, and CampaignSave.NewCampaign itself (tests, dev, co-op stand-ins), start with every beat done.
    public static class Opening
    {
        public const int Intro = 1;           // beat 1: Dz33's first transmission, then the city map with only the Krew's garage open
        public const int GarageMet = 2;       // beat 3: Spooky J's "No mech?" on the first garage visit
        public const int FrameEquipped = 4;   // beat 3: the pilot picked a frame and pressed EQUIP (every default part is fitted)
        public const int EquipSaid = 8;       // beat 4: Spooky J's "Good choice", pointing at Dz33
        public const int PowersMet = 16;      // beat 5: Dz33's line on the first visit to the powers tab
        public const int CalBlackout = 32, CalDecoy = 64, CalTrace = 128;   // beat 5: each power clicked (calibrated)
        public const int DaoMet = 256;        // beat 6: Dao's greeting and the scrap he gives
        public const int Trained = 512;       // GDD-D213, GDD-D249: First Light's training beats done (the HOLD E beat ended): later runs play the plain Liberation
        public const int CalAll = CalBlackout | CalDecoy | CalTrace;
        public const int All = Intro | GarageMet | FrameEquipped | EquipSaid | PowersMet | CalAll | DaoMet | Trained;
        /// Beat 6: Dao gives this much scrap on the first visit to his tab, once a campaign.
        public const int DaoGift = 30;

        /// The opening's garage beats (frame and powers) are done: DROP IN goes live and the Undercity opens on the city map.
        public static bool GarageDone(int bits) => (bits & (FrameEquipped | CalAll)) == (FrameEquipped | CalAll);
        public static bool Has(int bits, int b) => (bits & b) == b;
        /// The calibration bit of a power slot shown in the opening: 0 Blackout, 1 Decoy, 2 Trace.
        public static int CalBit(int i) => i == 0 ? CalBlackout : i == 1 ? CalDecoy : i == 2 ? CalTrace : 0;
        /// GDD-D213 (4): First Light trains: a solo pilot's op 1, step 0 (the Liberation), never on a Sweep, until the Trained bit is set.
        public static bool Trains(int bits, bool solo, int opId, int step, bool sweep) => solo && opId == 1 && step == 0 && !sweep && !Has(bits, Trained);
        /// GDD-D249: every beat done (the garage beats and First Light's training): CO-OP opens. A NEW CAMPAIGN's pilot reaches it only by playing them.
        public static bool Done(int bits) => GarageDone(bits) && Has(bits, Trained);
        /// GDD-D249: no player path skips the opening any more (Tab at the start is gone). Tests and the QA campaign run still jump past the
        /// garage beats with it: the frame is equipped and the powers calibrated; Dao's greeting stays for his first visit.
        public const int SkipBits = Intro | GarageMet | FrameEquipped | EquipSaid | PowersMet | CalAll;
        /// QA-5 (2026-11-30): the dev console's `freshsave` campaign: the opening's beats done (it goes straight to the garage), but not Trained,
        /// so First Light trains as after the title's NEW CAMPAIGN. CampaignSave.NewCampaign keeps All (tests and co-op stand-ins play the plain Liberation).
        public const int ConsoleFresh = All & ~Trained;
    }
}
