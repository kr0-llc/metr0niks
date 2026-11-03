using System;
using Hardlight.Sim;

namespace Hardlight.Lab
{
    // The spawn tool. Drops enemies in with Raid.SpawnAt (the same drop-in as a wave) at standable points, and clears them with
    // Raid.ClearEnemies. Engine-free so it can be tested. Spawned and cleared enemies are not in the InputLog: a spawned raid cannot replay.
    public sealed class LabSpawner
    {
        public enum Where { Ahead, AimPoint }

        public EnemyKind Kind = EnemyKind.Walker; public bool Elite; public int Count = 3;
        public float Distance = 45f;                       // ahead of the mech along its aim, 30 to 60 m
        public Where Place = Where.Ahead;
        public int Total, Drones, Walkers, Elites;         // spawned into the current raid (reset when the lab rebuilds it)

        public void ResetCount() { Total = Drones = Walkers = Elites = 0; }

        // Spawn Count enemies. Only in a live raid. Returns how many found a standable point (a point inside a wall is skipped).
        public int Spawn(Raid r)
        {
            if (r == null || r.State != RaidState.Playing) return 0;
            var m = r.Mechs[0];
            bool elite = Elite && Kind == EnemyKind.Walker;
            int made = 0;
            for (int i = 0; i < Count; i++)
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float x, z;
                    if (Place == Where.Ahead)
                    {
                        float arc = Count == 1 ? 0f : -45f + 90f * i / (Count - 1);                 // spread across 90 degrees ahead
                        float jitter = ((attempt + 1) / 2) * 8f * (attempt % 2 == 0 ? 1f : -1f);   // 0, -8, +8, -16 ... degrees
                        float a = m.Aim + (arc + jitter) * (float)Math.PI / 180f;
                        float d = Distance + (attempt % 3) * 5f;
                        x = m.X + (float)Math.Sin(a) * d; z = m.Z + (float)Math.Cos(a) * d;
                    }
                    else
                    {
                        float a = i * 2f * (float)Math.PI / Math.Max(1, Count) + attempt * 0.5f;
                        float d = Count == 1 ? 0f : 6f + (attempt % 3) * 3f;                         // a small ring round where the mech aims
                        x = m.AimX + (float)Math.Sin(a) * d; z = m.AimZ + (float)Math.Cos(a) * d;
                    }
                    if (!Standable(r, x, z, Kind, elite)) continue;
                    r.SpawnAt(Kind, elite, x, z);
                    Total++; made++;
                    if (Kind == EnemyKind.Drone) Drones++; else Walkers++;
                    if (elite) Elites++;
                    break;
                }
            }
            return made;
        }

        public void Clear(Raid r) { if (r != null) r.ClearEnemies(); }

        // On the map, a floor under it, the body not inside a wall, and a walkable nav node next to it.
        public static bool Standable(Raid r, float x, float z, EnemyKind kind, bool elite)
        {
            var g = r.District.Grid;
            if (x < 2 || z < 2 || x > g.W - 2 || z > g.D - 2) return false;
            float rad = kind == EnemyKind.Drone ? HlTune.DroneRadius : HlTune.WalkerRadius * (elite ? HlTune.EliteSize : 1f);
            float h = kind == EnemyKind.Drone ? 2f : HlTune.WalkerHeight * (elite ? HlTune.EliteSize : 1f);
            float fy = r.FloorAt(x, z, rad, g.H);
            if (fy >= g.H - 2 || r.Blocked(x, z, fy, rad, h)) return false;
            int n = r.Nav.NodeAt(x, fy, z);
            return n >= 0 && r.Nav.Alive[n] && Math.Abs(r.Nav.NY[n] - fy) <= 3f;
        }
    }
}
