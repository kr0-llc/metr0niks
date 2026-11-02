using System;
using System.Collections.Generic;

namespace Hardlight.Netplay
{
    public enum NetEvKind { Connected, Disconnected, Data }
    public struct NetEv { public NetEvKind Kind; public int Peer; public byte[] Data; }

    // What the host and client need from a wire: reliable ordered messages between the host (peer 0) and clients
    // (peer 1, 2, ...), plus connect and disconnect events. NgoTransport is the real one; LoopbackNet is the test double.
    public interface INetTransport
    {
        bool IsHost { get; }
        int LocalId { get; }
        bool TryPoll(out NetEv ev);
        void Send(int peer, byte[] data);
        void Kick(int peer);                 // host: drop a client
        void Shutdown();
    }

    // An in-process network for tests and the loopback PlayMode test: reliable ordered links with a one-way delay,
    // jitter, "loss" (a lost packet is resent late, as a reliable channel would, so order holds) and drops.
    public sealed class LoopbackNet
    {
        public readonly Func<double> Clock;
        public double OneWay = 0.02, Jitter = 0, ResendDelay = 0.2; public double LossChance = 0;
        readonly Random rng = new Random(7);
        readonly List<Node> nodes = new List<Node>();

        public LoopbackNet(Func<double> clock) { Clock = clock; }

        public LoopbackTransport Host() { var n = new LoopbackTransport(this, 0, true); nodes.Add(n.Node); return n; }

        // A client connects to the host; both sides get a Connected event after the link delay.
        public LoopbackTransport Client(LoopbackTransport host)
        {
            int id = 1; while (nodes.Exists(x => x.Id == id && x.Open)) id++;
            var c = new LoopbackTransport(this, id, false); nodes.Add(c.Node);
            double t = Clock();
            c.Node.Inbox.Add(new Pending { At = t + OneWay, Ev = new NetEv { Kind = NetEvKind.Connected, Peer = 0 } });
            host.Node.Inbox.Add(new Pending { At = t + OneWay, Ev = new NetEv { Kind = NetEvKind.Connected, Peer = id } });
            return c;
        }

        internal Node Find(int id) => nodes.Find(n => n.Id == id && n.Open);

        internal double DeliveryTime(Node from)
        {
            double d = OneWay + (Jitter > 0 ? rng.NextDouble() * Jitter : 0);
            if (LossChance > 0 && rng.NextDouble() < LossChance) d += ResendDelay;
            double t = Clock() + d;
            if (t < from.LastSend) t = from.LastSend;         // reliable ordered: never overtake an earlier message
            from.LastSend = t; return t;
        }

        // A drop: the link dies and both ends hear a disconnect after the delay.
        public void Drop(LoopbackTransport t)
        {
            double at = Clock() + OneWay;
            foreach (var n in nodes)
                if (n.Open && n != t.Node && (t.IsHost || n.Id == 0))
                    n.Inbox.Add(new Pending { At = at, Ev = new NetEv { Kind = NetEvKind.Disconnected, Peer = t.Node.Id } });
            if (!t.IsHost) t.Node.Inbox.Add(new Pending { At = at, Ev = new NetEv { Kind = NetEvKind.Disconnected, Peer = 0 } });   // a dropped client hears it too
            t.Node.Open = false;
        }

        internal struct Pending { public double At; public NetEv Ev; }
        internal sealed class Node { public int Id; public bool Open = true; public double LastSend; public readonly List<Pending> Inbox = new List<Pending>(); }
    }

    public sealed class LoopbackTransport : INetTransport
    {
        readonly LoopbackNet net; internal readonly LoopbackNet.Node Node;
        internal LoopbackTransport(LoopbackNet n, int id, bool host) { net = n; Node = new LoopbackNet.Node { Id = id }; IsHost = host; }
        public bool IsHost { get; }
        public int LocalId => Node.Id;
        public int SentMessages, SentBytes;

        public bool TryPoll(out NetEv ev)
        {
            ev = default;
            double now = net.Clock();
            int best = -1;
            for (int i = 0; i < Node.Inbox.Count; i++)
                if (Node.Inbox[i].At <= now && (best < 0 || Node.Inbox[i].At < Node.Inbox[best].At)) best = i;
            if (best < 0) return false;
            ev = Node.Inbox[best].Ev; Node.Inbox.RemoveAt(best); return true;
        }

        public void Send(int peer, byte[] data)
        {
            if (!Node.Open) return;
            var to = net.Find(peer); if (to == null) return;
            SentMessages++; SentBytes += data.Length;
            to.Inbox.Add(new LoopbackNet.Pending { At = net.DeliveryTime(Node), Ev = new NetEv { Kind = NetEvKind.Data, Peer = Node.Id, Data = (byte[])data.Clone() } });
        }

        public void Kick(int peer) { var n = net.Find(peer); if (n != null) { n.Inbox.Add(new LoopbackNet.Pending { At = net.Clock() + net.OneWay, Ev = new NetEv { Kind = NetEvKind.Disconnected, Peer = 0 } }); } }
        public void Shutdown() { if (Node.Open) net.Drop(this); }
    }
}
