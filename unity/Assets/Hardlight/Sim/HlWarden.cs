namespace Hardlight.Sim
{
    // GDD-D133 (Accepted 2026-11-18): every number of the Warden, the Uplink boss with the switch on (RulesProfile.WardenUplink). One named
    // constant each; the architect's starting values, for the scripted kill-time probe (HardlightWardenMeasure). Game metres and seconds.
    // As built (TDD row): the body is the canon rig's (ASSET-068 warden.rig.json scaled to 22 m to the stack tops, Runtime/EnemyViews/WardenRig.cs):
    // feet on a 22 x 18 m footprint, not D133's 32 x 24; the riders sit on the canon mid-side platforms (the rig's rider sockets), not the front corners.
    // Body frame: +z forward (the eye cluster), +x the Warden's right; heights over its feet's floor.
    public static class HlWarden
    {
        // ---- the body (the rig at 26.3 m per hull width; HardlightWardenTests checks the sockets against WardenRig's numbers)
        public const float Height = 22f;                       // ground to the stack tops
        public const float BellyY = 8.6f;                      // the hull's base over the floor at rest (WardenRest.HullY): a mech walks under it
        public const float HullHalfW = 13f, HullHalfD = 9f;    // the hull's plan, half width and half depth: "under the hull" is inside this rectangle; the front edge is +HullHalfD
        public const float HitY = 12.5f, HitR = 5.5f;          // the hull's hit sphere: centre this high (Enemy.H = 2 HitY), radius HitR x 1.35 (Raid.HitRadius): its bottom clears a mech's muzzle under the belly
        public const float FootX = 10.9f, FootZ = 8.9f;        // the rest foot tips (the rig: 21.8 x 17.8 m)
        public const float LegX = 10.2f, LegZ = 8f;            // a leg's hit body: the lower leg between knee and foot
        public const float LegR = 2.2f, LegH = 10f;            // ... radius (hit sphere x 1.35) and height (centre 5 m up)
        public const float SeatX = 10.52f, SeatY = 14.8f, SeatZ = -0.26f;   // the rider sockets (rider_platform_r/l, mid-side on the wing tips), feet height
        public const float PlatY = 12.8f, PlatR = 2.2f, PlatH = 2f;         // a platform's hit body, under the rider's feet
        public const float CollapseDrop = 8.3f;                // the hull's drop when it collapses (WardenGait: base from 8.6 to 0.3 m)

        // ---- arrival (GDD-D116 staging): the marker this far from the terminal, away from the activator, this far from every mech; the landing stomp
        public const float LandFrom = 30f, LandMechClear = 20f;
        public const float LandStompR = 16f, LandStompDmg = 18f;

        // ---- health: base x the level's walker growth x the Juggernaut's ease (HlRoster.BossEase, x0.5 / 0.9 / 1.19 / 1.36 / 1.53 at levels 1 to 5): at alert 2 (the Foundry Uplink, GDD-D187) hull 2,700, legs 918, platforms 405
        // As tuned (second probe pass 2026-11-18: hull 4600 -> 3900, legs 1900 -> 1550; level-1 pair, parts about 98 s vs hull only about 136 s; solo parts 180 to 315 s, hull only about 274 s). First pass (W1 probe; D133's start was 1400 / 300 / 240): a level-1 pair breaking the parts kills in about 100 s, a pair shooting
        // only the hull (both riders up: x0.25 with the light gun) in about 170 s; the legs carry the fight, the collapse (x2, armour ignored) ends it.
        public const float HullHp = 3000f, LegHp = 1020f, PlatHp = 450f;   // GDD-D187 retune for the Foundry Uplink (alert 2: 2,700 / 918 / 405; the plan's LegHp 850 +20% after the probe: tuning-runs/2026-11-23-foundry-warden.md); was 3900 / 1550 / 600
        public const float RiderHullMul = 0.5f;                // the hull takes half while any rider rides (light guns do half again: the armour, HlTune.WalkerMinigun)

        // ---- walking
        public const float Speed = 1.5f;                       // m/s
        public const float TurnDeg = 25f, Turn = TurnDeg * 3.14159265f / 180f;   // degrees and radians a second
        public const float WalkNear = 21f;                     // it stops walking when the nearest mech is this close to its centre (front edge + the claws' reach): it turns to face it
        public const float DiscInset = 14f;                    // its centre stays this far inside the Uplink's clear disc (Raid.ZoneFull), so its feet stay in
        public const float StepEvery = 3f;                     // metres walked between footfalls: each planted foot breaks props within StepR
        public const float StepR = 2.5f, StepStruct = 300f, PropMaxH = 6f;   // a prop: a standing chunk no taller than PropMaxH at the foot's floor

        // ---- the riders: two rooftop snipers (the level's sniper health), seated; GDD-D118 body lock as the sniper's
        public const float RiderGap = 1.5f;                    // seconds at least between two rider shots (they fire in turn)
        public const float RiderFirst = 2f;                    // the first rider shot no sooner than this after the landing

        // ---- the barrage, from the stacks
        public const float BarrageEvery = 9f, BarrageEveryHalf = 7f, BarrageFirst = 4f;
        public const float BarrageLo = 18f, BarrageHi = 70f;   // the nearest mech this far from its centre (floor plan); ties by the lower pilot
        public const int Shells = 4;
        public const float ShellGap = 6f;                      // metres between shells along the aim, centred where the mech stood at the call
        public const float ShellRing = 2f, ShellStagger = 0.15f;   // a shell's ring shows this long before its impact; impacts this far apart
        public const float ShellR = 4f, ShellDmg = 20f, ShellEnemyDmg = 40f;   // within ShellR: ShellDmg (x the level's damage) to mechs, ShellEnemyDmg to enemies; the city is chipped as by a mortar
        public const float BarrageRetry = 0.5f;                // no mech in range: look again this soon

        // ---- the claws (under the front)
        public const float ClawLo = 4f, ClawHi = 12f;          // a grounded mech this far beyond the hull's front edge
        public const float ClawHalfDeg = 50f, ClawTan2 = 1.4202766f;   // ... within 50 degrees of the heading (tan^2 of 50 degrees, so no trig in the rule)
        public const float ClawTell = 0.8f, ClawDmg = 18f, ClawShove = 14f, ClawEvery = 5f, ClawFirst = 2f;

        // ---- below half health: the stomp under the hull and the belly ticks
        public const float Phase2 = 0.5f;
        public const float StompR = 13f, StompTell = 1f, StompDmg = 25f, StompEvery = 6f;
        public const float HatchEvery = 15f, HatchTell = 1f, HatchFirst = 3f;
        public const int HatchTicks = 4, HatchTicksMax = 6;    // 4, one more every second level (levels 3 and 5), at most 6
        public static int HatchCount(int level) => System.Math.Min(HatchTicksMax, HatchTicks + (level - 1) / 2);

        // ---- legs, stagger and the collapse
        public const float LegStagger = 2.5f;                  // a leg break staggers it (its timers pause, its eye opens)
        public const float LegSlow = 0.2f;                     // each broken leg takes 20% off its walk
        public const float CollapseTime = 1.2f;                // four legs: the footprint shades red this long while the hull comes down
        public const float CollapseMechDmg = 30f, CollapseEnemyDmg = 400f;   // under the hull when it lands
        public const float CollapseHullCut = 0.25f;            // it takes 25% of its full hull health
        public const float WeakMul = 2f;                       // the eye: double, armour ignored, while staggered and for good once collapsed (HlRoster.BossWeakMul)

        // ---- rewards
        public const float KillBw = 40f, PartBw = 9f;          // Bandwidth on the kill; for each leg or platform broken
        public const float ScrapMul = 1.25f;                   // x the Juggernaut's scrap

        // ---- view hooks (pose weights; no rule reads them)
        public const float StrikeShow = 0.4f, StompShow = 0.4f;
    }
}
