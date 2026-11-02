using System.Collections.Generic;

namespace Hardlight.Sim
{
    // Every tick's inputs, one PilotInput per player. Replaying a log on a fresh raid with the same seed rebuilds the
    // same state (the co-op contract: inputs in, identical state out).
    public sealed class InputLog
    {
        public readonly int Seed, Players;
        public readonly List<PilotInput[]> Frames = new List<PilotInput[]>();

        public InputLog(int seed, int players) { Seed = seed; Players = players; }

        public void Record(PilotInput[] inputs)
        {
            var f = new PilotInput[Players];
            for (int i = 0; i < Players && inputs != null && i < inputs.Length; i++) f[i] = inputs[i];
            Frames.Add(f);
        }

        public Raid Replay(bool waves = true)
        {
            var r = new Raid(Seed, Players, waves);
            foreach (var f in Frames) r.Step(f);
            return r;
        }
    }
}
