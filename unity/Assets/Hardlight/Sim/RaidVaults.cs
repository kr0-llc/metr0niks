using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D166 (accepted 2026-11-21): State vaults and cameras. The numbers live here, not in HlTune (held by the Op Crackdown branch); tune them here.
    public static class VaultTune
    {
        public const float HoldTime = 2.5f;         // seconds of E (or a plasma beam on the door) that crack a vault; GDD-D207: 2.5 (was 3)
        public const float Reach = 10f;             // a holding mech within this of the door (in plan); GDD-D207: 10 (was 8.5)
        public const float ReachDy = 7f;            // ... and this of the door's floor in height (GDD-D207: 7, was 4), with a clear line from its chest or head to the door
        public const float HeavyR = 3f;             // a heavy's impact point within this of the door's centre (3D)
        public const float FirerR = 12f;            // ... fired by a mech within this of the door's centre (3D) with a clear line to it
        public const int Cubes = 10;                // GDD-D178 (kr0 2026-11-23, one vault type): every vault's stash at alert 1, x LevelScale.Scrap (+20% an alert)
        public const int NoiseBase = 20, NoisePerCam = 10, CamNoise = 2;   // Crackdown points: a breach, each standing watcher, a broken camera
        public const float CamHitR = 1.0f;          // a weapon ray this close to a camera breaks it
        public const int SquadDrones = 2, SquadWalkersPerCam = 1;
        public const float LandLo = 35f, LandHi = 55f;   // squad drop distance from the breacher (in plan), out of every mech's sight
        public const int SquadCap = 5;              // patrol and squad units alive before the activation (a squad's first drone may make it 6, never more)
        public const float QueueGap = 2f;           // seconds between two queued squad drops
        public const float CapBonusTime = 60f;      // the pre-Uplink patrol cap is CrackWaveCap + 1 this long after a breach (refreshed, never stacked)
        public const float NoLeash = 30f;           // a squad unit never lifts off (crackLeash) in its first seconds
        public const float WalkerCatchUp = 3.5f;    // a squad walker's catch-up (a trickle unit's is HlTune.CatchUpMul 2): 2.37 x 3.5 beats a walking mech's 8 m/s
        public const int CrateOdds = 6;             // GDD-D178: every vault holds a crate 1 time in 6 (when a pilot can take one, EX-8)
        public const float PodLo = 6f, PodHi = 8f;  // GDD-D178 (EX-1): every vault's pod lands this far out from the door (in plan), so a held breach does not take it at once
    }

    /// <summary>A State vault (GDD-D166). Door: the open street cell in front of its wall (X, Z centre; Floor the floor's sim height).</summary>
    public sealed class Vault
    {
        // Views read; only the sim writes (review R15: internal setters).
        public int Index { get; internal set; }
        public int Mark { get; internal set; }                                // its index in Raid.Vaults and in Level.Marks
        public float X { get; internal set; }
        public float Floor { get; internal set; }
        public float Z { get; internal set; }                                 // the door: centre in plan and its floor (sim units)
        public bool Street { get; internal set; }                             // placement only: false for the door by the podium (Band 5). Loot is the same for every vault (GDD-D178)
        public int Band { get; internal set; }                                // the climb's band (2 to 4 for a street vault, 5 for the podium's)
        public int[] Cams { get; internal set; } = Array.Empty<int>();        // the cameras that watch it (indices into Raid.Cameras)
        public bool Cracked { get; internal set; }
        public int HoldTicks { get; internal set; }
        public int HoldBy { get; internal set; } = -1;                        // the hold so far (ticks) and the pilot holding (-1 none)
        public int CrackedTick { get; internal set; } = -1;
        public int CrackedBy { get; internal set; } = -1;
        public int Cubes { get; internal set; }                               // when and by whom it opened, and the cubes it sprayed
        public bool Pod { get; internal set; }
        public bool Crate { get; internal set; }                              // what it held besides the cubes
        /// <summary>GDD-D178: the kind of the pod it dropped (valid when Pod). For the views; not hashed (the pod itself is, in HashPods).</summary>
        public PodType PodType { get; internal set; }
        /// <summary>The hold as a 0..1 share of VaultTune.HoldTime (the ring).</summary>
        public float Hold => Math.Min(1f, HoldTicks / (VaultTune.HoldTime * FixedClock.Hz));
        public float DoorY => Floor + VaultSites.DoorMid;
    }

    /// <summary>A camera watching a vault door (GDD-D166). One hit from any weapon ray breaks it.</summary>
    public sealed class VaultCamera
    {
        public int Index { get; internal set; }
        public int Mark { get; internal set; }
        public int Vault { get; internal set; }                               // its index in Raid.Cameras, in Level.Marks, and the vault it was placed for
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float Z { get; internal set; }
        public bool Broken { get; internal set; }
        public int BrokenBy { get; internal set; } = -1;
        public int BrokenTick { get; internal set; } = -1;
    }

    public sealed partial class Enemy
    {
        /// <summary>GDD-D166: the vault whose breach called this response-squad unit (-1 none) and the tick it landed (its 30 s without a leash). Hashed only when set.</summary>
        public int Vault = -1; public int SquadAt;
    }

    // GDD-D166. A district's Vault marks are State vaults and its Camera marks that watch a door are their cameras (VaultSites places both on the
    // Undercity; the Foundry has none, so the rule is inert there). A vault opens once: a living mech holds E 2.5 s in reach of the door (GDD-D207: 10 m in
    // plan, 7 m in height, a clear line; letting go or stepping out keeps the progress until the doors seal; two pilots never stack), or a heavy lands
    // on the door (pile, winch, buster), or a plasma beam is held on it 2.5 s. It sprays
    // its stash (each cube to its picker's wallet), one pod 6 to 8 m out and maybe a crate (GDD-D178), adds Crackdown noise, lifts the pre-Uplink patrol cap for 60 s and calls a
    // response squad that lands round the breacher. Doors seal when the Uplink is activated (EX-1, kr0 2026-11-21: "seal at activation"). Draws: the vault's own stream for the stash, pod and
    // crate; the raid Rng (in tick order) for the squad's landing. Nothing is drawn and nothing hashed until a hold begins, a vault opens or a
    // camera falls, so an untouched raid plays and hashes as before. Views poll Vaults, Cameras and the counters below (no new HlEv).
    public sealed partial class Raid
    {
        List<Vault> vaults; List<VaultCamera> cameras, libCams;
        bool vaultsTouched;
        int capBumpUntil = -1, squadNext = -1;
        readonly List<int> squadQ = new List<int>();   // queued squad units: vault index x 8 + by x 2 + (walker ? 1 : 0)
        readonly List<float> strikes = new List<float>();   // this tick's heavy impacts: by, x, y, z (cleared by updateVaults)
        float[] beamX = Array.Empty<float>(), beamY = Array.Empty<float>(), beamZ = Array.Empty<float>(); int[] beamTick = Array.Empty<int>();

        /// <summary>The raid's vaults (empty on a district without Vault marks). Read-only for views.</summary>
        public IReadOnlyList<Vault> Vaults => vaults;
        /// <summary>The cameras that watch a vault. Read-only for views.</summary>
        public IReadOnlyList<VaultCamera> Cameras => cameras;
        /// <summary>GDD-D214: the State security cameras by the Liberation zone (Vault -1), only in a Liberation; empty on any other raid. Read-only for views.</summary>
        public IReadOnlyList<VaultCamera> LibCameras { get { initVaults(); return libCams; } }
        /// <summary>Counters for the views (poll and compare): vaults opened, the last breach's tick, vault and pilot.</summary>
        public int VaultBreaches { get; private set; }
        public int LastBreachTick { get; private set; } = -1;
        public int LastBreachVault { get; private set; } = -1;
        public int LastBreachBy { get; private set; } = -1;
        /// <summary>Squad units landed so far, the tick of the last, and units still queued.</summary>
        public int SquadLanded { get; private set; }
        public int LastSquadTick { get; private set; } = -1;
        public int SquadQueued => squadQ.Count;
        /// <summary>Cameras broken so far and the tick of the last.</summary>
        public int CamerasBroken { get; private set; }
        public int LastCameraTick { get; private set; } = -1;
        /// <summary>EX-1 default: +1 on the pre-Uplink patrol cap for CapBonusTime after a breach (RaidCrackdown.crackPatrol reads it).</summary>
        public int VaultCapBonus => capBumpUntil >= 0 && Tick < capBumpUntil ? 1 : 0;
        /// <summary>Vaults still shut.</summary>
        public int VaultsLeft { get { int n = 0; for (int i = 0; i < vaults.Count; i++) if (!vaults[i].Cracked) n++; return n; } }
        /// <summary>The Uplink is activated (wave 5, the charge, the Extract prompt) or the prompt is open: every door is sealed (EX-1, kr0 2026-11-21).
        /// GDD-D265 (kr0 2026-12-07: "vaults reopen after boss falls"): in the quiet Uplink ending (Secure) the doors open again for looting.</summary>
        public bool VaultsSealed => (Choosing || Phase >= ExtractPhase.Boss) && Phase != ExtractPhase.Secure;
        /// <summary>Vault i is shut to a breach now: every door once VaultsSealed, and GDD-D208 (default, a kr0 question) in a Liberation every door but band 2's.</summary>
        public bool VaultShut(int i) => VaultsSealed || Spec.Kind == RaidKind.Liberation && i >= 0 && i < (vaults?.Count ?? 0) && (vaults[i].Band != LibTune.VaultBand || TutActive);   // GDD-D213 (EX-3): band 2's too while First Light's beats run

        void initVaults()
        {
            if (vaults != null) return;
            vaults = new List<Vault>(); cameras = new List<VaultCamera>(); libCams = new List<VaultCamera>();
            var marks = Level.Marks;
            if (LibFirstLight) flPlaceCams();   // kr0 2026-12-02: the First Light mission's six cameras over the slums, in place of the map's three by the zone (RaidFirstLight)
            else if (Spec.Kind == RaidKind.Liberation)   // GDD-D214: a Liberation's cameras, a list of their own so the vault list, its hash and every Uplink golden stay put
                for (int i = 0; i < marks.Count; i++)
                {
                    if (marks[i].Kind != MarkKind.LibCamera) continue;
                    VaultSites.CameraPoint(marks[i], out float lx, out float ly, out float lz);
                    libCams.Add(new VaultCamera { Index = libCams.Count, Mark = i, Vault = -1, X = lx, Y = ly, Z = lz });
                }
            var camOf = new Dictionary<int, int>();
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (m.Kind != MarkKind.Vault) continue;
                bool street = m.Y < RaidGen.PodY;
                var v = new Vault { Index = vaults.Count, Mark = i, X = m.X + 0.5f, Z = m.Z + 0.5f, Floor = VaultSites.DoorFloor(m), Street = street,
                    Band = street ? (m.Holds != null && m.Holds.Length > 0 ? m.Holds[0] : 0) : 5 };
                var w = VaultSites.WatchersOf(Level, i);
                v.Cams = new int[w.Count];
                for (int k = 0; k < w.Count; k++)
                {
                    if (!camOf.TryGetValue(w[k], out int ci))
                    {
                        VaultSites.CameraPoint(marks[w[k]], out float cx, out float cy, out float cz);
                        ci = cameras.Count; camOf[w[k]] = ci;
                        cameras.Add(new VaultCamera { Index = ci, Mark = w[k], Vault = v.Index, X = cx, Y = cy, Z = cz });
                    }
                    v.Cams[k] = ci;
                }
                vaults.Add(v);
            }
        }

        // ---- hooks from the weapons (RaidCombat, RaidItems): recorded now, resolved in updateVaults

        /// <summary>A heavy's impact (pile lance end, winch hook, buster shell) by pilot by at (x, y, z).</summary>
        internal void vaultStrike(int by, float x, float y, float z)
        {
            if (vaults != null && vaults.Count == 0) return;
            strikes.Add(by); strikes.Add(x); strikes.Add(y); strikes.Add(z);
        }

        /// <summary>A plasma hit's end point this tick (the beam counts as the hold while it stays on the door).</summary>
        internal void vaultBeam(int by, float x, float y, float z)
        {
            if (by < 0 || by >= Mechs.Count) return;
            if (beamTick.Length < Mechs.Count) { Array.Resize(ref beamX, Mechs.Count); Array.Resize(ref beamY, Mechs.Count); Array.Resize(ref beamZ, Mechs.Count); Array.Resize(ref beamTick, Mechs.Count); }
            beamX[by] = x; beamY[by] = y; beamZ[by] = z; beamTick[by] = Tick;
        }

        /// <summary>A weapon ray resolved (beside each propRay): every standing camera it passes within CamHitR of breaks.</summary>
        internal void camRay(int by, float ox, float oy, float oz, float ux, float uy, float uz, float len)
        {
            initVaults();
            for (int i = 0; i < cameras.Count; i++)
            {
                var c = cameras[i];
                if (c.Broken) continue;
                float wx = c.X - ox, wy = c.Y - oy, wz = c.Z - oz, t = wx * ux + wy * uy + wz * uz;
                if (t < 0) t = 0; else if (t > len) t = len;
                float px = wx - ux * t, py = wy - uy * t, pz = wz - uz * t;
                if (px * px + py * py + pz * pz <= VaultTune.CamHitR * VaultTune.CamHitR) breakCamera(c, by);
            }
            for (int i = 0; i < libCams.Count; i++)   // GDD-D214: the same one hit breaks a Liberation camera
            {
                var c = libCams[i];
                if (c.Broken) continue;
                float wx = c.X - ox, wy = c.Y - oy, wz = c.Z - oz, t = wx * ux + wy * uy + wz * uz;
                if (t < 0) t = 0; else if (t > len) t = len;
                float px = wx - ux * t, py = wy - uy * t, pz = wz - uz * t;
                if (px * px + py * py + pz * pz <= VaultTune.CamHitR * VaultTune.CamHitR) breakLibCam(c, by);
            }
        }

        /// <summary>A blast (the bunker-buster's) breaks every camera inside r of (x, y, z).</summary>
        internal void camBlast(int by, float x, float y, float z, float r)
        {
            initVaults();
            foreach (var c in cameras)
                if (!c.Broken && (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y) + (c.Z - z) * (c.Z - z) <= r * r) breakCamera(c, by);
            foreach (var c in libCams)
                if (!c.Broken && (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y) + (c.Z - z) * (c.Z - z) <= r * r) breakLibCam(c, by);
        }

        void breakCamera(VaultCamera c, int by)
        {
            c.Broken = true; c.BrokenBy = by; c.BrokenTick = Tick;
            CamerasBroken++; LastCameraTick = Tick; vaultsTouched = true;
            CrackdownNoise(VaultTune.CamNoise);
        }

        // ---- once a tick (Step, after the crates): heavies, holds, the squad's queue

        void updateVaults(PilotInput[] inputs)
        {
            initVaults();
            if (vaults.Count == 0) { strikes.Clear(); return; }
            if (VaultsSealed)
            {
                strikes.Clear();
                if (squadQ.Count > 0) { squadQ.Clear(); squadNext = -1; }   // EX-1: the queue is dropped at the activation
                foreach (var v in vaults) { v.HoldTicks = 0; v.HoldBy = -1; }   // GDD-D207: the kept progress lasts until the doors seal
                return;
            }
            int need = (int)Math.Round(VaultTune.HoldTime * FixedClock.Hz);
            foreach (var v in vaults)
            {
                if (v.Cracked || VaultShut(v.Index)) continue;   // GDD-D208: a Liberation opens only band 2's door
                for (int s = 0; s + 3 < strikes.Count; s += 4)
                    if (heavyLands(v, (int)strikes[s], strikes[s + 1], strikes[s + 2], strikes[s + 3])) { breach(v, (int)strikes[s]); break; }
                if (v.Cracked) continue;
                if (v.HoldBy >= 0 && holds(v, v.HoldBy, inputs)) v.HoldTicks++;
                else
                {
                    v.HoldBy = -1;   // GDD-D207 (2): a let-go or a step out keeps the progress (as a splice); two pilots never stack
                    for (int i = 0; i < Mechs.Count; i++) if (holds(v, i, inputs)) { v.HoldBy = i; v.HoldTicks++; break; }
                }
                if (v.HoldTicks > 0) vaultsTouched = true;
                if (v.HoldTicks >= need) breach(v, v.HoldBy);
            }
            strikes.Clear();
            releaseSquad();
        }

        // A living mech holding E within Reach of the door, or a plasma beam on the door from within FirerR with a line to it.
        bool holds(Vault v, int i, PilotInput[] inputs)
        {
            var q = Mechs[i];
            if (q.Dead) return false;
            var inp = inputs != null && i < inputs.Length ? inputs[i] : default;
            if (inp.Using && holdIs(i, inputs, HoldVault, v.Index)) return true;   // GDD-D167 (AH-9), GDD-D207 (3): the pick (HoldPick) is in reach (vaultReach) and wins
            if (!q.Beaming || i >= beamTick.Length || Tick - beamTick[i] > (int)Math.Ceiling(FixedClock.Hz / HlTune.PlasmaRate) + 1) return false;
            float dx = beamX[i] - v.X, dy = beamY[i] - v.DoorY, dz = beamZ[i] - v.Z;
            return dx * dx + dy * dy + dz * dz <= VaultTune.HeavyR * VaultTune.HeavyR && firerSees(v, q);
        }

        /// <summary>GDD-D207: feet at (x, y, z) can hold E on vault v's door: within Reach in plan, ReachDy of its floor, a clear line from the chest or
        /// head to the door's centre (no hold through a wall or a deck).</summary>
        internal bool vaultReach(Vault v, float x, float y, float z)
            => Dist2(x, z, v.X, v.Z) <= VaultTune.Reach * VaultTune.Reach && Math.Abs(y - v.Floor) <= VaultTune.ReachDy && HoldLine(x, y, z, v.X, v.DoorY, v.Z);

        /// <summary>A living mech that can hold E on vault v's door now (the prompt's and the hold's reach).</summary>
        public bool InVaultReach(Mech q, Vault v) => q != null && v != null && !q.Dead && vaultReach(v, q.X, q.Y, q.Z);

        bool heavyLands(Vault v, int by, float x, float y, float z)
        {
            if (by < 0 || by >= Mechs.Count || Mechs[by].Dead) return false;
            float dx = x - v.X, dy = y - v.DoorY, dz = z - v.Z;
            return dx * dx + dy * dy + dz * dz <= VaultTune.HeavyR * VaultTune.HeavyR && firerSees(v, Mechs[by]);
        }

        // EX-5: the firer stands within FirerR of the door's centre (3D, from its eye) with a clear line to it.
        bool firerSees(Vault v, Mech q)
        {
            float ey = q.Y + Move.EyeHeight, dx = q.X - v.X, dy = ey - v.DoorY, dz = q.Z - v.Z;
            return dx * dx + dy * dy + dz * dz <= VaultTune.FirerR * VaultTune.FirerR && Los(q.X, ey, q.Z, v.X, v.DoorY, v.Z);
        }

        void breach(Vault v, int by)
        {
            v.Cracked = true; v.CrackedTick = Tick; v.CrackedBy = by; v.HoldTicks = 0; v.HoldBy = -1;
            vaultsTouched = true;
            VaultBreaches++; LastBreachTick = Tick; LastBreachVault = v.Index; LastBreachBy = by;
            if (by >= 0 && by < Mechs.Count) Stats.At(by, Row).Vaults++;
            int intact = 0; foreach (int c in v.Cams) if (!cameras[c].Broken) intact++;
            CrackdownNoise(VaultTune.NoiseBase + VaultTune.NoisePerCam * intact);
            capBumpUntil = Tick + Ticks(VaultTune.CapBonusTime);   // refreshed, never stacked
            // the stash, the pod and the crate: the vault's own stream (raid seed, vault index). Draw order (GDD-D178 keeps it): the crate roll, the pod's
            // type, the stash's spray, then the pod's spot, so the stash lands as before D178
            var vr = VaultStream(Seed, v.Index);
            bool crateRoll = vr.Range(0, VaultTune.CrateOdds) == 0;   // first, so VaultCrate reads it without the stash
            var podType = PodRules.RollType(Rules, ref vr);
            int n = (int)Math.Round(VaultTune.Cubes * LevelScale.Scrap(Rules, LevelNo));
            float sy = v.Floor + 2f;
            for (int k = 0; k < n; k++)
                Scraps.Add(new ScrapCube { X = v.X, Y = sy, Z = v.Z, Vx = (vr.Float() - .5f) * 12, Vz = (vr.Float() - .5f) * 12, Vy = 7 + vr.Float() * 5, Worth = 1, Source = RaidStats.SrcVault });
            v.Cubes = n;
            Emit(HlEv.ScrapDropped, n, 2, v.X, sy, v.Z);   // B 2: a vault's stash
            int pn = vaultPodNode(v.X, v.Floor, v.Z, ref vr);   // GDD-D178: every vault drops one pod, 6 to 8 m out from the door (EX-1)
            if (pn >= 0)
            {
                var o = new Pod { Id = ++podIds, Type = podType, X = Nav.NX[pn], Y = Nav.NY[pn], Z = Nav.NZ[pn], T = 0 };   // lands on the next tick
                Pods.Add(o); PodsDropped++; v.Pod = true; v.PodType = podType;
                Emit(HlEv.PodMarker, o.Id, (int)o.Type, o.X, o.Y, o.Z, 0);
            }
            if (crateRoll && crateWanted())   // EX-8: only while a living pilot has a pool (none on a Sweep) and no crate item this mission
            {
                var c = new Crate { Id = ++CrateIds, X = v.X, Y = v.Floor, Z = v.Z };
                Crates.Add(c); v.Crate = true;
                Emit(HlEv.CrateDropped, c.Id, 1, c.X, c.Y, c.Z);   // B 1: from a vault (0: an Elite's)
            }
            // the response squad: 2 drones, then a walker per standing camera; the first drone at once (EX-3, EX-4), the rest queued
            if (Phase == ExtractPhase.Secure) return;   // GDD-D265: nothing lands after the Uplink boss falls, a breach's squad included
            var b = by >= 0 && by < Mechs.Count ? by : 0;
            int first = HunterCap == HunterTune.CapWalk ? 1 : 0;   // build audit EX-3 (GDD-D209: the cap, not the phase, now the terminal is lit from the drop): at once only while that makes 6 or fewer (GDD-D167 (5): 5 then 6 a pilot)
            if (squadRoom(v.Index, b) < first || !landSquad(v.Index, b, false, first)) squadQ.Insert(0, v.Index * 8 + b * 2);   // ... else at the head of the queue (no unit is cut)
            for (int k = 1; k < VaultTune.SquadDrones; k++) squadQ.Add(v.Index * 8 + b * 2);
            for (int k = 0; k < intact * VaultTune.SquadWalkersPerCam; k++) squadQ.Add(v.Index * 8 + b * 2 + 1);
            if (squadQ.Count > 0 && squadNext < 0) squadNext = Tick + Ticks(VaultTune.QueueGap);
        }

        readonly List<int> vaultPodCands = new List<int>();

        // GDD-D178 (EX-1): a free street cell PodLo to PodHi m out from the door (in plan), on the door's floor, clear of every living mech and in a
        // straight line from the door (out along the spray, never round a corner); the vault's stream picks one. With none, any node 4 to 12 m out on
        // the floor; with none, the node at the door; -1 when there is no node at all (no pod).
        /// <summary>Which rule placed the last vault pod: 0 the 6-8 m ring, 1 the 4-12 m fallback, 2 the door's node, -1 none (tests).</summary>
        internal int LastPodPass { get; private set; }

        internal int vaultPodNode(float x, float floor, float z, ref SplitMix vr)
        {
            float doorY = floor + VaultSites.DoorMid;
            for (int pass = 0; pass < 2; pass++)
            {
                float lo = pass == 0 ? VaultTune.PodLo : 4f, hi = pass == 0 ? VaultTune.PodHi : 12f;
                vaultPodCands.Clear();
                int c0 = Math.Max(0, (int)Math.Floor((x - hi) / Nav.S)), c1 = Math.Min(Nav.NW - 1, (int)Math.Floor((x + hi) / Nav.S));
                int r0 = Math.Max(0, (int)Math.Floor((z - hi) / Nav.S)), r1 = Math.Min(Nav.ND - 1, (int)Math.Floor((z + hi) / Nav.S));
                for (int cz = r0; cz <= r1; cz++)
                    for (int cx = c0; cx <= c1; cx++)
                        foreach (int n in Nav.Cols[cz * Nav.NW + cx])
                        {
                            if (!Nav.Alive[n] || Math.Abs(Nav.NY[n] - floor) > 2f) continue;
                            float d2 = Dist2(Nav.NX[n], Nav.NZ[n], x, z);
                            if (d2 < lo * lo || d2 > hi * hi) continue;
                            if (pass == 0 && (!nodeClearOfMechs(n) || !Los(x, doorY, z, Nav.NX[n], Nav.NY[n] + 1.5f, Nav.NZ[n]))) continue;
                            vaultPodCands.Add(n);
                        }
                if (vaultPodCands.Count > 0) { LastPodPass = pass; return vaultPodCands[vr.Range(0, vaultPodCands.Count)]; }
            }
            int at = Nav.NodeAt(x, floor, z);
            if (at >= 0 && Nav.Alive[at]) { LastPodPass = 2; return at; }
            LastPodPass = -1; return -1;
        }

        int crackAlive() { int n = 0; foreach (var e in Enemies) if (e.Alive && e.Crack) n++; return n; }

        // The room a queued squad unit may land in now: GDD-D167 (5) replaces GDD-D166's team cap of 5 with the hunted pilot's own cap (5, then 6 on the
        // walk; the breacher, or the living mech nearest the vault when the breacher is down). A squad only lands before the activation.
        int squadRoom(int vault, int by)
        {
            var m = by >= 0 && by < Mechs.Count && !Mechs[by].Dead ? Mechs[by] : HuntedAt(vaults[vault].X, vaults[vault].Z);
            int room = HunterRoom(m);
            return room == int.MaxValue ? VaultTune.SquadCap - crackAlive() : room;   // build audit EX-2: before the activation (the Uplink lit or not); after it the doors are sealed and the queue gone
        }

        void releaseSquad()
        {
            if (squadQ.Count == 0 || squadNext < 0 || Tick < squadNext || Dev.Freeze) return;
            int q = squadQ[0];
            if (squadRoom(q / 8, (q % 8) / 2) <= 0) return;   // waits for room, then lands at once
            if (!landSquad(q / 8, (q % 8) / 2, (q & 1) != 0, 1)) return;   // relays build audit EX-3: the pilot nearest the landing node is full: wait
            squadQ.RemoveAt(0);
            squadNext = squadQ.Count > 0 ? Tick + Ticks(VaultTune.QueueGap) : -1;
        }

        // Lands one squad unit round the breacher; false (nothing dropped) when the pilot nearest the landing node has less than need room under its
        // hunter cap (GDD-D167 (5), relays build audit EX-3: the squad is counted where it lands, not on the breacher).
        internal bool landSquad(int vault, int by, bool walker, int need = 0)
        {
            var v = vaults[vault];
            var m = by < Mechs.Count && !Mechs[by].Dead ? Mechs[by] : null;
            float ax = m != null ? m.X : v.X, az = m != null ? m.Z : v.Z;
            int node = pickSquad(ax, az, walker);
            if (node < 0) return true;
            if (HunterRoomAt(Nav.NX[node], Nav.NZ[node]) < need) return false;
            var e = dropIn(walker ? EnemyKind.Walker : EnemyKind.Drone, false, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
            e.Trickle = true; e.Crack = true; e.Vault = vault; e.SquadAt = Tick;
            SquadLanded++; LastSquadTick = Tick;
            return true;
        }

        readonly List<int> squadCands = new List<int>();

        // LandLo to LandHi from (x, z) in plan, out of every living mech's sight, never by the zone, reachable on foot for a walker. With none out of
        // sight, one in sight; with none in the ring, the straggler drop.
        int pickSquad(float x, float z, bool walker)
        {
            float lo2 = VaultTune.LandLo * VaultTune.LandLo, hi2 = VaultTune.LandHi * VaultTune.LandHi;
            for (int pass = 0; pass < 2; pass++)
            {
                squadCands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n] || nearZone(n)) continue;
                    float d2 = Dist2(Nav.NX[n], Nav.NZ[n], x, z);
                    if (d2 < lo2 || d2 > hi2) continue;
                    if (walker && Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    if (pass == 0)
                    {
                        bool seen = false;
                        foreach (var q in Mechs) if (!q.Dead && Los(q.X, q.Y + Move.EyeHeight, q.Z, Nav.NX[n] + .5f, Nav.NY[n] + 5f, Nav.NZ[n] + .5f)) { seen = true; break; }
                        if (seen) continue;
                    }
                    squadCands.Add(n);
                    if (pass == 0 && squadCands.Count >= 64) break;   // review R7: as podNode, at most 64 sight checks that pass
                }
                if (squadCands.Count > 0) return squadCands[Rng.Range(0, squadCands.Count)];
            }
            return pickNear(walker);
        }

        /// <summary>A vault's own stream (raid seed, vault index): the crate's roll, the pod's type, the stash's spray, then the pod's spot.</summary>
        public static SplitMix VaultStream(int seed, int index) => new SplitMix(unchecked((seed ^ VaultSites.Stream) * 31 + index * 7919 + 1));
        /// <summary>GDD-D178: whether vault index of a raid with this seed holds a crate (when a pilot can take one): 1 in 6, every vault alike.</summary>
        public static bool VaultCrate(int seed, int index) { var vr = VaultStream(seed, index); return vr.Range(0, VaultTune.CrateOdds) == 0; }

        /// <summary>A squad unit still inside its first NoLeash seconds (RaidCrackdown.crackLeash skips it).</summary>
        internal bool squadFresh(Enemy e) => e.Vault >= 0 && Tick - e.SquadAt < Ticks(VaultTune.NoLeash);

        /// <summary>Dev and test hook: cracks vault i now as pilot by (the same rule as a hold that ran out). No-op when already open or sealed.</summary>
        public void DevCrackVault(int i, int by = 0)
        {
            initVaults();
            if (i < 0 || i >= vaults.Count || vaults[i].Cracked || VaultShut(i)) return;
            breach(vaults[i], by);
        }

        void HashVaults(ref StateHasher h)
        {
            if (!vaultsTouched) return;   // an untouched raid hashes as before GDD-D166
            h.U(0xA017UL); h.U((ulong)(capBumpUntil + 1)); h.U((ulong)(squadNext + 1)); h.U((ulong)squadQ.Count);
            foreach (int q in squadQ) h.U((ulong)q);
            foreach (var v in vaults) { h.B(v.Cracked); h.U((ulong)v.HoldTicks); h.U((ulong)(v.HoldBy + 1)); }
            foreach (var c in cameras) h.B(c.Broken);
            foreach (var e in Enemies) if (e.Vault >= 0) { h.U((ulong)e.Id); h.U((ulong)e.Vault); h.U((ulong)e.SquadAt); }
        }
    }
}
