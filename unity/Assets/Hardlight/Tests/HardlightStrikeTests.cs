using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Strike (GDD-D129, build plan slice 5): plant, fuse, disarm, collapse, quiet bonus, double response, pickup and the final response.
    // Scripted frames on the Foundry district; one rule per test. Guards are cleared where a test is about the charge and not the alert.
    public class HardlightStrikeTests
    {
        const float Hz = 60f;
        static readonly PilotInput Use = new PilotInput { Ext = PilotInput.Use };

        static Raid Make(int districtSeed = 4, int players = 1, Action<MissionTune> tune = null, int alert = 2)
        {
            var spec = RaidSpec.Uplink(alert).With(s => { s.Kind = RaidKind.Strike; s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; if (tune != null) s.Tune = s.Tune.With(tune); });
            var r = new Raid(spec, 77, players, true, districtSeed);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            r.Step(null);   // the sites are laid out on the first tick
            return r;
        }

        static void Run(Raid r, float seconds, Func<int, PilotInput[]> inputs = null)
        {
            int n = (int)Math.Round(seconds * Hz);
            for (int i = 0; i < n && r.State == RaidState.Playing; i++) r.Step(inputs == null ? null : inputs(i));
        }

        static PilotInput[] Hold(Raid r) { var a = new PilotInput[r.Mechs.Count]; for (int i = 0; i < a.Length; i++) a[i] = Use; return a; }

        // Puts mech k on free floor within reach of the site's leg: the nearest spot (0.1 m steps out from the footprint's edge) that is not solid.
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

        static bool Plant(Raid r, int site, int k = 0)
        {
            if (!Near(r, site, 0, k)) return false;
            Run(r, r.Tune.PlantHold + 0.2f, i => Hold(r));
            return r.Strikes[site].State != StrikeSite.Open;
        }

        static readonly HlMoveTune Move = new HlMoveTune();

        static int Count(Raid r, HlEv t) { int n = 0; foreach (var e in r.Events) if (e.Type == t) n++; return n; }

        // ---- the sites

        [Test] public void ThreeSites_EachWithAGarrison_AndASupportChunk()
        {
            var r = Make();
            Assert.AreEqual(3, r.Strikes.Count); Assert.AreEqual(3, r.Garrisons.Count);
            foreach (var s in r.Strikes) { Assert.IsTrue(s.Chunks.All(c => c > 0), "support chunk"); Assert.That(r.Level.Mission.Strike[s.Id].SupportChunk, Is.GreaterThan(0)); }
            Assert.AreEqual(3, r.Strikes[0].Legs.Count, "the gallery has three legs");
            int[] n = new int[3]; foreach (var e in r.Enemies) if (e.Site >= 0) n[e.Site]++;
            WaveTable.Counts(r.Rules, 1, r.LevelNo, r.Plan, out int w1d, out int w1w, out _);   // GDD-D138: wave 1 holds a walker now, so read the table (was a literal 2)
            int half(int c) => c <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(c * r.Tune.GarrisonShare - 1e-4f));
            Assert.AreEqual(half(w1d) + half(w1w), n[0], "site 1: half of wave 1, no sniper"); Assert.IsFalse(r.Enemies.Any(e => e.Site == 0 && e.Kind == EnemyKind.Sniper));
            Assert.AreEqual(0, r.Enemies.Count(e => e.Site == 2 && e.Kind == EnemyKind.Bulwark), "GDD-D190: no Bulwark pair while Bulwarks are off");
            RaidFixtures.WithBulwarks(() => Assert.AreEqual(2, Make().Enemies.Count(e => e.Site == 2 && e.Kind == EnemyKind.Bulwark), "site 3 has the Bulwark pair with the switch on"));
            Assert.AreEqual(1, r.Enemies.Count(e => e.Site == 2 && e.Kind == EnemyKind.Sniper), "and a roof sniper");
            Assert.AreEqual(1, Count(r, HlEv.StrikeStart));
        }

        // ---- plant

        [Test] public void APlant_NeedsTheHold_AndReach()
        {
            var r = Make(); r.ClearEnemies();
            Assert.IsTrue(Near(r, 0, 0), "a free spot within reach of the leg");
            Run(r, r.Tune.PlantHold - 0.3f, i => Hold(r));
            Assert.AreEqual(StrikeSite.Open, r.Strikes[0].State, "not yet");
            Assert.AreEqual(0, Count(r, HlEv.ChargePlanted));
            Run(r, 0.5f, i => Hold(r));
            Assert.AreEqual(StrikeSite.Planted, r.Strikes[0].State);
            Assert.AreEqual(1, Count(r, HlEv.ChargePlanted));
            Assert.AreEqual(r.Tune.FuseTime, r.Strikes[0].Fuse, 0.6f);

            var r2 = Make(); r2.ClearEnemies(); Near(r2, 0, 0);
            r2.Mechs[0].X += 6f; r2.Mechs[0].Y = r2.FloorAt(r2.Mechs[0].X, r2.Mechs[0].Z, 2f, 6);   // out of reach
            Run(r2, 6f, i => Hold(r2));
            Assert.AreEqual(StrikeSite.Open, r2.Strikes[0].State, "out of PlantR");
        }

        // ---- GDD-D157 (2): each support keeps its own plant progress (built at its default, 2026-11-21)

        [Test] public void ThePlantNumbers()
        {
            Assert.AreEqual(0.5f, Raid.PlantDecay, "kept progress drains 0.5 s a second");
            Assert.AreEqual(4f, new MissionTune().PlantHold);
        }

        [Test] public void ShovedOffAtThreeSeconds_TwoSecondsAway_TwoMoreSecondsPlant()
        {
            var r = Make(); r.ClearEnemies(); Near(r, 0, 0);
            Run(r, 3f, i => Hold(r));
            Run(r, 2f);                                      // shoved off: 3 s drains 1 s in 2 s
            Assert.AreEqual(0f, r.PlantShare(0), "not holding: the mech's ring is empty");
            Assert.AreEqual(2f / r.Tune.PlantHold, r.PlantProgress(0), 0.01f, "the site keeps 2 s");
            Run(r, 1.9f, i => Hold(r));
            Assert.AreEqual(StrikeSite.Open, r.Strikes[0].State, "1.9 s back is not yet");
            Assert.Greater(r.PlantShare(0), 0.9f, "the ring picks up where it was");
            Run(r, 0.2f, i => Hold(r));
            Assert.AreEqual(StrikeSite.Planted, r.Strikes[0].State, "2 s back plants");
        }

        [Test] public void KeptProgress_DrainsToZero_InSixSecondsIdle()
        {
            var r = Make(); r.ClearEnemies(); Near(r, 0, 0);
            Run(r, 3f, i => Hold(r));
            Run(r, 5.5f); Assert.Greater(r.PlantProgress(0), 0f, "still draining at 5.5 s");
            Run(r, 0.6f); Assert.AreEqual(0f, r.PlantProgress(0), "gone by 6 s");
            Assert.AreEqual(0f, r.Strikes[0].Plant);
        }

        [Test] public void EX5_KeptProgress_IsCappedAtPlantHoldLessOne()
        {
            var r = Make(); r.ClearEnemies(); Near(r, 0, 0);
            Run(r, 3.9f, i => Hold(r));
            Run(r, 1f / Hz);
            Assert.LessOrEqual(r.Strikes[0].Plant, r.Tune.PlantHold - 1f, "let go at 3.9 s: kept at most 3 s");
        }

        [Test] public void TwoPilots_OnOneSite_DoNotStack()
        {
            var r = Make(4, 2); r.ClearEnemies();
            Assert.IsTrue(Near(r, 0, 0, 0)); Assert.IsTrue(Near(r, 0, 1, 1), "the second pilot at the gallery's second leg");
            Run(r, 2f, i => Hold(r));
            Assert.AreEqual(StrikeSite.Open, r.Strikes[0].State, "two pilots for 2 s are not 4 s");
            Assert.AreEqual(0.5f, r.PlantProgress(0), 0.01f, "one hold's worth");
            Assert.AreEqual(r.PlantShare(0), r.PlantShare(1), 1e-4f, "both rings show the site's progress");
        }

        [Test] public void Sites_KeepTheirProgressApart()
        {
            var r = Make(4, 2); r.ClearEnemies();
            Assert.IsTrue(Near(r, 0, 0, 0)); Assert.IsTrue(Near(r, 1, 0, 1));
            Run(r, 2f, i => Hold(r));
            Assert.AreEqual(0.5f, r.PlantProgress(0), 0.01f); Assert.AreEqual(0.5f, r.PlantProgress(1), 0.01f);
            Run(r, 1f, i => new[] { new PilotInput(), Use });   // pilot 0 lets go; pilot 1 holds on
            Assert.AreEqual(1.5f / r.Tune.PlantHold, r.PlantProgress(0), 0.01f, "site 1 drains");
            Assert.AreEqual(3f / r.Tune.PlantHold, r.PlantProgress(1), 0.01f, "site 2 grows");
            Assert.AreEqual(0f, r.PlantProgress(2), "site 3 untouched");
        }

        [Test] public void EX6_APlant_ADisarm_AndAGoneSupport_ClearTheProgress()
        {
            var r = Make(); r.ClearEnemies();
            Assert.IsTrue(Plant(r, 1)); var s = r.Strikes[1];
            Assert.AreEqual(0f, s.Plant, "a plant clears it");
            var foe = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X, r.Mechs[0].Z);
            foe.Stag = 1e6f; foe.Cd = 99; foe.Dropping = false; foe.Y = r.Mechs[0].Y;
            r.Mechs[0].X -= 30f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, r.Tune.DisarmHold + 0.5f);
            Assert.AreEqual(StrikeSite.Open, s.State); Assert.AreEqual(0f, s.Plant, "a disarm starts the plant afresh");

            var g = Make(); g.ClearEnemies(); Near(g, 1, 0);
            Run(g, 2f, i => Hold(g)); Run(g, 0.1f);
            var gs = g.Strikes[1]; Assert.Greater(gs.Plant, 1f);
            g.District.Collapse(gs.Chunks.Where(id => id >= 0).Select(id => g.District.Chunks[id]).ToList(), 0, true);   // GDD-D164: gunfire can't break a support, so a sabotage collapse takes them away
            g.Mechs[0].X -= 40f; g.Mechs[0].Y = g.FloorAt(g.Mechs[0].X, g.Mechs[0].Z, 2f, 6);
            Run(g, 3f);
            Assert.AreEqual(StrikeSite.Blown, gs.State); Assert.AreEqual(0f, gs.Plant, "a site gone from Open keeps nothing");
        }

        // ---- fuse and collapse

        [Test] public void TheFuse_BringsTheSupportDown_AsACollapse()
        {
            var r = Make(); r.ClearEnemies();
            Assert.IsTrue(Plant(r, 1));
            var c = r.District.Chunks[r.Strikes[1].Chunks[0]];
            Run(r, r.Tune.FuseTime - 2f);
            Assert.AreEqual(ChunkState.Standing, c.State, "still up before the fuse ends");
            Assert.Greater(Count(r, HlEv.FuseTick), 10, "a tick a second");
            r.Mechs[0].X -= 20f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, 2.5f);
            Assert.AreEqual(StrikeSite.Blown, r.Strikes[1].State); Assert.AreEqual(1, Count(r, HlEv.ChargeBlown));
            Assert.AreNotEqual(ChunkState.Standing, c.State, "the support let go");
            Assert.Greater(Count(r, HlEv.ChunkCreak), 1, "and what rests on the chimney's base creaks with it");
            Run(r, 12f);
            Assert.Greater(Count(r, HlEv.ChunkLanded), 0, "it fell and landed");
        }

        [Test] public void TheGalleryComesDown_OnAllThreeLegs()
        {
            var r = Make(); r.ClearEnemies();
            Assert.IsTrue(Plant(r, 0));
            r.Mechs[0].X = r.Strikes[0].LegX(0) - 30f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, r.Tune.FuseTime + 1f);
            foreach (int id in r.Strikes[0].Chunks) Assert.AreNotEqual(ChunkState.Standing, r.District.Chunks[id].State);
        }

        // The first street spot (floor 1, room to stand) in the chimney's fall rect, past the stack and from x on.
        static bool LaneSpot(Raid r, float rad, float h, float from, out float x, out float z)
        {
            var f = r.ChimneyLane; var st = r.Level.Foundry.Profile.Stack;
            for (int cx = Math.Max(st.X1 + 6, (int)Math.Ceiling(from)); cx < f.X1 - 3; cx++)
            {
                x = cx + 0.5f; z = (f.Z0 + f.Z1) * 0.5f;
                if (r.FloorAt(x, z, rad, 4) == 1 && !r.Blocked(x, z, 1, rad, h)) return true;
            }
            x = z = 0; return false;
        }

        [Test] public void TheCollapse_HurtsWhenThePiecesLand_ExactlyOncePerMech()
        {
            var r = Make(2, 1, t => t.GuardSight = 0.5f); r.ClearEnemies();   // the guards beside the mech do not see it: nothing else drops or disarms
            Assert.IsTrue(Plant(r, 1));
            var s = r.Strikes[1];
            var m = r.Mechs[0]; float a0 = m.Armor;
            // site 2's charge lays the chimney down along its fall (Foundry hazards): the foe and the mech stand in that lane
            float mr = new HlMoveTune().MechRadius, mh = new HlMoveTune().MechHeight;
            Assert.IsTrue(LaneSpot(r, HlTune.WalkerRadius, HlTune.WalkerHeight, 0, out float fx, out float fz), "street floor in the chimney's fall");
            Assert.IsTrue(LaneSpot(r, mr, mh, fx + HlTune.WalkerRadius + mr + 1f, out float mx, out float mz), "room for the mech beside it");
            var foe = r.SpawnAt(EnemyKind.Walker, false, fx, fz);
            foe.Dropping = false; foe.Y = 1; foe.Stag = 1e6f; foe.Cd = 99; foe.Site = s.Id;   // a guard at its post: it neither walks off nor disarms
            m.X = mx; m.Z = mz; m.Y = 1; m.Vx = m.Vz = m.Vy = 0;
            Run(r, r.Tune.FuseTime - 0.5f);
            Assert.AreEqual(a0, m.Armor, "nothing hurts before the pieces land (the blast itself does no damage)"); Assert.IsTrue(foe.Alive);
            Run(r, 0.6f);                                       // the fuse ends: creak, not yet a fall
            Assert.AreEqual(1, Count(r, HlEv.ChargeBlown)); Assert.AreEqual(a0, m.Armor, "still intact while it creaks"); Assert.IsTrue(foe.Alive);
            Run(r, 6f);
            Assert.Greater(Count(r, HlEv.ChunkLanded), 0);
            Assert.IsFalse(foe.Alive, "crushed under the landing");
            Assert.AreEqual(r.Tune.ChargeMechDmg, a0 - m.Armor, 0.01f, "a mech under the collapse takes ChargeMechDmg, once, in place of LandMechDmg");
        }

        // GDD-D164: a support falls only to its charge. Fire on the chimney's base leaves it standing at full health and the site open, unpaid.
        [Test] public void ASupportShotBeforePlanting_Holds_AndTheSiteStaysOpen()
        {
            var r = Make(4, 1, t => t.FuseTime = 1f); r.ClearEnemies();
            var s = r.Strikes[1]; var c = r.District.Chunks[s.Chunks[0]];
            Assert.IsFalse(r.District.Damage(c.MinX, c.MinY, c.MinZ, 1e9f, 0), "fire on the chimney's base breaks nothing");
            Assert.AreEqual(ChunkState.Standing, c.State); Assert.AreEqual(c.MaxHp, c.Hp);
            r.Mechs[0].X -= 40f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, 0.5f);
            Assert.AreEqual(StrikeSite.Open, s.State); Assert.AreEqual(0, r.StrikeBlown); Assert.AreEqual(0, r.Mechs[0].Scrap, "nothing paid");
        }

        [Test] public void ACharge_MarksTheNavDirty_SoTheFallenSiteIsRebaked()
        {
            var r = Make(4, 1, t => t.FuseTime = 1f); r.ClearEnemies();
            int Alive() { int n = 0; for (int i = 0; i < r.Nav.Count; i++) if (r.Nav.Alive[i]) n++; return n; }
            int before = Alive();
            Assert.IsTrue(Plant(r, 1)); r.Mechs[0].X -= 40f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            bool dirty = false;
            for (int i = 0; i < 20 * 60 && !dirty; i++) { r.Step(null); dirty |= r.District.NavDirty.Count > 0 || Alive() != before; }
            Run(r, 10f);
            Assert.IsTrue(dirty, "the collapse changed the nav (a rebake ran over the fallen site)");
        }

        [Test] public void EverySupportChunk_IsARectangleOnTheGround_SoReachToItsBoxIsReachToItsCells()
        {
            foreach (int seed in new[] { 1, 2, 3, 4 })
            {
                var r = Make(seed);
                foreach (var s in r.Strikes)
                    foreach (int id in s.Chunks)
                    {
                        var c = r.District.Chunks[id]; var cols = new HashSet<int>();
                        foreach (int i in c.Cells) cols.Add(i % r.District.Grid.W + 100000 * ((i / r.District.Grid.W) % r.District.Grid.D));
                        Assert.AreEqual((c.MaxX - c.MinX + 1) * (c.MaxZ - c.MinZ + 1), cols.Count, "seed " + seed + " site " + s.Id + ": a box test over-reaches a non-convex footprint");
                    }
            }
        }

        // ---- disarm

        [Test] public void AnEnemyOnTheCharge_DisarmsIt_InDisarmHold()
        {
            var r = Make(); r.ClearEnemies();
            Assert.IsTrue(Plant(r, 1));
            var s = r.Strikes[1];
            var foe = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X, r.Mechs[0].Z);   // where the planter stood: free floor within reach
            foe.Stag = 1e6f; foe.Cd = 99; foe.Dropping = false; foe.Y = r.Mechs[0].Y;
            r.Mechs[0].X -= 30f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, r.Tune.DisarmHold - 0.5f);
            Assert.AreEqual(StrikeSite.Planted, s.State, "not yet");
            Run(r, 1f);
            Assert.AreEqual(StrikeSite.Open, s.State); Assert.AreEqual(1, Count(r, HlEv.ChargeDisarmed)); Assert.AreEqual(1, Count(r, HlEv.DisarmStart));
            Assert.AreEqual(0, Count(r, HlEv.ChargeBlown));
        }

        [Test] public void AHoveringDrone_DoesNotDisarm()
        {
            var r = Make(); r.ClearEnemies();
            Assert.IsTrue(Plant(r, 1));
            var d = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X, r.Mechs[0].Z); d.Dropping = false; d.Stag = 1e6f; d.Cd = 99; d.Y = r.Mechs[0].Y + 3;
            r.Mechs[0].X -= 30f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, 6f);
            Assert.AreEqual(StrikeSite.Planted, r.Strikes[1].State, "only an enemy on the ground at the charge disarms");
        }

        [Test] public void AGuardAtItsPost_DoesNotDisarm()
        {
            var r = Make(); r.ClearEnemies();
            Assert.IsTrue(Plant(r, 1));
            var s = r.Strikes[1];
            r.AddGuard(s.G, EnemyKind.Walker, false, s.LegX(0) + 1.5f, r.FloorAt(s.LegX(0) + 1.5f, s.LegZ(0), 2f, 6), s.LegZ(0)).Cd = 99;
            r.Mechs[0].X -= 30f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, 6f);
            Assert.AreEqual(StrikeSite.Planted, s.State);
        }

        // ---- pay

        [Test] public void TheQuietBonus_PaysOncePerSite_AndNotAfterAnAlert()
        {
            var r = Make(); r.ClearEnemies();
            int s0 = r.Mechs[0].Scrap;
            Assert.IsTrue(Plant(r, 0));
            Assert.AreEqual(s0 + r.Rules.QuietPay, r.Mechs[0].Scrap, "planted with no alert");
            Assert.AreEqual(1, Count(r, HlEv.QuietBonus));
            // disarm by hand and plant again: no second bonus
            r.Strikes[0].State = StrikeSite.Open;
            Assert.IsTrue(Plant(r, 0));
            Assert.AreEqual(1, Count(r, HlEv.QuietBonus), "once a site");

            var q = Make(); q.ClearEnemies();
            q.Strikes[1].G.Alerts = 1;   // an alert was raised at site 2 (it has calmed since)
            int b = q.Mechs[0].Scrap;
            Assert.IsTrue(Plant(q, 1));
            Assert.AreEqual(b, q.Mechs[0].Scrap); Assert.AreEqual(0, Count(q, HlEv.QuietBonus));
        }

        [Test] public void TheBlast_PaysChargePay_ToEachLivingMech()
        {
            var r = Make(players: 2); r.ClearEnemies();
            Assert.IsTrue(Plant(r, 1));
            r.Mechs[1].X = r.Mechs[0].X - 40f; r.Mechs[1].Y = r.FloorAt(r.Mechs[1].X, r.Mechs[1].Z, 2f, 6);
            int a = r.Mechs[0].Scrap, b = r.Mechs[1].Scrap;
            r.Mechs[0].X -= 30f; r.Mechs[0].Y = r.FloorAt(r.Mechs[0].X, r.Mechs[0].Z, 2f, 6);
            Run(r, r.Tune.FuseTime + 0.5f);
            Assert.AreEqual(a + r.Rules.ChargePay, r.Mechs[0].Scrap); Assert.AreEqual(b + r.Rules.ChargePay, r.Mechs[1].Scrap);
        }

        // ---- double response

        [Test] public void ASecondAlert_DoublesTheSitesResponse()
        {
            var r = Make(); r.ClearEnemies();
            var g = r.Strikes[0].G;
            g.Alerts = 1; Run(r, 0.1f);
            Assert.AreEqual(1f, g.Mul);
            g.Alerts = 2; Run(r, 0.1f);
            Assert.AreEqual(2f, g.Mul); Assert.AreEqual(1f, r.Strikes[1].G.Mul, "only that site");
        }

        // ---- the pickup

        // Plants and blows every site quickly (a 1 s fuse) from a spot near each leg, then returns the raid at the last blast.
        static Raid AllBlown(int districtSeed, int[] order, int players = 1)
        {
            var r = Make(districtSeed, players, t => t.FuseTime = 1f); r.ClearEnemies();
            foreach (int i in order)
            {
                Assert.IsTrue(Plant(r, i), "plant site " + i + " on seed " + districtSeed);
                var m = r.Mechs[0]; m.X += 25f; m.Y = r.FloorAt(m.X, m.Z, 2f, 6);   // out of the footprint
                Run(r, 1.5f);
                Assert.AreEqual(StrikeSite.Blown, r.Strikes[i].State);
            }
            return r;
        }

        [Test] public void TheLastBlast_LightsThePickup_AndDropsOneFinalResponse()
        {
            var r = Make(4, 1, t => t.FuseTime = 1f); r.ClearEnemies();
            Assert.IsFalse(r.PickupOn);
            foreach (int i in new[] { 2, 0, 1 })
            {
                Assert.IsTrue(Plant(r, i)); var m = r.Mechs[0]; m.X += 25f; m.Y = r.FloorAt(m.X, m.Z, 2f, 6);
                Run(r, 1.5f);
                Assert.AreEqual(i == 1, r.PickupOn, "lit only after the last blast");
            }
            var M = r.Level.Mission;
            Assert.AreEqual(M.Pickup[0] + 0.5f, r.PickupX); Assert.AreEqual(1, Count(r, HlEv.PickupLit));
            Assert.AreEqual(1, Count(r, HlEv.FinalResponse), "once");
            WaveTable.Counts(r.Rules, 3, r.LevelNo, null, out int d, out int w, out int e); WaveTable.Roster(r.Rules, 3, r.LevelNo, out int sn, out int ti, out int bw);
            var fin = r.Events.First(x => x.Type == HlEv.FinalResponse);
            Assert.AreEqual(d + w + e + sn + ti + bw, fin.A, "wave 3's size");
            Assert.Greater(r.Enemies.Count(x => x.Alive), 0);
            foreach (var s in r.Strikes) Assert.Greater(Math.Sqrt((r.PickupX - s.G.X) * (r.PickupX - s.G.X) + (r.PickupZ - s.G.Z) * (r.PickupZ - s.G.Z)), 60.0, "the pickup is far from every site");
            Run(r, 30f);
            Assert.AreEqual(1, Count(r, HlEv.FinalResponse), "never again");
        }

        [Test] public void HoldingAtThePickup_Extracts_AfterPickupHold()
        {
            var r = AllBlown(4, new[] { 0, 1, 2 }); r.ClearEnemies();
            var m = r.Mechs[0]; m.X = r.PickupX - 2f; m.Z = r.PickupZ; m.Y = r.FloorAt(m.X, m.Z, 2f, 8);
            Run(r, r.Tune.PickupHold - 0.4f, i => Hold(r));
            Assert.AreEqual(RaidState.Playing, r.State);
            Run(r, 0.6f, i => Hold(r));
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(1, Count(r, HlEv.Extracted));
        }

        [Test] public void NoPickup_BeforeTheLastBlast()
        {
            var r = Make(); r.ClearEnemies();
            var m = r.Mechs[0]; m.X = r.Level.Mission.Pickup[0]; m.Z = r.Level.Mission.Pickup[2]; m.Y = r.FloorAt(m.X, m.Z, 2f, 8);
            Run(r, 5f, i => Hold(r));
            Assert.AreEqual(RaidState.Playing, r.State);
        }

        // ---- any order, any seed

        static readonly int[][] Orders = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };

        static void CompleteStrike(int seed)
        {
            var r = AllBlown(seed, Orders[seed % Orders.Length]); r.ClearEnemies();
            Assert.IsTrue(r.PickupOn, "seed " + seed);
            var m = r.Mechs[0]; m.X = r.PickupX - 2f; m.Z = r.PickupZ; m.Y = r.FloorAt(m.X, m.Z, 2f, 8);
            Run(r, r.Tune.PickupHold + 0.5f, i => Hold(r));
            Assert.AreEqual(RaidState.Extracted, r.State, "seed " + seed);
        }

        [TestCase(1), TestCase(2), TestCase(3)] public void AScriptedStrike_Completes_InAnyOrder(int seed) => CompleteStrike(seed);

        [Test, Explicit("the 20-seed sweep: about 30 s a seed"), Category("StrikeSweep")]
        public void Sweep_Seeds1To20() { for (int s = 1; s <= 20; s++) CompleteStrike(s); }

        // ---- co-op: the same inputs give the same hash on two machines, and the Strike state is in it

        [Test] public void CoopStrike_ReplaysToTheSameHash()
        {
            ulong Play()
            {
                var r = Make(4, 2, t => t.FuseTime = 2f); r.ClearEnemies();
                Near(r, 1, 0, 0); Near(r, 1, 0, 1, 3.8f);
                Run(r, 6f, i => Hold(r));
                Run(r, 4f);
                return r.StateHash();
            }
            Assert.AreEqual(Play(), Play());
            var a = Make(4, 2, t => t.FuseTime = 2f); a.ClearEnemies(); var h0 = a.StateHash();
            Near(a, 1, 0, 0); Run(a, 6f, i => Hold(a));
            Assert.AreNotEqual(h0, a.StateHash());
        }

        [Test] public void AnUplinkRaid_HashesNoStrikeState()
        {
            var a = new Raid(RaidSpec.Uplink(1), 77, 1, true); var b = new Raid(77, 1, true);
            for (int i = 0; i < 300; i++) { a.Step(null); b.Step(null); }
            Assert.AreEqual(0, a.Strikes.Count); Assert.AreEqual(b.StateHash(), a.StateHash(), "an Uplink raid hashes as the old constructor's");
        }
    }
}
