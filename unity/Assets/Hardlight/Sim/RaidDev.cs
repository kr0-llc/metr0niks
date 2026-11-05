using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Dev and playtest switches (the Dev console, Hardlight/Dev). Deterministic fields on the Raid, off by default, and hashed
    // only while any is on, so a normal raid hashes exactly as before. Only the Dev assembly sets them, and it exists in the Editor
    // and development builds only and refuses them in a networked session. A raid with a flag on is not replayable from an InputLog.
    public struct DevFlags
    {
        public bool God;           // no damage taken
        public bool NoClip;        // the mech moves through chunks and flies (FlyY -1..1 climbs)
        public bool Freeze;        // enemies do not act (a drop-in still lands)
        public bool InfHeat;       // heat stays at zero
        public bool InfBandwidth;  // the Netsight meter stays full
        public bool InfAmmo;       // the plasma cutter never runs dry and the shoulder active has no cooldown
        public float FlyY;         // noclip climb input, set by the view each frame
        public bool Any => God || NoClip || Freeze || InfHeat || InfBandwidth || InfAmmo;
        public const float FlySpeed = 14f;

        public void Hash(ref StateHasher h)
        {
            h.U(0xDE7); h.B(God); h.B(NoClip); h.B(Freeze); h.B(InfHeat); h.B(InfBandwidth); h.B(InfAmmo);
        }
    }

    // The minimal hooks the Dev layer needs (jump a wave, kill with credit, move a mech, refit). Called between ticks only.
    public sealed partial class Raid
    {
        public DevFlags Dev;

        void devPre()
        {
            foreach (var p in Mechs)
            {
                if (Dev.InfHeat) { p.Heat = 0; p.Over = 0; }
                if (Dev.InfAmmo) { p.AbilCd = 0; if (p.Stats.Heavy == HeavyKind.Plasma) { p.BeamE = HlTune.PlasmaCap; p.BeamLock = false; } }
            }
            if (Dev.InfBandwidth) foreach (var p in Mechs) p.Bw.Value = HlTune.BandwidthMax;
        }

        // Noclip: the velocity the caller computed moves the mech straight through chunks; FlyY climbs. Stays inside the map.
        int devFly(Mech p, float dt)
        {
            var g = District.Grid;
            p.X = Math.Max(1f, Math.Min(g.W - 1f, p.X + p.Vx * dt));
            p.Z = Math.Max(1f, Math.Min(g.D - 1f, p.Z + p.Vz * dt));
            p.Y = Math.Max(0f, Math.Min(g.H + 60f, p.Y + Dev.FlyY * DevFlags.FlySpeed * dt));
            p.Vy = 0; p.Grounded = false; p.JetT = 0;
            return 0;
        }

        // Jump to wave n: the living wave is cleared with no credit, the queue and pods reset, and wave n begins now.
        public void DevJumpWave(int n)
        {
            n = Math.Max(1, n);
            Enemies.Clear(); Orbs.Clear(); Queue.Clear(); Shells.Clear();
            Choosing = false; Done = false; Overtime = n > Rules.Waves.Length;
            clearPods();
            beginWave(n);
        }

        // Every living enemy dies with kill credit to mech 0 (scrap, Bandwidth and stats as a normal kill).
        public int DevKillAll()
        {
            int n = 0;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                e.LastBy = 0; e.LastKind = HitKind.Light; e.LastGrade = Grade.None; killBot(e); n++;
            }
            return n;
        }

        // Puts a mech at x, z on the highest floor under fromY (default 40 m), standing still. Rebuilds the enemy flow field.
        public void DevTeleport(Mech p, float x, float z, float? y = null)
        {
            var g = District.Grid;
            p.X = Math.Max(1f, Math.Min(g.W - 1f, x)); p.Z = Math.Max(1f, Math.Min(g.D - 1f, z));
            p.Y = y ?? FloorAt(p.X, p.Z, HlTune.MechRadius, 40);
            p.Vx = p.Vz = p.Vy = 0; p.Grounded = true; p.DashT = 0; p.JetT = 0; p.ShoveT = 0;
            RefreshFlow();
        }

        // Swaps a mech's loadout in a live raid; armour keeps its fraction.
        public void DevSetLoadout(Mech p, Loadout l)
        {
            float frac = p.MaxArmor > 0 ? p.Armor / p.MaxArmor : 1f;
            p.Loadout = l; p.Stats = l.Derive(Rules); p.MaxArmor = p.Stats.MaxArmor; p.Armor = Math.Max(1f, p.MaxArmor * frac);
            p.BeamE = -1; p.BeamLock = false; p.Beaming = false; p.AbilCd = 0;
        }
    }
}
