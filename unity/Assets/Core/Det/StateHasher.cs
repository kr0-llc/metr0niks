using System;

namespace Metr0niks.Core
{
    // FNV-1a over 64 bits: the state hash of a sim. Two sims with the same hash are in the same state. A struct passed
    // by ref, so hashing allocates nothing. A same-build guarantee (System.Math is not bit-identical across runtimes).
    public struct StateHasher
    {
        const ulong Prime = 1099511628211UL;
        public ulong Value;

        public static StateHasher Start() => new StateHasher { Value = 1469598103934665603UL };

        public void U(ulong v) { Value ^= v; Value *= Prime; }
        public void F(float v) => U((ulong)(uint)BitConverter.SingleToInt32Bits(v));
        public void B(bool v) => U(v ? 1UL : 0UL);
    }
}
