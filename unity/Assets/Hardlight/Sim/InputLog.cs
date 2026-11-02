using Metr0niks.Core;

namespace Hardlight.Sim
{
    // A raid's input tape plus what the raid was built with. Replaying it on a fresh raid with the same seed rebuilds the
    // same state (the co-op contract).
    public sealed class InputLog : InputTape<PilotInput>
    {
        public Loadout[] Loadouts; public int Level = 1; public LevelPlan Plan;

        public InputLog(int seed, int players, Loadout[] loadouts = null, int level = 1, LevelPlan plan = null) : base(seed, players)
        { Loadouts = loadouts; Level = level; Plan = plan; }

        public Raid Replay(bool waves = true)
        {
            var r = new Raid(Seed, Players, waves, HlTune.Seed, HlTune.MechSpeed, Loadouts, Level, Plan);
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
