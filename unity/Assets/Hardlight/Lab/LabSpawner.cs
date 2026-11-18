using System;
using Hardlight.Sim;

namespace Hardlight.Lab
{
    // Every unit the Lab can drop in: one sidebar button each (Lab redesign L2).
    public enum LabUnit { Drone, Walker, EliteWalker, Sniper, Tick, Bulwark, Juggernaut, Warden }

    // The spawn tool. Drops enemies in with Raid.SpawnAt (the same drop-in as a wave) or Raid.SpawnWardenAt (wave 5's Warden drop, TDD-D47)
    // at standable points, and clears them with Raid.ClearEnemies. Engine-free so it can be tested. Spawned and cleared enemies are not in
    // the InputLog: a spawned raid cannot replay.
    public sealed class LabSpawner
    {
        public enum Where { Ahead, AimPoint }

        public static readonly LabUnit[] Units = (LabUnit[])Enum.GetValues(typeof(LabUnit));
        public static string Name(LabUnit u) => u == LabUnit.EliteWalker ? "Elite walker" : u.ToString();

        public LabUnit Unit = LabUnit.Walker; public int Count = 3;
        public float Distance = 30f;                       // ahead of the mech along its aim, 30 to 60 m
        public Where Place = Where.Ahead;
        public bool HasLast;                               // a unit is picked (in the panel, or the last one spawned): F6 spawns it at the aim point
        public int Total;
        public readonly int[] ByUnit = new int[Units.Length];   // spawned into the current raid (reset when the lab rebuilds it)

        public void ResetCount() { Total = 0; Array.Clear(ByUnit, 0, ByUnit.Length); }   // the pick (Unit, HasLast) outlives a rebuild

        /// <summary>Picks the unit F6 spawns at the aim point, without spawning (the panel's buttons when Place is AimPoint: the aim is frozen while the panel is up).</summary>
        public void Pick(LabUnit u) { Unit = u; HasLast = true; }

        public static EnemyKind KindOf(LabUnit u)
        {
            switch (u)
            {
                case LabUnit.Drone: return EnemyKind.Drone;
                case LabUnit.Sniper: return EnemyKind.Sniper;
                case LabUnit.Tick: return EnemyKind.Tick;
                case LabUnit.Bulwark: return EnemyKind.Bulwark;
                case LabUnit.Juggernaut: case LabUnit.Warden: return EnemyKind.Boss;
                default: return EnemyKind.Walker;
            }
        }

        // Spawn Count of Unit (one Warden or Juggernaut at a time reads best, but the count is honoured). Only in a live raid. Returns how many
        // found a standable point (a point inside a wall is skipped).
        public int Spawn(Raid r) => Spawn(r, Unit, Place);

        public int Spawn(Raid r, LabUnit unit, Where place)
        {
            if (r == null || r.State != RaidState.Playing) return 0;
            var m = r.Mechs[0];
            bool big = unit == LabUnit.Juggernaut || unit == LabUnit.Warden;
            int made = 0;
            for (int i = 0; i < Count; i++)
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float x, z;
                    if (place == Where.Ahead)
                    {
                        float arc = Count == 1 ? 0f : -45f + 90f * i / (Count - 1);                 // spread across 90 degrees ahead
                        float jitter = ((attempt + 1) / 2) * 8f * (attempt % 2 == 0 ? 1f : -1f);   // 0, -8, +8, -16 ... degrees
                        float a = m.Aim + (arc + jitter) * (float)Math.PI / 180f;
                        float d = Distance + (big ? 15f : 0f) + (attempt % 3) * 5f;              // a boss lands a little farther out
                        x = m.X + (float)Math.Sin(a) * d; z = m.Z + (float)Math.Cos(a) * d;
                    }
                    else
                    {
                        float a = i * 2f * (float)Math.PI / Math.Max(1, Count) + attempt * 0.5f;
                        float d = Count == 1 && attempt == 0 ? 0f : 6f + (attempt % 3) * 3f + (big ? 10f : 0f);   // a small ring round where the mech aims
                        x = m.AimX + (float)Math.Sin(a) * d; z = m.AimZ + (float)Math.Cos(a) * d;
                    }
                    if (!Standable(r, x, z, unit)) continue;
                    if (unit == LabUnit.Warden) r.SpawnWardenAt(x, z);
                    else r.SpawnAt(KindOf(unit), unit == LabUnit.EliteWalker, x, z);
                    Total++; made++; ByUnit[(int)unit]++;
                    break;
                }
            }
            if (made > 0) { HasLast = true; Unit = unit; }
            return made;
        }

        public void Clear(Raid r) { if (r != null) r.ClearEnemies(); }

        // On the map, a floor under it, the body not inside a wall, and a walkable nav node next to it.
        public static bool Standable(Raid r, float x, float z, LabUnit unit)
        {
            var g = r.District.Grid;
            float rad, h;
            if (unit == LabUnit.Warden) { rad = HlWarden.HitR; h = 2f * HlWarden.HitY; }
            else r.BodyOf(KindOf(unit), unit == LabUnit.EliteWalker, out rad, out h);
            if (x < rad + 1 || z < rad + 1 || x > g.W - rad - 1 || z > g.D - rad - 1) return false;
            float fy = r.FloorAt(x, z, rad, g.H);
            if (fy >= g.H - 2 || r.Blocked(x, z, fy, rad, Math.Min(h, g.H - fy - 1))) return false;
            int n = r.Nav.NodeAt(x, fy, z);
            return n >= 0 && r.Nav.Alive[n] && Math.Abs(r.Nav.NY[n] - fy) <= 3f;
        }
    }
}
