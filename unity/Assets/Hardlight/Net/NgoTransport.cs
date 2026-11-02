using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Hardlight.Netplay
{
    // The real wire: NGO named messages on the NetworkManager (no NetworkObjects, so no prefab list or scene sync to get
    // wrong). Peer ids are NGO client ids; the host is 0 (ServerClientId). A rejection at connection approval arrives as
    // the same Reject message the host would have sent, so NetClient has one path.
    public sealed class NgoTransport : INetTransport
    {
        const string MsgName = "hl";
        readonly NetworkManager nm; readonly Queue<NetEv> q = new Queue<NetEv>(); readonly bool host;

        public NgoTransport(NetworkManager manager)
        {
            nm = manager; host = nm.IsServer;
            nm.OnClientConnectedCallback += OnConnected;
            nm.OnClientDisconnectCallback += OnDisconnected;
            nm.CustomMessagingManager.RegisterNamedMessageHandler(MsgName, OnMessage);
            if (!host && nm.IsConnectedClient) q.Enqueue(new NetEv { Kind = NetEvKind.Connected, Peer = 0 });
        }

        int dbg, dbg2;
        public bool IsHost => host;
        public int LocalId => (int)nm.LocalClientId;

        void OnConnected(ulong id)
        {
            if (host) { if (id != NetworkManager.ServerClientId) q.Enqueue(new NetEv { Kind = NetEvKind.Connected, Peer = (int)id }); }
            else if (id == nm.LocalClientId) q.Enqueue(new NetEv { Kind = NetEvKind.Connected, Peer = 0 });
        }

        void OnDisconnected(ulong id)
        {
            if (host) { if (id != NetworkManager.ServerClientId) q.Enqueue(new NetEv { Kind = NetEvKind.Disconnected, Peer = (int)id }); return; }
            var reason = nm.DisconnectReason ?? "";
            if (reason.StartsWith("V|")) q.Enqueue(new NetEv { Kind = NetEvKind.Data, Peer = 0, Data = new W(MsgKind.Reject).I((int)NetErr.VersionMismatch).Str(reason.Substring(2)).Done() });
            else if (reason == "FULL") q.Enqueue(new NetEv { Kind = NetEvKind.Data, Peer = 0, Data = new W(MsgKind.Reject).I((int)NetErr.RoomFull).Str("").Done() });
            q.Enqueue(new NetEv { Kind = NetEvKind.Disconnected, Peer = 0 });
        }

        void OnMessage(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte[] data);
            if (dbg < 30) { dbg++; Debug.Log("HLNET dbg recv " + data.Length + " bytes first=" + (data.Length > 0 ? data[0] : -1)); }
            q.Enqueue(new NetEv { Kind = NetEvKind.Data, Peer = (int)sender, Data = data });
        }

        public bool TryPoll(out NetEv ev)
        {
            if (q.Count == 0) { ev = default; return false; }
            ev = q.Dequeue(); return true;
        }

        public void Send(int peer, byte[] data)
        {
            if (dbg2 < 30) { dbg2++; Debug.Log("HLNET dbg send " + data.Length + " bytes first=" + (data.Length > 0 ? data[0] : -1) + " to " + peer + " listening=" + (nm != null && nm.IsListening)); }
            if (nm == null || !nm.IsListening || nm.CustomMessagingManager == null) return;
            using (var w = new FastBufferWriter(data.Length + 16, Allocator.Temp))
            {
                w.WriteValueSafe(data);
                nm.CustomMessagingManager.SendNamedMessage(MsgName, (ulong)peer, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        public void Kick(int peer) { if (nm != null && nm.IsServer) nm.DisconnectClient((ulong)peer); }

        public void Shutdown()
        {
            if (nm == null) return;
            nm.OnClientConnectedCallback -= OnConnected;
            nm.OnClientDisconnectCallback -= OnDisconnected;
            if (nm.CustomMessagingManager != null) nm.CustomMessagingManager.UnregisterNamedMessageHandler(MsgName);
            if (nm.IsListening) nm.Shutdown();
        }
    }
}
