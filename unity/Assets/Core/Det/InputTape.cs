using System.Collections.Generic;

namespace Metr0niks.Core
{
    // Every tick's inputs, one TInput per player, in one flat list (stride Players, no array per tick). Replaying a tape on a
    // fresh sim with the same seed rebuilds the same state: inputs in, identical state out (the co-op contract).
    public class InputTape<TInput> where TInput : struct
    {
        public readonly int Seed, Players;
        public readonly List<TInput> Inputs = new List<TInput>();
        public int Ticks => Players == 0 ? 0 : Inputs.Count / Players;

        public InputTape(int seed, int players) { Seed = seed; Players = players; }

        public void Record(TInput[] inputs)
        {
            for (int i = 0; i < Players; i++) Inputs.Add(inputs != null && i < inputs.Length ? inputs[i] : default);
        }
    }
}
