using System;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>GDD-D208's numbers (architect defaults; kr0 settles them in play).</summary>
    public static class LibTune
    {
        public const float Radius = 25f;             // the zone's radius when the map's mark carries none (the Undercity's carries 25)
        public const int Segments = 5;               // one segment a wave
        public const int FirstLightSegments = 3;     // GDD-D251 (kr0 2026-12-01): the First Light mission only is three waves and three segments (RaidSpec.FirstLight)
        public const float SegmentTime = 20f;        // seconds of the whole team inside to fill one segment (100 s in all; 60 s in First Light; GDD-D227, kr0 2026-11-30: was 30, 150 s)
        public const float ContestFor = 15f;         // EX-3: a wave unit stops contesting once it has stood this long inside
        public const float Breather = 8f;            // after a wave ends, from wave 3 on
        public const float EarlyBreather = 5f;       // GDD-D242: after waves 1 and 2 (the lessons), shorter
        public const int EarlyWaves = 2;             // ... the waves it follows
        public const float CallAhead = 3f;           // GF-8: a wave's sector is called this long before it lands
        public const float StartAfter = 12f;         // wave 1 is called on the first zone entry, or this long after the drop or the training (GDD-D242: was 20)
        public const float RingLo = 55f, RingHi = 80f;    // a wave lands this far from the zone's centre (GDD-D227: was 60 to 100; the cameras at 30 to 55 m stay inside)
        public const int Sectors = 3;                // 120 degree sectors; each wave from another than the last
        public const float CallR = 80f;              // the called point (LibIncoming's X, Z): the sector's middle this far out
        public const int Bounty = 30;                // LIBERATED: scrap x the alert's scrap scale, to every living pilot, once a run
        public const float PodLo = 30f, PodHi = 55f; // pods land this far from the zone's centre (kr0 2026-12-02, report 4f15e796: "move the repair pods further from the hill"; was 15 to 40)
        public const int FirstLightLateFromWave = 2;   // kr0 2026-12-01 (D251): in the three-wave First Light mission the time counts double from wave 2's end
        public const int LateFromWave = 4;           // Crackdown time counts double (HlTune.CrackLateMul) from this wave's end
        public const int VaultBand = 2;              // the one vault band a Liberation opens (default, a kr0 question)
        public const float CamPatrolLo = 12f, CamPatrolHi = 40f;   // kr0 2026-12-02: a broken camera calls a patrol down this far from it (the Crackdown's group, 2 to 4 units)
        public const int CamPatrolMin = 2, CamPatrolMax = 4;
        public const int Cameras = 3;                // GDD-D214: the State cameras by the zone (the map's lib-camera marks); all down before LIBERATED
    }

    public sealed partial class Enemy
    {
        /// <summary>GDD-D208 (EX-3): seconds this wave unit has contested the Liberation zone; at LibTune.ContestFor it stops contesting for good.
        /// Hashed only in a Liberation, only once above 0.</summary>
        public float LibIn;
    }

    // GDD-D208 Liberation (King of the Hill): a hand-placed zone (the map's Liberation mark) held through five waves (three in the First Light mission, GDD-D251). Each wave is called 3 s
    // ahead from another 120 degree sector and lands 60 to 100 m round the zone. The zone fills in five 20 s segments (three in First Light) at the share of living
    // mechs inside (as the Uplink charge), pauses with nobody inside or while a wave unit on the ground contests it, and never drains. Wave n
    // ends only when its kill count is met AND segment n is full (the fill stops at the segment's end until then), then a breather (5 s after waves 1 and 2, GDD-D242; 8 s from wave 3).
    // At 100% with the last wave (3) ended AND every State camera by the zone down (GDD-D214, checked every tick) the block is LIBERATED: the bounty, no
    // more patrols, the usual 6 s Extract prompt. The cameras break any time (one hit, as a vault camera: RaidVaults.camRay and camBlast); a full
    // bar with a camera standing holds full, needs nobody inside, and the Crackdown keeps landing patrols (counting double, as after wave 4). No relays (initRelays is the
    // Uplink's), no terminal, no boss; only band 2's vault opens (RaidVaults.VaultShut). Every draw comes from the raid Rng in tick order.
    public sealed partial class Raid
    {
        public bool HasLibZone;                       // the map has the Liberation mark (else the zone falls back to the extraction point)
        public float LibX, LibY, LibZ, LibR;          // the zone: centre on its floor, radius
        public float LibFill;                         // 0..1, five segments (three in First Light); never drains
        public int LibWavesEnded;                     // waves ended (kill count met and segment full)
        public bool Liberated;                        // 100% with the last wave (3) ended
        public bool LibStarted;                       // wave 1 has been called
        public int LibNext;                           // the wave called and not landed yet (0 none)
        public int LibCallAt = -1;                    // the tick it lands (beginWave)
        public int LibSector = -1;                    // the sector of the wave called or in play (0 to 2; -1 none yet)
        public int LibBounty;                         // scrap each living pilot got at LIBERATED (0 before)
        /// <summary>GDD-D214: State cameras by the zone broken so far, the tick of the last (-1 none). Views poll and compare, or take HlEv.LibCamBroken.</summary>
        public int LibCamsBroken { get; private set; }
        public int LastLibCamTick { get; private set; } = -1;
        int libCamPatrolMask;                         // kr0 2026-12-02: cameras broken whose patrol has not landed yet (bit per camera; drained in the same or next tick)
        bool libCamsAsked;                            // HlEv.LibCamsWait said (once: the fill full and the last wave ended with a camera standing)
        /// <summary>GDD-D214: State cameras by the zone still standing (0 on any raid but a Liberation).</summary>
        public int LibCamsLeft { get { var cs = LibCameras; int n = 0; for (int i = 0; i < cs.Count; i++) if (!cs[i].Broken) n++; return n; } }
        /// <summary>GDD-D214 (4): the fill is full and wave 5 has ended, but a camera stands: "BREAK THE CAMERAS".</summary>
        public bool LibCamsWait => !Liberated && LibWavesEnded >= LibWaveCount && LibCamsLeft > 0;
        /// <summary>Living mechs inside and wave units contesting, as of this tick's fill step (the views and the HUD line).</summary>
        public int LibInside { get; private set; }
        public int LibContesting { get; private set; }
        int libSegShown, libLast = -1;
        bool libContested;

        /// <summary>The waves this Liberation runs: its rules' rows.</summary>
        public int LibWaveCount => Rules.Waves.Length;   // 5, or 3 in the First Light mission (RulesProfile.ForFirstLight)
        /// <summary>The zone bar's segments, one a wave: 5, or 3 in the First Light mission.</summary>
        public int LibSegmentsTotal => Spec.FirstLight ? LibTune.FirstLightSegments : LibTune.Segments;
        /// <summary>GDD-D251: this raid is the First Light mission (a Liberation whose spec says so).</summary>
        public bool LibFirstLight => Spec.Kind == RaidKind.Liberation && Spec.FirstLight;
        /// <summary>Segments full (0 to 5, 3 in First Light).</summary>
        public int LibSegments => Math.Min(LibSegmentsTotal, (int)Math.Floor(LibFill * LibSegmentsTotal + 1e-4f));
        /// <summary>The fill's cap now: the wave in play's segment end (0 before wave 1 lands).</summary>
        public float LibCap => Math.Min(1f, Math.Max(0, Wave) / (float)LibSegmentsTotal);
        /// <summary>The fill is held: somebody would fill it but a wave unit contests it.</summary>
        public bool LibHeld => LibContesting > 0;
        /// <summary>The wave in play has met its kill count (or has nothing left to kill) and waits on its segment: "HOLD THE ZONE".</summary>
        public bool LibWaveCleared { get; private set; }
        /// <summary>Seconds until the called wave lands (0 when none is called): the incoming tell.</summary>
        public float LibIncomingT => LibNext > 0 && LibCallAt >= 0 ? Math.Max(0, LibCallAt - Tick) * FixedClock.Dt : 0f;
        /// <summary>A Liberation that extracted LIBERATED: the op's Crackdown meter goes back to 0 (Campaign.EndCrack's reset, GDD-D208 EX-5/GF-5).</summary>
        /// <summary>GDD-D281: First Light wave 3's tick packs still to land, their size and code, and the wave time (WaveT) the next lands at.</summary>
        public int FlPacksLeft { get; private set; }
        int FlPackSize; byte FlPackCode; float FlPackAt;
        public bool CrackdownResets => Spec.Kind == RaidKind.Liberation && Liberated && State == RaidState.Extracted;

        // From the constructor, before the mechs are placed: the zone from the map's mark (or the extraction point), and the Liberation insertion.
        void initLiberation(ref float ix, ref float iz)
        {
            foreach (var m in Level.Marks)
            {
                if (m.Kind != MarkKind.Liberation) continue;
                HasLibZone = true;
                LibX = m.X + 0.5f; LibZ = m.Z + 0.5f;
                LibR = m.Holds != null && m.Holds.Length > 0 && m.Holds[0] > 0 ? m.Holds[0] : LibTune.Radius;
                LibY = FloorAt(LibX, LibZ, 0.5f, m.Y + 4f);
                if (m.Holds != null && m.Holds.Length >= 3) { ix = m.Holds[1] + 0.5f; iz = m.Holds[2] + 0.5f; }
                if (Spec.FirstLight && m.Holds != null && m.Holds.Length >= 3)   // kr0 2026-12-02: First Light's zone is the area just outside the drop (the Krew garage side): the insertion's street, not the market square
                {
                    LibX = ix + FlTune.ZoneFromInsert; LibZ = iz; LibY = FloorAt(LibX, LibZ, 0.5f, m.Y + 4f);
                }
                return;
            }
            LibX = ExtractX; LibY = ExtractY; LibZ = ExtractZ; LibR = LibTune.Radius;   // a map without the mark (not the Undercity): the zone sits on the extraction point
        }

        /// <summary>The living mech is in the Liberation zone: within LibR of the centre, standing within HlTune.ZoneHeight of its floor or in the
        /// air over it up to HlTune.ZoneAirCeiling (the Uplink zone's band).</summary>
        public bool InLibZone(Mech q)
        {
            if (q.Dead || Dist2(q.X, q.Z, LibX, LibZ) > LibR * LibR) return false;
            float up = q.Y - LibY;
            return up >= -HlTune.ZoneHeight && up <= (q.Grounded ? HlTune.ZoneHeight : HlTune.ZoneAirCeiling);
        }

        /// <summary>The enemy contests the zone now: a living, landed hostile on the ground inside it, under its ContestFor clock. Hostiles are the
        /// wave's units, its spilled units (still up after the kill count was met: still on the ground, and the 15 s clock rules out a softlock)
        /// and Crackdown patrols (kr0's correction to D208: "like any ground unit, under the 15 s rule"). Air drones, latched ticks, parts and
        /// units past ContestFor never contest.</summary>
        public bool LibContests(Enemy e)
        {
            if (!e.Alive || e.Dropping || e.LibIn >= LibTune.ContestFor || !libHostile(e)) return false;
            if (e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Part || e.Kind == EnemyKind.Tick && e.Latch >= 0) return false;
            if (Dist2(e.X, e.Z, LibX, LibZ) > LibR * LibR) return false;
            float up = e.Y - LibY;
            return up >= -HlTune.ZoneHeight && up <= HlTune.ZoneHeight;
        }

        // A wave unit, a spilled one or a Crackdown patrol (a patrol is Trickle and Crack); never a called drone or a garrison response.
        static bool libHostile(Enemy e) => !e.Called && e.RespOf < 0 && (!e.Trickle || e.Crack) && e.Tut == 0;   // GDD-D213: a training unit never contests

        // ---- once a tick (updateObjective)

        /// <summary>Dev only (the console's `win`, solo): while on, every landed enemy dies each second so the last wave ends and the mission is liberated. Not hashed, never set in play.</summary>
        public bool DevAutoWin;

        /// <summary>Dev only (the console's `win`): skip to the last wave, break the cameras, fill the zone, put the pilot in it and let the field die, so the mission ends as a victory.</summary>
        public void DevLibWin()
        {
            if (Spec.Kind != RaidKind.Liberation) return;
            DevLibJump(LibWaveCount);   // First Light: skips the training and the hunt too
            DevLibCamBreak(-1, 0); DevLibFill(1f);
            if (Mechs.Count > 0 && !Mechs[0].Dead) DevTeleport(Mechs[0], LibX, LibZ, LibY);
            DevAutoWin = true;
        }

        void updateLiberation(float dt)
        {
            if (DevAutoWin && Tick % 60 == 0 && !Liberated) foreach (var e in Enemies.ToArray()) if (e.Alive && !e.Dropping) DevKill(e);
            if (State != RaidState.Playing || Liberated) return;
            if (FlPre) return;   // kr0 2026-12-02: First Light's beats, SCOUT and HUNT come first (RaidFirstLight): no fill, no wave, no camera patrol
            if (libCamPatrolMask != 0) libCamPatrols();
            libFillStep(dt);
            if (LibWavesEnded >= LibWaveCount)   // GDD-D214 (3, 4): every wave ended; the bar holds full until the last camera falls
            {
                if (LibFill >= 1f - 1e-5f && LibCamsLeft == 0) liberate();
                return;
            }
            if (!LibStarted)
            {
                if (TutActive) return;   // GDD-D213 (3): no wave is called while First Light's beats run
                int from = LibFirstLight ? FlHuntClearedTick : TutDoneTick;   // kr0 2026-12-02: First Light's wave 1 counts from the cleared hunt
                float since = from >= 0 ? (Tick - from) * FixedClock.Dt : Clock;   // ... and the StartAfter (12 s) count from their end
                if (since >= LibTune.StartAfter || LibInside > 0) { LibStarted = true; libCall(1); }
                return;
            }
            if (LibNext > 0)
            {
                if (Breather > 0) Breather = Math.Max(0f, Breather - dt);
                if (Tick >= LibCallAt) { int n = LibNext; LibNext = 0; LibCallAt = -1; LibWaveCleared = false; beginWave(n); }
                return;
            }
            if (Breather > 0)
            {
                Breather -= dt;
                if (Breather <= LibTune.CallAhead) libCall(Wave + 1);
                return;
            }
            libWaveStep(dt);
        }

        // The fill: up to the wave in play's segment end, at the share of living mechs inside, paused with nobody inside or a contesting unit.
        void libFillStep(float dt)
        {
            int living = 0, inside = 0, contest = 0;
            foreach (var q in Mechs) { if (q.Dead) continue; living++; if (InLibZone(q)) inside++; }
            foreach (var e in Enemies) if (LibContests(e)) { e.LibIn += dt; contest++; }
            LibInside = inside; LibContesting = contest;
            bool held = contest > 0 && inside > 0;
            if (held != libContested) { libContested = held; Emit(HlEv.LibContested, held ? 1 : 0, contest, LibX, LibY, LibZ); }
            float cap = LibCap;
            if (living > 0 && inside > 0 && contest == 0 && LibFill < cap)
            {
                LibFill = Math.Min(cap, LibFill + dt / (LibTune.SegmentTime * LibSegmentsTotal) * inside / living);
                if (cap - LibFill < 1e-5f) LibFill = cap;
            }
            int seg = LibSegments;
            if (seg > libSegShown) { libSegShown = seg; Emit(HlEv.LibSegment, seg, Wave, LibX, LibY, LibZ, LibFill); }
        }

        // Calls wave n: picks its sector (another than the last; wave 1's at random), says where, and lands it CallAhead later.
        void libCall(int n)
        {
            LibNext = n; LibCallAt = Tick + Ticks(LibTune.CallAhead);
            LibSector = libLast < 0 ? Rng.Range(0, LibTune.Sectors) : (libLast + 1 + Rng.Range(0, LibTune.Sectors - 1)) % LibTune.Sectors;
            libLast = LibSector;
            SectorPoint(LibSector, LibTune.CallR, out float cx, out float cz);
            Emit(HlEv.LibIncoming, n, LibSector, cx, LibY, cz, LibTune.CallAhead);
        }

        /// <summary>The middle of sector s (0 to 2, counter-clockwise from +x in the x-z plane) r metres out from the zone's centre.</summary>
        public void SectorPoint(int s, float r, out float x, out float z)
        {
            float a = (s + 0.5f) * (2f * (float)Math.PI / LibTune.Sectors);
            x = LibX + DetMath.Cos(a) * r; z = LibZ + DetMath.Sin(a) * r;
        }

        /// <summary>The sector (0 to 2) a point lies in, seen from the zone's centre.</summary>
        public int SectorOf(float x, float z)
        {
            float a = DetMath.Atan2(z - LibZ, x - LibX);
            if (a < 0) a += 2f * (float)Math.PI;
            int s = (int)(a / (2f * (float)Math.PI / LibTune.Sectors));
            return Math.Max(0, Math.Min(LibTune.Sectors - 1, s));
        }

        // The wave in play: the queue released one stagger apart (wave 4 and 5 in groups, a lull between), its stragglers marked; it ends on its
        // kill count AND a full segment.
        void libWaveStep(float dt)
        {
            WaveT += dt; Stats.At(0, Row).Time += dt;
            int alive = 0; foreach (var e in Enemies) if (isWaveUnit(e)) alive++;
            if (WaveKills >= WaveQuota && (alive > 0 || Unlanded > 0))
            {
                // the count is met: nothing more of this wave lands; its units still up spill over and keep hunting (as GDD-D171's kill waves)
                Queue.Clear(); Held.Clear(); LullT = 0; FlPacksLeft = 0;
                foreach (var e in Enemies) if (isWaveUnit(e)) e.Spill = true;
                alive = 0;
            }
            if (FlPacksLeft > 0 && WaveT >= FlPackAt)   // GDD-D281: the next spaced tick pack joins the drop list
            {
                FlPacksLeft--; FlPackAt += FlTune.Wave3PackGap; TailT = 0;
                if (Queue.Count == 0) SpawnT = 0;
                for (int k = 0; k < FlPackSize; k++) Queue.Add(FlPackCode);
            }
            if (Queue.Count > 0)
            {
                if ((SpawnT -= dt) <= 0)
                {
                    SpawnT = Rules.WaveStagger; byte k = Queue[0]; Queue.RemoveAt(0); Spawn(k);
                    if (CodeOf(k) == 4 && Queue.Count > 0 && CodeOf(Queue[0]) == 4) SpawnT = HlRoster.TickPackGap;   // a tick pack lands together
                }
            }
            else if (alive == 0 && Held.Count > 0)
            {
                if (LullT <= 0) LullT = HlTune.Wave4Lull;
                else if ((LullT -= dt) <= 0)
                {
                    LullT = 0; SpawnT = 0; TailT = 0;
                    while (Held.Count > 0) { byte k = Held[0]; Held.RemoveAt(0); if (k == 255) { if (Queue.Count > 0) break; continue; } Queue.Add(k); }
                }
            }
            else if (alive > 0 && (Math.Min(alive, KillsLeft) <= HlTune.MarkLast || (TailT += dt) >= HlTune.CloseInAfter))
                foreach (var e in Enemies) if (isWaveUnit(e) && !e.Marked) { e.Marked = true; Emit(HlEv.Marked, e.Id, 0, e.X, e.Y, e.Z); }
            bool cleared = WaveKills >= WaveQuota || Unlanded == 0 && alive == 0;
            LibWaveCleared = cleared;
            if (cleared && LibFill >= LibCap - 1e-5f) libEndWave();
        }

        void libEndWave()
        {
            LibWavesEnded = Wave; LibWaveCleared = false; TailT = 0;
            Emit(HlEv.WaveCleared, Wave);
            Emit(HlEv.LibWave, Wave, LibSegments, LibX, LibY, LibZ, LibFill);
            if (Wave >= LibWaveCount)
            {
                int left = LibCamsLeft;
                if (left == 0) { liberate(); return; }
                if (!libCamsAsked) { libCamsAsked = true; Emit(HlEv.LibCamsWait, left, LibTune.Cameras, LibX, LibY, LibZ, LibFill); }   // GDD-D214 (4)
                return;
            }
            reviveCheck();   // G: a down partner comes back at a wave's end, as at the Uplink's clears
            Breather = Wave <= LibTune.EarlyWaves ? LibTune.EarlyBreather : LibTune.Breather;   // GDD-D242
        }

        // 100% and the last wave ended: the bounty once (to every living pilot, into mission scrap: the Sweep share applies when the mission banks),
        // then the usual Extract prompt; no patrol lands from here (crackPatrol).
        void liberate()
        {
            if (Liberated) return;
            Liberated = true;
            if (LibFirstLight && FlPhase != FlPhase.Extract) flEnter(FlPhase.Extract);   // kr0 2026-12-02: the extract prompt follows the same tick
            Queue.Clear(); Held.Clear(); LullT = 0; FlPacksLeft = 0;
            int pay = (int)Math.Floor(LibTune.Bounty * LevelScale.Scrap(Rules, LevelNo) + 0.5f), n = 0;
            LibBounty = pay;
            foreach (var q in Mechs) { if (q.Dead) continue; q.Scrap += pay; Stats.At(q.Idx, Row).ScrapPay += pay; n++; }
            Emit(HlEv.Liberated, pay, n, LibX, LibY, LibZ);
            beginChoose();
        }

        // ---- where a Liberation's waves and pods land

        // A wave's drop: LibTune.RingLo to RingHi from the centre in the called sector (wave 1 also in sight of the zone), on a node a walker can
        // walk from, never within HlTune.SpawnNear of a living mech. Wider passes drop sight, then the sector, then widen the ring. -1: none.
        internal int pickLibRing(bool walks)
        {
            bool first = Wave <= 1;
            for (int pass = 0; pass < 4; pass++)
            {
                if (pass == 1 && !first) continue;
                float lo = pass < 3 ? LibTune.RingLo : LibTune.RingLo * 0.75f, hi = pass < 3 ? LibTune.RingHi : LibTune.RingHi * 1.4f;
                float lo2 = lo * lo, hi2 = hi * hi, near2 = HlTune.SpawnNear * HlTune.SpawnNear;
                cands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n]) continue;
                    float d2 = Dist2(Nav.NX[n], Nav.NZ[n], LibX, LibZ);   // where a drop lands (dropIn takes the node's x, z)
                    if (d2 < lo2 || d2 > hi2) continue;
                    if (pass < 2 && LibSector >= 0 && SectorOf(Nav.NX[n], Nav.NZ[n]) != LibSector) continue;
                    if (walks && Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    bool near = false;
                    foreach (var q in Mechs) if (!q.Dead && Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z) < near2) { near = true; break; }
                    if (near) continue;
                    if (pass == 0 && first && !Los(LibX, LibY + Move.EyeHeight, LibZ, Nav.NX[n] + 0.5f, Nav.NY[n] + 3f, Nav.NZ[n] + 0.5f)) continue;
                    cands.Add(n);
                }
                if (cands.Count > 0) return cands[Rng.Range(0, cands.Count)];
            }
            return -1;
        }

        // A pod: LibTune.PodLo to PodHi from the centre, near the zone's floor, clear of the mechs, on a node the flow reaches. -1: none.
        internal int libPodNode()
        {
            float lo2 = LibTune.PodLo * LibTune.PodLo, hi2 = LibTune.PodHi * LibTune.PodHi;
            for (int pass = 0; pass < 2; pass++)
            {
                podCands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n] || !nodeClearOfMechs(n)) continue;
                    float d2 = Dist2(Nav.NX[n], Nav.NZ[n], LibX, LibZ);
                    if (d2 < lo2 || d2 > hi2) continue;
                    if (pass == 0 && Math.Abs(Nav.NY[n] - LibY) > HlTune.ZoneHeight) continue;
                    if (Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    podCands.Add(n);
                }
                if (podCands.Count > 0) return podCands[Rng.Range(0, podCands.Count)];
            }
            return -1;
        }

        /// <summary>Dev and test hook (and the console's `wave N` in a Liberation): wave n lands now, from the next sector, as if waves 1 to n - 1 had
        /// ended: the living enemies, queue and pods cleared with no credit, the fill raised to their segments.</summary>
        public void DevLibJump(int n)
        {
            n = Math.Max(1, Math.Min(LibWaveCount, n));
            if (LibFirstLight && FlPre) DevFlClearHunt();   // the wave jump skips First Light's training and hunt
            Enemies.Clear(); Orbs.Clear(); Queue.Clear(); Held.Clear(); LullT = 0; Shells.Clear(); WardenShells.Clear();
            Choosing = false; Done = false; Liberated = false; libCamsAsked = false; clearPods();
            LibStarted = true; LibNext = 0; LibCallAt = -1; Breather = 0; LibWaveCleared = false;
            LibWavesEnded = n - 1; LibFill = Math.Max(LibFill, (n - 1) / (float)LibSegmentsTotal); libSegShown = LibSegments;
            LibSector = libLast < 0 ? 0 : (libLast + 1) % LibTune.Sectors; libLast = LibSector;
            beginWave(n);
        }

        // GDD-D214 (2): one hit breaks a Liberation camera (RaidVaults.camRay, camBlast): the vault camera's Crackdown noise, an event, nothing else
        // (a broken camera's sector is painted by the views; the next wave's side stays the draw at its call).
        void breakLibCam(VaultCamera c, int by)
        {
            if (!LibCamsShown) return;   // GDD-D213 (review minor 4): First Light's cameras cannot be hit before the box shows them
            c.Broken = true; c.BrokenBy = by; c.BrokenTick = Tick;
            LibCamsBroken++; LastLibCamTick = Tick;
            if (!LibFirstLight) CrackdownNoise(VaultTune.CamNoise);   // kr0 2026-12-02: in First Light the standing patrol drones are the alarm: no noise, no camera patrol
            if (!LibFirstLight) libCamPatrolMask |= 1 << Math.Min(30, c.Index);   // kr0 2026-12-02: the alarm calls a patrol (landed at the next updateLiberation, never inside the hit's own loop)
            Emit(HlEv.LibCamBroken, c.Index, by, c.X, c.Y, c.Z, LibCamsLeft, Grade.None, SectorOf(c.X, c.Z));
        }

        // kr0 2026-12-02: a broken State camera sounds the alarm and a patrol lands near it: the Crackdown's group for the tier (never an Elite), at least
        // CamPatrolMin and at most CamPatrolMax units; the First Light mission sends a pair of drones. Normal enemies: Crack and Trickle (not the wave quota),
        // they do not hold LIBERATED. Nothing lands while the dev freeze holds the enemies.
        readonly byte[] libCamKinds = new byte[LibTune.CamPatrolMax];
        void libCamPatrols()
        {
            var cs = LibCameras;
            for (int i = 0; i < cs.Count; i++)
            {
                int bit = 1 << Math.Min(30, cs[i].Index);
                if ((libCamPatrolMask & bit) == 0) continue;
                libCamPatrolMask &= ~bit;
                if (Dev.Freeze) continue;
                int tier = CrackdownTier, n;
                if (LibFirstLight) { n = LibTune.CamPatrolMin; for (int k = 0; k < n; k++) libCamKinds[k] = 0; }
                else
                {
                    n = HlTune.CrackGroupPlan(tier, LibTune.CamPatrolMax, int.MaxValue / 2, libCamKinds);
                    if (n < LibTune.CamPatrolMin) { n = LibTune.CamPatrolMin; for (int k = 0; k < n; k++) libCamKinds[k] = 0; }
                }
                for (int k = 0; k < n; k++)
                {
                    byte code = libCamKinds[k];
                    bool walks = code != 0;
                    int node = pickNearPoint(cs[i].X, cs[i].Z, LibTune.CamPatrolLo, LibTune.CamPatrolHi, walks);
                    if (node < 0) break;
                    var kind = code == 0 ? EnemyKind.Drone : code == 5 ? EnemyKind.Bulwark : EnemyKind.Walker;
                    var e = dropIn(kind, false, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                    e.Trickle = true; e.Crack = true; chargeHunter(e);
                    Emit(HlEv.CrackdownDrop, e.Id, tier, e.X, Nav.NY[node], e.Z);
                }
            }
        }

        // A nav node lo to hi metres from (x, z), reachable on foot for a walker and never by the extraction zone; with none, the usual spawn pick.
        int pickNearPoint(float x, float z, float lo, float hi, bool walks)
        {
            cands.Clear();
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || nearZone(n) || (walks && Nav.PathMetres(Flow, n) == float.MaxValue)) continue;
                float d2 = Dist2(Nav.NX[n], Nav.NZ[n], x, z);
                if (d2 >= lo * lo && d2 <= hi * hi) cands.Add(n);
            }
            return cands.Count > 0 ? cands[Rng.Range(0, cands.Count)] : pickSpawn(0, walks);
        }

        /// <summary>Dev and test hook (the console's `libcams break`): breaks Liberation camera i (every standing one with i -1) as pilot by, by the same
        /// rule as a hit. No-op off a Liberation or on a broken camera.</summary>
        public void DevLibCamBreak(int i = -1, int by = 0)
        {
            var cs = LibCameras;
            for (int k = 0; k < cs.Count; k++) if ((i < 0 || k == i) && !cs[k].Broken) breakLibCam(cs[k], by);
        }

        /// <summary>Dev and test hook: sets the fill (0 to 1, clamped; it may pass the wave's cap only here).</summary>
        public void DevLibFill(float f) { LibFill = Math.Max(0f, Math.Min(1f, f)); }

        void HashLiberation(ref StateHasher h)
        {
            if (Spec.Kind != RaidKind.Liberation) return;
            h.U(0x1B3AUL); h.F(LibX); h.F(LibY); h.F(LibZ); h.F(LibR); h.F(LibFill); h.U((ulong)LibWavesEnded); h.B(Liberated); h.B(LibStarted);
            h.U((ulong)LibNext); h.U((ulong)(LibCallAt + 1)); h.U((ulong)(LibSector + 1)); h.U((ulong)(libLast + 1)); h.U((ulong)libSegShown); h.B(libContested); h.U((ulong)LibBounty);
            foreach (var e in Enemies) if (e.LibIn > 0) { h.U((ulong)e.Id); h.F(e.LibIn); }
            if (FlPacksLeft > 0) { h.U(0x1BF7UL); h.U((ulong)FlPacksLeft); h.U((ulong)FlPackSize); h.U(FlPackCode); h.F(FlPackAt); }   // GDD-D281
            if (LibCamsBroken > 0 || libCamsAsked)   // GDD-D214: hashed once a camera falls or the bar waits on one, so a run that breaks none hashes as before
            {
                h.U(0x1BCAUL); h.B(libCamsAsked); h.U((ulong)libCamPatrolMask);
                foreach (var c in LibCameras) { h.B(c.Broken); h.U((ulong)(c.BrokenBy + 1)); h.U((ulong)(c.BrokenTick + 1)); }
            }
        }
    }
}
