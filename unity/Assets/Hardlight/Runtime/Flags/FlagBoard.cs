using System;
using System.Collections.Generic;
using Hardlight.Sim;

namespace Hardlight.Runtime
{
    public enum FlagKind : byte { None = 0, Here = 1, Enemy = 2, Pod = 3, Crate = 4 }

    // How a flag left the board (the juicer's Ended event).
    public enum FlagEnd : byte { Expired, Replaced, Removed, TargetGone, Lost }

    // One crew Flag on the board. Positions follow a flagged enemy, pod or crate every tick; a Here flag stays put.
    public sealed class Flag
    {
        public int Serial;            // unique on this machine; the echo and its frame copy share one, so a view keeps one object
        public int Slot;              // the pilot (0 host or solo, 1 guest): the owner's colour
        public FlagKind Kind;
        public int TargetId;          // enemy, pod or crate id; 0 for Here
        public bool AtMap;            // placed from the Netsight map
        public int PlacedTick;        // sim tick it was placed on (an echo: the tick it was pressed on)
        public float X, Y, Z;         // where it is now (the target's centre or the point)
        public bool Echo;             // my own press, shown before its frame arrives
        public string Label => FlagBoard.Label(Kind);
        public int TicksLeft(int tick) => Math.Max(0, PlacedTick + FlagBoard.Life - tick);
    }

    // The crew Flag board (GDD-D91, middle mouse; not the Ping ability). A view model: engine-free, it never writes the Raid, and the
    // StateHash never sees it. Every machine feeds it the same frames after each step, so the flags agree by sim tick (expiry included,
    // and a rejoin fast-forward keeps only the live ones). My own press shows at once as an echo (Echo) and the frame copy replaces it.
    // Rules: 8 s (480 ticks); at most 3 per pilot (the oldest is replaced); a flag within 3 m of your own live one, or on the same
    // target, removes it; 0.25 s (15 ticks) per-pilot repeat gap; an Enemy flag ends on the kill, a Pod or Crate flag when it is taken.
    // The sender is authoritative (review R1-2): the 15-tick gap is the sender's, kept by Echo on its local tick, and a press the echo
    // refuses is never sent. The frame keeps a looser gap (FrameGap) only against a hacked guest: the input delay moves by at most
    // MaxDelay - MinDelay (8 ticks), so a press the sender accepted is never dropped by the frame. An echo is matched to its frame by the
    // pilot's 3-bit press counter (PilotInput.FlagCountMask), not by order or tick.
    public sealed class FlagBoard
    {
        public const int Life = 480, PerPilot = 3, RepeatGap = 15, FrameGap = 7, EchoWait = 45;
        public const float NearRemove = 3f, AimSnap = 2.5f, MapSnap = 4f;

        readonly List<Flag> all = new List<Flag>();          // confirmed flags and echoes, oldest first
        readonly List<Flag> visible = new List<Flag>();
        readonly HashSet<int> hidden = new HashSet<int>();   // confirmed flags an echo removed or replaced (waiting for the frame)
        readonly List<Pending> echoes = new List<Pending>();
        readonly Dictionary<int, int> lastPress = new Dictionary<int, int>(), lastEcho = new Dictionary<int, int>();
        int serials; bool dirty = true;

        sealed class Pending { public int Slot, Tick, Serial, Count; public List<int> Hid = new List<int>(); }

        /// A flag shows up (a press, or my echo). Not raised again when the frame copy confirms the echo.
        public event Action<Flag> Placed;
        /// A flag leaves the board (expired, replaced, re-flagged off, target gone, or an echo the frame never confirmed).
        public event Action<Flag, FlagEnd> Ended;
        /// True while the runner fast-forwards (a rejoin or resync): the board still updates, the views stay quiet (no chirp).
        public bool Silent;

        /// The flags to draw: confirmed and echoes, minus any an echo already took off. Oldest first.
        public IReadOnlyList<Flag> Live { get { Rebuild(); return visible; } }
        public int Count { get { Rebuild(); return visible.Count; } }

        public static string Label(FlagKind k) => k == FlagKind.Enemy ? "Enemy" : k == FlagKind.Pod ? "Pod" : k == FlagKind.Crate ? "Crate" : "Here";
        public static FlagKind KindOf(byte flag) => (FlagKind)(flag & PilotInput.FlagKindMask);
        public static int CountOf(byte flag) => (flag & PilotInput.FlagCountMask) >> PilotInput.FlagCountShift;

        public void Clear()
        {
            all.Clear(); hidden.Clear(); echoes.Clear(); lastPress.Clear(); lastEcho.Clear(); dirty = true;
        }

        // ---- what a press flags

        /// Kind by what is under the point. From the crosshair (atMap false): the enemy the ray stopped on, else a pod or the salvage crate
        /// within 2.5 m, else Here. From the map cursor: an enemy, then a pod, then a crate within 4 m across the ground, else Here.
        public static FlagKind Resolve(Raid r, float x, float y, float z, int enemyId, bool atMap, out int id)
        {
            id = 0;
            if (!atMap)
            {
                if (enemyId > 0 && FindEnemy(r, enemyId) != null) { id = enemyId; return FlagKind.Enemy; }
                float best = AimSnap * AimSnap;
                foreach (var p in r.Pods) { float d = D3(p.X - x, p.Y - y, p.Z - z); if (d <= best) { best = d; id = p.Id; } }
                if (id != 0) return FlagKind.Pod;
                best = AimSnap * AimSnap;
                foreach (var c in r.Crates) { float d = D3(c.X - x, c.Y - y, c.Z - z); if (d <= best) { best = d; id = c.Id; } }
                return id != 0 ? FlagKind.Crate : FlagKind.Here;
            }
            float b = MapSnap * MapSnap;
            foreach (var e in r.Enemies) { if (!e.Alive) continue; float d = D2(e.X - x, e.Z - z); if (d <= b) { b = d; id = e.Id; } }
            if (id != 0) return FlagKind.Enemy;
            b = MapSnap * MapSnap;
            foreach (var p in r.Pods) { float d = D2(p.X - x, p.Z - z); if (d <= b) { b = d; id = p.Id; } }
            if (id != 0) return FlagKind.Pod;
            b = MapSnap * MapSnap;
            foreach (var c in r.Crates) { float d = D2(c.X - x, c.Z - z); if (d <= b) { b = d; id = c.Id; } }
            return id != 0 ? FlagKind.Crate : FlagKind.Here;
        }

        /// A pilot's input with the flag stamped in: kind and id from Resolve, the press counter (0..7), and FlagAtP: the press point goes in
        /// Px..Pz when no hand slot is cast in it (the sim reads Px..Pz only with Power); on a cast tick a map flag shares the cast's map
        /// cursor (FlagAtP kept, Px..Pz untouched) and a crosshair flag rides the aim point.
        public static PilotInput Stamp(PilotInput p, Raid r, float x, float y, float z, int enemyId, bool atMap, int count = 0)
        {
            var k = Resolve(r, x, y, z, enemyId, atMap, out int id);
            int f = (byte)k | (atMap ? PilotInput.FlagFromMap : 0) | ((count & 7) << PilotInput.FlagCountShift);
            if (p.Power == 0) { f |= PilotInput.FlagAtP; p.Px = (int)Math.Round(x * 16f); p.Py = (int)Math.Round(y * 16f); p.Pz = (int)Math.Round(z * 16f); }
            else if (atMap) f |= PilotInput.FlagAtP;
            p.Flag = (byte)f; p.FlagId = (short)id;
            return p;
        }

        // ---- feeding

        /// After each sim step, with the frame just stepped and its tick (Raid.Tick after the step): new presses, then follow and expire.
        public void Feed(int tick, PilotInput[] frame, Raid r)
        {
            if (frame != null)
                for (int s = 0; s < frame.Length; s++)
                {
                    var p = frame[s];
                    if (p.Flag == 0 || KindOf(p.Flag) == FlagKind.None || (int)KindOf(p.Flag) > (int)FlagKind.Crate) continue;
                    if (lastPress.TryGetValue(s, out int lt) && tick - lt < FrameGap) continue;
                    lastPress[s] = tick;
                    Pending echo = null; int cnt = CountOf(p.Flag);
                    for (int i = 0; i < echoes.Count; i++) if (echoes[i].Slot == s && echoes[i].Count == cnt) { echo = echoes[i]; echoes.RemoveAt(i); break; }
                    Point(p, out float x, out float y, out float z);
                    Apply(s, KindOf(p.Flag), p.FlagId, (p.Flag & PilotInput.FlagFromMap) != 0, x, y, z, tick, r, false, echo);
                }
            Follow(tick, r);
            // an echo whose frame never came (the press was dropped): take it back and show what it had hidden
            for (int i = echoes.Count - 1; i >= 0; i--)
            {
                var e = echoes[i]; if (tick - e.Tick < EchoWait) continue;
                echoes.RemoveAt(i); DropEcho(e);
            }
        }

        // an echo whose frame never came: take its flag back and show what it had hidden
        void DropEcho(Pending e)
        {
            foreach (int sr in e.Hid) hidden.Remove(sr);
            for (int j = all.Count - 1; j >= 0; j--) if (all[j].Echo && all[j].Serial == e.Serial) { var f = all[j]; all.RemoveAt(j); if (!hidden.Remove(f.Serial)) Ended?.Invoke(f, FlagEnd.Lost); }
            dirty = true;
        }

        /// My own press, at once (before its frame): place or remove as the frame will, and remember it so the frame copy replaces it
        /// without a second Placed. Returns false inside the repeat gap or for no flag.
        public bool Echo(int slot, PilotInput p, Raid r)
        {
            if (p.Flag == 0 || KindOf(p.Flag) == FlagKind.None) return false;
            int tick = r.Tick;
            if (lastEcho.TryGetValue(slot, out int lt) && tick - lt < RepeatGap) return false;
            lastEcho[slot] = tick;
            Point(p, out float x, out float y, out float z);
            var pend = new Pending { Slot = slot, Tick = tick, Count = CountOf(p.Flag) };
            for (int i = echoes.Count - 1; i >= 0; i--) if (echoes[i].Slot == slot && echoes[i].Count == pend.Count) { var old = echoes[i]; echoes.RemoveAt(i); DropEcho(old); }   // the counter wrapped past an echo whose frame never came
            echoes.Add(pend);
            Apply(slot, KindOf(p.Flag), p.FlagId, (p.Flag & PilotInput.FlagFromMap) != 0, x, y, z, tick, r, true, pend);
            return true;
        }

        static void Point(PilotInput p, out float x, out float y, out float z)
        {
            if ((p.Flag & PilotInput.FlagAtP) != 0) { x = p.Pxf; y = p.Pyf; z = p.Pzf; }
            else { x = p.AimXf; y = p.AimYf; z = p.AimZf; }
        }

        // One press. echoing: an echo press (pend records what it shows and hides). Otherwise a frame press; pend is the echo it confirms.
        void Apply(int slot, FlagKind kind, int id, bool atMap, float x, float y, float z, int tick, Raid r, bool echoing, Pending pend)
        {
            dirty = true;
            bool quiet = !echoing && pend != null;           // the echo already told the views
            if (quiet)
            {
                foreach (int sr in pend.Hid) hidden.Remove(sr);
                for (int j = all.Count - 1; j >= 0; j--) if (all[j].Echo && all[j].Serial == pend.Serial) all.RemoveAt(j);
            }
            if (kind != FlagKind.Here && !TargetAt(r, kind, id, out x, out y, out z, x, y, z)) { kind = FlagKind.Here; id = 0; }
            // a press on (or within 3 m of) one of my own live flags takes it off. A frame press sees every confirmed flag (one an echo hid
            // is still real); an echo sees what is on screen, echoes included.
            for (int i = 0; i < all.Count; i++)
            {
                var f = all[i];
                if (f.Slot != slot || (echoing ? hidden.Contains(f.Serial) : f.Echo)) continue;
                bool same = (kind != FlagKind.Here && f.Kind == kind && f.TargetId == id) || D3(f.X - x, f.Y - y, f.Z - z) <= NearRemove * NearRemove;
                if (!same) continue;
                Take(f, FlagEnd.Removed, echoing, quiet, pend);
                return;
            }
            // at most 3 per pilot: the oldest goes
            int mine = 0; Flag oldest = null;
            foreach (var f in all)
            {
                if (f.Slot != slot || (echoing ? hidden.Contains(f.Serial) : f.Echo)) continue;
                mine++; if (oldest == null) oldest = f;
            }
            if (mine >= PerPilot && oldest != null) Take(oldest, FlagEnd.Replaced, echoing, quiet, pend);
            var n = new Flag { Serial = quiet && pend.Serial != 0 ? pend.Serial : ++serials, Slot = slot, Kind = kind, TargetId = id, AtMap = atMap, PlacedTick = tick, X = x, Y = y, Z = z, Echo = echoing };
            if (echoing) pend.Serial = n.Serial;
            all.Add(n);
            if (!quiet || pend.Serial == 0) Placed?.Invoke(n);
        }

        // Off the board: an echo only hides it until its frame comes; a frame press removes it (no second Ended if an echo already hid it).
        void Take(Flag f, FlagEnd why, bool echoing, bool quiet, Pending pend)
        {
            if (echoing) { hidden.Add(f.Serial); pend.Hid.Add(f.Serial); Ended?.Invoke(f, why); return; }
            all.Remove(f);
            bool wasHidden = hidden.Remove(f.Serial);
            if (!quiet && !wasHidden) Ended?.Invoke(f, why);
        }

        void Follow(int tick, Raid r)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var f = all[i];
                FlagEnd? end = null;
                if (f.Echo) { TargetAt(r, f.Kind, f.TargetId, out f.X, out f.Y, out f.Z, f.X, f.Y, f.Z); continue; }   // an echo follows but waits for its frame (EchoWait)
                if (tick - f.PlacedTick >= Life) end = FlagEnd.Expired;
                else if (f.Kind != FlagKind.Here)
                {
                    if (TargetAt(r, f.Kind, f.TargetId, out float x, out float y, out float z, f.X, f.Y, f.Z)) { f.X = x; f.Y = y; f.Z = z; }
                    else end = FlagEnd.TargetGone;
                }
                if (end == null) continue;
                all.RemoveAt(i); dirty = true;
                if (!hidden.Remove(f.Serial)) Ended?.Invoke(f, end.Value);
            }
        }

        static bool TargetAt(Raid r, FlagKind k, int id, out float x, out float y, out float z, float dx, float dy, float dz)
        {
            x = dx; y = dy; z = dz;
            switch (k)
            {
                case FlagKind.Enemy: { var e = FindEnemy(r, id); if (e == null) return false; x = e.X; y = e.CentreY; z = e.Z; return true; }
                case FlagKind.Pod: foreach (var p in r.Pods) if (p.Id == id) { x = p.X; y = p.Y; z = p.Z; return true; } return false;
                case FlagKind.Crate: foreach (var c in r.Crates) if (c.Id == id) { x = c.X; y = c.Y; z = c.Z; return true; } return false;
                default: return true;
            }
        }

        static Enemy FindEnemy(Raid r, int id) { foreach (var e in r.Enemies) if (e.Id == id && e.Alive) return e; return null; }
        static float D3(float x, float y, float z) => x * x + y * y + z * z;
        static float D2(float x, float z) => x * x + z * z;

        void Rebuild()
        {
            if (!dirty) return;
            visible.Clear(); foreach (var f in all) if (!hidden.Contains(f.Serial)) visible.Add(f);
            dirty = false;
        }
    }
}
