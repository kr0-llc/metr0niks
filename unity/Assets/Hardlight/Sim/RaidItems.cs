using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Pack A (plan A2): the rail rifle (Arm-R light gun), the plasma cutter (Arm-L heavy, a held beam on an energy meter), the mag-winch (Arm-L heavy, on the ATB ring), the siege mortar and
    // Cryo flash-vent (the shoulder's Q), the Nanite core, and the Elite's salvage crate. The Reactor Mk2 is only stats (power
    // shortens the ATB fill: Core). Numbers: HlTune "Pack A items". No new RNG draw outside the plasma's spread, so a raid
    // without these parts plays and hashes exactly as before.
    public sealed partial class Raid
    {
        // ---- per tick: the shoulder active's cooldown and press, the Nanite core

        void updateItems(Mech p, float dt, bool abilityPressed)
        {
            var st = p.Stats;
            if (p.AbilCd > 0) { p.AbilCd -= dt; if (p.AbilCd <= 0) { p.AbilCd = 0; Emit(HlEv.AbilityReady, p.Idx); } }
            if (abilityPressed && st.Active != ActiveKind.None) castActive(p);
            if (st.Nanite) updateNanite(p, dt);
        }

        // ---- plasma cutter (heavy arm, hold RMB): a short hitscan beam, 14 hits a second, on an energy meter. PlasmaCap seconds from full,
        // then it locks out until the meter has refilled at PlasmaRecharge seconds a second. It ignores walker armour and does 4x the
        // minigun's structure damage a hit. No ATB ring while it is fitted; the Arm-R gun is untouched.

        public static float BeamFrac(Mech p) => p.BeamE < 0 ? 1f : Math.Min(1f, p.BeamE / HlTune.PlasmaCap);

        void updateBeam(Mech p, float dt, bool press, bool held)
        {
            if (p.BeamE < 0) p.BeamE = HlTune.PlasmaCap;
            p.Cue -= dt; p.BeamCool -= dt;
            if (held && p.Over <= 0 && !p.BeamLock && p.BeamE > 0)
            {
                if (!p.Beaming) { p.Beaming = true; Emit(HlEv.BeamOn, p.Idx, 0, p.X, p.Y, p.Z, p.BeamE); shakeTicks(p, 1, Grade.None); }   // lighting the beam smashes the ticks riding the mech
                p.BeamE = Math.Max(0, p.BeamE - dt);
                if (p.BeamCool <= 0) { firePlasma(p); p.BeamCool = Math.Max(p.BeamCool, -dt) + 1f / HlTune.PlasmaRate; }
                if (p.BeamE <= 0) { p.BeamLock = true; p.Beaming = false; Emit(HlEv.BeamOff, p.Idx, 1, p.X, p.Y, p.Z, 0); }
                return;
            }
            if (p.Beaming) { p.Beaming = false; Emit(HlEv.BeamOff, p.Idx, 0, p.X, p.Y, p.Z, p.BeamE); }
            else if (press && (p.BeamLock || p.Over > 0) && p.Cue <= 0) { p.Cue = .6f; Emit(HlEv.HeavyDenied, p.Idx); }
            if (p.BeamE < HlTune.PlasmaCap)
            {
                p.BeamE = Math.Min(HlTune.PlasmaCap, p.BeamE + HlTune.PlasmaRecharge * dt);
                if (p.BeamLock && p.BeamE >= HlTune.PlasmaCap) { p.BeamLock = false; Emit(HlEv.BeamReady, p.Idx); }
            }
        }

        // The nozzle: on the heavy arm, the side the bunker-buster fires from.
        public static void HeavyMuzzle(Mech p, out float x, out float y, out float z, HlMoveTune t = null)
        {
            Forward(p.Aim, out float fx, out float fz);
            t = t ?? HlMoveTune.Default; float s = t.MechScale;
            x = p.X + fx * 4f * s + fz * 2.8f * s; z = p.Z + fz * 4f * s - fx * 2.8f * s; y = p.Y + t.EyeHeight - 1.2f * s;
        }

        void firePlasma(Mech p)
        {
            HeavyMuzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            if (pointBlank(p)) shootTicks(p);
            float sp = HlTune.PlasmaSpread;
            float ux = dx / d + (Rng.Float() - .5f) * sp, uy = dy / d + (Rng.Float() - .5f) * sp * .5f, uz = dz / d + (Rng.Float() - .5f) * sp;
            float ul = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz); ux /= ul; uy /= ul; uz /= ul;
            float best = Move.PlasmaRange; Enemy hit = null;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }
            }
            int kind = 0;
            if (District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best)
            {
                best = wd; hit = null; kind = 2;
                District.Damage(hx, hy, hz, HlTune.PlasmaStruct, p.Idx);
            }
            // a light hit scales with the Arm-R gun's Mk; the cutter is a heavy, so swap that for its own Mk
            if (hit != null) { kind = 1; hitEnemy(hit, HlTune.PlasmaDmg * p.Stats.HeavyUp / p.Stats.GunUp, p.Idx, HitKind.Light, Grade.None, true); }
            Emit(HlEv.Shot, p.Idx, kind, tx, ty, tz, 2, Grade.None, tx + ux * best, ty + uy * best, tz + uz * best);
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, best);   // GDD-D135
            addHeat(p, HlTune.PlasmaHeat);
        }

        // ---- rail rifle: one slug along the aim, through every enemy in line and up to three voxels; full damage to walkers.
        // Each voxel puts RailStructVoxel into its chunk, one chunk taking at most RailStructCap from a slug.

        readonly int[] railIds = new int[3]; readonly float[] railSums = new float[3];   // cleared at the top of each shot
        readonly HashSet<int> blastDone = new HashSet<int>();                              // cleared before each blast; the blasts never nest

        void fireRail(Mech p)
        {
            Muzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            if (pointBlank(p)) shootTicks(p);
            float ux = dx / d, uy = dy / d, uz = dz / d;
            float end = Move.RailRange, travelled = 0;
            var ids = railIds; var sums = railSums; Array.Clear(ids, 0, 3); Array.Clear(sums, 0, 3);
            int voxels = 0;
            while (voxels < (int)HlTune.RailVoxels)
            {
                float ox = tx + ux * travelled, oy = ty + uy * travelled, oz = tz + uz * travelled;
                if (!District.Ray(ox, oy, oz, ux, uy, uz, end - travelled, out int hx, out int hy, out int hz, out float wd)) break;
                var c = District.ChunkAtCell(hx, hy, hz);
                if (c != null && c.Kind != ChunkKind.Ground)
                {
                    int slot = -1;
                    for (int k = 0; k < voxels; k++) if (ids[k] == c.Id) slot = k;
                    if (slot < 0) { slot = voxels; ids[slot] = c.Id; }
                    float amount = Math.Min(HlTune.RailStructVoxel, HlTune.RailStructCap - sums[slot]);
                    if (amount > 0) { sums[slot] += amount; District.Damage(hx, hy, hz, amount, p.Idx); }
                }
                else if (c != null) { voxels = (int)HlTune.RailVoxels; end = travelled + wd + 0.5f; break; }   // the ground stops a slug
                voxels++;
                travelled += wd + 1f;
                if (voxels >= (int)HlTune.RailVoxels) end = Math.Min(end, travelled);
            }
            int pierced = 0;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < end)
                { hitEnemy(e, HlTune.RailDmg, p.Idx, HitKind.Light, Grade.None, true); pierced++; }
            }
            Emit(HlEv.Shot, p.Idx, pierced > 0 ? 1 : voxels > 0 ? 2 : 0, tx, ty, tz, 3, Grade.None, tx + ux * end, ty + uy * end, tz + uz * end);
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, end);   // GDD-D135
            addHeat(p, HlTune.RailHeat);
        }

        // ---- mag-winch: the ATB heavy. A cable along the aim: a drone is reeled to WinchStandoff of the mech; a wall or a
        // walker reels the mech in; a Perfect on a pillar tears it out. Damage is WinchDmg x the ring's grade and power.

        bool fireWinch(Mech p, Grade grade)
        {
            bool perfect = grade == Grade.Perfect;
            float range = perfect ? Move.WinchRangePerfect : Move.WinchRange;
            Muzzle(p, out float tx, out float ty, out float tz, Move);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            float ux = dx / d, uy = dy / d, uz = dz / d, best = range; Enemy hit = null;
            foreach (var e in Enemies)
                if (e.Alive && !e.Dropping && RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }
            bool wall = District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best;
            if (wall) { best = wd; hit = null; }
            int what = 0; bool connected = false;
            if (hit != null)
            {
                connected = !hit.Called;                  // EX-3: a called unit pays no Perfect
                bool drone = hit.Kind == EnemyKind.Drone;
                float ex = p.X - hit.X, ez = p.Z - hit.Z, hd = (float)Math.Sqrt(ex * ex + ez * ez);
                hitEnemy(hit, HlTune.WinchDmg, p.Idx, HitKind.Heavy, grade);
                if (drone && hit.Alive && hd > 1e-3f)
                {
                    float pull = Math.Max(0, Math.Min(HlTune.WinchReelMax, hd - HlTune.WinchStandoff));
                    hit.KnockT = HlTune.WinchTime; hit.KVx = ex / hd * pull / HlTune.WinchTime; hit.KVz = ez / hd * pull / HlTune.WinchTime;
                    hit.KStruct = 0; hit.KnockBy = p.Idx;
                    what = 1;
                }
                else if (!drone) { reelMech(p, hit.X - p.X, hit.Z - p.Z, hit.R + Move.MechRadius + 1f); what = 3; }
            }
            else if (wall)
            {
                var c = District.ChunkAtCell(hx, hy, hz);
                if (c != null && c.Kind != ChunkKind.Ground)
                {
                    if (perfect && c.Kind == ChunkKind.Pillar) { District.Damage(hx, hy, hz, c.Hp + 1f, p.Idx); what = 4; }
                    else { District.Damage(hx, hy, hz, perfect ? HlTune.WinchStructPerfect : HlTune.WinchStruct, p.Idx); }
                }
                if (what == 0) { reelMech(p, tx + ux * best - p.X, tz + uz * best - p.Z, Move.MechRadius + 1.5f); what = 2; }
            }
            Emit(HlEv.WinchHook, p.Idx, what, tx + ux * best, ty + uy * best, tz + uz * best, best, grade);
            propRay(p.Idx, tx, ty, tz, ux, uy, uz, best);   // GDD-D135
            addHeat(p, HlTune.PileHeat);
            return connected;                             // true only when an enemy was hooked: what a Perfect's Bandwidth reads (GDD-D102)
        }

        // The mech slides toward (dx, dz) for WinchTime, stopping `stop` metres short of it, at most WinchReelMax.
        void reelMech(Mech p, float dx, float dz, float stop)
        {
            float l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 1e-3f) return;
            float dist = Math.Max(0, Math.Min(HlTune.WinchReelMax, l - stop));
            if (dist <= 0) return;
            p.ShoveT = HlTune.WinchTime; p.ShoveX = dx / l * dist / HlTune.WinchTime; p.ShoveZ = dz / l * dist / HlTune.WinchTime;
        }

        // ---- the shoulder's Q

        void deny(Mech p, int why, float left) => Emit(HlEv.AbilityDenied, p.Idx, why, p.X, p.Y, p.Z, left);

        void castActive(Mech p)
        {
            var st = p.Stats;
            if (st.Active == ActiveKind.FlashVent)
            {
                if (p.AbilCd > 0) { deny(p, 0, p.AbilCd); return; }   // the vent works in a lockout: that is its job
                ventDump(p);
                return;
            }
            // siege mortar
            if (p.Over > 0) { deny(p, 1, p.Over); return; }
            if (p.AbilCd > 0) { deny(p, 0, p.AbilCd); return; }
            float dx = p.AimX - p.X, dz = p.AimZ - p.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d < Move.MortarMin) { deny(p, 2, 0); return; }   // too close: nothing fires, the cooldown does not start
            float k = d > Move.MortarMax ? Move.MortarMax / d : 1f;
            float tx = p.X + dx * k, tz = p.Z + dz * k, ty = k < 1f ? FloorAt(tx, tz, 0.3f, p.Y + 20f) : p.AimY;
            float px = p.X, py = p.Y + Move.MechHeight, pz = p.Z;
            for (int i = 0; i < 2; i++)
            {
                float t = HlTune.MortarFlight + i * HlTune.MortarGap;
                Shells.Add(new Shell { X = tx, Y = ty, Z = tz, T = t, By = p.Idx, Idx = i });
                Emit(HlEv.MortarLaunch, p.Idx, i, px, py, pz, t, Grade.None, tx, ty, tz);
            }
            addHeat(p, HlTune.MortarHeat);
            p.AbilCd = HlTune.MortarCd / Math.Max(0.1f, st.DmgMul);
        }

        void ventDump(Mech p)
        {
            bool locked = p.Over > 0;
            p.Heat = 0; p.Over = 0;
            if (locked) Emit(HlEv.Cooled, p.Idx);
            float r2 = Move.VentRadius * Move.VentRadius, dmg = HlTune.VentDmg * p.Stats.DmgMul * p.Stats.ActiveUp;
            float cy = p.Y + Move.MechHeight * 0.5f;
            shakeTicks(p, 0, Grade.None);   // the vent throws the ticks off (and the burst below then catches them)
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float dx = e.X - p.X, dy = e.CentreY - cy, dz = e.Z - p.Z;
                if (dx * dx + dy * dy + dz * dz > r2) continue;
                e.SlowT = HlTune.VentTime;
                hitEnemy(e, dmg, p.Idx, HitKind.Impact, Grade.None);
            }
            Emit(HlEv.VentDump, p.Idx, locked ? 1 : 0, p.X, p.Y, p.Z, Move.VentRadius);
            p.AbilCd = HlTune.VentCd;
        }

        // Shells in flight: each lands when its timer runs out. 30 damage at the centre falling to 15 at the edge of the
        // splash (x power x Mk), then the 3x3x3 hole: MortarStruct into every chunk the offsets reach.
        void updateShells(float dt)
        {
            for (int i = 0; i < Shells.Count;)
            {
                var s = Shells[i]; s.T -= dt;
                if (s.T > 0) { Shells[i] = s; i++; continue; }
                Shells.RemoveAt(i);
                shellImpact(s);
            }
        }

        void shellImpact(Shell s)
        {
            var by = s.By >= 0 && s.By < Mechs.Count ? Mechs[s.By] : null;
            float mul = by != null ? by.Stats.DmgMul * by.Stats.ActiveUp : 1f, r = Move.MortarSplash;
            Emit(HlEv.MortarImpact, s.By, s.Idx, s.X, s.Y, s.Z, r);
            hasSrc = true; srcX = s.X; srcZ = s.Z;   // a Bulwark's shield reads a blast from where it lands, not from the mech
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float dx = e.X - s.X, dy = e.CentreY - s.Y, dz = e.Z - s.Z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d > r + e.R * 0.5f) continue;
                float k = Math.Min(1f, d / r);
                hitEnemy(e, (HlTune.MortarCentre + (HlTune.MortarEdge - HlTune.MortarCentre) * k) * mul, s.By, HitKind.Impact, Grade.None);
            }
            hasSrc = false;
            int cx0 = (int)Math.Floor(s.X), cy0 = (int)Math.Floor(s.Y - 0.05f), cz0 = (int)Math.Floor(s.Z);
            var done = blastDone; done.Clear();
            for (int k = 0; k < BlastOffsets.Length; k += 3)
            {
                int cx = cx0 + BlastOffsets[k], cy = cy0 + BlastOffsets[k + 1], cz = cz0 + BlastOffsets[k + 2];
                var c = District.ChunkAtCell(cx, cy, cz);
                if (c == null || c.Kind == ChunkKind.Ground || !done.Add(c.Id)) continue;
                District.Damage(cx, cy, cz, HlTune.MortarStruct, s.By);
            }
        }

        // ---- Nanite core: after NaniteDelay seconds without damage, NaniteRate armour a second. The wear stays what the damage made.

        void updateNanite(Mech p, float dt)
        {
            p.UnhitT += dt;
            if (p.UnhitT < HlTune.NaniteDelay) return;
            if (p.Armor >= p.MaxArmor)
            {
                if (p.NaniteAcc > 0) { Emit(HlEv.NaniteRepair, p.Idx, 0, p.X, p.Y, p.Z, p.NaniteAcc); p.NaniteAcc = 0; }
                return;
            }
            float heal = Math.Min(HlTune.NaniteRate * dt, p.MaxArmor - p.Armor);
            bool first = p.UnhitT - dt < HlTune.NaniteDelay;
            p.Armor += heal; p.NaniteAcc += heal;
            if (first || p.NaniteAcc >= HlTune.NaniteRate * HlTune.NaniteCue)
            {
                Emit(HlEv.NaniteRepair, p.Idx, first ? 1 : 0, p.X, p.Y, p.Z, p.NaniteAcc); p.NaniteAcc = 0;
            }
        }

        // ---- the Elite's salvage crate (GDD-D88): the first Elite (or the boss in an Elite's slot) carries it from its spawn, if any living pilot lacks
        // an item. Where it falls, the nearest living mech that lacks an item and is within PodTake takes it, and the item is picked then, for
        // that pilot, from SalvageRules.Pick (its own stream: raid seed, pilot, crate number; the raid's Rng is never drawn). The item reaches
        // the save when the pilot extracts (CampaignExtensions.Advance); a death loses it with the scrap. Untouched at extract: CrateLost.

        bool crateWanted()
        {
            foreach (var q in Mechs) if (!q.Dead && SalvageRules.HasItems(q.Loadout.CratePool)) return true;
            return false;
        }

        void dropCrate(Enemy b)
        {
            if (b.Id != CarrierId || CarrierId <= 0) return;
            CarrierId = -1;
            if (!crateWanted()) return;
            var c = new Crate { Id = ++CrateIds, X = b.X, Y = b.Y, Z = b.Z };
            Crates.Add(c);
            Emit(HlEv.CrateDropped, c.Id, 0, c.X, c.Y, c.Z);
        }

        void updateCrates(float dt)
        {
            for (int i = Crates.Count - 1; i >= 0; i--)
            {
                var c = Crates[i]; Mech taker = null; float best = HlTune.PodTake * HlTune.PodTake;
                foreach (var q in Mechs)
                {
                    if (q.Dead || !SalvageRules.HasItems(q.Loadout.CratePool) || Math.Abs(q.Y - c.Y) > 6) continue;   // a pilot with every item cannot take it
                    float d = Dist2(q.X, q.Z, c.X, c.Z);
                    if (d <= best) { best = d; taker = q; }
                }
                if (taker == null) continue;
                int item = SalvageRules.Pick(taker.Loadout.CratePool, Seed, taker.Idx, c.Id);
                Crates.RemoveAt(i);
                if (item == SalvageRules.NoItem) continue;
                taker.CrateItem = item;
                Emit(HlEv.CratePicked, taker.Idx, item, c.X, c.Y, c.Z);
                Emit(HlEv.CrateOpened, taker.Idx, item, c.X, c.Y, c.Z);
            }
        }
    }
}
