using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Dev and playtest switches (the Dev console, Hardlight/Dev). Deterministic fields on the Raid, off by default, and hashed
    // only while any is on, so a normal raid hashes exactly as before. Solo: only the Dev assembly sets them (Editor and development
    // builds), and a solo raid with a flag on is not replayable from an InputLog. Co-op: they ride the host's input (DevOps), so a
    // co-op raid with dev ops replays from its log like any other.
    public struct DevFlags
    {
        public bool God;           // no damage taken
        public bool NoClip;        // the mech moves through chunks and flies (FlyY -1..1 climbs)
        public bool Freeze;        // enemies do not act (a drop-in still lands)
        public bool InfHeat;       // heat stays at zero
        public bool InfBandwidth;  // the Netsight meter stays full
        public bool TruckGod;      // the Convoy truck takes no damage (clamps and the clock still run); GDD-D195 dev
        public bool InfAmmo;       // the plasma cutter never runs dry and the shoulder active has no cooldown
        public float FlyY;         // noclip climb input, set by the view each frame
        public bool Used;          // co-op: a host dev input landed in this raid (ApplyDevInput); sticks to the end, so no machine saves the result for real
        public bool Any => God || NoClip || Freeze || InfHeat || InfBandwidth || InfAmmo || TruckGod;
        public const float FlySpeed = 14f;

        public void Hash(ref StateHasher h)
        {
            h.U(0xDE7); h.B(God); h.B(NoClip); h.B(Freeze); h.B(InfHeat); h.B(InfBandwidth); h.B(InfAmmo);
            if (TruckGod) h.U(0xDE9);   // appended, only when on: every other dev hash is unchanged
            if (Used) h.U(0xDE8);      // only when set: a solo raid with switches hashes as it always did
        }
    }

    // The dev bytes a co-op host's input carries (PilotInput.DevFlags, DevOp, DevArg): the host's console sets them, the frame takes
    // them to every machine, and Raid.Step applies them on the same tick everywhere (ApplyDevInput). Solo never sets them.
    public static class DevOps
    {
        public const byte Set = 0x80;                                                          // DevFlags: the host's dev state is in this input
        public const byte God = 1, Freeze = 2, InfHeat = 4, InfBandwidth = 8, InfAmmo = 16, TruckGod = 32;    // DevFlags bits 0-4 (no noclip in co-op)
        public const byte None = 0, Wave = 1, KillAll = 2, Clear = 3, Spawn = 4, Crackdown = 5, Splice = 6;   // DevOp (Crackdown, GDD-D137: DevArg = the meter's points; Splice, GDD-D167: DevArg = a relay's index, or SpliceAll)
        public const byte Droids = 7;   // GDD-D278: DevArg DroidsFix fixes every broken droid; else a droid 10 m ahead of the host's aim (DevArg bit 0: Overclock, bit 1: broken)
        public const short DroidsFix = -1;
        public const float DroidAhead = 10f;
        public const short SpliceAll = -1;
        public const int MaxSpawn = 40;
        public const float SpawnAhead = 25f, BossAhead = 40f;

        public static byte FlagsOf(DevFlags f) => (byte)((f.God ? God : 0) | (f.Freeze ? Freeze : 0) | (f.InfHeat ? InfHeat : 0) | (f.InfBandwidth ? InfBandwidth : 0) | (f.InfAmmo ? InfAmmo : 0) | (f.TruckGod ? TruckGod : 0));

        // Spawn's DevArg: kind in bits 0-3, elite in bit 4, the count (1..40) in bits 5-10.
        public static short PackSpawn(EnemyKind kind, bool elite, int n) => (short)(((int)kind & 15) | (elite ? 16 : 0) | (Math.Max(1, Math.Min(MaxSpawn, n)) << 5));
        public static void UnpackSpawn(short arg, out EnemyKind kind, out bool elite, out int n)
        {
            kind = (EnemyKind)(arg & 15); elite = (arg & 16) != 0; n = Math.Max(1, Math.Min(MaxSpawn, (arg >> 5) & 63));
        }
    }

    // The minimal hooks the Dev layer needs (jump a wave, kill with credit, move a mech, refit). Solo: the console calls them between
    // ticks. Co-op: ApplyDevInput calls DevJumpWave, DevKillAll, ClearEnemies and SpawnAt inside Step, at the top of the tick (after
    // Tick++, before devPre and before any list is walked), on every machine alike.
    public sealed partial class Raid
    {
        public DevFlags Dev;

        void devPre()
        {
            foreach (var p in Mechs)
            {
                if (Dev.InfHeat) { p.Heat = 0; p.Over = 0; }
                if (Dev.InfAmmo) { p.AbilCd = 0; if (p.Stats.Heavy == HeavyKind.Plasma) { p.BeamE = Move.PlasmaCap; p.BeamLock = false; } }
            }
            if (Dev.InfBandwidth) foreach (var p in Mechs) p.Bw.Value = HlTune.BandwidthMax;
        }

        // Co-op dev: the host's input (slot 0) set its dev state. Called by Step on the tick the frame lands, on every machine alike.
        // The flags become the raid's (noclip stays off); the op runs on the host's mech: Wave N, KillAll, Clear (arg 1 = the queue too),
        // Spawn (a row 25 m ahead of the host's aim, a boss 40 m), as the solo console does it.
        public void ApplyDevInput(PilotInput p)
        {
            byte f = p.DevFlags;
            Dev.God = (f & DevOps.God) != 0; Dev.Freeze = (f & DevOps.Freeze) != 0; Dev.InfHeat = (f & DevOps.InfHeat) != 0;
            Dev.InfBandwidth = (f & DevOps.InfBandwidth) != 0; Dev.InfAmmo = (f & DevOps.InfAmmo) != 0; Dev.TruckGod = (f & DevOps.TruckGod) != 0; Dev.NoClip = false; Dev.FlyY = 0;
            Dev.Used = true;
            if (Mechs.Count == 0) return;
            switch (p.DevOp)
            {
                case DevOps.Wave: DevJumpWave(Math.Max(1, Math.Min(Rules.Waves.Length + 1, (int)p.DevArg))); break;
                case DevOps.KillAll: DevKillAll(); break;
                case DevOps.Crackdown: DevCrackdown(p.DevArg); break;
                case DevOps.Splice: DevSplice(p.DevArg); break;
                case DevOps.Droids:
                    if (p.DevArg < 0) DevFixDroids();
                    else { var m = Mechs[0]; Forward(m.Aim, out float fx, out float fz); DevSpawnDroid((p.DevArg & 1) != 0 ? PodType.Overclock : PodType.Repair, (p.DevArg & 2) != 0, m.X + fx * DevOps.DroidAhead, m.Z + fz * DevOps.DroidAhead, m.Y); }
                    break;
                case DevOps.Clear: ClearEnemies(); if (p.DevArg == 1) { Queue.Clear(); Held.Clear(); LullT = 0; } break;
                case DevOps.Spawn:
                    {
                        DevOps.UnpackSpawn(p.DevArg, out var kind, out bool elite, out int n);
                        if (!Enum.IsDefined(typeof(EnemyKind), kind) || kind == EnemyKind.Part) break;   // a Part lives only on its Warden
                        var m = Mechs[0]; float ahead = kind == EnemyKind.Boss ? DevOps.BossAhead : DevOps.SpawnAhead;
                        Forward(m.Aim, out float fx, out float fz);
                        float x = m.X + fx * ahead, z = m.Z + fz * ahead;
                        for (int k = 0; k < n; k++) { float off = (k - (n - 1) / 2f) * 3.5f; SpawnAt(kind, elite, x + fz * off, z - fx * off); }   // a row across the line of sight
                        break;
                    }
            }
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

        /// <summary>GDD-D167 dev: splice relay i (DevOps.SpliceAll or any negative: every relay) as the sim's own splice does it (credited to no pilot), until the
        /// terminal's activation (the rule is inert after it). Returns how many it spliced.</summary>
        public int DevSplice(int i)
        {
            if (Phase != ExtractPhase.Waves && Phase != ExtractPhase.Approach) return 0;
            int n = 0;
            foreach (var r in Relays) if ((i < 0 || r.Index == i) && !r.Spliced) { splice(r, -1); n++; }
            return n;
        }

        // Jump to wave n: the living wave is cleared with no credit, the queue and pods reset, and wave n begins now. GDD-D228: in an Uplink raid
        // with splice responses n is a stage (1 the drop: the stream only; 2 to 4 that stage's response roster lands at once; 5 the boss stage).
        public void DevJumpWave(int n)
        {
            if (Spec.Kind == RaidKind.Liberation) { DevLibJump(n); return; }   // GDD-D208: a Liberation's own jump (RaidLiberation)
            n = Math.Max(1, Math.Min(Rules.Waves.Length, n));   // GDD-D102: no wave past the last
            Enemies.Clear(); Orbs.Clear(); Queue.Clear(); Held.Clear(); LullT = 0; Shells.Clear(); WardenShells.Clear();
            Choosing = false; Done = false;
            resetExtract(n);
            clearPods();
            if (Responses) { UplinkStage = n; streamDevReset(n); if (n > 1) beginWave(n); }
            else beginWave(n);
            relaysDevReset();   // GDD-D167 (AH-10): the relays post their guards again when a mech comes near
        }

        /// <summary>Tests and the console: one living enemy dies as a normal kill (credit to its LastBy).</summary>
        public void DevKill(Enemy e) { if (e != null && e.Alive) killBot(e); }

        // Every living enemy dies with kill credit to mech 0 (scrap, Bandwidth and stats as a normal kill).
        public int DevKillAll()
        {
            int n = 0;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                e.LastBy = 0; e.LastKind = HitKind.Light; e.LastGrade = Grade.None; killBot(e); n++;
            }
            relaysDevReset();   // GDD-D167 (AH-10)
            return n;
        }

        // Puts a mech at x, z on the highest floor under fromY (default 40 m), standing still. Rebuilds the enemy flow field.
        public void DevTeleport(Mech p, float x, float z, float? y = null)
        {
            var g = District.Grid;
            p.X = Math.Max(1f, Math.Min(g.W - 1f, x)); p.Z = Math.Max(1f, Math.Min(g.D - 1f, z));
            p.Y = y ?? FloorAt(p.X, p.Z, Move.MechRadius, 40);
            p.Vx = p.Vz = p.Vy = 0; p.Grounded = true; p.LedgeReady = true; p.LedgeCd = 0; p.DashT = 0; p.Running = p.RunOn = false; p.JetT = 0; p.ShoveT = 0; winchDrop(p, 4); p.WinchGrace = 0;   // GDD-D168 (EX-3)
            RefreshFlow();
        }

        // Swaps a mech's loadout in a live raid; armour keeps its fraction. Stats derive under the raid's part overrides (Move.Parts, Sandbox 8c): this is
        // where a Live push of a part knob lands (LabSession.PushLive re-derives every mech through here).
        public void DevSetLoadout(Mech p, Loadout l)
        {
            float frac = p.MaxArmor > 0 ? p.Armor / p.MaxArmor : 1f;
            p.Loadout = l; p.Stats = l.Derive(Rules, Move.Parts); p.MaxArmor = p.Stats.MaxArmor; p.Bw.Gain = p.Stats.Uplink ? NetsightRules.UplinkGain : 1f; p.Armor = Math.Max(1f, p.MaxArmor * frac);
            p.BeamE = -1; p.BeamLock = false; p.Beaming = false; p.AbilCd = 0;
        }
    }
}
