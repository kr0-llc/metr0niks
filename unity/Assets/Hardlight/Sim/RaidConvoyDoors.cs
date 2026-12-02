using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>A spawn door of the authored Foundry map (GDD-D195 (1), the kit thread's M4 records in foundry.json): one per side opening of the Convoy lane.
    /// X, Y, Z: the door's centre on its floor; Facing: 0 north, 1 east, 2 south, 3 west (the way out); MX0..MZ1: the mouth, the floor in front of it where
    /// walkers step out (whole metres, MX1 and MZ1 exclusive); HatchY: the roof hatch over it the drones launch from; RouteM: metres along the route.</summary>
    public sealed class ConvoyDoorRec
    {
        public int Id, Facing;
        public float X, Y, Z, HatchY, RouteM;
        public int MX0, MZ0, MX1, MZ1;
        public float MouthX => (MX0 + MX1) * 0.5f;
        public float MouthZ => (MZ0 + MZ1) * 0.5f;
    }

    public sealed partial class Enemy
    {
        /// <summary>GDD-D195 (9): a door walker that runs for the truck (huntTarget gives the truck) until a pilot damages it or comes within TruckRunPeel. Hashed for a Convoy only.</summary>
        public bool Runner;
    }

    /// <summary>A door as the raid runs it: Shut by a drop hazard (ShutBy its id) for the rest of the mission; Opens counts the times it let enemies out.</summary>
    public sealed class ConvoyDoor
    {
        public ConvoyDoorRec Rec;
        public bool Shut; public int ShutBy = -1, Opens;
    }

    /// <summary>The Convoy's records off the authored map: doors and hazards. Null or empty: the Convoy spawns as before (round 1b's ring round the truck).</summary>
    public sealed class ConvoyMap
    {
        public ConvoyDoorRec[] Doors = new ConvoyDoorRec[0];
        public ConvoyHazardRec[] Hazards = new ConvoyHazardRec[0];
    }

    // GDD-D195 (1), Proposed: spawn doors. A leg's walkers, its clamper and the Elite come out of the doors whose route metre is DoorAheadLo to DoorAheadHi
    // ahead of the truck (the nearest first, then alternating); riot drones launch from the hatch over the chosen door. No door in the band: the next door
    // ahead. Before the dock nothing spawns behind the truck. A door a drop hazard shut is skipped. Counts and timings are unchanged; only the place moves.
    // No door at all (today's generated Foundry, until M4 lands): every spawn goes where it went before. No random draw.
    public sealed partial class Raid
    {
        /// <summary>The authored map's doors, sorted by route metre (empty: no door records).</summary>
        public readonly List<ConvoyDoor> Doors = new List<ConvoyDoor>();
        /// <summary>Where the kit thread's loader hands the Convoy its records at raid start (null: none). Every peer reads the same file, so the same records.</summary>
        public static Func<Raid, ConvoyMap> ConvoyMapFor = FromAuthoredMap;
        int doorTurn; float runAcc;
        ConvoyMap convoyMap;
        readonly List<int> doorBand = new List<int>();

        /// <summary>The map records in use (null: none).</summary>
        public ConvoyMap Map => convoyMap;

        /// <summary>The default loader: a raid on an authored map (the Foundry Belt's foundry.json, the Undercity's undercity.json; none for the Arena)
        /// reads its ext "hazards" (FoundryMapMissions, the kit thread's reader) and keeps a record when its comma-separated missions name the raid's
        /// kind: "convoy", "sabotage" (RaidKind.Strike) or "uplink" (GDD-D206; a record without missions is "convoy"). Doors are the Convoy's only.
        /// Record ids are the file's order, whatever the kind keeps. Null when the map has no file or no records. Floors are read off the raid's grid.</summary>
        public static ConvoyMap FromAuthoredMap(Raid r)
        {
            if (r == null) return null;
            // GDD-D256: First Light's walled slum (firstlight.json) has no hazards of its own, and undercity.json's are in another frame
            string file = r.Spec.Profile == ProfileId.Undercity && r.Level?.MapName != null ? r.Level.MapName : MapOf(r.Spec.Profile), want = MissionOf(r.Spec.Kind);
            if (file == null || !AuthoredMap.Has(file)) return null;
            var spec = AuthoredMap.LoadCached(file);
            bool convoy = r.Spec.Kind == RaidKind.Convoy;
            var md = convoy ? FoundryMapMissions.Doors(spec) : new List<MapSpawnDoor>(); var mh = FoundryMapMissions.Hazards(spec);
            if (md.Count == 0 && mh.Count == 0) return null;
            if (!convoy) { bool any = false; foreach (var h in mh) if (Arms(h.Missions, want)) { any = true; break; } if (!any) return null; }
            var map = new ConvoyMap { Doors = new ConvoyDoorRec[md.Count] };
            for (int i = 0; i < md.Count; i++)
            {
                var d = md[i]; var mo = d.Mouth;
                float mx = (mo[0] + mo[2]) * 0.5f, mz = (mo[1] + mo[3]) * 0.5f, y = r.FloorAt(mx, mz, 0.5f, d.Pos[1] + 3f);
                map.Doors[i] = new ConvoyDoorRec { Id = IdNumber(d.Id, i + 1), X = d.Pos[0], Y = y, Z = d.Pos[2], Facing = d.Facing, HatchY = Math.Max(y + 2f, d.HatchY),
                    RouteM = d.RouteM, MX0 = Math.Min(mo[0], mo[2]), MZ0 = Math.Min(mo[1], mo[3]), MX1 = Math.Max(mo[0], mo[2]), MZ1 = Math.Max(mo[1], mo[3]) };
            }
            var hz = new List<ConvoyHazardRec>();
            for (int i = 0; i < mh.Count; i++)
            {
                var h = mh[i];
                if (!Arms(h.Missions, want)) continue;
                var t = h.Trigger;
                var rec = new ConvoyHazardRec { Id = i + 1, Name = h.Id ?? "", Stop = h.Stop, Life = h.Seconds, Door = h.Door != null ? IdNumber(h.Door, -1) : -1,
                    Kind = h.Kind == "drop" ? HazardKind.Drop : h.Kind == "sweep" ? HazardKind.Sweep : h.Kind == "burst" ? HazardKind.Burst : h.Kind == "live" ? HazardKind.Live : HazardKind.Pour,
                    TX = t[0] - 1.5f, TY = t[1] - 1.5f, TZ = t[2] - 1.5f, TW = 3f, TH = 3f, TD = 3f, Blocks = h.Blocks != null };
                if (rec.Kind == HazardKind.Burst && h.Disc != null)
                {
                    rec.DX = h.Disc[0]; rec.DZ = h.Disc[1]; rec.DR = h.Disc[2];
                    rec.DY = r.FloorAt(rec.DX, rec.DZ, 0.5f, t[1] + 3f) + BurstUp;   // GDD-D206: the floor under the disc's centre plus 2 m
                }
                var rects = new List<HazardRect>();
                for (int k = 0; k + 3 < h.Rects.Length; k += 4)
                {
                    int x0 = Math.Min(h.Rects[k], h.Rects[k + 2]), x1 = Math.Max(h.Rects[k], h.Rects[k + 2]), z0 = Math.Min(h.Rects[k + 1], h.Rects[k + 3]), z1 = Math.Max(h.Rects[k + 1], h.Rects[k + 3]);
                    rects.Add(new HazardRect { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Y = r.FloorAt((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, 0.5f, 4f) });
                }
                rec.Rects = rects.ToArray();
                if (h.Clears != null) { var c = new int[h.Clears.Length / 6][]; for (int k = 0; k < c.Length; k++) { c[k] = new int[6]; Array.Copy(h.Clears, 6 * k, c[k], 0, 6); } rec.Clears = c; }
                if (rec.Kind == HazardKind.Sweep && h.Pivot != null)
                {
                    rec.PX = h.Pivot[0]; rec.PZ = h.Pivot[2];
                    rec.Arm = h.Arm; rec.From = h.From; rec.To = h.To; rec.Height = h.Height; rec.Width = h.Width;
                    // The floor the arm sweeps: the lowest floor under it, sampled every 30 degrees at 0.4 and 0.8 of the arm (H8's pivot stands on the
                    // crane's own base at y 5; the street under the load is y 1, so the pivot's floor made the band miss every ground enemy).
                    float fy = float.MaxValue;
                    for (int a = 0; a <= 6; a++)
                    {
                        float deg = rec.From + (rec.To - rec.From) * a / 6f, rad = deg * (float)(Math.PI / 180.0), cx = DetMath.Cos(rad), cz = DetMath.Sin(rad);
                        foreach (float k in new[] { 0.4f, 0.8f }) fy = Math.Min(fy, r.FloorAt(rec.PX + cx * rec.Arm * k, rec.PZ + cz * rec.Arm * k, 0.5f, h.Pivot[1] + 3f));
                    }
                    rec.PY = fy;
                }
                hz.Add(rec);
            }
            map.Hazards = hz.ToArray();
            return map;
        }

        // The authored map a profile builds from (null: none, the Arena).
        static string MapOf(ProfileId p) => p == ProfileId.FoundryBelt ? District.FoundryMapName : p == ProfileId.Undercity ? "undercity" : null;

        /// <summary>The missions word that arms a hazard in a raid kind (GDD-D206).</summary>
        public static string MissionOf(RaidKind k) => k == RaidKind.Convoy ? "convoy" : k == RaidKind.Strike ? "sabotage" : "uplink";

        /// <summary>True when the comma-separated missions list (null: "convoy") names `want` (spaces round a name ignored).</summary>
        public static bool Arms(string missions, string want)
        {
            if (missions == null) missions = "convoy";
            int i = 0;
            while (i <= missions.Length)
            {
                int j = missions.IndexOf(',', i); if (j < 0) j = missions.Length;
                int a = i, b = j; while (a < b && missions[a] == ' ') a++; while (b > a && missions[b - 1] == ' ') b--;
                if (b - a == want.Length && string.CompareOrdinal(missions, a, want, 0, want.Length) == 0) return true;
                i = j + 1;
            }
            return false;
        }

        // "D4" -> 4, "H2a" -> 2: the digits of a map id (fallback when it has none).
        static int IdNumber(string id, int fallback)
        {
            if (string.IsNullOrEmpty(id)) return fallback;
            int n = 0; bool any = false;
            foreach (char ch in id) if (ch >= '0' && ch <= '9') { n = n * 10 + (ch - '0'); any = true; } else if (any) break;
            return any ? n : fallback;
        }

        // From the constructor for an Uplink or a Sabotage (GDD-D206): the loader's hazards, no doors. A Convoy loads in initConvoy.
        void initCrewHazards()
        {
            var m = ConvoyMapFor != null ? ConvoyMapFor(this) : null;
            if (m == null || m.Hazards == null || m.Hazards.Length == 0) return;
            convoyMap = new ConvoyMap { Hazards = m.Hazards };
            initConvoyHazards(convoyMap);
        }

        // From initConvoy: the loader's records, if any.
        void initConvoyMap()
        {
            var m = ConvoyMapFor != null ? ConvoyMapFor(this) : null;
            if (m != null) SetConvoyMap(m);
        }

        /// <summary>Use these door and hazard records (the loader at raid start; tests with fixtures). Call before the first Step. Replaces any earlier set.</summary>
        public void SetConvoyMap(ConvoyMap map)
        {
            convoyMap = map; Doors.Clear(); doorTurn = 0; runAcc = 0f;
            if (map != null && map.Doors != null)
            {
                var recs = new List<ConvoyDoorRec>(map.Doors);
                recs.Sort((a, b) => a.RouteM != b.RouteM ? a.RouteM.CompareTo(b.RouteM) : a.Id.CompareTo(b.Id));
                foreach (var d in recs) Doors.Add(new ConvoyDoor { Rec = d });
            }
            initConvoyHazards(map);
        }

        bool doorsOn => Truck != null && Doors.Count > 0 && !Delivered && CurStop != LastStopIdx && Truck.Arc < stopArc(LastStopIdx) - 0.01f;

        /// <summary>The door the next spawn uses: in the band ahead, the nearest first then alternating (`want` metres ahead: the one nearest that, for the clamper); -1 none.</summary>
        internal int PickDoor(float want = -1f)
        {
            if (!doorsOn) return -1;
            float arc = Truck.Arc, lo = arc + Tune.DoorAheadLo, hi = arc + Tune.DoorAheadHi;
            doorBand.Clear();
            for (int i = 0; i < Doors.Count; i++) { var d = Doors[i]; if (!d.Shut && d.Rec.RouteM >= lo && d.Rec.RouteM <= hi) doorBand.Add(i); }
            if (doorBand.Count == 0)
            {
                for (int i = 0; i < Doors.Count; i++) if (!Doors[i].Shut && Doors[i].Rec.RouteM > hi) return i;   // the next door ahead
                return -1;
            }
            if (want >= 0f)
            {
                int best = doorBand[0]; float bd = float.MaxValue;
                foreach (int i in doorBand) { float dd = Math.Abs(Doors[i].Rec.RouteM - (arc + want)); if (dd < bd) { bd = dd; best = i; } }
                return best;
            }
            return doorBand[doorTurn++ % doorBand.Count];
        }

        // A node at the door's mouth (walkers) or under its hatch (drones), the nearest node when none stands there.
        int doorNode(ConvoyDoorRec d, bool hatch)
        {
            float x = hatch ? d.X : d.MouthX, z = hatch ? d.Z : d.MouthZ;
            int n = Nav.NodeAt(x, d.Y, z);
            if (n < 0 || !Nav.Alive[n] || Dist2(Nav.NX[n], Nav.NZ[n], x, z) > 36f) n = Nav.NodeAt(d.MouthX, d.Y, d.MouthZ);
            if (n < 0 || !Nav.Alive[n]) n = nearestNode(d.MouthX, d.MouthZ);
            return n;
        }

        /// <summary>Spawn `kinds` at one door: walkers (and the Elite) at its mouth, drones from its hatch. Null when no door serves (the caller spawns as before).</summary>
        internal List<Enemy> DoorSpawn(List<EnemyKind> kinds, bool elite = false, int door = -1, bool runners = true)
        {
            int di = door >= 0 ? door : PickDoor();
            if (di < 0) return null;
            var d = Doors[di]; var r = d.Rec;
            var walk = new List<EnemyKind>(); var fly = new List<EnemyKind>();
            foreach (var k in kinds) (k == EnemyKind.Drone ? fly : walk).Add(k);
            var made = new List<Enemy>();
            if (walk.Count > 0)
            {
                int n = doorNode(r, false); if (n < 0) return null;
                var out_ = spawnGroup(walk, Nav.NX[n], Nav.NZ[n], Nav.NY[n], elite);
                if (runners) foreach (var w in out_) if (w.Kind == EnemyKind.Walker && !w.Elite && (runAcc += Tune.TruckRunShare) >= 1f) { runAcc -= 1f; w.Runner = true; }   // GDD-D195 (9): every other door walker runs for the truck
                made.AddRange(out_);
                Emit(HlEv.DoorOpen, r.Id, 0, r.MouthX, r.Y, r.MouthZ, walk.Count);
            }
            if (fly.Count > 0)
            {
                int n = doorNode(r, true); if (n < 0) return made.Count > 0 ? made : null;
                var drones = spawnGroup(fly, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
                foreach (var e in drones) e.Y = Math.Max(e.Y, r.HatchY);   // out of the hatch, then down to its hover
                made.AddRange(drones);
                Emit(HlEv.DoorOpen, r.Id, 1, r.X, r.HatchY, r.Z, fly.Count);
            }
            d.Opens++;
            return made;
        }

        /// <summary>One body from a door (spawnAhead's door path). False: no door serves.</summary>
        bool doorOne(EnemyKind kind, bool elite)
        {
            if (Doors.Count == 0) return false;
            var k = new List<EnemyKind>(1) { kind };
            return DoorSpawn(k, elite) != null;
        }

        // A runner gives the truck up once a living pilot stands within TruckRunPeel of it (a pilot's hit does the same, in hitEnemy). Once a tick.
        const float RunPeelDy = 4f;   // the peel's height band: the same floor, a step or a low ledge
        internal void peelRunners()
        {
            if (Doors.Count == 0) return;
            float r2 = Tune.TruckRunPeel * Tune.TruckRunPeel;
            foreach (var e in Enemies)
            {
                if (!e.Runner) continue;
                if (!e.Alive) { e.Runner = false; continue; }
                if (Tune.TruckRunPeel <= 0f) continue;   // (9c): only a pilot's hit peels (RaidCombat.hitEnemy)
                foreach (var m in Mechs) if (!m.Dead && !IsAway(m.Idx) && Dist2(m.X, m.Z, e.X, e.Z) <= r2 && Math.Abs(m.Y - e.Y) <= RunPeelDy) { e.Runner = false; break; }   // review: a pilot on a roof or the crane deck does not peel the street below
            }
        }

        void HashDoors(ref StateHasher h)
        {
            if (Doors.Count == 0) return;
            h.U(0xD00B); h.U((ulong)Doors.Count); h.U((ulong)doorTurn); h.F(runAcc);
            foreach (var e in Enemies) if (e.Runner) h.U(0x7E40000UL + (ulong)e.Id);
            foreach (var d in Doors)
            {
                var r = d.Rec;
                h.U((ulong)(uint)r.Id); h.F(r.X); h.F(r.Y); h.F(r.Z); h.F(r.HatchY); h.F(r.RouteM); h.U((ulong)(uint)r.Facing);
                h.U((ulong)(uint)r.MX0); h.U((ulong)(uint)r.MZ0); h.U((ulong)(uint)r.MX1); h.U((ulong)(uint)r.MZ1);
                h.B(d.Shut); h.U((ulong)(d.ShutBy + 1)); h.U((ulong)d.Opens);
            }
        }
    }
}
