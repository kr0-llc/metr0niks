using System;

namespace Hardlight.Netplay
{
    // The co-op city map on the wire (GDD-D232, TDD-D56; plan "Ops Orbit city map", slice D). Engine-free: the messages, a pilot's cursor and the
    // gate that keeps cursors at 10 a second. Three message kinds ride the reliable channel (protocol 117):
    //   MapState  host to all:   the encoded CityMapState (seq, phase, district, viewed step, ready mask, garage mask; CityMapState.Encode)
    //   MapIntent guest to host: seq u16, kind byte (Metr0niks.Core.MapIntent), arg byte; the host applies it and answers with MapState
    //   Cursor    pilot to host, host to the others: slot, space, x, y, z (int16)
    // Each machine projects a cursor's point with its own camera, so cursors agree across aspect ratios.

    /// One pilot's map pointer. Space Off: not on the map (in the garage, the lobby); Planet: decimetres from the planet's centre; Ground:
    /// decimetres from the district's origin; Card: the 1920 x 1080 reference canvas (centre 0, 0), in pixels (z unused).
    public struct MapCursor : IEquatable<MapCursor>
    {
        public const byte Off = 0, Planet = 1, Ground = 2, Card = 3;
        public byte Slot, Space; public short X, Y, Z;

        public bool OnMap => Space != Off;
        public bool Equals(MapCursor o) => Slot == o.Slot && Space == o.Space && X == o.X && Y == o.Y && Z == o.Z;
        public override bool Equals(object o) => o is MapCursor c && Equals(c);
        public override int GetHashCode() => (Slot | Space << 8 | (X & 0xff) << 16) ^ (Y << 4) ^ (Z << 12);
        public override string ToString() => $"slot {Slot} space {Space} ({X}, {Y}, {Z})";

        /// A metre value as decimetres, clamped to int16.
        public static short Dm(float metres) { double v = Math.Round(metres * 10.0); return (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, v)); }
        /// A pixel value clamped to int16.
        public static short Px(float px) { double v = Math.Round(px); return (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, v)); }

        /// Moved far enough from was to be worth a message: a new space always; MinMovePx on a card; MinMoveDm in a world space.
        public static bool Moved(MapCursor was, MapCursor now)
        {
            if (was.Space != now.Space) return true;
            if (now.Space == Off) return false;
            int d = Math.Max(Math.Abs(was.X - now.X), Math.Max(Math.Abs(was.Y - now.Y), Math.Abs(was.Z - now.Z)));
            return d >= (now.Space == Card ? MapSync.MinMovePx : MapSync.MinMoveDm);
        }
    }

    /// The 10 Hz cap for one pilot's cursor, last value wins: Offer every frame, Take sends at most once per Interval, and only a value that moved
    /// (MapCursor.Moved) from the one sent last, or the same one again after KeepAlive. A value held back by the cap goes out on the next free
    /// slot, so the last place always arrives.
    public sealed class CursorGate
    {
        readonly double interval; readonly bool needMove;
        MapCursor pending, sent; bool hasPending, hasSent; double lastAt = double.NegativeInfinity;

        public CursorGate(double interval = MapSync.Interval, bool needMove = true) { this.interval = interval; this.needMove = needMove; }

        public void Offer(MapCursor c) { pending = c; hasPending = true; }

        public bool Take(double now, out MapCursor c)
        {
            c = pending;
            if (!hasPending || now - lastAt < interval) return false;
            bool same = needMove ? !MapCursor.Moved(sent, pending) : sent.Equals(pending);
            if (hasSent && same && (pending.Space == MapCursor.Off || now - lastAt < MapSync.KeepAlive)) { hasPending = false; return false; }   // a still pointer is said again every KeepAlive s, so it never goes stale
            sent = pending; hasSent = true; hasPending = false; lastAt = now;
            return true;
        }

        /// Forget what was sent (a new room): the next offer goes out at once.
        public void Reset() { hasPending = false; hasSent = false; lastAt = double.NegativeInfinity; }
    }

    public static class MapSync
    {
        public const double Interval = 0.1;          // at most 10 cursor messages a second per pilot
        public const int MinMovePx = 4, MinMoveDm = 2;
        /// A pointer that has not moved is sent again this often (a partner who stops moving stays on screen; an Off is said once).
        public const double KeepAlive = 2.0;
        /// A partner's cursor with no news for this long is hidden (a cut link; a pilot sends Off when it leaves the map).
        public const double CursorStale = 5.0;

        public static byte[] StateMsg(byte[] encoded) { var w = new W(MsgKind.MapState); foreach (var b in encoded) w.B(b); return w.Done(); }
        public static byte[] IntentMsg(ushort seq, byte kind, byte arg) => new W(MsgKind.MapIntent).S((short)seq).B(kind).B(arg).Done();
        public static byte[] CursorMsg(MapCursor c) => new W(MsgKind.Cursor).B(c.Slot).B(c.Space).S(c.X).S(c.Y).S(c.Z).Done();

        public static MapCursor ReadCursor(R r) => new MapCursor { Slot = r.B(), Space = r.B(), X = r.S(), Y = r.S(), Z = r.S() };

        /// Seq a is newer than seq b on a wrapping u16 clock.
        public static bool Newer(ushort a, ushort b) => (short)(a - b) > 0;
        public static ushort SeqOf(byte[] encoded) => encoded == null || encoded.Length < 2 ? (ushort)0 : (ushort)(encoded[0] | encoded[1] << 8);
    }
}

namespace Hardlight.Netplay
{
    /// The host's side of the shared map's DEPLOY vote (GDD-D232 (4); slice D2, fix pass M3, S4), engine-free so the loopback tests run the
    /// same steps as the game. Each frame: a change in the connected pilots clears every vote; a pilot off the map has none; the map's votes
    /// are the room's ready (NetHost.SetPilotReady, the only ready while NetHost.MapVotes is on); and the call: Start when every connected
    /// pilot voted in the district the host can deploy (prepare makes it the host's op; null or why not), Cancel when the countdown stopped.
    /// A Start that cannot begin (prepare refused, RequestStart false) waits for the votes to change before it tries again.
    public sealed class MapVoteHost
    {
        byte latchedReady; bool latched;
        public string LastError { get; private set; }

        public Metr0niks.Core.RoomDeploy Tick(NetHost h, Metr0niks.Core.CityMapState m, bool hostOnMap, bool canDeploy, Func<string> prepare)
        {
            LastError = null;
            byte conn = h.ConnectedMask();
            m.SetConnected(conn);
            for (int s = 0; s < Metr0niks.Core.CityMapState.MaxSlots; s++)
            {
                bool c = (conn >> s & 1) != 0;
                m.SetInGarage(s, c && (s == 0 ? !hostOnMap : !h.Cursors[s].OnMap));
                if (!c) m.SetReady(s, false);
            }
            for (int s = 0; s < h.Pilots.Count; s++) h.SetPilotReady(s, m.IsReady(s));
            if (latched && m.Ready != latchedReady) latched = false;
            var call = m.RoomCall(conn, h.CountdownLeft >= 0, canDeploy);
            if (call == Metr0niks.Core.RoomDeploy.Start)
            {
                if (latched) return Metr0niks.Core.RoomDeploy.Wait;
                LastError = prepare != null ? prepare() : null;
                if (LastError != null) { for (int s = 0; s < Metr0niks.Core.CityMapState.MaxSlots; s++) m.SetReady(s, false); return Metr0niks.Core.RoomDeploy.Wait; }
                if (!h.RequestStart()) { latched = true; latchedReady = m.Ready; return Metr0niks.Core.RoomDeploy.Wait; }
                return Metr0niks.Core.RoomDeploy.Start;
            }
            return call;
        }
    }
}
