using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Foundry hazards (GDD-D131, build plan slice 8, BOARD "Foundry hazards: plan"): slag vats and pools, the chimney's topple, steam vents,
    // the Convoy's standing gallery. One rule per test. Pure sim (Hardlight.Sim, Hardlight.Gen, Metr0niks.Core): it runs under NUnitLite too.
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

        // A Foundry Uplink with no waves: the vents, nothing else moving.
        static Raid Yard(int players = 1, Action<MissionTune> tune = null, RaidRule rule = RaidRule.None, RulesProfile rules = null)
        {
            var spec = RaidSpec.Uplink(2).With(s => { s.Profile = ProfileId.FoundryBelt; s.Rule = rule; if (tune != null) s.Tune = s.Tune.With(tune); });
            var r = new Raid(spec, 77, players, false, 4, rules: rules);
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

        static SteamVent Vent0(Raid r) => r.Vents.First(v => v.Group == 0);

        // ---- the Undercity

        [Test] public void AnUndercityRaid_HasNoHazard_AndNoHazardEvent()
        {
            var r = new Raid(HlTune.Seed, 1, waves: true);
            Ticks(r, 600);
            Assert.AreEqual(0, r.Pools.Count); Assert.AreEqual(0, r.Vents.Count); Assert.IsFalse(r.District.HasTopple);
            Assert.IsFalse(r.Events.Any(e => e.Type >= HlEv.PoolStart && e.Type <= HlEv.SteamBlock), "no hazard event");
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
            }
        }

        [Test] public void TheGallerysLegsShotOut_SpillFourPools_OnePerVat_Seeds1To20()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var r = Strike(seed);
                Assert.AreEqual(3, r.DevBreakGallery(0), "three legs, seed " + seed);
                Run(r, 5f);
                Assert.AreEqual(4, Count(r, HlEv.PoolStart), "seed " + seed);
                Assert.AreEqual(4, DistinctVatPools(r), "seed " + seed);
                Run(r, 10f);
                Assert.AreEqual(4, Count(r, HlEv.PoolStart), "each vat spills once, seed " + seed);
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

        [Test] public void AShotBase_LaysTheStackDownAlongItsFall_After1Point5And0Point8Seconds()
        {
            var r = Strike(players: 2); r.Dev.Freeze = true;
            Assert.IsTrue(LaneSpot(r, Move.MechRadius, Move.MechHeight, out float mx, out float mz));
            var m = r.Mechs[1]; Put(r, m, mx, mz); Assert.AreEqual(1f, m.Y, "the mech stands in the lane");
            Assert.IsTrue(LaneSpot(r, HlTune.WalkerRadius, HlTune.WalkerHeight, out float wx, out float wz, mx + Move.MechRadius + HlTune.WalkerRadius + 1f));
            var w = Stand(r, EnemyKind.Walker, wx, wz);
            Put(r, r.Mechs[0], 300, 300);
            var before = LaneCells(r);
            int t0 = r.Tick;
            Assert.IsTrue(r.DevTopple(0), "the support shot out");
            float arm = m.Armor;
            var (b0, b1, b2) = ToppleTicks(r, 200);
            Assert.AreEqual(t0 + 1, b0, "the creak starts on the next tick");
            Assert.AreEqual(b0 + (int)Math.Round(r.Tune.ChimneyCreak * Hz), b1, "the swing after 1.5 s");
            Assert.AreEqual(b1 + (int)Math.Round(r.Tune.ChimneySwing * Hz), b2, "the lay-down after 0.8 s more");
            AssertLaidDown(r, before);
            Assert.IsFalse(w.Alive, "a walker under it is crushed");
            Assert.AreEqual(arm - HlTune.LandMechDmg, m.Armor, 1e-3f, "a mech hurt once (a shot base: the landing's 30)");
            Assert.AreEqual(1, r.Events.Count(e => e.Type == HlEv.MechHit && e.A == 1 && e.B == 2));
            Assert.IsTrue(r.District.Solid(129, 16, 370), "the smelter's cells in the mixed chunk stay");
            Assert.AreEqual(StrikeSite.Blown, r.Strikes[1].State, "nothing left to plant on: site 2 counts as blown");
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
            var before = LaneCells(r);
            Assert.IsTrue(StrikePlant(r, 1, 0), "planted at the stack");
            var m = r.Mechs[1]; Put(r, m, x, z);
            Put(r, r.Mechs[0], 300, 300);
            float arm = m.Armor;
            var (b0, b1, b2) = ToppleTicks(r, 300);
            Assert.Greater(b0, 0); Assert.AreEqual(b0 + 90, b1); Assert.AreEqual(b1 + 48, b2);
            AssertLaidDown(r, before);
            Assert.AreEqual(arm - r.Tune.ChargeMechDmg, m.Armor, 1e-3f, "a charge's collapse hurts for ChargeMechDmg, once");
        }

        // EX-1: a shot upper chunk drops straight down, as today; it does not topple the stack or blow site 2.
        [Test] public void ShootingTheStacksUpperChunks_DropsThemStraight_AndNeitherTopplesItNorBlowsSite2()
        {
            var r = Strike();
            var grp = r.District.ToppleGroup.Select(id => r.District.Chunks[id]).ToList();
            int topY = grp.Max(c => c.MinY);
            var top = grp.First(c => c.MinY == topY && c.MinX >= 136);
            int W = r.District.Grid.W, D = r.District.Grid.D;
            bool Shoot(Chunk c) { int i = c.Cells[0]; return r.District.Damage(i % W, i / (W * D), (i / W) % D, c.Hp + 1f, 0); }
            Assert.IsTrue(Shoot(top), "the top chunk shot away");
            Run(r, 1f);
            int midY = grp.Where(c => c.MinY < topY).Max(c => c.MinY) - 8;   // a whole layer below the top two: what stands on it is left hanging
            foreach (var c in grp.Where(c => c.MinY == midY).ToList()) Assert.IsTrue(Shoot(c));
            Run(r, 6f);
            Assert.Greater(Count(r, HlEv.ChunkFall), 0, "what stood on it fell straight down");
            Assert.AreEqual(0, Count(r, HlEv.ChimneyTopple)); Assert.AreEqual(-1, r.District.ToppleStep);
            Assert.AreEqual(StrikeSite.Open, r.Strikes[1].State, "site 2 still stands");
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

        // ---- the Convoy's gallery (EX-8)

        [Test] public void InAConvoy_TheGallerysLegsTakeNoDamage_AndACollapseDoesNotDropThem()
        {
            var r = new Raid(RaidSpec.Convoy(2), 77, 1, true, 4);
            r.Step(null);
            var legs = r.Level.Mission.Marks.Where(m => m.Kind == FoundryMarkKind.Support && m.Ref == 0).Select(m => r.District.SupportChunkAt(m.X, m.Z)).ToList();
            Assert.AreEqual(3, legs.Count);
            foreach (int id in legs) Assert.IsTrue(r.District.Immune.Contains(id));
            Assert.AreEqual(0, r.DevBreakGallery(0), "shots break nothing");
            foreach (int id in legs) Assert.AreEqual(r.District.Chunks[id].MaxHp, r.District.Chunks[id].Hp);
            Assert.AreEqual(0, r.District.Collapse(legs.Select(id => r.District.Chunks[id]).ToList(), 0), "a blast drops nothing");
            Run(r, 4f);
            Assert.AreEqual(0, r.Pools.Count); Assert.AreEqual(0, Count(r, HlEv.PoolStart));
        }

        [Test] public void InAStrike_TheGallerysLegsBreak()
        {
            var r = Strike();
            Assert.AreEqual(0, r.District.Immune.Count);
            Assert.AreEqual(3, r.DevBreakGallery(0));
        }

        // ---- steam vents

        [Test] public void Vents_CycleCalmCueJet_OffTheRaidClock_WithVentPhase()
        {
            var r = Yard();
            Assert.AreEqual(3, r.Vents.Count);
            Assert.AreEqual(3, r.Events.Count(e => e.Type == HlEv.VentPhase), "each vent's phase on the first tick");
            int cyc = (int)Math.Round((r.Tune.VentCalm + r.Tune.VentCue + r.Tune.VentJet) * Hz);
            int at = r.Events.Count;
            Ticks(r, cyc);
            var ev = r.Events.Skip(at).Where(e => e.Type == HlEv.VentPhase).ToList();
            foreach (var v in r.Vents)
            {
                var mine = ev.Where(e => e.A == v.Id).ToList();
                Assert.AreEqual(3, mine.Count, "calm, cue and jet once a cycle");
                var jet = mine.Single(e => e.B == 2); var cue = mine.Single(e => e.B == 1); var calm = mine.Single(e => e.B == 0);
                Assert.AreEqual(r.Tune.VentJet, jet.V, 1e-4f); Assert.AreEqual(r.Tune.VentCue, cue.V, 1e-4f); Assert.AreEqual(r.Tune.VentCalm, calm.V, 1e-4f);
                Assert.AreEqual(r.Tune.VentJetR, jet.X2);
            }
            // the slag yard's three vents stand 69 m apart: three groups, a third of a cycle apart
            Assert.AreEqual(3, r.Vents.Select(v => v.Group).Distinct().Count());
        }

        [Test] public void VentsWithinVentGroupR_ShareAPhase()
        {
            var r = Yard(tune: t => t.VentGroupR = 90f);
            Assert.AreEqual(1, r.Vents.Select(v => v.Group).Distinct().Count(), "one group");
            for (int i = 0; i < 700; i += 7) { Ticks(r, 7); Assert.AreEqual(1, r.Vents.Select(v => v.Phase).Distinct().Count(), "one phase"); }
        }

        // GF-11, EX-3: steam is never permanent cover. A mech that waits in each jet and then runs at full speed to the next vent is hidden at most 4 s in any 11 s.
        [Test] public void AMechRunningBetweenTheYardsVents_IsNeverHiddenMoreThan4sIn11()
        {
            var r = Yard();
            var m = r.Mechs[0]; Put(r, m, r.Vents[0].X, r.Vents[0].Z);
            int cyc = (int)Math.Round((r.Tune.VentCalm + r.Tune.VentCue + r.Tune.VentJet) * Hz), jet = (int)Math.Round(r.Tune.VentJet * Hz);
            var hid = new List<bool>(); int goal = 0; bool wasIn = false;
            for (int i = 0; i < cyc * 6; i++)
            {
                var v = r.Vents[goal];
                float dx = v.X - m.X, dz = v.Z - m.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                bool there = d < 2f;
                if (wasIn && !r.InSteam(m) && there) { goal = (goal + 1) % r.Vents.Count; v = r.Vents[goal]; dx = v.X - m.X; dz = v.Z - m.Z; d = (float)Math.Sqrt(dx * dx + dz * dz); there = false; }
                var inp = there ? PilotInput.Make(0, 0, m.X, m.Y + 5, m.Z + 40, 0) : PilotInput.Make(dx / d, dz / d, m.X + dx, m.Y + 5, m.Z + dz, 0);
                wasIn = r.InSteam(m);
                r.Step(new[] { inp });
                hid.Add(r.InSteam(m));
            }
            Assert.Greater(hid.Count(h => h), jet, "it reached more than one jet");
            int most = 0;
            for (int s = 0; s + cyc <= hid.Count; s++) { int n = 0; for (int k = s; k < s + cyc; k++) if (hid[k]) n++; most = Math.Max(most, n); }
            Assert.LessOrEqual(most, jet, "hidden at most VentJet in any cycle-long window");
        }

        static Garrison Guarded(Raid r, float gx, float gz, out Enemy guard)
        {
            var g = r.AddGarrison(gx, gz);
            guard = r.AddGuard(g, EnemyKind.Walker, false, gx, r.FloorAt(gx, gz, HlTune.WalkerRadius, 40), gz);
            return g;
        }

        // the vent group 0's base, a mech on it, and a spot `d` metres from it in open floor (searched round the compass)
        static bool OpenSpot(Raid r, SteamVent v, float d, out float x, out float z)
        {
            for (int a = 0; a < 24; a++)
            {
                x = v.X + d * FoundryGen.Cos[a] / 1000f; z = v.Z + d * FoundryGen.Sin[a] / 1000f;
                float y = r.FloorAt(x, z, HlTune.WalkerRadius, 4);
                if (Math.Abs(y - v.Y) < 0.5f && !r.Blocked(x, z, y, HlTune.WalkerRadius, HlTune.WalkerHeight) && r.Los(x, y + 4, z, v.X, v.Y + Move.ChestY, v.Z)) return true;
            }
            x = z = 0; return false;
        }

        [Test] public void AGuardWithSight_StaysCalmThroughAJet_AndAlertsInTheCalm()
        {
            var r = Yard(); var v = Vent0(r); var m = r.Mechs[0]; Put(r, m, v.X, v.Z);
            Assert.IsTrue(OpenSpot(r, v, 10f, out float gx, out float gz));
            r.DevVentPhase(2); r.Step(null);
            var g = Guarded(r, gx, gz, out var guard);
            Assert.IsTrue(r.InSteam(m));
            Assert.AreEqual(1, Count(r, HlEv.SteamHide, 1));
            Ticks(r, (int)Math.Round(r.Tune.VentJet * Hz) - 2);
            Assert.IsTrue(r.InSteam(m)); Assert.IsFalse(g.Alerted, "hidden through the whole jet");
            Ticks(r, 3);
            Assert.IsFalse(r.InSteam(m)); Assert.AreEqual(1, Count(r, HlEv.SteamHide, 0));
            Assert.IsTrue(g.Alerted, "seen in the calm");
        }

        [Test] public void AGuardWithinSteamSeeR_SeesThroughTheJet()
        {
            var r = Yard(); var v = Vent0(r); var m = r.Mechs[0]; Put(r, m, v.X, v.Z);
            Assert.IsTrue(OpenSpot(r, v, 6f, out float gx, out float gz));
            r.DevVentPhase(2); r.Step(null);
            var g = Guarded(r, gx, gz, out _);
            Ticks(r, 2);
            Assert.IsTrue(r.InSteam(m)); Assert.IsTrue(g.Alerted);
        }

        [Test] public void GunfireFromAJet_StillAlerts()
        {
            var r = Yard(); var v = Vent0(r); var m = r.Mechs[0]; Put(r, m, v.X, v.Z);
            Assert.IsTrue(OpenSpot(r, v, 20f, out float gx, out float gz));
            r.DevVentPhase(2); r.Step(null);
            var g = Guarded(r, gx, gz, out _);
            Ticks(r, 30);
            Assert.IsFalse(g.Alerted);
            m.Aim = DetMath.Atan2(v.X - gx, v.Z - gz);   // aim away from the guard
            Run(r, 0.5f, i => new[] { RaidFixtures.Idle(m, PilotInput.Fire) });
            Assert.IsTrue(r.InSteam(m)); Assert.IsTrue(g.Alerted);
            Assert.AreEqual(1, r.Events.Count(e => e.Type == HlEv.SiteAlert && e.B == 1), "gunfire");
        }

        [Test] public void TheCue_HidesNothing()
        {
            var r = Yard(); var v = Vent0(r); var m = r.Mechs[0]; Put(r, m, v.X, v.Z);
            Assert.IsTrue(OpenSpot(r, v, 10f, out float gx, out float gz));
            r.DevVentPhase(1); r.Step(null);
            Assert.AreEqual(1, v.Phase);
            var g = Guarded(r, gx, gz, out _);
            Ticks(r, 2);
            Assert.IsFalse(r.InSteam(m)); Assert.IsTrue(g.Alerted);
        }

        [Test] public void TraceFromAJet_StillMarksAGuard()
        {
            var r = Yard(); var v = Vent0(r); var m = r.Mechs[0]; Put(r, m, v.X, v.Z);
            OpenSpot(r, v, 20f, out float gx, out float gz);
            r.DevVentPhase(2); r.Step(null);
            Guarded(r, gx, gz, out var guard);
            m.Bw.Value = HlTune.BandwidthMax;
            var ping = RaidFixtures.Idle(m); ping.Power = HlTune.PingSlot;
            r.Step(new[] { ping });
            Assert.IsTrue(r.InSteam(m)); Assert.Greater(guard.Ping, 0f);
        }

        // GF-9, EX-7: a jet takes VentCool a second more heat off, not scaled by the Furnace draft.
        [TestCase(RaidRule.None), TestCase(RaidRule.FurnaceDraft)]
        public void AJet_Takes40MoreHeatOff_ThanTheSame4sOutside(RaidRule rule)
        {
            var rules = RulesProfile.Default.With(p => p.HeatDrain = 5f);   // a slow drain, so neither run bottoms out
            var a = Yard(rule: rule, rules: rules); var b = Yard(rule: rule, rules: rules);
            var va = Vent0(a);
            Put(a, a.Mechs[0], va.X, va.Z); Put(b, b.Mechs[0], va.X + 40f, va.Z);
            a.DevVentPhase(2); b.DevVentPhase(2);
            a.Mechs[0].Heat = b.Mechs[0].Heat = 99f;
            int jet = (int)Math.Round(a.Tune.VentJet * Hz);
            Ticks(a, jet); Ticks(b, jet);
            Assert.IsFalse(b.InSteam(b.Mechs[0]));
            Assert.AreEqual(40f, b.Mechs[0].Heat - a.Mechs[0].Heat, 0.01f);
            Assert.Greater(a.Mechs[0].Heat, 0f, "not bottomed out");
        }

        // ---- snipers (EX-2, GF-3)

        static Enemy Sniper(Raid r, float x, float z)
        {
            var s = Stand(r, EnemyKind.Sniper, x, z);
            s.JumpIn = 1e4f; s.Cd = 0f; s.Retry = 1e4f;
            return s;
        }

        [Test] public void AWindingLaser_GoesDark_WhenItsMechStepsIntoAJet()
        {
            var r = Yard(); var v = Vent0(r); var m = r.Mechs[0];
            Assert.IsTrue(OpenSpot(r, v, 45f, out float sx, out float sz));
            Put(r, m, v.X + 6f * Math.Sign(v.X - sx + 0.01f), v.Z);   // just outside the jet
            r.DevVentPhase(1); r.Step(null);                           // the cue: the jet starts in a second
            var s = Sniper(r, sx, sz);
            Ticks(r, 10);
            Assert.Greater(s.Wind, 0f, "winding on the mech");
            Put(r, m, v.X, v.Z);
            Ticks(r, 60);
            Assert.IsTrue(r.InSteam(m));
            Assert.AreEqual(1, Count(r, HlEv.SteamBlock));
            var sb = r.Events.First(e => e.Type == HlEv.SteamBlock); Assert.AreEqual(s.Id, sb.A); Assert.AreEqual(0, sb.B);
            Assert.AreEqual(0f, s.Wind, "the laser went dark");
            Assert.AreEqual(0, r.Events.Count(e => e.Type == HlEv.SniperShot && e.B == 1));
        }

        [Test] public void Coop_ASniperWindsOnTheMechInTheOpen_NotTheNearerOneInSteam()
        {
            var r = Yard(players: 2); var v = Vent0(r);
            Assert.IsTrue(OpenSpot(r, v, 45f, out float sx, out float sz));
            var a = r.Mechs[0]; var b = r.Mechs[1];
            Put(r, a, v.X, v.Z);
            float bx = v.X + (v.X - sx) * 0.3f, bz = v.Z + (v.Z - sz) * 0.3f;   // farther from the sniper, beyond the vent
            Put(r, b, bx, bz);
            r.DevVentPhase(2); r.Step(null);
            var s = Sniper(r, sx, sz);
            Ticks(r, 10);
            Assert.IsTrue(r.InSteam(a)); Assert.IsFalse(r.InSteam(b));
            Assert.Greater(s.Wind, 0f, "it winds");
            Assert.AreEqual(b.X, s.Ax, 0.01f); Assert.AreEqual(b.Z, s.Az, 0.01f);
        }

        [Test] public void ASniperWhoseOnlyMechSitsInSteam_IsBlind_AndDoesNotCountItTowardItsHop()
        {
            var r = Yard(); var v = Vent0(r); var m = r.Mechs[0];
            Assert.IsTrue(OpenSpot(r, v, 45f, out float sx, out float sz));
            Put(r, m, v.X, v.Z);
            r.DevVentPhase(2); r.Step(null);
            var s = Sniper(r, sx, sz);
            Ticks(r, (int)Math.Round(r.Tune.VentJet * Hz) - 10);
            Assert.IsTrue(r.InSteam(m));
            Assert.AreEqual(0f, s.T, "no blind time in steam");
            Assert.AreEqual(0f, s.Wind); Assert.AreEqual(0, Count(r, HlEv.SniperTell)); Assert.AreEqual(0, Count(r, HlEv.SniperCrouch));
        }

        [Test] public void AJetNeverHidesTheTruck()
        {
            var r = new Raid(RaidSpec.Convoy(2), 77, 1, true, 4);
            r.Step(null);
            r.DevVentPhase(2);
            Run(r, 2f);
            Assert.IsTrue(r.Vents.Any(v => v.Jetting));
            Assert.IsFalse(r.Events.Any(e => e.Type == HlEv.SteamHide && e.A < 0), "steam walks Mechs only: the truck is never in it");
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
