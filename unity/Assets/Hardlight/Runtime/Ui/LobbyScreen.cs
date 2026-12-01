using System.Collections.Generic;
using System.Text;
using Hardlight.Netplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // Host, join and the lobby on one screen (plan sections 3 and 4). Three faces: Entry (HOST, the one JOIN field that
    // takes anything pasted, the LAN row), Working (status, retries, Cancel) and Room (the code with a copy icon beside it, two pilot cards, Ready, level, Start). The logic is in Hardlight.Net; this only draws it.
    public sealed class LobbyScreen : MonoBehaviour
    {
        HlGame game; NetLink link;
        GameObject entry, working, room;
        InputField joinField, ipField; Text joinHint, status, error, codeText, addrText, levelText, missionText, countText, hint;
        Button hostBtn, joinBtn, hostLan, joinLan, back, cancel, retry, lanOffer, copyCode, ready, start, lvlDown, lvlUp, garage, leave;
        readonly Text[] cardText = new Text[2]; readonly Image[] cardFrame = new Image[2];
        /// TDD-D50 (c): after the name of a pilot on a dev campaign (the Lobby's dev mask); the room's raid banks nothing.
        public const string DevTag = "   <color=#ff4f9a>DEV</color>";
        string lastJoinText = "";
        public GameObject Default => entry.activeInHierarchy ? hostBtn.gameObject : room.activeInHierarchy ? (ready.gameObject.activeSelf ? ready.gameObject : garage.gameObject) : cancel.gameObject;

        public static LobbyScreen Create(HlGame g, NetLink l)
        {
            var c = HlUi.Canvas("HlLobby", 32); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<LobbyScreen>(); s.game = g; s.link = l; s.Build(); return s;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        void Build()
        {
            var root = HlUi.Node(transform, "Lobby");
            Backdrop = AddBackdrop(root);
            HlUi.Img(root, "Shade", null, new Color(0.06f, 0.05f, 0.13f, 0.7f), Vector2.zero, new Vector2(4000, 3000), Mid);
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, new Vector2(0, 10), new Vector2(1500, 900), Mid).rectTransform;
            HlUi.Label(card, "CO-OP MISSION", 90, PInk.Pink, new Vector2(0, 380), new Vector2(1400, 100), TextAnchor.MiddleCenter, true, 3f);

            // ---- entry
            entry = HlUi.Node(card, "Entry").gameObject;
            var e = entry.transform;
            hostBtn = HlUi.Button(e, "HOST A MISSION", new Vector2(0, 240), new Vector2(640, 100), PInk.Pink, () => link.HostOnline(), 52);
            HlUi.Label(e, "or join a friend", 38, HlUi.Ink0, new Vector2(0, 140), new Vector2(900, 50));
            joinField = Field(e, "Paste the code or the whole invite", new Vector2(-150, 60), new Vector2(900, 84));
            joinBtn = HlUi.Button(e, "JOIN", new Vector2(520, 60), new Vector2(300, 84), PInk.Pink, JoinNow, 44);
            joinHint = HlUi.Label(e, "", 30, HlUi.Ink0, new Vector2(-150, -10), new Vector2(1200, 44));
            HlUi.Label(e, "Same network instead (LAN)", 34, HlUi.Ink0, new Vector2(0, -90), new Vector2(900, 44));
            hostLan = HlUi.Button(e, "HOST ON LAN", new Vector2(-470, -170), new Vector2(430, 84), HlUi.Dark, () => link.HostLan(), 36);
            ipField = Field(e, "Host's IP, like 192.168.1.5", new Vector2(10, -170), new Vector2(480, 84));
            joinLan = HlUi.Button(e, "JOIN LAN", new Vector2(450, -170), new Vector2(330, 84), HlUi.Dark, () => link.JoinLan(ipField.text), 36);
            back = HlUi.Button(e, "BACK", new Vector2(0, -330), new Vector2(360, 84), HlUi.Dark, () => game.LeaveLobby(), 40);

            // ---- working
            working = HlUi.Node(card, "Working").gameObject;
            var w = working.transform;
            status = HlUi.Label(w, "", 54, HlUi.Ink0, new Vector2(0, 160), new Vector2(1300, 200));
            error = HlUi.Label(w, "", 44, PInk.Pink, new Vector2(0, 20), new Vector2(1300, 160));
            cancel = HlUi.Button(w, "CANCEL", new Vector2(0, -200), new Vector2(420, 90), HlUi.Dark, () => { link.Cancel(); }, 42);
            retry = HlUi.Button(w, "TRY AGAIN", new Vector2(-260, -200), new Vector2(420, 90), PInk.Pink, TryAgain, 42);
            lanOffer = HlUi.Button(w, "PLAY ON THIS NETWORK", new Vector2(260, -200), new Vector2(560, 90), HlUi.Dark, () => { link.Cancel(); link.HostLan(); }, 34);

            // ---- room
            room = HlUi.Node(card, "Room").gameObject;
            var r = room.transform;
            HlUi.Label(r, "ROOM CODE", 34, HlUi.Ink0, new Vector2(0, 300), new Vector2(600, 40));
            codeText = HlUi.Label(r, "", 120, PInk.Pink, new Vector2(0, 220), new Vector2(1000, 130), TextAnchor.MiddleCenter, true, 3f);
            addrText = HlUi.Label(r, "", 34, HlUi.Ink0, new Vector2(0, 150), new Vector2(1300, 44));
            // a small copy icon (two sheets) beside the code; the room code is the only thing to share
            copyCode = HlUi.Button(r, "", new Vector2(360, 220), new Vector2(76, 76), HlUi.Dark, CopyCode, 32);
            copyCode.name = "CopyCode";
            HlUi.Img(copyCode.transform, "SheetBack", HlUi.Border, Color.white, new Vector2(-6, 6), new Vector2(26, 32), Mid).raycastTarget = false;
            HlUi.Img(copyCode.transform, "SheetFront", HlUi.Panel, Color.white, new Vector2(6, -6), new Vector2(26, 32), Mid).raycastTarget = false;
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -370 : 370;
                cardFrame[i] = HlUi.Img(r, "PilotFrame" + i, HlUi.Border, PartnerCard.SlotColour(i), new Vector2(x, -10), new Vector2(680, 270), Mid);
                cardText[i] = HlUi.Label(r, "", 38, HlUi.Ink0, new Vector2(x, -10), new Vector2(630, 240), TextAnchor.UpperLeft);
            }
            lvlDown = HlUi.Button(r, "-", new Vector2(-300, -200), new Vector2(80, 70), HlUi.Dark, () => { if (link.Host != null) game.HostPickedLevel(link.Host.HostLevel - 1); }, 44);
            levelText = HlUi.Label(r, "", 38, HlUi.Ink0, new Vector2(0, -200), new Vector2(480, 60));
            missionText = HlUi.Label(r, "", 28, PInk.Pink, new Vector2(0, -246), new Vector2(900, 36), TextAnchor.MiddleCenter, true);   // playtest finding 13: the room names its mission
            lvlUp = HlUi.Button(r, "+", new Vector2(300, -200), new Vector2(80, 70), HlUi.Dark, () => { if (link.Host != null) game.HostPickedLevel(link.Host.HostLevel + 1); }, 44);
            countText = HlUi.Label(r, "", 70, PInk.Pink, new Vector2(560, -200), new Vector2(300, 90), TextAnchor.MiddleCenter, true, 3f);
            ready = HlUi.Button(r, "READY", new Vector2(-485, -310), new Vector2(340, 92), PInk.Pink, ToggleReady, 46);
            garage = HlUi.Button(r, PlayerWords.ToMetr0niks, new Vector2(-135, -310), new Vector2(300, 92), PInk.Pink, () => game.OpenCoopMap(), 30);   // GDD-D232: the room's shared city map (its garage is a marker there)
            start = HlUi.Button(r, "START", new Vector2(215, -310), new Vector2(340, 92), PInk.Pink, StartClicked, 46);
            leave = HlUi.Button(r, "LEAVE", new Vector2(535, -310), new Vector2(240, 92), HlUi.Dark, () => game.LeaveLobby(), 40);
            hint = HlUi.Label(r, "", 28, HlUi.Ink0, new Vector2(0, -385), new Vector2(1400, 40));
        }

        /// kr0 2026-12-01: the lobby shows the title's poster full-bleed from its first frame (no black screen, no 3D district built behind it
        /// while the room opens). The 3D camera is off under it (HlGame.CameraFor, WorldShown).
        public RawImage Backdrop { get; private set; }
        public bool CoversScreen => Backdrop != null && Backdrop.texture != null;   // read in Phase.Lobby only, where the lobby is up (the Phase setter asks before Show runs)
        static RawImage AddBackdrop(RectTransform root)
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(root, false); go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<RawImage>(); img.raycastTarget = false;
            img.texture = Resources.Load<Texture2D>(TitleBackdrop.PosterPath(TitleScreen.SavedClip)) ?? Resources.Load<Texture2D>(TitleBackdrop.GaragePoster);
            if (img.texture == null) img.color = new Color(0.06f, 0.05f, 0.13f, 1f);   // no poster: a solid ink night, never the black of an off camera
            var fit = go.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            if (img.texture != null) fit.aspectRatio = (float)img.texture.width / img.texture.height;
            return img;
        }

        static InputField Field(Transform parent, string placeholder, Vector2 pos, Vector2 size) => HlUi.Field(parent, placeholder, pos, size);

        void JoinNow() { if (NetCode.Clean(joinField.text).Length == 0) { link.Toasts.Push(NetErrors.Text(NetErr.BadCode), NetLink.Now); return; } link.JoinOnline(joinField.text); }
        void TryAgain()
        {
            if (link.Flow == null) return;
            switch (link.Flow.Mode)
            {
                case FlowMode.HostOnline: link.HostOnline(); break;
                case FlowMode.JoinOnline: link.JoinOnline(link.LastJoinInput); break;
                case FlowMode.HostLan: link.HostLan(); break;
                case FlowMode.JoinLan: link.JoinLan(link.LastJoinInput); break;
            }
        }

        /// The line under ALERT naming the room's op step (playtest finding 13: a guest could not tell it was a Convoy): "OP 2 · FOUNDRY BELT · CONVOY".
        /// Empty outside an op (a free climb room, a dev `convoy` set in the lobby).
        public static string MissionLine(int opId, byte kind)
        {
            if (opId <= 0) return "";
            return "OP " + opId + " · " + OpFlow.OpName(opId).ToUpperInvariant() + " · " + OpFlow.Name((Metr0niks.Core.StepKind)kind).ToUpperInvariant();
        }

        /// The line under a LAN host's address: same network only, then at most one other address and "+n more".
        public static string LanLine(System.Collections.Generic.IReadOnlyList<string> others)
        {
            const string head = "Your friend joins this address on the same network.";
            if (others == null || others.Count == 0) return head;
            return head + "  Not reaching? Try " + others[0] + (others.Count > 1 ? $" (+{others.Count - 1} more)" : "");
        }

        void CopyCode() { var c = link.Session.Code; if (!string.IsNullOrEmpty(c)) { GUIUtility.systemCopyBuffer = c; link.Toasts.Push("Code copied.", NetLink.Now, false); } }
        void ToggleReady()
        {
            game.PushPilot();
            if (link.Host != null) link.Host.SetReady(!link.Host.Pilots[0].Ready);
            else if (link.Client != null) link.Client.SetReady(!link.Client.Ready);
        }
        void StartClicked()
        {
            var h = link.Host; if (h == null) return;
            if (h.CountdownLeft >= 0) h.CancelStart(); else h.RequestStart();
        }

        /// The lobby's READY and START show only for a dev-spec room (a console `convoy` or `strike` set in the lobby); every other room deploys
        /// from the shared city map (GDD-D232, slice D2).
        public static bool RoomStartsHere(bool devSpecPending) => devSpecPending;
        public GameObject MapButton => garage.gameObject;

        public void Show(bool on) { gameObject.SetActive(on); if (on) { game.PushPilot(); Update(); } }

        void Update()
        {
            if (game == null || link == null) return;
            var flow = link.Flow; var feed = link.Feed;
            bool inRoom = feed != null && feed.Phase == NetPhase.Lobby && (link.Host != null || (link.Client != null && link.Client.Welcomed));
            bool busy = !inRoom && flow != null && (flow.State == FlowState.Working || flow.State == FlowState.Failed || (link.Client != null && link.Client.Phase != NetPhase.Ended && !link.Client.Welcomed));
            entry.SetActive(!inRoom && !busy); working.SetActive(busy); room.SetActive(inRoom);
            if (entry.activeSelf) UpdateEntry();
            else if (working.activeSelf) UpdateWorking(flow);
            else UpdateRoom();
        }

        void UpdateEntry()
        {
            var raw = joinField.text;
            if (raw != lastJoinText)
            {
                lastJoinText = raw;
                var code = NetCode.Clean(raw);
                joinHint.text = raw.Length == 0 ? "" : code.Length > 0 ? "Room code " + NetCode.Spaced(code) : "Not a room code yet: it is 6 letters and numbers.";
            }
            var k = Keyboard.current;
            if (joinField.isFocused && k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) JoinNow();
            joinBtn.interactable = NetCode.Clean(raw).Length > 0;
            joinLan.interactable = NetCode.TryParseAddress(ipField.text, NetSession.DefaultPort, out _, out _);
        }

        void UpdateWorking(NetFlow flow)
        {
            bool failed = flow != null && flow.State == FlowState.Failed;
            status.text = failed ? "" : flow != null ? flow.Status : "Connecting...";
            error.text = failed ? flow.ErrorText + (flow.Error == NetErr.RoomFull ? "\nIf you just dropped, your old connection may still be closing. Try again in a few seconds." : "") : "";
            retry.gameObject.SetActive(failed && flow.Error != NetErr.VersionMismatch && flow.Error != NetErr.MathMismatch && flow.Error != NetErr.NoSuchRoom && flow.Error != NetErr.BadCode);
            lanOffer.gameObject.SetActive(failed && flow.OfferLan);

            cancel.gameObject.SetActive(true);
            HlUi.SetText(cancel, failed ? "BACK" : "CANCEL");
            cancel.transform.localPosition = new Vector3(0, failed ? -310 : -200, 0);
        }

        void UpdateRoom()
        {
            var feed = link.Feed; var host = link.Host; var cl = link.Client;
            bool lan = link.Lan; string code = link.Session.Code;
            // LAN host: the one likely address big (U3: every address on one line read as noise), the others behind "more"
            codeText.text = lan ? (host != null ? code : "LAN") : NetCode.Spaced(code);
            codeText.resizeTextForBestFit = lan; codeText.resizeTextMinSize = 48; codeText.resizeTextMaxSize = 120;
            addrText.text = lan ? (host != null ? LanLine(link.Session.OtherLan) : "Joined " + code) : (host != null ? "Share the code. Build " + HlBuild.Id : "Joined. Build " + HlBuild.Id);
            copyCode.interactable = !string.IsNullOrEmpty(code);
            copyCode.gameObject.SetActive(host != null);
            ((RectTransform)copyCode.transform).anchoredPosition = new Vector2(Mathf.Clamp(codeText.preferredWidth / 2f + 70f, 250f, 560f), 220f);
            for (int i = 0; i < 2; i++)
            {
                PilotInfo p = i < feed.Pilots.Count ? feed.Pilots[i] : null;
                var sb = new StringBuilder();
                if (p == null || !p.Connected) sb.Append("<color=#a39d93>Waiting for a pilot...</color>\n").Append(host != null ? "Send them the code above." : "");
                else
                {
                    bool you = i == feed.LocalSlot;
                    sb.Append("<b>P").Append(i + 1).Append("  ").Append(p.Name).Append("</b>").Append(you ? "   (you)" : "").Append(p.Dev ? DevTag : "").Append('\n');
                    sb.Append(p.Summary).Append('\n');
                    if (!you || i != 0) sb.Append(p.PingMs > 0 ? p.PingMs + " ms" : "").Append('\n');
                    sb.Append(p.Ready ? "<color=#1fb6a8>READY</color>" : "not ready");
                }
                cardText[i].text = sb.ToString();
            }
            int effective = host != null ? host.EffectiveLevel : cl.EffectiveLevelShown, pick = host != null ? host.HostLevel : cl.HostLevelShown;
            levelText.text = "";   // GDD-D191: no alert on screen; the host's level stays underneath, no net change
            lvlDown.gameObject.SetActive(false); lvlUp.gameObject.SetActive(false);
            { string ml = host != null ? MissionLine(host.OpId, host.OpKind) : MissionLine(cl.HostOpId, cl.HostOpKind); if (missionText.text != ml) missionText.text = ml; }
            double cd = host != null ? host.CountdownLeft : cl.CountdownShown;
            countText.text = cd >= 0 ? Mathf.CeilToInt((float)cd).ToString() : "";
            var me = feed.LocalSlot >= 0 && feed.LocalSlot < feed.Pilots.Count ? feed.Pilots[feed.LocalSlot] : null;
            bool iAmReady = me != null && me.Ready;
            HlUi.SetText(ready, iAmReady ? "NOT READY" : "READY");
            bool devRoom = RoomStartsHere(game.DevSpecPending);   // GDD-D232: the room deploys from its shared map; READY and START stay only for a dev-spec room
            ready.gameObject.SetActive(devRoom);
            start.gameObject.SetActive(host != null && devRoom);
            if (host != null) { start.interactable = host.CanStart || host.CountdownLeft >= 0; HlUi.SetText(start, host.CountdownLeft >= 0 ? "CANCEL" : "START"); }
            hint.text = !devRoom ? "Go to the city map together: pick the step and press DEPLOY. You drop in when every pilot has." : host != null ? (host.AllReady ? "Everyone is ready. Press START." : "Dev room: READY, then START when everyone is ready.") : "Dev room: READY. The host starts the mission.";
        }
    }
}
