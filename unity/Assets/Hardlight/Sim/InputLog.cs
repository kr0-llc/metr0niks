using Metr0niks.Core;

namespace Hardlight.Sim
{
    // A raid's input tape plus what the raid was built with. Replaying it on a fresh raid with the same seed rebuilds the
    // same state (the co-op contract).
    public sealed class InputLog : InputTape<PilotInput>
    {
        public Loadout[] Loadouts; public int Level = 1; public LevelPlan Plan;
        public HlMoveTune Move;                           // the raid's tune; null = the defaults (TDD-D28)
        public byte Flags => (byte)(Move != null && !Move.IsDefault ? 1 : 0);   // bit 0: a changed tune rides with the log (NetMsg writes it as the flag byte)

        public InputLog(int seed, int players, Loadout[] loadouts = null, int level = 1, LevelPlan plan = null, HlMoveTune move = null) : base(seed, players)
        { Loadouts = loadouts; Level = level; Plan = plan; Move = move; }

        /// props: the raid's propaganda targets (GDD-D135, Raid.Propaganda). A raid the runner built has a list, and its replay needs the
        /// same one or the hashes part at the first torn board; a raid built without one replays with none.
        public Raid Replay(bool waves = true, System.Collections.Generic.IReadOnlyList<PropTarget> props = null)
        {
            var r = new Raid(Seed, Players, waves, HlTune.Seed, null, Loadouts, Level, Plan, null, Move != null ? Move.With(_ => { }) : null);   // null speed: the tune's own (the default is HlTune.MechSpeed)
            if (props != null) r.SetPropaganda(props);
            var frame = new PilotInput[Players];
            for (int t = 0; t < Ticks; t++)
            {
                for (int i = 0; i < Players; i++) frame[i] = Inputs[t * Players + i];
                r.Step(frame);
            }
            return r;
        }
    }
}
