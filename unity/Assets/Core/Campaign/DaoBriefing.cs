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

        int streak; float last = float.NegativeInfinity;
        readonly Dictionary<string, int> cursor = new Dictionary<string, int>();
        int jokeNext;

        /// The joke cycle starts at seed (so a campaign need not open on the same joke); then it walks the list with no repeat until all are used.
        public DaoBriefing(int seed = 0) { jokeNext = seed < 0 ? -seed : seed; }

        /// True when the last line given was a joke.
        public bool LastWasJoke { get; private set; }

        /// The counted clicks in the current run (GDD-D231 (3)): each click within Window seconds of the last one adds to it; Window
        /// seconds with no click starts it over (0 at now once that much quiet has passed).
        public int Streak(float now) => now - last <= Window ? streak : 0;

        /// The keys of the lines for what the map has selected, most specific first; the useful lines are every listed set in this order.
        /// Garage: "garage". Orbit: "op.N", "op". District (or deploying): the viewed step's kind ("firstlight", "liberation", "uplink" then "uplink.N",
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
                case StepKind.FirstLight: return new[] { "firstlight" };   // kr0 2026-12-02: the onboarding mission's own lines (drafts; the lore-writer owns the words)
                case StepKind.Uplink: return new[] { "uplink", "uplink." + m.District };
                case StepKind.Strike: return new[] { "sabotage" };   // GDD-D151: the Strike mission reads Sabotage
                case StepKind.Convoy: return new[] { "convoy" };
                case StepKind.Unknown: return new[] { "stop" };
                default: return new[] { op, "op" };
            }
        }

        /// The useful lines for the keys (missing keys skipped). On the orbit, in key order. On a step (its mission's key first, then the
        /// district's, as "uplink", "uplink.N"), the mission's job line comes first, then the district's facts, then the mission's other
        /// lines (review S2: the first click teaches the mission).
        public static List<string> Useful(DaoLines lines, string[] keys)
        {
            var all = new List<string>();
            if (lines == null) return all;
            bool lead = keys.Length > 1 && !keys[0].StartsWith("op");
            var first = lines.Get(keys[0]);
            if (lead && first != null) all.Add(first[0]);
            for (int n = lead ? 1 : 0; n < keys.Length; n++) { var s = lines.Get(keys[n]); if (s != null) all.AddRange(s); }
            if (lead && first != null) for (int n = 1; n < first.Length; n++) all.Add(first[n]);
            return all;
        }

        /// A click on Dao's feed at now (seconds). Null when nothing is said: a transmission is up (busy; not counted), or there are no
        /// lines at all. Else the line to say, useful or a joke as the count says.
        public string Click(float now, bool busy, CityMapState map, DaoLines lines)
        {
            if (busy) return null;
            streak = Streak(now) + 1; last = now;
            var jokes = lines != null ? lines.Jokes : null;
            if (streak >= JokeFrom && jokes != null && jokes.Length > 0)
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
            string at = string.Join("|", keys);
            cursor.TryGetValue(at, out int i);
            cursor[at] = (i + 1) % useful.Count;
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
