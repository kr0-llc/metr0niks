using System.Linq;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Dao pays for propaganda (GDD-D135 and TDD-D43, Proposed; BOARD.md plan items 1 to 6): the target rules. One rule per test. The sim
    // tests build their targets by hand (integer decimetre boxes); the list built from the board placement is tested in
    // HardlightPropagandaListTests below (Unity only: it needs the dressing).
    public class HardlightPropagandaTests
    {
        static PropTarget Box(float x0, float y0, float z0, float x1, float y1, float z1, int chunk = 0, int place = 0) => new PropTarget
        {
            Lx = (int)System.Math.Floor(x0 * 10), Ly = (int)System.Math.Floor(y0 * 10), Lz = (int)System.Math.Floor(z0 * 10),
            Hx = (int)System.Math.Ceiling(x1 * 10), Hy = (int)System.Math.Ceiling(y1 * 10), Hz = (int)System.Math.Ceiling(z1 * 10),
            Chunk = chunk, Place = place, By = -1,
        };

        static Raid Quiet(int players = 1) => new Raid(HlTune.Seed, players, waves: false);

        // a 12 m cube of open air straddling mech m's forward line, d metres ahead (the street east of the insertion is open)
        static PropTarget Ahead(Mech m, float d, float half = 6f)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            float cx = m.X + fx * d, cz = m.Z + fz * d;
            return Box(cx - half, m.Y, cz - half, cx + half, m.Y + 20f, cz + half);
        }

        static PilotInput Fire(Mech m)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, PilotInput.Fire);
        }

        static List<HlEvent> Downs(Raid r) => r.Events.FindAll(e => e.Type == HlEv.PropagandaDown);

        // fire until the first PropagandaDown (or 2 s), collecting every PropagandaDown seen
        static List<HlEvent> FireUntilDown(Raid r, int shooter, int ticks = 120)
        {
            var seen = new List<HlEvent>();
            for (int t = 0; t < ticks && seen.Count == 0; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) inp[i] = i == shooter ? Fire(r.Mechs[i]) : PilotInput.Make(0, 0, r.Mechs[i].X + 40, r.Mechs[i].Y + HlTune.EyeHeight, r.Mechs[i].Z, 0);
                r.Events.Clear(); r.Step(inp); seen.AddRange(Downs(r));
            }
            return seen;
        }

        // ---- the slab test

        [Test] public void Slab_ARayThroughTheBox_Hits()
        {
            var b = Box(10, 0, -1, 11, 2, 1);
            Assert.IsTrue(Raid.PropSlab(0, 1, 0, 1, 0, 0, 50, b));
        }

        [Test] public void Slab_ARayAlongTheFace_Hits()
        {
            var b = Box(10, 0, -1, 11, 2, 1);
            Assert.IsTrue(Raid.PropSlab(10, 1, -5, 0, 0, 1, 50, b));   // in the plane x = 10, the box's face
        }

        [Test] public void Slab_ARayBesideTheBox_OrStoppingShortOfIt_Misses()
        {
            var b = Box(10, 0, -1, 11, 2, 1);
            Assert.IsFalse(Raid.PropSlab(0, 1, 3, 1, 0, 0, 50, b));     // 2 m to the side
            Assert.IsFalse(Raid.PropSlab(0, 1, 0, 1, 0, 0, 9.5f, b));   // stops 0.5 m short
        }

        // ---- EX-7: flush posters are padded on the street side only

        [Test] public void PadFlush_PadsTheStreetSideAndNeverReachesIntoTheWall()
        {
            var t = PropTarget.PadFlush(Box(100, 2, 0, 100.05f, 4, 3), 0, 1000, 4);   // a face looking +x off the wall plane x = 100
            Assert.AreEqual(1000, t.Lx); Assert.AreEqual(1004, t.Hx);
            var w = PropTarget.PadFlush(Box(99.95f, 2, 0, 100, 4, 3), 1, 1000, 4);   // a face looking -x
            Assert.AreEqual(996, w.Lx); Assert.AreEqual(1000, w.Hx);
        }

        [Test] public void AGrazingRayAlongAWall_DoesNotTearTheWholeRow()
        {
            var r = Quiet(); var row = new List<PropTarget>();
            for (int i = 0; i < 6; i++) row.Add(PropTarget.PadFlush(Box(100, 2, i * 4, 100.05f, 4, i * 4 + 3), 0, 1000, 4));
            r.SetPropaganda(row);
            r.propRay(0, 100.6f, 3, -10, 0, 0, 1, 60);   // 0.6 m off the wall, along it: outside the 0.4 m pad
            r.propRay(0, 99.8f, 3, -10, 0, 0, 1, 60);    // inside the wall (a rail slug): the pad does not reach in
            Assert.AreEqual(0, Downs(r).Count);
            r.propRay(0, 130f, 3, 5, -1, 0, 0, 30);      // a shot that stops on the wall face (x = 100) crosses the pad: one poster
            Assert.AreEqual(1, Downs(r).Count); Assert.AreEqual(1, Downs(r)[0].A);
        }

        // ---- the mortar's splash tears too (GDD-D135: one hit from any weapon; protocol 43)

        [Test] public void Sphere_ReachesABoxInsideTheRadius_AndMissesOneOutsideIt()
        {
            var b = Box(10, 0, -1, 11, 2, 1);
            Assert.IsTrue(Raid.PropSphere(8.5f, 1, 0, 1.6f, b), "1.5 m from the near face, radius 1.6");
            Assert.IsTrue(Raid.PropSphere(10.5f, 1, 0, 0.1f, b), "the centre inside the box");
            Assert.IsFalse(Raid.PropSphere(8.5f, 1, 0, 1.4f, b), "1.5 m away, radius 1.4");
            Assert.IsFalse(Raid.PropSphere(9.5f, 3.5f, 2.5f, 1.5f, b), "off the corner: 0.5, 1.5 and 1.5 m is 2.18 m");
        }

        [Test] public void APropBlast_TearsTheBoardsItReaches_CreditedToTheShooter()
        {
            var r = Quiet();
            r.SetPropaganda(new[] { Box(10, 0, -1, 11, 2, 1), Box(30, 0, -1, 31, 2, 1) });
            int before = r.Mechs[0].Scrap;
            r.propBlast(0, 9f, 1f, 0f, r.Move.MortarSplash);
            var downs = Downs(r);
            Assert.AreEqual(1, downs.Count, "only the near board"); Assert.AreEqual(0, downs[0].A); Assert.AreEqual(0, downs[0].B);
            Assert.IsTrue(r.Propaganda[0].Down); Assert.IsFalse(r.Propaganda[1].Down);
            Assert.AreEqual(before + HlTune.PropPay, r.Mechs[0].Scrap);
        }

        [Test] public void APropBlast_NeverTearsABoardTwice()
        {
            var r = Quiet();
            r.SetPropaganda(new[] { Box(10, 0, -1, 11, 2, 1) });
            r.propBlast(0, 10.5f, 1f, 0f, 2f); r.propBlast(0, 10.5f, 1f, 0f, 2f);
            Assert.AreEqual(1, Downs(r).Count);
        }

        [Test] public void AMortarShellLanding_TearsTheBoardUnderIt()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Box(m.X + 20, m.Y, m.Z - 0.5f, m.X + 21, m.Y + 2, m.Z + 0.5f) });
            r.Shells.Add(new Shell { X = m.X + 19.5f, Y = m.Y + 1f, Z = m.Z, T = 0.001f, By = 0, Idx = 0 });
            r.Events.Clear(); r.Step(new[] { PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0) });
            var downs = Downs(r);
            Assert.AreEqual(1, downs.Count, "the splash tears the board"); Assert.AreEqual(0, downs[0].B);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.MortarImpact));
        }

        [Test] public void AMortarShellOnTwoBoards_IsDeterministic_SameBoardsTornSameHash()
        {
            Raid Run()
            {
                var r = Quiet(); var m = r.Mechs[0];
                r.SetPropaganda(new[] { Box(m.X + 20, m.Y, m.Z - 0.5f, m.X + 21, m.Y + 2, m.Z + 0.5f), Box(m.X + 20, m.Y, m.Z + 1.5f, m.X + 21, m.Y + 2, m.Z + 2.5f), Box(m.X + 60, m.Y, m.Z, m.X + 61, m.Y + 2, m.Z + 1) });
                r.Shells.Add(new Shell { X = m.X + 19.5f, Y = m.Y + 1f, Z = m.Z + 1f, T = 0.001f, By = 0, Idx = 0 });
                r.Events.Clear(); r.Step(new[] { PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0) });
                return r;
            }
            var a = Run(); var b = Run();
            Assert.AreEqual(2, Downs(a).Count, "one shell, both boards in the splash; the far one stands");
            CollectionAssert.AreEqual(Downs(a).Select(d => d.B).ToArray(), Downs(b).Select(d => d.B).ToArray(), "the same boards torn");
            Assert.AreEqual(a.PropagandaCuts(0), b.PropagandaCuts(0));
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        // ---- the minigun tears and Dao pays

        [Test] public void AMinigunRay_AtAPosterOnAWall_TearsItAndPaysTheShooter1()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Raid.Muzzle(m, out float mx, out float my, out float mz, r.Move);
            if (!r.District.Ray(mx, my, mz, 1, 0, 0, 300, out int hx, out _, out _, out _)) Assert.Inconclusive("no wall east of the insertion");
            var poster = PropTarget.PadFlush(Box(hx, my - 3, mz - 3, hx, my + 3, mz + 3), 1, hx * 10, 4);   // on the wall's west face
            r.SetPropaganda(new[] { poster });
            int before = m.Scrap;
            var downs = new List<HlEvent>();
            for (int t = 0; t < 120 && downs.Count == 0; t++)
            {
                r.Events.Clear(); r.Step(new[] { PilotInput.Make(0, 0, hx, my, mz, PilotInput.Fire) }); downs.AddRange(Downs(r));
            }
            Assert.AreEqual(1, downs.Count, "the poster on the wall the shot stopped on");
            Assert.AreEqual(0, downs[0].B); Assert.AreEqual(HlTune.PropPay, (int)downs[0].V);
            Assert.AreEqual(before + HlTune.PropPay, m.Scrap);
            Assert.IsTrue(r.Propaganda[0].Down);
            Assert.AreEqual(1, r.Stats.Total(0).Propaganda); Assert.AreEqual(HlTune.PropPay, r.Stats.Total(0).ScrapPropaganda);
        }

        [Test] public void InCoop_TheCreditGoesToTheShooter_NotThePartner()
        {
            var r = Quiet(2); var shooter = r.Mechs[1];
            r.SetPropaganda(new[] { Ahead(shooter, 12f, 3f) });
            int partner = r.Mechs[0].Scrap, mine = shooter.Scrap;
            var downs = FireUntilDown(r, 1);
            Assert.AreEqual(1, downs.Count); Assert.AreEqual(1, downs[0].B);
            Assert.AreEqual(mine + HlTune.PropPay, shooter.Scrap); Assert.AreEqual(partner, r.Mechs[0].Scrap);
            Assert.AreEqual(0, r.Stats.Total(0).Propaganda); Assert.AreEqual(1, r.Stats.Total(1).Propaganda);
        }

        [Test] public void ThePay_StopsAtTheCap_WhileTheTallyCountsOn()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var list = new List<PropTarget>();
            for (int i = 0; i < HlTune.PropCap + 5; i++) list.Add(Ahead(m, 10f + i * 0.2f, 3f));   // 25 boards stacked on one line: one shot tears them all
            r.SetPropaganda(list);
            int before = m.Scrap;
            var downs = FireUntilDown(r, 0);
            Assert.AreEqual(HlTune.PropCap + 5, downs.Count);
            Assert.AreEqual(before + HlTune.PropCap * HlTune.PropPay, m.Scrap);
            Assert.AreEqual(HlTune.PropCap + 5, r.Stats.Total(0).Propaganda);
            Assert.AreEqual(HlTune.PropCap, r.PropagandaPaid(0));
            Assert.AreEqual(0f, downs[downs.Count - 1].V, "a board past the cap pays nothing");
        }

        [Test] public void ADownBoard_NeverPaysTwice()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Ahead(m, 12f, 3f) });
            FireUntilDown(r, 0);
            int after = m.Scrap;
            Assert.AreEqual(0, FireUntilDown(r, 0, 30).Count);
            Assert.AreEqual(after, m.Scrap);
        }

        // ---- a chunk's boards fall with it

        static Chunk AStandingBlock(Raid r)
        {
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Block && c.State == ChunkState.Standing) return c;
            Assert.Fail("no standing block"); return null;
        }

        [Test] public void AChunkBreak_CreditsItsLastBy()
        {
            var r = Quiet(2); var c = AStandingBlock(r);
            r.SetPropaganda(new[] { Box(0, 0, 0, 1, 1, 1, c.Id) });
            int before = r.Mechs[1].Scrap;
            c.LastBy = 1; r.District.Break(c);
            Assert.IsTrue(r.Propaganda[0].Down); Assert.AreEqual(1, r.Propaganda[0].By);
            Assert.AreEqual(before + HlTune.PropPay, r.Mechs[1].Scrap);
        }

        [Test] public void AnEnemysBreak_PaysNobody()
        {
            var r = Quiet(); var c = AStandingBlock(r);
            r.SetPropaganda(new[] { Box(0, 0, 0, 1, 1, 1, c.Id) });
            int before = r.Mechs[0].Scrap;
            c.LastBy = -1; r.District.Break(c);
            Assert.IsTrue(r.Propaganda[0].Down); Assert.AreEqual(-1, r.Propaganda[0].By);
            Assert.AreEqual(before, r.Mechs[0].Scrap); Assert.AreEqual(0, r.Stats.Total(0).Propaganda);
        }

        // a chunk to break and a chunk that breaking it brings down: the pillars under a cap beam (the cap creaks, then falls without itself
        // breaking)
        static (int broken, int falls) AFallPair()
        {
            foreach (var c in Quiet().District.Chunks)
                if (c.Kind == ChunkKind.Cap && c.Holds.Count > 0) return (c.Holds[0], c.Id);
            Assert.Inconclusive("no cap beam in the district"); return (0, 0);
        }

        static List<HlEvent> FallOf(int broken, int falls, int lastBy, out Raid r)
        {
            r = Quiet(2);
            r.SetPropaganda(new[] { Box(0, 0, 0, 1, 1, 1, falls) });
            foreach (int id in new List<int>(r.District.Chunks[falls].Holds))   // both its pillars: one alone still holds the cap
            { var k = r.District.Chunks[id]; if (k.State != ChunkState.Standing) continue; k.LastBy = lastBy; r.District.Break(k); }
            if (r.District.Chunks[falls].State != ChunkState.Creaking) Assert.Inconclusive("the cap did not creak when its pillars broke");
            var seen = new List<HlEvent>();
            for (int t = 0; t < 180 && seen.Count == 0; t++)
            {
                r.Events.Clear();
                r.Step(new[] { PilotInput.Make(0, 0, r.Mechs[0].X + 40, r.Mechs[0].Y + HlTune.EyeHeight, r.Mechs[0].Z, 0), PilotInput.Make(0, 0, r.Mechs[1].X + 40, r.Mechs[1].Y + HlTune.EyeHeight, r.Mechs[1].Z, 0) });
                seen.AddRange(Downs(r));
            }
            return seen;
        }

        [Test] public void AChunkThatFalls_PaysThePilotWhoBroughtItDown()
        {
            var (broken, falls) = AFallPair();
            var seen = FallOf(broken, falls, 1, out var r);
            Assert.AreEqual(1, seen.Count, "the board on the chunk that fell; cap " + r.District.Chunks[falls].State + " tick " + r.Tick + " fallen " + r.District.Fallen);
            Assert.AreEqual(1, seen[0].B); Assert.AreEqual(1, r.Stats.Total(1).Propaganda);
            Assert.AreEqual(HlTune.PropPay, r.PropagandaPaid(1));
        }

        [Test] public void AnEnemyCausedCollapse_CreditsNobody()
        {
            var (broken, falls) = AFallPair();
            var seen = FallOf(broken, falls, -1, out var r);
            Assert.AreEqual(1, seen.Count);
            Assert.AreEqual(-1, seen[0].B); Assert.AreEqual(0, r.PropagandaPaid(0)); Assert.AreEqual(0, r.PropagandaPaid(1));
        }

        [Test] public void AReplay_WithTheRaidsList_MatchesTheLiveHash()
        {
            var r = Quiet(); var log = new InputLog(HlTune.Seed, 1);
            r.SetPropaganda(new[] { Ahead(r.Mechs[0], 12f, 3f) });
            for (int t = 0; t < 30; t++) { var f = new[] { Fire(r.Mechs[0]) }; log.Record(f); r.Step(f); }
            Assert.IsTrue(r.Propaganda[0].Down);
            Assert.AreEqual(r.StateHash(), log.Replay(waves: false, props: r.Propaganda).StateHash());
        }

        // ---- the campaign: the tally banks where scrap banks (TDD-D43)

        [Test] public void AnExtract_AddsTheRaidsBoardsToTorn()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Ahead(m, 12f, 3f) });
            FireUntilDown(r, 0);
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Save.Records.Torn = 5;
            c.Advance(r, 0);
            Assert.AreEqual(6, c.Save.Records.Torn);
        }

        [Test] public void ADeath_KeepsTorn()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Save.Records.Torn = 9; c.Save.InRaid = true;
            c.Lose();
            Assert.AreEqual(9, c.Save.Records.Torn);
        }

        [Test] public void Torn_IsClampedAtItsMaximum_AndNeverWraps()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Save.Records.Torn = SaveRecords.MaxTorn - 1;
            c.Advance(new RaidResult { Propaganda = int.MaxValue, MaxArmor = 100 });
            Assert.AreEqual(SaveRecords.MaxTorn, c.Save.Records.Torn);
        }

        // ---- the hash

        [Test] public void TheSameListAndInputs_GiveEqualHashesOnTwoRaids()
        {
            Raid Run()
            {
                var r = Quiet(); r.SetPropaganda(new[] { Ahead(r.Mechs[0], 12f, 3f), Box(0, 0, 0, 1, 1, 1, AStandingBlock(r).Id) });
                FireUntilDown(r, 0); return r;
            }
            var a = Run(); var b = Run();
            Assert.AreEqual(a.Tick, b.Tick); Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void ARaidWithNoList_HashesAsBefore()
        {
            var a = Quiet(); var b = Quiet(); b.SetPropaganda(new PropTarget[0]);
            for (int t = 0; t < 30; t++) { a.Step(new[] { Fire(a.Mechs[0]) }); b.Step(new[] { Fire(b.Mechs[0]) }); }
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void ATornBoard_ChangesTheHash()
        {
            var a = Quiet(); var b = Quiet(); var t = Ahead(a.Mechs[0], 12f, 3f);
            a.SetPropaganda(new[] { t }); b.SetPropaganda(new[] { t });
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.propRay(0, -1000, -1000, -1000, 1, 0, 0, 1);   // misses: still equal
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.propChunk(t.Chunk, -1);
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void SetPropaganda_AfterTheFirstTick_IsRefused()
        {
            var r = Quiet(); r.Step(new[] { Fire(r.Mechs[0]) });
            Assert.Throws<System.InvalidOperationException>(() => r.SetPropaganda(new PropTarget[0]));
        }
    }

#if UNITY_5_3_OR_NEWER
    // The list the runner hands the raid (Runtime/Dressing/PropagandaTargets): every board, State and megacorp ad, the same with every look switch,
    // and pinned (count and FNV) for seeds 4 and 42 so both co-op machines are known to build the same list.
    public class HardlightPropagandaListTests
    {
        static readonly Dictionary<int, District> districts = new Dictionary<int, District>();
        static District D(int seed) { if (!districts.TryGetValue(seed, out var d)) districts[seed] = d = new District(HlTune.Seed, new List<HlEvent>()); return d; }

        [TearDown] public void Off() => Hardlight.Runtime.Dressing.LookProfile.SetAll(true);

        [Test] public void TheList_HoldsEveryBoard_InPlaceOrder()   // collection round 2 (kr0 2026-11-20): megacorp ads are propaganda too
        {
            var d = D(4);
            var boards = Hardlight.Runtime.Dressing.Billboards.Place(d, 4, Hardlight.Runtime.Dressing.HlDressing.Place(d, 4));
            var list = Hardlight.Runtime.Dressing.PropagandaTargets.Build(d, 4);
            Assert.AreEqual(boards.Count, list.Count);
            for (int i = 0; i < list.Count; i++) Assert.AreEqual(i, list[i].Place);
        }

        [Test] public void AnAdBoard_CarriesItsAdCut()
        {
            var d = D(4);
            var boards = Hardlight.Runtime.Dressing.Billboards.Place(d, 4, Hardlight.Runtime.Dressing.HlDressing.Place(d, 4));
            var list = Hardlight.Runtime.Dressing.PropagandaTargets.Build(d, 4);
            int ads = 0;
            foreach (var t in list)
            {
                if (boards[t.Place].Fac != Hardlight.Runtime.Dressing.Faction.Commerce) continue;
                ads++; Assert.GreaterOrEqual(t.Cut, Collection.StateCuts); Assert.Less(t.Cut, Collection.PosterCuts);
            }
            Assert.Greater(ads, 0, "seed 4 places megacorp ads");
        }

        [Test] public void TheList_IsTheSameWithEveryLookSwitchOff()
        {
            var d = D(4);
            Hardlight.Runtime.Dressing.LookProfile.SetAll(true);
            var on = Hardlight.Runtime.Dressing.PropagandaTargets.Hash(Hardlight.Runtime.Dressing.PropagandaTargets.Build(d, 4));
            Hardlight.Runtime.Dressing.LookProfile.SetAll(false);
            var off = Hardlight.Runtime.Dressing.PropagandaTargets.Hash(Hardlight.Runtime.Dressing.PropagandaTargets.Build(d, 4));
            Assert.AreEqual(on, off);
        }

        // Playtest B3 (kr0 web report 20261118202417-22e97478: "couldn't destroy a pole billboard with propaganda"). GDD: one hit from any weapon
        // tears any board down. Every board of every kind (pole boards too), over seeds, torn by one ray aimed at the board's view centre from the
        // street in front of it, through the raid's own propRay (the one call every weapon ray makes).
        [Test] public void EveryBoardOfEveryKind_IsTornByOneRayAtItsViewCentre()
        {
            Hardlight.Runtime.Dressing.LookProfile.SetAll(true);
            var kinds = new HashSet<Hardlight.Runtime.Dressing.BoardKind>();
            foreach (int seed in new[] { 1, 4, 7, 42, HlTune.Seed })
            {
                var r = new Raid(seed, 1, waves: false);
                var d = r.District;
                var boards = Hardlight.Runtime.Dressing.Billboards.Place(d, seed, Hardlight.Runtime.Dressing.HlDressing.Place(d, seed));
                var list = Hardlight.Runtime.Dressing.PropagandaTargets.Build(d, seed);
                Assert.AreEqual(boards.Count, list.Count);
                r.SetPropaganda(list);
                for (int i = 0; i < boards.Count; i++)
                {
                    var b = boards[i]; kinds.Add(b.Kind);
                    var o = Hardlight.Runtime.Dressing.Billboards.Outward(b.Dir);
                    // a street-level eye 8 m out in front of the face, aimed at the picture's centre
                    float ox = b.Pos.x + o.x * 8f, oz = b.Pos.z + o.z * 8f, oy = b.StreetY + 1.5f;
                    float dx = b.Pos.x - ox, dy = b.Pos.y - oy, dz = b.Pos.z - oz, len = (float)System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    r.Events.Clear();
                    r.propRay(0, ox, oy, oz, dx / len, dy / len, dz / len, len + 0.5f);
                    Assert.IsTrue(r.Propaganda[i].Down, $"seed {seed} board {i} ({b.Kind}) at {b.Pos} stays up after a ray at its view centre");
                }
            }
            Assert.IsTrue(kinds.Contains(Hardlight.Runtime.Dressing.BoardKind.Pole), "no pole board in the sweep");
        }

        // count and FNV per raid seed, recorded on kr0's Unity machine; re-record only on a deliberate placement change. Collection round 2
        // (2026-11-20) added the megacorp ads to the list: both pins are 0 until re-recorded on kr0-linux (the test is Inconclusive and logs
        // HLPROPPIN lines); the counts below are the old State-only ones, so they grow too.
        // re-pinned 2026-11-24 (final pin pass, main 474c14b5): seed 4 count 126 to 143, hash 15141717187367793068 to 15909777914961756377 (S1 boards on the authored map). Seed 42 count 115 to 136, hash 13726502274006946131 to 14506704924802187466.
        static readonly Dictionary<int, (int count, ulong hash)> Pins = new Dictionary<int, (int, ulong)> { { 4, (143, 15909777914961756377UL) }, { 42, (136, 14506704924802187466UL) } };

        [Test] public void TheList_IsPinnedForSeeds4And42()
        {
            foreach (var kv in Pins)
            {
                var list = Hardlight.Runtime.Dressing.PropagandaTargets.Build(D(kv.Key), kv.Key);
                ulong h = Hardlight.Runtime.Dressing.PropagandaTargets.Hash(list);
                UnityEngine.Debug.Log($"HLPROPPIN {kv.Key} count {list.Count} hash {h}");
                if (kv.Value.hash == 0UL) { Assert.Inconclusive($"record the pin: seed {kv.Key} count {list.Count} hash {h}UL"); continue; }
                Assert.AreEqual(kv.Value.count, list.Count, "seed " + kv.Key); Assert.AreEqual(kv.Value.hash, h, "seed " + kv.Key);
            }
        }
    }
#endif
}
