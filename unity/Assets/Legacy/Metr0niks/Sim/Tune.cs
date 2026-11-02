using Metr0niks.Core;

namespace Metr0niks.Sim
{
    // Every number the rules use, copied from tests/reference-sim/sim.js (MetroSim.T) for the slice this
    // prototype covers. One instance per match, so a test or sweep can change a copy without touching the defaults.
    public sealed class ZoneThreat { public EnemyKind Enemy, Take; public int N, Give; public int[] Waves; }

    public sealed class Tune
    {
        // player
        public float Armor = 100, Speed = 4.4f, Accel = 26, Friction = 9, LegTurn = 7, TorsoTurn = 11, Radius = .42f, Height = 1.6f;
        public float DashSpeed = 12, DashTime = .15f, DashCooldown = 1.3f, DashHeat = 10;

        // minigun (arm R)
        public float GunRate = 11, GunDmg = 4, GunSpeed = 28, GunSpread = .045f, GunHeat = 3.2f, GunLife = .7f;

        // heat
        public float HeatDrain = 20, HeatLockout = 3;

        // ATB, timing ring and pile-bunker (arm L)
        public float AtbFill = 6;
        public float RingDuration = 1, RingStart = 72, RingTarget = 30, RingPerfect = .05f, RingGood = .18f;
        public float PileDmg = 45, PileHeat = 28, PileReach = 1.4f, PileCone = .55f, PileRetract = 1.5f, PileRetractTurn = .5f;
        public float PileVoxDmg = 30, PileLaunchDmg = 26, PileExt = .12f;
        public float MultPerfect = 2, MultGood = 1, MultMiss = .5f;
        public float KnockPerfect = 3, KnockGood = 1;

        // mortar (shoulder, Q)
        public float MortarEvery = 7, MortarMinR = 4, MortarMaxR = 14, MortarFlight = 1.1f, MortarDmg = 30, MortarRadius = 1.7f, MortarVoxDmg = 40, MortarHeat = 18, MortarSpread = .8f;
        public int MortarShells = 2;

        // patrol bot
        public float BotHp = 60, BotSpeed = 2.4f, BotRadius = .45f, BotHeight = 1.05f, BotSight = 10, BotRange = 6.5f, BotFireEvery = 1.25f, BotShotSpeed = 8.5f, BotShotDmg = 7, BotTurretTurn = 4, DropHeight = 9;
        public int BotScrapMin = 3, BotScrapMax = 5;

        // heavy loader
        public float LoaderHp = 160, LoaderSpeed = 1.3f, LoaderRadius = .6f, LoaderHeight = 1.3f, LoaderSight = 10, LoaderPatrol = .7f, LoaderEngage = 2.2f;
        public float LoaderTell = .5f, LoaderCharge = 1, LoaderChargeSpeed = 5, LoaderDmg = 22, LoaderShove = 1.5f, LoaderRecover = .8f, LoaderCooldown = 1.5f, LoaderVoxDmg = 40, LoaderMinigunMult = .5f;
        public int LoaderScrapMin = 8, LoaderScrapMax = 10;

        // bounty sniper (boss)
        public float SniperHp = 180, SniperRadius = .4f, SniperHeight = 1, SniperDmg = 18, SniperFireEvery = 2.2f, SniperTell = .6f, SniperShotSpeed = 9, SniperSight = 15;
        public float SniperJumpMin = 6, SniperJumpMax = 9, SniperJumpRange = 10, SniperJumpTime = .9f, SniperJumpArc = 2.2f, SniperFallDmg = 60, SniperFallMin = 1.5f, SniperStun = 2, PerchMin = 8;
        public int SniperScrap = 12;

        // Scuttler (zone 1): a pack of four runs at a mech, flashes, blows up
        public float ScuttlerHp = 18, ScuttlerSpeed = 5, ScuttlerRadius = .3f, ScuttlerHeight = .55f, ScuttlerSight = 12, ScuttlerSpread = 1.2f, ScuttlerTrigger = 1.2f, ScuttlerFlash = .4f;
        public float ScuttlerBlast = 1.5f, ScuttlerDmg = 10, ScuttlerHole = 1000, ScuttlerTurn = 10, ScuttlerLos = .4f;
        public int ScuttlerPack = 4, ScuttlerScrapMin = 1, ScuttlerScrapMax = 1;

        // Bulwark (zone 2): a loader with a riot shield
        public float BulwarkHp = 220, BulwarkSpeed = 1.6f, BulwarkRadius = .6f, BulwarkHeight = 1.4f, BulwarkSight = 10, BulwarkTurn = 1.2f, BulwarkArc = 60;
        public float BulwarkBash = 3, BulwarkBashDmg = 15, BulwarkShove = 2, BulwarkBashEvery = 2, BulwarkBroken = 5, BulwarkPatrol = .7f, BulwarkLos = .8f;
        public int BulwarkScrapMin = 10, BulwarkScrapMax = 12;

        // Zone threats (GDD-D40): Unity has no zones, so both count as open. `N` slots of `Take` per listed wave become `Give` of `Enemy`.
        public ZoneThreat[] ZoneThreats =
        {
            new ZoneThreat { Enemy = EnemyKind.Pack, Take = EnemyKind.Bot, N = 2, Give = 1, Waves = new[] { 2, 4, 5 } },
            new ZoneThreat { Enemy = EnemyKind.Bulwark, Take = EnemyKind.Loader, N = 1, Give = 1, Waves = new[] { 4, 5 } },   // one constant: waves 4 and 5 (kr0, 2026-10-31)
        };
        // queue drop order, lower first (GDD Wave pacing): boss, loader and Bulwark, bot, pack
        public static int DropRank(EnemyKind k) => k == EnemyKind.Sniper ? 0 : k == EnemyKind.Loader || k == EnemyKind.Bulwark ? 1 : k == EnemyKind.Bot ? 3 : k == EnemyKind.Pack ? 4 : 0;

        // waves: bots, loaders, snipers per wave
        public int[][] Waves = { new[] { 3, 0, 0 }, new[] { 4, 1, 0 }, new[] { 4, 0, 1 }, new[] { 6, 2, 0 }, new[] { 5, 1, 1 } };
        public float WaveStagger = .8f, WaveBreather = 3, WaveExit = 1.4f, Intro = 1.5f;

        // pods
        public int PodsPerWave = 1;
        public float PodExtra = .4f, PodWindowMin = 1.5f, PodWindowMax = 6, PodMinDist = 4, PodCountdown = 3, PodDropHeight = 9, PodFall = 30, PodTouch = .7f, PodHeal = .4f;
        public float OverclockMult = 2, OverclockTime = 15, OverclockOdds = .3f;

        // combo, stagger, credit, multi-kill
        public int ComboMax = 4;
        public float ComboStep = .1f, ComboDecay = 16, ComboAtbAt4 = .25f;
        public float StaggerTime = 1, StaggerTaken = .5f;
        public float CreditWindow = 3, MultiKillWindow = 1.5f, Demolition = .15f;

        // voxels and collapse
        public float Structural = .5f, ScrapMagnet = 3;
        public float CollapseWarn = .9f, Gravity = 22, CollapseBotDmg = 80, CollapsePlayerDmg = 40, RubbleKeep = .38f;
        public int CollapseScrapMin = 2, CollapseScrapMax = 4;
        public int ChunkSize = 4;
        public float ChunkBreakAt = .8f;

        public Tune Clone() => (Tune)MemberwiseClone();

        // The numbers this tune shares with the other prototypes, as a Core profile (everything else keeps Core's defaults).
        public RulesProfile ToRules() => RulesProfile.Default.With(r =>
        {
            r.AtbFill = AtbFill; r.OverclockMul = OverclockMult; r.HeatLockout = HeatLockout;
            r.ComboMax = ComboMax; r.ComboDecay = ComboDecay; r.ComboStep = ComboStep; r.ComboAtbAt4 = ComboAtbAt4;
        });
    }
}
