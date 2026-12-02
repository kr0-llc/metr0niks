using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace NetPoc
{
    /// Starts and stops the network. Online play goes through a Multiplayer Services session with Relay over
    /// WebSockets (so a browser guest can join a desktop host); LAN play connects straight to an IP on UDP.
    public class NetConnect : MonoBehaviour
    {
        public string Status = "";
        public string Error = "";
        public string Code = "";
        public bool Busy;
        public bool Online;
        ISession session;
        string profile = "";

        public static bool InSession => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        UnityTransport Transport => NetworkManager.Singleton.GetComponent<UnityTransport>();

        void Start()
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnDisconnect;
            NetworkManager.Singleton.ConnectionApprovalCallback = Approve;
        }

        /// Two players a room: a LAN room has no session to cap it, so the host turns a third away.
        static void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
        {
            var count = NetworkManager.Singleton.ConnectedClientsIds.Count;
            res.Approved = req.ClientNetworkId == NetworkManager.ServerClientId || count < NetPocRules.MaxPlayers;
            res.CreatePlayerObject = res.Approved;
            if (!res.Approved) res.Reason = "The room is full (two players).";
        }

        void OnDestroy()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnClientDisconnectCallback -= OnDisconnect;
        }

        void OnDisconnect(ulong id)
        {
            var nm = NetworkManager.Singleton;
            if (nm.IsServer)
            {
                if (id != NetworkManager.ServerClientId) Status = "Your partner left. Their mech is gone; keep playing or share the code again.";
                return;
            }
            // The guest lost the host: the room is over (GDD: a host who leaves ends the room).
            Error = nm.DisconnectReason == "The room is full (two players)." ? nm.DisconnectReason : "Lost the host. The room is closed.";
            Debug.Log("NETPOC disconnected: " + nm.DisconnectReason);
            _ = Leave();
        }

        public void SetProfile(string p) => profile = p;

        async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                Status = "Connecting to Unity services...";
                var opts = new InitializationOptions();
                // Two copies on one PC must not share a cached player, or the second join is refused.
                if (string.IsNullOrEmpty(profile)) profile = "p" + Guid.NewGuid().ToString("N").Substring(0, 12);
                opts.SetProfile(profile);
                await UnityServices.InitializeAsync(opts);
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                Status = "Signing in...";
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        async Task Run(string what, Func<Task> act)
        {
            if (Busy) return;
            Busy = true;
            Error = "";
            try { await act(); }
            catch (Exception e)
            {
                Error = what + " failed: " + e.Message;
                Debug.LogWarning("NETPOC " + Error);
                if (NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
            }
            finally { Busy = false; }
        }

        public Task HostOnline() => Run("Hosting", async () =>
        {
            await SignIn();
            Status = "Creating a room...";
            Transport.UseWebSockets = true;
            var opts = new SessionOptions { MaxPlayers = NetPocRules.MaxPlayers, IsPrivate = true }
                .WithRelayNetwork(new RelayNetworkOptions(RelayProtocol.WSS));
            session = await MultiplayerService.Instance.CreateSessionAsync(opts);
            Code = session.Code;
            Online = true;
            Status = "Room open. Send the code to your partner.";
            Debug.Log("NETPOC hosting relay code=" + Code);
        });

        public Task JoinOnline(string raw) => Run("Joining", async () =>
        {
            var code = NetPocRules.CleanCode(raw);
            if (!NetPocRules.LooksLikeCode(code)) throw new ArgumentException("that doesn't look like a room code");
            await SignIn();
            Status = "Joining " + code + "...";
            Transport.UseWebSockets = true;
            // The joiner picks its own Relay protocol; it must match the WebSocket transport set above.
            var opts = new JoinSessionOptions().WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });
            session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code, opts);
            Code = code;
            Online = true;
            Status = "Joined.";
            Debug.Log("NETPOC joined relay code=" + Code);
        });

        public Task HostLan(ushort port) => Run("Hosting on LAN", () =>
        {
            Transport.UseWebSockets = false;
            // true: what the player typed wins over Unity Transport's own -ip/-port command-line flags.
            Transport.SetConnectionData(true, "0.0.0.0", port, "0.0.0.0");
            if (!NetworkManager.Singleton.StartHost()) throw new Exception("could not open port " + port);
            Online = false;
            Code = string.Join("  or  ", LanAddresses().Select(a => a + ":" + port));
            Status = "LAN room open. Your partner joins one of these addresses.";
            Debug.Log("NETPOC hosting direct " + Code);
            return Task.CompletedTask;
        });

        public Task JoinLan(string ip, ushort port) => Run("Joining on LAN", () =>
        {
            ip = ip.Trim();
            var colon = ip.LastIndexOf(':');
            if (colon > 0 && ushort.TryParse(ip.Substring(colon + 1), out var p)) { port = p; ip = ip.Substring(0, colon); }
            Transport.UseWebSockets = false;
            Transport.SetConnectionData(true, ip, port);
            if (!NetworkManager.Singleton.StartClient()) throw new Exception("could not start the client");
            Online = false;
            Code = ip + ":" + port;
            Status = "Connecting to " + Code + "...";
            Debug.Log("NETPOC joining direct " + Code);
            return Task.CompletedTask;
        });

        public async Task Leave()
        {
            var s = session;
            session = null;
            Code = "";
            Online = false;
            try { if (s != null) await s.LeaveAsync(); }
            catch (Exception e) { Debug.LogWarning("NETPOC leave: " + e.Message); }
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
            if (string.IsNullOrEmpty(Error)) Status = "";
        }

        public static List<string> LanAddresses()
        {
            var list = new List<string>();
            try
            {
                foreach (var a in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) list.Add(a.ToString());
            }
            catch (Exception) { }
            if (list.Count == 0) list.Add("127.0.0.1");
            return list;
        }
    }
}
