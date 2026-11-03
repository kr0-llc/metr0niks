using Hardlight.Runtime;
using Hardlight.Sim;

namespace Hardlight.Dev
{
    // What the console works on: the live game (runner and HlGame, looked up each time so a scene reload is safe) or, in a test,
    // a bare Raid or a given runner. Dev switches are refused in a networked session (multiplayer stays clean), whether the raid
    // is live or the lobby is up.
    public sealed class DevContext
    {
        readonly bool live; readonly HlRunner run; readonly HlGame game; readonly Raid fixedRaid;
        public bool NetLocked;                 // tests: pretend a networked session is up

        DevContext(bool live, HlRunner run, HlGame game, Raid raid) { this.live = live; this.run = run; this.game = game; fixedRaid = raid; }
        public static DevContext Live() => new DevContext(true, null, null, null);
        public static DevContext Of(Raid raid) => new DevContext(false, null, null, raid);
        public static DevContext Of(HlRunner run, HlGame game) => new DevContext(false, run, game, null);

        public HlRunner Run => live ? HlRunner.Instance : run;
        public HlGame Game => live ? HlGame.Instance : game;
        public Raid Raid { get { var r = Run; return r != null && r.Raid != null ? r.Raid : fixedRaid; } }
        public int Idx => Run != null ? Run.LocalIdx : 0;
        public Mech Mech { get { var r = Raid; return r != null && r.Mechs.Count > Idx ? r.Mechs[Idx] : null; } }
        public bool Net => NetLocked || (Run != null && Run.NetLive) || (Game != null && Game.Link != null && Game.Link.Feed != null);
    }

    // The switches a session keeps across raids (a restart builds a new Raid): the host re-applies them to each new one.
    public sealed class DevSession
    {
        public DevFlags Flags;
        public bool Sandboxed;                 // the save has been moved to a temp folder for this session
        public string ShotsDir;                // -hlshots
    }
}
