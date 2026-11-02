using System.Collections.Generic;

namespace Hardlight.Sim
{
    // Every tick's inputs, one PilotInput per player, in one flat list (stride Players, no array per tick).
    // Replaying a log on a fresh raid with the same seed rebuilds the same state (the co-op contract:
    // inputs in, identical state out).
    public sealed class InputLog
    {
        public readonly int Seed, Players;
        public readonly List<PilotInput> Inputs = new List<PilotInput>();
        public int Ticks => Players == 0 ? 0 : Inputs.Count / Players;

        public InputLog(int seed, int players) { Seed = seed; Players = players; }

        public void Record(PilotInput[] inputs)
        {
            for (int i = 0; i < Players; i++) Inputs.Add(inputs != null && i < inputs.Length ? inputs[i] : default);
        }

        public Raid Replay(bool waves = true)
        {
            var r = new Raid(Seed, Players, waves);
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
