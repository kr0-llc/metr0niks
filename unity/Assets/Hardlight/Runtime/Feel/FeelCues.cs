using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    public enum Sfx : byte
    {
        None, Minigun, Impact, Ping, Kill, DroneZap, Land, Tell, Charge, Whoosh, Crunch, Clang, MechDown,
        Perfect, Good, Miss, RingHum, Denied, Combo, Overheat, Cooled, Dash, Jet, Crack, Crumble, Creak, Boom,
        Scrap, WaveHorn, WaveClear, Mark, Extract, Lost, DroneCharge, Repair,
        // M3 juice: appended so the earlier indices never move
        BrownoutCast, MarkCast, MarkHum, BwTick, PowerBuzz, NetIn, NetOut, UiClick, UiConfirm, UiHover, PodTake,
        // pod markers: the warning tick and the fizzle of a pod lost at the prompt
        PodWarn, PodLost,
        // juice pass 2: the jet-flare air dash, a blinded enemy static, a far siren in the city bed
        AirDash, BlackoutZap, FarSiren,
        // Netsight hand: the casts of Ping, Decoy and Supply (appended so the earlier indices never move)
        PingCast, DecoyCast, SupplyCast,
        // Pack A items (plan A2): appended so the earlier indices never move
        RailShot, PlasmaBeam, MortarLaunch, MortarBoom, VentBlast, WinchFire, WinchTear, NaniteTick, CratePick,
        // the roster (GDD-D66): rooftop sniper, tick drone, Bulwark, boss; appended so the earlier indices never move
        SniperLaser, SniperLock, SniperCrack, TickLatch, TickShake, ShieldBlock, ShieldBreak, ShieldUp, BulwarkBash,
        BossPhase, BossRoar, BossSlamTell, BossSlam, BossWeak, BossDown,
        // kr0's first play: the tick's fuse and blast, the sniper's leap and landing; appended so the earlier indices never move
        TickBeep, TickBoom, SniperLeap, SniperLand,
        // Blackout feel (GDD-D76): a power-down groan, the falling drone's whine (it ends in silence), a reboot blip, the boss's low 'resisted' note
        OffDown, FallWhine, Reboot, BossResist,
        // Readable threats (workstream B): the walker's ram wind-up, the Bulwark's bash wind-up, the sniper's laser going dark; appended so the earlier indices never move
        RamWindup, BashWind, SniperDrop,
        // first-raid tips (workstream C1): the soft chime when a tip card appears; appended so the earlier indices never move
        TipChime,
        // the extraction point (workstream D, GDD-D101): the beacon lighting, the hold ticks and a let-go, the activation thud into the boss sting,
        // the charge starting, the charge drone (a loop; HlFeel drives its pitch), the stutter when nobody holds the zone, the 100% chord; appended so the earlier indices never move
        BeaconUp, HoldTick, HoldLost, ActivateThud, ChargeUp, ChargeDrone, ChargeStutter, ChargeChord,
        // co-op revive and Tandem (workstream G, GDD-D98): the two-pilot chord, the reboot of a revived mech, the short-wallet blip; appended so the earlier indices never move
        Tandem, ReviveUp, ReviveShort,
        // the uplink hold juice (kr0 2026-11-13): the rising hold tone (a loop HlFeel pitches with the fill), the lock-in click and chime, the comms radio click; appended so the earlier indices never move
        HoldTone, UplinkLock, CommsClick,
        // the Overclock pod (GDD-D107, kr0 2026-11-13): a rising power-up at the pickup, a soft power-down when it ends; appended so the earlier indices never move
        PowerUp, PowerDown,
        // the Juggernaut's drone grab and throw (GDD-D111, kr0 2026-11-14): the hand closing, the warning tone that locks with the ring, the release,
        // the burst, the hydraulic hiss of a broken grip, the boss-arrives stinger; synthesised like the rest, appended so the earlier indices never move
        GrabServo, ThrowWarn, ThrowWhoosh, LobBoom, GripHiss, BossSting,
        // the Juggernaut event, round 2 (GDD-D116, D119, D128): the 8 s rising drone of the incoming boss, the smash's warning tone, the blow, the shockwave rolling out,
        // the ricochet spray's zing; synthesised, lazy, appended so the earlier indices never move
        IncomingDrone, SmashWarn, SmashBlow, WaveRoll, SprayZing,
        // the Warden, the Uplink boss (GDD-D133, W3) and the Juggernaut's road smash (GDD-D134): the shells' falling whistle, the claw's hydraulic wind-up and its
        // snap, the stomp's groan, a leg snapping, the hull's groan coming down, the deck smash's warning, a footfall; synthesised, lazy, appended so the earlier indices never move
        ShellWhistle, ClawWind, ClawSnap, StompWarn, LegSnap, HullGroan, DeckWarn, WardenStep,
        // Dao pays for propaganda (GDD-D135): the paper rip of a torn State board; synthesised, lazy, appended so the earlier indices never move
        PropRip,
        // Smarter mobs (GDD-D146, workstream juice 2026-11-19): the police walker's sprint, a rising engine that spans the 0.7 s tell and the run; synthesised, lazy,
        // appended so the earlier indices never move. One slot of the RateGate's 128 is left after it.
        SprintRev,
    }

    public enum Burst : byte { None, Chips, Sparks, Kill, Shards, Dust, DustRing, Muzzle, RedFlare, Steam, Jet, RedCharge }

    // What the feel layer does for one sim event. Durations are in seconds, trauma is 0..1 (shake is trauma squared).
    public struct Cue
    {
        public Sfx Sound; public float Volume, Pitch;
        public Burst Burst; public int Count;
        public float Trauma;         // added camera trauma (scaled by distance for world events)
        public float HitStop;        // seconds the struck views hold still (faked in the client; the sim runs on)
        public float Punch;          // FOV punch in degrees (negative zooms in)
        public float Flash;          // 0..1 one-shot overlay (impact frame or damage edge)
        public bool World;           // positioned at the event point; trauma falls off with distance
        public float Gap;            // the same sound plays at most once per Gap seconds
        public Sfx Stop;             // a sound still running that this cue cuts (a cancelled sniper tell cuts its laser tone); None for most
    }

    // The event-to-cue map: proportional by design. Trivial events are quiet; the Perfect, a landing span and a
    // dead mech are the loud ones. Pure: no engine calls, so EditMode tests read it directly.
    public static class FeelCues
    {
        public static Cue For(in HlEvent e)
        {
            // Smarter mobs (GDD-D145, D146, D147): their sound and looks are MobAiFx's, placed at the machine that makes them (the generic Where would put them at the
            // local mech's feet), so the table is silent for them. The call's roar (BossTell B 6) and the drones' landing (BossCall X2 1) keep the roster's roar out too.
            if (MobCues.Owns(e)) return default;
            // The Foundry hazards (slice 8): the pools, the chimney, a slag pulse on a mech (MechHit B 8, no flash per pulse) and on an enemy (EnemyHit B -2, no click) are HazardFx's.
            if (HazardCues.Owns(e)) return default;
            switch (e.Type)
            {
                case HlEv.Shot:
                    if (e.V >= 2f) return ItemCues.Shot(e);       // plasma (V 2) and rail (V 3); the shotgun is V 1
                    return new Cue { Sound = Sfx.Minigun, Volume = 0.32f, Pitch = 1f, Burst = e.B == 2 ? Burst.Chips : e.B == 1 ? Burst.Sparks : Burst.None, Count = e.B == 2 ? 3 : 4, Trauma = 0.012f, World = true, Gap = 0.045f };
                case HlEv.EnemyHit:
                    return new Cue { Sound = Sfx.Impact, Volume = 0.22f, Pitch = 1.1f, World = true, Gap = 0.06f };
                case HlEv.EnemyKilled:
                    return new Cue { Sound = Sfx.Kill, Volume = 0.8f, Pitch = RosterCues.Big(e.B) ? 0.8f : 1.1f, Burst = Burst.Kill, Count = RosterCues.Big(e.B) ? 34 : 22, Trauma = 0.22f, World = true };
                case HlEv.EnemyShot:
                    return new Cue { Sound = Sfx.DroneZap, Volume = 0.35f, Pitch = 1f, Burst = Burst.RedFlare, Count = 1, World = true, Gap = 0.05f };
                case HlEv.EnemyLanded:
                    return new Cue { Sound = Sfx.Land, Volume = 0.55f, Pitch = 0.9f, Burst = Burst.DustRing, Count = 16, Trauma = 0.12f, World = true, Gap = 0.06f };   // Gap: a wave-5 group landing in one tick is one thud, not six (D120)
                case HlEv.WalkerTell:
                    return new Cue { Sound = Sfx.RamWindup, Volume = TellLoud.Ram, Pitch = 1f, Trauma = 0.05f, World = true };
                case HlEv.WalkerCharge:
                    return new Cue { Sound = Sfx.Charge, Volume = 0.55f, Pitch = 1f, Burst = Burst.Dust, Count = 6, World = true };
                case HlEv.Knock:
                    return new Cue { Sound = Sfx.Whoosh, Volume = 0.6f, Pitch = 0.8f, World = true };
                case HlEv.KnockImpact:
                    return new Cue { Sound = Sfx.Crunch, Volume = 0.9f, Pitch = 0.9f, Burst = Burst.Shards, Count = 26, Trauma = 0.38f, HitStop = 0.05f, World = true };
                case HlEv.MechHit:
                    {
                        var hit = new Cue { Sound = Sfx.Clang, Volume = 0.5f + Clamp01(e.V / 30f) * 0.4f, Pitch = 1f, Trauma = 0.1f + Clamp01(e.V / 30f) * 0.25f, Flash = 0.25f + Clamp01(e.V / 30f) * 0.35f, Gap = 0.08f };
                        if (e.B == 7) { hit.Trauma += ShoulderCue.ShoveTrauma; hit.Punch = ShoulderCue.ShovePunch; hit.Flash += ShoulderCue.ShoveFlash; hit.Pitch = 0.85f; }   // GDD-D147 (7): bashed, the lens kicks wide as the mech is thrown
                        return hit;
                    }
                case HlEv.MechDead:
                    return new Cue { Sound = Sfx.MechDown, Volume = 1f, Pitch = 1f, Burst = Burst.Kill, Count = 60, Trauma = 0.8f, Flash = 0.6f };
                case HlEv.Heavy:
                    switch (e.G)
                    {
                        case Grade.Perfect: return new Cue { Sound = Sfx.Perfect, Volume = 1f, Pitch = 1f, Burst = Burst.Shards, Count = 30, Trauma = 0.55f, HitStop = 0.08f, Punch = -6f, Flash = 1f, World = true };
                        case Grade.Good: return new Cue { Sound = Sfx.Good, Volume = 0.8f, Pitch = 1f, Burst = Burst.Shards, Count = 14, Trauma = 0.3f, HitStop = 0.04f, Punch = -3f, World = true };
                        default: return new Cue { Sound = Sfx.Miss, Volume = 0.55f, Pitch = 1f, Burst = Burst.Dust, Count = 5, Trauma = 0.08f, World = true };
                    }
                // event-coverage audit 2026-12-07: the buster's blast (it emits no Heavy), the Juggernaut's block, the grown zone, the extraction trickle (BlastCues)
                case HlEv.BusterBlast: return BlastCues.Buster(e);
                case HlEv.BossBlockTell: return BlastCues.BlockTell(e);
                case HlEv.BossBlockUp: return BlastCues.BlockUp(e);
                case HlEv.ZoneGrown: return BlastCues.ZoneGrown;
                case HlEv.TrickleStep: return BlastCues.TrickleStep;
                // the Uplink ending (GDD-D265, juice run 2026-12-07): the secure payoff, the hold's climbing tick, the countdown's first beat (ExtractCues)
                case HlEv.SurgeSlam: return AuditCues.SurgeSlam(e);       // audit pass 2: the Elite's slam and spear, the dropped block, the locked segment (AuditCues)
                case HlEv.SpearThrow: return AuditCues.SpearThrow;
                case HlEv.BossBlockDrop: return AuditCues.BlockDrop(e);
                case HlEv.LibSegment: return AuditCues.LibSegment(e);
                case HlEv.UplinkSecure: return ExtractCues.Secure;
                case HlEv.ExtractHold: return ExtractCues.Hold(e);
                case HlEv.ExtractCountdown: return ExtractCues.CountdownStart;
                case HlEv.RingStart: return new Cue { Sound = Sfx.RingHum, Volume = 0.3f, Pitch = 1f };
                case HlEv.DashDenied: case HlEv.JetDenied: return new Cue { Sound = Sfx.Denied, Volume = 0.35f, Pitch = e.Type == HlEv.JetDenied ? 1.2f : 0.9f, Gap = 0.2f };
                case HlEv.HeavyDenied: return new Cue { Sound = Sfx.Denied, Volume = 0.4f, Pitch = 1f, Gap = 0.2f };
                case HlEv.Combo: return new Cue { Sound = Sfx.Combo, Volume = 0.5f, Pitch = 1f + 0.12f * (e.B - 2) };
                case HlEv.Overheat: return new Cue { Sound = Sfx.Overheat, Volume = 0.75f, Pitch = 0.9f, Burst = Burst.Steam, Count = 30, Trauma = 0.16f, Punch = 2.5f };   // kr0 report 8adc17c1: the lock kicks the lens and blows a big vent (OverheatFeel keeps it venting)
                case HlEv.Cooled: return new Cue { Sound = Sfx.Cooled, Volume = 0.45f, Pitch = 1.1f, Burst = Burst.Steam, Count = 6 };   // kr0 report 8adc17c1: a last breath of steam as the guns unlock
                // B = 1 is the air dash (kr0 2026-11-02): a higher, hissing jet flare instead of the ground dash thud, a bigger lens kick, a plume instead of dust
                case HlEv.Dash:
                    return e.B == 1 ? new Cue { Sound = Sfx.AirDash, Volume = 0.6f, Pitch = 1.25f, Burst = Burst.Jet, Count = 18, Trauma = 0.06f, Punch = 4.5f }
                                    : new Cue { Sound = Sfx.Dash, Volume = 0.5f, Pitch = 1f, Burst = Burst.Dust, Count = 10, Punch = 3f };
                case HlEv.Jet: return new Cue { Sound = Sfx.Jet, Volume = 0.55f, Pitch = 1f, Burst = Burst.Jet, Count = 12, Trauma = 0.05f };
                case HlEv.LedgeVault: return new Cue { Sound = Sfx.Jet, Volume = 0.3f, Pitch = 1.35f, Burst = Burst.Jet, Count = 6, Trauma = 0.02f };   // GDD-D284: a short thruster hop onto a ledge
                case HlEv.Landed: return new Cue { Sound = Sfx.Land, Volume = 0.35f + Clamp01(e.V / 25f) * 0.5f, Pitch = 1f, Burst = Burst.DustRing, Count = 10 + (int)(Clamp01(e.V / 25f) * 14), Trauma = Clamp01(e.V / 25f) * 0.3f };
                case HlEv.ChunkDamaged: return new Cue { Sound = Sfx.Crack, Volume = 0.25f, Pitch = 1.3f, World = true, Gap = 0.09f };
                case HlEv.ChunkStage: return new Cue { Sound = Sfx.Crack, Volume = 0.75f, Pitch = 0.85f, Burst = Burst.Shards, Count = 12, Trauma = 0.14f, World = true };
                case HlEv.ChunkBroken: return new Cue { Sound = Sfx.Crumble, Volume = 0.9f, Pitch = 1f, Burst = Burst.Shards, Count = 40, Trauma = 0.32f, World = true };
                // the creak's onset; CreakFx carries the rest of the warning (rumble, cracks, groan, snap). Gap: a whole building
                // letting go creaks once, not twenty times over
                case HlEv.ChunkCreak: return new Cue { Sound = Sfx.Creak, Volume = 0.8f, Pitch = e.B == (int)ChunkKind.Span ? 0.75f : 1f, Burst = Burst.Dust, Count = 18, Trauma = 0.1f, World = true, Gap = CreakGap };
                case HlEv.ChunkFall: return new Cue { Sound = Sfx.Whoosh, Volume = 0.6f, Pitch = 0.6f, Burst = Burst.Dust, Count = 14, World = true };
                case HlEv.ChunkLanded: return new Cue { Sound = Sfx.Boom, Volume = 1f, Pitch = e.B == (int)ChunkKind.Span ? 0.7f : 1f, Burst = Burst.DustRing, Count = 46, Trauma = 0.35f + Clamp01(e.V / 20f) * 0.35f, World = true };
                case HlEv.ScrapDropped: return new Cue { Sound = Sfx.Scrap, Volume = 0.2f, Pitch = 0.8f, World = true, Gap = 0.1f };
                case HlEv.ScrapCollected: return new Cue { Sound = Sfx.Scrap, Volume = 0.35f, Pitch = 1f, Gap = 0.03f };
                case HlEv.WaveStart: return new Cue { Sound = Sfx.WaveHorn, Volume = 0.55f, Pitch = 1f };
                case HlEv.WaveCleared: return new Cue { Sound = Sfx.WaveClear, Volume = 0.6f, Pitch = 1f };
                // GDD-D209: an Uplink raid has no WaveStart: the horn moves to the splice responses (ResponseFeel); the cancel at the activation is silent
                case HlEv.SpliceResponse: case HlEv.ResponseCancelled: return ResponseFeel.For(e);
                case HlEv.Marked: return new Cue { Sound = Sfx.Mark, Volume = 0.35f, Pitch = 1f, Gap = 0.25f };
                case HlEv.Extracted: return new Cue { Sound = Sfx.Extract, Volume = 0.8f, Pitch = 1f, Burst = Burst.Sparks, Count = 40, Trauma = 0.2f, Punch = -5f, Flash = 0.4f };
                case HlEv.DroneTell: return new Cue { Sound = Sfx.DroneCharge, Volume = 0.55f, Pitch = 1f, Burst = Burst.RedCharge, Count = 1, World = true, Gap = 0.08f };
                // Overclock (GDD-D107): the loud pickup is the taker's (the word, the tint and the punch are HlOverclockFx's); the end is a soft blip
                case HlEv.Overclock: return new Cue { Sound = Sfx.PowerUp, Volume = OverclockFeel.PickupVolume, Pitch = 1f, Trauma = OverclockFeel.Trauma, World = true };
                case HlEv.OverclockEnd: return new Cue { Sound = Sfx.PowerDown, Volume = OverclockFeel.EndVolume, Pitch = 1f, World = true };
                case HlEv.Repaired: return new Cue { Sound = Sfx.Repair, Volume = 0.6f, Pitch = 1f, Flash = 0.5f };
                // M3: a cast is a deliberate act, so it gets a sting, a nudge and a small punch; a denial is a short buzz
                case HlEv.PowerCast: return new Cue { Sound = e.B == 1 ? Sfx.BrownoutCast : e.B == 3 ? Sfx.PingCast : e.B == 4 ? Sfx.DecoyCast : e.B == 5 ? Sfx.SupplyCast : Sfx.MarkCast, Volume = 0.9f, Pitch = 1f, Trauma = 0.12f, Punch = -2.5f };
                case HlEv.PowerDenied: return new Cue { Sound = Sfx.PowerBuzz, Volume = 0.5f, Pitch = 1f, Gap = 0.15f };
                // Blackout (GDD-D76): the groan of a lamp going out; a boss answers with its own low note and a shake (it shrugs, it is not broken);
                // a short blip as one reboots; a heavy thud for a shut-off drone that lands. The drone's falling whine is HlOffFx (it must stop on the landing).
                case HlEv.EnemyOff:
                    return e.B == (int)EnemyKind.Boss
                        ? new Cue { Sound = Sfx.BossResist, Volume = 0.9f, Pitch = 1f, Trauma = OffLook.BossTrauma, World = true }
                        : new Cue { Sound = Sfx.OffDown, Volume = 0.3f, Pitch = 1f, World = true, Gap = 0.08f };
                case HlEv.EnemyOn: return new Cue { Sound = Sfx.Reboot, Volume = 0.3f, Pitch = 1f, World = true, Gap = 0.08f };
                case HlEv.DroneDown: return new Cue { Sound = Sfx.Land, Volume = 0.85f, Pitch = 0.7f, Trauma = 0.22f, World = true, Gap = 0.05f };
                case HlEv.BlackoutEnd: return new Cue { Sound = Sfx.Whoosh, Volume = 0.3f, Pitch = 1.5f };
                // M2: a pod taken
                // taken by a mech (V >= 0): a pop of sparks and a nudge so the pickup lands; by an enemy (V < 0): the lower, flatter sound only
                case HlEv.PodTaken: return new Cue { Sound = Sfx.PodTake, Volume = 0.7f, Pitch = e.V >= 0 ? 1f : 0.7f, Burst = e.V >= 0 ? Burst.Sparks : Burst.None, Count = 16, Trauma = e.V >= 0 ? 0.05f : 0f, Punch = e.V >= 0 ? -1.5f : 0f };
                // GDD-D270 (ported from SailOut): a pod hits the floor with a dust ring and a small thud, so a landing reads like SailOut's drop
                case HlEv.PodLanded: return new Cue { Sound = Sfx.Land, Volume = 0.45f, Pitch = 1.25f, Burst = Burst.DustRing, Count = 14, Trauma = 0.08f, World = true, Gap = 0.1f };
                case HlEv.PodGone: return new Cue { Sound = Sfx.PodLost, Volume = 0.4f, Pitch = 1f, Gap = 0.12f };
                case HlEv.RaidLost: return new Cue { Sound = Sfx.Lost, Volume = 0.8f, Pitch = 1f };
                // the extraction point (GDD-D101): proportional. The beacon lighting is a team call, not a hit (no shake); a hold tick is tiny and
                // climbs with the hold; the activation is the second loudest thing in the raid after a dead mech; the 100% chord lands like the extract
                case HlEv.ExtractOpen: return new Cue { Sound = Sfx.BeaconUp, Volume = 0.75f, Pitch = 1f, Punch = -1.5f };
                case HlEv.ActivateHold:
                    return e.B == 1 ? new Cue { Sound = Sfx.HoldTick, Volume = 0.3f, Pitch = ExtractFeel.HoldPitch(e.V) }
                                    : new Cue { Sound = Sfx.HoldLost, Volume = 0.3f, Pitch = 1f, Gap = 0.2f };
                case HlEv.Activated: return new Cue { Sound = Sfx.ActivateThud, Volume = 1f, Pitch = 1f, Burst = Burst.DustRing, Count = 40, Trauma = 0.45f, Punch = -4f, Flash = 0.3f };
                case HlEv.ChargeStart: return EventCues.For(e);
                // a Tandem (GDD-D98): the loudest grade in the game, its own two-note chord, the full five-frame hold and the deepest lens punch (TandemFx)
                case HlEv.Tandem: return TandemCues.For(e);
                case HlEv.BossGrab: case HlEv.BossThrowTell: case HlEv.BossThrow: case HlEv.LobImpact: case HlEv.BossGripBreak: return ThrowCues.For(e);
                case HlEv.BossIncoming: case HlEv.SmashTell: case HlEv.Smash: case HlEv.Shockwave: case HlEv.Ricochet: return EventCues.For(e);
                case HlEv.DeckSmashTell: case HlEv.DeckSmash: case HlEv.DeckLand: return DeckCues.For(e);
                case HlEv.WardenBarrage: case HlEv.WardenShellRing: case HlEv.WardenShell: case HlEv.WardenClawTell: case HlEv.WardenClaw: case HlEv.WardenStompTell:
                case HlEv.WardenStomp: case HlEv.WardenHatch: case HlEv.WardenLegBreak: case HlEv.WardenCollapse: case HlEv.RiderFall: case HlEv.WardenPlatformBreak:
                    return WardenCues.For(e);
                case HlEv.PropagandaDown: return PropagandaFeel.For(e);     // the rip; the burst, the chip and the coin are PropagandaFx
                case HlEv.BossLeap: case HlEv.BossLeapLand: case HlEv.Wreck: return EventCues.For(e);   // kr0 2026-11-18: the dread kit
                case HlEv.ChargeDone: return new Cue { Sound = Sfx.ChargeChord, Volume = 0.95f, Pitch = 1f, Burst = Burst.Sparks, Count = 30, Trauma = 0.2f, Punch = -5f, Flash = 0.4f };
                // the stun (GDD-D159): a spark pop at the head; a pile Perfect's (V 1.5) or a Tandem's adds the held beat and a little punch. The halo and the crackle are StunFx's
                case HlEv.Stagger: return StunCues.For(e, false);
                default: return ItemCues.For(e);     // EnemySpawn: the drop-in reads on its own; Pack A's events are in ItemCues
            }
        }

        public const float CreakGap = 0.15f;

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // Whose screen a cue lands on (kr0 2026-11-07: "in 2p mode I see my teammate's heavy weapon info like 'perfect' or 'good'").
        // The cue for this machine: For(e), cut down when the event is another pilot's. A partner's own event (PilotScope.IsOther, or a pod a
        // partner took) keeps its world burst and, if it is a physical sound, that sound placed at the partner with distance falloff; it loses
        // trauma, hit-stop, FOV punch and flash, and its interface sounds (ring hum, refusals, combo, cooled, pickups) are not played here.
        // An event on a partner's side (their hit marker, a tick riding them, a sniper or Bulwark striking them, their knock slamming an enemy
        // into a wall) keeps world trauma but loses hit-stop, punch and flash. raid and knocker are needed only for the last three (co-op).
        public static Cue For(in HlEvent e, int localIdx, Raid raid = null, int knocker = -1)
        {
            if (raid != null && HazardCues.IsToppleFall(e, raid)) return default;   // HazardFx: the chimney's lay-down is one boom, not a whoosh per chunk (review S1)
            var c = For(e);
            // a boss charge emits WalkerTell next to its own BossTell; the boss has its own wind-up sound and shake, so the walker's stay for walkers
            if (e.Type == HlEv.WalkerTell && raid != null) foreach (var en in raid.Enemies) if (en.Id == e.A) { if (en.Kind != EnemyKind.Walker) { c.Sound = Sfx.None; c.Trauma = 0f; } break; }
            if ((e.Type == HlEv.ActivateHold || e.Type == HlEv.ExtractHold) && e.A != localIdx) c.Sound = Sfx.None;   // the hold ticks are the holder's own (PilotScope does not list ActivateHold)
            if (e.Type == HlEv.Stagger)   // GDD-D159: a pile pilot's stun is big at any length (the Juggernaut keeps 1 s); the beat is only the stunning pilot's (B; PilotScope does not list Stagger)
            {
                c = StunCues.For(e, StunCues.PileOf(raid, e.B));
                if (e.B != localIdx) { c.HitStop = 0f; c.Punch = 0f; }
            }
            switch (Of(e, localIdx, raid, knocker))
            {
                case Whose.PartnerOwn:
                    c.Trauma = 0f; c.HitStop = 0f; c.Punch = 0f; c.Flash = 0f;
                    if (e.Type == HlEv.Overclock || e.Type == HlEv.OverclockEnd) c.Volume *= OverclockFeel.PartnerVolume;   // a partner's power-up is a smaller sound at their mech
                    if (PartnerHears(e.Type, c)) c.World = true; else c.Sound = Sfx.None;
                    break;
                case Whose.PartnerSide:
                    c.HitStop = 0f; c.Punch = 0f; c.Flash = 0f;
                    if (!c.World) { c.Trauma = 0f; c.World = true; }
                    break;
            }
            return c;
        }

        // True when the event belongs to another pilot: the HUD's own pieces (stamp, impact frame, edges, toasts) skip it here.
        public static bool Partners(in HlEvent e, int localIdx, Raid raid = null, int knocker = -1) => Of(e, localIdx, raid, knocker) != Whose.Mine;

        public enum Whose { Mine, PartnerOwn, PartnerSide }

        public static Whose Of(in HlEvent e, int localIdx, Raid raid = null, int knocker = -1)
        {
            int own = OwnerOf(e);
            if (own >= 0) return own == localIdx ? Whose.Mine : Whose.PartnerOwn;
            int b = Hardlight.Runtime.PilotScope.MechOfB(e);
            if (b >= 0) return b == localIdx ? Whose.Mine : Whose.PartnerSide;
            if (raid == null || raid.Mechs.Count < 2) return Whose.Mine;          // solo: every strike is on me
            if (e.Type == HlEv.KnockImpact) return knocker == localIdx ? Whose.Mine : Whose.PartnerSide;
            if (Targeted(e)) return TargetOf(e, raid) == localIdx ? Whose.Mine : Whose.PartnerSide;
            return Whose.Mine;                                                     // a world event: everyone feels it by distance
        }

        // The pilot an event is about: PilotScope's A side, or the taker of a pod (PodTaken's V, a mech index when >= 0). -1 for world events.
        public static int OwnerOf(in HlEvent e)
        {
            int m = Hardlight.Runtime.PilotScope.MechOf(e);
            if (m >= 0) return m;
            if (e.Type == HlEv.PodTaken && e.V >= 0f) return (int)e.V;
            return -1;
        }

        // Enemy strikes that carry no mech id but flash the struck pilot's screen: a sniper's lock, its hit, a Bulwark's bash that landed.
        public static bool Targeted(in HlEvent e) =>
            e.Type == HlEv.SniperLock || (e.Type == HlEv.SniperShot && e.B == 1) || (e.Type == HlEv.BulwarkBash && e.B == 1);

        // The mech such a strike hit: the living mech nearest the lock point or shot end (X2..Z2), or the Bulwark (X..Z). -1 if none.
        public static int TargetOf(in HlEvent e, Raid raid)
        {
            if (raid == null || !Targeted(e)) return -1;
            bool atEnd = e.Type != HlEv.BulwarkBash;
            float x = atEnd ? e.X2 : e.X, y = atEnd ? e.Y2 : e.Y, z = atEnd ? e.Z2 : e.Z;
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < raid.Mechs.Count; i++)
            {
                var m = raid.Mechs[i]; if (m.Dead) continue;
                float dx = m.X - x, dy = m.Y - y, dz = m.Z - z, d = dx * dx + dy * dy * 0.25f + dz * dz;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        // A partner's sound is heard only when it is a thing in the street: world-placed already, throwing a burst, or a hit, a death or a cast.
        public static bool PartnerHears(HlEv type, in Cue c) =>
            c.Sound != Sfx.None && (c.World || c.Burst != Burst.None || type == HlEv.MechHit || type == HlEv.MechDead || type == HlEv.PowerCast || type == HlEv.VentDump);

        // World trauma falls off with distance from the camera's focus: full within 12 m, half at about 50 m.
        public static float Falloff(float metres) => metres <= 12f ? 1f : 1f / (1f + (metres - 12f) / 38f);
    }

    // The extraction point's sound and look numbers (GDD-D101). Pure, so the tests read them.
    public static class ExtractFeel
    {
        public const float DroneLo = 0.7f, DroneHi = 1.5f;     // the drone's pitch at 0% and 100%: rises an octave and a fifth over the charge
        public const float DroneVolume = 0.32f, StutterHz = 6f, StutterDuty = 0.45f, StutterLow = 0.08f;
        public const float HoldLo = 0.9f, HoldHi = 1.6f;

        /// The drone's pitch for a charge percent (0 to 100): rises with it, never falls (the charge never drains).
        public static float DronePitch(float percent) => DroneLo + (DroneHi - DroneLo) * Clamp01(percent / 100f);

        /// The drone's gain at time t: full while someone holds the zone; paused, it stutters (on for StutterDuty of each 1/StutterHz) at a low floor.
        public static float DroneGain(float t, bool paused)
        {
            if (!paused) return 1f;
            float f = t * StutterHz; f -= (float)System.Math.Floor(f);
            return f < StutterDuty ? 0.55f : StutterLow;
        }

        /// A hold tick's pitch from the hold share (0 to 1): each quarter second climbs.
        public static float HoldPitch(float share) => HoldLo + (HoldHi - HoldLo) * Clamp01(share);

        /// The drone runs only during the charge of a raid still playing.
        public static bool DroneOn(Raid r) => r != null && r.State == RaidState.Playing && r.Charging;

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    // The charge's stutter onset: one ChargeStutter when the zone empties (ChargeTick B 0 after a tick with someone inside), never twice for
    // one pause, again after someone steps back in. Feed every sim event; true means play it now.
    public sealed class ChargeVoice
    {
        int inside = -1;
        public bool Paused => inside == 0;
        public bool Note(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.ChargeStart: inside = -1; return false;
                case HlEv.ChargeTick: { bool now = e.B == 0, was = inside == 0; inside = e.B; return now && !was; }
                case HlEv.ChargeDone: case HlEv.Extracted: case HlEv.RaidLost: inside = -1; return false;
                default: return false;
            }
        }
        public void Clear() => inside = -1;
    }

    // Loudness of the three attacks that kill a moving player (QA-2, QA-3): a tell is as loud as the strike it warns of.
    public static class TellLoud
    {
        public const float Ram = 0.95f, Lock = 1f, Bash = 0.85f;
    }

    // One tone per tell. A tell begins once and ends on its strike, its cancel, or the enemy leaving the fight for a while: shut off,
    // rebooted (Raid.reboot ends a Tell with no strike event) or killed. A second Begin for the same enemy and kind while it runs is
    // refused (the cue never fires twice), and a cancel answers whether a running tone has to be cut. Pure.
    public sealed class TellVoices
    {
        readonly System.Collections.Generic.HashSet<long> on = new System.Collections.Generic.HashSet<long>();
        static long Key(HlEv kind, int id) => ((long)id << 8) | (uint)(byte)kind;
        public static bool IsTell(HlEv t) => t == HlEv.WalkerTell || t == HlEv.BulwarkTell || t == HlEv.SniperTell;
        public bool Active(HlEv kind, int id) => on.Contains(Key(kind, id));
        public bool Begin(HlEv kind, int id) => on.Add(Key(kind, id));
        public bool End(HlEv kind, int id) => on.Remove(Key(kind, id));
        public void Clear() => on.Clear();

        // The cue for e after the ledger: a repeat of a running tell loses its sound; a cancel keeps its Stop only when a tone is running.
        // A cancel with no tone running is silent (no 'laser goes dark' blip for a laser that was not on); an enemy leaving the fight
        // with its laser tone running cuts it.
        public Cue Filter(in HlEvent e, Cue c)
        {
            if (!IsTell(e.Type) && !Closes(e.Type)) return c;
            bool first = Note(e, out bool stop);
            bool cancel = e.Type == HlEv.SniperTell && e.B != 0;
            if (IsTell(e.Type) && !cancel && !first) c.Sound = Sfx.None;
            if (cancel && !stop) { c.Stop = Sfx.None; c.Sound = Sfx.None; }
            if (Leaves(e.Type) && stop && c.Stop == Sfx.None) c.Stop = Sfx.SniperLaser;
            return c;
        }

        static bool Closes(HlEv t) => t == HlEv.WalkerCharge || t == HlEv.BulwarkBash || t == HlEv.SniperShot || Leaves(t);
        static bool Leaves(HlEv t) => t == HlEv.EnemyOff || t == HlEv.EnemyOn || t == HlEv.EnemyKilled;

        // Feed every sim event. True when this event is a tell that should be voiced now (first time); false for a repeat.
        // StopTone is set when the event cancels a running sniper tone (SniperTell B 1, or the sniper shut off, rebooted or killed) and the laser must be cut.
        public bool Note(in HlEvent e, out bool stopTone)
        {
            stopTone = false;
            switch (e.Type)
            {
                case HlEv.WalkerTell: return e.A < 0 || Begin(HlEv.WalkerTell, e.A);
                case HlEv.BulwarkTell: return e.A < 0 || Begin(HlEv.BulwarkTell, e.A);
                case HlEv.SniperTell:
                    if (e.B == 0) return Begin(HlEv.SniperTell, e.A);
                    stopTone = End(HlEv.SniperTell, e.A); return false;
                case HlEv.WalkerCharge: End(HlEv.WalkerTell, e.A); return false;
                case HlEv.BulwarkBash: End(HlEv.BulwarkTell, e.A); return false;
                case HlEv.SniperShot: End(HlEv.SniperTell, e.A); return false;
                case HlEv.EnemyOff: case HlEv.EnemyOn: case HlEv.EnemyKilled:
                    End(HlEv.WalkerTell, e.A); End(HlEv.BulwarkTell, e.A); stopTone = End(HlEv.SniperTell, e.A); return false;
                default: return false;
            }
        }
    }

    // Who knocked each enemy (Knock: A enemy, B mech), so its KnockImpact into a wall holds the frame only for that pilot.
    public sealed class KnockLedger
    {
        readonly System.Collections.Generic.Dictionary<int, int> by = new System.Collections.Generic.Dictionary<int, int>();
        public void Note(in HlEvent e) { if (e.Type == HlEv.Knock) by[e.A] = e.B; }
        public int Knocker(int enemy) => by.TryGetValue(enemy, out var m) ? m : -1;
        public void Clear() => by.Clear();
    }

    // Camera trauma (Squirrel Eiserloh's model): events add trauma, it drains, shake is trauma squared, so small
    // hits barely move the camera and big ones do. Capped so nothing ever shakes harder than MaxOffset / MaxRoll.
    public sealed class ShakeBudget
    {
        public const float MaxOffset = 0.55f;      // metres
        public const float MaxRoll = 1.4f;         // degrees
        public const float Drain = 1.6f;           // trauma per second
        public float Trauma { get; private set; }
        public float Scale = 1f;                   // 0.3 with reduced effects

        public void Add(float t) { Trauma = Trauma + t > 1f ? 1f : Trauma + t; if (Trauma < 0) Trauma = 0; }
        public void Tick(float dt) { Trauma = Trauma - Drain * dt < 0 ? 0 : Trauma - Drain * dt; }
        public float Amount => Trauma * Trauma * Scale;
        public float Offset(float noise) => MaxOffset * Amount * Clamp(noise, -1f, 1f);
        public float Roll(float noise) => MaxRoll * Amount * Clamp(noise, -1f, 1f);
        static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }

    // Pure numbers behind the M3 juice, so the tests can read them.
    public static class PowerFx
    {
        public const float BrownoutFadeIn = 0.3f, BrownoutFadeOut = 2f, BreathEase = 0.25f;

        // How strong the street-side Brownout cue is, from the circle's seconds left: 0 once the circle is gone, so the
        // cue lasts exactly as long as the sim's circle (HlTune.BlackoutTime), fading in fast and out over two seconds.
        public static float BrownoutAlpha(float remaining, float total)
        {
            if (remaining <= 0f) return 0f;
            float inn = Clamp01((total - remaining) / BrownoutFadeIn), outt = Clamp01(remaining / BrownoutFadeOut);
            return inn < outt ? inn : outt;
        }

        // A countdown tick when the circle's remaining time crosses a whole second, for the last three seconds.
        public static bool TickDue(float prevRemaining, float remaining) =>
            remaining > 0f && remaining <= 3f && System.Math.Ceiling(prevRemaining) > System.Math.Ceiling(remaining);

        public static bool Gained(float prev, float now) => now - prev > 0.01f;

        // The held-breath audio while Netsight is open: k 0 (street) to 1 (map). Lower pitch (time-stretch) and a low-pass.
        public static float BreathPitch(float k) => 1f + (0.8f - 1f) * Clamp01(k);
        public static float BreathCutoff(float k) => 22000f * (float)System.Math.Pow(1100f / 22000f, Clamp01(k));
        public static float Ease(float cur, float target, float dt) => cur < target ? System.Math.Min(target, cur + dt / BreathEase) : System.Math.Max(target, cur - dt / BreathEase);

        public static float MarkPulse(float t, bool reduced) => reduced ? 0.8f + 0.1f * (float)System.Math.Sin(t * 2f) : 0.65f + 0.35f * (float)System.Math.Sin(t * 6f);

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    // One sound or effect per key at most once per gap (a minigun at 11 shots/s must not stack voices).
    public sealed class RateGate
    {
        readonly float[] last = new float[128];   // one slot per Sfx; the roster took the count past 64 (GDD-D66)
        public RateGate() { for (int i = 0; i < last.Length; i++) last[i] = -999f; }
        public bool Pass(int key, float now, float gap)
        {
            key &= 127;
            if (now - last[key] < gap) return false;
            last[key] = now; return true;
        }
    }

    // The interface cue rows (UI build juice, 2026-11-16): the menus and the HUD beats, played through UiSfx (2D, x the Effects volume).
    // Proportional: a hover whispers, a click ticks, the splash name and the report stamp thud, the Bandwidth chime rises per slot.
    // Only existing HlSynth recipes. Volumes are relative to UiSfx.Volume.
    public static class UiCues
    {
        public static Cue SplashIn => new Cue { Sound = Sfx.Whoosh, Volume = 0.35f, Pitch = 1.25f };          // the panel slams in
        public static Cue NameStamp => new Cue { Sound = Sfx.Land, Volume = 0.6f, Pitch = 1.3f };            // the district name: a paper thud
        public static Cue Sticker => new Cue { Sound = Sfx.UiClick, Volume = 0.6f, Pitch = 0.85f };          // each sticker slapped on
        public static Cue InkWipe => new Cue { Sound = Sfx.Whoosh, Volume = 0.45f, Pitch = 0.8f };           // the wipe into the street
        /// The bank count: the scrap chime rising with the count (0..1), at most one per Gap.
        public static Cue CountTick(float progress) => new Cue { Sound = Sfx.Scrap, Volume = 0.22f, Pitch = 0.9f + 0.4f * Clamp01(progress), Gap = 0.11f };   // ~30 chimes over the 3.5 s count, not 50 (review fun risk)
        public static Cue CountDone => new Cue { Sound = Sfx.Combo, Volume = 0.5f, Pitch = 1f };
        /// The report stamp landing: a thud, then a confirm for done or a refusal (After, 80 ms later).
        public static Cue Stamp(bool done) => new Cue { Sound = Sfx.Land, Volume = 0.8f, Pitch = done ? 1.05f : 0.85f };
        public static Cue StampAfter(bool done) => done ? new Cue { Sound = Sfx.UiConfirm, Volume = 0.5f, Pitch = 1f } : new Cue { Sound = Sfx.Denied, Volume = 0.45f, Pitch = 1f };
        public static Cue PauseIn => new Cue { Sound = Sfx.UiClick, Volume = 0.4f, Pitch = 0.75f };          // the paper page drops in
        /// An Uplink beat change: a soft tick, never two inside Gap.
        public static Cue BeatTick => new Cue { Sound = Sfx.UiClick, Volume = 0.45f, Pitch = 1.15f, Gap = 0.25f };
        /// A Bandwidth tick lighting: the confirm chord, higher for each slot (0, 1, 2), so the ear hears which power is ready.
        public static Cue BwChime(int slot) => new Cue { Sound = Sfx.UiConfirm, Volume = 0.4f, Pitch = 1.3f + 0.15f * (slot < 0 ? 0 : slot > 2 ? 2 : slot), Gap = 0.15f };
        /// A receipt line printing (UI S4): a soft, high printer tick, two pitches by turn so the run of lines sounds mechanical.
        public static Cue PrinterTick(int line) => new Cue { Sound = Sfx.UiClick, Volume = 0.3f, Pitch = (line & 1) == 0 ? 1.8f : 1.65f };
        /// MECH DESTROYED landing: the stamp thud, lower and heavier than PAID, then the State's refusal (DestroyedAfter, 90 ms later).
        public static Cue DestroyedStamp => new Cue { Sound = Sfx.Land, Volume = 1f, Pitch = 0.62f };
        public static Cue DestroyedAfter => new Cue { Sound = Sfx.Denied, Volume = 0.4f, Pitch = 0.85f };
        /// A garage crew tab opening (the button's own click plays too): a paper slide for the shelf and Dao's card, a soft holo hum for POWERS.
        public static Cue Tab(Hardlight.Runtime.Ui.GarageScreen.Tab t) =>
            t == Hardlight.Runtime.Ui.GarageScreen.Tab.Powers ? new Cue { Sound = Sfx.NetIn, Volume = 0.3f, Pitch = 1.3f }
            : new Cue { Sound = Sfx.Whoosh, Volume = 0.2f, Pitch = t == Hardlight.Runtime.Ui.GarageScreen.Tab.Parts ? 1.6f : 1.8f };
        /// The Effects slider moving: a click at the new level so the player hears it.
        public static Cue EffectsPreview => new Cue { Sound = Sfx.UiClick, Volume = 1f, Pitch = 1f, Gap = 0.08f };

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    // The garage's sounds (Garage finish slice b). Not Sfx: the Sfx table sits at 127 of the RateGate's 128 slots, so the garage keeps its
    // own small enum (like HlSynth.FlagChirp) and its own voices in GarageFx. Appended only.
    public enum GarageSound : byte { None, Register, Clamp, Ratchet, PreviewHum, WeldCrackle }

    /// The garage hooks GarageFx listens to: a buy (OnFit after the bank dropped), a fit, a card picked, a preview on the mech, a crew tab.
    public enum GarageHook : byte { Buy, Fit, Select, Preview, Tab }

    /// What one garage hook does: up to two layered sounds (Then plays ThenAfter seconds later), sparks at the slot, a clamp jolt on the
    /// mech (0..1), the scrap count-down, Dao's register drawer, a glint light at the slot (0..1). View only; it never decides a buy.
    public struct GarageBeat
    {
        public GarageHook Hook;
        public GarageSound Sound, Then; public float Volume, Pitch, ThenVolume, ThenAfter;
        public int Sparks; public float Jolt, Glint;
        public bool CountDown, Drawer;
    }

    // The garage's hook-to-beat map: proportional (a pick is a glint, a preview a soft hum, a fit a clamp, a buy the register and the clamp).
    // Pure, so GarageFxTests read it. Volumes are relative to GarageCues.Volume.
    public static class GarageCues
    {
        public const float Volume = 0.6f, BedVolume = 0.22f, CraneVolume = 0.16f, WeldVolume = 0.18f;
        /// The scrap chip counts from the old bank to the new one over this long after a buy.
        public const float CountTime = 0.45f;

        public static GarageBeat For(GarageHook h)
        {
            switch (h)
            {
                case GarageHook.Buy:     // Dao rings it up, then the part clamps on
                    return new GarageBeat { Hook = h, Sound = GarageSound.Register, Volume = 0.85f, Pitch = 1f, Then = GarageSound.Clamp, ThenVolume = 0.8f, ThenAfter = 0.08f,   // round 4 GF-2: the clamp inside 0.1 s
                                            Sparks = 48, Jolt = 1f, Glint = 1.3f, CountDown = true, Drawer = true };
                case GarageHook.Fit:     // the clamp and a ratchet run, sparks at the slot
                    return new GarageBeat { Hook = h, Sound = GarageSound.Clamp, Volume = 0.8f, Pitch = 1f, Then = GarageSound.Ratchet, ThenVolume = 0.55f, ThenAfter = 0.08f,
                                            Sparks = 36, Jolt = 0.8f, Glint = 1.1f };   // round 4 GF-2: a bigger visible beat
                case GarageHook.Preview: // the part flickers onto the mech: a soft holo hum
                    return new GarageBeat { Hook = h, Sound = GarageSound.PreviewHum, Volume = 0.35f, Pitch = 1f, Glint = 0.5f };
                case GarageHook.Select:  // the card's own button already clicks: a glint only
                    return new GarageBeat { Hook = h, Glint = 0.35f };
                default:                 // a crew tab: UiFeel plays its sound; the crew member at that station looks up
                    return new GarageBeat { Hook = h };
            }
        }

        /// OnFit fires for a buy and a fit (Campaign.Buy fits too): a bank that dropped since the last frame was a buy.
        public static GarageHook FitKind(int bankBefore, int bankAfter) => bankAfter < bankBefore ? GarageHook.Buy : GarageHook.Fit;

        /// Reduced effects: no sparks and no jolt; the sounds, the count and the glint (a fade) stay.
        public static GarageBeat Reduce(GarageBeat b, bool reduced) { if (reduced) { b.Sparks = 0; b.Jolt = 0f; } return b; }

        /// A garage sound's level (0..1): the cue, the garage level and the Settings effects volume; 0 in a muted run.
        public static float Level(float cue, float effects, bool muted) => muted ? 0f : Clamp01(cue * Volume * Clamp01(effects));

        /// The scrap chip during the count-down, t seconds after the buy: eased from `from` to `to`, exactly `to` at CountTime and after.
        public static int CountShown(int from, int to, float t)
        {
            if (t >= CountTime) return to;
            if (t <= 0f) return from;
            float u = t / CountTime, e = 1f - (1f - u) * (1f - u);
            return from + (int)System.Math.Round((to - from) * e);
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    // The player's reduced-effects choice (F8, saved): softer shake, no hit-stop hold, no impact frame, dim flashes.
    public static class FeelSettings
    {
        public const string Key = "hardlight.reducedEffects";
        public static bool Reduced;
        public static float ShakeScale => Reduced ? 0.3f : 1f;
        public static float HitStop(float s) => Reduced ? 0f : s;
        public static float Flash(float f) => Reduced ? f * 0.35f : f;
        public static float Punch(float deg) => Reduced ? deg * 0.5f : deg;
        public static bool ImpactFrame => !Reduced;
    }
}
