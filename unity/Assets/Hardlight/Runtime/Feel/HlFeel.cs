using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // The feel layer (TDD-D16: views only). Listens to HlRunner.SimEvent, looks each event up in FeelCues and plays
    // it on three layers: sound (HlAudio), visuals (HlBursts, HlFeelHud) and motion (HlCameraFx). Hit-stop is faked:
    // the struck enemy view, the mech view and the lens hold still for a few frames while the sim runs on, then the
    // views snap to where the sim already is. Reads sim state, never writes it. F8 toggles reduced effects (saved).
    public sealed class HlFeel : MonoBehaviour
    {
        HlRunner runner;
        public HlAudio Audio { get; private set; }
        public HlBursts Bursts { get; private set; }
        public HlCameraFx CameraFx { get; private set; }
        public HlFeelHud Hud { get; private set; }
        public HlLook Look { get; private set; }
        public HlPowerFx Power { get; private set; }
        public HlPodFx Pods { get; private set; }
        public HlOverclockFx Overclock { get; private set; }
        public HlBlackoutFx Blackout { get; private set; }
        public HlOffFx Off { get; private set; }
        public HlDashFx Dash { get; private set; }
        public HlAmbience Ambience { get; private set; }
        public ItemFx Items { get; private set; }
        public PolishFx Polish { get; private set; }
        public RosterFx Roster { get; private set; }
        public GroundTells Tells { get; private set; }
        public ThrowFx Throw { get; private set; }
        public EventViewsFx Round2 { get; private set; }          // the Juggernaut event, round 2 (incoming marker, smash, spray)
        public CreakFx Creak { get; private set; }
        public WardenSafeShade SafeShade { get; private set; }     // the cyan under-hull shade (GF-2)
        public WardenFx Warden { get; private set; }               // the Warden, the Uplink boss (GDD-D133, W3)
        public DeckSmashFx Deck { get; private set; }              // the Juggernaut's road smash on the overpass (GDD-D134)
        public TandemFx Tandem { get; private set; }
        public StunFx Stun { get; private set; }                   // the stun halo and crackle (GDD-D159)
        public HlDressing Dressing { get; private set; }
        readonly RateGate gate = new RateGate();
        readonly TellVoices tellVoices = new TellVoices();
        readonly KnockLedger knocks = new KnockLedger();             // who knocked each enemy: its wall impact holds only that pilot's frame
        readonly ChargeVoice chargeVoice = new ChargeVoice();         // the extraction charge: one stutter when the zone empties
        AudioSource drone;                                            // the charge drone (GDD-D101): a loop pitched by the percent, stuttering while paused
        public AudioSource Drone => drone;
        readonly UplinkVoice uplink = new UplinkVoice();              // the uplink hold: one lock-in per activation (UplinkFeel)
        AudioSource holdTone;                                         // the hold tone: a loop while the local pilot holds E, pitched with the fill
        public AudioSource HoldTone => holdTone;
        Raid seenRaid;
        /// True once Update has built this raid's dressing (HlGame holds the splash until then).
        public bool DressedFor(Raid r) => r != null && seenRaid == r;

        // hit-stop hold
        float holdT; int holdEnemy = -1; Vector3 holdEnemyPos; Quaternion holdEnemyRot; Vector3 holdMechPos; bool holdMech;
        // after the hold the views ease to where the sim already is over about two frames, instead of popping (up to 0.64 m)
        public const float HoldEaseOut = 0.03f;
        float easeT; int easeEnemy = -1;

        void Awake()
        {
            runner = GetComponent<HlRunner>();
            FeelSettings.Reduced = PlayerPrefs.GetInt(FeelSettings.Key, 0) == 1;
            Audio = gameObject.AddComponent<HlAudio>(); Audio.Init();
            var fx = new GameObject("feel");
            fx.transform.SetParent(transform, false);
            Bursts = fx.AddComponent<HlBursts>(); Bursts.Init();
            CameraFx = gameObject.AddComponent<HlCameraFx>(); CameraFx.Init(runner.Cam); CameraFx.MenuCamera = () => runner.CameraFree;
            Hud = HlFeelHud.Create(transform);
            Look = gameObject.AddComponent<HlLook>(); Look.Init(runner);
            gameObject.AddComponent<HlFlatKitSwap>();   // the Flat Kit look: swaps world and actor materials as they appear (falls back silently without the pack)
            Power = gameObject.AddComponent<HlPowerFx>(); Power.Init(runner, this);
            Pods = gameObject.AddComponent<HlPodFx>(); Pods.Init(runner, this);
            Overclock = gameObject.AddComponent<HlOverclockFx>(); Overclock.Init(runner, this);
            Blackout = gameObject.AddComponent<HlBlackoutFx>(); Blackout.Init(runner, this);
            Off = gameObject.AddComponent<HlOffFx>(); Off.Init(runner, this);
            Dash = gameObject.AddComponent<HlDashFx>(); Dash.Init(runner, this);
            Ambience = gameObject.AddComponent<HlAmbience>(); Ambience.Init(runner, this);
            Items = gameObject.AddComponent<ItemFx>(); Items.Init(runner, this);
            Polish = gameObject.AddComponent<PolishFx>(); Polish.Init(runner, this);
            Roster = gameObject.AddComponent<RosterFx>(); Roster.Init(runner, this);
            Tells = gameObject.AddComponent<GroundTells>(); Tells.Init(runner);
            Throw = new GameObject("throw fx").AddComponent<ThrowFx>(); Throw.transform.SetParent(transform, false); Throw.Init(runner, this);
            Round2 = new GameObject("event views fx").AddComponent<EventViewsFx>(); Round2.transform.SetParent(transform, false); Round2.Init(runner, this);
            Creak = gameObject.AddComponent<CreakFx>(); Creak.Init(runner, this);
            Warden = new GameObject("warden fx").AddComponent<WardenFx>(); Warden.transform.SetParent(transform, false); Warden.Init(runner, this);
            SafeShade = new GameObject("warden safe shade").AddComponent<WardenSafeShade>(); SafeShade.transform.SetParent(transform, false); SafeShade.Init(runner);
            Deck = new GameObject("deck smash fx").AddComponent<DeckSmashFx>(); Deck.transform.SetParent(transform, false); Deck.Init(runner, this);
            Tandem = gameObject.AddComponent<TandemFx>(); Tandem.Init(runner);
            Stun = new GameObject("stun fx").AddComponent<StunFx>(); Stun.transform.SetParent(transform, false); Stun.Init(runner, this);
            gameObject.AddComponent<Mission.StrikeView>().Init(runner, this);   // the Strike's sites, charges and pickup, and its objective strip (hand-off B)
            gameObject.AddComponent<Mission.CrewHazardView>().Init(runner, this);   // GDD-D206: the crew hazards of an Uplink or a Sabotage (the Convoy's are ConvoyView's)
            gameObject.AddComponent<Mission.LiberationZoneView>().Init(runner, this);   // GDD-D208 (S1): the Liberation zone's ring, its incoming arc and its plain objective line
            gameObject.AddComponent<Mission.TutorialView>().Init(runner, this);   // GDD-D213 (S6): First Light's training marks, the junction box and Dz33's beat lines
            gameObject.AddComponent<Droids.DroidView>().Init(runner, this);   // GDD-D278: the field repair droids (bodies, reach ring, tags), plain; the juicer's DroidFeel adds the feel
            gameObject.AddComponent<DroidFeel>().Init(runner, this, GetComponent<Droids.DroidView>());   // GDD-D278: the droids' sparks, rise puff, pickup cue, work sparks and fizzle (existing cues only)
            gameObject.AddComponent<BossWipeFx>().Init(runner, this);   // GDD-D221: the boss's tethers and its wipe ripple
            Dressing = new GameObject("dressing").AddComponent<HlDressing>();
            Dressing.transform.SetParent(transform, false);
            drone = new GameObject("charge drone").AddComponent<AudioSource>();
            drone.transform.SetParent(transform, false);
            drone.playOnAwake = false; drone.loop = true; drone.spatialBlend = 0f; drone.dopplerLevel = 0;
            drone.clip = HlSynth.Build(Sfx.ChargeDrone);
            holdTone = new GameObject("hold tone").AddComponent<AudioSource>();
            holdTone.transform.SetParent(transform, false);
            holdTone.playOnAwake = false; holdTone.loop = true; holdTone.spatialBlend = 0f; holdTone.dopplerLevel = 0;
            holdTone.clip = HlSynth.Build(Sfx.HoldTone);
            gameObject.AddComponent<PropagandaFx>().Init(runner, this);   // Dao pays for propaganda (GDD-D135): the torn board's burst, chip and coin
            gameObject.AddComponent<Mission.ConvoyView>().Init(runner, this);   // the Convoy's truck, route, stops and objective strip (Foundry op 2, views only)
            gameObject.AddComponent<HazardFx>().Init(runner, this);   // the Foundry hazards (slice 8; D163 no steam): slag pools and burns, CRUSHED, the chimney's lane, swing and lay-down
            Dressing.Trampled += p => { Bursts.Emit(Burst.Dust, p, 6, Vector3.zero, 1f); Bursts.Emit(Burst.Chips, p + Vector3.up * 0.5f, 5, Vector3.down); };
        }

        void OnEnable() { if (runner != null) runner.SimEvent += OnSim; }
        void Start() { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        void OnSim(HlEvent e)
        {
            int local = Local;
            knocks.Note(e);
            Tandem.Note(e);
            int knocker = e.Type == HlEv.KnockImpact ? knocks.Knocker(e.A) : -1;
            var cue = CueFor(e, local, runner.Raid, knocker, tellVoices);
            bool chained = TandemCues.Chained(runner.TickEvents, e);               // the Perfect half of a Tandem: the Tandem plays in its place
            if (chained) cue = TandemCues.Absorb(cue);
            if (e.Type == HlEv.Stagger) cue = StunCues.Gate(cue, runner.TickEvents, e);   // one lens beat per pile through a crowd, none under a Tandem
            bool partner = FeelCues.Partners(e, local, runner.Raid, knocker);
            Hud.Partner = partner;                                                // no stamp, impact frame, edge or toast for it, from any feel piece below
            try { Play(e, cue, partner, chained); }
            finally { Hud.Partner = false; }
        }

        // The cue the feel layer plays for e: the event-to-cue map (a partner's own event: world burst and world sound only), then the
        // tell ledger (one tone per tell; a cancelled or interrupted sniper tell cuts its laser). OnSim plays exactly this.
        public static Cue CueFor(in HlEvent e, int local, Raid raid, int knocker, TellVoices voices) => voices.Filter(e, FeelCues.For(e, local, raid, knocker));

        // The mech this machine drives (0 solo and host).
        int Local => runner != null && runner.Raid != null ? Mathf.Clamp(runner.LocalIdx, 0, Mathf.Max(0, runner.Raid.Mechs.Count - 1)) : 0;

        void Play(in HlEvent e, Cue cue, bool partner, bool chained = false)
        {
            var raid = runner.Raid;
            Power.OnSim(e);
            Pods.OnSim(e);
            Overclock.OnSim(e);
            Items.OnSim(e, cue);
            Polish.OnSim(e);
            Off.OnSim(e);
            Roster.OnSim(e);
            Tells.OnSim(e);
            Throw.OnSim(e);
            Round2.OnSim(e);
            Creak.OnSim(e);
            Warden.OnSim(e);
            Deck.OnSim(e);
            if (chargeVoice.Note(e)) Audio.Play(Sfx.ChargeStutter, 0.55f, 1f, null);   // the zone just emptied: the drone skips
            if (uplink.Note(e, Local) == UplinkBeat.Lock) { Audio.Play(Sfx.UplinkLock, UplinkFeel.LockVolume, 1f, null); if (holdTone.isPlaying) holdTone.Stop(); }   // the crisp lock-in over the thud
            if (RosterExtras.HoldsFrame(e.Type)) HitStop(cue.HitStop, e.A);          // the shield plate shattering, the boss's slam and fall: a held beat (capped like the rest)
            Vector3 at = Where(e, raid, Local);
            Vector3 focus = runner.Chase != null ? runner.Chase.Pivot : at;
            float fall = cue.World ? FeelCues.Falloff(Vector3.Distance(at, focus)) : 1f;

            if (cue.Stop != Sfx.None) Audio.Stop(cue.Stop);
            if (cue.Sound != Sfx.None && (cue.Gap <= 0 || gate.Pass((int)cue.Sound, Time.unscaledTime, cue.Gap)))
                Audio.Play(cue.Sound, cue.Volume * (cue.World ? Mathf.Lerp(0.35f, 1f, fall) : 1f), cue.Pitch, cue.World ? at : (Vector3?)null);
            if (cue.Trauma > 0) CameraFx.Shake.Add(cue.Trauma * fall);
            if (cue.Punch != 0) CameraFx.Punch(cue.Punch);
            Bursts.Scale = FeelSettings.Reduced ? 0.6f : 1f;

            switch (e.Type)
            {
                case HlEv.Shot:
                    {
                        var m = new Vector3(e.X, e.Y, e.Z); var end = new Vector3(e.X2, e.Y2, e.Z2);
                        if (gate.Pass(40, Time.unscaledTime, 0.03f)) Bursts.Emit(Burst.Muzzle, m, 1, Vector3.zero);
                        var dir = (end - m).normalized;
                        if (cue.Burst != Burst.None && gate.Pass(41, Time.unscaledTime, 0.05f)) { Bursts.Floor(MechY(raid, e.A)); Bursts.Emit(cue.Burst, end, cue.Count, dir); }
                        break;
                    }
                case HlEv.BusterBlast:
                    {
                        var muzzle = new Vector3(e.X2, e.Y2, e.Z2);                       // the shell leaves the cannon: a flash and its own report at the muzzle, the boom is at the blast
                        Bursts.Emit(Burst.Muzzle, muzzle, 1, Vector3.zero);
                        var report = BlastCues.Muzzle;
                        Audio.Play(report.Sound, report.Volume * (partner ? 0.6f : 1f), report.Pitch, muzzle);
                        if (cue.Burst != Burst.None) { Bursts.Floor(MechY(raid, e.A)); Bursts.Emit(cue.Burst, at, cue.Count, Vector3.zero, 2.5f); }
                        if (!partner && cue.HitStop > 0) HitStop(cue.HitStop, Nearest(raid, at, 9f));
                        break;
                    }
                case HlEv.UplinkSecure:                                              // the boss is down: dust ring at the terminal and a short cyan edge flash (no hit-stop)
                    Bursts.Floor(e.Y); Bursts.Emit(cue.Burst, at, cue.Count, Vector3.zero, 2.5f);
                    Hud.Tint(Hardlight.InkKit.Ink.Cyan, cue.Flash);
                    break;
                case HlEv.Heavy:
                    Bursts.Floor(MechY(raid, e.A));
                    Bursts.Emit(cue.Burst, at, cue.Count, Aim(raid, e.A), 1.2f);
                    if (partner) break;                                              // a partner's heavy is a thing in the street, not a grade on my screen
                    Audio.StopHum();
                    if (chained) break;                                              // the Tandem that follows in this tick is the grade, not PERFECT
                    Hud.Stamp(e.G);
                    if (e.G == Grade.Perfect) Hud.Impact();
                    if (e.G != Grade.Miss)
                    {
                        HitStop(cue.HitStop, Nearest(raid, at, 9f));
                        CameraFx.PushToward(at - runner.Cam.transform.position, e.G == Grade.Perfect ? 1.4f : 0.7f);
                    }
                    break;
                case HlEv.HeavyDenied: if (!partner) Audio.StopHum(); break;
                case HlEv.Dash:
                    if (e.B == 1) Dash.OnAirDash(e);                                        // the jet-flare streak and plume
                    else if (cue.Burst != Burst.None) Bursts.Emit(cue.Burst, at, cue.Count, Vector3.zero, 2.5f);
                    break;
                case HlEv.KnockImpact:
                    HitStop(cue.HitStop, e.A);
                    Bursts.Emit(Burst.Shards, at, cue.Count, Vector3.zero, 2f);
                    break;
                case HlEv.EnemyKilled:
                    Bursts.Floor(at.y - 4f);
                    Bursts.Emit(Burst.Kill, at, cue.Count, Vector3.zero, RosterCues.Big(e.B) ? 1.6f : 1f);
                    break;
                case HlEv.Tandem:                                                    // GDD-D98: the full hold on the chained enemy, the impact frame, the stamp and tether
                    HitStop(cue.HitStop, e.A);
                    Hud.Impact();
                    Bursts.Emit(cue.Burst, at, cue.Count, Vector3.zero, 2.2f);
                    Tandem.Play(e);
                    break;
                case HlEv.Stagger:                                                   // GDD-D159: the halo, the spark pop and the crackle; a big stun holds the stunned enemy, not the nearest
                    Stun.OnStagger(e);
                    if (cue.HitStop > 0f) { HitStop(cue.HitStop, e.A); CameraFx.PushToward(at - runner.Cam.transform.position, FeelSettings.Reduced ? 0.7f : 1.4f); }
                    break;
                case HlEv.MechHit: Hud.Hurt(cue.Flash); break;
                case HlEv.DroneTell: Bursts.Emit(Burst.RedCharge, new Vector3(e.X, e.Y, e.Z), 1, Vector3.zero, Mathf.Max(0.15f, e.V)); break;
                case HlEv.Repaired: Hud.Repaired(cue.Flash, Mathf.RoundToInt(e.V)); break;
                case HlEv.Relinked:   // GDD-D240: the Relink spike caught the fall: RELINKING over the reboot, RELINKED at the stand-up
                    if (e.B == 0) { Hud.Hurt(1f); Hud.Banner("RELINKING", Hardlight.InkKit.Ink.Cyan, 1.5f); }
                    else { Hud.Tint(Hardlight.InkKit.Ink.Cyan, 0.6f); Hud.Banner("RELINKED", Hardlight.InkKit.Ink.Cyan, 1f); }
                    break;
                case HlEv.MechDead:
                    Hud.Hurt(cue.Flash);
                    Bursts.Emit(Burst.Kill, at + Vector3.up * 5f, cue.Count, Vector3.zero, 2.4f, Hardlight.InkKit.Ink.MechPink);
                    break;
                case HlEv.ChunkStage:
                case HlEv.ChunkBroken:
                case HlEv.ChunkCreak:
                case HlEv.ChunkFall:
                case HlEv.ChunkLanded:
                    ChunkFx(e, cue, raid);
                    break;
                default:
                    if (cue.Burst != Burst.None)
                    {
                        var down = e.Type == HlEv.Jet ? at + Vector3.up * 2f : at;
                        Bursts.Emit(cue.Burst, down, cue.Count, Vector3.zero, e.Type == HlEv.EnemyLanded ? 3f : 2.5f);
                    }
                    break;
            }
        }

        void ChunkFx(in HlEvent e, in Cue cue, Raid raid)
        {
            var d = raid.District;
            if (e.A < 0 || e.A >= d.Chunks.Count) return;
            var c = d.Chunks[e.A];
            var centre = new Vector3(c.CentreX, c.CentreY, c.CentreZ);
            float size = Mathf.Max(c.MaxX - c.MinX, c.MaxZ - c.MinZ) * 0.5f + 1f;
            Bursts.Floor(c.MinY - 1f);
            switch (e.Type)
            {
                case HlEv.ChunkStage: Bursts.Emit(Burst.Shards, centre, cue.Count, Vector3.zero, size * 0.5f); break;
                case HlEv.ChunkBroken:
                    {
                        // fewer shards close to the local mech, so the burst does not bury it and the creak outline (GF-2)
                        var lm = raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)];
                        int n = CreakFeel.BrokenShards(cue.Count + (int)(size * 4), CreakFeel.BoxDistance(c, new Vector3(lm.X, lm.Y, lm.Z)));
                        Bursts.Emit(Burst.Shards, centre, n, Vector3.zero, size * 0.7f);
                    }
                    Bursts.CrackEdge(d, c);
                    Dressing.OnChunkGone(e.A);
                    break;
                case HlEv.ChunkCreak:
                    // dust sifting from the underside along the whole piece, the 0.9 s warning before it drops
                    for (int i = 0; i < 4; i++)
                    {
                        var p = new Vector3(Mathf.Lerp(c.MinX, c.MaxX + 1, (i + 0.5f) / 4f), c.MinY, Mathf.Lerp(c.MinZ, c.MaxZ + 1, (i + 0.5f) / 4f));
                        Bursts.Emit(Burst.Dust, p, cue.Count / 4 + 1, Vector3.down * 0.6f, size * 0.25f);
                    }
                    break;
                case HlEv.ChunkFall:
                    Bursts.Emit(Burst.Dust, centre, cue.Count, Vector3.down, size * 0.6f);
                    Dressing.OnChunkFall(e.A);          // its dressing rides the piece down (Dressing.Follow)
                    break;
                case HlEv.ChunkLanded:
                    {
                        var foot = new Vector3(c.CentreX, c.MinY - c.Drop, c.CentreZ);
                        Bursts.Floor(foot.y - 1f);
                        Bursts.Emit(Burst.DustRing, foot, cue.Count, Vector3.zero, size);
                        Bursts.Emit(Burst.Shards, foot + Vector3.up * 2f, 24, Vector3.zero, size * 0.6f);
                        Dressing.OnChunkLanded(e.A);            // the dressing that rode it down goes with it
                        Dressing.RubbleAt(foot, size);          // look 5: the fallen piece leaves rubble
                        break;
                    }
            }
        }

        // Where an event's effect plays. A kill plays where the enemy died: the sim removes dead enemies before the view
        // reads the event, so it comes from the event (X, CentreY, Z), never from the list (kr0 2026-11-07: the death burst
        // played at the mech's feet). The other enemy events follow the live enemy and fall back to the event's own position.
        public static Vector3 Where(in HlEvent e, Raid raid, int local = 0)
        {
            switch (e.Type)
            {
                case HlEv.Shot: return new Vector3(e.X2, e.Y2, e.Z2);
                case HlEv.EnemyShot: case HlEv.EnemySpawn: case HlEv.Heavy: case HlEv.ScrapDropped: return new Vector3(e.X, e.Y, e.Z);
                case HlEv.TickBeep: case HlEv.TickBoom: case HlEv.SniperHop: case HlEv.SniperCrouch: case HlEv.SniperLand:
                case HlEv.MortarLaunch: case HlEv.MortarImpact: case HlEv.WinchHook: case HlEv.CrateDropped: case HlEv.CratePicked: case HlEv.CrateOpened: case HlEv.CrateLost: case HlEv.PodTaken: case HlEv.PodLanded: return new Vector3(e.X, e.Y, e.Z);
                case HlEv.EnemyKilled: return new Vector3(e.X, e.Y, e.Z);
                case HlEv.EnemyHit: case HlEv.EnemyLanded: case HlEv.WalkerTell: case HlEv.WalkerCharge:
                case HlEv.Knock: case HlEv.KnockImpact: case HlEv.Stagger: case HlEv.Marked:
                    foreach (var en in raid.Enemies) if (en.Id == e.A) return new Vector3(en.X, en.CentreY, en.Z);
                    return new Vector3(e.X, e.Y, e.Z);
                case HlEv.ChunkDamaged: case HlEv.ChunkStage: case HlEv.ChunkBroken: case HlEv.ChunkCreak: case HlEv.ChunkFall: case HlEv.ChunkLanded:
                    if (e.A >= 0 && e.A < raid.District.Chunks.Count) { var c = raid.District.Chunks[e.A]; return new Vector3(c.CentreX, c.CentreY - c.Drop, c.CentreZ); }
                    return Feet(raid, local);
                // a mech's own events play on that mech (A is its index), never on P1 (co-op: P2-P4 deaths burst on P1)
                case HlEv.MechDead: case HlEv.Dash: case HlEv.Jet: case HlEv.LedgeVault: case HlEv.Overheat: case HlEv.Repaired: case HlEv.Overclock: case HlEv.OverclockEnd: return new Vector3(e.X, e.Y, e.Z);
                case HlEv.ChargeStart:
                    if (e.B == 1 && raid.BossLandAt >= 0) return new Vector3(raid.BossLandX, raid.BossLandY, raid.BossLandZ);   // GDD-D116: the landing is at the marked spot
                    return new Vector3(e.X, e.Y, e.Z);
                case HlEv.ExtractOpen: case HlEv.Activated: return new Vector3(e.X, e.Y, e.Z);      // the extraction point
                case HlEv.BossIncoming: case HlEv.SmashTell: case HlEv.Smash: case HlEv.Shockwave: case HlEv.Ricochet: case HlEv.PropagandaDown: return new Vector3(e.X, e.Y, e.Z);   // round 2 (and the torn board's centre): the marker, the ring, the impact, the wave, the plate
                case HlEv.BossLeap: case HlEv.BossLeapLand: case HlEv.Wreck: return new Vector3(e.X, e.Y, e.Z);   // kr0 2026-11-18: the take-off, the landing, the fire
                case HlEv.BossGrab: case HlEv.BossThrowTell: case HlEv.BossThrow: case HlEv.LobImpact: case HlEv.BossGripBreak: return new Vector3(e.X, e.Y, e.Z);   // GDD-D111: the drone, the aim ring, the release, the burst
                case HlEv.Tandem: case HlEv.Revived: return new Vector3(e.X, e.Y, e.Z);
                case HlEv.UplinkSecure: case HlEv.SurgeSlam: case HlEv.SpearThrow: case HlEv.BossBlockDrop: case HlEv.LibSegment: case HlEv.BusterBlast: case HlEv.BossBlockTell: case HlEv.BossBlockUp: case HlEv.ZoneGrown: return new Vector3(e.X, e.Y, e.Z);   // juice run 2026-12-07: the blast point, the Juggernaut, the zone's centre (not the pilot's feet)
                case HlEv.WardenBarrage:                                            // the stacks fire: the sound is at the Warden, not at the line it aims at
                    foreach (var en in raid.Enemies) if (en.Id == e.A) return new Vector3(en.X, en.Y + Hardlight.Sim.HlWarden.Height, en.Z);
                    return new Vector3(e.X, e.Y, e.Z);
                case HlEv.WardenShellRing: case HlEv.WardenShell: case HlEv.WardenClawTell: case HlEv.WardenClaw: case HlEv.WardenStompTell: case HlEv.WardenStomp:
                case HlEv.WardenHatch: case HlEv.WardenLegBreak: case HlEv.WardenCollapse: case HlEv.RiderFall: case HlEv.WardenPlatformBreak:
                case HlEv.DeckSmashTell: case HlEv.DeckSmash: case HlEv.DeckLand:
                    return new Vector3(e.X, e.Y, e.Z);                               // GDD-D133, D134: each carries its own point (a ring, the arc, a leg, the seat, the span, the landing)
                case HlEv.MechHit: case HlEv.RingStart: case HlEv.HeavyDenied: case HlEv.Combo: case HlEv.Cooled: case HlEv.Landed: return MechAt(raid, e.A, local);
                default:
                    {
                        int m = Hardlight.Runtime.PilotScope.MechOf(e);                // a pilot's own event happens at that pilot's mech
                        return Feet(raid, m >= 0 && m < raid.Mechs.Count ? m : local);
                    }
            }
        }

        static Vector3 Feet(Raid raid, int i) { var m = raid.Mechs[Clamp(raid, i)]; return new Vector3(m.X, m.Y, m.Z); }
        static Vector3 MechAt(Raid raid, int idx, int local) { foreach (var m in raid.Mechs) if (m.Idx == idx) return new Vector3(m.X, m.Y, m.Z); return Feet(raid, local); }
        static int Clamp(Raid raid, int i) => i >= 0 && i < raid.Mechs.Count ? i : 0;
        static float MechY(Raid raid, int i) => raid.Mechs[Clamp(raid, i)].Y;
        static Vector3 Aim(Raid raid, int i) { var m = raid.Mechs[Clamp(raid, i)]; return new Vector3(Mathf.Sin(m.Aim), 0, Mathf.Cos(m.Aim)); }

        int Nearest(Raid raid, Vector3 at, float within)
        {
            int best = -1; float bd = within * within;
            foreach (var en in raid.Enemies)
            {
                if (!en.Alive) continue;
                float dx = en.X - at.x, dy = en.CentreY - at.y, dz = en.Z - at.z, d = dx * dx + dy * dy + dz * dz;
                if (d < bd) { bd = d; best = en.Id; }
            }
            return best;
        }

        /// A held beat for the local pilot's lens and mech only (no enemy view held): the thrown drone's burst on the pilot it hit. Capped and dropped like every hold.
        public void HoldFrame(float seconds) => HitStop(seconds, -1);

        void HitStop(float seconds, int enemy)
        {
            seconds = FeelSettings.HitStop(seconds);
            if (seconds <= 0) return;
            holdT = Mathf.Max(holdT, seconds);
            CameraFx.Hold(seconds);
            holdEnemy = enemy; holdMech = true;
            foreach (var v in runner.Actors.EnemyViews) if (v.Id == enemy) { holdEnemyPos = v.transform.position; holdEnemyRot = v.transform.rotation; }
            var b = runner.Actors.Mechs.Count > Local ? runner.Actors.Mechs[Local].Breaker : null;
            if (b != null) { holdMechPos = b.transform.position; b.enabled = false; }
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.f8Key.wasPressedThisFrame)
            {
                FeelSettings.Reduced = !FeelSettings.Reduced;
                PlayerPrefs.SetInt(FeelSettings.Key, FeelSettings.Reduced ? 1 : 0);
                Hud.Toast(FeelSettings.Reduced ? "Reduced effects: on (F8)" : "Reduced effects: off (F8)");
            }
            if (runner.Raid != seenRaid && runner.Raid != null && (runner.Game == null || runner.Game.WorldShown))
            {
                seenRaid = runner.Raid;
                Bursts.Clear(); CameraFx.Clear(); Hud.Clear(); knocks.Clear(); Audio.StopHum(); tellVoices.Clear(); Audio.StopAll(Sfx.SniperLaser); Round2.Clear(); Power.Clear(); Blackout.Clear(); Off.Clear(); Dash.Clear(); Creak.Clear(); Warden.Clear(); SafeShade.Clear(); Deck.Clear(); Tandem.Clear(); Throw.Clear(); chargeVoice.Clear(); uplink.Clear(); if (drone.isPlaying) drone.Stop(); if (holdTone.isPlaying) holdTone.Stop(); holdT = 0; easeT = 0; RestoreMech();
                // (the graded-material sets are reset by ActorViews.Init, which also rebuilds the shared enemy materials and the pool: one owner)
                Dressing.Build(runner.Raid.District, runner.Seed);
                Hardlight.Runtime.Dressing.UndercityLandmark.Mount(Dressing.transform, runner.Raid.District);   // the Undercity's State hologram and ad screens (S9, view only)
                Hardlight.Runtime.Dressing.UndercityEdge.Mount(Dressing.transform, runner.Raid.District);   // the Undercity's map edge: shutters, checkpoints, parapet (wave 2, view only)
                if (runner.Chase != null) runner.Chase.Pitch = runner.Chase.View == CameraView.TopDown ? HlInput.TopPitch : HlLook.StartPitch;   // Top-down: the free cursor's fixed tilt (the wheel changes it)
            }
        }

        void LateUpdate()
        {
            if (runner.Raid == null) return;
            if (runner.Chase != null && runner.Cam != null && runner.Chase.Netsight <= 0f) Bursts.ClearLens(runner.Cam.transform.position, runner.Chase.Pivot);   // no debris between the lens and the mech
            if (holdT > 0)
            {
                holdT -= Time.unscaledDeltaTime;
                foreach (var v in runner.Actors.EnemyViews) if (v.Id == holdEnemy) v.transform.SetPositionAndRotation(holdEnemyPos, holdEnemyRot);
                if (holdMech && runner.Actors.Mechs.Count > Local && runner.Actors.Mechs[Local].Breaker != null) runner.Actors.Mechs[Local].Breaker.transform.position = holdMechPos;
                if (holdT <= 0) { easeT = HoldEaseOut; easeEnemy = holdEnemy; RestoreMech(); }
            }
            else if (easeT > 0)
            {
                easeT -= Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(easeT / HoldEaseOut));
                foreach (var v in runner.Actors.EnemyViews)
                    if (v.Id == easeEnemy) v.transform.SetPositionAndRotation(Vector3.Lerp(holdEnemyPos, v.transform.position, k), Quaternion.Slerp(holdEnemyRot, v.transform.rotation, k));
                if (runner.Actors.Mechs.Count > Local && runner.Actors.Mechs[Local].Breaker != null)
                {
                    var t = runner.Actors.Mechs[Local].Breaker.transform;
                    t.position = Vector3.Lerp(holdMechPos, t.position, k);
                }
            }
            if (runner.Actors.Mechs.Count > Local) { var mv = runner.Actors.Mechs[Local]; Dressing.Tick(Vector3.Lerp(mv.Prev, mv.Cur, runner.Alpha)); }
            Dressing.Follow(runner.Alpha);
            TickExtract();
            TickCountdown();
            TickOverheat();
            Hud.Tick(TorsoScreen(), runner.Raid.State == RaidState.Playing && !runner.Paused && !runner.Raid.Mechs[Local].Dead);
        }

        // GDD-D265: the shared extract countdown, one heavier beat per whole second (4..1; the event itself is the 5). Read from sim state, so a pause or a reload stays right.
        int countdownLast;
        void TickCountdown()
        {
            var raid = runner.Raid;
            if (raid.Phase != ExtractPhase.Secure || raid.ExtractLingerAt < 0) { countdownLast = 0; return; }
            if (countdownLast == 0) countdownLast = ExtractCues.CountdownSeconds;
            int n = ExtractCues.TickerBeat(raid.ExtractLingerLeft, countdownLast);
            if (n == 0) return;
            countdownLast = n;
            var c = ExtractCues.Beat(n);
            Audio.Play(c.Sound, c.Volume, c.Pitch, null);
            CameraFx.Shake.Add(c.Trauma);
            if (c.Punch != 0f) CameraFx.Punch(c.Punch);
        }

        // kr0 report 8adc17c1: a locked frame vents steam off its back for the whole lockout (OverheatFeel), every pilot's, so a partner's reads too.
        readonly float[] ventT = new float[8];
        void TickOverheat()
        {
            var raid = runner.Raid; var views = runner.Actors.Mechs;
            for (int i = 0; i < raid.Mechs.Count && i < ventT.Length; i++)
            {
                var m = raid.Mechs[i];
                if (m.Dead || runner.Paused || i >= views.Count) { ventT[i] = 0f; continue; }
                int n = OverheatFeel.Puffs(ref ventT[i], Time.deltaTime, m.Over, raid.Rules.HeatLockout, FeelSettings.Reduced);
                if (n <= 0) continue;
                var at = Vector3.Lerp(views[i].Prev, views[i].Cur, runner.Alpha) + Vector3.up * OverheatFeel.VentY;
                Bursts.Emit(Burst.Steam, at, n, Vector3.up, 1f);
            }
        }

        // The extraction point's running pieces, from sim state each frame: the charge drone (on through the charge, pitch from the percent,
        // a stutter while nobody is inside, silent while the game is paused) and the district's beacon and floor ring.
        void TickExtract()
        {
            var raid = runner.Raid;
            bool on = ExtractFeel.DroneOn(raid) && !runner.Paused;
            if (on)
            {
                bool paused = raid.InsideCount() == 0;
                drone.pitch = ExtractFeel.DronePitch(raid.Charge * 100f) * PowerFx.BreathPitch(Audio.Breath);
                drone.volume = ExtractFeel.DroneVolume * ExtractFeel.DroneGain(Time.unscaledTime, paused) * Audio.Master;
                if (!drone.isPlaying) drone.Play();
            }
            else if (drone.isPlaying) drone.Stop();
            // the hold tone: while my E hold counts, climbing with the fill; a let-go cuts it (HoldLost's down-blip plays from the cue map)
            var me = raid.Mechs.Count > Local ? raid.Mechs[Local] : null;
            bool tone = UplinkFeel.ToneOn(raid, me) && !runner.Paused && !AudioGate.Muted;
            if (tone)
            {
                holdTone.pitch = UplinkFeel.TonePitch(ExtractHud.HoldFill(me, raid.Rules, runner.Alpha * FixedClock.Dt)) * PowerFx.BreathPitch(Audio.Breath);
                holdTone.volume = UplinkFeel.ToneVolume * Audio.Master;
                if (!holdTone.isPlaying) holdTone.Play();
            }
            else if (holdTone.isPlaying) holdTone.Stop();
            if (runner.DistrictView != null) runner.DistrictView.TickExtract(raid, runner.Cam, Time.unscaledTime);
        }

        void RestoreMech()
        {
            if (!holdMech) return;
            holdMech = false; holdEnemy = -1;
            var m = runner.Raid.Mechs[Local];
            if (runner.Actors.Mechs.Count > Local && runner.Actors.Mechs[Local].Breaker != null && !m.Dead) runner.Actors.Mechs[Local].Breaker.enabled = true;
        }

        // Where the torso points: from the muzzle along the torso's (interpolated) yaw and pitch, as far as the aim point.
        Vector3? TorsoScreen()
        {
            var raid = runner.Raid; var m = raid.Mechs[Local];
            if (runner.Actors.Mechs.Count <= Local) return null;
            var mv = runner.Actors.Mechs[Local];
            float yaw = Mathf.LerpAngle(mv.PrevAim * Mathf.Rad2Deg, mv.CurAim * Mathf.Rad2Deg, runner.Alpha) * Mathf.Deg2Rad;
            Raid.Muzzle(m, out float mx, out float my, out float mz, raid.Move);
            var from = new Vector3(mx, my, mz);
            float dist = Mathf.Max(8f, Vector3.Distance(from, new Vector3(m.AimX, m.AimY, m.AimZ)));
            float cp = Mathf.Cos(m.AimPitch);
            var dir = new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(m.AimPitch), Mathf.Cos(yaw) * cp);
            return runner.Cam.WorldToScreenPoint(from + dir * dist);
        }
    }
}
