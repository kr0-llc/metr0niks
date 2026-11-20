namespace Hardlight.Netplay
{
    // One cause, one plain sentence with the next step. Raw exception text goes to the log, never to the player.
    public enum NetErr
    {
        None, NoInternet, Timeout, Transient, NoSuchRoom, RoomFull, VersionMismatch, HostClosed, HostLeft, Dropped,
        LanUnreachable, Desync, DesyncEnd, RaidInProgress, BadCode, PilotLeft, PilotRejoined, Busy, Other,
        MathMismatch,   // TDD-D36: same build, but this machine's float math rounds unlike the host's (appended: ids are sent)
        PauseLimit,     // GDD-D139: this pilot used their 3 pauses in 60 s, so the menu opens on a running raid
        PauseTimeUsed,  // GDD-D139: this pilot used their paused seconds for this raid
    }

    public static class NetErrors
    {
        // Timeouts and service hiccups are retried; the rest will not change on a second try.
        public static bool Retryable(NetErr e) => e == NetErr.Timeout || e == NetErr.Transient;

        public static string Text(NetErr e, string a = "", string b = "")
        {
            switch (e)
            {
                case NetErr.NoInternet: return "Can't reach the online service. Play on this network instead?";
                case NetErr.Timeout: return "That took too long. Check your connection and try again.";
                case NetErr.Transient: return "The service hiccuped. Try again in a moment.";
                case NetErr.NoSuchRoom: return "No such room. Check the code, or ask your host for a new one.";
                case NetErr.RoomFull: return "That room is full.";
                case NetErr.VersionMismatch: return $"The host runs build {a}, you have {b}: get the new zip.";
                case NetErr.HostClosed: return "The host closed the room.";
                case NetErr.HostLeft: return "The host left. This mission is over.";
                case NetErr.Dropped: return "You were dropped from the mission. Press Rejoin.";
                case NetErr.LanUnreachable: return "Can't reach that PC. Same network? A firewall may be blocking port " + (string.IsNullOrEmpty(a) ? "7777" : a) + ".";
                case NetErr.Desync: return "The two games drifted apart. Resyncing...";
                case NetErr.DesyncEnd: return "The games keep drifting apart, so the room is closed. Host again to retry.";
                case NetErr.RaidInProgress: return "That mission already started. Only a dropped pilot can rejoin.";
                case NetErr.BadCode: return "That doesn't look like a room code. It is 6 letters and numbers.";
                case NetErr.PilotLeft: return a + " left. Their mech stands idle; they can rejoin for 60 s.";
                case NetErr.PilotRejoined: return a + " is back.";
                case NetErr.Busy: return "Already working on it.";
                case NetErr.PauseLimit: return "Pause limit: the mission runs.";
                case NetErr.PauseTimeUsed: return "Your pause time for this mission is used up: the mission runs.";
                case NetErr.MathMismatch: return "Your computer and the host's round the game's math differently, so you can't play together on these two.";
                default: return "Something went wrong. Try again.";
            }
        }
    }
}
