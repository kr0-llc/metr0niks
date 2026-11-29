using System;
using System.Collections.Generic;

namespace Hardlight.Gen.Maps
{
    // A Convoy hazard as data (design/plans/2026-11-23-foundry-authored-map.md section 2, H1 to H6; the Convoy thread owns what it does):
    // its id, kind ("pour" or "drop"), the stop it serves, the trigger spot and its armour, the pool or fall rects (x0, z0, x1, z1 each),
    // an optional disc (x, z, r), the spawn door it covers (optional), the cells a drop leaves (optional, x, y, z, w, h, d each), the
    // missions that arm it, a pour's seconds (optional, 0: the sim's own) and the boxes a drop clears when it falls (optional, x, y, z, w,
    // h, d each: the standing prop, as H3's stack). Read from ext "hazards"; nothing here fires it.
    // Kinds "burst" (GDD-D206: a bottle cage or fuel bowser that blows once round its disc, x, z, r 1 to 20 m; its rects may be empty) and
    // "live" (a transformer that electrifies its rects for its seconds, 0: the sim's own). Missions: comma-separated, any of convoy,
    // sabotage, uplink (default convoy).
    // Kind "sweep" (slice M4b, the Convoy thread's playtest ask): a crane arm that swings once round a vertical pivot. Pivot (x, y, z) the
    // mast's foot; Arm the arm's reach in metres; From and To the arc it sweeps, whole degrees, 0 along +x and 90 along +z (counter-clockwise
    // seen from above), From < To, at most 360 apart; Height the swung load's underside over the floor; Seconds one sweep's length (default
    // 4 for a sweep); Width the arm's hit band across it (default 4 m, sweeps only). Its area is the sector, so its Rects may be empty
    // (SweepBox gives the swept circle's box for the lint).
    public struct MapHazard
    {
        public string Id, Kind, Door, Missions;
        public int Stop, Armour, Seconds, Arm, From, To, Height, Width;
        public int[] Trigger, Rects, Disc, Blocks, Clears, Pivot;
    }

    // A spawn door (plan M4: one at each side opening): id, the spot (x, y, z), the way it faces (0 +x, 1 -x, 2 +z, 3 -z), its mouth on
    // the lane side (x0, z0, x1, z1), the hatch height and the route metre it opens on. Read from ext "doors".
    public struct MapSpawnDoor
    {
        public string Id;
        public int[] Pos, Mouth;
        public int Facing, HatchY, RouteM;
    }

    // The Foundry's mission spots from an authored map (slice M1): the Convoy route, stops, posts, barricade, train, valves, cranes and
    // pockets, the Strike sites, depot, dock and pickup into a MissionLayout with its marks in MissionSites' order; the hazards and spawn
    // doors as data; the map's vaults and relays as RaidLevel marks. Engine-free, integers only. Write is the bake's (M2) half: what it
    // writes, Read gives back field for field.
    //
    // Ext lists: "convoy" (one item), "stops", "ambush", "sites", "hazards", "doors". Points are flat int arrays (x, y, z per point), rects
    // x0, z0, x1, z1. Arcs and lengths are not stored: they are measured on the route as MissionSites measures them, so a hand-moved stop
    // keeps a true arc.
    public static class FoundryMapMissions
    {
        public static MissionLayout Read(MapSpec spec)
        {
            var m = new MissionLayout();
            var c = One(spec, "convoy");
            int fr = c.Int("filletR");
            m.ConvoyRoute = Pts(c.Arr("route")); m.ConvoyBranchB = Pts(c.Arr("branchB"));
            m.Fork = c.Arr("fork"); m.Rejoin = c.Arr("rejoin");
            int[][] A = Xz(m.ConvoyRoute), B = Xz(m.ConvoyBranchB);
            m.ConvoyLen = Round(FoundryGen.LengthMm(A, fr)); m.ConvoyLenB = Round(FoundryGen.LengthMm(B, fr));

            var stops = Items(spec, "stops"); m.Stops = new Stop[stops.Count];
            for (int i = 0; i < stops.Count; i++)
            {
                var e = stops[i];
                var st = new Stop { Kind = StopKindOf(e.Str("kind")), Name = e.Str("name"), X = e.Int("x"), Z = e.Int("z"), Plaza = Rect(e.Arr("plaza")), Posts = Pts(e.Arr("posts") ?? new int[0]) };
                var ctl = e.Arr("controls") ?? new int[0];   // x, z, ring radius each
                st.Controls = new int[ctl.Length / 3][]; st.ControlR = new int[ctl.Length / 3];
                for (int k = 0; k < st.Controls.Length; k++) { st.Controls[k] = new[] { ctl[3 * k], 0, ctl[3 * k + 1] }; st.ControlR[k] = ctl[3 * k + 2]; }
                st.Arc = Round(FoundryGen.ArcMm(A, st.X, st.Z, fr)); st.ArcB = Round(FoundryGen.ArcMm(B, st.X, st.Z, fr));
                m.Stops[i] = st;
            }
            int Of(StopKind k) { for (int i = 0; i < m.Stops.Length; i++) if (m.Stops[i].Kind == k) return i; return -1; }
            int last = m.Stops.Length - 1;

            m.Barricade = c.Arr("barricade"); m.BarricadeArc = c.Int("barricadeArc");
            m.Train = c.Arr("train"); m.Valves = Pts(c.Arr("valves")); m.CraneHook = c.Arr("craneHook");
            m.LiftPockets = Pts(c.Arr("liftPockets"));
            var amb = Items(spec, "ambush"); m.Ambush = new int[amb.Count][];
            for (int i = 0; i < amb.Count; i++) { var e = amb[i]; m.Ambush[i] = new[] { e.Int("leg"), e.Int("side"), e.Int("x"), e.Int("y", 0), e.Int("z"), e.Int("cover", 0) }; }
            m.Depot = c.Arr("depot"); m.Dock = c.Arr("dock"); m.Pickup = c.Arr("pickup");
            var res = c.Arr("reserve") ?? new int[0]; m.Reserve = new Rect2[res.Length / 4];
            for (int i = 0; i < m.Reserve.Length; i++) m.Reserve[i] = new Rect2(res[4 * i], res[4 * i + 1], res[4 * i + 2], res[4 * i + 3]);
            m.SitesWanted = c.Int("sitesWanted", 0); m.Tries = c.Int("tries", 0);

            var sites = Items(spec, "sites"); m.Strike = new Site[sites.Count];
            var supportMarks = new List<int[]>[sites.Count];
            for (int i = 0; i < sites.Count; i++)
            {
                var e = sites[i];
                m.Strike[i] = new Site { X = e.Int("x"), Z = e.Int("z"), W = e.Int("w"), D = e.Int("d"), SupportChunk = -1, Support = e.Arr("support"), Posts = Pts(e.Arr("posts") ?? new int[0]),
                    Perch = e.Arr("perch"), Entry = e.Arr("entry"), AltEntry = e.Arr("altEntry"), Anchored = e.Int("anchored", 0) != 0 };
                supportMarks[i] = new List<int[]>(Pts(e.Arr("supportMarks") ?? e.Arr("support")));
            }

            // the marks, in MissionSites.Place's order
            var mk = m.Marks;
            for (int i = 1; i < last; i++) mk.Add(new FoundryMark(FoundryMarkKind.Gate, m.Stops[i].X, 0, m.Stops[i].Z, i));
            mk.Add(new FoundryMark(FoundryMarkKind.Barricade, m.Barricade[0], 0, m.Barricade[2], c.Int("barricadeStop")));
            mk.Add(new FoundryMark(FoundryMarkKind.Train, m.Train[0], 0, m.Train[2], Of(StopKind.RailCrossing)));
            foreach (var v in m.Valves) mk.Add(new FoundryMark(FoundryMarkKind.Valve, v[0], 0, v[2], Of(StopKind.SlagSpill)));
            mk.Add(new FoundryMark(FoundryMarkKind.Crane, m.CraneHook[0], m.CraneHook[1], m.CraneHook[2], Of(StopKind.CraneGate)));
            var gh = c.Arr("gantryHook");
            if (gh != null) mk.Add(new FoundryMark(FoundryMarkKind.Crane, gh[0], gh[1], gh[2], Of(StopKind.PlateStore)));
            var pads = c.Arr("podPads") ?? new int[0];   // x, y, z, the stop kind's index (StopKind as an int) each
            for (int i = 0; i + 3 < pads.Length; i += 4) mk.Add(new FoundryMark(FoundryMarkKind.PodPad, pads[i], pads[i + 1], pads[i + 2], Of((StopKind)pads[i + 3])));
            foreach (var q in m.LiftPockets) mk.Add(new FoundryMark(FoundryMarkKind.Pocket, q[0], q[1], q[2], Of(StopKind.PlateStore)));
            foreach (var a in m.Ambush) mk.Add(new FoundryMark(FoundryMarkKind.Ambush, a[2], 0, a[4], a[0]));
            mk.Add(new FoundryMark(FoundryMarkKind.Depot, m.Depot[0], 0, m.Depot[2]));
            mk.Add(new FoundryMark(FoundryMarkKind.Dock, m.Dock[0], 0, m.Dock[2]));
            for (int i = 0; i < m.Strike.Length; i++)
            {
                var a = m.Strike[i].Area;
                mk.Add(new FoundryMark(FoundryMarkKind.Site, a.CX, 0, a.CZ, i));
                foreach (var s in supportMarks[i]) mk.Add(new FoundryMark(FoundryMarkKind.Support, s[0], s[1], s[2], i));
            }
            mk.Add(new FoundryMark(FoundryMarkKind.Pickup, m.Pickup[0], 0, m.Pickup[2]));
            return m;
        }

        /// <summary>The bake's half: a MissionLayout as ext "convoy", "stops", "ambush" and "sites" (p gives the barricade's stop and the
        /// plate store gantry and pod pads, which MissionSites marks from the profile and the layout does not keep).</summary>
        public static void Write(MapJson j, MissionLayout m, DistrictProfile p, int filletR)
        {
            j.List("convoy"); j.Item();
            j.Int("filletR", filletR);
            j.Arr("route", Flat(m.ConvoyRoute)); j.Arr("branchB", Flat(m.ConvoyBranchB)); j.Arr("fork", m.Fork); j.Arr("rejoin", m.Rejoin);
            j.Arr("barricade", m.Barricade); j.Int("barricadeArc", m.BarricadeArc); j.Int("barricadeStop", p.BarricadeStop);
            j.Arr("train", m.Train); j.Arr("valves", Flat(m.Valves)); j.Arr("craneHook", m.CraneHook);
            j.Arr("gantryHook", new[] { (p.GantryLegs[0][0] + p.GantryLegs[3][0] + p.GantryLeg) / 2, p.DeckY, (p.GantryLegs[0][1] + p.GantryLegs[3][1] + p.GantryLeg) / 2 });
            j.Arr("podPads", new[] { p.PodPad.CX, 0, p.PodPad.CZ, (int)StopKind.Refuel, p.PodPadB.CX, 0, p.PodPadB.CZ, (int)StopKind.Checkpoint });
            j.Arr("liftPockets", Flat(m.LiftPockets));
            j.Arr("depot", m.Depot); j.Arr("dock", m.Dock); j.Arr("pickup", m.Pickup);
            var res = new List<int>(); foreach (var r in m.Reserve) { res.Add(r.X0); res.Add(r.Z0); res.Add(r.X1); res.Add(r.Z1); }
            j.Arr("reserve", res.ToArray()); j.Int("sitesWanted", m.SitesWanted); j.Int("tries", m.Tries);
            j.EndItem(); j.EndList();

            j.List("stops");
            foreach (var st in m.Stops)
            {
                j.Item(); j.Str("kind", st.Kind.ToString()); j.Str("name", st.Name); j.Int("x", st.X); j.Int("z", st.Z);
                var ctl = new List<int>(); for (int k = 0; k < st.Controls.Length; k++) { ctl.Add(st.Controls[k][0]); ctl.Add(st.Controls[k][2]); ctl.Add(st.ControlR[k]); }
                j.Arr("controls", ctl.ToArray()); j.Arr("plaza", new[] { st.Plaza.X0, st.Plaza.Z0, st.Plaza.X1, st.Plaza.Z1 }); j.Arr("posts", Flat(st.Posts));
                j.EndItem();
            }
            j.EndList();

            j.List("ambush");
            foreach (var a in m.Ambush) { j.Item(); j.Int("leg", a[0]); j.Int("side", a[1]); j.Int("x", a[2]); j.Int("y", a[3]); j.Int("z", a[4]); j.Int("cover", a[5]); j.EndItem(); }
            j.EndList();

            j.List("sites");
            for (int i = 0; i < m.Strike.Length; i++)
            {
                var s = m.Strike[i];
                j.Item(); j.Int("x", s.X); j.Int("z", s.Z); j.Int("w", s.W); j.Int("d", s.D); j.Arr("support", s.Support);
                var sm = new List<int>();
                foreach (var mk in m.Marks) if (mk.Kind == FoundryMarkKind.Support && mk.Ref == i) { sm.Add(mk.X); sm.Add(mk.Y); sm.Add(mk.Z); }
                j.Arr("supportMarks", sm.ToArray());
                j.Arr("posts", Flat(s.Posts)); if (s.Perch != null) j.Arr("perch", s.Perch);
                j.Arr("entry", s.Entry); j.Arr("altEntry", s.AltEntry); j.Int("anchored", s.Anchored ? 1 : 0);
                j.EndItem();
            }
            j.EndList();
        }

        // ---- hazards and spawn doors (data only: the Convoy thread's rules read them)

        public static List<MapHazard> Hazards(MapSpec spec)
        {
            var o = new List<MapHazard>();
            foreach (var e in Items(spec, "hazards"))
            {
                string kind = e.Str("kind");
                if (kind != "pour" && kind != "drop" && kind != "sweep" && kind != "burst" && kind != "live") throw new FormatException("hazard '" + e.Str("id") + "': kind is pour, drop, sweep, burst or live");
                var h = new MapHazard { Id = e.Str("id"), Kind = kind, Stop = e.Int("stop", -1), Trigger = e.Arr("trigger"), Armour = e.Int("armour", 0),
                    Rects = e.Arr("rects") ?? new int[0], Disc = e.Arr("disc"), Door = e.Str("door"), Blocks = e.Arr("blocks"), Missions = e.Str("missions", "convoy"),
                    Seconds = e.Int("seconds", kind == "sweep" ? 4 : 0), Clears = e.Arr("clears"),
                    Pivot = e.Arr("pivot"), Arm = e.Int("arm", 0), From = e.Int("from", 0), To = e.Int("to", 0), Height = e.Int("height", 0), Width = e.Int("width", kind == "sweep" ? 4 : 0) };
                if (kind == "sweep")
                {
                    if (h.Pivot == null || h.Pivot.Length != 3) throw new FormatException("hazard '" + h.Id + "': a sweep's pivot is x, y, z");
                    if (h.Arm <= 0) throw new FormatException("hazard '" + h.Id + "': a sweep's arm is over 0 m");
                    if (h.From >= h.To || h.To - h.From > 360) throw new FormatException("hazard '" + h.Id + "': a sweep runs from < to, at most 360 degrees");
                    if (h.Height < 0) throw new FormatException("hazard '" + h.Id + "': a sweep's height is 0 or more");
                    if (h.Seconds <= 0) throw new FormatException("hazard '" + h.Id + "': a sweep's seconds is over 0");
                    if (h.Width <= 0) throw new FormatException("hazard '" + h.Id + "': a sweep's width is over 0 m");
                }
                else if (h.Pivot != null || h.Width != 0) throw new FormatException("hazard '" + h.Id + "': only a sweep has a pivot or a width");
                if (h.Trigger == null || h.Trigger.Length != 3) throw new FormatException("hazard '" + h.Id + "': trigger is x, y, z");
                if (h.Rects.Length % 4 != 0) throw new FormatException("hazard '" + h.Id + "': rects are x0, z0, x1, z1 each");
                if (h.Disc != null && h.Disc.Length != 3) throw new FormatException("hazard '" + h.Id + "': disc is x, z, r");
                if (h.Blocks != null && h.Blocks.Length % 6 != 0) throw new FormatException("hazard '" + h.Id + "': blocks are x, y, z, w, h, d each");
                if (h.Clears != null && h.Clears.Length % 6 != 0) throw new FormatException("hazard '" + h.Id + "': clears are x, y, z, w, h, d each");
                if (h.Seconds < 0) throw new FormatException("hazard '" + h.Id + "': seconds is 0 or more");
                // GDD-D206: a burst blows round its disc (x, z, r 1 to 20 m); a live floor needs the rects it electrifies
                if (kind == "burst" && (h.Disc == null || h.Disc[2] < 1 || h.Disc[2] > 20)) throw new FormatException("hazard '" + h.Id + "': a burst's disc is x, z, r (r 1 to 20 m)");
                if (kind == "live" && h.Rects.Length == 0) throw new FormatException("hazard '" + h.Id + "': a live floor needs its rects");
                o.Add(h);
            }
            return o;
        }

        /// <summary>A sweep's area as a box (x0, z0, x1, z1): the pivot grown by the arm and half its hit band (conservative: the whole circle).</summary>
        public static Rect2 SweepBox(MapHazard h) { int r = h.Arm + (h.Width + 1) / 2; return new Rect2(h.Pivot[0] - r, h.Pivot[2] - r, h.Pivot[0] + r + 1, h.Pivot[2] + r + 1); }

        /// <summary>The hazards as an ext "hazards" list (the fields Hazards reads, only those set): what Hazards reads back, field for field.</summary>
        public static void WriteHazards(MapJson j, IList<MapHazard> hz)
        {
            j.List("hazards");
            foreach (var h in hz)
            {
                j.Item(); j.Str("id", h.Id); j.Str("kind", h.Kind); j.Int("stop", h.Stop); j.Arr("trigger", h.Trigger);
                if (h.Armour != 0) j.Int("armour", h.Armour);
                if (h.Rects != null && h.Rects.Length > 0) j.Arr("rects", h.Rects);
                if (h.Disc != null) j.Arr("disc", h.Disc);
                if (h.Door != null) j.Str("door", h.Door);
                if (h.Blocks != null) j.Arr("blocks", h.Blocks);
                if (h.Clears != null) j.Arr("clears", h.Clears);
                if (h.Seconds != 0) j.Int("seconds", h.Seconds);
                if (h.Pivot != null) { j.Arr("pivot", h.Pivot); j.Int("arm", h.Arm); j.Int("from", h.From); j.Int("to", h.To); j.Int("height", h.Height); j.Int("width", h.Width); }
                j.Str("missions", h.Missions);
                j.EndItem();
            }
            j.EndList();
        }

        public static List<MapSpawnDoor> Doors(MapSpec spec)
        {
            var o = new List<MapSpawnDoor>();
            foreach (var e in Items(spec, "doors"))
            {
                var d = new MapSpawnDoor { Id = e.Str("id"), Pos = e.Arr("pos"), Facing = e.Int("facing"), Mouth = e.Arr("mouth"), HatchY = e.Int("hatchY", 0), RouteM = e.Int("routeM") };
                if (d.Pos == null || d.Pos.Length != 3 || d.Mouth == null || d.Mouth.Length != 4 || d.Facing < 0 || d.Facing > 3)
                    throw new FormatException("door '" + d.Id + "': pos x, y, z, mouth x0, z0, x1, z1 and facing 0 to 3");
                o.Add(d);
            }
            return o;
        }

        // ---- vaults and relays as marks (VaultSites' and RelaySites' Holds), appended to a level's marks

        /// <summary>
        /// The map's vaults (a Vault mark, Holds[0] its band, then its cameras, Holds[0] the vault's mark index) and relays (a Relay mark
        /// whose tier mask holds its alert tier and every tier above; kind Street, no jet spot, no fallbacks). The shared loader's marks pass
        /// should call this, or take it over, so a map has one reading.
        /// </summary>
        public static void SpotMarks(MapSpec spec, RaidLevel lv)
        {
            // GDD-D197 (kr0 2026-11-23: "Every uplink missions has relays. It's part of the uplink def."): an authored map's relays go through
            // RelaySites.PlaceAuthored, as the Undercity's do: every relay stands at every alert, its kind (Street, Under, Pocket, or Roof with its
            // jet cell) read off the grid, and the lock asks for all of them (GDD-D197). Vaults as below. Call after Finish (the
            // extract and the grid are set).
            var vaultsOnly = new MapSpec(); foreach (var v in spec.Vaults) vaultsOnly.Vaults.Add(v);
            SpotMarks(vaultsOnly, lv.Marks);
            if (spec.Relays.Count == 0) return;
            var spots = new List<int[]>(); foreach (var r in spec.Relays) spots.Add(new[] { r.X, r.Y, r.Z });
            RelaySites.PlaceAuthored(lv, spots);
        }

        /// <summary>The list form (no level): vault and camera marks, and relays as Street marks in the tiers of their alert (the pre-D197 reading,
        /// kept for tests of the file format; the build uses SpotMarks(spec, level)).</summary>
        public static void SpotMarks(MapSpec spec, List<Mark> marks)
        {
            foreach (var v in spec.Vaults)
            {
                int at = marks.Count;
                marks.Add(new Mark(MarkKind.Vault, v.X, v.Y, v.Z, new[] { v.Band }));
                if (v.Cams != null) foreach (var c in v.Cams) marks.Add(new Mark(MarkKind.Camera, c.X, c.Y, c.Z, new[] { at }));
            }
            foreach (var r in spec.Relays)
            {
                int mask = 0;
                for (int alert = Math.Max(1, r.Alert); alert <= 3; alert++) mask |= RelaySites.TierOf(alert);
                var holds = new int[6 + 3 * RelaySites.Fallbacks];
                for (int i = 0; i < holds.Length; i++) holds[i] = -1;
                holds[0] = mask; holds[1] = (int)RelayKind.Street; holds[2] = 0;
                marks.Add(new Mark(MarkKind.Relay, r.X, r.Y, r.Z, holds));
            }
        }

        // ---- helpers

        static MapExt One(MapSpec spec, string name)
        {
            var l = Items(spec, name);
            if (l.Count != 1) throw new FormatException("ext." + name + ": exactly one item expected, found " + l.Count);
            return l[0];
        }

        static List<MapExt> Items(MapSpec spec, string name) => spec.Ext.TryGetValue(name, out var l) ? l : new List<MapExt>();

        public static StopKind StopKindOf(string name)
        {
            foreach (StopKind k in Enum.GetValues(typeof(StopKind))) if (string.Equals(k.ToString(), name, StringComparison.Ordinal)) return k;
            throw new FormatException("stop kind '" + name + "' unknown");
        }

        static int Round(long mm) => (int)((mm + 500) / 1000);   // MissionSites.Round

        static int[][] Pts(int[] flat)
        {
            if (flat == null) return null;
            if (flat.Length % 3 != 0) throw new FormatException("a point list is x, y, z each");
            var o = new int[flat.Length / 3][];
            for (int i = 0; i < o.Length; i++) o[i] = new[] { flat[3 * i], flat[3 * i + 1], flat[3 * i + 2] };
            return o;
        }

        static int[] Flat(int[][] pts)
        {
            var o = new int[pts.Length * 3];
            for (int i = 0; i < pts.Length; i++) { o[3 * i] = pts[i][0]; o[3 * i + 1] = pts[i][1]; o[3 * i + 2] = pts[i][2]; }
            return o;
        }

        static int[][] Xz(int[][] pts) { var o = new int[pts.Length][]; for (int i = 0; i < pts.Length; i++) o[i] = new[] { pts[i][0], pts[i][2] }; return o; }

        static Rect2 Rect(int[] a) => a != null && a.Length == 4 ? new Rect2(a[0], a[1], a[2], a[3]) : throw new FormatException("a rect is x0, z0, x1, z1");
    }
}
