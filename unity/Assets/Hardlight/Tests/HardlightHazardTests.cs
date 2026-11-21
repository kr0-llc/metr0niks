using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Foundry hazards (GDD-D131, build plan slice 8, BOARD "Foundry hazards: plan" and its Delta): slag vats and 6 m pools (GDD-D160), the
    // chimney's topple, supports that fall only to a Sabotage charge (GDD-D159); steam was dropped (GDD-D158). One rule per test. Pure sim (Hardlight.Sim, Hardlight.Gen, Metr0niks.Core): it runs under NUnitLite too.
    public class HardlightHazardTests
    {
        const float Hz = 60f;
        static readonly PilotInput Use = new PilotInput { Ext = PilotInput.Use };
        static readonly HlMoveTune Move = new HlMoveTune();

        static Raid Strike(int districtSeed = 4, int players = 1, Action<MissionTune> tune = null, RulesProfile rules = null)
        {
            var spec = RaidSpec.Strike(2).With(s => { if (tune != null) s.Tune = s.Tune.With(tune); });
            var r = new Raid(spec, 77, players, true, districtSeed, rules: rules);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            r.Step(null);   // the sites and the hazards are laid out on the first tick
            r.ClearEnemies();
            return r;
        }

        // A Foundry Uplink with no waves.
        static Raid Yard(int districtSeed = 4, int players = 1)
        {
            var spec = RaidSpec.Uplink(2).With(s => { s.Profile = ProfileId.FoundryBelt; });
            var r = new Raid(spec, 77, players, false, districtSeed);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            r.Step(null);
            r.ClearEnemies();
            return r;
        }

        static void Run(Raid r, float seconds, Func<int, PilotInput[]> inputs = null)
        {
            int n = (int)Math.Round(seconds * Hz);
            for (int i = 0; i < n && r.State == RaidState.Playing; i++) r.Step(inputs == null ? null : inputs(i));
        }

        static void Ticks(Raid r, int n) { for (int i = 0; i < n; i++) r.Step(null); }

        static int Count(Raid r, HlEv t, int b = int.MinValue) => r.Events.Count(e => e.Type == t && (b == int.MinValue || e.B == b));

        static void Put(Raid r, Mech m, float x, float z)
        {
            m.X = x; m.Z = z; m.Y = r.FloorAt(x, z, Move.MechRadius, 40); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
        }

        // An enemy standing on the floor at (x, z), landed (no drop-in).
        static Enemy Stand(Raid r, EnemyKind kind, float x, float z, float? y = null)
        {
            var e = r.SpawnAt(kind, false, x, z);
            e.Dropping = false; e.Vy = 0; e.Y = y ?? r.FloorAt(x, z, e.R, 40);
            if (kind == EnemyKind.Drone) e.Y += HlTune.DroneHover;
            return e;
        }

        // ---- the Undercity

        [Test] public void AnUndercityRaid_HasNoHazard_AndNoHazardEvent()
        {
            var r = new Raid(HlTune.Seed, 1, waves: true);
            Ticks(r, 600);
            Assert.AreEqual(0, r.Pools.Count); Assert.IsFalse(r.District.HasTopple); Assert.AreEqual(0, r.District.Immune.Count);
            Assert.IsFalse(r.Events.Any(e => e.Type >= HlEv.PoolStart && e.Type <= HlEv.ChimneyTopple), "no hazard event");
            Assert.AreEqual(0, r.Events.Count(e => e.Type == HlEv.MechHit && e.B == 8));
        }

        [Test] public void AnUntouchedFoundryRaid_HashesAlike_AndAPoolAddsTheTerm()
        {
            var a = Strike(); var b = Strike();
            Ticks(a, 120); Ticks(b, 120);
            Assert.AreEqual(a.StateHash(), b.StateHash(), "two identical runs");
            b.DevPoolAt(178, 72, 1);
            Assert.AreNotEqual(a.StateHash(), b.StateHash(), "a pool is state");
            Ticks(a, 60); Ticks(b, 60);
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        // ---- vats and pools

        static int DistinctVatPools(Raid r) => r.Events.Where(e => e.Type == HlEv.PoolStart).Select(e => e.B).Distinct().Count();

        [Test] public void Site1sCharge_SpillsFourPools_OnePerVat_Seeds1To20()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var r = Strike(seed, tune: t => t.FuseTime = 1f);
                Assert.IsTrue(StrikePlant(r, 0), "planted, seed " + seed);
                Run(r, 6f);
                Assert.AreEqual(4, Count(r, HlEv.PoolStart), "seed " + seed);
                Assert.AreEqual(4, DistinctVatPools(r), "one per vat, seed " + seed);
                Assert.IsTrue(r.Events.Where(e => e.Type == HlEv.PoolStart).All(e => e.X2 == 6f), "6 m pools (GDD-D160), seed " + seed);
                Assert.IsTrue(r.Pools.All(p => p.X1 - p.X0 == 6 && p.Z1 - p.Z0 == 6));
            }
        }

        // GF-1: the slag pours off the rubble onto the street, so the garrison beside the landed gallery burns.
        [Test] public void APoolLiesOnTheStreetBesideTheGallery_AndAWalkerThereBurns()
        {
            var r = Strike(); r.DevBreakGallery(0);
            Run(r, 5f);
            Assert.AreEqual(4, r.Pools.Count);
            var gal = r.Level.Foundry.Profile.Gallery;
            foreach (var p in r.Pools)
            {
                Assert.AreEqual(1f, p.Y, "on the street floor");
                Assert.IsFalse(p.X0 < gal.X1 && gal.X0 < p.X1 && p.Z0 < gal.Z1 && gal.Z0 < p.Z1, "beside the rubble, not on it");
                bool flush = p.X1 == gal.X0 || p.X0 == gal.X1 || p.Z1 == gal.Z0 || p.Z0 == gal.Z1;
                Assert.IsTrue(flush, "its inner edge meets the rubble");
            }
            r.Dev.Freeze = true;
            var pool = r.Pools[0];
            var w = Stand(r, EnemyKind.Walker, pool.CX, pool.CZ);
            float hp = w.Hp;
            Run(r, 1f);
            Assert.AreEqual(hp - 25f, w.Hp, 1e-3f, "25 a second");
        }

        // EX-6: credited to the last pilot who hit it, else the vat's dropper; a collapse kill (the demolition bonus).
        [Test] public void AWalkerInAPool_Burns25ASecond_AsACollapse_CreditedToItsLastHitterElseTheDropper()
        {
            var r = Strike(players: 2); r.DevBreakGallery(1);   // pilot 1 drops the vats
            Run(r, 5f);
            r.Dev.Freeze = true;
            var p0 = r.Pools[0]; var p1 = r.Pools[1];
            Assert.AreEqual(1, p0.By, "the dropper");
            var fresh = Stand(r, EnemyKind.Walker, p0.CX, p0.CZ);
            var hit = Stand(r, EnemyKind.Walker, p1.CX, p1.CZ);
            r.hitEnemy(hit, 1f, 0, HitKind.Light, Grade.None);
            float a = fresh.Hp, b = hit.Hp;
            Run(r, 1f);
            Assert.AreEqual(a - 25f, fresh.Hp, 1e-3f); Assert.AreEqual(b - 25f, hit.Hp, 1e-3f);
            Assert.AreEqual(HitKind.Collapse, fresh.LastKind); Assert.AreEqual(HitKind.Collapse, hit.LastKind);
            Assert.AreEqual(1, fresh.LastBy, "no hitter: the dropper"); Assert.AreEqual(0, hit.LastBy, "its last hitter keeps the credit");
            fresh.Hp = 4f;   // the next pulse kills it
            Run(r, 0.25f);
            Assert.IsFalse(fresh.Alive);
            Assert.AreEqual(1, r.Stats.At(1, r.Wave).KillsCollapse, "a collapse kill: the +15% demolition scrap (ScrapPayout.CollapseKill)");
        }

        // EX-4: a pool never breaks a Bulwark's shield; the damage goes through.
        [Test] public void ABulwarkInAPool_KeepsItsShield_AndTakesTheDamage()
        {
            var r = Strike(); r.Dev.Freeze = true;
            var p = r.DevPoolAt(178, 72, 1);
            var bw = Stand(r, EnemyKind.Bulwark, p.CX, p.CZ, 1);
            float hp = bw.Hp;
            Run(r, 1f);
            Assert.AreEqual(0f, bw.Shield, "the shield stands");
            Assert.AreEqual(0, Count(r, HlEv.ShieldBreak)); Assert.AreEqual(0, Count(r, HlEv.ShieldBlock));
            Assert.AreEqual(hp - 25f, bw.Hp, 1e-3f);
        }

        [Test] public void AMechInAPool_Takes10ASecond_And8HeatASecond()
        {
            var r = Strike(players: 2);
            var a = r.Mechs[0]; var b = r.Mechs[1];
            Put(r, a, 180, 74); Put(r, b, 205, 74);
            var p = r.DevPoolAt(178, 72, a.Y);
            a.Heat = b.Heat = 50f; float arm = a.Armor;
            Run(r, 1f);
            Assert.AreEqual(arm - 10f, a.Armor, 1e-3f);
            Assert.AreEqual(8f * a.Stats.HeatMul, a.Heat - b.Heat, 1e-3f, "+8 heat a second over the same drain");
            Assert.AreEqual(5, r.Events.Count(e => e.Type == HlEv.MechHit && e.B == 8 && e.A == 0), "a pulse every 0.2 s");
        }

        [Test] public void AHoveringDrone_IsNotBurned()
        {
            var r = Strike(); r.Dev.Freeze = true;
            var p = r.DevPoolAt(178, 72, 1);
            var d = Stand(r, EnemyKind.Drone, p.CX, p.CZ, 1);
            float hp = d.Hp;
            Run(r, 2f);
            Assert.AreEqual(hp, d.Hp); Assert.IsFalse(r.InPool(d));
        }

        [Test] public void APoolEndsAfter8Seconds_WithPoolEnd()
        {
            var r = Strike();
            var p = r.DevPoolAt(178, 72, 1);
            Ticks(r, (int)(r.Tune.PoolTime * Hz) - 1);
            Assert.AreEqual(1, r.Pools.Count); Assert.AreEqual(0, Count(r, HlEv.PoolEnd));
            Ticks(r, 1);
            Assert.AreEqual(0, r.Pools.Count); Assert.AreEqual(1, Count(r, HlEv.PoolEnd));
            Assert.AreEqual(1, Count(r, HlEv.PoolStart));
        }

        [Test] public void TheTruckInADevPool_KeepsItsArmour()
        {
            var r = new Raid(RaidSpec.Convoy(2), 77, 1, true, 4);
            r.Step(null);
            var t = r.Truck;
            r.DevPoolAt((int)Math.Floor(t.X) - 2, (int)Math.Floor(t.Z) - 2, t.Y);
            float arm = t.Armor;
            Run(r, 2f);
            Assert.AreEqual(arm, t.Armor);
        }

        // ---- the chimney

        static (int b0, int b1, int b2) ToppleTicks(Raid r, int max)
        {
            int b0 = -1, b1 = -1, b2 = -1;
            for (int i = 0; i < max; i++)
            {
                int at = r.Events.Count; r.Step(null);
                for (int k = at; k < r.Events.Count; k++)
                {
                    var e = r.Events[k];
                    if (e.Type != HlEv.ChimneyTopple) continue;
                    if (e.B == 0 && b0 < 0) b0 = r.Tick; if (e.B == 1 && b1 < 0) b1 = r.Tick; if (e.B == 2 && b2 < 0) b2 = r.Tick;
                }
            }
            return (b0, b1, b2);
        }

        // A free street spot in the fall rect east of the stack (for a body the stack lands on).
        static bool LaneSpot(Raid r, float rad, float h, out float x, out float z, float from = 0)
        {
            var f = r.ChimneyLane; var st = r.Level.Foundry.Profile.Stack;
            for (int cx = Math.Max(st.X1 + 6, (int)Math.Ceiling(from)); cx < f.X1 - 3; cx++)
            {
                x = cx + 0.5f; z = (f.Z0 + f.Z1) * 0.5f;
                if (r.FloorAt(x, z, rad, 4) == 1 && !r.Blocked(x, z, 1, rad, h)) return true;
            }
            x = z = 0; return false;
        }

        static void AssertLaidDown(Raid r, bool[] before)
        {
            var F = r.Level.Foundry; var st = F.Profile.Stack; var f = F.ChimneyFall; int rows = st.W;
            for (int x = st.X0; x < st.X1; x++) for (int z = st.Z0; z < st.Z1; z++) for (int y = rows + 1; y < r.District.Grid.H; y++)
                Assert.IsFalse(r.District.Solid(x, y, z), "no stack cell above row " + rows + " at " + x + "," + y + "," + z);
            int k = 0;
            for (int x = f.X0; x < f.X1; x++) for (int z = f.Z0; z < f.Z1; z++) for (int y = 1; y <= rows; y++, k++)
                if (!before[k]) Assert.IsTrue(r.District.Solid(x, y, z), "the fall rect is solid where it was empty");
        }

        static bool[] LaneCells(Raid r)
        {
            var F = r.Level.Foundry; var f = F.ChimneyFall; int rows = F.Profile.Stack.W; var o = new List<bool>();
            for (int x = f.X0; x < f.X1; x++) for (int z = f.Z0; z < f.Z1; z++) for (int y = 1; y <= rows; y++) o.Add(r.District.Solid(x, y, z) && !r.District.InTopple(r.District.ChunkAtCell(x, y, z).Id));
            return o.ToArray();
        }

        [Test] public void TheMechIsNotHurt_BeforeTheLayDown()
        {
            var r = Strike(players: 2); r.Dev.Freeze = true;
            LaneSpot(r, Move.MechRadius, Move.MechHeight, out float x, out float z);
            var m = r.Mechs[1]; Put(r, m, x, z); Put(r, r.Mechs[0], 300, 300);
            float arm = m.Armor;
            r.DevTopple(0);
            Ticks(r, 1 + (int)Math.Round((r.Tune.ChimneyCreak + r.Tune.ChimneySwing) * Hz) - 1);
            Assert.AreEqual(arm, m.Armor, "not before 2.3 s");
            Assert.AreEqual(0, Count(r, HlEv.ChimneyTopple, 2));
            Ticks(r, 1);
            Assert.AreEqual(1, Count(r, HlEv.ChimneyTopple, 2));
            Assert.Less(m.Armor, arm);
        }

        [Test] public void Site2sCharge_LaysTheStackDown_AndAMechTakesTheChargeDamage()
        {
            var r = Strike(players: 2, tune: t => t.FuseTime = 1f);
            LaneSpot(r, Move.MechRadius, Move.MechHeight, out float x, out float z);
            Assert.IsTrue(LaneSpot(r, HlTune.WalkerRadius, HlTune.WalkerHeight, out float wx, out float wz, x + Move.MechRadius + HlTune.WalkerRadius + 1f));
            var before = LaneCells(r);
            Assert.IsTrue(StrikePlant(r, 1, 0), "planted at the stack");
            var m = r.Mechs[1]; Put(r, m, x, z);
            Put(r, r.Mechs[0], 300, 300);
            var w = Stand(r, EnemyKind.Walker, wx, wz); w.Stag = 1e6f; w.Cd = 99;
            float arm = m.Armor;
            var (b0, b1, b2) = ToppleTicks(r, 300);
            Assert.Greater(b0, 0); Assert.AreEqual(b0 + 90, b1, "the swing after 1.5 s"); Assert.AreEqual(b1 + 48, b2, "the lay-down after 0.8 s more");
            AssertLaidDown(r, before);
            Assert.IsFalse(w.Alive, "a walker under it is crushed");
            Assert.AreEqual(arm - r.Tune.ChargeMechDmg, m.Armor, 1e-3f, "a charge's collapse hurts for ChargeMechDmg, once");
            Assert.AreEqual(1, r.Events.Count(e => e.Type == HlEv.MechHit && e.A == 1 && e.B == 2));
            Assert.IsTrue(r.District.Solid(129, 16, 370), "the smelter's cells in the mixed chunk stay");
        }

        // EX-1: only the stack's support chunk or a ground-level chunk holding stack cells starts the fall; a smelter-only base block beside it never does.
        static float Gap(int min, int max, int a0, int a1) => Math.Max(Math.Max(min - a1, a0 - (max + 1)), 0);

        [Test] public void ShootingASmelterBaseBlockNearTheStack_DoesNotToppleIt()
        {
            var r = Strike();
            var d = r.District; var st = r.Level.Foundry.Profile.Stack; float reach = r.Tune.CollapseR;
            var grp = new HashSet<int>(d.ToppleGroup);
            foreach (int id in d.ToppleTriggers) Assert.IsTrue(grp.Contains(id) || id == d.SupportChunkAt(st.CX, st.CZ), $"trigger {id} holds stack cells or is the support");
            var near = d.Chunks.Where(c => c.Kind == ChunkKind.Block && c.State == ChunkState.Standing && c.MinY == 1 && c.MaxX >= 0 && !grp.Contains(c.Id) && !d.ToppleTriggers.Contains(c.Id)
                && Gap(c.MinX, c.MaxX, st.X0, st.X1) * Gap(c.MinX, c.MaxX, st.X0, st.X1) + Gap(c.MinZ, c.MaxZ, st.Z0, st.Z1) * Gap(c.MinZ, c.MaxZ, st.Z0, st.Z1) <= reach * reach).ToList();
            Assert.IsNotEmpty(near, "seed 4 has a smelter base block within CollapseR of the stack");
            int W = d.Grid.W, D = d.Grid.D;
            foreach (var c in near) { int i = c.Cells[0]; d.Damage(i % W, i / (W * D), (i / W) % D, c.Hp + 1f, 0); }
            Run(r, 4f);
            Assert.AreEqual(0, Count(r, HlEv.ChimneyTopple), "no topple from a smelter block");
            Assert.AreEqual(-1, d.ToppleStep);
            Assert.IsFalse(r.ChimneyCracked, "the lane does not show");
        }

        // EX-9: the group is fixed at the start, and the topple latches once a raid.
        [Test] public void TheStackToppplesOnce_NeverAgainFromItsRubble()
        {
            var r = Strike();
            r.DevTopple(0);
            Run(r, 3f);
            Assert.AreEqual(1, Count(r, HlEv.ChimneyTopple, 2));
            foreach (var c in r.District.Chunks.Where(c => c.Kind == ChunkKind.Rubble && c.State == ChunkState.Standing && c.MinX >= 132 && c.MaxX < 200 && c.MinZ >= 360 && c.MaxZ < 384).ToList())
            {
                int i = c.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
                r.District.Damage(i % W, i / (W * D), (i / W) % D, c.Hp + 1f, 0);
            }
            foreach (int id in r.District.ToppleTriggers) { var c = r.District.Chunks[id]; if (c.State == ChunkState.Standing && c.Cells.Count > 0) { int i = c.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D; r.District.Damage(i % W, i / (W * D), (i / W) % D, c.Hp + 1f, 0); } }
            Run(r, 5f);
            Assert.AreEqual(1, Count(r, HlEv.ChimneyTopple, 2), "one ChimneyTopple B 2 a raid");
            Assert.AreEqual(1, Count(r, HlEv.ChimneyTopple, 0));
            Assert.IsFalse(r.DevTopple(0));
        }

        [Test] public void TheStacksLane_IsTheFallRect_AndItReadsCrackedOnceAChargeIsPlanted()
        {
            var r = Strike(tune: t => t.FuseTime = 30f);
            Assert.AreEqual(r.Level.Foundry.ChimneyFall.X1, r.ChimneyLane.X1);
            Assert.IsFalse(r.ChimneyCracked);
            Assert.IsTrue(StrikePlant(r, 1, 0));
            Assert.IsTrue(r.ChimneyCracked, "a charge at site 2");
        }

        // ---- supports fall only to a Sabotage charge (GDD-D159)

        static Raid Kind(int k, int seed)
        {
            if (k == 0) return Yard(seed);
            Raid r;
            if (k == 1) { r = new Raid(RaidSpec.Convoy(2), 77, 1, true, seed); r.Step(null); }
            else r = Strike(seed);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            return r;
        }

        // Every mission support (the gallery's legs, the stack's support, the pump house) and the stack, by its support and its top chunk.
        static List<int> Standing(Raid r)
        {
            var d = r.District; var ids = new List<int>();
            if (r.Level.Mission != null)
                foreach (var m in r.Level.Mission.Marks)
                    if (m.Kind == FoundryMarkKind.Support) { int id = d.SupportChunkAt(m.X, m.Z); if (id > District.GroundId && !ids.Contains(id)) ids.Add(id); }
            if (d.HasTopple)
            {
                var grp = d.ToppleGroup.Select(id => d.Chunks[id]).ToList();
                int top = grp.OrderByDescending(c => c.MaxY).ThenBy(c => c.Id).First().Id;
                if (!ids.Contains(top)) ids.Add(top);
                foreach (int id in d.ToppleTriggers) if (!ids.Contains(id)) ids.Add(id);
            }
            return ids;
        }

        [Test] public void GunfireAHeavyAndDirectDamage_LeaveEverySupportAndTheStackStanding_InAnUplinkAConvoyAndASabotage_Seeds1To20()
        {
            string[] kinds = { "Uplink", "Convoy", "Sabotage" };
            for (int k = 0; k < 3; k++)
                for (int seed = 1; seed <= 20; seed++)
                {
                    var r = Kind(k, seed); var d = r.District; string at = kinds[k] + " seed " + seed;
                    Assert.IsTrue(d.HasTopple, "a stack, " + at);
                    var ids = Standing(r);
                    if (k > 0) Assert.GreaterOrEqual(ids.Count, 5, "three legs, the stack's support and the pump house at least, " + at);
                    int W = d.Grid.W, D = d.Grid.D;
                    foreach (int id in ids)
                    {
                        var c = d.Chunks[id];
                        Assert.IsTrue(d.Immune.Contains(id), "immune: chunk " + id + ", " + at);
                        int i = c.Cells[0], x = i % W, y = i / (W * D), z = (i / W) % D;
                        Assert.IsFalse(d.Damage(x, y, z, HlTune.GunStruct, 0), "gunfire, " + at);
                        Assert.IsFalse(d.Damage(x, y, z, HlTune.MortarStruct, 0), "a heavy, " + at);
                        Assert.IsFalse(d.Damage(x, y, z, c.Hp + 1f, -1), "direct damage, " + at);
                        Assert.AreEqual(c.MaxHp, c.Hp, "full health, " + at); Assert.AreEqual(ChunkState.Standing, c.State, at);
                    }
                    Assert.AreEqual(0, d.Collapse(ids.Select(id => d.Chunks[id]).ToList(), 0), "a non-sabotage collapse drops none, " + at);
                    Run(r, 1f);
                    foreach (int id in ids) Assert.AreEqual(ChunkState.Standing, d.Chunks[id].State, at);
                    Assert.AreEqual(0, Count(r, HlEv.ChimneyTopple), at); Assert.AreEqual(0, r.Pools.Count, at);
                }
        }

        [Test] public void TheGallerysDeck_StaysBreakable()
        {
            var r = Strike(); var d = r.District; var gal = r.Level.Foundry.Profile.Gallery;
            var deck = d.Chunks.First(c => c.State == ChunkState.Standing && c.Kind != ChunkKind.Ground && c.MaxX >= 0 && !d.Immune.Contains(c.Id)
                && c.MinX >= gal.X0 && c.MaxX < gal.X1 && c.MinZ >= gal.Z0 && c.MaxZ < gal.Z1 && c.MinY > 4);
            int i = deck.Cells[0], W = d.Grid.W, D = d.Grid.D;
            Assert.IsTrue(d.Damage(i % W, i / (W * D), (i / W) % D, deck.Hp + 1f, 0), "a deck chunk still breaks");
        }

        [Test] public void Site3sCharge_StillDropsThePumpHouse()
        {
            var r = Strike(tune: t => t.FuseTime = 1f);
            var s = r.Strikes[2];
            Assert.IsTrue(s.Chunks.Any(id => id >= 0 && r.District.Immune.Contains(id)), "the pump house's support is immune");
            Assert.IsTrue(StrikePlant(r, 2), "planted at the pump house");
            Run(r, 6f);
            Assert.AreEqual(StrikeSite.Blown, s.State);
            foreach (int id in s.Chunks) if (id >= 0) Assert.AreNotEqual(ChunkState.Standing, r.District.Chunks[id].State, "chunk " + id);
            Assert.AreEqual(0, Count(r, HlEv.ChimneyTopple), "not the stack");
        }

        [Test] public void InAConvoy_NothingDropsTheGallery()
        {
            var r = Kind(1, 4);
            var legs = r.Level.Mission.Marks.Where(m => m.Kind == FoundryMarkKind.Support && m.Ref == 0).Select(m => r.District.SupportChunkAt(m.X, m.Z)).ToList();
            Assert.AreEqual(3, legs.Count);
            foreach (int id in legs) Assert.IsTrue(r.District.Immune.Contains(id));
            Run(r, 4f);
            Assert.AreEqual(0, r.Pools.Count); Assert.AreEqual(0, Count(r, HlEv.PoolStart));
        }

        // ---- helpers from the Strike tests

        static bool Near(Raid r, int site, int leg, int k = 0, float want = 2.6f)
        {
            var s = r.Strikes[site]; var m = r.Mechs[k]; var c = r.District.Chunks[s.Chunks[leg]];
            for (float d = want; d <= 3.9f; d += 0.1f)
                for (int a = 0; a < 4; a++)
                {
                    float x = a == 0 ? c.MaxX + 1 + d : a == 1 ? c.MinX - d : c.CentreX, z = a == 2 ? c.MaxZ + 1 + d : a == 3 ? c.MinZ - d : c.CentreZ;
                    float y = r.FloorAt(x, z, Move.MechRadius, s.Legs[leg][1] + 4);
                    if (r.Blocked(x, z, y, Move.MechRadius, Move.MechHeight)) continue;
                    m.X = x; m.Z = z; m.Y = y; m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
                    return true;
                }
            return false;
        }

        static bool StrikePlant(Raid r, int site, int k = 0)
        {
            if (!Near(r, site, 0, k)) return false;
            Run(r, r.Tune.PlantHold + 0.2f, i => { var a = new PilotInput[r.Mechs.Count]; a[k] = Use; return a; });
            return r.Strikes[site].State != StrikeSite.Open;
        }
    }
}
