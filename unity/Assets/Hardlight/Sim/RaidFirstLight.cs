using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>kr0 2026-12-02: the First Light mission's hunt (architect defaults the orchestrator made; kr0 settles them in play).</summary>
    public static class FlTune
    {
        public const int Cams = 6;                   // the State cameras spread over the slums (not by the zone)
        public const float CamLo = 60f, CamHi = 220f;   // each this far from the zone's centre
        public const float CamApart = 45f;           // ... and this far from each other (the last pass relaxes it to CamApartMin)
        public const float CamApartMin = 35f;
        public const float LensUp = 6f;              // the lens this far over its street node
        public const int PatrolGroups = 2, PatrolDrones = 2;   // two groups of two riot drones, each looping between its three nearest cameras
        public const float WaypointR = 6f;           // a patrol drone has reached a waypoint inside this (plan)
        public const float PatrolSpeedMul = 0.5f;    // the roam is half a hunting drone's speed
        public const float AggroR = 40f;             // a patrol drone hunts the nearest pilot once one is this close (or once it is hit)
        public const float ZoneFromInsert = 28f;   // the zone sits this far down the street from the insertion (3 m of its 25 m radius reach back past the drop)
        public const float ScoutMax = 20f;           // SCOUT ends after this long if the pilot never opens Netsight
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
        public int FlDronesLeft { get { if (!LibFirstLight) return 0; int n = 0; foreach (var e in Enemies) if (e.Alive && e.Patrol > 0) n++; return n; } }
        /// <summary>Patrol drones dropped at the hunt's start (0 before it).</summary>
        public int FlDronesTotal { get; private set; }
        /// <summary>The pilot opened Netsight during SCOUT (else SCOUT ran out after FlTune.ScoutMax seconds).</summary>
        public bool FlNetsightSeen { get; private set; }
        /// <summary>Seconds in SCOUT so far.</summary>
        public float FlScoutT { get; private set; }
        /// <summary>The tick the hunt was cleared (-1 not yet) and the tick HUNT began (-1 not yet).</summary>
        public int FlHuntClearedTick { get; private set; } = -1;
        public int FlHuntTick { get; private set; } = -1;

        bool flStarted, flAllHot;
        int[] flNode = Array.Empty<int>();                 // each camera's street node
        float[] flWpX = Array.Empty<float>(), flWpZ = Array.Empty<float>();   // each camera's plan point (a patrol group's waypoints are its three cameras)

        // ---- the cameras' places (initVaults, in place of the map's three marks)

        void flPlaceCams()
        {
            var rng = new SplitMix(unchecked(Seed * 0x2F1 + 0x1F6));
            int lowY = int.MaxValue;
            for (int n = 0; n < Nav.Count; n++) if (Nav.Alive[n] && Nav.NY[n] < lowY) lowY = Nav.NY[n];
            flNode = new int[FlTune.Cams]; flWpX = new float[FlTune.Cams]; flWpZ = new float[FlTune.Cams];
            float sector = 2f * (float)Math.PI / FlTune.Cams;
            for (int s = 0; s < FlTune.Cams; s++)
            {
                int pick = -1;
                for (int pass = 0; pass < 3 && pick < 0; pass++)
                {
                    float lo = pass < 2 ? FlTune.CamLo : FlTune.CamLo * 0.7f, hi = pass < 2 ? FlTune.CamHi : FlTune.CamHi * 1.2f;
                    float apart = pass < 2 ? FlTune.CamApart : FlTune.CamApartMin;
                    cands.Clear();
                    for (int n = 0; n < Nav.Count; n++)
                    {
                        if (!Nav.Alive[n] || Nav.NY[n] > lowY + 3) continue;
                        float d2 = Dist2(Nav.NX[n], Nav.NZ[n], LibX, LibZ);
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
                    foreach (var q in Mechs) if (!q.Dead && q.InMap) FlNetsightSeen = true;
                    if (FlNetsightSeen || FlScoutT >= FlTune.ScoutMax) flEnter(FlPhase.Hunt);
                    break;
                }
                case FlPhase.Hunt:
                    if (!flAllHot && LibCamsLeft == 0)   // the last camera is down: what patrol is left hunts the pilot, so the hunt never waits on a drone that roams far off
                    {
                        flAllHot = true;
                        foreach (var e in Enemies) if (e.Alive && e.Patrol > 0) e.PatrolHot = true;
                    }
                    if (LibCamsLeft == 0 && FlDronesLeft == 0) flClear();
                    break;
            }
        }

        void flEnter(FlPhase p)
        {
            var prev = FlPhase; FlPhase = p;
            Emit(HlEv.FlPhase, (int)p, (int)prev, LibX, LibY, LibZ, FlCamsTotal);
            if (p == FlPhase.Hunt) { FlHuntTick = Tick; flSpawnPatrols(); }
            if (p == FlPhase.Waves) FlHuntClearedTick = FlHuntClearedTick >= 0 ? FlHuntClearedTick : Tick;
        }

        // The hunt is cleared: the waves officially start (updateLiberation calls wave 1 on the first zone entry or LibTune.StartAfter later).
        void flClear()
        {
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
                    int ci = Math.Min(flNode.Length - 1, g * 3 + k);
                    if (ci < 0) return;
                    int node = flNode[ci];
                    var e = dropIn(EnemyKind.Drone, false, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                    e.Trickle = true; e.Patrol = (byte)(g + 1); e.PatrolWp = (k + 1) % 3;
                    FlDronesTotal++;
                }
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
            int baseI = (b.Patrol - 1) * 3, count = Math.Max(1, Math.Min(3, flWpX.Length - baseI));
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
            if (e == null || e.Patrol == 0 || e.PatrolHot || flWpX.Length == 0) return false;
            int baseI = (e.Patrol - 1) * 3, count = Math.Max(1, Math.Min(3, flWpX.Length - baseI)), wi = Math.Min(flWpX.Length - 1, baseI + e.PatrolWp % count);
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
            h.U(0xF1F1UL); h.U((ulong)FlPhase); h.U((ulong)(FlHuntTick + 1)); h.U((ulong)(FlHuntClearedTick + 1)); h.U((ulong)FlDronesTotal); h.B(FlNetsightSeen); h.F(FlScoutT); h.B(flAllHot);
            foreach (var c in LibCameras) { h.F(c.X); h.F(c.Y); h.F(c.Z); }
        }
    }
}
