using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D166 (RaidVaults): State vaults and cameras on the Undercity. One rule per test; the sim is driven by hand (a mech stood at a door,
    // E held, a heavy's impact or a camera ray fed to the hooks, a vault cracked with DevCrackVault).
    public class HardlightVaultTests
    {
        const int Hz = FixedClock.Hz;
        static readonly int Hold = (int)Math.Round(VaultTune.HoldTime * Hz);

        // No waves (the raid stays before the Uplink lights), god mode so nothing dies; the district is the default Undercity.
        static Raid Quiet(int players = 1, int seed = HlTune.Seed, int level = 1, Loadout[] loadouts = null)
        {
            var r = new Raid(seed, players, false, HlTune.Seed, null, loadouts, level);
            r.Dev.God = true;
            r.ClearEnemies(); r.Events.Clear();
            return r;
        }

        static PilotInput[] Idle(Raid r) => new PilotInput[r.Mechs.Count];

        static void Run(Raid r, int ticks, PilotInput[] inp = null)
        {
            inp = inp ?? Idle(r);
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); r.Events.Clear(); }
        }

        static PilotInput[] Using(Raid r, params int[] who)
        {
            var inp = Idle(r);
            foreach (int i in who) inp[i] = inp[i].WithUse(true);
            return inp;
        }

        static Vault Street(Raid r) { foreach (var v in r.Vaults) if (v.Street) return v; throw new InvalidOperationException("no street vault"); }
        static Vault Podium(Raid r) { foreach (var v in r.Vaults) if (!v.Street) return v; throw new InvalidOperationException("no podium vault"); }

        // The way out of the door's wall (the door cell is open, the wall is its solid neighbour at the floor).
        static void Outward(Raid r, Vault v, out float ox, out float oz)
        {
            int cx = (int)Math.Floor(v.X), cz = (int)Math.Floor(v.Z), cy = (int)v.Floor + 1;
            var g = r.District.Grid;
            if (g.Get(cx + 1, cy, cz) != 0) { ox = -1; oz = 0; return; }
            if (g.Get(cx - 1, cy, cz) != 0) { ox = 1; oz = 0; return; }
            if (g.Get(cx, cy, cz + 1) != 0) { ox = 0; oz = -1; return; }
            ox = 0; oz = 1;
        }

        // Stands mech m d metres out from the door, facing it.
        static void StandAt(Raid r, Mech m, Vault v, float d)
        {
            Outward(r, v, out float ox, out float oz);
            r.DevTeleport(m, v.X + ox * d, v.Z + oz * d, v.Floor);
            m.Aim = m.Leg = DetMath.Atan2(-ox, -oz);
            m.AimX = v.X; m.AimY = v.DoorY; m.AimZ = v.Z;
        }

        static int Squad(Raid r, Vault v) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Vault == v.Index) n++; return n; }
        static int VaultCubes(Raid r) { int n = 0; foreach (var s in r.Scraps) if (s.Source == RaidStats.SrcVault) n += s.Worth; return n; }

        // ---- where

        [Test]
        public void TheUndercity_HasFourVaults_EachWatchedByTwoCameras()
        {
            var r = Quiet();
            Assert.AreEqual(4, r.Vaults.Count);
            int street = 0; foreach (var v in r.Vaults) { if (v.Street) street++; Assert.AreEqual(VaultSites.Watchers, v.Cams.Length, $"vault {v.Index}"); }
            Assert.AreEqual(3, street);
            Assert.AreEqual(4, r.VaultsLeft);
        }

        [Test]
        public void TheFoundry_HasNoVaults()
        {
            var r = new Raid(RaidSpec.Convoy(), 77, 1, true, 4242);
            Assert.AreEqual(0, r.Vaults.Count);
            Assert.AreEqual(0, r.Cameras.Count);
        }

        // ---- the hold

        [Test]
        public void HoldingE_TheHoldTime_CracksTheVault()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 2.5f);
            Run(r, Hold - 1, Using(r, 0));
            Assert.IsFalse(v.Cracked, "not before 2.5 s");
            Run(r, 1, Using(r, 0));
            Assert.IsTrue(v.Cracked);
            Assert.AreEqual(0, v.CrackedBy);
            Assert.AreEqual(1, r.VaultBreaches);
            Assert.AreEqual(1, r.Stats.Total(0).Vaults);
        }

        // GDD-D207 (2): a let-go keeps the door's progress (as a splice).
        [Test]
        public void LettingGo_KeepsTheHold()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 2.5f);
            Run(r, Hz, Using(r, 0));
            Run(r, Hz);
            Assert.AreEqual(Hz, v.HoldTicks, "the progress stays on the door");
            Assert.AreEqual(-1, v.HoldBy);
            Run(r, Hold - Hz - 1, Using(r, 0));
            Assert.IsFalse(v.Cracked);
            Run(r, 1, Using(r, 0));
            Assert.IsTrue(v.Cracked, "1 s + 1.5 s with a break is 2.5 s");
        }

        // GDD-D207 (2): a step out of reach keeps it too.
        [Test]
        public void SteppingOut_KeepsTheHold()
        {
            var r = Quiet(); var v = Street(r); var m = r.Mechs[0];
            StandAt(r, m, v, 2.5f);
            Run(r, Hz, Using(r, 0));
            StandAt(r, m, v, VaultTune.Reach + 2f);
            Run(r, 1, Using(r, 0));
            Assert.AreEqual(Hz, v.HoldTicks, "out of reach, E held: kept, not counting");
            StandAt(r, m, v, 2.5f);
            Run(r, Hold - Hz - 1, Using(r, 0));
            Assert.IsFalse(v.Cracked);
            Run(r, 1, Using(r, 0));
            Assert.IsTrue(v.Cracked);
        }

        [Test]
        public void TwoPilots_DoNotStack()
        {
            var r = Quiet(2); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 2f); StandAt(r, r.Mechs[1], v, 3.5f);
            Run(r, Hold - 1, Using(r, 0, 1));
            Assert.IsFalse(v.Cracked, "two holds take as long as one");
            Run(r, 1, Using(r, 0, 1));
            Assert.IsTrue(v.Cracked);
        }

        [Test]
        public void ADownedPilot_CannotHold()
        {
            var r = Quiet(2); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 2.5f); r.Mechs[0].Dead = true;
            StandAt(r, r.Mechs[1], v, 60f);
            Run(r, Hold + 10, Using(r, 0));
            Assert.IsFalse(v.Cracked);
            Assert.AreEqual(0, v.HoldTicks);
        }

        [Test]
        public void TheDoors_SealUnderTheExtractPrompt()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 2.5f);
            r.Choosing = true; r.ChooseT = 100f;
            Run(r, Hold + 10, Using(r, 0));
            Assert.IsFalse(v.Cracked);
            r.DevCrackVault(v.Index);
            Assert.IsFalse(v.Cracked, "sealed for the dev hook too");
        }

        [Test]
        public void AVault_OpensOnce()
        {
            var r = Quiet(); var v = Street(r);
            r.DevCrackVault(v.Index);
            int cubes = VaultCubes(r), pts = r.CrackdownPts;
            StandAt(r, r.Mechs[0], v, 60f);   // out of the magnet, so the cubes stay on the floor
            r.DevCrackVault(v.Index);
            Assert.AreEqual(1, r.VaultBreaches);
            Assert.AreEqual(cubes, VaultCubes(r));
            Assert.AreEqual(pts, r.CrackdownPts);
        }

        // ---- heavies (EX-5)

        [Test]
        public void AHeavyWithin3m_CracksIt_AndOnePast3m_DoesNot()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 6f);
            r.vaultStrike(0, v.X + 3.1f, v.DoorY, v.Z); Run(r, 1);
            Assert.IsFalse(v.Cracked, "3.1 m off the door");
            r.vaultStrike(0, v.X, v.DoorY + 2.9f, v.Z); Run(r, 1);
            Assert.IsTrue(v.Cracked, "2.9 m (3D) from the door's centre");
        }

        [Test]
        public void AHeavyFiredFromPast12m_DoesNotCrackIt()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, VaultTune.FirerR + 2f);
            r.vaultStrike(0, v.X, v.DoorY, v.Z); Run(r, 1);
            Assert.IsFalse(v.Cracked);
        }

        [Test]
        public void AHeavyFiredFromBehindAWall_DoesNotCrackIt()
        {
            var r = Quiet(); var v = Street(r); var m = r.Mechs[0];
            Outward(r, v, out float ox, out float oz);
            m.X = v.X - ox * 6f; m.Z = v.Z - oz * 6f; m.Y = v.Floor;   // inside the building the door is set in, 6 m back
            r.vaultStrike(0, v.X, v.DoorY, v.Z); Run(r, 1);
            Assert.IsFalse(v.Cracked);
        }

        [Test]
        public void APileStrikeOnTheDoor_CracksIt()
        {
            var r = Quiet(); var v = Street(r); var m = r.Mechs[0];
            Assert.AreEqual(HeavyKind.Pile, m.Stats.Heavy);
            StandAt(r, m, v, 4f);
            r.firePile(m, Grade.Good);
            Run(r, 1);
            Assert.IsTrue(v.Cracked);
        }

        static Raid Armed(string heavy, out Vault v, out Mech m, float d)
        {
            var l = Loadout.Starter(); l.Fitted[(int)Parts.Get(heavy).Slot] = heavy;
            var r = Quiet(1, HlTune.Seed, 1, new[] { l }); v = Street(r); m = r.Mechs[0];
            StandAt(r, m, v, d);
            return r;
        }

        [Test]
        public void AWinchHookOnTheDoor_CracksIt()
        {
            var r = Armed("winch", out var v, out var m, 6f);
            Assert.AreEqual(HeavyKind.Winch, m.Stats.Heavy);
            r.firePile(m, Grade.Good); Run(r, 1);
            Assert.IsTrue(v.Cracked);
        }

        [Test]
        public void ABusterShellOnTheDoor_CracksIt_AndOneFromPast12m_DoesNot()
        {
            var r = Armed("buster", out var v, out var m, 6f);
            Assert.AreEqual(HeavyKind.Buster, m.Stats.Heavy);
            r.firePile(m, Grade.Good); Run(r, 1);
            Assert.IsTrue(v.Cracked, "from 6 m");
            var far = Armed("buster", out var fv, out var fm, 16f);
            far.firePile(fm, Grade.Good); Run(far, 1);
            Assert.IsFalse(fv.Cracked, "from 16 m: the shell lands on the door, the firer is too far");
        }

        [Test]
        public void AnOverheatDischarge_AtTheDoor_DoesNotCrackIt()
        {
            var r = Quiet(); var v = Street(r); var m = r.Mechs[0];
            StandAt(r, m, v, 0f);
            m.Ring = 0.05f; m.Over = 1f;   // the ring is running when the lockout fires: the discharge (HlEv.Heavy at the feet, 3 m under the door's centre)
            Run(r, 1);
            Assert.AreEqual(-1f, m.Ring, "the ring was discharged");
            Assert.IsFalse(v.Cracked);
        }

        [Test]
        public void APlasmaBeamHeldOnTheDoor_CracksIt()
        {
            var l = Loadout.Starter(); l.Fitted[(int)Parts.Get("plasma").Slot] = "plasma";
            var r = Quiet(1, HlTune.Seed, 1, new[] { l }); var v = Street(r); var m = r.Mechs[0];
            Assert.AreEqual(HeavyKind.Plasma, m.Stats.Heavy);
            StandAt(r, m, v, 6f);
            var beam = new[] { PilotInput.Make(0, 0, v.X, v.DoorY, v.Z, PilotInput.Heavy) };
            Run(r, Hold + 30, beam);
            Assert.IsTrue(v.Cracked);
        }

        // ---- the stash

        [Test]
        public void TheStash_IsTen_AtAlertOne_AtEveryVault()
        {
            // GDD-D178 (kr0 2026-11-23): one vault type, the podium door included
            foreach (int i in new[] { Street(Quiet()).Index, Podium(Quiet()).Index })
            {
                var r = Quiet(); StandAt(r, r.Mechs[0], r.Vaults[i], 80f);
                r.DevCrackVault(i);
                Assert.AreEqual(VaultTune.Cubes, VaultCubes(r), $"vault {i}");
                Assert.AreEqual(10, VaultTune.Cubes);
            }
        }

        [Test]
        public void TheStash_GrowsWithTheAlert()
        {
            var r = Quiet(1, HlTune.Seed, 3); StandAt(r, r.Mechs[0], Street(r), 80f);
            r.DevCrackVault(Street(r).Index);
            Assert.AreEqual(14, VaultCubes(r));
            var p = Quiet(1, HlTune.Seed, 3); StandAt(p, p.Mechs[0], Podium(p), 80f);
            p.DevCrackVault(Podium(p).Index);
            Assert.AreEqual(14, VaultCubes(p), "the podium door's vault is no bigger");
        }

        [Test]
        public void TheStash_GoesToThePickersWallet()
        {
            var r = Quiet(2); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 2.5f); StandAt(r, r.Mechs[1], v, 90f);
            r.DevCrackVault(v.Index, 1);
            Run(r, 6 * Hz);
            Assert.AreEqual(VaultTune.Cubes, r.Stats.Total(0).ScrapVault, "the pilot at the door picks them up");
            Assert.AreEqual(VaultTune.Cubes, r.Mechs[0].Scrap);
            Assert.AreEqual(0, r.Mechs[1].Scrap, "the breacher far off gets none");
        }

        [Test]
        public void ASweep_PaysTheStashAtTheSweepShare()
        {
            // the stash is mission scrap in the wallet (Mech.Scrap, then Raid.Banked); Campaign.CompleteRaid's SweepScrap takes SweepPay of it like the rest
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 2.5f);
            r.DevCrackVault(v.Index);
            Run(r, 6 * Hz);
            int wallet = r.Mechs[0].Scrap;
            Assert.AreEqual(VaultTune.Cubes, wallet);
            // the real bank: op 1 (First Light) taken once, then run again as a Sweep
            var c = new Campaign(CampaignSave.NewCampaign(7), RulesProfile.Default);
            RaidResult Out(int scrap) => new RaidResult { Scrap = scrap, MaxArmor = 100f, ArmorEnd = c.MaxArmorNow(), Present = true, OpId = c.CurrentOp.Id, OpStep = c.Progress.Step, Kind = c.CurrentOp.Route[c.Progress.Step] };
            Assert.IsNull(c.StartOp(1)); c.BeginRaid();
            while (c.CurrentOp != null) { if (c.AtRestStop) Assert.IsNull(c.LeaveRestStop()); else Assert.IsNull(c.CompleteRaid(Out(0))); }   // GDD-D210: Liberation, ?, Uplink
            Assert.IsNull(c.StartOp(1)); Assert.IsTrue(c.Progress.Sweep, "a taken op runs as a Sweep");
            c.BeginRaid(); int bank = c.Save.Bank;
            Assert.IsNull(c.CompleteRaid(Out(wallet)));
            Assert.AreEqual(bank + 6, c.Save.Bank, "10 vault cubes bank 6 on a Sweep (60%)");
        }

        // ---- the noise and the cameras

        [Test]
        public void TheNoise_Is40_30_Or20_ByStandingCameras()
        {
            for (int down = 0; down <= 2; down++)
            {
                var r = Quiet(); var v = Street(r);
                for (int k = 0; k < down; k++) { var c = r.Cameras[v.Cams[k]]; r.camBlast(0, c.X, c.Y, c.Z, 0.1f); }
                int before = r.CrackdownPts;
                r.DevCrackVault(v.Index);
                Assert.AreEqual(VaultTune.NoiseBase + VaultTune.NoisePerCam * (2 - down), r.CrackdownPts - before, $"{down} cameras down");
            }
        }

        [Test]
        public void ARayThroughACamera_BreaksIt_ForTwoPoints()
        {
            var r = Quiet(); var c = r.Cameras[0];
            int before = r.CrackdownPts;
            r.camRay(0, c.X - 20f, c.Y + 1.2f, c.Z, 1, 0, 0, 40f);
            Assert.IsFalse(c.Broken, "1.2 m above it");
            r.camRay(0, c.X - 20f, c.Y + 0.5f, c.Z, 1, 0, 0, 40f);
            Assert.IsTrue(c.Broken);
            Assert.AreEqual(VaultTune.CamNoise, r.CrackdownPts - before);
            Assert.AreEqual(0, r.Mechs[0].Scrap, "a camera pays nothing");
            r.camRay(0, c.X - 20f, c.Y, c.Z, 1, 0, 0, 21f);   // Undercity pass B: ends just past it (a 40 m ray met another camera on the new layout)
            Assert.AreEqual(VaultTune.CamNoise, r.CrackdownPts - before, "once");
        }

        [Test]
        public void AMinigunBurstIntoACamera_BreaksIt()
        {
            var r = Quiet(); var v = Street(r); var c = r.Cameras[v.Cams[0]]; var m = r.Mechs[0];
            StandAt(r, m, v, 2.5f);   // a watcher has a clear line to the door: shoot it from there
            m.Aim = DetMath.Atan2(c.X - m.X, c.Z - m.Z);
            var fire = new[] { PilotInput.Make(0, 0, c.X, c.Y, c.Z, PilotInput.Fire) };
            Run(r, 3 * Hz, fire);
            Assert.IsTrue(c.Broken);
            Assert.AreEqual(1, r.CamerasBroken);
        }

        [Test]
        public void AMortarShell_BreaksACameraInItsSplash()
        {
            var r = Quiet(); var c = r.Cameras[0];
            int before = r.CrackdownPts;
            r.Shells.Add(new Shell { X = c.X + 1f, Y = c.Y, Z = c.Z, T = 0.01f, By = 0, Idx = 0 });
            Run(r, 2);
            Assert.IsTrue(c.Broken);
            Assert.AreEqual(VaultTune.CamNoise, r.CrackdownPts - before);
        }

        [Test]
        public void AStrayCameraBreak_InARaidThatNeverVisitsAVault_MovesTheHash()
        {
            var a = Quiet(); var b = Quiet();
            Run(a, 30); Run(b, 30);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            var c = b.Cameras[0];
            b.camRay(0, c.X - 20f, c.Y, c.Z, 1, 0, 0, 40f);   // a stray ray past it (the noise is 2: tier 0 holds)
            Assert.AreNotEqual(a.StateHash(), b.StateHash(), "HashVaults writes once a camera falls: why a golden can move");
        }

        // ---- the squad

        [Test]
        public void TheSquad_IsTwoDronesAndAWalkerPerStandingCamera()
        {
            for (int down = 0; down <= 2; down++)
            {
                var r = Quiet(); var v = Street(r);
                StandAt(r, r.Mechs[0], v, 3f);
                for (int k = 0; k < down; k++) { var c = r.Cameras[v.Cams[k]]; r.camBlast(0, c.X, c.Y, c.Z, 0.1f); }
                r.DevCrackVault(v.Index);
                Run(r, 10 * Hz);
                int drones = 0, walkers = 0;
                foreach (var e in r.Enemies) if (e.Alive && e.Vault == v.Index) { if (e.Kind == EnemyKind.Walker) walkers++; else drones++; }
                Assert.AreEqual(2, drones, $"{down} down");
                Assert.AreEqual(2 - down, walkers, $"{down} down");
                Assert.AreEqual(0, r.SquadQueued);
            }
        }

        [Test]
        public void TheSquad_LandsFromTheBreacher_35To55m_OutOfSight()
        {
            var r = Quiet(); var v = Street(r); var m = r.Mechs[0];
            StandAt(r, m, v, 3f);
            var seen = new HashSet<int>(); int landed = 0;
            void Note()
            {
                foreach (var ev in r.Events)
                {
                    if (ev.Type != HlEv.EnemySpawn) continue;
                    bool squad = false; foreach (var e in r.Enemies) if (e.Id == ev.A && e.Vault == v.Index) squad = true;
                    if (!squad || !seen.Add(ev.A)) continue;
                    landed++;
                    float d = (float)Math.Sqrt((ev.X - m.X) * (ev.X - m.X) + (ev.Z - m.Z) * (ev.Z - m.Z));
                    Assert.That(d, Is.InRange(VaultTune.LandLo, VaultTune.LandHi), $"unit {ev.A}");
                    Assert.IsFalse(r.Los(m.X, m.Y + HlTune.EyeHeight, m.Z, ev.X + .5f, ev.Y + 5f, ev.Z + .5f), $"unit {ev.A} lands out of the breacher's sight");
                }
                r.Events.Clear();
            }
            r.Events.Clear(); r.DevCrackVault(v.Index); Note();
            for (int t = 0; t < 10 * Hz; t++) { r.Step(Idle(r)); Note(); }
            Assert.AreEqual(4, landed);
        }

        [Test]
        public void TheSquadsFirstDrone_LandsAtOnce_TheRestQueue()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 3f);
            r.DevCrackVault(v.Index);
            Assert.AreEqual(1, Squad(r, v));
            Assert.AreEqual(3, r.SquadQueued);
            Assert.AreEqual(r.Tick, r.LastBreachTick);
            Run(r, (int)(VaultTune.QueueGap * Hz));
            Assert.AreEqual(2, Squad(r, v), "one more every 2 s");
        }

        [Test]
        public void AChainedBreach_LandsOneDrone_AndQueuesTheRest_UnderTheCap()
        {
            var r = Quiet(); var a = Street(r); Vault b = null;
            foreach (var v in r.Vaults) if (v.Street && v != a) { b = v; break; }
            StandAt(r, r.Mechs[0], a, 3f);
            r.DevCrackVault(a.Index);
            Run(r, 8 * Hz);
            Assert.AreEqual(4, Squad(r, a));
            StandAt(r, r.Mechs[0], b, 3f);
            r.DevCrackVault(b.Index);
            Assert.AreEqual(1, Squad(r, b), "the first drone lands at once (5 alive)");
            Run(r, 6 * Hz);
            Assert.AreEqual(1, Squad(r, b), "the cap holds the rest");
            Assert.AreEqual(3, r.SquadQueued, "queued, never cut");
            int killed = 0;
            foreach (var e in r.Enemies) if (e.Vault == a.Index && killed < 2) { e.Alive = false; e.Hp = 0; killed++; }
            Run(r, 6 * Hz);
            Assert.AreEqual(3, Squad(r, b), "the room freed by two kills is filled");
        }

        [Test]
        public void ThePreUplinkCap_IsThreeForSixtySecondsAfterABreach()
        {
            var r = Quiet(); var v = Street(r);
            Assert.AreEqual(0, r.VaultCapBonus);
            r.DevCrackVault(v.Index);
            Assert.AreEqual(1, r.VaultCapBonus);
            Run(r, (int)(VaultTune.CapBonusTime * Hz) - 1);
            Assert.AreEqual(1, r.VaultCapBonus);
            Run(r, 1);
            Assert.AreEqual(0, r.VaultCapBonus);
        }

        [Test]
        public void TheCapBonus_IsRefreshed_NotStacked()
        {
            var r = Quiet(); var a = r.Vaults[1]; var b = r.Vaults[2];
            r.DevCrackVault(a.Index);
            Run(r, 30 * Hz);
            r.DevCrackVault(b.Index);
            Assert.AreEqual(1, r.VaultCapBonus, "one, not two");
            Run(r, 59 * Hz);
            Assert.AreEqual(1, r.VaultCapBonus, "60 s from the second breach");
        }

        [Test]
        public void NoPatrol_WhileTwoSquadUnitsLive_BeforeTheUplink()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 3f);
            r.DevCrackVault(v.Index);
            Run(r, (int)(VaultTune.CapBonusTime * Hz) + 1);   // the bonus is over: the cap is 2 again
            int squad = Squad(r, v);
            Assert.GreaterOrEqual(squad, 2);
            r.DevCrackdown(HlTune.CrackTierAt(3));   // tier 3: a patrol of 2 due within CrackEvery[3]
            Run(r, (int)(HlTune.CrackEvery[3] * Hz) + 2);
            int patrol = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack && e.Vault < 0) patrol++;
            Assert.AreEqual(0, patrol);
        }

        [Test]
        public void NoSquadUnit_LiftsOffInItsFirst30Seconds()
        {
            var r = Quiet(); var v = Street(r); var m = r.Mechs[0];
            StandAt(r, m, v, 3f);
            r.DevCrackVault(v.Index);
            int id = 0; foreach (var e in r.Enemies) if (e.Vault == v.Index) id = e.Id;
            r.DevTeleport(m, v.X > 240 ? 10f : 470f, v.Z);   // far past the leash
            r.Dev.Freeze = true;                                 // the unit stays where it landed
            Run(r, (int)((VaultTune.NoLeash - 1) * Hz));
            bool alive = false; foreach (var e in r.Enemies) if (e.Id == id && e.Alive) alive = true;
            Assert.IsTrue(alive, "29 s past the leash and still here");
            Run(r, 3 * Hz);
            alive = false; foreach (var e in r.Enemies) if (e.Id == id && e.Alive) alive = true;
            Assert.IsFalse(alive, "leashed after 30 s");
        }

        [Test]
        public void ASquadWalker_KeepsPaceWithAWalkingMech()
        {
            var r = Quiet(); var v = Street(r);
            var w = r.SpawnAt(EnemyKind.Walker, false, v.X, v.Z); w.Trickle = true; w.Crack = true; w.Vault = v.Index;
            var t = r.SpawnAt(EnemyKind.Walker, false, v.X, v.Z); t.Trickle = true; t.Crack = true;   // a Crackdown patrol walker
            Assert.Greater(HlTune.WalkerSpeed * r.catchUp(w, HlTune.CatchUpRange + 1f), HlTune.MechSpeed);
            Assert.Less(HlTune.WalkerSpeed * r.catchUp(t, HlTune.CatchUpRange + 1f), HlTune.MechSpeed);
            Assert.AreEqual(1f, r.catchUp(w, HlTune.CatchUpRange - 1f), "near its pilot it walks");
        }

        [Test]
        public void ASquadKill_PaysHalf_WithNoPerfectDouble()
        {
            int Kill(bool squad, Grade grade)
            {
                var r = Quiet(); var v = Street(r);
                StandAt(r, r.Mechs[0], v, 3f);
                r.DevCrackVault(v.Index);
                Enemy e = null; foreach (var x in r.Enemies) if (x.Vault == v.Index) e = x;
                if (!squad) e.Vault = -1;   // the same unit as a plain Crackdown patrol drone
                e.Dropping = false;
                r.hitEnemy(e, 100000f, 0, HitKind.Heavy, grade);
                Assert.IsFalse(e.Alive);
                int n = 0; foreach (var s in r.Scraps) if (s.Source == RaidStats.SrcKill) n += s.Worth;
                return n;
            }
            Assert.Greater(Kill(false, Grade.Perfect), Kill(false, Grade.Good), "a Perfect on a patrol drone pays more");
            Assert.AreEqual(Kill(true, Grade.Good), Kill(true, Grade.Perfect), "on a squad drone it does not");
            Assert.Greater(Kill(true, Grade.Good), 0);
        }

        [Test]
        public void TheSquad_StaysWhenTheUplinkIsActivated()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Dev.God = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            var v = Street(r);
            r.DevCrackVault(v.Index);
            int id = 0; foreach (var e in r.Enemies) if (e.Vault == v.Index) id = e.Id;
            foreach (var e in r.Enemies) if (e.Id == id) { e.X = r.ExtractX + 80; e.Z = r.ExtractZ; }
            foreach (var q in r.Mechs) r.DevTeleport(q, r.ExtractX, r.ExtractZ);
            var use = new[] { PilotInput.Make(0, 0, r.ExtractX + 40, r.ExtractY + HlTune.EyeHeight, r.ExtractZ, 0).WithUse(true) };
            for (int t = 0; t < 4 * Hz && r.Phase == ExtractPhase.Approach; t++) { r.Step(use); r.Events.Clear(); }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            bool still = false; foreach (var e in r.Enemies) if (e.Id == id && e.Alive) still = true;
            Assert.IsTrue(still);
        }

        // EX-1 (kr0 2026-11-21, "seal at activation"): the approach raid, a mech at the terminal ready to hold E.
        static Raid Approach()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Dev.God = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            return r;
        }

        static void Activate(Raid r)
        {
            foreach (var q in r.Mechs) r.DevTeleport(q, r.ExtractX, r.ExtractZ);
            var use = new[] { PilotInput.Make(0, 0, r.ExtractX + 40, r.ExtractY + HlTune.EyeHeight, r.ExtractZ, 0).WithUse(true) };
            for (int t = 0; t < 4 * Hz && r.Phase == ExtractPhase.Approach; t++) { r.Step(use); r.Events.Clear(); }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
        }

        [Test]
        public void AfterTheActivation_AHoldOrAHeavyOnADoor_DoesNothing()
        {
            var r = Approach(); Activate(r);
            Assert.IsTrue(r.VaultsSealed);
            var v = Podium(r);
            StandAt(r, r.Mechs[0], v, 2.5f);
            Run(r, Hold + 10, Using(r, 0));
            Assert.IsFalse(v.Cracked, "a hold");
            Assert.AreEqual(0, v.HoldTicks);
            StandAt(r, r.Mechs[0], v, 5f);
            r.vaultStrike(0, v.X, v.DoorY, v.Z); Run(r, 1);
            Assert.IsFalse(v.Cracked, "a heavy");
            r.DevCrackVault(v.Index);
            Assert.IsFalse(v.Cracked, "the dev hook");
            Assert.AreEqual(0, r.VaultBreaches);
        }

        // GDD-D265 (kr0 2026-12-07: "vaults reopen after boss falls"): the quiet Uplink ending opens the doors again; a breach pays its stash and pod but
        // calls no squad (nothing lands after the boss).
        [Test]
        public void AfterTheUplinkBossFalls_TheDoorsReopen_AndABreachCallsNoSquad()
        {
            Assume.That(Raid.QuietUplinkEnd, "the quiet ending is on");
            var r = Approach(); Activate(r);
            Run(r, HardlightExtractTests.Staged + 10);
            Enemy boss = null; foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) boss = e;
            Assert.IsNotNull(boss, "the boss landed");
            r.DevKill(boss);
            Assert.AreEqual(ExtractPhase.Secure, r.Phase);
            Assert.IsFalse(r.VaultsSealed, "the doors reopen");
            r.ClearEnemies();
            var v = Podium(r);
            Assert.IsFalse(r.VaultShut(v.Index));
            StandAt(r, r.Mechs[0], v, 2.5f);
            int spawned = r.Spawned;
            Run(r, Hold + 10, Using(r, 0));
            Assert.IsTrue(v.Cracked, "an E hold opens it");
            Assert.Greater(v.Cubes, 0, "the stash sprays");
            Assert.AreEqual(0, Squad(r, v), "no squad lands"); Assert.AreEqual(0, r.SquadQueued, "and none is queued");
            Run(r, 30 * Hz);
            Assert.AreEqual(spawned, r.Spawned, "nothing lands later either");
            Assert.AreEqual(ExtractPhase.Secure, r.Phase);
        }

        [Test]
        public void AQueue_IsDroppedAtTheActivation()
        {
            var r = Approach(); var v = Street(r);
            r.DevCrackVault(v.Index);
            Assert.Greater(r.SquadQueued, 0);
            Activate(r);
            Assert.AreEqual(0, r.SquadQueued);
        }

        [Test]
        public void ABreachJustBeforeTheActivation_StillLandsItsFirstDrone()
        {
            var r = Approach(); var v = Street(r);
            r.DevCrackVault(v.Index);
            Assert.AreEqual(1, Squad(r, v));
            int id = 0; foreach (var e in r.Enemies) if (e.Vault == v.Index) { id = e.Id; e.X = r.ExtractX + 80; e.Z = r.ExtractZ; }
            Activate(r);
            bool alive = false; foreach (var e in r.Enemies) if (e.Id == id && e.Alive) alive = true;
            Assert.IsTrue(alive);
            Assert.IsTrue(v.Cracked);
        }

        [Test]
        public void TheQueue_IsDroppedWhenTheExtractPromptOpens()
        {
            var r = Quiet(); var v = Street(r);
            StandAt(r, r.Mechs[0], v, 3f);
            r.DevCrackVault(v.Index);
            Assert.Greater(r.SquadQueued, 0);
            r.Choosing = true; r.ChooseT = 100f;
            Run(r, 1);
            Assert.AreEqual(0, r.SquadQueued);
        }

        static int CrackAlive(Raid r) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack) n++; return n; }

        // Build audit EX-2: the cap holds on the approach too (the Uplink lit, not yet activated). GDD-D167 (5): on the walk the pilot's cap is 6.
        [Test]
        public void ThreeBreachesOnTheApproach_LeaveAtMostSixAlive()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Dev.God = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            int most = 0;
            foreach (var v in r.Vaults) if (v.Street) { StandAt(r, r.Mechs[0], v, 3f); r.DevCrackVault(v.Index); most = Math.Max(most, CrackAlive(r)); }
            for (int t = 0; t < 30 * Hz; t++) { r.Step(Idle(r)); r.Events.Clear(); most = Math.Max(most, CrackAlive(r)); }
            Assert.LessOrEqual(most, VaultTune.SquadCap + 1, "6 only for a fresh first drone");
            Assert.LessOrEqual(CrackAlive(r), HunterTune.CapWalk);
            Assert.Greater(r.SquadQueued, 0, "the rest wait, never cut");
        }

        // Build audit EX-3: a breach's first drone lands at once only while that makes 6 or fewer.
        [Test]
        public void ChainedBreaches_OnFiveAlive_NeverPassSix()
        {
            var r = Quiet(); var m = r.Mechs[0];
            for (int k = 0; k < 5; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, m.X + 40, m.Z + 4 * k); e.Trickle = true; e.Crack = true; }
            int most = 0;
            foreach (var v in r.Vaults) { StandAt(r, m, v, 3f); r.DevCrackVault(v.Index); most = Math.Max(most, CrackAlive(r)); }
            for (int t = 0; t < 20 * Hz; t++) { r.Step(Idle(r)); r.Events.Clear(); most = Math.Max(most, CrackAlive(r)); }
            Assert.AreEqual(VaultTune.SquadCap + 1, most);
        }

        // Build audit EX-4: the real patrol cap before the Uplink is 3 at tier 1 for 60 s after a breach, then 2.
        [Test]
        public void TheTierOnePatrolCap_IsThreeDuringTheBump_ThenTwo()
        {
            int Patrols(bool late)
            {
                var r = Quiet(); var v = Street(r);
                StandAt(r, r.Mechs[0], v, 3f);
                foreach (int c in v.Cams) { var cam = r.Cameras[c]; r.camBlast(0, cam.X, cam.Y, cam.Z, 0.1f); }   // a squad of 2 drones
                r.DevCrackVault(v.Index);
                Run(r, (int)(VaultTune.QueueGap * Hz) + 1);
                Assert.AreEqual(2, Squad(r, v));
                if (late) Run(r, (int)(VaultTune.CapBonusTime * Hz));
                r.DevCrackdown(HlTune.CrackTierAt(1));   // tier 1: one unit a patrol, every 40 s
                Assert.AreEqual(1, r.CrackdownTier);
                Assert.AreEqual(late ? 0 : 1, r.VaultCapBonus);
                Run(r, (int)(HlTune.CrackEvery[1] * Hz) + 2);
                Assert.AreEqual(late ? 0 : 1, r.VaultCapBonus, "the patrol came inside (or after) the 60 s");
                int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack && e.Vault < 0) n++;
                return n;
            }
            Assert.AreEqual(1, Patrols(false), "cap 3 with 2 squad units: one patrol lands");
            Assert.AreEqual(0, Patrols(true), "cap 2 after the bump: none");
        }

        // Build audit EX-5: the salvage pick does not depend on the crate's id, so a second crate is no second roll.
        [Test]
        public void AVaultCrate_RollsTheSameItem_AsTheFirstCrate()
        {
            var l = Needy();
            var r = Quiet(1, CrateSeed(), 1, new[] { l }); var v = Podium(r); var m = r.Mechs[0];
            r.CrateIds = 5;   // as if other crates came first
            r.DevCrackVault(v.Index);
            Assert.IsTrue(v.Crate);
            StandAt(r, m, v, 0.5f);
            Run(r, 3);
            Assert.AreEqual(SalvageRules.Pick(l.CratePool, r.Seed, 0, 1), m.CrateItem);
        }

        // ---- the extras (GDD-D178: one vault type: every vault drops one pod and holds a crate 1 in 6, under EX-8)

        // The pod a vault's stream rolls: the crate roll first, then the pod's type (the stash and the spot come after).
        static PodType StreamPod(Raid r, Vault v)
        {
            var vr = Raid.VaultStream(r.Seed, v.Index);
            vr.Range(0, VaultTune.CrateOdds);
            return PodRules.RollType(r.Rules, ref vr);
        }

        [Test]
        public void EveryVault_DropsOnePod_OnItsOwnStream()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var r = Quiet(1, seed);
                foreach (var v in r.Vaults)
                {
                    int before = r.Pods.Count;
                    r.DevCrackVault(v.Index);
                    Assert.AreEqual(before + 1, r.Pods.Count, $"seed {seed} vault {v.Index}: one pod");
                    var o = r.Pods[r.Pods.Count - 1];
                    Assert.IsTrue(v.Pod);
                    Assert.AreEqual(StreamPod(r, v), o.Type, $"seed {seed} vault {v.Index}: the type from the vault's stream");
                    Assert.AreEqual(o.Type, v.PodType, "the view's read of the type");
                }
            }
        }

        [Test]
        public void TheVaultPod_Lands6To8mOffTheDoor_OnAFreeStreetCell()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var r = Quiet(1, seed);
                foreach (var v in r.Vaults)
                {
                    r.DevCrackVault(v.Index);
                    var o = r.Pods[r.Pods.Count - 1];
                    float d = (float)Math.Sqrt((o.X - v.X) * (o.X - v.X) + (o.Z - v.Z) * (o.Z - v.Z));
                    Assert.That(d, Is.InRange(VaultTune.PodLo, VaultTune.PodHi), $"seed {seed} vault {v.Index}");
                    int n = r.Nav.NodeAt(o.X, o.Y, o.Z);
                    Assert.IsTrue(n >= 0 && r.Nav.Alive[n] && r.Nav.NX[n] == (int)o.X && r.Nav.NZ[n] == (int)o.Z, "on a live nav node");
                    Assert.LessOrEqual(Math.Abs(o.Y - v.Floor), 2f, "on the door's floor");
                    Assert.IsTrue(r.Los(v.X, v.DoorY, v.Z, o.X, o.Y + 1.5f, o.Z), "in a straight line from the door");
                    foreach (var q in r.Mechs) Assert.GreaterOrEqual(Math.Sqrt((q.X - o.X) * (q.X - o.X) + (q.Z - o.Z) * (q.Z - o.Z)), HlTune.SupplyMechClear - 1e-3, "clear of every mech");
                }
            }
        }

        [Test]
        public void TheSpot_IsTheSameOnTheSameSeed_AndTheStashLandsAsBefore()
        {
            Pod Crack(out List<float> spray)
            {
                var r = Quiet(1, 7); var v = Street(r);
                r.DevCrackVault(v.Index);
                spray = new List<float>(); foreach (var c in r.Scraps) if (c.Source == RaidStats.SrcVault) { spray.Add(c.Vx); spray.Add(c.Vz); spray.Add(c.Vy); }
                return r.Pods[r.Pods.Count - 1];
            }
            var a = Crack(out var sa); var b = Crack(out var sb);
            Assert.AreEqual(a.X, b.X); Assert.AreEqual(a.Z, b.Z); CollectionAssert.AreEqual(sa, sb);
            // the stash's spray is drawn right after the crate roll and the pod's type, as before GDD-D178
            var r2 = Quiet(1, 7); var v2 = Street(r2);
            var vr = Raid.VaultStream(7, v2.Index); vr.Range(0, VaultTune.CrateOdds); PodRules.RollType(r2.Rules, ref vr);
            float vx = (vr.Float() - .5f) * 12; Assert.AreEqual(vx, sa[0]);
        }

        [Test]
        public void EveryVault_HoldsACrate_OneTimeInSix()
        {
            var q = Quiet(); int crates = 0, n = 0;
            foreach (var v in q.Vaults) for (int seed = 1; seed <= 600; seed++) { n++; if (Raid.VaultCrate(seed, v.Index)) crates++; }
            Assert.AreEqual(2400, n, "all four vaults, the podium door's too");
            Assert.That(crates / (float)n, Is.InRange(0.14f, 0.195f));
        }

        static Loadout Needy() { var l = Loadout.Starter(); l.CratePool = SalvageRules.Pool(CampaignSave.NewCampaign(7)); return l; }

        static int CrateSeed(bool street = false)
        {
            var q = Quiet(); int idx = street ? Street(q).Index : Podium(q).Index;
            int s = 1; while (!Raid.VaultCrate(s, idx)) s++; return s;
        }

        [Test]
        public void AVault_DropsItsRolledCrate_WhenAPilotCanTakeOne()
        {
            foreach (bool street in new[] { false, true })
            {
                var r = Quiet(1, CrateSeed(street), 1, new[] { Needy() }); var v = street ? Street(r) : Podium(r);
                r.DevCrackVault(v.Index);
                Assert.IsTrue(v.Crate); Assert.IsTrue(v.Pod);
                Assert.AreEqual(1, r.Crates.Count);
            }
        }

        [Test]
        public void AVaultWithNoNeedyPilot_DropsThePod_AndNoCrate()
        {
            var r = Quiet(1, CrateSeed()); var v = Podium(r);   // the starter loadout has no crate pool
            r.DevCrackVault(v.Index);
            Assert.IsTrue(v.Pod); Assert.IsFalse(v.Crate);
            Assert.AreEqual(1, r.Pods.Count); Assert.AreEqual(0, r.Crates.Count);
        }

        [Test]
        public void TwoRolledVaultCrates_ForOneNeedyPilot_DropOnlyOne()
        {
            var q = Quiet(); int pi = Podium(q).Index, si = Street(q).Index;
            int s = 1; while (!(Raid.VaultCrate(s, pi) && Raid.VaultCrate(s, si))) s++;
            var r = Quiet(1, s, 1, new[] { Needy() });
            StandAt(r, r.Mechs[0], r.Vaults[pi], 90f);
            r.DevCrackVault(pi); r.DevCrackVault(si);
            Assert.AreEqual(1, r.Crates.Count, "one crate item a pilot a mission");
            Assert.IsTrue(r.Vaults[pi].Crate); Assert.IsFalse(r.Vaults[si].Crate);
        }

        // ---- the pod's spot: each fallback (review 2026-11-23)

        static float Plan(Raid r, int n, float x, float z) => (float)Math.Sqrt((r.Nav.NX[n] - x) * (r.Nav.NX[n] - x) + (r.Nav.NZ[n] - z) * (r.Nav.NZ[n] - z));

        [Test]
        public void ThePodSpot_FallsBackTo4To12m_WhenNoRingCellSeesTheDoor()
        {
            // a door point a few metres inside a vault's wall: no 6-8 m cell has a line to it, a street cell 4-12 m out does
            var r = Quiet(); var vr = new SplitMix(1);
            foreach (var v in r.Vaults)
                for (int dz = -6; dz <= 6; dz++)
                    for (int dx = -6; dx <= 6; dx++)
                    {
                        float x = v.X + dx, z = v.Z + dz;
                        int n = r.vaultPodNode(x, v.Floor, z, ref vr);
                        if (r.LastPodPass != 1) continue;
                        float d = Plan(r, n, x, z);
                        Assert.That(d, Is.InRange(4f, 12f));
                        Assert.LessOrEqual(Math.Abs(r.Nav.NY[n] - v.Floor), 2f);
                        return;
                    }
            Assert.Fail("no door point round the vaults needed the 4-12 m pass");
        }

        [Test]
        public void ThePodSpot_FallsBackToTheDoorsNode_WhenNoCellIsOnItsFloor()
        {
            var r = Quiet(); var v = Street(r); var vr = new SplitMix(1);
            float floor = v.Floor + 40f;   // high above the street: no node within 2 m of that height round the door
            int n = r.vaultPodNode(v.X, floor, v.Z, ref vr);
            Assert.AreEqual(2, r.LastPodPass);
            Assert.AreEqual(r.Nav.NodeAt(v.X, floor, v.Z), n);
            Assert.GreaterOrEqual(n, 0);
        }

        [Test]
        public void ThePodSpot_IsNone_OffTheMap_AndNoPodDrops()
        {
            var r = Quiet(); var vr = new SplitMix(1);
            Assert.AreEqual(-1, r.vaultPodNode(-200f, 1f, -200f, ref vr));
            Assert.AreEqual(-1, r.LastPodPass);
        }

        [Test]
        public void AMechOnTheRolledSpot_MovesThePodToAFreeCell()
        {
            var a = Quiet(2, 7); var va = Street(a);
            a.DevCrackVault(va.Index);
            var first = a.Pods[a.Pods.Count - 1];
            var b = Quiet(2, 7); var vb = Street(b);
            b.DevTeleport(b.Mechs[1], first.X, first.Z, first.Y);
            b.DevCrackVault(vb.Index);
            var o = b.Pods[b.Pods.Count - 1];
            Assert.AreEqual(0, b.LastPodPass);
            float dm = (float)Math.Sqrt((o.X - b.Mechs[1].X) * (o.X - b.Mechs[1].X) + (o.Z - b.Mechs[1].Z) * (o.Z - b.Mechs[1].Z));
            Assert.GreaterOrEqual(dm, HlTune.SupplyMechClear - 1e-3f, "never under a mech");
            Assert.That((float)Math.Sqrt((o.X - vb.X) * (o.X - vb.X) + (o.Z - vb.Z) * (o.Z - vb.Z)), Is.InRange(VaultTune.PodLo, VaultTune.PodHi));
        }

        [Test]
        public void TheSameMechPositions_GiveTheSameSpot()
        {
            Pod Crack()
            {
                var r = Quiet(2, 11); var v = Street(r);
                StandAt(r, r.Mechs[0], v, 3f); StandAt(r, r.Mechs[1], v, 7f);
                r.DevCrackVault(v.Index);
                return r.Pods[r.Pods.Count - 1];
            }
            var p = Crack(); var q = Crack();
            Assert.AreEqual(p.X, q.X); Assert.AreEqual(p.Y, q.Y); Assert.AreEqual(p.Z, q.Z); Assert.AreEqual(p.Type, q.Type);
        }

        [Test]
        public void NoVaultCrate_OnASweep()
        {
            foreach (bool street in new[] { false, true })
            {
                var l = Loadout.Starter(); l.CratePool = 0;   // a Sweep: no crate pool
                var r = Quiet(1, CrateSeed(street), 1, new[] { l }); var v = street ? Street(r) : Podium(r);
                r.DevCrackVault(v.Index);
                Assert.IsFalse(v.Crate, street ? "street" : "podium");
                Assert.IsTrue(v.Pod, "the pod still drops");
                Assert.AreEqual(0, r.Crates.Count);
            }
        }

        [Test]
        public void NoVaultCrate_WhenEveryLivingPilotHoldsACrateItem()
        {
            var r = Quiet(2, CrateSeed(), 1, new[] { Needy(), Needy() }); var v = Podium(r);
            r.Mechs[0].CrateItem = 1; r.Mechs[1].CrateItem = 2;
            r.DevCrackVault(v.Index);
            Assert.IsFalse(v.Crate);
        }

        [Test]
        public void AnUnopenedVaultCrate_KeepsTheEliteFromDroppingASecond()
        {
            var r = Quiet(1, CrateSeed(), 1, new[] { Needy() }); var v = Podium(r);
            StandAt(r, r.Mechs[0], v, 90f);   // away from the door: the crate stays unopened
            r.DevCrackVault(v.Index);
            Assert.AreEqual(1, r.Crates.Count);
            var el = r.SpawnAt(EnemyKind.Walker, true, r.Mechs[0].X + 30f, r.Mechs[0].Z);
            Assert.AreNotEqual(el.Id, r.CarrierId, "one pilot, one crate already owed: no carrier");
            el.Dropping = false; r.hitEnemy(el, 1e6f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(1, r.Crates.Count, "no phantom second crate");
        }

        [Test]
        public void APilotWithACrateItem_CannotTakeASecond()
        {
            var r = Quiet(1, CrateSeed(), 1, new[] { Needy() }); var v = Podium(r); var m = r.Mechs[0];
            r.DevCrackVault(v.Index);
            Assert.AreEqual(1, r.Crates.Count);
            m.CrateItem = 1;
            StandAt(r, m, v, 0.5f);
            Run(r, 5);
            Assert.AreEqual(1, r.Crates.Count, "left on the street");
            Assert.AreEqual(1, m.CrateItem);
        }

        // ---- the hash and co-op

        [Test]
        public void AnUntouchedRaid_HashesTheSame_WhetherTheViewsReadTheVaultsOrNot()
        {
            var a = new Raid(); var b = new Raid();
            for (int t = 0; t < 600; t++) { a.Step(new PilotInput[1]); b.Step(new PilotInput[1]); int n = b.Vaults.Count + b.Cameras.Count + b.VaultsLeft; }
            Assert.AreEqual(a.StateHash(), b.StateHash());
            Assert.AreEqual(0, b.VaultBreaches);
        }

        [Test]
        public void TheSameBreach_HashesTheSame_AndMovesTheHash()
        {
            ulong Play(bool crack)
            {
                var r = new Raid(); r.Dev.God = true;
                for (int t = 0; t < 600; t++) { if (crack && t == 120) r.DevCrackVault(1); r.Step(new PilotInput[1]); r.Events.Clear(); }
                return r.StateHash();
            }
            Assert.AreEqual(Play(true), Play(true));
            Assert.AreNotEqual(Play(false), Play(true));
        }

        [Test]
        public void ACoopPair_HostAndGuest_HashAlike_AfterAHoldAndABreach()
        {
            Raid Make() { var r = Quiet(2); return r; }
            var host = Make(); var guest = Make();
            var v = Street(host); var vg = guest.Vaults[v.Index];
            StandAt(host, host.Mechs[1], v, 2.5f); StandAt(guest, guest.Mechs[1], vg, 2.5f);
            var inp = Using(host, 1);
            for (int t = 0; t < Hold + 8 * Hz; t++) { host.Step(inp); guest.Step(inp); host.Events.Clear(); guest.Events.Clear(); }
            Assert.IsTrue(v.Cracked && vg.Cracked);
            Assert.AreEqual(host.StateHash(), guest.StateHash());
            Assert.AreEqual(1, host.PodsDropped, "one pod a vault, not one a pilot");
            Assert.AreEqual(host.PodsDropped, guest.PodsDropped);
            Assert.AreEqual(host.Mechs[1].Scrap, guest.Mechs[1].Scrap);
            Assert.AreEqual(VaultTune.Cubes, host.Stats.Total(1).ScrapVault, "cubes in the picker's wallet");
            Assert.AreEqual(0, host.Stats.Total(0).ScrapVault);
        }
    }
}
