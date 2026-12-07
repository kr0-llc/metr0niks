using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D278 (kr0 2026-12-07, ported from SailOut's maintenance droids). The numbers live here; tune them here.
    public static class DroidTune
    {
        public const float FixTime = 2f;         // seconds of E that fix a broken droid (kept on a let-go, as a relay's splice)
        public const float Reach = 7f;           // a pilot within this of the droid in plan ...
        public const float ReachDy = 4f;         // ... its feet within this of the droid's floor, with a clear line from its chest or head to the droid
        public const float UseHold = 0.25f;      // seconds of E that use a working droid (kept on a let-go, so taps add up; no press edge in the sim)
        public const float RiseTime = 1f;        // a fixed droid rises this long before it can be used or stolen
        public const float WorkTime = 1f;        // a used droid flies to its pilot and works this long, then applies the effect
        public const float Hover = 3f;           // a working droid hovers this high over its spot (the use line's end)
        public const float BodyY = 1f;           // a broken droid's body on the floor (the fix line's end)
        public const float StealReach = HlTune.PodTake;   // an unarmoured thief within this (an armoured one within its radius), as a pod
        public const float SeekR = 60f;          // a hurt drone goes for a working droid within this in plan (the pod rule, capped: a droid is fixed, a pod lands by the fight)
    }

    public enum DroidState : byte { Broken, Working, Bound, Spent }

    /// <summary>A field repair droid (GDD-D278). Views poll it; only the sim writes it.</summary>
    public sealed class Droid
    {
        public int Index { get; internal set; }                 // its index in Raid.Droids (the map's ext.droids row; dev droids after)
        public int Mark { get; internal set; } = -1;            // its index in Level.Marks (-1: a dev droid)
        public PodType Type { get; internal set; }              // Repair (green, Field repair) or Overclock (orange)
        public float X { get; internal set; }
        public float Floor { get; internal set; }
        public float Z { get; internal set; }                   // its spot: centre in plan and the floor it stands on (sim units, the feet height)
        public float HoverY => Floor + DroidTune.Hover;         // a working droid's body
        public bool StartedBroken { get; internal set; }
        public DroidState State { get; internal set; }
        public int HoldTicks { get; internal set; }             // the kept fix progress (Broken) or use progress (Working), ticks
        public int HoldBy { get; internal set; } = -1;          // the pilot holding E on it now (-1 none)
        public int FixedTick { get; internal set; } = -1;       // the tick its fix finished (it rises for DroidTune.RiseTime)
        public int FixedBy { get; internal set; } = -1;
        public int BoundTo { get; internal set; } = -1;         // the pilot it flies to and works on (State Bound)
        public int BoundTick { get; internal set; } = -1;       // the tick it was used; it applies at BoundTick + WorkTime
        public int UsedBy { get; internal set; } = -1;          // the pilot that got its effect (-1 none)
        public int StolenBy { get; internal set; } = -1;        // the enemy id that took it (-1 none)
        public int SpentTick { get; internal set; } = -1;
        internal uint Refused;                                   // view only (an event's once-per-approach gate, not hashed): bit i, pilot i was told it waits
        /// <summary>The kept progress, 0..1: of FixTime while broken, of UseHold while working; 0 otherwise.</summary>
        public float Hold => State == DroidState.Broken ? Math.Min(1f, HoldTicks / (float)Raid.DroidFixTicks)
                           : State == DroidState.Working ? Math.Min(1f, HoldTicks / (float)Raid.DroidUseTicks) : 0f;
    }

    public sealed partial class Enemy
    {
        /// <summary>GDD-D278: the working droid a drone is going for (-1 none). Hashed (HashDroids) once any droid is touched.</summary>
        public int DroidId = -1;
    }

    // GDD-D278: field repair droids. A map's Droid marks (ext.droids, MapDroids) are its droids, in every mission on that map; none on a map
    // without them (First Light). Broken: a living pilot in reach holds E 2 s (kept on a let-go, one holder, a downed pilot cannot; HoldPick's
    // HoldDroid under the nearest-to-aim rule with relays, vaults, the box and the terminal); it rises (RiseTime) and is working. Working: a
    // 0.25 s hold of E uses it (a repair droid is skipped by the pick while the pilot's armour is full: DroidRefused, once per approach); it is
    // bound to that pilot, flies to it and applies the pod's effect (applyBoost) after WorkTime; a downed pilot before that spends it with no
    // effect. Steals: a working, risen, unbound droid is taken as a pod is (takesPods: drones, walkers, Elites, Bulwarks, the Juggernaut; never a
    // sniper, a tick, the Warden, a shut-off or dropping unit), a drone only the one it goes for (droidFor: below half health, within SeekR);
    // the thief gets the pod's enemy effect (applyBoostEnemy). Each droid is used once a mission. No Rng draw; nothing is hashed until a droid
    // is held, fixed, bound, sought, stolen or spawned by the dev console, so a raid that never nears one plays and hashes as before.
    public sealed partial class Raid
    {
        List<Droid> droids;
        bool droidsTouched;

        internal static int DroidFixTicks => (int)Math.Round(DroidTune.FixTime * FixedClock.Hz);
        internal static int DroidUseTicks => (int)Math.Round(DroidTune.UseHold * FixedClock.Hz);
        internal static int DroidRiseTicks => (int)Math.Round(DroidTune.RiseTime * FixedClock.Hz);
        internal static int DroidWorkTicks => (int)Math.Round(DroidTune.WorkTime * FixedClock.Hz);

        /// <summary>This raid's field repair droids (empty on a map without them). Read-only for views.</summary>
        public IReadOnlyList<Droid> Droids { get { initDroids(); return droids; } }

        /// <summary>A fixed droid still rising (it cannot be used or stolen yet).</summary>
        public bool DroidRising(Droid d) => d.State == DroidState.Working && d.FixedTick >= 0 && Tick < d.FixedTick + DroidRiseTicks;
        /// <summary>A working droid a pilot may use and an enemy may steal: risen and not bound.</summary>
        public bool DroidReady(Droid d) => d.State == DroidState.Working && !DroidRising(d);
        /// <summary>GDD-D278 (4): a repair droid waits for a pilot at full armour (as GDD-D270's pod).</summary>
        public bool DroidWaits(Droid d, Mech q) => d.Type == PodType.Repair && q.Armor >= q.MaxArmor;
        /// <summary>0..1 of the work from the use to the apply (a bound droid), else 0.</summary>
        public float DroidWork(Droid d) => d.State == DroidState.Bound ? Math.Min(1f, (Tick - d.BoundTick) / (float)DroidWorkTicks) : 0f;

        void initDroids()
        {
            if (droids != null) return;
            droids = new List<Droid>();
            var marks = Level.Marks;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (m.Kind != MarkKind.Droid) continue;
                bool broken = m.Holds != null && m.Holds.Length > 1 && m.Holds[1] != 0;
                var type = m.Holds != null && m.Holds.Length > 0 && m.Holds[0] == Gen.Maps.MapDroids.Overclock ? PodType.Overclock : PodType.Repair;
                droids.Add(new Droid { Index = droids.Count, Mark = i, Type = type, X = m.X + 0.5f, Floor = m.Y + 1, Z = m.Z + 0.5f, StartedBroken = broken, State = broken ? DroidState.Broken : DroidState.Working });
            }
        }

        // ---- the reach rule (one predicate for the pick, the holds and the refusal)

        /// <summary>Feet at (x, y, z) reach droid d: within Reach in plan, within ReachDy of its floor, a clear line from the chest or head to its
        /// body (1 m up while broken, its hover point while working).</summary>
        internal bool droidReach(Droid d, float x, float y, float z)
        {
            if (!(Dist2(x, z, d.X, d.Z) <= DroidTune.Reach * DroidTune.Reach) || !(Math.Abs(y - d.Floor) <= DroidTune.ReachDy)) return false;   // written so a NaN body is out of reach
            return HoldLine(x, y, z, d.X, d.State == DroidState.Broken ? d.Floor + DroidTune.BodyY : d.HoverY, d.Z);
        }

        /// <summary>A living mech in reach of droid d.</summary>
        public bool InDroidReach(Mech q, Droid d) => !q.Dead && droidReach(d, q.X, q.Y, q.Z);

        /// <summary>HoldPick's droid candidates for mech q: a broken droid, or a ready one (a repair droid only while q's armour is not full).</summary>
        internal bool droidPickable(Droid d, Mech q)
        {
            if (d.State == DroidState.Broken) return true;
            return DroidReady(d) && !DroidWaits(d, q);
        }

        // ---- once a tick (Step, right after the pods)

        void updateDroids(PilotInput[] inputs)
        {
            initDroids();
            if (droids.Count == 0) return;
            foreach (var d in droids)
            {
                switch (d.State)
                {
                    case DroidState.Broken:
                        holdDroid(d, inputs);
                        if (d.HoldTicks >= DroidFixTicks) fixDroid(d, d.HoldBy);
                        break;
                    case DroidState.Working:
                        if (DroidRising(d)) break;
                        holdDroid(d, inputs);
                        if (d.HoldTicks >= DroidUseTicks && !DroidWaits(d, Mechs[d.HoldBy])) bindDroid(d, d.HoldBy);   // armour re-checked at completion: filled mid-hold, it refuses as the pick does
                        break;
                    case DroidState.Bound:
                    {
                        var q = d.BoundTo >= 0 && d.BoundTo < Mechs.Count ? Mechs[d.BoundTo] : null;
                        if (q == null || q.Dead) { spendDroid(d, q); break; }   // GDD-D278 (4): downed before the apply: spent, no effect
                        if (Tick >= d.BoundTick + DroidWorkTicks)
                        {
                            applyBoost(d.Type, q);
                            d.UsedBy = q.Idx; d.State = DroidState.Spent; d.SpentTick = Tick;
                        }
                        break;
                    }
                }
            }
            refuseDroids(inputs);
            stealDroids();
        }

        // The relay's hold: the holder keeps it while its E stays on this droid; else the first pilot whose E is on it takes it (two never stack).
        void holdDroid(Droid d, PilotInput[] inputs)
        {
            if (d.HoldBy >= 0 && holdIs(d.HoldBy, inputs, HoldDroid, d.Index)) { d.HoldTicks++; return; }
            d.HoldBy = -1;
            for (int i = 0; i < Mechs.Count; i++)
                if (holdIs(i, inputs, HoldDroid, d.Index)) { d.HoldBy = i; d.HoldTicks++; droidsTouched = true; break; }
        }

        void fixDroid(Droid d, int by)
        {
            d.State = DroidState.Working; d.FixedTick = Tick; d.FixedBy = by; d.HoldTicks = 0; d.HoldBy = -1; droidsTouched = true;
            Emit(HlEv.DroidFixed, d.Index, by, d.X, d.Floor, d.Z, (int)d.Type);
        }

        void bindDroid(Droid d, int by)
        {
            d.State = DroidState.Bound; d.BoundTo = by; d.BoundTick = Tick; d.HoldTicks = 0; d.HoldBy = -1; droidsTouched = true;
            foreach (var e in Enemies) if (e.DroidId == d.Index) e.DroidId = -1;
            Emit(HlEv.DroidUsed, d.Index, by, d.X, d.Floor, d.Z, (int)d.Type);
        }

        void spendDroid(Droid d, Mech q)
        {
            d.State = DroidState.Spent; d.SpentTick = Tick; droidsTouched = true;
            Emit(HlEv.DroidSpent, d.Index, q != null ? q.Idx : d.BoundTo, q != null ? q.X : d.X, q != null ? q.Y : d.Floor, q != null ? q.Z : d.Z);
        }

        // GDD-D278 (4): a pilot at full armour holding E at a ready repair droid in reach is told once that it waits; told again only after it
        // leaves the reach, lets its armour drop or the droid changes state. The gate is view only (an event), never a rule.
        void refuseDroids(PilotInput[] inputs)
        {
            for (int i = 0; i < Mechs.Count && i < 32; i++)
            {
                var q = Mechs[i]; uint bit = 1u << i;
                bool using_ = inputs != null && i < inputs.Length && inputs[i].Using;
                foreach (var d in droids)
                {
                    bool told = (d.Refused & bit) != 0;
                    if (!told && !using_) continue;   // the reach is only asked of a pilot holding E, or one already told (to clear it)
                    bool waits = DroidReady(d) && DroidWaits(d, q) && InDroidReach(q, d);
                    if (!waits) { d.Refused &= ~bit; continue; }
                    if (told) continue;
                    d.Refused |= bit;
                    Emit(HlEv.DroidRefused, d.Index, i, d.X, d.Floor, d.Z);
                }
            }
        }

        // GDD-D278 (5): a ready droid is stolen as a pod is taken (the pod's reach, a drone only the droid it goes for).
        void stealDroids()
        {
            foreach (var d in droids)
            {
                if (!DroidReady(d)) continue;
                foreach (var e in Enemies)
                {
                    if (!takesPods(e)) continue;
                    if (e.Kind == EnemyKind.Drone && e.DroidId != d.Index) continue;
                    float reach = e.Armored ? e.R : DroidTune.StealReach;
                    float dy = e.Kind == EnemyKind.Drone ? e.Y - HlTune.DroneHover - d.Floor : e.Y - d.Floor;
                    if (Math.Abs(dy) > 6 || Dist2(e.X, e.Z, d.X, d.Z) > reach * reach) continue;
                    applyBoostEnemy(d.Type, e);
                    e.DroidId = -1;
                    d.State = DroidState.Spent; d.SpentTick = Tick; d.StolenBy = e.Id; d.HoldBy = -1; droidsTouched = true;
                    Emit(HlEv.DroidStolen, d.Index, -1 - e.Id, d.X, d.Floor, d.Z, (int)d.Type);
                    break;
                }
            }
        }

        /// <summary>GDD-D278 (5): a drone's droid by the pod rule: below half health (or, when PodGrabNear is on, nearer to it than any mech), the
        /// nearest ready droid within SeekR. RaidEnemies asks only when the drone wants no pod.</summary>
        internal Droid droidFor(Enemy e)
        {
            if (e.Kind != EnemyKind.Drone) return null;
            initDroids();
            if (droids.Count == 0) return null;
            Droid best = null; float bd = DroidTune.SeekR * DroidTune.SeekR;
            bool hurt = e.Hp < e.MaxHp * HlTune.PodSeekHp;
            foreach (var d in droids)
            {
                if (!DroidReady(d)) continue;
                float dd = Dist2(e.X, e.Z, d.X, d.Z);
                bool want = hurt;
                if (!want && dd < HlTune.PodGrabNear * HlTune.PodGrabNear) { var q = nearestPlayer(d.X, d.Z); want = q == null || dd < Dist2(q.X, q.Z, d.X, d.Z); }
                if (want && dd < bd) { bd = dd; best = d; }
            }
            return best;
        }

        /// <summary>Sets the droid drone e goes for (null: none); a change touches the droids (hashed from then on).</summary>
        internal void seekDroid(Enemy e, Droid d)
        {
            int id = d != null ? d.Index : -1;
            if (e.DroidId == id) return;
            e.DroidId = id; droidsTouched = true;
        }

        // ---- dev

        /// <summary>Dev and test hook: fixes every broken droid now (credited to no pilot). Returns how many.</summary>
        public int DevFixDroids()
        {
            initDroids(); int n = 0;
            foreach (var d in droids) if (d.State == DroidState.Broken) { fixDroid(d, -1); n++; }
            return n;
        }

        /// <summary>Dev and test hook: a droid at (x, z) on the highest floor a step over fromY. Returns it.</summary>
        public Droid DevSpawnDroid(PodType type, bool broken, float x, float z, float fromY)
        {
            initDroids();
            var d = new Droid { Index = droids.Count, Type = type, X = x, Floor = FloorAt(x, z, 0.5f, fromY), Z = z, StartedBroken = broken, State = broken ? DroidState.Broken : DroidState.Working };
            droids.Add(d); droidsTouched = true;
            return d;
        }

        void HashDroids(ref StateHasher h)
        {
            if (!droidsTouched) return;   // GDD-D278: a raid that never nears a droid hashes as before
            h.U(0xD401DUL); h.U((ulong)droids.Count);
            foreach (var d in droids)
            {
                h.F(d.X); h.F(d.Floor); h.F(d.Z); h.U((ulong)d.Type); h.U((ulong)d.State); h.U((ulong)d.HoldTicks); h.U((ulong)(d.HoldBy + 1));
                h.U((ulong)(d.FixedTick + 1)); h.U((ulong)(d.BoundTo + 1)); h.U((ulong)(d.BoundTick + 1)); h.U((ulong)(d.UsedBy + 1)); h.U((ulong)(d.StolenBy + 1));
            }
            foreach (var e in Enemies) if (e.DroidId >= 0) { h.U((ulong)e.Id); h.U((ulong)(e.DroidId + 1)); }
        }
    }
}
