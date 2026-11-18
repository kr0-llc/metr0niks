using System.Collections.Generic;
using Hardlight.Sim;

namespace Hardlight.Dev
{
    // The co-op host's dev state on its way into the frame. The console sets a flag or queues an op here; HlRunner.SampleLocal
    // stamps it into the host's own sampled input (Stamp), so every machine applies it in Raid.Step on the same tick, and the
    // InputLog, the rejoin backlog and a desync replay carry it for free. One op per input; the flags ride along with each.
    // Bound to one Raid: a new raid (a new co-op drop) starts with every flag off and nothing pending, except what the host deferred
    // for it from the lobby (a co-op scenario's raid side, TDD-D42): Bind hands that to the first raid it sees after, once, and it is
    // stamped one op a tick from that raid's first sampled input.
    public sealed class NetDevQueue
    {
        readonly Queue<(byte op, short arg)> ops = new Queue<(byte op, short arg)>();
        readonly Queue<(byte op, short arg)> next = new Queue<(byte op, short arg)>();
        byte flags; bool dirty; Raid raid;
        byte nextFlags; bool nextDirty;

        /// The host's dev flags as last asked for (DevOps bits 0-4), sent or not.
        public byte Flags => flags;
        /// Inputs still to be stamped.
        public int Pending => ops.Count > 0 ? ops.Count : dirty ? 1 : 0;

        /// Inputs deferred from the lobby for the next co-op raid (not yet bound to a raid).
        public int Deferred => next.Count > 0 ? next.Count : nextDirty ? 1 : 0;

        public void Clear() { ops.Clear(); flags = 0; dirty = false; }

        /// Drops what the lobby deferred (HlDev.ResetFlags: a new Play starts clean).
        public void ClearDeferred() { next.Clear(); nextFlags = 0; nextDirty = false; }

        /// Lobby: a flag for the next co-op raid (it rides each of that raid's stamped inputs, like SetFlag).
        public void DeferFlag(byte bit, bool on) { nextFlags = (byte)(on ? nextFlags | bit : nextFlags & ~bit); nextDirty = true; }

        /// The most ops the lobby may defer (exploit-hunter EX-3: 64 lines of 40 walkers is already 2,560 enemies on every machine).
        public const int MaxDeferred = 64;

        /// Lobby: an op for the next co-op raid, stamped in order, one a tick, from its first input. False (and nothing queued) once MaxDeferred are waiting.
        public bool DeferOp(byte op, short arg)
        {
            if (next.Count >= MaxDeferred) return false;
            next.Enqueue((op, arg)); return true;
        }

        void Bind(Raid r)
        {
            if (r == raid) return;
            Clear(); raid = r;
            if (r == null) return;
            while (next.Count > 0) ops.Enqueue(next.Dequeue());          // the lobby's deferred raid side goes to this raid only
            if (nextDirty) { flags = nextFlags; dirty = true; }
            ClearDeferred();
        }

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
