namespace Hardlight.Sim
{
    // GDD-D142 (Proposed, built behind its defaults under kr0's ship-first): every number of the Riot Captain's kit, the Elite walker's
    // riot gun, shock spear, riot lock, spear-spin ram and Riot surge. One named constant each; game metres, seconds, damage before the
    // level's growth and the Elite's x1.4 (Enemy.DmgMul). The values adopted from the exploit-hunter and game-feel plan reviews
    // (2026-11-19) are marked "review". RulesProfile.EliteKit turns the whole kit off (no EliteKit object, the raid hashes as before).
    public static class HlElite
    {
        // ---- riot gun (right forearm): a burst of red bolts at a mech GunMin..GunMax away, in sight, within GunCone of the heading; then a vent
        public const float GunMin = 12f /* review: was 8 */, GunMax = 30f, GunCone = 60f;   // metres, metres, degrees either side of Head
        public const float GunBurst = 1.8f, GunVent = 2.4f;     // seconds of the burst; seconds of the vent after it (the counter window)
        public const int GunShots = 6, GunShotsL1 = 4;          // bolts in a burst; at level 1 (review)
        public const int GunFullFrom = 2;                       // the level the full burst starts at (review)
        public const float BoltDmg = 3f, BoltSpeed = 20f;       // per bolt; m/s, aimed at the mech's chest where it is now
        public const float BoltLife = GunMax / BoltSpeed + 0.5f;
        public const float MuzzleSide = 0.6f, MuzzleUp = 0.6f, MuzzleFwd = 0.8f;   // the muzzle: right of centre (x R), up (x H), ahead (x R)
        public const float GunBarAfterSpear = 1f;               // review: no bolt for this long after its spear hits a mech

        // ---- shock spear (left hand): a tell that tracks then locks, then a straight spear that hits the first mech in its path
        public const float SpearMin = 15f, SpearMax = 30f;      // review: was 10..40
        public const float SpearEvery = 8f, SpearFirst = 4f, SpearRankDelay = 3f;   // seconds between throws (from the throw); the first after it lands, + SpearRankDelay x its rank among live Elites (review)
        public const float SpearTell = 0.6f, SpearLock = 0.2f;  // the wind-up; the aim locks for its last SpearLock
        public const float SpearSpeed = 40f;                    // m/s (0.67 m a tick, under the hit radius: no tunnelling)
        public const float SpearLife = SpearMax / SpearSpeed + 0.5f;
        public const float SpearDmg = 14f /* review: was 18 */, SpearSlam = 8f /* review: was 12 */;   // the hit; more when the shove ends on a wall
        public const float SpearShove = HlTune.WalkerShove, ShoveTime = 0.3f;   // the walker's shove (9.4 m in 0.3 s)
        public const float SpearShoveImmune = 1.5f;             // review: after a wall slam, a mech is not shoved by a spear for this long
        public const float HandSide = 0.6f, HandUp = 0.6f;      // the release point: left of centre (x R), up (x H)

        // ---- riot lock (Fortify): after a hit leaves it at LockAt of its health or less
        public const float LockAt = 0.8f;
        public const float LockTell = 0.6f /* review: was 0.4 */, LockTime = 3f /* review: was 4 */, LockTaken = 0.65f /* review: was 0.6 */;
        public const float LockCd = 14f;                        // from the lock's end, natural or a Blackout's (review)
        public const float LockCdCancelled = 10f;               // review: after a Perfect heavy cancels the tell

        // ---- spear spin: while it tells and charges a ram, light and impact hits from within SpinCone of its front do SpinTaken
        public const float SpinCone = 45f, SpinTaken = 0.5f;

        // ---- Riot surge (Terra Surge): once per life, at SurgeAt of its health or less, with a mech within SurgePullR
        public const float SurgeAt = 0.5f;
        public const int SurgeFrom = 2;                         // review: no surge at level 1
        public const float SurgeTime = 1.2f, SurgePullR = 12f, SurgePull = 4f /* review: was 4.5 */, SurgeTreadsMul = 0.5f /* review */;
        public const float SurgeStop = 3f, SurgeHeight = 6f;    // the pull stops this far out; mechs within this height only
        public const float SurgeR = 8f, SurgeDmgIn = 26f, SurgeDmgOut = 8f, SurgeShove = 4f;   // the slam: centre to edge damage over SurgeR, then a shove out
        public const float SurgeTaken = 0.6f;                   // damage taken while it surges (no stagger, no knock)
        public const float SurgeRearm = 10f;                    // review: a surge a Blackout cancels before its slam may come again this long after
    }
}
