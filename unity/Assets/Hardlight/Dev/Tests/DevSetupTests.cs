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
    // (TDD-D42 Accepted: on by default, the switch is a kill switch). One rule per test; a bare Raid stands in for the game, as in DevConsoleTests.
    public class DevSetupTests
    {
        [SetUp] public void SwitchDefault() => DevScenario.CoopEnabled = true;
        [TearDown] public void SwitchDefaultAfter() => DevScenario.CoopEnabled = true;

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
            Assert.AreEqual(4, r.Row, log); Assert.AreEqual(10, Count(r, EnemyKind.Walker, true), log);
            Assert.AreEqual(3, r.Mechs[0].Loadout.MkOf("minigun")); Assert.AreEqual(3, r.Mechs[0].Loadout.MkOf("pile"));
            StringAssert.DoesNotContain("error", log);
        }

        [Test] public void Setup_Elites_SpreadInARing_NeverStacked()
        {
            var r = NewRaid(); Console(r).Run("setup wave 4 elites 10 god");
            var el = r.Enemies.FindAll(e => e.Alive && e.Kind == EnemyKind.Walker && e.Elite);
            Assert.AreEqual(10, el.Count);
            float min = float.MaxValue;
            for (int i = 0; i < el.Count; i++) for (int j = i + 1; j < el.Count; j++) { float dx = el[i].X - el[j].X, dz = el[i].Z - el[j].Z; min = Mathf.Min(min, Mathf.Sqrt(dx * dx + dz * dz)); }
            Assert.Greater(min, 4f, "release pass: no two Elites stand on each other");
        }

        // ---- TDD-D50: setup and scenario fields mark the campaign dev as their own commands would

        [Test] public void Setup_GarageAndSoloRaidFields_MarkTheCampaign()
        {
            foreach (var line in new[] { "setup mk 3", "setup god", "setup rscrap 50", "setup wave 3", "setup bw 40", "setup infinite heat" })
            {
                var c = Console(NewRaid()); var log = c.Run(line);
                Assert.IsTrue(c.MarkedDev, line + " marks the campaign: " + log);
            }
        }

        [Test] public void Scenario_Wave4ElitesMk3_MarksTheCampaign()
        {
            var c = Console(NewRaid()); var log = c.Run("scenario wave4-elites-mk3");
            StringAssert.DoesNotContain("error", log); Assert.IsTrue(c.MarkedDev, log);
        }

        [Test] public void Setup_ViewFieldsOrAFailedField_DoNotMark()
        {
            var c = Console(NewRaid());
            c.Run("setup cam far"); c.Run("setup check"); c.Run("setup scrap 50");   // scrap needs the running game: it fails here, so it marks nothing
            Assert.IsFalse(c.MarkedDev);
        }

        [Test] public void Setup_InTheCoopLobby_TheHostsRaidSideDoesNotMark()   // (b): in co-op the raid side rides the host's input and marks the raid Dev.Used
        {
            var c = Coop(NewRaid(), guest: false, inRaid: false);
            var log = c.Run("setup god wave 3");
            StringAssert.Contains("queued", log); Assert.IsFalse(c.MarkedDev, log);
        }

        [Test] public void SetupMk3_WithTheRunningGame_MarksItsCampaign()
        {
            string dirWas = Hardlight.Runtime.HlGame.SaveDirOverride;
            var go = new GameObject("dev-setup-game");
            try
            {
                var g = go.AddComponent<Hardlight.Runtime.HlGame>(); g.Campaign = new Campaign(CampaignSave.NewCampaign(4242));
                var c = new DevConsole(DevContext.Of(null, g), new DevSession());
                c.Run("setup mk 3");   // the restart after the garage side needs a scene; the mk lands first
                Assert.AreEqual(3, g.Campaign.Owned("minigun").Mk);
                Assert.IsTrue(g.IsDevCampaign);
            }
            finally { Hardlight.Runtime.HlGame.SaveDirOverride = dirWas; Object.DestroyImmediate(go); }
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

        [Test] public void Coop_DefaultIsOn_HostInRaidSetupWaveIsAccepted()
        {
            Assert.IsTrue(DevScenario.CoopEnabled, "TDD-D42 accepted: on by default");
            var r = NewRaid(); var c = Coop(r, guest: false, inRaid: true);
            var log = c.Run("setup wave 4");
            StringAssert.DoesNotContain("off in co-op", log);
            Assert.Greater(c.NetQueue.Pending, 0, log);
        }

        [Test] public void Coop_SwitchOff_ScenarioAndSetupStayRefused()
        {
            DevScenario.CoopEnabled = false;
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
            var r = NewRaid(false); ulong before = r.StateHash(); var c = Coop(r, guest: true, inRaid: true);
            StringAssert.Contains("error", c.Run("setup wave 4 elites 10"));
            Assert.AreEqual(0, c.NetQueue.Pending); Assert.AreEqual(before, r.StateHash());
        }

        [Test] public void Coop_HostLobby_QueuesThenDrainsOneOpATickFromTheFirstRaidTick()
        {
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
            var r = NewRaid(); ulong before = r.StateHash(); var c = Coop(r, guest: false, inRaid: true);
            c.Run("setup wave 4 elites 10 god");
            Assert.AreEqual(before, r.StateHash(), "not until the frame"); Assert.AreEqual(2, c.NetQueue.Pending);
        }

        [Test] public void Coop_Loopback_AHostScenarioLandsOnBothMachinesWithEqualHashes()
        {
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
                Assert.AreEqual(4, r.Row); Assert.IsTrue(r.Dev.God); Assert.IsTrue(r.Dev.Used, "a dev raid on every machine");
                Assert.AreEqual(10, r.Enemies.FindAll(e => e.Kind == EnemyKind.Walker && e.Elite).Count);
            }
        }

        // ---- round 2: the lobby deferral's life, the cap, co-op spawns with ahead, commands[] in the lobby

        static DevConsole HostLobby(out Raid lobby) { lobby = NewRaid(false); return Coop(lobby, guest: false, inRaid: false); }

        [Test] public void Coop_LeavingTheRoomDropsTheLobbyDeferral()   // review #1, EX-2
        {
            var c = HostLobby(out _); c.Run("setup wave 5 elites 40 god");
            Assert.Greater(c.NetQueue.Deferred, 0);
            Assert.IsFalse(c.DropStaleDeferral(), "kept while still the host in the lobby");
            c.Ctx.NetLocked = false;                                       // the room closed, a disconnect, or a solo raid
            Assert.IsTrue(c.DropStaleDeferral()); Assert.AreEqual(0, c.NetQueue.Deferred);
            c.Ctx.NetLocked = true;                                        // host again, in a new room
            var a = NewRaid();
            Assert.AreEqual(0, c.NetQueue.Stamp(a, Idle(a)).DevFlags, "nothing from the old room lands");
        }

        [Test] public void Coop_TurningGuestDropsTheLobbyDeferral()
        {
            var c = HostLobby(out _); c.Run("setup god wave 3");
            c.Ctx.NetGuest = true; Assert.IsTrue(c.DropStaleDeferral()); Assert.AreEqual(0, c.NetQueue.Deferred);
        }

        [Test] public void Coop_TheLobbyQueueIsCapped()   // EX-3
        {
            var c = HostLobby(out _);
            for (int i = 0; i < NetDevQueue.MaxDeferred; i++) StringAssert.DoesNotContain("error", c.DeferRaidLine("spawn drone 40"));
            Assert.Throws<System.Exception>(() => c.DeferRaidLine("spawn drone 40"));
            StringAssert.Contains("lobby queue is full", c.Run("setup elites 40"));
            Assert.AreEqual(NetDevQueue.MaxDeferred, c.NetQueue.Deferred);
        }

        [Test] public void Coop_SpawnAheadIsDroppedWithANote_LobbyAndRaid()   // review #5
        {
            var c = HostLobby(out _);
            var log = c.Run("setup spawn drone 3 ahead 30 spawn walker at 10 10");
            StringAssert.Contains("ahead skipped in co-op", log); StringAssert.DoesNotContain("error", log);
            Assert.AreEqual(2, c.NetQueue.Deferred);
            var r = NewRaid(false); var h = Coop(r, guest: false, inRaid: true);
            log = h.Run("scenario break-cap");
            StringAssert.Contains("ahead skipped in co-op", log); StringAssert.DoesNotContain("spawn drone 40 ahead 30: error", log);
            Assert.AreEqual(6, h.NetQueue.Pending, "six spawn lines ride the frame");
            Assert.AreEqual("spawn drone 3", DevConsole.CoopSpawnLine("spawn drone 3 ahead 30", out bool d)); Assert.IsTrue(d);
        }

        [Test] public void Coop_RaidCommandsInCommandsAreDeferredInTheLobby()   // review #14
        {
            var c = HostLobby(out _);
            var log = DevScenario.Parse("{\"commands\":[\"god on\",\"killall\",\"cam far\"]}").Apply(c);
            StringAssert.Contains("killall: killall (co-op: queued", log);
            Assert.AreEqual(1, c.NetQueue.Deferred);
            var a = NewRaid(); var p = c.NetQueue.Stamp(a, Idle(a));
            Assert.AreEqual(DevOps.Set | DevOps.God, p.DevFlags); Assert.AreEqual(DevOps.KillAll, p.DevOp);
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

        [Test] public void Dump_WritesTheSeedAndLevelAsFields()   // review #3
        {
            var r = NewRaid(false); var c = Console(r);
            c.Run("setup god");
            var back = DevScenario.Parse(c.Run("scenario dump"));
            Assert.AreEqual(r.Seed.ToString(), back.seed); Assert.AreEqual(r.LevelNo, back.level);
            c.Run("setup seed abc level 2");
            back = DevScenario.Parse(c.Run("scenario dump"));
            Assert.AreEqual("abc", back.seed, "a set seed is kept"); Assert.AreEqual(2, back.level);
        }

        [Test] public void Paths_AreRelativeToTheRepoRoot_ForLoadAndDump()   // review #2
        {
            var rel = "unity/Temp/hl-repro-test-" + System.Guid.NewGuid().ToString("N") + ".json";
            var full = Path.Combine(DevConsole.RepoRoot, rel);
            Assert.IsTrue(Directory.Exists(Path.Combine(DevConsole.RepoRoot, "unity", "Assets")), "the repo root holds the Unity project");
            try
            {
                var c = Console(NewRaid(false)); c.Run("setup wave 2");
                StringAssert.Contains(Path.GetFullPath(full), c.Run("scenario dump " + rel));
                Assert.IsTrue(File.Exists(full));
                var res = Console(NewRaid(false)).Run("scenario " + rel);
                StringAssert.DoesNotContain("no scenario file", res); StringAssert.StartsWith("scenario setup", res);
            }
            finally { if (File.Exists(full)) File.Delete(full); }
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

        // review #4: a softlock is the game failing to move on while a pilot plays; a pilot who waits is never one
        static void MovePilot(Raid r) => r.Mechs[0].X += DevChecks.PilotCell + 1f;

        [Test] public void Check_FlagsASixtySecondStall_WhileAPilotPlays()
        {
            var r = NewRaid(false); var chk = new DevChecks();
            Assert.AreEqual("ok", chk.Check(r));
            r.Tick += 30 * FixedClock.Hz; MovePilot(r); Assert.AreEqual("ok", chk.Check(r));
            r.Tick += 29 * FixedClock.Hz; MovePilot(r); Assert.AreEqual("ok", chk.Check(r), "59 s is not yet a stall");
            r.Tick += 1 * FixedClock.Hz; StringAssert.Contains("FAIL softlock", chk.Check(r));
        }

        [Test] public void Check_AnIdlePilotIsNeverASoftlock()   // break-cap: a god mech that does not fight
        {
            var r = NewRaid(false); var chk = new DevChecks(); chk.Check(r);
            for (int s = 0; s < 4; s++) { r.Tick += 30 * FixedClock.Hz; Assert.AreEqual("ok", chk.Check(r), "after " + (s + 1) * 30 + " s"); }
        }

        [Test] public void Check_TheWalkToTheTerminalIsNeverASoftlock()   // Approach: the pilot is the one the raid waits for
        {
            var r = NewRaid(false); r.Phase = ExtractPhase.Approach; var chk = new DevChecks(); chk.Check(r);
            for (int s = 0; s < 4; s++) { r.Tick += 30 * FixedClock.Hz; MovePilot(r); Assert.AreEqual("ok", chk.Check(r)); }
        }

        [Test] public void Check_DamageCountsAsProgress()
        {
            var r = NewRaid(false); var e = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 30, r.Mechs[0].Z); var chk = new DevChecks(); chk.Check(r);
            for (int s = 0; s < 4; s++) { r.Tick += 30 * FixedClock.Hz; MovePilot(r); e.Hp -= 20f; Assert.AreEqual("ok", chk.Check(r)); }
        }

        // ---- round 3: waits the pilot holds in Boss and Charge (R2-2), stalls in Approach and the Extract prompt (R2-3)

        static void Every30s(Raid r, DevChecks chk, int times, System.Action each, string want = "ok")
        {
            for (int s = 0; s < times; s++) { r.Tick += 30 * FixedClock.Hz; each(); var res = chk.Check(r); if (want == "ok") Assert.AreEqual("ok", res, "after " + (s + 1) * 30 + " s"); }
        }

        [Test] public void Check_AFullChargeHeldForTheBossIsThePilotsWait()
        {
            var r = NewRaid(false); r.Phase = ExtractPhase.Boss; r.Charge = 1f; Assume.That(r.ChargedHold);
            var chk = new DevChecks(); chk.Check(r);
            Every30s(r, chk, 4, () => MovePilot(r));
        }

        [Test] public void Check_NobodyInTheZoneIsThePilotsWait()
        {
            var r = NewRaid(false); r.Phase = ExtractPhase.Charge; r.Charge = 0.4f; Assume.That(r.InsideCount() == 0, "the mech starts far from the point");
            var chk = new DevChecks(); chk.Check(r);
            Every30s(r, chk, 4, () => MovePilot(r));
        }

        [Test] public void Check_AChargeStuckWithAPilotInTheZoneIsASoftlock()
        {
            var r = NewRaid(false); r.Phase = ExtractPhase.Charge; r.Charge = 0.4f;
            var m = r.Mechs[0]; m.X = r.ExtractX; m.Z = r.ExtractZ; m.Y = r.ExtractY; m.Grounded = true; m.Firing = true;
            Assume.That(r.InsideCount() == 1, "the mech stands on the point");
            var chk = new DevChecks(); chk.Check(r);
            r.Tick += 59 * FixedClock.Hz; Assert.AreEqual("ok", chk.Check(r));
            r.Tick += 1 * FixedClock.Hz; StringAssert.Contains("FAIL softlock", chk.Check(r));
        }

        [Test] public void Check_ATerminalHoldThatNeverStartsWaveFiveIsASoftlock()
        {
            var r = NewRaid(false); r.Phase = ExtractPhase.Approach; r.Mechs[0].ActivateT = 0.5f;
            var chk = new DevChecks(); chk.Check(r);
            r.Tick += 59 * FixedClock.Hz; Assert.AreEqual("ok", chk.Check(r));
            r.Tick += 1 * FixedClock.Hz; StringAssert.Contains("held Use at the terminal", chk.Check(r));
            var r2 = NewRaid(false); r2.Phase = ExtractPhase.Approach; var chk2 = new DevChecks(); chk2.Check(r2);
            Every30s(r2, chk2, 4, () => r2.Mechs[0].ActivateT = r2.Mechs[0].ActivateT > 0 ? 0f : 0.5f);   // let go between checks: a new hold each time
        }

        [Test] public void Check_AnExtractTimerThatStopsIsASoftlock()
        {
            var r = NewRaid(false); r.Choosing = true; r.ChooseT = 3f;
            var chk = new DevChecks(); chk.Check(r);
            r.Tick += 60 * FixedClock.Hz; StringAssert.Contains("Extract prompt's timer stopped", chk.Check(r));
            var r2 = NewRaid(false); r2.Choosing = true; r2.ChooseT = 6f; var chk2 = new DevChecks(); chk2.Check(r2);
            Every30s(r2, chk2, 3, () => r2.ChooseT -= 1f);
        }

        // ---- round 3: the repo root (R2-4)

        [Test] public void RepoRoot_IsTheFolderWithGitOrClaudeMd()
        {
            var root = DevConsole.RepoRoot;
            Assert.IsTrue(Directory.Exists(Path.Combine(root, ".git")) || File.Exists(Path.Combine(root, ".git")) || File.Exists(Path.Combine(root, "CLAUDE.md")), root);
            var tmp = Path.Combine(Path.GetTempPath(), "hl-root-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(tmp, "a", "b", "c")); File.WriteAllText(Path.Combine(tmp, "a", "CLAUDE.md"), "x");
                Assert.AreEqual(Path.GetFullPath(Path.Combine(tmp, "a")), DevConsole.FindRepoRoot(Path.Combine(tmp, "a", "b", "c")));
            }
            finally { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); }
        }

        [Test] public void FindScenario_TakesABuiltInARepoPathOrLeavesItAlone()   // what -hlscenario resolves through (HlDev.Early)
        {
            Assert.AreEqual("break-cap", DevConsole.FindScenario("break-cap"), "a built-in name stays a name");
            var rel = "unity/Assets/Hardlight/Dev/Scenarios/break-cap.json";
            Assert.AreEqual(Path.GetFullPath(Path.Combine(DevConsole.RepoRoot, rel)), DevConsole.FindScenario(rel));
            Assert.AreEqual("no/such/file.json", DevConsole.FindScenario("no/such/file.json"));
        }

        [Test] public void Check_AFailedOrNoOpWaveAllowsNoJump()   // review #7
        {
            var r = NewRaid(); Step(r, 120); Assume.That(r.Row, Is.GreaterThanOrEqualTo(1));
            var c = Console(r); c.Run("check");
            c.Run("wave " + r.Row);                                       // the same wave: no jump
            r.DevSetStage(r.UplinkStage + 2); StringAssert.Contains("FAIL sequence: wave", c.Run("check"));
            var r2 = NewRaid(); Step(r2, 120); var c2 = Console(r2); c2.Run("check");
            r2.State = RaidState.Lost; StringAssert.StartsWith("error", c2.Run("wave 4"));   // refused: the raid is over
            r2.State = RaidState.Playing; r2.DevSetStage(r2.UplinkStage + 2); StringAssert.Contains("FAIL sequence: wave", c2.Run("check"));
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
            r.DevSetStage(r.UplinkStage + 2); StringAssert.Contains("FAIL sequence: wave", chk.Check(r));
            var r2 = NewRaid(); var c = Console(r2); c.Run("check"); c.Run("wave 4");
            Assert.AreEqual("ok", c.Run("check"));
        }
    }
}
