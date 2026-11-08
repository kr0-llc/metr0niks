using System.Collections.Generic;
using Hardlight.Sim;

namespace Hardlight.Dev
{
    // The co-op host's dev state on its way into the frame. The console sets a flag or queues an op here; HlRunner.SampleLocal
    // stamps it into the host's own sampled input (Stamp), so every machine applies it in Raid.Step on the same tick, and the
    // InputLog, the rejoin backlog and a desync replay carry it for free. One op per input; the flags ride along with each.
    // Bound to one Raid: a new raid (a new co-op drop) starts with every flag off and nothing pending.
    public sealed class NetDevQueue
    {
        readonly Queue<(byte op, short arg)> ops = new Queue<(byte op, short arg)>();
        byte flags; bool dirty; Raid raid;

        /// The host's dev flags as last asked for (DevOps bits 0-4), sent or not.
        public byte Flags => flags;
        /// Inputs still to be stamped.
        public int Pending => ops.Count > 0 ? ops.Count : dirty ? 1 : 0;

        public void Clear() { ops.Clear(); flags = 0; dirty = false; }

        void Bind(Raid r) { if (r != raid) { Clear(); raid = r; } }

        public void SetFlag(Raid r, byte bit, bool on)
        {
            Bind(r);
            flags = (byte)(on ? flags | bit : flags & ~bit); dirty = true;
        }

        public void Op(Raid r, byte op, short arg) { Bind(r); ops.Enqueue((op, arg)); }

        /// The host's input with the pending dev state in it; unchanged when nothing is pending.
        public PilotInput Stamp(Raid r, PilotInput p)
        {
            Bind(r);
            if (!dirty && ops.Count == 0) return p;
            byte op = 0; short arg = 0;
            if (ops.Count > 0) (op, arg) = ops.Dequeue();
            dirty = false;
            return p.WithDev((byte)(DevOps.Set | flags), op, arg);
        }
    }
}
