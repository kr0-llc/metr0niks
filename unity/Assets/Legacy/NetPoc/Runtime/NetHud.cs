using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NetPoc
{
    /// The connect menu and the in-match panel, in IMGUI so it works the same in the Editor, a Windows build and WebGL.
    public class NetHud : MonoBehaviour
    {
        public bool TypingInMenu => !NetConnect.InSession;
        public bool MouseOverPanel;
        public int RttMs;
        string codeField = "", ipField = "127.0.0.1";
        GUIStyle title, big, body, small, tag;
        Rect panel;
        float rttTimer;
        const string Pink = "#ff4f9a";

        float Scale => Mathf.Max(1f, Screen.height / 720f);

        void Update()
        {
            rttTimer -= Time.unscaledDeltaTime;
            if (rttTimer > 0f) return;
            rttTimer = 0.5f;
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || !nm.IsConnectedClient && !nm.IsHost) { RttMs = 0; return; }
            var t = nm.GetComponent<UnityTransport>();
            ulong other = NetworkManager.ServerClientId;
            if (nm.IsHost)
            {
                other = ulong.MaxValue;
                foreach (var id in nm.ConnectedClientsIds) if (id != NetworkManager.ServerClientId) other = id;
                if (other == ulong.MaxValue) { RttMs = 0; return; }
            }
            RttMs = (int)t.GetCurrentRtt(other);
        }

        void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, richText = true };
            big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, richText = true };
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true };
            tag = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
            GUI.skin.button.fontSize = 17;
            GUI.skin.textField.fontSize = 20;
        }

        static string Brand => $"Metr<color={Pink}>0</color>niks";

        void OnGUI()
        {
            Styles();
            var s = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            var w = Screen.width / s;
            var h = Screen.height / s;
            var net = NetPocBoot.I.Net;

            NameTags(s);
            if (!NetConnect.InSession) Menu(net, w, h);
            else MatchPanel(net);

            var m = Mouse.current;
            MouseOverPanel = m != null && panel.Contains(new Vector2(m.position.ReadValue().x, Screen.height - m.position.ReadValue().y) / s);
        }

        void Menu(NetConnect net, float w, float h)
        {
            panel = new Rect(w * 0.5f - 260f, h * 0.5f - 250f, 520f, 500f);
            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 24f, panel.y + 16f, panel.width - 48f, panel.height - 32f));
            GUILayout.Label(Brand + "  <size=18>two-player net test</size>", title);
            GUILayout.Label("Each player drives their own mech. Host a room, send the code, and your partner joins.", body);
            GUILayout.Space(8f);
            GUI.enabled = !net.Busy;
            GUILayout.Label("<b>Online</b> (works across the internet)", body);
            if (GUILayout.Button("Host a room", GUILayout.Height(40f))) _ = net.HostOnline();
            GUILayout.BeginHorizontal();
            codeField = GUILayout.TextField(codeField, 12, GUILayout.Height(36f), GUILayout.Width(250f));
            if (GUILayout.Button("Join with code", GUILayout.Height(36f))) _ = net.JoinOnline(codeField);
            GUILayout.EndHorizontal();
#if !UNITY_WEBGL || UNITY_EDITOR
            GUILayout.Space(10f);
            GUILayout.Label("<b>Same network</b> (no account or internet needed)", body);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Host on LAN", GUILayout.Height(36f), GUILayout.Width(170f))) _ = net.HostLan(NetPocRules.DefaultPort);
            ipField = GUILayout.TextField(ipField, 40, GUILayout.Height(36f), GUILayout.Width(150f));
            if (GUILayout.Button("Join IP", GUILayout.Height(36f))) _ = net.JoinLan(ipField, NetPocRules.DefaultPort);
            GUILayout.EndHorizontal();
#endif
            GUI.enabled = true;
            GUILayout.Space(8f);
            if (!string.IsNullOrEmpty(net.Error)) GUILayout.Label("<color=#ff7a7a>" + net.Error + "</color>", body);
            else if (!string.IsNullOrEmpty(net.Status)) GUILayout.Label(net.Status, body);
            GUILayout.FlexibleSpace();
            GUILayout.Label("Move WASD or left stick · aim mouse or right stick · fire click or right trigger", small);
            GUILayout.EndArea();
        }

        void MatchPanel(NetConnect net)
        {
            var nm = NetworkManager.Singleton;
            panel = new Rect(12f, 12f, 380f, 300f);
            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 14f, panel.y + 8f, panel.width - 28f, panel.height - 16f));
            GUILayout.Label(Brand, big);
            var role = nm.IsHost ? "<color=#ff8c1f>P1 host (orange)</color>" : "<color=#26d9ff>P2 guest (cyan)</color>";
            GUILayout.Label("You are " + role, body);
            if (!string.IsNullOrEmpty(net.Code))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label((net.Online ? "Room code  " : "Address  ") + "<b>" + net.Code + "</b>", net.Online ? big : body);
                if (net.Online && GUILayout.Button("Copy", GUILayout.Width(60f))) GUIUtility.systemCopyBuffer = net.Code;
                GUILayout.EndHorizontal();
            }
            var players = NetMech.All.Count;
            var score = NetMatch.I != null && NetMatch.I.IsSpawned ? NetMatch.I.Score.Value : 0;
            var link = nm.IsHost && players < 2 ? "waiting for your partner" : RttMs + " ms ping";
            if (!nm.IsHost && !nm.IsConnectedClient) link = "connecting...";
            GUILayout.Label($"Players {players}/{NetPocRules.MaxPlayers} · {link}", body);
            GUILayout.Label($"Team score <b>{score}</b>  (break the pink pylons together)", body);
            if (!string.IsNullOrEmpty(net.Status) && nm.IsHost && players < 2) GUILayout.Label(net.Status, small);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            NetPocBoot.I.Autopilot = GUILayout.Toggle(NetPocBoot.I.Autopilot, " Autopilot");
            if (GUILayout.Button("Leave", GUILayout.Width(90f))) _ = net.Leave();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void NameTags(float s)
        {
            var cam = NetPocBoot.I.Cam;
            foreach (var m in NetMech.All)
            {
                var p = cam.WorldToScreenPoint(m.transform.position + Vector3.up * 6.6f);
                if (p.z < 0f) continue;
                var (r, g, b) = NetPocRules.SlotColour(m.Slot);
                var hex = ColorUtility.ToHtmlStringRGB(new Color(r, g, b));
                var label = NetPocRules.SlotName(m.Slot) + (m.IsOwner ? " (you)" : "");
                // A partner off screen gets a tag pinned to the nearest edge, with the distance.
                var off = p.x < 0f || p.y < 0f || p.x > Screen.width || p.y > Screen.height;
                if (off && NetMech.Local != null)
                {
                    label += $" {Vector3.Distance(m.transform.position, NetMech.Local.transform.position):F0} m";
                    p.x = Mathf.Clamp(p.x, 100f * s, Screen.width - 100f * s);
                    p.y = Mathf.Clamp(p.y, 24f * s, Screen.height - 24f * s);
                }
                GUI.Label(new Rect(p.x / s - 90f, (Screen.height - p.y) / s - 14f, 180f, 28f), $"<color=#{hex}>{label}</color>", tag);
            }
        }
    }
}
