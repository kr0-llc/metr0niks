using Metr0niks.Core;

namespace Hardlight.Sim
{
    // A raid's input tape plus what the raid was built with. Replaying it on a fresh raid with the same seed rebuilds the
    // same state (the co-op contract).
    public sealed class InputLog : InputTape<PilotInput>
    {
        public Loadout[] Loadouts; public int Level = 1; public LevelPlan Plan;
        public HlMoveTune Move;                           // the raid's tune; null = the defaults (TDD-D28)
        public byte Flags => (byte)(Move != null && !Move.IsDefault ? 1 : 0);   // bit 0 only: a changed tune rides with the log. Not the wire byte: NetMsg writes RaidSetup's own flag byte (bit 0 the tune, bit 1 MissionTune's, bit 2 the GDD-D133 switch, carried here as Rules)

        public RaidSpec Spec;                             // the raid's kind, profile, rule, boss and mission tune; null = the Uplink / Undercity spec at Level (TDD-D37)
        public RulesProfile Rules;                        // the raid's rules; null = RulesProfile.Default (GDD-D133's switch: RulesProfile.WardenUplink)

        public InputLog(int seed, int players, Loadout[] loadouts = null, int level = 1, LevelPlan plan = null, HlMoveTune move = null, RulesProfile rules = null, RaidSpec spec = null) : base(seed, players)
        { Loadouts = loadouts; Level = level; Plan = plan; Move = move; Rules = rules; Spec = spec; }

        /// props: the raid's propaganda targets (GDD-D135, Raid.Propaganda). A raid the runner built has a list, and its replay needs the
        /// same one or the hashes part at the first torn board; a raid built without one replays with none.
        public Raid Replay(bool waves = true, System.Collections.Generic.IReadOnlyList<PropTarget> props = null)
        {
            var mv = Move != null ? Move.With(_ => { }) : null;
            var r = Spec == null ? new Raid(Seed, Players, waves, HlTune.Seed, null, Loadouts, Level, Plan, Rules, mv)
                : new Raid(Spec.Alert == Level ? Spec : Spec.With(x => x.Alert = Level), Seed, Players, waves, HlTune.Seed, null, Loadouts, Plan, Rules, mv);   // null speed: the tune's own (the default is HlTune.MechSpeed)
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
