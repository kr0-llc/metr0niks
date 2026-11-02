using System;
using System.Collections.Generic;
using System.Text;

namespace NetPoc
{
    /// How a build was asked to start, read from the command line (or a WebGL URL query).
    public enum StartMode { Menu, HostRelay, JoinRelay, HostDirect, JoinDirect }

    public sealed class LaunchArgs
    {
        public StartMode Mode = StartMode.Menu;
        public string Code = "";
        public string Ip = "127.0.0.1";
        public ushort Port = NetPocRules.DefaultPort;
        public bool Autopilot;
        public string ShotPath = "";
        public float ShotAfter = 10f;
        public float QuitAfter;
        public string Profile = "";
        public string RecordDir = "";
        public float RecordFrom = 6f, RecordFor = 12f;
        public string Name = "";
    }

    /// The POC's rules and helpers with no engine types, so EditMode tests can check them directly.
    public static class NetPocRules
    {
        public const ushort DefaultPort = 7777;
        public const int MaxPlayers = 2;
        public const int PylonCount = 5;
        public const int PylonHp = 6;
        public const float PylonRespawn = 4f;
        public const int ShotDamage = 1;
        public const float FireCooldown = 0.18f;
        public const float ShotRange = 60f;
        public const float MechSpeed = 9f;

        /// Join codes from Multiplayer Services are upper-case letters and digits; testers paste them with spaces or
        /// lower case, so clean them up before sending.
        public static string CleanCode(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            foreach (var c in raw)
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
            return sb.ToString();
        }

        public static bool LooksLikeCode(string code) => code.Length >= 4 && code.Length <= 12;

        /// A pylon takes a hit: returns the new hp and whether this hit broke it (which scores one for the team).
        /// A broken pylon (hp 0) ignores hits until it respawns.
        public static (int hp, bool broke) Hit(int hp, int damage)
        {
            if (hp <= 0) return (hp, false);
            var next = Math.Max(0, hp - damage);
            return (next, next == 0);
        }

        /// Seconds left on a broken pylon's respawn timer after dt; at 0 it comes back with full hp.
        public static float TickRespawn(float left, float dt) => Math.Max(0f, left - dt);

        /// Spawn point for a player slot (0 = host). Slots sit 8 m apart either side of the yard's centre line.
        public static (float x, float z) SpawnPoint(int slot) => (slot % 2 == 0 ? -4f : 4f, -10f - 6f * (slot / 2));

        /// Player colours from the GDD co-op rules: the host is orange, the guest cyan.
        public static (float r, float g, float b) SlotColour(int slot) =>
            slot % 2 == 0 ? (1f, 0.55f, 0.12f) : (0.15f, 0.85f, 1f);

        public static string SlotName(int slot) => slot % 2 == 0 ? "P1 host" : "P2 guest";

        /// Pylons sit on an arc ahead of the spawn line, the same on every machine.
        public static (float x, float z) PylonPoint(int i)
        {
            var a = (i - (PylonCount - 1) * 0.5) * 0.42;
            return ((float)(Math.Sin(a) * 18.0), (float)(Math.Cos(a) * 18.0 - 2.0));
        }

        /// Reads `-host`, `-join CODE`, `-hostlan`, `-ip ADDR`, `-port N`, `-autopilot`, `-shot PATH`, `-shotafter S`,
        /// `-quitafter S`, `-profile NAME`, `-name NAME`,
        /// `-record DIR`, `-recordfrom S`, `-recordfor S`. Unknown flags are ignored so Unity's own flags pass through.
        public static LaunchArgs Parse(IList<string> args)
        {
            var a = new LaunchArgs();
            string Next(int i) => i + 1 < args.Count ? args[i + 1] : "";
            for (var i = 0; i < args.Count; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "-host": a.Mode = StartMode.HostRelay; break;
                    case "-join": a.Mode = StartMode.JoinRelay; a.Code = CleanCode(Next(i)); i++; break;
                    case "-hostlan": a.Mode = StartMode.HostDirect; break;
                    case "-ip": a.Mode = StartMode.JoinDirect; a.Ip = Next(i); i++; break;
                    case "-port": if (ushort.TryParse(Next(i), out var p)) a.Port = p; i++; break;
                    case "-autopilot": a.Autopilot = true; break;
                    case "-shot": a.ShotPath = Next(i); i++; break;
                    case "-shotafter": if (TryFloat(Next(i), out var s)) a.ShotAfter = s; i++; break;
                    case "-quitafter": if (TryFloat(Next(i), out var q)) a.QuitAfter = q; i++; break;
                    case "-profile": a.Profile = Next(i); i++; break;
                    case "-record": a.RecordDir = Next(i); i++; break;
                    case "-recordfrom": if (TryFloat(Next(i), out var rf)) a.RecordFrom = rf; i++; break;
                    case "-recordfor": if (TryFloat(Next(i), out var rl)) a.RecordFor = rl; i++; break;
                    case "-name": a.Name = Next(i); i++; break;
                }
            }
            return a;
        }

        /// A WebGL page passes the same flags as a query string: `?join=ABCD12&autopilot`.
        public static LaunchArgs ParseQuery(string url)
        {
            var list = new List<string>();
            var q = url.IndexOf('?');
            if (q < 0) return Parse(list);
            foreach (var part in url.Substring(q + 1).Split('&'))
            {
                if (part.Length == 0) continue;
                var eq = part.IndexOf('=');
                list.Add("-" + Uri.UnescapeDataString(eq < 0 ? part : part.Substring(0, eq)));
                if (eq >= 0) list.Add(Uri.UnescapeDataString(part.Substring(eq + 1)));
            }
            return Parse(list);
        }

        static bool TryFloat(string s, out float v) =>
            float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v);
    }
}
