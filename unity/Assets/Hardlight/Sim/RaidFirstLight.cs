using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>kr0 2026-12-02: the First Light mission's hunt (architect defaults the orchestrator made; kr0 settles them in play).</summary>
    public static class FlTune
    {
        public const int Cams = 4;                   // the State cameras spread over the slums (not by the zone); GDD-D267 (kr0 2026-12-03): 4, was 6
        public const int CamsPerGroup = Cams / PatrolGroups;   // a patrol group's loop: its cameras
        public const float CamLo = 60f, CamHi = 220f;   // each this far from the zone's centre
        public const float CamApart = 45f;           // ... and this far from each other (the last pass relaxes it to CamApartMin)
        public const float CamApartMin = 35f;
        public const float LensUp = 6f;              // the lens this far over its street node
        public const int PatrolGroups = 2, PatrolDrones = 3;   // two groups of three riot drones (kr0 2026-12-02, report cc345912: a few more; was two each), roaming their group's two-camera loop (GDD-D267: 4 cameras)
        public const float WaypointR = 6f;           // a patrol drone has reached a waypoint inside this (plan)
        public const float PatrolSpeedMul = 0.5f;    // the roam is half a hunting drone's speed
        public const float AggroR = 40f;             // a patrol drone hunts the nearest pilot once one is this close (or once it is hit)
        public const float ZoneFromInsert = 28f;   // the zone sits this far down the street from the insertion (3 m of its 25 m radius reach back past the drop)
        public const int PatrolWalkers = 3;          // kr0 2026-12-02 (report cc345912): walkers on patrol, each pacing between two points on the street, anywhere over the slums (not by the cameras)
        public const float WalkerLegLo = 14f, WalkerLegHi = 24f;   // the two points of a walker's beat are this far apart
        public const float WalkerApart = 40f;        // a patrol walker's post is this far from every camera and from the other walkers
        public const float WalkerAggroR = 30f;       // a patrol walker hunts the nearest pilot once one is this close (or once it is hit)
        public const float WalkerPilotClear = 60f;   // QA 2026-12-07 Q8: a beat's post is this far (plan) from every pilot when the hunt begins, so both ends stay past WalkerAggroR
                                                     // (a post 14 m from the drop rammed an idle pilot for 66 armour in 12 s); WalkerAggroR + WalkerLegHi + 6
        public const float WalkerSpeedMul = 0.5f;    // its pace is half a hunting walker's speed
        public const int OverdrivePods = 4;          // kr0 2026-12-02 (report 6a714ddf): Overclock pods laid round the map when the hunt begins, 50 m or more apart, to take on the run
        public const float OverdriveApart = 50f;
        public const float PodEvery = 30f;           // the hunt drops a repair pod this often (while fewer than PodCap lie on the ground), anywhere 25 to 90 m from a pilot
        public const int PodCap = 3;
        public const float PodNearLo = 25f, PodNearHi = 90f;
        public const int SniperAtCamsLeft = 2;       // kr0 2026-12-02: when this many cameras are left the snipers begin (once)
        public const int Snipers = 2;                // ... two of them (three with two or more pilots)
        public const float SniperFromZone = 60f, SniperFromDrop = 60f;   // ... never within this of the zone's centre or of where the pilot dropped
        public const float VaultCamLo = 10f, VaultCamHi = 28f;   // kr0 2026-12-02: camera 0 stands this far (in plan) from a band-2 vault's door, so the hunt shows the pilot a vault
        public const float TracedHold = 12f;         // GDD-D267 (review): once traced, the hunt waits at most this long for vision to close (a co-op partner cannot hold it)
        public const float ScoutMax = 60f;           // SCOUT ends after this long if the pilot never traces the cameras (GDD-D267) (kr0 2026-12-02: the big key hint stays up that long; the hunt then begins as before)
        // GDD-D281 (kr0 2026-12-07, report 026e424a): First Light's wave 3 lands its tick pack this many times, Wave3PackGap seconds apart from the
        // wave's start (the first opens the wave), and fields half its drones (rounded down, after the 75%)
        public const int Wave3TickPacks = 3;
        public const float Wave3PackGap = 12f;
    }

    /// <summary>The First Light mission's phases (RaidFirstLight). Training: the beats (RaidTutorial; absent without a tutorial). Scout: "check Netsight". Hunt: break the
    /// six State cameras and down the patrol drones. Waves: the zone is held through three waves. Extract: LIBERATED, the extract prompt.</summary>
    public enum FlPhase : byte { Training = 0, Scout = 1, Hunt = 2, Waves = 3, Extract = 4 }

    public sealed partial class Enemy
    {
        /// <summary>kr0 2026-12-02: a First Light patrol drone: 1 + its group (0 not one). Trickle (never a wave unit, never unstuck or marked); roams its group's camera loop until
        /// PatrolHot. Hashed only when set.</summary>
        public byte Patrol;
        /// <summary>The waypoint (its group's camera 0 to 2) it flies to next.</summary>
        public int PatrolWp;
        /// <summary>A patrol drone that has seen a pilot within FlTune.AggroR or been hit (or whose cameras are all down) hunts as any riot drone from then on.</summary>
        public bool PatrolHot;
    }

    // kr0 2026-12-02 First Light, the onboarding mission: TRAINING (the beats), SCOUT (Dz33: "check Netsight"), HUNT (six State cameras across the slums and two
    // groups of two patrol drones: break every camera and down every drone), then WAVES (the Liberation's three waves and three segments, as before) and
    // EXTRACT (LIBERATED, the usual prompt). Only a Liberation whose spec says FirstLight (RaidSpec.FirstLightMission); a plain Liberation is untouched.
    // While the beats, SCOUT and HUNT run: no wave, no zone fill, the Crackdown clock stands still and no patrol lands (CrackdownHeld), a broken camera adds no noise and
    // calls no patrol (the standing patrol drones are its cost). The cameras' places come from the walkable street nodes, in a stream of their own (Seed), so the same
    // seed places them alike for every player. Every draw is that stream or the raid Rng in tick order.
    public sealed partial class Raid
    {
        /// <summary>The First Light phase now (Training on any raid that is not First Light: read FlOn first).</summary>
        public FlPhase FlPhase { get; private set; }
        /// <summary>This raid is the First Light mission.</summary>
        public bool FlOn => LibFirstLight;
        /// <summary>First Light, before the waves: no wave, fill or Crackdown clock yet (Training, Scout, Hunt).</summary>
        public bool FlPre => LibFirstLight && FlPhase < FlPhase.Waves;
        /// <summary>The Crackdown clock stands still and no patrol lands: First Light's beats, SCOUT and HUNT. The HUD's Alert Level strip may show it held.</summary>
        public bool CrackdownHeld => TutActive || FlPre;
        /// <summary>HUNT: the State cameras placed (6), those still standing, and the patrol drones alive (0 outside First Light).</summary>
        public int FlCamsTotal => LibFirstLight ? LibCameras.Count : 0;
        public int FlCamsLeft => LibFirstLight ? LibCamsLeft : 0;
        public int FlDronesLeft { get { if (!LibFirstLight) return 0; int n = 0; foreach (var e in Enemies) if (e.Alive && e.Patrol > 0 && e.Kind == EnemyKind.Drone) n++; return n; } }
        /// <summary>Patrol drones dropped at the hunt's start (0 before it).</summary>
        public int FlDronesTotal { get; private set; }
        /// <summary>GDD-D267: a pilot turned Netsight vision on during SCOUT (else SCOUT runs out after FlTune.ScoutMax seconds). Dz33 asks for a Trace and the Trace key shows.</summary>
        public bool FlNetsightSeen { get; private set; }
        /// <summary>GDD-D267: a pilot's Trace in SCOUT (after vision was on) revealed the six cameras; Dz33 warns about Bandwidth. The hunt begins when vision closes.</summary>
        public bool FlTraced { get; private set; }
        /// <summary>SCOUT's first look: the cameras are revealed in vision and on the map; nothing is spawned yet.</summary>
        public bool FlFirstLook => LibFirstLight && FlPhase == FlPhase.Scout && FlTraced;
        /// <summary>GDD-D267: First Light keeps the Netsight powers off the HUD until SCOUT, and Trace (R) off until vision is on in SCOUT. A hidden Trace does not cast.</summary>
        public bool FlPowersHidden => LibFirstLight && FlPhase <= FlPhase.Scout;
        public bool FlTraceHidden => LibFirstLight && (FlPhase == FlPhase.Training || (FlPhase == FlPhase.Scout && !FlNetsightSeen));
        /// <summary>The hunt has begun: the cameras show in the world, on the radar and on the map, and can be hit (Raid.LibCamsShown).</summary>
        public bool FlCamsRevealed => LibFirstLight && FlPhase >= FlPhase.Hunt;
        /// <summary>The cameras are on the Netsight map: from the first look on, or once revealed.</summary>
        public bool LibCamsOnMap => LibCamsShown || FlFirstLook;
        /// <summary>Seconds in SCOUT so far.</summary>
        public float FlScoutT { get; private set; }
        /// <summary>The tick the hunt was cleared (-1 not yet) and the tick HUNT began (-1 not yet).</summary>
        public int FlHuntClearedTick { get; private set; } = -1;
        public int FlHuntTick { get; private set; } = -1;

        /// <summary>The map mark of the band-2 vault camera 0 stands by (-1 none on this map).</summary>
        public int FlVaultMark { get; private set; } = -1;
        bool flStarted, flAllHot, flSniped;
        float flTracedAt;                                  // GDD-D267: FlScoutT when the cameras were traced
        float flDropX, flDropZ;                            // where the first pilot stood when First Light began
        int[] flNode = Array.Empty<int>();                 // each camera's street node
        float flPodT;                                       // seconds to the hunt's next repair pod
        float[] flWkX = Array.Empty<float>(), flWkZ = Array.Empty<float>();   // each patrol walker's two beat points (2 w, 2 w + 1), plan
        float[] flWpX = Array.Empty<float>(), flWpZ = Array.Empty<float>();   // each camera's plan point (a patrol group's waypoints are its three cameras)

        // ---- the cameras' places (initVaults, in place of the map's three marks)

        void flPlaceCams()
        {
            var rng = new SplitMix(unchecked(Seed * 0x2F1 + 0x1F6));
            int lowY = int.MaxValue;
            for (int n = 0; n < Nav.Count; n++) if (Nav.Alive[n] && Nav.NY[n] < lowY) lowY = Nav.NY[n];
            flNode = new int[FlTune.Cams]; flWpX = new float[FlTune.Cams]; flWpZ = new float[FlTune.Cams];
            float sector = 2f * (float)Math.PI / FlTune.Cams;
            // kr0 2026-12-02: "we need a vault near a camera too so the players learn what a vault is": camera 0 is put near a band-2 street vault (the one band
            // First Light opens, once the training is done), one that lies over the slums and not by the zone. No such vault on the map: camera 0 is placed as the others.
            var vm = new List<int>();
            for (int i = 0; i < Level.Marks.Count; i++)
            {
                var m = Level.Marks[i];
                if (m.Kind != MarkKind.Vault || m.Y >= RaidGen.PodY || m.Holds == null || m.Holds.Length == 0 || m.Holds[0] != LibTune.VaultBand) continue;
                float dz = Dist2(m.X + .5f, m.Z + .5f, LibX, LibZ);
                if (dz >= FlTune.CamLo * FlTune.CamLo && dz <= FlTune.CamHi * FlTune.CamHi) vm.Add(i);
            }
            int vaultMark = vm.Count > 0 ? vm[rng.Range(0, vm.Count)] : -1;
            FlVaultMark = vaultMark;
            for (int s = 0; s < FlTune.Cams; s++)
            {
                int pick = -1;
                for (int pass = 0; pass < 3 && pick < 0; pass++)
                {
                    bool byVault = s == 0 && vaultMark >= 0 && pass < 2;   // passes 0 and 1 by the vault (the second wider), the last as any camera
                    float lo = pass < 2 ? FlTune.CamLo : FlTune.CamLo * 0.7f, hi = pass < 2 ? FlTune.CamHi : FlTune.CamHi * 1.2f;
                    float apart = pass < 2 ? FlTune.CamApart : FlTune.CamApartMin;
                    cands.Clear();
                    for (int n = 0; n < Nav.Count; n++)
                    {
                        if (!Nav.Alive[n] || Nav.NY[n] > lowY + 3) continue;
                        float d2 = Dist2(Nav.NX[n], Nav.NZ[n], LibX, LibZ);
                        if (byVault)
                        {
                            float vr = pass == 0 ? FlTune.VaultCamHi : FlTune.VaultCamHi * 1.6f;
                            float dv = Dist2(Nav.NX[n] + .5f, Nav.NZ[n] + .5f, Level.Marks[vaultMark].X + .5f, Level.Marks[vaultMark].Z + .5f);
                            if (dv < FlTune.VaultCamLo * FlTune.VaultCamLo || dv > vr * vr) continue;
                            if (Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                            cands.Add(n); continue;
                        }
                        if (d2 < lo * lo || d2 > hi * hi) continue;
                        if (pass == 0)
                        {
                            float a = DetMath.Atan2(Nav.NZ[n] - LibZ, Nav.NX[n] - LibX); if (a < 0) a += 2f * (float)Math.PI;
                            if (Math.Min(FlTune.Cams - 1, (int)(a / sector)) != s) continue;
                        }
                        bool near = false;
                        for (int k = 0; k < s && k < libCams.Count; k++) if (Dist2(Nav.NX[n], Nav.NZ[n], flWpX[k], flWpZ[k]) < apart * apart) { near = true; break; }
                        if (near || Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                        cands.Add(n);
                    }
                    for (int tries = 0; tries < 80 && cands.Count > 0 && pick < 0; tries++)
                    {
                        int i = rng.Range(0, cands.Count), n = cands[i];
                        cands[i] = cands[cands.Count - 1]; cands.RemoveAt(cands.Count - 1);
                        float lx = Nav.NX[n] + 0.5f, ly = Nav.NY[n] + FlTune.LensUp, lz = Nav.NZ[n] + 0.5f;
                        if (!DroneSolid(lx, ly, lz, 1f) && Los(lx, Nav.NY[n] + 1.5f, lz, lx, ly, lz)) pick = n;
                    }
                }
                if (pick < 0) break;
                float cx = Nav.NX[pick] + 0.5f, cy = Nav.NY[pick] + FlTune.LensUp, cz = Nav.NZ[pick] + 0.5f;
                flNode[s] = pick; flWpX[s] = cx; flWpZ[s] = cz;
                libCams.Add(new VaultCamera { Index = libCams.Count, Mark = -1, Vault = -1, X = cx, Y = cy, Z = cz });
            }
        }

        // ---- once a tick (updateObjective, after the beats and before the Liberation's own rules)

        void updateFirstLight(float dt, PilotInput[] inputs)
        {
            if (!LibFirstLight || State != RaidState.Playing) return;
            if (!flStarted)
            {
                flStarted = true;
                if (Mechs.Count > 0) { flDropX = Mechs[0].X; flDropZ = Mechs[0].Z; }
                if (TutOn) { FlPhase = FlPhase.Training; Emit(HlEv.FlPhase, (int)FlPhase.Training, (int)FlPhase.Training, LibX, LibY, LibZ, FlCamsTotal); }
                else { flEnter(FlPhase.Hunt); return; }   // no tutorial (co-op, a replay): the hunt at once
            }
            switch (FlPhase)
            {
                case FlPhase.Training:
                    if (TutFinished) flEnter(FlPhase.Scout);
                    break;
                case FlPhase.Scout:
                {
                    FlScoutT += dt;
                    bool vision = false;
                    foreach (var q in Mechs) if (!q.Dead && q.InVision) vision = true;
                    if (!FlNetsightSeen && vision)
                    {   // GDD-D267: vision is on: no powers show; Dz33 asks for a Trace and the Trace key appears
                        FlNetsightSeen = true;
                        Emit(HlEv.FlNetsightOpened, LibCameras.Count, 0, LibX, LibY, LibZ);
                    }
                    else if (FlTraced && (!vision || FlScoutT - flTracedAt >= FlTune.TracedHold)) flEnter(FlPhase.Hunt);   // traced and vision closed (or a partner holds it TracedHold s): the hunt
                    else if (!FlTraced && FlScoutT >= FlTune.ScoutMax) flEnter(FlPhase.Hunt);   // never traced: the hunt after the fallback
                    break;
                }
                case FlPhase.Hunt:
                    flPodTick(dt);
                    if (!flSniped && LibCamsLeft <= FlTune.SniperAtCamsLeft && LibCamsLeft > 0) flSpawnSnipers();
                    if (!flAllHot && LibCamsLeft == 0)   // the last camera is down: what patrol is left hunts the pilot, so the hunt never waits on a drone that roams far off
                    {
                        flAllHot = true;
                        foreach (var e in Enemies) if (e.Alive && e.Patrol > 0 && e.Kind == EnemyKind.Drone) e.PatrolHot = true;
                    }
                    if (LibCamsLeft == 0) flClear();   // kr0 2026-12-02: the hunt ends on the six cameras; the patrol drones do not gate it, what is left lifts off unpaid
                    break;
            }
        }

        /// <summary>GDD-D267: a Trace cast in SCOUT once vision was on reveals the cameras (FlTraced, Dz33's Bandwidth warning).</summary>
        internal void flOnTrace(Mech p)
        {
            if (!LibFirstLight || FlPhase != FlPhase.Scout || !FlNetsightSeen || FlTraced) return;
            FlTraced = true; flTracedAt = FlScoutT;
            Emit(HlEv.FlTraced, p.Idx, LibCameras.Count, p.X, p.Y, p.Z);
        }

        void flEnter(FlPhase p)
        {
            var prev = FlPhase; FlPhase = p;
            Emit(HlEv.FlPhase, (int)p, (int)prev, LibX, LibY, LibZ, FlCamsTotal);
            if (p == FlPhase.Hunt) { FlHuntTick = Tick; flSpawnPatrols(); flSpawnWalkers(); flLayOverdrive(); flPodT = FlTune.PodEvery; }
            if (p == FlPhase.Waves) FlHuntClearedTick = FlHuntClearedTick >= 0 ? FlHuntClearedTick : Tick;
        }

        // The hunt is cleared: the waves officially start (updateLiberation calls wave 1 on the first zone entry or LibTune.StartAfter later).
        void flClear()
        {
            foreach (var e in Enemies) if (e.Alive && e.Patrol > 0) { e.Alive = false; e.Hp = 0; Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z); }   // the beat walkers and the hunt's snipers belong to the hunt: they lift off unpaid
            Emit(HlEv.FlHuntCleared, FlCamsTotal, FlDronesTotal, LibX, LibY, LibZ);
            FlHuntClearedTick = Tick;
            flEnter(FlPhase.Waves);
        }

        // Two groups of two riot drones, dropped at their group's cameras (drone k at camera 3 g + k) and roaming that group's three-camera loop.
        void flSpawnPatrols()
        {
            if (FlDronesTotal > 0 || Dev.Freeze) return;
            for (int g = 0; g < FlTune.PatrolGroups; g++)
                for (int k = 0; k < FlTune.PatrolDrones; k++)
                {
                    int ci = Math.Min(flNode.Length - 1, g * FlTune.CamsPerGroup + k % FlTune.CamsPerGroup);
                    if (ci < 0) return;
                    int node = flNode[ci];
                    var e = dropIn(EnemyKind.Drone, false, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                    e.Trickle = true; e.Patrol = (byte)(g + 1); e.PatrolWp = (k + 1) % FlTune.CamsPerGroup;
                    FlDronesTotal++;
                }
        }


        // ---- patrol walkers: a beat of two street points each, placed in a stream of their own, anywhere over the slums

        void flSpawnWalkers()
        {
            if (Dev.Freeze || FlTune.PatrolWalkers <= 0) return;
            var rng = new SplitMix(unchecked(Seed * 0x2F1 + 0x3B9));
            int lowY = int.MaxValue;
            for (int n = 0; n < Nav.Count; n++) if (Nav.Alive[n] && Nav.NY[n] < lowY) lowY = Nav.NY[n];
            flWkX = new float[FlTune.PatrolWalkers * 2]; flWkZ = new float[FlTune.PatrolWalkers * 2];
            int placed = 0;
            for (int w = 0; w < FlTune.PatrolWalkers; w++)
            {
                cands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n] || Nav.NY[n] > lowY + 3) continue;
                    float dz = Dist2(Nav.NX[n], Nav.NZ[n], LibX, LibZ);
                    if (dz < FlTune.CamLo * FlTune.CamLo * 0.25f || dz > FlTune.CamHi * FlTune.CamHi * 1.4f) continue;   // off the zone itself, still over the slums
                    if (Nav.PathMetres(Flow, n) == float.MaxValue || !flClearOfPosts(Nav.NX[n], Nav.NZ[n], w) || flNearPilot(Nav.NX[n], Nav.NZ[n])) continue;
                    cands.Add(n);
                }
                bool done = false;
                for (int tries = 0; tries < 60 && cands.Count > 0 && !done; tries++)
                {
                    int i = rng.Range(0, cands.Count), a = cands[i];
                    cands[i] = cands[cands.Count - 1]; cands.RemoveAt(cands.Count - 1);
                    // the other end of the beat: a street node on the same floor, a leg away, with a clear line between them
                    int b = -1;
                    for (int k = 0; k < 40 && b < 0; k++)
                    {
                        int c = rng.Range(0, Nav.Count);
                        if (!Nav.Alive[c] || Nav.NY[c] != Nav.NY[a]) continue;
                        float d2 = Dist2(Nav.NX[c], Nav.NZ[c], Nav.NX[a], Nav.NZ[a]);
                        if (d2 < FlTune.WalkerLegLo * FlTune.WalkerLegLo || d2 > FlTune.WalkerLegHi * FlTune.WalkerLegHi) continue;
                        if (Nav.PathMetres(Flow, c) == float.MaxValue) continue;
                        if (Los(Nav.NX[a] + .5f, Nav.NY[a] + 1.5f, Nav.NZ[a] + .5f, Nav.NX[c] + .5f, Nav.NY[c] + 1.5f, Nav.NZ[c] + .5f)) b = c;
                    }
                    if (b < 0) continue;
                    flWkX[w * 2] = Nav.NX[a] + .5f; flWkZ[w * 2] = Nav.NZ[a] + .5f; flWkX[w * 2 + 1] = Nav.NX[b] + .5f; flWkZ[w * 2 + 1] = Nav.NZ[b] + .5f;
                    var e = dropIn(EnemyKind.Walker, false, Nav.NX[a], Nav.NZ[a], Nav.NY[a]);
                    e.Trickle = true; e.Patrol = (byte)(10 + w); e.PatrolWp = 1;
                    placed++; done = true;
                }
            }
            FlWalkersTotal = placed;
        }

        /// <summary>Patrol walkers dropped at the hunt's start.</summary>
        public int FlWalkersTotal { get; private set; }

        // QA 2026-12-07 Q8: a walker's post never within FlTune.WalkerPilotClear (plan) of a living pilot, so the hunt never opens with a ram at the drop.
        bool flNearPilot(float x, float z)
        {
            float c2 = FlTune.WalkerPilotClear * FlTune.WalkerPilotClear;
            foreach (var q in Mechs) if (!q.Dead && Dist2(x, z, q.X, q.Z) < c2) return true;
            return false;
        }

        // A walker's post is FlTune.WalkerApart from every camera and from the posts of the walkers placed before it.
        bool flClearOfPosts(float x, float z, int w)
        {
            float a2 = FlTune.WalkerApart * FlTune.WalkerApart;
            for (int k = 0; k < flWpX.Length; k++) if (Dist2(x, z, flWpX[k], flWpZ[k]) < a2) return false;
            for (int k = 0; k < w; k++) if (flWkX[k * 2] != 0f && Dist2(x, z, flWkX[k * 2], flWkZ[k * 2]) < a2) return false;
            return true;
        }

        // The roaming walker's turn (RaidEnemies.loaderAI): paces its beat at half speed; true while it does. A pilot within FlTune.WalkerAggroR on its floor, or a hit, ends it for good.
        bool flWalkerRoam(Enemy b, Mech p, float dt)
        {
            if (b.Patrol < 10 || b.PatrolHot) return false;
            if (b.Hp < b.MaxHp - 1e-3f || (p != null && Math.Abs(p.Y - b.Y) < 6 && Dist2(p.X, p.Z, b.X, b.Z) <= FlTune.WalkerAggroR * FlTune.WalkerAggroR)) { b.PatrolHot = true; return false; }
            int w = b.Patrol - 10;
            if (w * 2 + 1 >= flWkX.Length) return false;
            int wi = w * 2 + (b.PatrolWp & 1);
            float mx = flWkX[wi] - b.X, mz = flWkZ[wi] - b.Z, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (ml <= 2f) { b.PatrolWp ^= 1; b.Vx *= .8f; b.Vz *= .8f; Fall(b, dt); return true; }
            float th = DetMath.Atan2(mx, mz);
            b.Head = AngTo(b.Head, th, 3f, dt);
            float fw = Math.Max(0, DetMath.Cos(DetMath.Atan2(DetMath.Sin(th - b.Head), DetMath.Cos(th - b.Head))));
            b.Vx = DetMath.Sin(b.Head) * Move.WalkerSpeed * FlTune.WalkerSpeedMul * fw; b.Vz = DetMath.Cos(b.Head) * Move.WalkerSpeed * FlTune.WalkerSpeedMul * fw;
            bool gr = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref gr, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
            return true;
        }


        // ---- the snipers (kr0 2026-12-02): with two cameras left a few snipers drop in, away from the zone and the drop; they are the hunt's (Patrol 20), no wave unit

        /// <summary>Snipers dropped when two cameras were left (0 before).</summary>
        public int FlSnipersTotal { get; private set; }

        void flSpawnSnipers()
        {
            flSniped = true;
            if (Dev.Freeze) return;
            var near = nearestPlayer(LibX, LibZ);
            if (near == null) return;
            int want = Mechs.Count > 1 ? FlTune.Snipers + 1 : FlTune.Snipers, got = 0;
            float z2 = FlTune.SniperFromZone * FlTune.SniperFromZone, d2 = FlTune.SniperFromDrop * FlTune.SniperFromDrop;
            for (int k = 0; k < want; k++)
            {
                Enemy s = null;
                var target = nearestPlayer(near.X, near.Z);
                gatherPerches(target, -1);
                podCands.Clear();
                for (int i = 0; i < perches.Count; i++)
                {
                    var pc = perches[i];
                    if (Dist2(pc.X, pc.Z, LibX, LibZ) < z2 || Dist2(pc.X, pc.Z, flDropX, flDropZ) < d2) continue;
                    podCands.Add(i);
                }
                if (podCands.Count > 0) { var pc = perches[podCands[Rng.Range(0, podCands.Count)]]; s = dropIn(EnemyKind.Sniper, false, pc.X, pc.Z, pc.Y); }
                else
                {
                    // no roof in range: a street node 35 to 80 m from the pilot, off the zone and the drop
                    podCands.Clear();
                    for (int n = 0; n < Nav.Count; n++)
                    {
                        if (!Nav.Alive[n] || !nodeClearOfMechs(n)) continue;
                        float px = Nav.NX[n], pz = Nav.NZ[n];
                        float dn = Dist2(px, pz, target.X, target.Z);
                        if (dn < 35f * 35f || dn > 80f * 80f || Dist2(px, pz, LibX, LibZ) < z2 || Dist2(px, pz, flDropX, flDropZ) < d2 || Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                        podCands.Add(n);
                    }
                    if (podCands.Count > 0) { int n = podCands[Rng.Range(0, podCands.Count)]; s = dropIn(EnemyKind.Sniper, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]); }
                }
                if (s == null) continue;
                dephase(s); s.Trickle = true; s.Patrol = 20; got++;
                if (got == 1) { flSnipeX = s.X; flSnipeY = s.Y; flSnipeZ = s.Z; }
            }
            FlSnipersTotal = got;
            Emit(HlEv.FlSnipers, got, LibCamsLeft, flSnipeX, flSnipeY, flSnipeZ);
        }
        float flSnipeX, flSnipeY, flSnipeZ;

        // ---- pods in the hunt (kr0 2026-12-02, report 6a714ddf)

        // The hunt's start: FlTune.OverdrivePods Overclock pods round the map, on the street floor, FlTune.OverdriveApart or more from each other, in a stream of their own.
        void flLayOverdrive()
        {
            var rng = new SplitMix(unchecked(Seed * 0x2F1 + 0x2A7));
            int lowY = int.MaxValue;
            for (int n = 0; n < Nav.Count; n++) if (Nav.Alive[n] && Nav.NY[n] < lowY) lowY = Nav.NY[n];
            var placedX = new List<float>(); var placedZ = new List<float>();
            float a2 = FlTune.OverdriveApart * FlTune.OverdriveApart;
            for (int k = 0; k < FlTune.OverdrivePods; k++)
            {
                cands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n] || Nav.NY[n] > lowY + 3 || !nodeClearOfMechs(n)) continue;
                    float d2 = Dist2(Nav.NX[n], Nav.NZ[n], LibX, LibZ);
                    if (d2 < FlTune.CamLo * FlTune.CamLo * 0.25f || d2 > FlTune.CamHi * FlTune.CamHi * 1.4f) continue;
                    bool near = false;
                    for (int j = 0; j < placedX.Count; j++) if (Dist2(Nav.NX[n], Nav.NZ[n], placedX[j], placedZ[j]) < a2) { near = true; break; }
                    if (near || Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    cands.Add(n);
                }
                if (cands.Count == 0) break;
                int pick = cands[rng.Range(0, cands.Count)];
                placedX.Add(Nav.NX[pick]); placedZ.Add(Nav.NZ[pick]);
                var o = new Pod { Id = ++podIds, Type = PodType.Overclock, X = Nav.NX[pick], Y = Nav.NY[pick], Z = Nav.NZ[pick], T = HlTune.PodMarker };
                Pods.Add(o); PodsDropped++; FlOverdriveLaid++;
                Emit(HlEv.PodMarker, o.Id, (int)o.Type, o.X, o.Y, o.Z, o.T);
            }
        }

        /// <summary>Overclock pods laid at the hunt's start.</summary>
        public int FlOverdriveLaid { get; private set; }

        // Every FlTune.PodEvery seconds of the hunt a repair pod lands 25 to 90 m from a pilot (while fewer than FlTune.PodCap repair pods lie on the ground).
        void flPodTick(float dt)
        {
            if ((flPodT -= dt) > 0) return;
            flPodT = FlTune.PodEvery;
            int repairs = 0; foreach (var q in Pods) if (q.Type == PodType.Repair) repairs++;
            if (repairs >= FlTune.PodCap) return;   // the Overdrive pods laid round the map do not count
            var near = nearestPlayer(LibX, LibZ);
            if (near == null) return;
            podCands.Clear();
            float lo2 = FlTune.PodNearLo * FlTune.PodNearLo, hi2 = FlTune.PodNearHi * FlTune.PodNearHi;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || !nodeClearOfMechs(n)) continue;
                float d2 = Dist2(Nav.NX[n], Nav.NZ[n], near.X, near.Z);
                if (d2 < lo2 || d2 > hi2 || Math.Abs(Nav.NY[n] - near.Y) > 6 || Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                podCands.Add(n);
            }
            if (podCands.Count == 0) return;
            int pick = podCands[Rng.Range(0, podCands.Count)];
            var o = new Pod { Id = ++podIds, Type = PodType.Repair, X = Nav.NX[pick], Y = Nav.NY[pick], Z = Nav.NZ[pick], T = HlTune.PodMarker };
            Pods.Add(o); PodsDropped++;
            Emit(HlEv.PodMarker, o.Id, (int)o.Type, o.X, o.Y, o.Z, o.T);
        }

        // ---- the patrol drone's roam (RaidEnemies.droneAI): false once it hunts

        bool flPatrolling(Enemy b, Mech p)
        {
            if (b.Patrol == 0 || b.PatrolHot) return false;
            if (p == null) return true;
            if (b.Hp < b.MaxHp - 1e-3f || Dist2(p.X, p.Z, b.X, b.Z) <= FlTune.AggroR * FlTune.AggroR) { b.PatrolHot = true; return false; }
            return true;
        }

        // Flies to the group's next camera (waypoint), then the one after it; the loop is the group's three cameras (fewer when fewer were placed).
        void flPatrolGoal(Enemy b, float floor, float dt, ref float gx, ref float gz, ref float want, ref float alt)
        {
            int baseI = (b.Patrol - 1) * FlTune.CamsPerGroup, count = Math.Max(1, Math.Min(FlTune.CamsPerGroup, flWpX.Length - baseI));
            if (flWpX.Length == 0) { want = 0; return; }
            int wp = b.PatrolWp % count, wi = Math.Min(flWpX.Length - 1, baseI + wp);
            if (Dist2(b.X, b.Z, flWpX[wi], flWpZ[wi]) <= FlTune.WaypointR * FlTune.WaypointR) { b.PatrolWp = (wp + 1) % count; wi = Math.Min(flWpX.Length - 1, baseI + b.PatrolWp); }
            gx = flWpX[wi]; gz = flWpZ[wi]; want = Move.DroneSpeed * FlTune.PatrolSpeedMul;
            alt = floor + HlTune.DroneHover;
            b.Head = AngTo(b.Head, DetMath.Atan2(gx - b.X, gz - b.Z), 4f, dt);
        }

        /// <summary>The patrol waypoint (plan) the drone flies to now, for tests and views; false when it is no roaming patrol drone.</summary>
        public bool FlPatrolTarget(Enemy e, out float x, out float z)
        {
            x = z = 0;
            if (e == null || e.Patrol == 0 || e.Kind != EnemyKind.Drone || e.PatrolHot || flWpX.Length == 0) return false;
            int baseI = (e.Patrol - 1) * FlTune.CamsPerGroup, count = Math.Max(1, Math.Min(FlTune.CamsPerGroup, flWpX.Length - baseI)), wi = Math.Min(flWpX.Length - 1, baseI + e.PatrolWp % count);
            x = flWpX[wi]; z = flWpZ[wi]; return true;
        }

        // ---- dev and test hooks

        /// <summary>Dev and test hook: ends the hunt now. Every camera breaks (as a hit, by pilot 0), every patrol drone lifts off unpaid, and the waves start as after a cleared hunt.
        /// No-op off First Light or once the waves have started.</summary>
        public void DevFlClearHunt()
        {
            if (!LibFirstLight || FlPhase >= FlPhase.Waves) return;
            flStarted = true;
            if (TutOn && !TutFinished) SkipTutorial();   // the cameras cannot be hit before the training shows them
            foreach (var e in Enemies) if (e.Alive && (e.Patrol > 0 || e.Tut != 0)) { e.Alive = false; e.Hp = 0; Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z); }
            DevLibCamBreak(-1, 0);
            flClear();
        }

        void HashFirstLight(ref StateHasher h)
        {
            if (!LibFirstLight) return;
            h.U(0xF1F1UL); h.U((ulong)FlPhase); h.U((ulong)(FlHuntTick + 1)); h.U((ulong)(FlHuntClearedTick + 1)); h.U((ulong)FlDronesTotal); h.B(FlNetsightSeen); h.B(FlTraced); h.F(flTracedAt); h.F(FlScoutT); h.B(flAllHot); h.B(flSniped); h.U((ulong)FlSnipersTotal); h.F(flPodT); h.U((ulong)FlWalkersTotal); h.U((ulong)FlOverdriveLaid); foreach (var v in flWkX) h.F(v); foreach (var v in flWkZ) h.F(v);
            foreach (var c in LibCameras) { h.F(c.X); h.F(c.Y); h.F(c.Z); }
        }
    }
}
