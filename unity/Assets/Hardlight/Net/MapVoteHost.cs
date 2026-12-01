using System;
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
