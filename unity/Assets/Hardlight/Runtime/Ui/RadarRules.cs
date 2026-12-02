using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    /// <summary>What the minimap radar may paint for one enemy (GDD-D253, "Krew Ears").</summary>
    public enum RadarMark : byte { None, Seen, Heard, Traced }

    /// <summary>
    /// GDD-D253, option B "Krew Ears": the rules of the minimap radar, engine-free so the sim tier tests them (no UnityEngine type here). The scope
    /// paints only what the Krew knows: an enemy any living mech can see (the cover test of EnemyCover, from the mech's eye), an enemy behind cover
    /// that made noise in the last NoiseWindow seconds (at the spot heard, which never moves), and every enemy while Trace holds it (its Ping timer).
    /// A pulse leaves the centre every Period and paints what it crosses; a blip fades over one Period. Camera-up, Range metres. Views only: it
    /// reads the Raid and its events and never writes a rule; the GDD's Cover hides rule stands (quiet enemies behind walls stay off).
    /// </summary>
    public static class RadarRules
    {
        public const float Period = 2.4f, Range = 60f, NoiseWindow = 3f, ChevronLife = 2f;
        public const int MaxBlips = 48, RedFrom = 5;
        /// <summary>The cover test's numbers, as EnemyCover (kept equal by HardlightMinimapRadarViewTests).</summary>
        public const float EndPad = 0.5f, SideShare = 0.85f, SideMinRadius = 1f;

        /// <summary>Sim time in seconds (the radar's clock: it stops with the sim, so a pause freezes the pulse).</summary>
        public static float Now(Raid r) => r == null ? 0f : r.Tick / (float)FixedClock.Hz;

        /// <summary>An Elite and a boss are never hidden by cover (ActorViews.CoverMayHide): the radar always sees them.</summary>
        public static bool CoverMayHide(bool elite, EnemyKind kind) => !elite && kind != EnemyKind.Boss;

        /// <summary>True when an eye at (ex, ey, ez) sees the body at (x, centreY, z): EnemyCover.Hidden's centre, top and side rays, inverted.</summary>
        public static bool Sees(VoxelGrid grid, float ex, float ey, float ez, float x, float centreY, float z, float r, float halfH)
        {
            if (grid == null) return true;
            if (!Blocked(grid, ex, ey, ez, x, centreY, z, r)) return true;
            if (!Blocked(grid, ex, ey, ez, x, centreY + Math.Max(0.5f, halfH), z, r)) return true;
            float vx = x - ex, vz = z - ez, l = MathF.Sqrt(vx * vx + vz * vz);
            if (l < 1e-3f || r < SideMinRadius) return false;
            float sx = -vz / l * r * SideShare, sz = vx / l * r * SideShare;
            return !(Blocked(grid, ex, ey, ez, x + sx, centreY, z + sz, r) && Blocked(grid, ex, ey, ez, x - sx, centreY, z - sz, r));
        }

        static bool Blocked(VoxelGrid grid, float ex, float ey, float ez, float x, float y, float z, float radius)
        {
            float dx = x - ex, dy = y - ey, dz = z - ez, d = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
            float reach = d - EndPad - Math.Min(radius, 2f);
            if (reach <= 0.5f) return false;
            if (grid.Get((int)MathF.Floor(ex), (int)MathF.Floor(ey), (int)MathF.Floor(ez)) != 0) return false;   // an eye inside a block: never hide on a bad ray
            return grid.Raycast(ex, ey, ez, dx, dy, dz, reach, out _, out _, out _);
        }

        /// <summary>True when any living mech sees the enemy from its eye (feet + ChestY). Elite and boss: always.</summary>
        public static bool SeenByKrew(VoxelGrid grid, IReadOnlyList<Mech> mechs, Enemy e)
        {
            if (!CoverMayHide(e.Elite, e.Kind)) return true;
            for (int i = 0; i < mechs.Count; i++)
            {
                var m = mechs[i]; if (m == null || m.Dead) continue;
                if (Sees(grid, m.X, m.Y + HlTune.ChestY, m.Z, e.X, e.CentreY, e.Z, e.R, e.H * 0.5f)) return true;
            }
            return false;
        }

        /// <summary>What the Krew knows of this enemy now: Traced (Ping above 0, any range), Seen, Heard (hidden, noise within NoiseWindow), or None.</summary>
        public static RadarMark Judge(VoxelGrid grid, IReadOnlyList<Mech> mechs, Enemy e, NoiseLog noise, float now)
        {
            if (e == null || !e.Alive || e.Kind == EnemyKind.Part) return RadarMark.None;
            if (e.Ping > 0f) return RadarMark.Traced;
            if (SeenByKrew(grid, mechs, e)) return RadarMark.Seen;
            if (noise != null && noise.Heard(e.Id, now, out _, out _)) return RadarMark.Heard;
            return RadarMark.None;
        }
        public static RadarMark Judge(Raid raid, Enemy e, NoiseLog noise, float now) => Judge(raid.District?.Grid, raid.Mechs, e, noise, now);

        /// <summary>The scope draws this mark at this distance from my mech: Traced always (pinned to the rim past Range), the rest within Range.</summary>
        public static bool Paints(RadarMark mark, float dist) => mark == RadarMark.Traced || mark != RadarMark.None && dist <= Range;

        /// <summary>Which distance the pulse is timed on (review must-fix 2): a seen or traced enemy where it stands, a heard one at the spot heard, so
        /// a ring never pops in when the pulse is elsewhere and never tells where the hidden enemy is now.</summary>
        public static float SweepDist(RadarMark mark, float liveDist, float heardDist) => mark == RadarMark.Heard ? heardDist : liveDist;

        /// <summary>The pulse paints this mark this frame: crossed on its SweepDist and in range (Paints on the distance drawn).</summary>
        public static bool PaintsNow(RadarMark mark, float prevT, float t, float liveDist, float heardDist, bool reduced = false)
        {
            if (mark == RadarMark.None) return false;
            float d = SweepDist(mark, liveDist, heardDist);
            return Swept(prevT, t, d, reduced) && Paints(mark, d);
        }

        /// <summary>The pulse's phase (0 at the centre, 1 at the rim) at time t.</summary>
        public static float Phase(float t) { float p = t / Period; return p - MathF.Floor(p); }

        /// <summary>True when the pulse crosses dist metres between prevT and t (its radius is Range x phase; past Range counts as the rim, painted as
        /// the pulse wraps). Reduced effects: no pulse; everything paints once at each period edge.</summary>
        public static bool Swept(float prevT, float t, float dist, bool reduced = false)
        {
            if (t <= prevT) return false;
            if (reduced || t - prevT >= Period) return MathF.Floor(t / Period) > MathF.Floor(prevT / Period) || t - prevT >= Period;
            float f = Math.Min(dist, Range) / Range, p0 = Phase(prevT), p1 = Phase(t);
            bool wrapped = MathF.Floor(t / Period) > MathF.Floor(prevT / Period);
            return wrapped ? (f >= p0 || f < p1) : (f >= p0 && f < p1);
        }

        /// <summary>A blip's alpha at this age: 1 to 0 over one Period, so each enemy shows at most one ghost.</summary>
        public static float Fade(float age) => age < 0f ? 1f : Math.Max(0f, 1f - age / Period);

        /// <summary>Camera-up: the scope position (px, y up) of a world offset (dx, dz) from my mech, for a face radius of rPx at Range. camYaw is the
        /// camera's yaw in radians (0 = +z, pi/2 = +x). Past Range the point is pinned to the rim; returns true then.</summary>
        public static bool ToScope(float dx, float dz, float camYaw, float rPx, out float u, out float v)
        {
            float c = MathF.Cos(camYaw), s = MathF.Sin(camYaw);
            float ux = dx * c - dz * s, vy = dx * s + dz * c;
            float d = MathF.Sqrt(ux * ux + vy * vy);
            float k = rPx / Range;
            if (d > Range) { float f = rPx / d; u = ux * f; v = vy * f; return true; }
            u = ux * k; v = vy * k; return false;
        }

        /// <summary>A patrol landing (CrackdownDrop, X..Z) flashes a chevron on the rim toward it.</summary>
        public static bool Chevron(in HlEvent e, out float x, out float z)
        {
            x = e.X; z = e.Z;
            return e.Type == HlEv.CrackdownDrop;
        }
        /// <summary>The chevron is up for ChevronLife seconds.</summary>
        public static bool ChevronUp(float age) => age >= 0f && age < ChevronLife;

        /// <summary>A level-up (CrackdownTier) sends one ripple from the centre.</summary>
        public static bool Ripple(in HlEvent e) => e.Type == HlEv.CrackdownTier;

        /// <summary>From Alert Level RedFrom the rim turns State red with the panel (the HUD passes AlertLevelPanel.LevelOf).</summary>
        public static bool RimRed(int level) => level >= RedFrom;

        /// <summary>The scope is up: First Light's SHOOT beat has revealed it (the scrap piece), the Settings row is on, the street view is up (not
        /// the Netsight map), the raid is playing, and no pause, report or end card is over it.</summary>
        public static bool Shown(int revealMask, bool settingOn, bool street, bool playing, bool blocked) =>
            TrainingReveal.Has(revealMask, TrainingReveal.Scrap) && settingOn && street && playing && !blocked;
    }

    /// <summary>
    /// GDD-D253: what the Krew heard, per enemy id: the last noise time and the spot heard (it never follows the enemy). Noises: EnemyShot (from),
    /// EnemyLanded (where the enemy stood then), EnemySpawn (the landing point), WalkerStompTell, Shockwave B 2 (a walker's stomp), WardenStomp, and
    /// SiteAlert (every guard of that garrison, at the site's centre). Clear it per mission. Allocates only when a new enemy is first heard.
    /// </summary>
    public sealed class NoiseLog
    {
        struct Noise { public float T, X, Z; }
        readonly Dictionary<int, Noise> heard = new Dictionary<int, Noise>(64);

        public int Count => heard.Count;
        public void Clear() => heard.Clear();

        public void Set(int id, float now, float x, float z) => heard[id] = new Noise { T = now, X = x, Z = z };

        /// <summary>Notes one sim event; returns true when it was a noise.</summary>
        public bool Note(in HlEvent e, Raid raid, float now) => NoteIn(e, raid != null ? raid.Enemies : null, now);

        /// <summary>As Note, with the raid's enemy list (EnemyLanded reads the enemy's spot, SiteAlert the garrison's living guards).</summary>
        public bool NoteIn(in HlEvent e, IReadOnlyList<Enemy> enemies, float now)
        {
            switch (e.Type)
            {
                case HlEv.EnemyShot: case HlEv.EnemySpawn: case HlEv.WalkerStompTell: case HlEv.WardenStomp:
                    Set(e.A, now, e.X, e.Z); return true;
                case HlEv.Shockwave:
                    if (e.B != 2) return false;
                    Set(e.A, now, e.X, e.Z); return true;
                case HlEv.EnemyLanded:
                    {
                        var en = Find(enemies, e.A);
                        if (en == null) return false;
                        Set(e.A, now, en.X, en.Z); return true;
                    }
                case HlEv.SiteAlert:
                    {
                        if (enemies == null) return false;
                        bool any = false;
                        var list = enemies;
                        for (int i = 0; i < list.Count; i++) if (list[i].Site == e.A && list[i].Alive) { Set(list[i].Id, now, e.X, e.Z); any = true; }
                        return any;
                    }
            }
            return false;
        }

        /// <summary>True when the enemy made noise within NoiseWindow seconds of now; (x, z) is the spot heard.</summary>
        public bool Heard(int id, float now, out float x, out float z)
        {
            if (heard.TryGetValue(id, out var n) && now - n.T <= RadarRules.NoiseWindow && now >= n.T) { x = n.X; z = n.Z; return true; }
            x = z = 0f; return false;
        }

        static Enemy Find(IReadOnlyList<Enemy> list, int id)
        {
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return list[i];
            return null;
        }
    }
}
