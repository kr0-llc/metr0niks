using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Hardlight.Netplay
{
    // Relay (over WebSockets, so a browser guest can join a desktop host) and direct LAN UDP, ported from NetPoc's
    // NetConnect. It is an IFlowBackend: NetFlow decides timeouts and retries, this only starts one operation and
    // reports how it ended. Raw exception text goes to the log; the player gets a NetErr.
    public sealed class NetSession : MonoBehaviour, IFlowBackend
    {
        public const ushort DefaultPort = 7777;
        public string Profile = "";
        public string Code { get; private set; } = "";
        public bool Online { get; private set; }
        public INetTransport Transport { get; private set; }
        ISession session; NetworkManager nm; UnityTransport utp;
        Task op; Func<NetErr> after; bool cancelled; bool joinedLan, hostedLan;

        // Id|Protocol|MathTag (TDD-D36). A pilot on the same build and protocol whose math fingerprint differs gets "M|", not "V|".
        public static string ConnectionPayload() => HlBuild.Id + "|" + HlBuild.Protocol + "|" + HlBuild.MathTag;
        public static string RefuseReason(string payload)
        {
            int cut = payload.LastIndexOf('|');
            bool sameBuild = cut > 0 && payload.Substring(0, cut) == HlBuild.Id + "|" + HlBuild.Protocol;
            return sameBuild ? "M|" + HlBuild.MathTag : "V|" + HlBuild.Id;
        }

        NetworkManager Manager()
        {
            if (nm != null) return nm;
            var go = new GameObject("HlNetwork");
            // NGO refuses to start a NetworkManager nested under another object in a player build, so it stays a root of its own.
            utp = go.AddComponent<UnityTransport>();
            nm = go.AddComponent<NetworkManager>();
            // QA-6: ClientConnectionBufferTimeout 30 s (NGO's default 10): a joiner on a cold first launch can spend over 10 s in one frame
            // before its connection request leaves, and the host dropped it at the door (the first try of every LAN join on a busy PC).
            nm.NetworkConfig = new NetworkConfig { NetworkTransport = utp, ConnectionApproval = true, TickRate = 30, EnableSceneManagement = false, ClientConnectionBufferTimeout = 30 };
            utp.MaxPacketQueueSize = 4096;       // the guest builds the raid on one frame (seconds); the default 128 overflows and drops frames
            nm.ConnectionApprovalCallback = Approve;
            return nm;
        }

        // The version check and the room cap at the door: a different build or a third pilot is turned away with a reason
        // the client turns into the right toast. (Rejoining pilots count as connected again only once they are in.)
        void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
        {
            res.CreatePlayerObject = false;
            if (req.ClientNetworkId == NetworkManager.ServerClientId) { res.Approved = true; return; }
            var s = req.Payload != null && req.Payload.Length > 0 ? Encoding.UTF8.GetString(req.Payload) : "";
            if (s != ConnectionPayload())
            {
                res.Approved = false; res.Reason = RefuseReason(s);
                if (res.Reason.StartsWith("M|")) Debug.Log($"[Hardlight.Net] refused a pilot: payload {s}, host {ConnectionPayload()} (math tags differ, TDD-D36)");
                return;
            }
            // The count includes the host and any ghost: a pilot who crashed or dropped is still counted until the transport times its old connection out
            // (tens of seconds), so a rejoin inside that window must pass. Every pilot may have one ghost; the host's Hello check (RoomFull in the lobby,
            // RaidInProgress in a raid, a same-token rejoin replaces its ghost) decides who really is in.
            res.Approved = nm.ConnectedClientsIds.Count <= MaxPilots * 2;
            if (nm.ConnectedClientsIds.Count > MaxPilots) Debug.Log($"[Hardlight.Net] approval with {nm.ConnectedClientsIds.Count} connections counted (ghosts count until the transport times them out): approved={res.Approved}");
            if (!res.Approved) res.Reason = "FULL";
        }
        public int MaxPilots = 2;

        // ---- IFlowBackend

        void Begin(Task t, Func<NetErr> afterOk = null) { op = t; after = afterOk; cancelled = false; }

        public void SignIn() => Begin(DoSignIn());

        async Task DoSignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var opts = new InitializationOptions();
                // Two copies on one PC must not share a cached player, or the second join is refused.
                if (string.IsNullOrEmpty(Profile)) Profile = "p" + Guid.NewGuid().ToString("N").Substring(0, 12);
                opts.SetProfile(Profile);
                await UnityServices.InitializeAsync(opts);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public void CreateSession() => Begin(DoCreate());

        async Task DoCreate()
        {
            var m = Manager(); utp.UseWebSockets = true;
            var opts = new SessionOptions { MaxPlayers = MaxPilots, IsPrivate = true }.WithRelayNetwork(new RelayNetworkOptions(RelayProtocol.WSS));
            opts.SessionProperties["build"] = new SessionProperty(HlBuild.Id, VisibilityPropertyOptions.Public);
            session = await MultiplayerService.Instance.CreateSessionAsync(opts);
            Code = session.Code; Online = true;
            Transport = new NgoTransport(m);
            Debug.Log("[Hardlight.Net] hosting relay code=" + Code);
        }

        public void JoinSession(string code) => Begin(DoJoin(code));

        async Task DoJoin(string code)
        {
            var m = Manager(); utp.UseWebSockets = true;
            m.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(ConnectionPayload());
            var opts = new JoinSessionOptions().WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });
            // A pilot whose copy died is still a member of the session until the service times them out: wait for that rather than fail.
            for (int tries = 0; ; tries++)
            {
                try
                {
                    var last = PlayerPrefs.GetString("hl.lastsession", "").Split('|');
                    if (tries > 0 && last.Length == 2 && last[0] == code)       // still a member: reconnect to the same session instead of joining again
                    {
                        // a reconnect asks the service for a fresh allocation on its default (UDP) protocol, which a desktop build can use;
                        // the web build never gets here with a stale seat (a reload is a new player)
                        if (Application.platform != RuntimePlatform.WebGLPlayer) utp.UseWebSockets = false;
                        session = await MultiplayerService.Instance.ReconnectToSessionAsync(last[1], new ReconnectSessionOptions());
                    }
                    else session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code, opts);
                    PlayerPrefs.SetString("hl.lastsession", code + "|" + session.Id);
                    break;
                }
                catch (SessionException e) when ((e.Error == SessionError.SessionConflict || tries > 0) && tries < 15 && !cancelled) { await Task.Delay(3000); }
            }
            Code = code; Online = true;
            Transport = new NgoTransport(m);
            Debug.Log("[Hardlight.Net] joined relay code=" + code);
        }

        public void HostLan(ushort port)
        {
            try
            {
                var m = Manager(); utp.UseWebSockets = false;
                // true: what the player typed wins over Unity Transport's own -ip/-port command-line flags.
                utp.SetConnectionData(true, "0.0.0.0", port, "0.0.0.0");
                if (!m.StartHost()) throw new Exception("could not open port " + port);
                Transport = new NgoTransport(m); Online = false; hostedLan = true;
                // one address to share (the most likely LAN one); the rest stay behind the lobby's "more" (UI review 2026-11-13, U3)
                var addrs = LanAddresses(); var best = addrs[0];   // ranked: the gateway interface first (round 2)
                Code = best + ":" + port; OtherLan = addrs.Where(a => a != best).Select(a => a + ":" + port).ToArray();
                op = Task.CompletedTask; after = null; cancelled = false;
            }
            catch (Exception e) { op = Task.FromException(e); cancelled = false; }
        }

        public void JoinLan(string ip, ushort port)
        {
            try
            {
                var m = Manager(); utp.UseWebSockets = false;
                m.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(ConnectionPayload());
                utp.SetConnectionData(true, ip, port);
                if (!m.StartClient()) throw new Exception("could not start the client");
                Transport = new NgoTransport(m); Online = false; joinedLan = true; Code = ip + ":" + port;
                op = Task.CompletedTask; after = null; cancelled = false;
            }
            catch (Exception e) { op = Task.FromException(e); cancelled = false; }
        }

        public OpResult Poll(out NetErr err)
        {
            err = NetErr.None;
            if (op == null) return OpResult.Pending;
            if (cancelled) { err = NetErr.Timeout; return OpResult.Fail; }
            if (!op.IsCompleted) return OpResult.Pending;
            if (op.IsFaulted || op.IsCanceled)
            {
                var e = op.Exception?.GetBaseException();
                Debug.LogWarning("[Hardlight.Net] " + e);
                err = Classify(e); op = null; return OpResult.Fail;
            }
            op = null; return OpResult.Ok;
        }

        public void Cancel()
        {
            cancelled = true; Transport = null;
            if (nm != null && nm.IsListening) nm.Shutdown();
        }

        // Turn what the services throw into a cause the player understands.
        public static NetErr Classify(Exception e)
        {
            if (e is SessionException se)
            {
                switch (se.Error)
                {
                    case SessionError.SessionNotFound: case SessionError.InvalidSessionIdentifier: case SessionError.SessionDeleted: return NetErr.NoSuchRoom;
                    case SessionError.RateLimitExceeded: case SessionError.Unknown: case SessionError.MultiplayServerError: return NetErr.Transient;
                    case SessionError.Forbidden: case SessionError.NotAuthorized: return NetErr.RoomFull;   // join refused: full or locked
                    default: break;
                }
            }
            var m = e?.Message ?? "";
            if (m.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("404", StringComparison.Ordinal) >= 0) return NetErr.NoSuchRoom;
            if (m.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0) return NetErr.RoomFull;
            return NetErr.Transient;      // network failures, 5xx, timeouts inside the SDK: worth the retries
        }

        // ---- leaving

        // Once the raid starts the room is locked: nobody new can find it.
        public async void LockRoom()
        {
            try { if (session != null && session.IsHost) { var h = session.AsHost(); h.IsPrivate = true; await h.SavePropertiesAsync(); } }   // unlisted, not locked: a dropped pilot must still be able to join by code to rejoin
            catch (Exception e) { Debug.LogWarning("[Hardlight.Net] lock: " + e.Message); }
        }

        public async void CloseSession()
        {
            var s = session; session = null; Code = ""; Online = false;
            try { Transport?.Shutdown(); } catch (Exception) { }
            Transport = null;
            try
            {
                if (s != null) { if (s.IsHost) await s.AsHost().DeleteAsync(); else await s.LeaveAsync(); }
            }
            catch (Exception e) { Debug.LogWarning("[Hardlight.Net] leave: " + e.Message); }
            if (nm != null && nm.IsListening) nm.Shutdown();
            joinedLan = hostedLan = false;
        }

        void OnDestroy() { if (nm != null) { if (nm.IsListening) nm.Shutdown(); Destroy(nm.gameObject); } }

        /// The host's other LAN addresses (with the port), most likely first: shown behind "more" in the lobby, never as the code.
        public string[] OtherLan { get; private set; } = new string[0];

        /// One local IPv4 address and the interface it sits on (round 2, review item 6).
        public struct LanIf { public string Name, Addr; public bool Up, Loopback, Gateway; }

        static readonly string[] VirtualWords = { "vethernet", "vmware", "virtualbox", "hyper-v", "npcap" };
        static readonly string[] VirtualPrefixes = { "docker", "br-", "virbr", "veth", "tailscale", "zt", "tun", "wg", "vmnet", "vboxnet", "lo" };
        /// A bridge, VPN or container interface: never the address a friend on the same network types.
        public static bool IsVirtual(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var n = name.ToLowerInvariant();
            foreach (var p in VirtualPrefixes) if (n.StartsWith(p)) return true;
            foreach (var w in VirtualWords) if (n.Contains(w)) return true;   // Windows adapter names
            return false;
        }

        /// How likely a friend on the same network reaches this IPv4 address by its range alone (lower is likelier): a home LAN 192.168/16
        /// (but not libvirt's 192.168.122/24), then 10/8, then 172.16/12 (Docker's 172.17 to 172.19 after the rest), then libvirt, Tailscale's
        /// 100.64/10, link-local and loopback last.
        public static int LanRank(string a)
        {
            if (string.IsNullOrEmpty(a)) return 9;
            if (a.StartsWith("192.168.122.")) return 5;
            if (a.StartsWith("192.168.")) return 0;
            if (a.StartsWith("10.")) return 1;
            var parts = a.Split('.');
            int b = parts.Length > 1 && int.TryParse(parts[1], out int v) ? v : -1;
            if (a.StartsWith("172.") && b >= 16 && b <= 31) return b >= 17 && b <= 19 ? 4 : 2;
            if (a.StartsWith("100.") && b >= 64 && b <= 127) return 6;
            if (a.StartsWith("169.254.")) return 7;
            if (a.StartsWith("127.")) return 8;
            return 3;
        }

        /// The interfaces' addresses, likeliest first: up, not loopback, not a virtual name; the one with a default gateway first; then LanRank;
        /// then the order given. Interfaces that fail the filter come after the rest (a machine with only a VPN still lists something).
        public static List<string> RankLan(IReadOnlyList<LanIf> ifs)
        {
            var order = new List<(int key, int i, string a)>();
            if (ifs != null)
                for (int i = 0; i < ifs.Count; i++)
                {
                    var f = ifs[i];
                    if (string.IsNullOrEmpty(f.Addr) || f.Loopback || f.Addr.StartsWith("127.")) continue;
                    bool good = f.Up && !IsVirtual(f.Name);
                    int key = (good ? 0 : 100) + (f.Gateway ? 0 : 10) + LanRank(f.Addr);
                    order.Add((key, i, f.Addr));
                }
            order.Sort((x, y) => x.key != y.key ? x.key.CompareTo(y.key) : x.i.CompareTo(y.i));
            var list = new List<string>();
            foreach (var o in order) if (!list.Contains(o.a)) list.Add(o.a);
            return list;
        }

        /// The one address the lobby shows and copies: the head of the ranked list.
        public static string BestLan(IReadOnlyList<string> addrs)
        {
            string best = null; int rank = int.MaxValue;
            if (addrs != null) foreach (var a in addrs) { int k = LanRank(a); if (k < rank) { rank = k; best = a; } }
            return best ?? "127.0.0.1";
        }

        /// This machine's interfaces as LanIf rows (System.Net.NetworkInformation); empty when the platform refuses.
        public static List<LanIf> LocalInterfaces()
        {
            var rows = new List<LanIf>();
            try
            {
                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    var props = ni.GetIPProperties(); bool gw = false;
                    foreach (var g in props.GatewayAddresses) if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) gw = true;
                    foreach (var u in props.UnicastAddresses)
                        if (u.Address.AddressFamily == AddressFamily.InterNetwork)
                            rows.Add(new LanIf { Name = ni.Name, Addr = u.Address.ToString(), Up = ni.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up,
                                Loopback = ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback, Gateway = gw });
                }
            }
            catch (Exception) { }
            return rows;
        }

        public static List<string> LanAddresses()
        {
            var list = RankLan(LocalInterfaces());
            if (list.Count == 0)
            {
                try
                {
                    foreach (var a in Dns.GetHostAddresses(Dns.GetHostName()))
                        if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) list.Add(a.ToString());
                }
                catch (Exception) { }
                list.Sort((x, y) => LanRank(x).CompareTo(LanRank(y)));
            }
            if (list.Count == 0) list.Add("127.0.0.1");
            return list;
        }
    }
}
