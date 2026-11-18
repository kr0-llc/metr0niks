using System.Text;
using Hardlight.Netplay;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The toasts (plan section 3: plain words, the next step, 5 s, stackable, in the HUD ink look) and the raid's network
    // status: ping and input delay, "Reconnecting" when frames stop, "Syncing 63%" while fast-forwarding, and the
    // Rejoin button after a drop. Drawn over everything, in the lobby and in the raid.
    public sealed class NetOverlay : MonoBehaviour
    {
        HlGame game; NetLink link; HlRunner run;
        readonly Text[] toast = new Text[NetToasts.Max]; readonly Image[] toastBg = new Image[NetToasts.Max];
        Text statusLine, big; Button rejoin;

        public static NetOverlay Create(HlGame g, NetLink l, HlRunner r)
        {
            var c = HlUi.Canvas("HlNetOverlay", 90); c.transform.SetParent(g.transform, false);
            var o = c.gameObject.AddComponent<NetOverlay>(); o.game = g; o.link = l; o.run = r; o.Build(); return o;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "Overlay");
            for (int i = 0; i < toast.Length; i++)
            {
                toastBg[i] = HlUi.Img(root, "ToastBg", HlUi.Panel, HlUi.Paper, new Vector2(0, -400 + i * 74), new Vector2(1240, 66), new Vector2(0.5f, 0.5f));
                toast[i] = HlUi.Label(toastBg[i].rectTransform, "", 34, HlUi.Ink0, Vector2.zero, new Vector2(1200, 60));
                toastBg[i].gameObject.SetActive(false);
            }
            statusLine = HlUi.Label(root, "", 28, PInk.Cyan, new Vector2(740, 500), new Vector2(430, 40), TextAnchor.MiddleRight, true, 2f);
            big = HlUi.Label(root, "", 84, PInk.Pink, new Vector2(0, 260), new Vector2(1400, 110), TextAnchor.MiddleCenter, true, 4f);
            rejoin = HlUi.Button(root, "REJOIN", new Vector2(0, 130), new Vector2(420, 96), PInk.Pink, () => link.Rejoin(), 48);
            rejoin.gameObject.SetActive(false);
        }

        readonly StringBuilder sb = new StringBuilder();

        void Update()
        {
            if (link == null || toastBg[0] == null || game == null || run == null) return;      // torn down with the scene
            var items = link.Toasts.Items;
            for (int i = 0; i < toast.Length; i++)
            {
                bool on = i < items.Count;
                if (toastBg[i].gameObject.activeSelf != on) toastBg[i].gameObject.SetActive(on);
                if (on)
                {
                    int k = items.Count - 1 - i;                      // newest at the bottom of the stack
                    if (toast[i].text != items[k].Text) toast[i].text = items[k].Text;
                    toastBg[i].color = items[k].Bad ? new Color(1f, 0.92f, 0.94f) : HlUi.Paper;
                }
            }
            string line = "", message = ""; bool showRejoin = false;
            var feed = link.Feed;
            if (game.Phase == Phase.Raid && feed != null)
            {
                if (feed.Phase == NetPhase.Ended) { message = feed.EndReason == NetErr.Dropped ? "DROPPED" : ""; showRejoin = link.CanRejoin && game.Phase == Phase.Raid; }
                else if (run.SyncProgress < 1f) message = "SYNCING " + Mathf.RoundToInt(run.SyncProgress * 100f) + "%";
                else if (feed.PauseState == PauseState.Resuming) message = ResumingText(feed.ResumeIn);   // GDD-D139: both machines count down together
                else if (feed.Stalled) message = "RECONNECTING";
                if (feed.Phase != NetPhase.Ended) { sb.Length = 0; sb.Append(feed.IsHost ? "HOST" : feed.PingMs + " ms").Append("  ·  delay ").Append(feed.DelayTicks * 1000 / HlTuneHz).Append(" ms"); line = sb.ToString(); }
            }
            else if (game.Phase == Phase.Raid && link.CanRejoin) { message = "DROPPED"; showRejoin = true; }
            if (statusLine.text != line) statusLine.text = line;
            if (big.text != message) big.text = message;
            if (rejoin.gameObject.activeSelf != showRejoin) rejoin.gameObject.SetActive(showRejoin);
        }

        /// "RESUMING 3", "2", "1": the whole seconds left, rounded up.
        public static string ResumingText(double secondsLeft) => "RESUMING " + Mathf.Max(1, Mathf.CeilToInt((float)secondsLeft));

        const int HlTuneHz = Metr0niks.Core.FixedClock.Hz;
    }
}
