using System.Collections.Generic;
using System.IO;
using Hardlight.Dev;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests.Dev
{
    // QA plan 2026-11-18: mk, item, setup, scenarios, scenario dump, check, and co-op scenarios behind DevScenario.CoopEnabled
    // (TDD-D42 Proposed). One rule per test; a bare Raid stands in for the game, as in DevConsoleTests.
    public class DevSetupTests
    {
        [SetUp] public void SwitchOff() => DevScenario.CoopEnabled = false;
        [TearDown] public void SwitchOffAfter() => DevScenario.CoopEnabled = false;

        static Raid NewRaid(bool waves = true, int level = 1, int players = 1, int seed = 77, int district = HlTune.Seed) => new Raid(seed, players, waves, district, HlTune.MechSpeed, null, level);
        static DevConsole Console(Raid r) => new DevConsole(DevContext.Of(r), new DevSession());
        static DevConsole Coop(Raid r, bool guest, bool inRaid)
        {
            var ctx = DevContext.Of(r); ctx.NetLocked = true; ctx.NetGuest = guest; ctx.NetInRaid = inRaid;
            return new DevConsole(ctx, new DevSession());
        }
        static PilotInput Idle(Raid r, int i = 0) { var m = r.Mechs[i]; return PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, 0); }
        static void Step(Raid r, int ticks) { var inp = new PilotInput[1]; for (int i = 0; i < ticks; i++) { inp[0] = Idle(r); r.Step(inp); r.Events.Clear(); } }
        static int Count(Raid r, EnemyKind k, bool elite) => r.Enemies.FindAll(e => e.Alive && e.Kind == k && e.Elite == elite).Count;

        // ---- setup

        [Test] public void Setup_ParsesToTheSameScenarioAsItsJson()
        {
            var s = DevConsole.ParseSetup("setup level 3 wave 4 elites 10 mk 3 god infinite heat cam far spawn \"sniper 2\" hand blackout decoy");
            var j = DevScenario.Parse("{\"name\":\"setup\",\"level\":3,\"wave\":4,\"elites\":10,\"mk\":3,\"flags\":{\"god\":true,\"infinite\":[\"heat\"]},\"camera\":\"far\",\"spawns\":[\"sniper 2\"],\"hand\":[1,4,0]}");
            Assert.AreEqual(j.ToJson(), s.ToJson());
        }

        [Test] public void Setup_SpawnTakesTheWordsUpToTheNextKey()
        {
            var s = DevConsole.ParseSetup("wave 2 spawn walker elite 3 god off");
            CollectionAssert.AreEqual(new[] { "walker elite 3" }, s.spawns); Assert.AreEqual(2, s.wave); Assert.IsFalse(s.flags.god);
        }

        [Test] public void Setup_FrameSaysFramesAreNotBuilt()
        {
            StringAssert.Contains("frames not built yet", Console(NewRaid(false)).Run("setup frame longshot"));
        }

        [Test] public void Setup_UnknownKeyIsRefusedAndChangesNothing()
        {
            var r = NewRaid(false); ulong before = r.StateHash();
            StringAssert.StartsWith("error:", Console(r).Run("setup wave 4 frobnicate 3"));
            Assert.AreEqual(before, r.StateHash());
        }

        [Test] public void Setup_KrosExampleBuildsTheScene()   // "wave 4, 10 elites, mk3 weapons"
        {
            var r = NewRaid(); var log = Console(r).Run("setup wave 4 elites 10 mk 3");
            Assert.AreEqual(4, r.Wave, log); Assert.AreEqual(10, Count(r, EnemyKind.Walker, true), log);
            Assert.AreEqual(3, r.Mechs[0].Loadout.MkOf("minigun")); Assert.AreEqual(3, r.Mechs[0].Loadout.MkOf("pile"));
            StringAssert.DoesNotContain("error", log);
        }

        // ---- mk

        [Test] public void Mk_TheRaidLoadoutReadsTheTier()
        {
            var r = NewRaid(false); var m = r.Mechs[0];
            StringAssert.StartsWith("mk 3", Console(r).Run("mk 3"));
            Assert.AreEqual(3, m.Loadout.MkOf("minigun")); Assert.AreEqual(3, m.Loadout.MkOf("pile"));
            Assert.AreEqual(1f + r.Rules.UpgradeDmg * 2, m.Stats.GunUp, 1e-5f); Assert.AreEqual(1f + r.Rules.UpgradeDmg * 2, m.Stats.HeavyUp, 1e-5f);
        }

        [Test] public void Mk_ClampsToOneToThree()
        {
            var r = NewRaid(false); var c = Console(r);
            c.Run("mk 9"); Assert.AreEqual(3, r.Mechs[0].Loadout.MkOf("minigun"));
            c.Run("mk -4"); Assert.AreEqual(1, r.Mechs[0].Loadout.MkOf("minigun"));
        }

        [Test] public void Mk_RefusesANonWeapon()
        {
            var r = NewRaid(false); var res = Console(r).Run("mk 3 jets");
            StringAssert.StartsWith("error:", res); StringAssert.Contains("not a weapon", res);
            Assert.AreEqual(1, r.Mechs[0].Loadout.MkOf("minigun"));
        }

        [Test] public void Mk_OnePartOnlyThatPart()
        {
            var r = NewRaid(false); Console(r).Run("mk 2 pile");
            Assert.AreEqual(2, r.Mechs[0].Loadout.MkOf("pile")); Assert.AreEqual(1, r.Mechs[0].Loadout.MkOf("minigun"));
        }

        [Test] public void Mk_NetsightSetsEveryAbility()
        {
            var r = NewRaid(false); Console(r).Run("mk 3 netsight");
            foreach (var id in new[] { NetsightRules.Blackout, NetsightRules.Ping, NetsightRules.Decoy, NetsightRules.Supply }) Assert.AreEqual(3, r.Mechs[0].Loadout.NetMkOf(id), "power " + id);
            Assert.AreEqual(1, r.Mechs[0].Loadout.MkOf("minigun"), "weapons untouched");
        }

        // ---- item

        [Test] public void Item_ParsesAPartSupplySlot3AndACode()
        {
            Assert.AreEqual(SalvageRules.PartItem("rail"), DevConsole.ParseItem("rail"));
            Assert.AreEqual(SalvageRules.SupplyItem, DevConsole.ParseItem("supply"));
            Assert.AreEqual(SalvageRules.Slot3Item, DevConsole.ParseItem("SLOT3"));
            Assert.AreEqual(SalvageRules.SupplyItem, DevConsole.ParseItem(SalvageRules.SupplyItem.ToString()));
            Assert.Throws<System.Exception>(() => DevConsole.ParseItem("dragon"));
            Assert.Throws<System.Exception>(() => DevConsole.ParseItem("999"));
        }

        [Test] public void Item_GivesAsTheCrateDoes_Once()
        {
            var save = CampaignSave.NewCampaign(1);
            StringAssert.EndsWith("given", DevConsole.GiveItem(save, DevConsole.ParseItem("rail")));
            Assert.IsTrue(save.Owned.Exists(o => o.Id == "rail")); Assert.IsTrue(SalvageRules.IsNew(save, "rail"));
            StringAssert.Contains("already held", DevConsole.GiveItem(save, DevConsole.ParseItem("rail")));
            DevConsole.GiveItem(save, SalvageRules.SupplyItem); Assert.IsTrue(save.NetUnlocked[NetsightRules.Supply]);
            Assert.IsNull(save.Validate(RulesProfile.Default), "the save stays valid");
        }

        [Test] public void Item_NeedsTheGarageSave()
        {
            StringAssert.Contains("running game", Console(NewRaid(false)).Run("item rail"));
        }

        // ---- policies

        [Test] public void Policy_OfEachNewCommand()
        {
            var c = Console(NewRaid(false));
            Assert.AreEqual(DevConsole.NetPolicy.Lobby, c.PolicyOf("mk"));
            Assert.AreEqual(DevConsole.NetPolicy.Lobby, c.PolicyOf("item"));
            Assert.AreEqual(DevConsole.NetPolicy.Any, c.PolicyOf("setup"));
            Assert.AreEqual(DevConsole.NetPolicy.Any, c.PolicyOf("scenarios"));
            Assert.AreEqual(DevConsole.NetPolicy.Any, c.PolicyOf("scenario"));
            Assert.AreEqual(DevConsole.NetPolicy.Any, c.PolicyOf("check"));
        }

        [Test] public void Coop_MkAndItemAreLobbyOnly()
        {
            var c = Coop(NewRaid(false), guest: false, inRaid: true);
            StringAssert.Contains("co-op lobby only", c.Run("mk 3"));
            StringAssert.Contains("co-op lobby only", c.Run("item rail"));
        }

        // ---- co-op scenarios (TDD-D42)

        [Test] public void Coop_SwitchOff_ScenarioAndSetupStayRefused()
        {
            foreach (var guest in new[] { false, true })
                foreach (var inRaid in new[] { false, true })
                {
                    var r = NewRaid(false); ulong before = r.StateHash(); var c = Coop(r, guest, inRaid);
                    StringAssert.Contains("off in co-op", c.Run("setup wave 4 god"));
                    StringAssert.Contains("off in co-op", c.Run("scenario wave4-elites-mk3"));
                    Assert.AreEqual(0, c.NetQueue.Pending); Assert.AreEqual(0, c.NetQueue.Deferred); Assert.AreEqual(before, r.StateHash());
                }
        }

        [Test] public void Coop_AnyoneMayDumpAndCheck()
        {
            var c = Coop(NewRaid(false), guest: true, inRaid: true);
            StringAssert.StartsWith("ok", c.Run("check"));
            StringAssert.Contains("no scenario applied", c.Run("scenario dump"));
        }

        [Test] public void Coop_GuestLobby_GarageSideOnly()
        {
            DevScenario.CoopEnabled = true;
            var r = NewRaid(false); ulong before = r.StateHash(); var c = Coop(r, guest: true, inRaid: false);
            var log = c.Run("setup loadout tank mk 3 wave 4 elites 10 god seed 9");
            StringAssert.Contains("loadout tank: loadout tank", log);
            StringAssert.Contains("mk 3: mk 3", log);
            StringAssert.Contains("wave 4: skipped: host only", log); StringAssert.Contains("spawn walker elite 10: skipped: host only", log); StringAssert.Contains("god on: skipped: host only", log);
            StringAssert.Contains("seed: skipped in co-op", log);
            Assert.AreEqual(0, c.NetQueue.Pending); Assert.AreEqual(0, c.NetQueue.Deferred);
            Assert.AreEqual(before, r.StateHash(), "the lobby's change is my save's, not a raid's");
        }

        [Test] public void Coop_GuestInRaid_IsRefused()
        {
            DevScenario.CoopEnabled = true;
            var r = NewRaid(false); ulong before = r.StateHash(); var c = Coop(r, guest: true, inRaid: true);
            StringAssert.Contains("error", c.Run("setup wave 4 elites 10"));
            Assert.AreEqual(0, c.NetQueue.Pending); Assert.AreEqual(before, r.StateHash());
        }

        [Test] public void Coop_HostLobby_QueuesThenDrainsOneOpATickFromTheFirstRaidTick()
        {
            DevScenario.CoopEnabled = true;
            var lobby = NewRaid(false); var c = Coop(lobby, guest: false, inRaid: false);
            var log = c.Run("setup wave 4 elites 10 god rscrap 50");
            StringAssert.Contains("rscrap: skipped in co-op", log);
            Assert.AreEqual(0, c.NetQueue.Pending, "nothing rides the lobby"); Assert.AreEqual(2, c.NetQueue.Deferred);
            var a = NewRaid();
            var p1 = c.NetQueue.Stamp(a, Idle(a));
            Assert.AreEqual(DevOps.Set | DevOps.God, p1.DevFlags); Assert.AreEqual(DevOps.Wave, p1.DevOp); Assert.AreEqual(4, p1.DevArg);
            var p2 = c.NetQueue.Stamp(a, Idle(a));
            Assert.AreEqual(DevOps.Spawn, p2.DevOp);
            DevOps.UnpackSpawn(p2.DevArg, out var kind, out bool elite, out int n);
            Assert.AreEqual(EnemyKind.Walker, kind); Assert.IsTrue(elite); Assert.AreEqual(10, n);
            Assert.AreEqual(0, c.NetQueue.Stamp(a, Idle(a)).DevFlags, "drained");
            Assert.AreEqual(0, c.NetQueue.Deferred);
            var b = NewRaid();
            Assert.AreEqual(0, c.NetQueue.Stamp(b, Idle(b)).DevFlags, "the raid after gets none of it");
        }

        [Test] public void Coop_HostInRaid_QueuesThroughTheFrame()
        {
            DevScenario.CoopEnabled = true;
            var r = NewRaid(); ulong before = r.StateHash(); var c = Coop(r, guest: false, inRaid: true);
            c.Run("setup wave 4 elites 10 god");
            Assert.AreEqual(before, r.StateHash(), "not until the frame"); Assert.AreEqual(2, c.NetQueue.Pending);
        }

        [Test] public void Coop_Loopback_AHostScenarioLandsOnBothMachinesWithEqualHashes()
        {
            DevScenario.CoopEnabled = true;
            var host = NewRaid(players: 2); var guest = NewRaid(players: 2);
            var c = Coop(host, guest: false, inRaid: false);
            c.Run("setup wave 4 elites 10 god");
            var frame = new PilotInput[2];
            for (int t = 0; t < 120; t++)
            {
                frame[0] = c.NetQueue.Stamp(host, Idle(host, 0)); frame[1] = Idle(host, 1);   // the host's sampled input and the guest's, one frame for both
                host.Step(frame); guest.Step(frame); host.Events.Clear(); guest.Events.Clear();
                Assert.AreEqual(host.StateHash(), guest.StateHash(), "StateHash differs at tick " + host.Tick);
            }
            foreach (var r in new[] { host, guest })
            {
                Assert.AreEqual(4, r.Wave); Assert.IsTrue(r.Dev.God); Assert.IsTrue(r.Dev.Used, "a dev raid on every machine");
                Assert.AreEqual(10, r.Enemies.FindAll(e => e.Kind == EnemyKind.Walker && e.Elite).Count);
            }
        }

        // ---- scenarios, dump

        static string ScenarioDir => Path.Combine(Application.dataPath, "Hardlight", "Dev", "Scenarios");

        [Test] public void EveryScenarioFile_ParsesAndNamesOnlyKnownCommands()
        {
            var cmdNames = new List<string>(Console(NewRaid(false)).CommandNames());
            foreach (var file in Directory.GetFiles(ScenarioDir, "*.json"))
            {
                var n = Path.GetFileNameWithoutExtension(file);
                var s = DevScenario.Parse(File.ReadAllText(file));
                Assert.AreEqual(n, s.name, n + " is named by its file");
                if (s.loadout.Length > 0) Assert.IsTrue(DevConsole.Presets.ContainsKey(s.loadout), n + " loadout");
                if (s.camera.Length > 0) CollectionAssert.Contains(DevConsole.CameraNames, s.camera, n + " camera");
                Assert.That(s.mk, Is.InRange(0, 3), n + " mk"); Assert.That(s.netmk, Is.InRange(0, 3), n + " netmk"); Assert.That(s.elites, Is.InRange(0, DevOps.MaxSpawn), n + " elites");
                foreach (var it in s.items) Assert.DoesNotThrow(() => DevConsole.ParseItem(it), n + " item " + it);
                if (s.spawns.Count > 0) { var r = NewRaid(false); var c = Console(r); foreach (var sp in s.spawns) { StringAssert.DoesNotContain("error", c.Run("spawn " + sp), n + " spawn " + sp); r.ClearEnemies(); } }
                foreach (var st in s.script) CollectionAssert.Contains(cmdNames, st.cmd.Split(' ')[0], n + " script " + st.cmd);
                foreach (var cm in s.commands) CollectionAssert.Contains(cmdNames, cm.Split(' ')[0], n + " command " + cm);
            }
        }

        [Test] public void NewPresets_Exist()
        {
            foreach (var n in new[] { "wave4-elites-mk3", "break-cap", "break-extract-order" }) Assert.IsTrue(File.Exists(Path.Combine(ScenarioDir, n + ".json")), n);
            var s = DevScenario.Parse(File.ReadAllText(Path.Combine(ScenarioDir, "wave4-elites-mk3.json")));
            Assert.AreEqual(3, s.level); Assert.AreEqual(4, s.wave); Assert.AreEqual("demolition", s.loadout); Assert.AreEqual(3, s.mk); Assert.AreEqual(10, s.elites);
        }

        [Test] public void Scenarios_ListsTheBuiltInsWithNotes()
        {
            var res = Console(NewRaid(false)).Run("scenarios");
            StringAssert.Contains("wave4-elites-mk3 - ", res); StringAssert.Contains("break-cap", res);
        }

        [Test] public void Dump_WritesTheLastScenarioBack()
        {
            var r = NewRaid(false); var c = Console(r);
            c.Run("setup wave 2 god mk 2");
            var json = c.Run("scenario dump");
            var back = DevScenario.Parse(json);
            Assert.AreEqual(2, back.wave); Assert.IsTrue(back.flags.god); Assert.AreEqual(2, back.mk); StringAssert.Contains("dumped at tick", back.note);
            var path = Path.Combine(Path.GetTempPath(), "hl-dump-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                StringAssert.StartsWith("scenario dump", c.Run("scenario dump " + path));
                Assert.AreEqual(2, DevScenario.Parse(File.ReadAllText(path)).wave);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        // ---- check

        [Test] public void Check_PassesAnIdleRaid_OnSeedsOneToThree()   // no inputs, not an autopilot
        {
            for (int seed = 1; seed <= 3; seed++)
            {
                var r = NewRaid(seed: seed, district: seed); var chk = new DevChecks();
                var inp = new PilotInput[1];
                for (int t = 0; t < 600; t++)
                {
                    inp[0] = default; r.Step(inp); r.Events.Clear();
                    var res = chk.Check(r); Assert.AreEqual("ok", res, "seed " + seed + " tick " + r.Tick);
                }
            }
        }

        [Test] public void Check_NeverChangesTheRaid()
        {
            var r = NewRaid(); Step(r, 30); ulong before = r.StateHash(); int tick = r.Tick;
            var c = Console(r); c.Run("check"); c.Run("check stall 5"); c.Run("check");
            Assert.AreEqual(before, r.StateHash()); Assert.AreEqual(tick, r.Tick);
        }

        [Test] public void Check_FlagsANaN()
        {
            var r = NewRaid(false); r.Mechs[0].Heat = float.NaN;
            StringAssert.Contains("FAIL nan", new DevChecks().Check(r));
        }

        [Test] public void Check_FlagsAMechOutsideTheBox()
        {
            var r = NewRaid(false); r.Mechs[0].X = -50f;
            StringAssert.Contains("FAIL nan: mech 0 outside the district box", new DevChecks().Check(r));
        }

        [Test] public void Check_FlagsACapBreach()
        {
            var r = NewRaid(false); var chk = new DevChecks();
            var m = r.Mechs[0];
            for (int i = 0; i <= chk.AliveCap; i++) r.SpawnAt(EnemyKind.Drone, false, m.X + 20 + (i % 10), m.Z + (i / 10) % 10);
            StringAssert.Contains("over the cap", chk.Check(r));
        }

        [Test] public void Check_FlagsASixtySecondStall()
        {
            var r = NewRaid(false); var chk = new DevChecks();
            Assert.AreEqual("ok", chk.Check(r));
            r.Tick += 59 * FixedClock.Hz; Assert.AreEqual("ok", chk.Check(r), "59 s is not yet a stall");
            r.Tick += 1 * FixedClock.Hz; StringAssert.Contains("FAIL softlock", chk.Check(r));
        }

        [Test] public void Check_FlagsExtractWithTheBossAlive()
        {
            var r = NewRaid(false); var boss = r.SpawnAt(EnemyKind.Boss, false, r.Mechs[0].X + 30, r.Mechs[0].Z);
            r.Phase = ExtractPhase.Charge; r.ChargeBossId = boss.Id; r.State = RaidState.Extracted;
            StringAssert.Contains("FAIL sequence: extracted with wave 5's boss", new DevChecks().Check(r));
        }

        [Test] public void Check_ASkippedWaveIsFlagged_ButNotAConsoleJump()
        {
            var r = NewRaid(); var chk = new DevChecks(); chk.Check(r);
            r.Wave += 2; StringAssert.Contains("FAIL sequence: wave", chk.Check(r));
            var r2 = NewRaid(); var c = Console(r2); c.Run("check"); c.Run("wave 4");
            Assert.AreEqual("ok", c.Run("check"));
        }
    }
}
