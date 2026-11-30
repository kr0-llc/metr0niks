using System.Collections.Generic;

namespace Metr0niks.Core
{
    // Dao's briefings from his feed on the city map (GDD-D231; plan "Ops Orbit city map (2026-11-30)", slice B). Engine-free, so the picker
    // runs in tier 1: the view hands it the click time, whether a transmission is up and the map state, and says the line it returns as a
    // Transmission. Clicks 1 to 3 within Window seconds give the next useful line for what is selected (the orbit's op, the viewed step, a ?
    // stop, the garage), cycling; from the JokeFrom-th click within Window a joke, a different one each time until all are used. A click
    // while a transmission is up gives nothing and is not counted. No scrap, no rule effect; the once-a-campaign greeting (GDD-D222) is HlGame's.
    public sealed class DaoBriefing
    {
        public const float Window = 20f;
        public const int JokeFrom = 4;

        readonly List<float> clicks = new List<float>();
        readonly Dictionary<string, int> cursor = new Dictionary<string, int>();
        int jokeNext;

        /// The joke cycle starts at seed (so a campaign need not open on the same joke); then it walks the list with no repeat until all are used.
        public DaoBriefing(int seed = 0) { jokeNext = seed < 0 ? -seed : seed; }

        /// True when the last line given was a joke.
        public bool LastWasJoke { get; private set; }

        /// Counted clicks in the Window seconds up to now (the click at now included once it is made).
        public int ClicksWithin(float now)
        {
            int n = 0;
            foreach (var t in clicks) if (now - t <= Window) n++;
            return n;
        }

        /// The keys of the lines for what the map has selected, most specific first; the useful lines are every listed set in this order.
        /// Garage: "garage". Orbit: "op.N", "op". District (or deploying): the viewed step's kind ("liberation", "uplink.N" then "uplink",
        /// "sabotage", "convoy", "stop"); a kind with no lines of its own (Hold, or a key missing from the file) falls back to its op's (Click).
        public static string[] KeysFor(CityMapState m)
        {
            if (m == null || m.District == CityMapState.Garage || Ops.Get(m.District) == null) return new[] { "garage" };
            string op = "op." + m.District;
            if (m.Phase == MapPhase.Orbit) return new[] { op, "op" };
            var route = Ops.Get(m.District).Route;
            var k = m.Viewed >= 0 && m.Viewed < route.Length ? route[m.Viewed] : route[0];
            switch (k)
            {
                case StepKind.Liberation: return new[] { "liberation" };
                case StepKind.Uplink: return new[] { "uplink." + m.District, "uplink" };
                case StepKind.Strike: return new[] { "sabotage" };   // GDD-D151: the Strike mission reads Sabotage
                case StepKind.Convoy: return new[] { "convoy" };
                case StepKind.Unknown: return new[] { "stop" };
                default: return new[] { op, "op" };
            }
        }

        /// The useful lines for the keys, in key order (missing keys skipped).
        public static List<string> Useful(DaoLines lines, string[] keys)
        {
            var all = new List<string>();
            if (lines == null) return all;
            foreach (var k in keys) { var s = lines.Get(k); if (s != null) all.AddRange(s); }
            return all;
        }

        /// A click on Dao's feed at now (seconds). Null when nothing is said: a transmission is up (busy; not counted), or there are no
        /// lines at all. Else the line to say, useful or a joke as the count says.
        public string Click(float now, bool busy, CityMapState map, DaoLines lines)
        {
            if (busy) return null;
            clicks.RemoveAll(t => now - t > Window);
            clicks.Add(now);
            var jokes = lines != null ? lines.Jokes : null;
            if (clicks.Count >= JokeFrom && jokes != null && jokes.Length > 0)
            {
                LastWasJoke = true;
                var j = jokes[jokeNext % jokes.Length]; jokeNext = (jokeNext + 1) % jokes.Length;
                return j;
            }
            LastWasJoke = false;
            var keys = KeysFor(map);
            var useful = Useful(lines, keys);
            if (useful.Count == 0 && map != null && Ops.Get(map.District) != null) { keys = new[] { "op." + map.District, "op" }; useful = Useful(lines, keys); }   // a step with no lines of its own: its op's
            if (useful.Count == 0) return null;
            cursor.TryGetValue(keys[0], out int i);
            cursor[keys[0]] = (i + 1) % useful.Count;
            return useful[i % useful.Count];
        }
    }

    /// Dao's city map lines by key (DaoBriefing.KeysFor) and his jokes. The view fills it from its text file; tests fill it by hand.
    public sealed class DaoLines
    {
        readonly Dictionary<string, string[]> sets = new Dictionary<string, string[]>();
        public string[] Jokes = new string[0];
        public void Set(string key, params string[] lines) { if (!string.IsNullOrEmpty(key) && lines != null && lines.Length > 0) sets[key] = lines; }
        public string[] Get(string key) => key != null && sets.TryGetValue(key, out var s) ? s : null;
        public IEnumerable<string> Keys => sets.Keys;
    }
}
