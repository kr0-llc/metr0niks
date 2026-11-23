using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Hardlight.Web
{
    /// What the page's account says about the campaign save (TDD-D53). A seam so EditMode tests drive the cloud rules; the default is the jslib.
    public interface IAccountSink
    {
        /// 0 the page is not ready, 1 guest or no HlAccount, 2 signed in.
        int State();
        string Uid();                    // the signed-in account's id, "" for a guest
        string PendingJson();            // the cloud save fetched while the game loaded, null or "" when none
        double PendingSavedAt();         // its server time in ms since 1970, 0 when none
        void Push(string json);          // fire and forget; the page coalesces
        void GameStarted();
    }

    public enum CloudChoice { Nothing, UseLocal, UseCloud, PushLocal }

    /// The cloud save rule, pure. The cloud wins only when it is newer than the local file by more than Skew (client and server clocks
    /// differ, and our own push lags the local write by up to 5 s); a local file whose time is unreadable counts as newer; identical content decides
    /// nothing. Known limit (no sidecar, kr0's orchestrator 2026-11-23): a client clock off by more than the 30 s window can pick the older save. The
    /// loser is never lost: an adopted cloud save backs the old local file up first, and a kept local save is pushed by the next write.
    public static class HlCloud
    {
        public const double SkewMs = 30000;
        public const double SaneMs = 978307200000;   // 2001-01-01: any local time before it is a bad clock

        public static CloudChoice Decide(bool localExists, double localWriteUtcMs, bool cloudPresent, double cloudSavedAtMs, bool sameContent = false)
        {
            if (!localExists && !cloudPresent) return CloudChoice.Nothing;
            if (localExists && cloudPresent && sameContent) return CloudChoice.Nothing;
            if (!cloudPresent) return CloudChoice.PushLocal;
            if (!localExists) return CloudChoice.UseCloud;
            if (localWriteUtcMs < SaneMs) return CloudChoice.UseLocal;
            return cloudSavedAtMs > localWriteUtcMs + SkewMs ? CloudChoice.UseCloud : CloudChoice.UseLocal;
        }

        public static double ToUtcMs(DateTime utc) => (utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;

        /// The jslib sink in a WebGL player, null everywhere else (Editor, desktop, tests), so nothing changes there.
        public static IAccountSink DefaultSink()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new JslibSink();
#else
            return null;
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        sealed class JslibSink : IAccountSink
        {
            [DllImport("__Internal")] static extern int HlAccountState();
            [DllImport("__Internal")] static extern string HlAccountPendingJson();
            [DllImport("__Internal")] static extern double HlAccountPendingSavedAt();
            [DllImport("__Internal")] static extern void HlAccountWrite(string slot, string json, string build);
            [DllImport("__Internal")] static extern void HlAccountGameStarted();
            public int State() => HlAccountState();
            [DllImport("__Internal")] static extern string HlAccountUid();
            public string Uid() => HlAccountUid();
            public string PendingJson() => HlAccountPendingJson();
            public double PendingSavedAt() => HlAccountPendingSavedAt();
            public void Push(string json) => HlAccountWrite("player-0", json, UnityEngine.Application.version);
            public void GameStarted() => HlAccountGameStarted();
        }
#endif
    }
}
