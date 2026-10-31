namespace Metr0niks.Sim
{
    // Every number the rules use, copied from tests/reference-sim/sim.js (MetroSim.T) for the slice this
    // prototype covers. One instance per match, so a test or sweep can change a copy without touching the defaults.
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
    }
}
