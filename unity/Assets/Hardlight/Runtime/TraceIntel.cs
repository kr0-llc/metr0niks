using System.Collections.Generic;
using Hardlight.Sim;

namespace Hardlight.Runtime
{
    /// <summary>
    /// GDD-D267 (kr0 2026-12-03): what Trace has revealed, view side. A Trace (the sim's PingStart event: the caster's spot and HlTune.TraceRadius)
    /// reveals every mob, State camera, vault and pod inside the radius. Their indicators (world markers and edge arrows, radar pips, map icons,
    /// Netsight vision) show at full strength for the raid's TraceHold seconds (HlMoveTune; HlTune.TraceHold by default), then fade out over HlTune.TraceFade, and the pilot traces again.
    /// Shared by the team: every client sees every pilot's Trace (each runs the same events). Reads the raid, changes nothing; the sim's own
    /// Trace effect (Enemy.Ping: the extra damage) is separate and hashed. Mission objectives (Uplink, relays, terminal, zone, route) never fade.
    /// </summary>
    public static class TraceIntel
    {
        public enum Kind : byte { Enemy = 1, Camera = 2, LibCamera = 3, Vault = 4, Pod = 5 }

        static readonly Dictionary<long, float> at = new Dictionary<long, float>();
        /// <summary>The clock (seconds): game time by default (it stops while paused); tests set their own.</summary>
        public static System.Func<float> Clock = () => UnityEngine.Time.time;
        /// <summary>Off: every indicator shows as before this rule (the Sandbox and labs may turn it off). On by default.</summary>
        public static bool On = true;

        /// <summary>First Light's hunt: its State cameras are the objective (DESTROY THE CAMERAS), so once the hunt begins they show without fading. The runner sets it each frame.</summary>
        public static bool LibCamsObjective;
        /// <summary>Sandbox 8a: how long a reveal holds at full strength, the running raid's HlMoveTune.TraceHold (set on each Trace; HlTune.TraceHold by default).</summary>
        public static float Hold = HlTune.TraceHold;
        public static void Reset() { at.Clear(); LibCamsObjective = false; Hold = HlTune.TraceHold; }
        static long Key(Kind k, int id) => ((long)k << 32) | (uint)id;

        /// <summary>The indicator's strength for a reveal `age` seconds old: 1 while held, then a linear fade to 0.</summary>
        public static float AlphaAt(float age)
        {
            if (age < 0f) return 0f;
            if (age <= Hold) return 1f;
            float t = (age - Hold) / HlTune.TraceFade;
            return t >= 1f ? 0f : 1f - t;
        }

        /// <summary>How strongly the thing shows now, 0 (not revealed or faded) to 1.</summary>
        public static float Alpha(Kind k, int id)
        {
            if (!On || (k == Kind.LibCamera && LibCamsObjective)) return 1f;
            return at.TryGetValue(Key(k, id), out float t) ? AlphaAt(Clock() - t) : 0f;
        }
        public static bool Shown(Kind k, int id) => Alpha(k, id) > 0f;

        public static void OnEvent(Raid r, in HlEvent e)
        {
            if (e.Type == HlEv.PingStart) { if (r != null) Hold = r.Move.TraceHold; Reveal(r, e.X, e.Z, e.V, Clock()); }
            else if (e.Type == HlEv.FlTraced && r != null)   // First Light's scout: the onboarding Trace lights every State camera, wherever it stands
            { var ls = r.LibCameras; float now = Clock(); for (int i = 0; i < ls.Count; i++) at[Key(Kind.LibCamera, i)] = now; }
        }

        /// <summary>Reveals everything inside `radius` (plan) of the point at time `now`.</summary>
        public static void Reveal(Raid r, float x, float z, float radius, float now)
        {
            if (r == null) return;
            float r2 = radius * radius;
            bool In(float px, float pz) => (px - x) * (px - x) + (pz - z) * (pz - z) <= r2;
            foreach (var e in r.Enemies) if (e.Alive && In(e.X, e.Z)) at[Key(Kind.Enemy, e.Id)] = now;
            foreach (var o in r.Pods) if (In(o.X, o.Z)) at[Key(Kind.Pod, o.Id)] = now;
            var vs = r.Vaults; for (int i = 0; i < vs.Count; i++) if (In(vs[i].X, vs[i].Z)) at[Key(Kind.Vault, i)] = now;
            var cs = r.Cameras; if (cs != null) for (int i = 0; i < cs.Count; i++) if (In(cs[i].X, cs[i].Z)) at[Key(Kind.Camera, i)] = now;
            var ls = r.LibCameras; if (ls != null) for (int i = 0; i < ls.Count; i++) if (In(ls[i].X, ls[i].Z)) at[Key(Kind.LibCamera, i)] = now;
        }
    }
}
