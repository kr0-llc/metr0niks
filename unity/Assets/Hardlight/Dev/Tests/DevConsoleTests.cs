using System.Collections.Generic;
using System.IO;
using Hardlight.Dev;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests.Dev
{
    // One rule per test. A bare Raid stands in for the game, so these run in EditMode with no scene and no save.
    public class DevConsoleTests
    {
        // Verifier pass 3 (P3-1): the console draws its text with a font this machine has (Linux has no Consolas or Courier New)
        [Test]
        public void ConsoleFont_DrawsGlyphsOnThisMachine()
        {
            var f = DevHost.ConsoleFont();
            Assert.IsNotNull(f);
            f.RequestCharactersInTexture("help", 14);
            Assert.IsTrue(f.GetCharacterInfo('h', out var ci, 14), f.name + " has no glyph for h");
            Assert.Greater(ci.advance, 0, f.name);
        }

        // kr0 2026-12-01 (0bf967f1): the public build's console keeps only the clear, op and mission-jump commands
        [Test]
        public void ThePublicConsole_KeepsOnlyTheShortList_AndRefusesTheRest()
        {
            bool was = DevConsole.PublicOnly;
            try
            {
                DevConsole.PublicOnly = true;
                var c = new DevConsole(DevContext.Of(null), new DevSession());
                var names = new List<string>(c.CommandNames());
                CollectionAssert.AreEquivalent(DevConsole.PublicCommands, names);
                StringAssert.StartsWith("error", c.Exec("god"), "a dev-only command is not there");
                StringAssert.DoesNotContain("god", c.Exec("help"));
                DevConsole.PublicOnly = false;
                Assert.Greater(new List<string>(new DevConsole(DevContext.Of(null), new DevSession()).CommandNames()).Count, DevConsole.PublicCommands.Length, "the full console is unchanged");
            }
            finally { DevConsole.PublicOnly = was; }
        }

        // The look switches are statics and domain reload is off: start and end every test at the defaults (review #7, slice K), so a test or a
        // play session that left `look night off` cannot fail the look tests here.
        [SetUp] public void LookDefaults() => Hardlight.Runtime.Dressing.LookProfile.SetAll(true);
        [TearDown] public void LookDefaultsAfter() => Hardlight.Runtime.Dressing.LookProfile.SetAll(true);

        static Raid NewRaid(bool waves = true, int level = 1) => new Raid(77, 1, waves, HlTune.Seed, HlTune.MechSpeed, null, level);
        static DevConsole Console(Raid r) => new DevConsole(DevContext.Of(r), new DevSession());
        static void Step(Raid r, int ticks, PilotInput? input = null)
        {
            var inp = new PilotInput[1];
            for (int i = 0; i < ticks; i++) { inp[0] = input ?? Idle(r); r.Step(inp); r.Events.Clear(); }
        }
        static PilotInput Idle(Raid r) { var m = r.Mechs[0]; return PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, 0); }
        static PilotInput Walk(Raid r, float mx, float mz) { var m = r.Mechs[0]; return PilotInput.Make(mx, mz, m.X + 40 * Mathf.Sign(mx == 0 ? 1 : mx), m.Y + 7, m.Z, 0); }

        // ---- help and parsing

        [Test]
        public void Help_ListsEveryCommandOnItsOwnLine()
        {
            var c = Console(NewRaid());
            var help = c.Run("help");
            foreach (var name in c.CommandNames()) StringAssert.Contains("\n  " + name, "\n" + help.Replace("Hardlight dev commands (a; b runs both):", ""));
            foreach (var must in new[] { "level", "wave", "seed", "restart", "scrap", "rscrap", "bandwidth", "heat", "armor", "atb", "give", "fit", "loadout", "hand", "god", "noclip", "infinite", "freeze", "timescale", "spawn", "clear", "killall", "boss", "tp", "cam", "look", "netsight", "hud", "photo", "screenshot", "log", "scenario" })
                CollectionAssert.Contains(new List<string>(c.CommandNames()), must);
        }

        // fix round W (c): `photo on|off` sets HlPhoto.On (every world guide reads it) and changes no rule; with no argument it reports
        [Test]
        public void Photo_SetsPhotoMode_AndOffRestoresIt_WithoutTouchingTheRaid()
        {
            bool was = Hardlight.Runtime.HlPhoto.On;
            try
            {
                Hardlight.Runtime.HlPhoto.On = false;
                var r = NewRaid(); ulong before = r.StateHash(); var c = Console(r);
                Assert.AreEqual("photo on", c.Run("photo on"));
                Assert.IsTrue(Hardlight.Runtime.HlPhoto.On);
                Assert.AreEqual("photo on", c.Run("photo"), "no argument: the state");
                Assert.AreEqual("photo off", c.Run("photo off"));
                Assert.IsFalse(Hardlight.Runtime.HlPhoto.On);
                Assert.AreEqual(before, r.StateHash(), "view only");
            }
            finally { Hardlight.Runtime.HlPhoto.On = was; }
        }

        [Test]
        public void UnknownCommand_SaysSoAndChangesNothing()
        {
            var r = NewRaid(); ulong before = r.StateHash();
            StringAssert.StartsWith("error: unknown command", Console(r).Run("frobnicate 3"));
            Assert.AreEqual(before, r.StateHash());
        }

        [Test]
        public void SemicolonRunsEachCommandInOrder()
        {
            var r = NewRaid(); var res = Console(r).Run("bandwidth 30; heat 20");
            Assert.AreEqual(30f, r.Mechs[0].Bw.Value); Assert.AreEqual(20f, r.Mechs[0].Heat); StringAssert.Contains("\n", res);
        }

        // ---- numbers

        [Test] public void Wave_JumpsTheRaidAndClearsTheCurrentWave()
        {
            var r = NewRaid(); Step(r, (int)((DirTune.FirstA1 + 3f) * 60)); Assert.Greater(r.Enemies.Count, 0, "the stream's opener is on the field");   // GDD-D228: no roster at the drop
            StringAssert.StartsWith("stage 3", Console(r).Run("wave 3"));   // GDD-D228: an Uplink raid's stages
            Assert.AreEqual(3, r.Row); Assert.AreEqual(0, r.Enemies.Count); Assert.Greater(r.Queue.Count, 0, "wave 3's queue is loaded");
            Step(r, 5); Assert.Greater(r.Enemies.Count, 0, "and it starts dropping in");
        }
        [Test] public void Wave_PastTheLastStopsAtTheLast()   // GDD-D102: no Overtime wave
        {
            var r = NewRaid(); Console(r).Run("wave 6");
            Assert.AreEqual(r.Rules.Waves.Length, r.Row);
        }
        [Test] public void Wave_OutOfAPromptStopsTheChoosePrompt()
        {
            var r = NewRaid(); r.Choosing = true; Console(r).Run("wave 2");
            Assert.IsFalse(r.Choosing); Assert.AreEqual(2, r.Row);
        }
        [Test] public void RScrap_SetsTheRaidWallet() { var r = NewRaid(); Console(r).Run("rscrap 345"); Assert.AreEqual(345, r.Mechs[0].Scrap); }
        [Test] public void Bandwidth_SetsAndClampsTheMeter()
        {
            var r = NewRaid(); var c = Console(r);
            c.Run("bandwidth 42"); Assert.AreEqual(42f, r.Mechs[0].Bw.Value);
            c.Run("bandwidth 900"); Assert.AreEqual(HlTune.BandwidthMax, r.Mechs[0].Bw.Value);
        }
        [Test] public void Heat_SetsTheMechsHeat() { var r = NewRaid(); Console(r).Run("heat 64"); Assert.AreEqual(64f, r.Mechs[0].Heat); }
        [Test] public void Armor_SetsArmourAndRaisesTheMaxAboveIt()
        {
            var r = NewRaid(); var m = r.Mechs[0]; var c = Console(r);
            c.Run("armor 30"); Assert.AreEqual(30f, m.Armor);
            c.Run("armor 5000"); Assert.AreEqual(5000f, m.Armor); Assert.AreEqual(5000f, m.MaxArmor);
        }
        [Test] public void Atb_FullFillsTheHeavy() { var r = NewRaid(); Console(r).Run("atb full"); Assert.IsTrue(Atb.Ready(r.Rules, r.Mechs[0].Atb)); }

        // ---- parts

        [Test] public void Give_FitsThePartInItsSlot()
        {
            var r = NewRaid(); Console(r).Run("give shotgun");
            Assert.AreEqual("shotgun", r.Mechs[0].Loadout.Fitted[(int)Slot.ArmR]); Assert.AreEqual(GunKind.Shotgun, r.Mechs[0].Stats.Gun);
        }
        [Test] public void Fit_RefusesAPartForAnotherSlot()
        {
            var r = NewRaid(); var res = Console(r).Run("fit legs shotgun");
            StringAssert.StartsWith("error:", res); Assert.AreEqual("minigun", r.Mechs[0].Loadout.Fitted[(int)Slot.ArmR]);
        }
        [Test] public void Fit_PutsThePartInTheNamedSlot()
        {
            var r = NewRaid(); Console(r).Run("fit reactor mk3");
            Assert.AreEqual("mk3", r.Mechs[0].Loadout.Fitted[(int)Slot.Reactor]);
        }
        [Test] public void Loadout_PresetFitsAllSixSlotsAndRederivesStats()
        {
            var r = NewRaid(); var armorBefore = r.Mechs[0].MaxArmor; Console(r).Run("loadout tank");
            var ids = DevConsole.Presets["tank"];
            for (int i = 0; i < ids.Length; i++) Assert.AreEqual(ids[i] ?? Parts.Starter[i], r.Mechs[0].Loadout.Fitted[i], "slot " + i);
            Assert.Greater(r.Mechs[0].MaxArmor, armorBefore, "slag plating adds armour");
        }
        [Test] public void Loadout_EveryPresetNamesRealPartsInTheirSlots()
        {
            foreach (var kv in DevConsole.Presets)
                for (int i = 0; i < kv.Value.Length; i++)
                    if (kv.Value[i] != null) Assert.AreEqual((Slot)i, Parts.Get(kv.Value[i]).Slot, kv.Key + " slot " + i);
        }
        [Test] public void Hand_SetsTheNetsightHandByName()
        {
            var r = NewRaid(); Console(r).Run("hand supply decoy blackout");
            CollectionAssert.AreEqual(new byte[] { 5, 4, 1 }, r.Mechs[0].Loadout.Hand);
        }
        [Test] public void Hand_RefusesARepeatedPower()
        {
            var r = NewRaid(); var res = Console(r).Run("hand decoy decoy blackout");
            StringAssert.StartsWith("error:", res); CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, r.Mechs[0].Loadout.Hand);
        }

        // ---- switches

        [Test] public void Flags_AreOffByDefault() { Assert.IsFalse(NewRaid().Dev.Any); }

        [Test] public void FlagsOff_KeepTheStateHashOfAnUntouchedRaid()
        {
            var a = NewRaid(); var b = NewRaid(); var c = Console(b);
            c.Run("god on; freeze on; infinite heat on; god off; freeze off; infinite heat off");
            Step(a, 300); Step(b, 300);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void AFlagOn_ChangesTheStateHash()
        {
            var a = NewRaid(); var b = NewRaid(); Console(b).Run("god on");
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void God_TakesNoDamageFromAWalkerRam()
        {
            float Run(bool god)
            {
                var r = NewRaid(false); var c = Console(r); if (god) c.Run("god on");
                c.Run("spawn walker elite 2 ahead 10");
                Step(r, 1500);
                return r.Mechs[0].Taken;
            }
            Assert.Greater(Run(false), 0f, "without god the walkers hurt");
            Assert.AreEqual(0f, Run(true), "with god nothing lands");
        }

        static bool FindWall(Raid r, out float wallX, out float z)
        {
            var g = r.District.Grid; var m = r.Mechs[0];
            for (int dz = 0; dz < 150; dz += 3)
                foreach (int sign in new[] { 1, -1 })
                {
                    float zz = Mathf.Clamp(m.Z + sign * dz, 3, g.D - 3);
                    float y = r.FloorAt(40, zz, HlTune.MechRadius, 40);
                    for (float x = 20; x < g.W - 10; x += 1f)
                        if (r.Blocked(x, zz, y, HlTune.MechRadius, HlTune.MechHeight) && !r.Blocked(x - 8, zz, y, HlTune.MechRadius, HlTune.MechHeight)
                            && !r.Blocked(x - 4, zz, y, HlTune.MechRadius, HlTune.MechHeight))
                        { wallX = x; z = zz; return true; }
                }
            wallX = z = 0; return false;
        }

        [Test] public void NoClip_PassesThroughAWallThatStopsTheMechOtherwise()
        {
            var probe = NewRaid(false);
            Assert.IsTrue(FindWall(probe, out float wallX, out float z), "the district has a wall to walk into");
            float Walk0(bool noclip)
            {
                var r = NewRaid(false); var c = Console(r);
                if (noclip) c.Run("noclip on");
                r.DevTeleport(r.Mechs[0], wallX - 6f, z); r.Mechs[0].Aim = Mathf.PI / 2;
                Step(r, 140, PilotInput.Make(1, 0, wallX + 40, r.Mechs[0].Y + 7, z, 0));
                return r.Mechs[0].X;
            }
            Assert.Less(Walk0(false), wallX, "a normal mech is stopped by the wall");
            Assert.Greater(Walk0(true), wallX + 1f, "a noclip mech walks through it");
        }

        [Test] public void NoClip_FlyInputClimbsAndHoldsHeight()
        {
            var r = NewRaid(false); Console(r).Run("noclip on");
            float y0 = r.Mechs[0].Y; r.Dev.FlyY = 1f; Step(r, 60);
            Assert.Greater(r.Mechs[0].Y, y0 + 10f, "Space climbs");
            r.Dev.FlyY = 0f; float y1 = r.Mechs[0].Y; Step(r, 60);
            Assert.AreEqual(y1, r.Mechs[0].Y, 0.01f, "no gravity while noclip is on");
        }

        [Test] public void NoClip_OffPutsTheMechBackOnTheFloor()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("noclip on"); r.Dev.FlyY = 1f; Step(r, 30); r.Dev.FlyY = 0;
            c.Run("noclip off"); Step(r, 120);
            Assert.IsTrue(r.Mechs[0].Grounded); Assert.IsFalse(r.Dev.NoClip);
        }

        [Test] public void Freeze_StopsEnemiesFromMoving()
        {
            (float, float) Run(bool freeze)
            {
                var r = NewRaid(false); var c = Console(r); if (freeze) c.Run("freeze on");
                c.Run("spawn walker ahead 40"); Step(r, 150);
                var e = r.Enemies[0]; float x0 = e.X, z0 = e.Z; Step(r, 240);
                return (e.X - x0, e.Z - z0);
            }
            var free = Run(false); var frozen = Run(true);
            Assert.Greater(Mathf.Abs(free.Item1) + Mathf.Abs(free.Item2), 1f, "a free walker advances");
            Assert.AreEqual(0f, frozen.Item1, 1e-4f); Assert.AreEqual(0f, frozen.Item2, 1e-4f);
        }

        [Test] public void Freeze_StillClearsAHitFlash()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("freeze on");
            c.Run("spawn walker ahead 40"); Step(r, 150);
            var e = r.Enemies[0]; Assert.IsFalse(e.Dropping, "landed, so the freeze holds it");
            float x0 = e.X, z0 = e.Z; e.Flash = 0.12f;   // what a hit sets (RaidCombat)
            Step(r, 30);
            Assert.LessOrEqual(e.Flash, 0f);
            Assert.AreEqual(x0, e.X, 1e-4f); Assert.AreEqual(z0, e.Z, 1e-4f);
        }

        [Test] public void InfiniteHeat_KeepsHeatAtZero()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("infinite heat on");
            var fire = PilotInput.Make(0, 0, r.Mechs[0].X + 40, r.Mechs[0].Y + 7, r.Mechs[0].Z, PilotInput.Fire);
            Step(r, 600, fire);
            Assert.AreEqual(0f, r.Mechs[0].Heat); Assert.AreEqual(0f, r.Mechs[0].Over);
            Assert.Greater(Mathf.Max(0, r.Mechs[0].Stats.Drain), 0f);
        }

        [Test] public void InfiniteBandwidth_KeepsTheMeterFullAfterACast()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("infinite bandwidth on");
            var m = r.Mechs[0];
            var open = PilotInput.Make(0, 0, m.X + 20, m.Y, m.Z, 0).WithVision(true);
            Step(r, 2, open);
            Step(r, 1, open.WithSlot(1, m.X + 20, m.Y, m.Z));
            Assert.AreEqual(HlTune.BandwidthMax, r.Mechs[0].Bw.Value);
            Assert.AreEqual(1, r.Blackouts.Count, "the cast went through");
        }

        [Test] public void InfiniteAmmo_KeepsThePlasmaCutterFull()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("give plasma; infinite ammo on");
            var m = r.Mechs[0]; var beam = PilotInput.Make(0, 0, m.X + 6, m.Y + 7, m.Z, PilotInput.Heavy);
            Step(r, 400, beam);
            Assert.AreEqual(HlTune.PlasmaCap, m.BeamE, 0.01f); Assert.IsFalse(m.BeamLock);
        }

        // ---- enemies

        [Test] public void Spawn_DropsTheKindAheadOfTheMech()
        {
            var r = NewRaid(false); var m = r.Mechs[0]; Console(r).Run("spawn sniper 2 ahead 30");
            Assert.AreEqual(2, r.Enemies.Count);
            foreach (var e in r.Enemies) { Assert.AreEqual(EnemyKind.Sniper, e.Kind); Assert.AreEqual(m.X + 30f, e.X, 1.5f); }
        }
        [Test] public void Spawn_EliteWalkerAtAPoint()
        {
            var r = NewRaid(false); Console(r).Run("spawn walker elite at 60 90");
            Assert.AreEqual(1, r.Enemies.Count); Assert.IsTrue(r.Enemies[0].Elite); Assert.AreEqual(60f, r.Enemies[0].X, 0.01f); Assert.AreEqual(90f, r.Enemies[0].Z, 0.01f);
        }
        [Test] public void Spawn_UnknownKindIsRefused() { var r = NewRaid(false); StringAssert.StartsWith("error:", Console(r).Run("spawn dragon")); Assert.AreEqual(0, r.Enemies.Count); }
        [Test] public void Boss_DropsTheBoss() { var r = NewRaid(false); Console(r).Run("boss"); Assert.AreEqual(EnemyKind.Boss, r.Enemies[0].Kind); }
        [Test] public void Clear_RemovesEnemiesWithNoCredit()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("spawn drone 3"); c.Run("clear");
            Assert.AreEqual(0, r.Enemies.Count); Assert.AreEqual(0, r.Mechs[0].Kills); Assert.AreEqual(0, r.Scraps.Count);
        }
        [Test] public void Clear_QueueAlsoEmptiesTheWave()
        {
            var r = NewRaid(); r.DevJumpWave(3); Step(r, 1); Assert.Greater(r.Queue.Count, 0); Console(r).Run("clear queue");   // GDD-D228: no roster at the drop; a response roster queues Assert.AreEqual(0, r.Queue.Count);
        }
        [Test] public void KillAll_GivesKillCreditAndScrap()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("spawn walker 2"); Step(r, 120);
            var bw = r.Mechs[0].Bw.Value; c.Run("killall"); Step(r, 1);
            Assert.AreEqual(2, r.Mechs[0].Kills); Assert.Greater(r.Scraps.Count, 0); Assert.Greater(r.Mechs[0].Bw.Value, bw); Assert.AreEqual(0, r.Enemies.Count);
        }
        [Test] public void Tp_PutsTheMechAtThePoint()
        {
            var r = NewRaid(false); Console(r).Run("tp 100 60");
            Assert.AreEqual(100f, r.Mechs[0].X, 0.01f); Assert.AreEqual(60f, r.Mechs[0].Z, 0.01f); Assert.IsTrue(r.Mechs[0].Grounded);
        }
        [Test] public void Tp_EnemyStopsFourteenMetresFromTheNearestOne()
        {
            var r = NewRaid(false); var c = Console(r); c.Run("spawn walker at 120 120; tp enemy");
            var m = r.Mechs[0]; var e = r.Enemies[0];
            Assert.AreEqual(14f, Mathf.Sqrt((m.X - e.X) * (m.X - e.X) + (m.Z - e.Z) * (m.Z - e.Z)), 0.1f);
        }

        // ---- relays (GDD-D167)

        static Raid UplinkRaid() => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);

        [Test] public void Relays_ListsEachRelayWithItsStateAndDistance()
        {
            var r = UplinkRaid(); Assert.Greater(r.Relays.Count, 0, "this seed has relays at alert 1");
            var c = Console(r); var res = c.Run("relays");
            StringAssert.Contains("unspliced", res); StringAssert.Contains(" m", res); StringAssert.StartsWith("relays 0/", res);
            Assert.AreEqual(r.Relays.Count + 1, res.Split('\n').Length, "a header and a line per relay");
        }

        [Test] public void Relays_SpliceOneSplicesThroughTheSimAndMarksTheCampaign()
        {
            var r = UplinkRaid(); var c = Console(r); int before = r.RelaysSpliced;
            StringAssert.DoesNotStartWith("error", c.Run("relays splice 0"));
            Assert.IsTrue(r.Relays[0].Spliced); Assert.AreEqual(before + 1, r.RelaysSpliced); Assert.IsTrue(c.MarkedDev);
            StringAssert.Contains("spliced", c.Run("relays"));
        }

        [Test] public void Relays_SpliceAllOpensTheTerminal()
        {
            var r = UplinkRaid(); var c = Console(r); Assert.IsTrue(r.RelaysLocked);
            c.Run("relays splice all");
            Assert.AreEqual(r.Relays.Count, r.RelaysSpliced); Assert.IsFalse(r.RelaysLocked);
        }

        [Test] public void Relays_TpStandsTheMechAtTheRelay()
        {
            var r = UplinkRaid(); var g = r.Relays[Mathf.Min(1, r.Relays.Count - 1)]; Console(r).Run("relays tp " + g.Index);
            Assert.AreEqual(g.X, r.Mechs[0].X, 0.01f); Assert.AreEqual(g.Z, r.Mechs[0].Z, 0.01f);
        }

        [Test] public void Relays_BadIndexIsAnError()
        {
            var c = Console(UplinkRaid());
            StringAssert.StartsWith("error", c.Run("relays splice 99")); StringAssert.StartsWith("error", c.Run("relays tp -1")); StringAssert.StartsWith("error", c.Run("relays frob"));
        }

        [Test] public void Relays_CoopHostSpliceRidesTheHostInputAndGuestIsRefused()
        {
            var r = UplinkRaid(); var host = Coop(r, guest: false, inRaid: true);
            StringAssert.DoesNotStartWith("error", host.Run("relays splice all"));
            Assert.IsFalse(r.Relays[0].Spliced, "queued for the next frame, not applied here");
            Assert.IsFalse(host.MarkedDev, "a host op marks the raid, not the campaign");
            var inp = new PilotInput[1]; inp[0] = host.NetQueue.Stamp(r, inp[0]); r.Step(inp);
            Assert.AreEqual(r.Relays.Count, r.RelaysSpliced); Assert.IsTrue(r.Dev.Used);
            StringAssert.Contains("host only", Coop(UplinkRaid(), guest: true, inRaid: true).Run("relays splice all"));
            StringAssert.Contains("off in co-op", host.Run("relays tp 0"));
            StringAssert.DoesNotStartWith("error", Coop(UplinkRaid(), guest: true, inRaid: true).Run("relays"));
        }

        [Test] public void Relays_Complete_SubcommandsAndIndexes()
        {
            var c = Console(UplinkRaid());
            CollectionAssert.AreEquivalent(new[] { "splice", "tp" }, c.Suggest("relays ").ConvertAll(s => s.Text));
            Assert.IsTrue(c.Suggest("relays splice ").Exists(s => s.Text == "all"));
            Assert.AreEqual("relays splice ", c.Complete("relays spl"));
        }

        // ---- state, networking, scenarios

        [Test] public void LogState_IsOneJsonLineWithTheKeyFields()
        {
            var r = NewRaid(); Step(r, 50); var json = Console(r).Run("log state");
            Assert.IsFalse(json.Contains("\n")); var o = JsonUtility.FromJson<StateProbe>(json);
            Assert.AreEqual(r.Tick, o.tick); Assert.AreEqual(r.Row, o.wave); Assert.AreEqual(r.LevelNo, o.level);
            StringAssert.Contains("\"armor\":", json); StringAssert.Contains("\"flags\":", json);
        }
        [System.Serializable] class StateProbe { public int tick, wave, level; }

        // ---- co-op (a networked session): each command follows its policy; solo is unchanged

        static DevConsole Coop(Raid r, bool guest, bool inRaid)
        {
            var ctx = DevContext.Of(r); ctx.NetLocked = true; ctx.NetGuest = guest; ctx.NetInRaid = inRaid;
            return new DevConsole(ctx, new DevSession());
        }

        static readonly Dictionary<string, DevConsole.NetPolicy> CoopTable = new Dictionary<string, DevConsole.NetPolicy>
        {
            { "help", DevConsole.NetPolicy.Any }, { "cam", DevConsole.NetPolicy.Any }, { "look", DevConsole.NetPolicy.Any }, { "netsight", DevConsole.NetPolicy.Any }, { "hud", DevConsole.NetPolicy.Any }, { "photo", DevConsole.NetPolicy.Any },
            { "screenshot", DevConsole.NetPolicy.Any }, { "log", DevConsole.NetPolicy.Any }, { "code", DevConsole.NetPolicy.Any },
            { "level", DevConsole.NetPolicy.Lobby }, { "scrap", DevConsole.NetPolicy.Lobby }, { "give", DevConsole.NetPolicy.Lobby }, { "fit", DevConsole.NetPolicy.Lobby },
            { "loadout", DevConsole.NetPolicy.Lobby }, { "hand", DevConsole.NetPolicy.Lobby }, { "unlock", DevConsole.NetPolicy.Lobby }, { "resume", DevConsole.NetPolicy.Lobby },
            { "wave", DevConsole.NetPolicy.HostRaid }, { "stop", DevConsole.NetPolicy.Off }, { "race", DevConsole.NetPolicy.Off }, { "god", DevConsole.NetPolicy.HostRaid }, { "freeze", DevConsole.NetPolicy.HostRaid }, { "truckgod", DevConsole.NetPolicy.HostRaid }, { "infinite", DevConsole.NetPolicy.HostRaid },
            { "spawn", DevConsole.NetPolicy.HostRaid }, { "clear", DevConsole.NetPolicy.HostRaid }, { "killall", DevConsole.NetPolicy.HostRaid }, { "cover", DevConsole.NetPolicy.Any }, { "jug", DevConsole.NetPolicy.Any }, { "viewdump", DevConsole.NetPolicy.Any }, { "win", DevConsole.NetPolicy.Off }, { "boss", DevConsole.NetPolicy.HostRaid }, { "crackdown", DevConsole.NetPolicy.HostRaid },
            { "tune", DevConsole.NetPolicy.HostLobby }, { "mtune", DevConsole.NetPolicy.HostLobby }, { "bosses", DevConsole.NetPolicy.HostLobby },
            { "seed", DevConsole.NetPolicy.Off }, { "restart", DevConsole.NetPolicy.Off }, { "rscrap", DevConsole.NetPolicy.Off }, { "bandwidth", DevConsole.NetPolicy.Off },
            { "heat", DevConsole.NetPolicy.Off }, { "armor", DevConsole.NetPolicy.Off }, { "atb", DevConsole.NetPolicy.Off }, { "cast", DevConsole.NetPolicy.Off },
            { "noclip", DevConsole.NetPolicy.Off }, { "timescale", DevConsole.NetPolicy.Off }, { "tp", DevConsole.NetPolicy.Off }, { "relays", DevConsole.NetPolicy.Any }, { "droids", DevConsole.NetPolicy.Any }, { "libcams", DevConsole.NetPolicy.Off }, { "tutorial", DevConsole.NetPolicy.Off },
            { "hazard", DevConsole.NetPolicy.Off },   // slice 8: the Foundry hazards, solo only
            { "freshsave", DevConsole.NetPolicy.Off }, { "op", DevConsole.NetPolicy.Off }, { "next", DevConsole.NetPolicy.Off }, { "uplinkboss", DevConsole.NetPolicy.Off }, { "persist", DevConsole.NetPolicy.Off },   // Foundry slice 6a
            // QA plan 2026-11-18: scenario and setup are Any and refuse themselves in co-op only when the DevScenario.CoopEnabled switch is off (TDD-D42 accepted: on by default), so scenario dump works for anyone
            { "scenario", DevConsole.NetPolicy.Any }, { "setup", DevConsole.NetPolicy.Any }, { "scenarios", DevConsole.NetPolicy.Any }, { "check", DevConsole.NetPolicy.Any },
            { "mk", DevConsole.NetPolicy.Lobby }, { "item", DevConsole.NetPolicy.Lobby }, { "convoy", DevConsole.NetPolicy.Lobby }, { "strike", DevConsole.NetPolicy.Lobby }, { "liberation", DevConsole.NetPolicy.Lobby },
        };

        // ---- TDD-D50 (Accepted, kr0 2026-11-19; exploit-hunter EX-1): which commands mark the campaign dev

        static readonly Dictionary<string, DevConsole.Taint> TaintTable = new Dictionary<string, DevConsole.Taint>
        {
            // (a) edits of the campaign: solo and in the co-op lobby
            { "level", DevConsole.Taint.Campaign }, { "scrap", DevConsole.Taint.Campaign }, { "give", DevConsole.Taint.Campaign }, { "fit", DevConsole.Taint.Campaign },
            { "loadout", DevConsole.Taint.Campaign }, { "hand", DevConsole.Taint.Campaign }, { "unlock", DevConsole.Taint.Campaign }, { "op", DevConsole.Taint.Campaign }, { "next", DevConsole.Taint.Campaign }, { "uplinkboss", DevConsole.Taint.Campaign },
            { "mk", DevConsole.Taint.Campaign }, { "item", DevConsole.Taint.Campaign }, { "restart", DevConsole.Taint.Campaign },   // round 2 (EX-3): the dev climb raid
            // (b) what a solo raid banks: solo only (a co-op host op marks the raid Dev.Used instead)
            { "rscrap", DevConsole.Taint.SoloRaid }, { "god", DevConsole.Taint.SoloRaid }, { "infinite", DevConsole.Taint.SoloRaid }, { "freeze", DevConsole.Taint.SoloRaid }, { "truckgod", DevConsole.Taint.SoloRaid },
            { "wave", DevConsole.Taint.SoloRaid }, { "stop", DevConsole.Taint.SoloRaid }, { "race", DevConsole.Taint.SoloRaid }, { "spawn", DevConsole.Taint.SoloRaid }, { "clear", DevConsole.Taint.SoloRaid },
            { "killall", DevConsole.Taint.SoloRaid }, { "cover", DevConsole.Taint.None }, { "jug", DevConsole.Taint.None }, { "viewdump", DevConsole.Taint.None }, { "win", DevConsole.Taint.SoloRaid }, { "crackdown", DevConsole.Taint.SoloRaid }, { "boss", DevConsole.Taint.SoloRaid }, { "armor", DevConsole.Taint.SoloRaid },
            { "heat", DevConsole.Taint.SoloRaid }, { "atb", DevConsole.Taint.SoloRaid }, { "cast", DevConsole.Taint.SoloRaid }, { "tp", DevConsole.Taint.SoloRaid },
            { "noclip", DevConsole.Taint.SoloRaid }, { "timescale", DevConsole.Taint.SoloRaid }, { "bandwidth", DevConsole.Taint.SoloRaid },
            { "hazard", DevConsole.Taint.SoloRaid },   // slice 8: the Foundry hazards (solo only)
            // round 2 (EX-1): the next raid's numbers, solo only and only when not the default (a co-op host's make a dev room)
            { "tune", DevConsole.Taint.SoloRules }, { "mtune", DevConsole.Taint.SoloRules }, { "bosses", DevConsole.Taint.SoloRules },
            // none: views and reads, `seed` (marks itself for a level code), a load (resume keeps the code's own mark), a fresh campaign, and setup/scenario (their fields mark one by one)
            { "help", DevConsole.Taint.None }, { "cam", DevConsole.Taint.None }, { "look", DevConsole.Taint.None }, { "netsight", DevConsole.Taint.None }, { "hud", DevConsole.Taint.None }, { "photo", DevConsole.Taint.None },
            { "screenshot", DevConsole.Taint.None }, { "log", DevConsole.Taint.None }, { "code", DevConsole.Taint.None }, { "seed", DevConsole.Taint.None },
            { "resume", DevConsole.Taint.None }, { "freshsave", DevConsole.Taint.None }, { "persist", DevConsole.Taint.None },
            { "convoy", DevConsole.Taint.None }, { "strike", DevConsole.Taint.None }, { "liberation", DevConsole.Taint.None }, { "scenario", DevConsole.Taint.None }, { "setup", DevConsole.Taint.None },
            { "scenarios", DevConsole.Taint.None }, { "check", DevConsole.Taint.None }, { "relays", DevConsole.Taint.None }, { "droids", DevConsole.Taint.None }, { "libcams", DevConsole.Taint.None }, { "tutorial", DevConsole.Taint.None },   // relays, libcams and tutorial: a list; a splice, tp, break, skip or beat marks the campaign (tutorial on is sandboxed) themselves (solo) or ride the host op (co-op)
        };

        // kr0 2026-12-02 (f9901c72): `next` and `uplinkboss` are in the public list, and `next` is `op next` (no op in progress: the same error)
        [Test] public void NextAndUplinkBoss_ArePublic_AndNextIsOpNext()
        {
            CollectionAssert.Contains(DevConsole.PublicCommands, "next");
            CollectionAssert.Contains(DevConsole.PublicCommands, "uplinkboss");
            var names = new List<string>(Console(NewRaid()).CommandNames());
            CollectionAssert.Contains(names, "next"); CollectionAssert.Contains(names, "uplinkboss");
        }

        [Test] public void Taint_EveryCommandHasItsRow()
        {
            var c = Console(NewRaid()); var names = new List<string>(c.CommandNames());
            foreach (var n in names) { Assert.IsTrue(TaintTable.ContainsKey(n), "no taint row in the table for " + n); Assert.AreEqual(TaintTable[n], c.TaintOf(n), n); }
            Assert.AreEqual(TaintTable.Count, names.Count, "every row is a registered command");
        }

        [Test] public void MarksCampaign_CampaignAlways_SoloRaidInSoloOnly_NoneNever()
        {
            Assert.IsTrue(DevConsole.MarksCampaign(DevConsole.Taint.Campaign, false)); Assert.IsTrue(DevConsole.MarksCampaign(DevConsole.Taint.Campaign, true));
            Assert.IsTrue(DevConsole.MarksCampaign(DevConsole.Taint.SoloRaid, false)); Assert.IsFalse(DevConsole.MarksCampaign(DevConsole.Taint.SoloRaid, true));
            Assert.IsFalse(DevConsole.MarksCampaign(DevConsole.Taint.None, false)); Assert.IsFalse(DevConsole.MarksCampaign(DevConsole.Taint.None, true));
        }

        [Test] public void Solo_RaidSideCommands_MarkTheCampaign()   // (b)
        {
            foreach (var line in new[] { "rscrap 500", "god on", "wave 4", "spawn walker", "heat 20", "killall" })
            {
                var c = Console(NewRaid()); StringAssert.DoesNotStartWith("error", c.Run(line), line);
                Assert.IsTrue(c.MarkedDev, line + " marks the campaign in solo");
            }
        }

        [Test] public void Solo_ViewAndReadCommands_DoNotMark()
        {
            var c = Console(NewRaid());
            foreach (var line in new[] { "help", "look", "log state", "check", "cam chase", "hud on", "netsight open" }) c.Run(line);
            Assert.IsFalse(c.MarkedDev);
        }

        [Test] public void AFailedCommand_DoesNotMark()
        {
            var c = Console(NewRaid());
            foreach (var line in new[] { "rscrap lots", "wave", "spawn frobnicate", "god maybe", "give frobnicate" }) StringAssert.StartsWith("error", c.Run(line), line);
            Assert.IsFalse(c.MarkedDev);
        }

        [Test] public void Coop_HostRaidCommands_DoNotMarkTheCampaign()   // (b): in co-op a host op marks the raid Dev.Used, which banks nothing
        {
            foreach (var line in new[] { "god on", "wave 3", "killall", "spawn walker" })
            {
                var c = Coop(NewRaid(), guest: false, inRaid: true);
                StringAssert.DoesNotStartWith("error", c.Run(line), line);
                Assert.IsFalse(c.MarkedDev, line);
            }
        }

        // a running game with its own campaign (no scene): campaign commands write the mark on HlGame.Campaign
        sealed class GameRig : System.IDisposable
        {
            public readonly GameObject Go; public readonly HlGame Game; public readonly DevConsole C; readonly string dirWas;
            public GameRig(bool coopLobby = false)
            {
                dirWas = HlGame.SaveDirOverride;   // EnsureSandbox points it at a temp folder: put it back after
                Go = new GameObject("dev-taint-game"); Game = Go.AddComponent<HlGame>();
                Game.Campaign = new Campaign(CampaignSave.NewCampaign(4242));
                var ctx = DevContext.Of(null, Game); ctx.NetLocked = coopLobby;
                C = new DevConsole(ctx, new DevSession());
            }
            public string Code => CampaignCode.Encode(Game.Campaign.Save);
            /// The code with the raid seed held fixed: `seed` sets the next raid's seed (the garage's seed field does too), not progress.
            public string CodeSansSeed { get { var s = Game.Campaign.Save; int seed = s.ClimbSeed; s.ClimbSeed = 1; var c = CampaignCode.Encode(s); s.ClimbSeed = seed; return c; } }
            public void Dispose() { HlGame.SaveDirOverride = dirWas; UnityEngine.Object.DestroyImmediate(Go); }
        }

        [Test] public void CampaignCommands_MarkTheCampaign_AndItsCode()   // (a)
        {
            foreach (var line in new[] { "level 2", "scrap 100", "give shotgun", "fit reactor mk3", "loadout tank", "hand blackout decoy", "unlock supply", "mk 3", "item supply" })
                using (var g = new GameRig())
                {
                    StringAssert.DoesNotStartWith("error", g.C.Run(line), line);
                    Assert.IsTrue(g.Game.IsDevCampaign, line + " marks the campaign");
                    Assert.IsNull(CampaignCode.Decode(g.Code, RulesProfile.Default, out var back), line); Assert.IsTrue(back.Dev, line + ": the code carries it");
                }
        }

        [Test] public void CampaignCommands_MarkInTheCoopLobbyToo()
        {
            using (var g = new GameRig(coopLobby: true))
            {
                StringAssert.DoesNotStartWith("error", g.C.Run("scrap 100"));
                Assert.IsTrue(g.Game.IsDevCampaign, "my own save in the co-op lobby is marked too");
            }
        }

        [Test] public void AFailedCampaignCommand_LeavesItClean()
        {
            using (var g = new GameRig())
            {
                foreach (var line in new[] { "scrap abc", "give frobnicate", "unlock frobnicate", "fit legs shotgun", "level" }) StringAssert.StartsWith("error", g.C.Run(line), line);
                Assert.IsFalse(g.Game.IsDevCampaign);
            }
        }

        [Test] public void EveryCommandWithoutATaint_LeavesTheCodeAsItWas()   // the guard: a command added later without its taint shows up here
        {
            // these change the campaign by design (a load, a new campaign) or start a raid or a scene; setup and scenario mark per field (DevSetupTests)
            var skip = new HashSet<string> { "resume", "freshsave", "restart", "convoy", "strike", "liberation", "screenshot", "setup", "scenario" };
            var sample = new Dictionary<string, string> { { "cam", "cam chase" }, { "log", "log state" }, { "seed", "seed 5" }, { "hud", "hud on" }, { "netsight", "netsight open" }, { "look", "look" } };
            using (var g = new GameRig())
            {
                var before = g.CodeSansSeed;
                foreach (var n in g.C.CommandNames())
                {
                    if (g.C.TaintOf(n) != DevConsole.Taint.None || skip.Contains(n)) continue;
                    g.C.Run(sample.TryGetValue(n, out var line) ? line : n);
                    Assert.AreEqual(before, g.CodeSansSeed, n + " changed the campaign without a taint (the seed byte ignored)");
                }
                Assert.IsFalse(g.Game.IsDevCampaign); Assert.IsFalse(g.C.MarkedDev);
            }
        }

        [Test] public void Resume_KeepsTheLoadedCodesOwnMark()
        {
            using (var g = new GameRig())
            {
                var dev = CampaignSave.NewCampaign(9); dev.Dev = true; dev.Bank = 321;
                g.C.Run("resume " + CampaignCode.Encode(dev));   // no scene: the garage it opens after the load is not built here
                Assert.AreEqual(321, g.Game.Campaign.Save.Bank, "the code loaded");
                Assert.IsTrue(g.Game.IsDevCampaign, "a dev code loads dev");
                g.C.Run("resume " + CampaignCode.Encode(CampaignSave.NewCampaign(9)));
                Assert.IsFalse(g.Game.IsDevCampaign, "a clean code loads clean: resume itself marks nothing");
            }
        }

        // ---- TDD-D50 round 2 (exploit-hunter EX-1..EX-3, review M1, M2)

        [Test] public void MarksCampaign_SoloRulesInSoloOnly()
        {
            Assert.IsTrue(DevConsole.MarksCampaign(DevConsole.Taint.SoloRules, false));
            Assert.IsFalse(DevConsole.MarksCampaign(DevConsole.Taint.SoloRules, true), "a co-op host's tune or bosses makes a dev room instead (NetHost.DevSetup)");
        }

        [Test] public void Solo_ADevTune_MarksTheCampaign_AListingOrAResetDoesNot()   // EX-1
        {
            var go = new GameObject("tune-mark"); try
            {
                var run = go.AddComponent<HlRunner>();
                var c = new DevConsole(DevContext.Of(run, null), new DevSession());
                c.Run("tune"); c.Run("tune reset"); c.Run("tune MechScale 0.65");   // a list, a reset, and the default value: still the default tune
                Assert.IsFalse(c.MarkedDev, "a default tune banks as before");
                c.Run("tune Nonsense 3"); Assert.IsFalse(c.MarkedDev, "a refused field marks nothing");
                StringAssert.DoesNotStartWith("error", c.Run("tune MechScale 0.5"));
                Assert.IsTrue(c.MarkedDev, "a changed tune marks the campaign");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Solo_TuneProfile_ParsesTheProfileJson_AndMarksTheCampaignOnlyWhenItChangesSomething()
        {
            string json = "{\"name\":\"p\",\"created\":\"x\",\"values\":[{\"key\":\"RingGood\",\"value\":0.5},{\"key\":\"Wave2.Walkers\",\"value\":3},{\"key\":\"AirDash\",\"value\":0},{\"key\":\"GunDmg\",\"value\":7},{\"key\":\"Gone\",\"value\":1}]}";
            var skipped = new System.Collections.Generic.List<string>();
            DevConsole.ApplyProfile(json, null, null, out var rules, out var tune, out int applied, out bool rulesTouched, skipped);
            Assert.AreEqual(4, applied); CollectionAssert.AreEqual(new[] { "Gone" }, skipped); Assert.IsTrue(rulesTouched);
            Assert.AreEqual(0.5f, rules.RingGood, 1e-5f); Assert.AreEqual(3, rules.Waves[1][1]); Assert.IsFalse(rules.Has(Features.AirDash));
            Assert.AreEqual(7f, tune.GunDmg, 1e-5f);
            Assert.AreEqual(RulesProfile.Default.RingGood, RulesProfile.Default.With(_ => { }).RingGood, "the default is never edited");
            DevConsole.ApplyProfile("{\"values\":[{\"key\":\"GunDmg\",\"value\":7}]}", null, null, out var r2, out var t2, out _, out bool touched2, null);
            Assert.IsNull(r2); Assert.IsFalse(touched2); Assert.IsNotNull(t2);
            Assert.Throws<System.Exception>(() => DevConsole.ApplyProfile("not json", null, null, out _, out _, out _, out _, null));
            var go = new GameObject("tune-profile"); try
            {
                var run = go.AddComponent<HlRunner>();
                var c = new DevConsole(DevContext.Of(run, null), new DevSession());
                c.Run("tune profile"); c.Run("tune profile none"); Assert.IsFalse(c.MarkedDev, "usage and none mark nothing");
                c.Run("tune profile nosuchprofile"); Assert.IsFalse(c.MarkedDev, "a missing profile marks nothing");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void TuneProfile_StartsFromTheDefaults_KeepsOnlyTheWardenSwitch_AndNamesWithSpacesUseDashes()
        {
            Assert.IsNull(DevConsole.ProfileBase(null));
            Assert.IsNull(DevConsole.ProfileBase(RulesProfile.Default.With(p => p.RingGood = 0.5f)), "an earlier profile's numbers are not layered");
            Assert.IsNotNull(DevConsole.ProfileBase(RulesProfile.WardenUplink), "the bosses warden switch stays");
            Assert.AreEqual("feel-one", DevConsole.ProfileFileName(new[] { "tune", "profile", "feel", "one" }, 2));
            Assert.AreEqual("a", DevConsole.ProfileFileName(new[] { "tune", "profile", "a" }, 2));
            var go = new GameObject("tune-profile-none"); try
            {
                var run = go.AddComponent<HlRunner>();
                var c = new DevConsole(DevContext.Of(run, null), new DevSession());
                c.Run("bosses warden"); c.Run("tune profile none");
                Assert.IsNotNull(run.Rules, "none keeps the Warden switch"); Assert.IsNull(run.Tune);
                c.Run("bosses juggernaut"); c.Run("tune profile none"); Assert.IsNull(run.Rules);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Solo_BossesWarden_MarksTheCampaign_BossesJuggernautDoesNot()   // EX-1
        {
            var go = new GameObject("bosses-mark"); try
            {
                var run = go.AddComponent<HlRunner>();
                var a = new DevConsole(DevContext.Of(run, null), new DevSession());
                a.Run("bosses"); a.Run("bosses juggernaut"); Assert.IsFalse(a.MarkedDev, "today's rules are no dev rules");
                a.Run("bosses warden"); Assert.IsTrue(a.MarkedDev, "the Warden switch marks the campaign");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Coop_HostTuneInTheLobby_DoesNotMarkTheCampaign()   // the room's Setup carries it as a dev room instead
        {
            var go = new GameObject("tune-coop"); try
            {
                var run = go.AddComponent<HlRunner>(); var ctx = DevContext.Of(run, null); ctx.NetLocked = true;   // the co-op lobby, as host
                var c = new DevConsole(ctx, new DevSession());
                StringAssert.DoesNotStartWith("error", c.Run("tune MechScale 0.5"));
                Assert.IsFalse(c.MarkedDev);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Seed_ALevelCode_MarksTheCampaign_APlainSeedDoesNot()   // EX-3
        {
            using (var g = new GameRig())
            {
                g.C.Run("seed 5");   // no scene: the garage's seed field it refreshes is not built here
                Assert.IsFalse(g.Game.IsDevCampaign, "a plain seed is a seed, not progress");
                g.C.Run("seed 1234-L3");
                Assert.IsTrue(g.Game.IsDevCampaign, "a level code writes the level, as `level 3` does");
            }
        }

        [Test] public void ApplySession_ADevSwitch_MarksTheCampaign_NoSwitchDoesNot()   // EX-2 belt
        {
            var clean = new DevConsole(DevContext.Of(NewRaid()), new DevSession()); clean.ApplySession();
            Assert.IsFalse(clean.MarkedDev, "a raid with no switch on is a clean raid");
            var session = new DevSession(); session.Flags.God = true;
            var c = new DevConsole(DevContext.Of(NewRaid()), session); c.ApplySession();
            Assert.IsTrue(c.MarkedDev, "a raid that starts with god on marks the campaign it banks into");
        }

        [Test] public void OnCampaignReplaced_DropsTheSessionsSwitches()   // EX-2
        {
            var session = new DevSession(); var c = new DevConsole(DevContext.Of(NewRaid()), session);
            c.Run("god on; freeze on; infinite heat on"); Assert.IsTrue(session.Flags.Any);
            c.OnCampaignReplaced(); Assert.IsFalse(session.Flags.Any);
        }

        [Test] public void HlDev_ANewCampaignOverAnOld_ClearsTheSessionsSwitches()   // EX-2: the wiring HlDev.Early does
        {
            var was = HlDev.Session.Flags;
            try
            {
                HlDev.WireGame(); HlDev.WireGame();   // idempotent
                using (var g = new GameRig())
                {
                    HlDev.Session.Flags = new DevFlags { God = true, NoClip = true };
                    g.Game.NewCampaign();
                    Assert.IsFalse(HlDev.Session.Flags.Any, "a new campaign starts with no dev switch");
                    HlDev.Session.Flags = new DevFlags { Freeze = true };
                    g.C.Run("resume " + CampaignCode.Encode(CampaignSave.NewCampaign(9)));   // no scene: the garage it opens after the load is not built here
                    Assert.IsFalse(HlDev.Session.Flags.Any, "a loaded code starts with no dev switch");
                }
            }
            finally { HlDev.Session.Flags = was; }
        }

        // ---- convoy (the dev way into the Convoy while op 2 waits for the Strike step)

        [Test] public void Convoy_IsARegisteredLobbyCommandThatNeedsTheRunningGame()
        {
            var c = Console(NewRaid());
            Assert.AreEqual(DevConsole.NetPolicy.Lobby, c.PolicyOf("convoy"));
            StringAssert.StartsWith("error: needs the running game", c.Run("convoy 4"));
        }

        [Test] public void Convoy_BuildsAConvoyRaidOnTheFoundryWithItsTruck()
        {
            var spec = RaidSpec.Convoy(2);
            var r = HlRunner.BuildRaid(spec, 4, null, 2, LevelPlan.For(4, 2), null, null);
            Assert.AreEqual(RaidKind.Convoy, r.Spec.Kind); Assert.AreEqual(ProfileId.FoundryBelt, r.Spec.Profile); Assert.AreEqual(2, r.LevelNo);
            Assert.IsNotNull(r.Truck, "the Convoy's truck stands at the depot");
            Assert.IsNull(HlRunner.BuildRaid(null, 4, null, 2, LevelPlan.For(4, 2), null, null).Truck, "no spec: the plain raid, no truck");
        }

        [Test] public void Liberation_IsARegisteredLobbyCommandThatNeedsTheRunningGame()
        {
            var c = Console(NewRaid());
            Assert.AreEqual(DevConsole.NetPolicy.Lobby, c.PolicyOf("liberation"));
            StringAssert.StartsWith("error: needs the running game", c.Run("liberation 4"));
        }

        [Test] public void Liberation_BuildsALiberationOnTheUndercityWithItsZone()   // GDD-D208 (S1): `liberation [seed]` plays one
        {
            var r = HlRunner.BuildRaid(RaidSpec.Liberation(1), 4, null, 2, LevelPlan.For(4, 2), null, null);
            Assert.AreEqual(RaidKind.Liberation, r.Spec.Kind); Assert.AreEqual(ProfileId.Undercity, r.Spec.Profile); Assert.AreEqual(2, r.LevelNo);
            Assert.IsTrue(r.HasLibZone, "the Undercity's market square");
        }

        [Test] public void Wave_InALiberation_JumpsToThatWave()
        {
            var r = HlRunner.BuildRaid(RaidSpec.Liberation(1), 4, null, 1, null, null, null);
            r.DevJumpWave(4);
            Assert.AreEqual(4, r.Row); Assert.AreEqual(3, r.LibWavesEnded); Assert.AreEqual(0.6f, r.LibFill, 1e-5f); Assert.AreEqual(ExtractPhase.Waves, r.Phase);
        }

        [Test] public void Stop_IsRegisteredOffInCoopAndRefusesOutsideAConvoy()
        {
            var r = NewRaid(); var c = Console(r);
            Assert.AreEqual(DevConsole.NetPolicy.Off, c.PolicyOf("stop"));
            StringAssert.StartsWith("error: stop needs a Convoy", c.Run("stop 3"));
        }

        [Test] public void Stop_JumpsAConvoyTruckToThatStop()
        {
            var r = HlRunner.BuildRaid(RaidSpec.Convoy(2), 4, null, 2, LevelPlan.For(4, 2), null, null);
            var c = Console(r);
            StringAssert.StartsWith("stop 3", c.Run("stop 3"));
            Assert.AreEqual(3, r.CurStop);
            StringAssert.StartsWith("error: stop N", c.Run("stop 12"));
        }

        [Test] public void Convoy_TheOpTwoErrorPointsToIt()
        {
            StringAssert.Contains("convoy", DevConsole.OpError(2, "not built yet: its route has a Strike step"));
            Assert.AreEqual("locked", DevConsole.OpError(2, "locked"));
            Assert.AreEqual("not built yet: x", DevConsole.OpError(3, "not built yet: x"));
        }

        // ---- look (the district look A/B; view only, anyone any time)

        [Test] public void Look_OldAndNewFlipEverySwitch()
        {
            var c = Console(NewRaid());
            try
            {
                c.Run("look old");
                Assert.IsFalse(Hardlight.Runtime.Dressing.LookProfile.Night || Hardlight.Runtime.Dressing.LookProfile.Decals || Hardlight.Runtime.Dressing.LookProfile.SignRule
                    || Hardlight.Runtime.Dressing.LookProfile.StateSkin || Hardlight.Runtime.Dressing.LookProfile.Kinds || Hardlight.Runtime.Dressing.LookProfile.Neon);
                c.Run("look new");
                Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.Night && Hardlight.Runtime.Dressing.LookProfile.Decals && Hardlight.Runtime.Dressing.LookProfile.SignRule
                    && Hardlight.Runtime.Dressing.LookProfile.StateSkin && Hardlight.Runtime.Dressing.LookProfile.Kinds && Hardlight.Runtime.Dressing.LookProfile.Neon);
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.SetAll(true); }
        }
        [Test] public void Look_OneSwitchFlipsAloneAndSaysSo()
        {
            var c = Console(NewRaid());
            try
            {
                var res = c.Run("look decals off");
                Assert.IsFalse(Hardlight.Runtime.Dressing.LookProfile.Decals); Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.SignRule);
                StringAssert.Contains("decals off", res); StringAssert.Contains("signrule on", res);
                c.Run("look decals on"); Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.Decals);
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.SetAll(true); }
        }
        // Industrial scale slice A (reviewer round 1, should fix 6): `look heroes` is kept out of LookProfile.Names (the look-list tests pin
        // it) but shows in `look`, in Tab completion, in the help line and in the error text
        [Test] public void Look_Heroes_ShowsInDescribeCompletionHelpAndError()
        {
            var c = Console(NewRaid());
            try
            {
                CollectionAssert.DoesNotContain(Hardlight.Runtime.Dressing.LookProfile.Names, "heroes", "not in the pinned switch list");
                StringAssert.Contains("heroes on", c.Run("look"));
                StringAssert.Contains("heroes off", c.Run("look heroes off")); Assert.IsFalse(Hardlight.Runtime.Dressing.LookProfile.Heroes);
                StringAssert.Contains("heroes on", c.Run("look heroes on")); Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.Heroes);
                Assert.AreEqual("look heroes ", c.Complete("look hero"));
                Assert.AreEqual("look heroes o", c.Complete("look heroes "), "on and off share their first letter");
                StringAssert.Contains(" heroes smoke smog;", c.Run("help"));   // the help lists the switches in order; smoke follows heroes since the Foundry smoke (78032283), smog follows smoke (0bd83511)
                StringAssert.Contains("heroes on|off", c.Run("look frobnicate on"));
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.SetAll(true); }
        }
        // Cyberpunk lighting round 1: `look neon on|off` flips the neon switch alone and says so
        [Test] public void Look_NeonFlipsAloneAndSaysSo()
        {
            var c = Console(NewRaid());
            try
            {
                var res = c.Run("look neon off");
                Assert.IsFalse(Hardlight.Runtime.Dressing.LookProfile.Neon); Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.Night && Hardlight.Runtime.Dressing.LookProfile.Decals && Hardlight.Runtime.Dressing.LookProfile.Kinds, "the others stay on");
                StringAssert.Contains("neon off", res);
                res = c.Run("look neon on");
                Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.Neon); StringAssert.Contains("neon on", res);
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.SetAll(true); }
        }

        [Test] public void Look_UnknownSwitchIsAnErrorAndChangesNothing()
        {
            var c = Console(NewRaid());
            StringAssert.StartsWith("error", c.Run("look frobnicate on"));
            Assert.IsTrue(Hardlight.Runtime.Dressing.LookProfile.Kinds);
        }

        [Test] public void Coop_EveryCommandHasItsPolicy()
        {
            var c = Console(NewRaid()); var names = new List<string>(c.CommandNames());
            foreach (var n in names) { Assert.IsTrue(CoopTable.ContainsKey(n), "no co-op policy in the table for " + n); Assert.AreEqual(CoopTable[n], c.PolicyOf(n), n); }
            Assert.AreEqual(CoopTable.Count, names.Count, "every row is a registered command");
        }

        [Test] public void Coop_AnyRunsOnAGuestMidRaid()
        {
            var c = Coop(NewRaid(), guest: true, inRaid: true);
            Assert.IsFalse(c.Run("log state").StartsWith("error"));
            Assert.IsFalse(c.Run("help").StartsWith("error"));
        }

        [Test] public void Coop_LobbyCommandIsRefusedMidRaid()
        {
            var r = NewRaid(); ulong before = r.StateHash(); var c = Coop(r, guest: false, inRaid: true);
            StringAssert.Contains("co-op lobby only", c.Run("give shotgun"));
            StringAssert.Contains("co-op lobby only", c.Run("loadout tank"));
            Assert.AreEqual(before, r.StateHash());
        }

        [Test] public void Coop_LobbyCommandRunsInTheLobbyAndLeavesTheOldRaidAlone()
        {
            var r = NewRaid(); ulong before = r.StateHash(); var c = Coop(r, guest: true, inRaid: false);
            StringAssert.StartsWith("fitted", c.Run("give shotgun"));
            Assert.AreEqual(before, r.StateHash(), "the lobby's change is my save's, not a raid's");
        }

        [Test] public void Coop_OffIsRefusedForHostAndGuest()
        {
            DevScenario.CoopEnabled = false;   // "scenario x" is refused only with the TDD-D42 kill switch off
            try { CoopOffIsRefused(); } finally { DevScenario.CoopEnabled = true; }
        }

        static void CoopOffIsRefused()
        {
            foreach (var guest in new[] { false, true })
            {
                var r = NewRaid(); ulong before = r.StateHash(); var c = Coop(r, guest, inRaid: true);
                foreach (var line in new[] { "noclip on", "tp 50 50", "heat 50", "armor 9", "rscrap 9", "bandwidth 9", "atb full", "cast blackout", "restart", "seed 5", "timescale 2", "scenario x" })
                    StringAssert.Contains("off in co-op", c.Run(line), line);
                Assert.AreEqual(before, r.StateHash()); Assert.IsFalse(r.Dev.Any);
            }
        }

        [Test] public void Coop_AGuestsGodIsRefusedAndQueuesNothing()
        {
            var r = NewRaid(); ulong before = r.StateHash(); var c = Coop(r, guest: true, inRaid: true);
            foreach (var line in new[] { "god on", "freeze on", "infinite heat on", "wave 3", "spawn drone", "clear", "killall", "boss" })
                StringAssert.Contains("host only", c.Run(line), line);
            Assert.AreEqual(0, c.NetQueue.Pending, "nothing goes into the frame");
            var inp = c.NetQueue.Stamp(r, Idle(r)); Assert.AreEqual(0, inp.DevFlags);
            Assert.IsFalse(r.Dev.Any); Assert.AreEqual(before, r.StateHash());
        }

        [Test] public void Coop_HostRaidCommandOutsideTheRaidIsRefused()
        {
            var c = Coop(NewRaid(), guest: false, inRaid: false);
            StringAssert.Contains("needs the co-op mission", c.Run("god on"));
            Assert.AreEqual(0, c.NetQueue.Pending);
        }

        [Test] public void Coop_HostLobbyCommandIsHostOnlyAndLobbyOnly()
        {
            StringAssert.Contains("host only", Coop(NewRaid(), guest: true, inRaid: false).Run("tune MechScale 0.5"));
            StringAssert.Contains("co-op lobby only", Coop(NewRaid(), guest: false, inRaid: true).Run("tune MechScale 0.5"));
        }

        [Test] public void Coop_HostRaidCommandQueuesInsteadOfChangingTheRaid()
        {
            var r = NewRaid(); ulong before = r.StateHash(); var c = Coop(r, guest: false, inRaid: true);
            c.Run("god on; spawn walker 5");
            Assert.IsFalse(r.Dev.God, "not until the frame"); Assert.AreEqual(before, r.StateHash());
            Assert.AreEqual(1, c.NetQueue.Pending);
            var inp = c.NetQueue.Stamp(r, Idle(r));
            Assert.AreEqual(DevOps.Set | DevOps.God, inp.DevFlags); Assert.AreEqual(DevOps.Spawn, inp.DevOp);
            Assert.AreEqual(0, c.NetQueue.Pending);
            Assert.AreEqual(0, c.NetQueue.Stamp(r, Idle(r)).DevFlags, "stamped once");
        }

        [Test] public void Coop_SpawnAtOrAheadIsRefused()
        {
            var c = Coop(NewRaid(), guest: false, inRaid: true);
            StringAssert.Contains("off in co-op", c.Run("spawn drone at 10 10"));
            Assert.AreEqual(0, c.NetQueue.Pending);
        }

        [Test] public void Coop_ANewRaidStartsWithNoFlagsAndNothingPending()
        {
            var a = NewRaid(); var c = Coop(a, guest: false, inRaid: true);
            c.Run("god on; wave 3");
            var b = NewRaid();
            var inp = c.NetQueue.Stamp(b, Idle(b));
            Assert.AreEqual(0, inp.DevFlags); Assert.AreEqual(0, inp.DevOp); Assert.AreEqual(0, c.NetQueue.Flags);
        }

        [Test] public void Solo_GodStillChangesTheRaidAtOnceAndQueuesNothing()
        {
            var r = NewRaid(); var c = Console(r);
            c.Run("god on; spawn walker 2");
            Assert.IsTrue(r.Dev.God); Assert.AreEqual(0, c.NetQueue.Pending);
        }

        // ---- the sim side: Raid.Step applies the host's dev input (slot 0) on the tick it lands

        [Test] public void Step_AppliesTheHostsDevFlags()
        {
            var r = NewRaid(); var inp = Idle(r).WithDev((byte)(DevOps.Set | DevOps.God | DevOps.Freeze), 0, 0);
            r.Step(new[] { inp }); r.Events.Clear();
            Assert.IsTrue(r.Dev.God); Assert.IsTrue(r.Dev.Freeze); Assert.IsFalse(r.Dev.NoClip);
            r.Step(new[] { Idle(r).WithDev(DevOps.Set, 0, 0) });
            Assert.IsFalse(r.Dev.Any, "the set bit with no flags turns them off");
        }

        [Test] public void Step_IgnoresDevBytesWithoutTheSetBit()
        {
            var r = NewRaid(); r.Step(new[] { Idle(r).WithDev(DevOps.God, DevOps.KillAll, 0) });
            Assert.IsFalse(r.Dev.Any);
        }

        [Test] public void Step_SpawnsTheHostsRowAhead()
        {
            var r = NewRaid(false); int before = r.Enemies.Count;
            r.Step(new[] { Idle(r).WithDev(DevOps.Set, DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Walker, false, 5)) });
            int walkers = 0; foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Walker) walkers++;
            Assert.AreEqual(5, walkers); Assert.AreEqual(before + 5, r.Enemies.Count);
        }

        [Test] public void Step_JumpsTheWave()
        {
            var r = NewRaid(); Step(r, 10);
            r.Step(new[] { Idle(r).WithDev(DevOps.Set, DevOps.Wave, 3) });
            Assert.AreEqual(3, r.Row);
        }

        [Test] public void SpawnArg_PacksKindEliteAndCount()
        {
            DevOps.UnpackSpawn(DevOps.PackSpawn(EnemyKind.Bulwark, true, 40), out var k, out bool el, out int n);
            Assert.AreEqual(EnemyKind.Bulwark, k); Assert.IsTrue(el); Assert.AreEqual(40, n);
        }

        [Test] public void Step_AHostDevInputMarksTheRaidAsADevRaid()
        {
            var r = NewRaid(); Assert.IsFalse(r.Dev.Used);
            r.Step(new[] { Idle(r).WithDev(DevOps.Set, 0, 0) });
            Assert.IsTrue(r.Dev.Used, "even an input that turns every flag off");
            r.Step(new[] { Idle(r) }); Assert.IsTrue(r.Dev.Used, "it sticks to the end of the raid");
        }

        [Test] public void DevUsed_IsHashedOnlyWhenSet()
        {
            var a = NewRaid(); var b = NewRaid(); Step(a, 5); Step(b, 5);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.Dev.Used = true;
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void Solo_ConsoleSwitchesNeverMarkADevRaid()
        {
            var r = NewRaid(); Console(r).Run("god on; freeze on; wave 2; spawn walker 2; killall");
            Assert.IsFalse(r.Dev.Used, "solo already sandboxes through the console");
        }

        [Test] public void HostDevNote_NamesTheChangedFlagsAndTheOp()
        {
            Assert.AreEqual("Host: god on, 5 walkers", HlHud.HostDevNote(0, default(PilotInput).WithDev((byte)(DevOps.Set | DevOps.God), DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Walker, false, 5))));
            Assert.AreEqual("Host: freeze off, wave 3", HlHud.HostDevNote(DevOps.Freeze | DevOps.God, default(PilotInput).WithDev((byte)(DevOps.Set | DevOps.God), DevOps.Wave, 3)));
            Assert.AreEqual("Host: 1 boss", HlHud.HostDevNote(0, default(PilotInput).WithDev(DevOps.Set, DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Boss, false, 1))));
            Assert.IsNull(HlHud.HostDevNote(DevOps.God, default(PilotInput).WithDev((byte)(DevOps.Set | DevOps.God), 0, 0)), "a repeat with no change says nothing");
            Assert.IsNull(HlHud.HostDevNote(0, default(PilotInput)), "no dev bytes");
        }

        [Test] public void Solo_AFlagAfterACoopRaidDoesNotCarryItsDevMarkToTheSession()
        {
            var coop = NewRaid(); coop.Dev.Used = true; var session = new DevSession();
            new DevConsole(DevContext.Of(coop), session).Run("god on");
            Assert.IsFalse(session.Flags.Used); Assert.IsTrue(coop.Dev.Used, "that raid keeps its mark");
            var next = NewRaid(); new DevConsole(DevContext.Of(next), session).ApplySession();
            Assert.IsTrue(next.Dev.God); Assert.IsFalse(next.Dev.Used, "a new solo raid is not a dev raid");
        }

        [Test] public void Session_ReappliesTheSwitchesToANewRaid()
        {
            var a = NewRaid(); var session = new DevSession(); var c = new DevConsole(DevContext.Of(a), session); c.Run("god on; freeze on");
            var b = NewRaid(); var c2 = new DevConsole(DevContext.Of(b), session); c2.ApplySession();
            Assert.IsTrue(b.Dev.God); Assert.IsTrue(b.Dev.Freeze); Assert.IsFalse(b.Dev.NoClip);
        }

        [Test] public void ResetFlags_ClearsTheSessionSoTheNextRaidStartsClean()
        {
            HlDev.Session.Flags = new DevFlags { God = true, Freeze = true };
            HlDev.ResetFlags();
            var r = NewRaid(); new DevConsole(DevContext.Of(r), HlDev.Session).ApplySession();
            Assert.IsFalse(HlDev.Session.Flags.Any); Assert.IsFalse(r.Dev.Any);
        }

        [Test] public void ClearScript_DropsStepsLeftFromAnUnfinishedScript()
        {
            var r = NewRaid(false); var c = Console(r);
            c.StartScript(new System.Collections.Generic.List<DevScenario.Step> { new DevScenario.Step { t = 5f, cmd = "freeze on" } });
            Assert.AreEqual(1, c.PendingSteps);
            c.ClearScript();
            Assert.AreEqual(0, c.PendingSteps);
        }

        [Test] public void Script_RunsAStepOnceItsTimeComes()
        {
            var r = NewRaid(false); var c = Console(r);
            c.StartScript(new List<DevScenario.Step> { new DevScenario.Step { t = 1f, cmd = "god on" }, new DevScenario.Step { t = 2f, cmd = "freeze on" } });
            Step(r, 50); c.RunScript(r); Assert.IsFalse(r.Dev.God, "not yet");
            Step(r, 20); c.RunScript(r); Assert.IsTrue(r.Dev.God); Assert.IsFalse(r.Dev.Freeze);
            Step(r, 60); c.RunScript(r); Assert.IsTrue(r.Dev.Freeze); Assert.AreEqual(0, c.PendingSteps);
        }

        [Test] public void Scenario_JsonRoundTrips()
        {
            var s = new DevScenario
            {
                name = "x", level = 4, wave = 2, seed = "1234-L4", scrap = 90, rscrap = 12, loadout = "sniper", bandwidth = 77f, camera = "topdown", netsight = true,
                hand = new List<int> { 5, 4, 3 }, spawns = new List<string> { "drone 3 ahead 20" }, fit = new List<string> { "arml plasma" }, commands = new List<string> { "heat 10" },
                script = new List<DevScenario.Step> { new DevScenario.Step { t = 3.5f, cmd = "spawn boss" } },
            };
            s.flags.god = true; s.flags.infinite.Add("heat");
            var back = DevScenario.Parse(s.ToJson());
            Assert.AreEqual(s.ToJson(), back.ToJson());
            Assert.AreEqual(4, back.level); Assert.AreEqual("1234-L4", back.seed); CollectionAssert.AreEqual(new[] { 5, 4, 3 }, back.hand);
            Assert.IsTrue(back.flags.god); CollectionAssert.AreEqual(new[] { "heat" }, back.flags.infinite);
            Assert.AreEqual(3.5f, back.script[0].t); Assert.AreEqual("spawn boss", back.script[0].cmd);
        }

        [Test] public void Scenario_FieldsLeftOutKeepTheirDefaults()
        {
            var s = DevScenario.Parse("{\"wave\":2}");
            Assert.AreEqual(2, s.wave); Assert.AreEqual(0, s.level); Assert.AreEqual(-1, s.scrap); Assert.AreEqual(-1f, s.bandwidth); Assert.IsNotNull(s.flags); Assert.AreEqual(0, s.spawns.Count);
        }

        [Test] public void Scenario_AppliesToARaid()
        {
            var r = NewRaid(false); var c = Console(r);
            var s = DevScenario.Parse("{\"wave\":3,\"bandwidth\":88,\"rscrap\":40,\"loadout\":\"tank\",\"hand\":[5,4,1],\"flags\":{\"god\":true,\"infinite\":[\"heat\"]},\"spawns\":[\"sniper 2 ahead 40\"]}");
            var log = s.Apply(c);
            r.WavesOn = true;
            Assert.AreEqual(3, r.Wave); Assert.AreEqual(88f, r.Mechs[0].Bw.Value); Assert.AreEqual(40, r.Mechs[0].Scrap);
            Assert.AreEqual("slag", r.Mechs[0].Loadout.Fitted[(int)Slot.Core]); CollectionAssert.AreEqual(new byte[] { 5, 4, 1 }, r.Mechs[0].Loadout.Hand);
            Assert.IsTrue(r.Dev.God); Assert.IsTrue(r.Dev.InfHeat);
            Assert.AreEqual(2, r.Enemies.FindAll(e => e.Kind == EnemyKind.Sniper).Count, log);
            StringAssert.DoesNotContain("error", log);
        }

        [Test] public void Scenario_NeedingTheGameSaysItSkippedThem()
        {
            var r = NewRaid(false); var log = DevScenario.Parse("{\"level\":4,\"seed\":\"abc\"}").Apply(Console(r));
            StringAssert.Contains("level: skipped", log); StringAssert.Contains("seed: skipped", log);
        }

        static string ScenarioDir => Path.Combine(Application.dataPath, "Hardlight", "Dev", "Scenarios");

        [Test] public void SavedScenarios_AllExistAndUseOnlyRealThings()
        {
            var want = new[] { "wave3-boss", "sniper-alley", "tick-swarm", "bulwark-street", "netsight-full-bandwidth", "pods-expiring", "level5-final" };
            var cmdNames = new List<string>(Console(NewRaid()).CommandNames());
            foreach (var n in want)
            {
                var file = Path.Combine(ScenarioDir, n + ".json");
                Assert.IsTrue(File.Exists(file), n);
                var s = DevScenario.Parse(File.ReadAllText(file));
                Assert.AreEqual(n, s.name, n);
                if (s.loadout.Length > 0) Assert.IsTrue(DevConsole.Presets.ContainsKey(s.loadout), n + " loadout");
                if (s.hand.Count > 0) Assert.IsTrue(Loadout.HandValid(new[] { (byte)s.hand[0], (byte)s.hand[1], (byte)s.hand[2] }), n + " hand");
                if (s.camera.Length > 0) CollectionAssert.Contains(DevConsole.CameraNames, s.camera, n + " camera");
                if (s.level > 0) Assert.LessOrEqual(s.level, RulesProfile.Default.MaxLevel, n);
                foreach (var sp in s.spawns)
                {
                    var r = NewRaid(false); StringAssert.DoesNotContain("error", Console(r).Run("spawn " + sp), n + " spawn " + sp);
                }
                foreach (var st in s.script) CollectionAssert.Contains(cmdNames, st.cmd.Split(' ')[0], n + " script " + st.cmd);
                foreach (var cm in s.commands) CollectionAssert.Contains(cmdNames, cm.Split(' ')[0], n + " command " + cm);
            }
        }

        // ---- a release build has no console

        [Test] public void DevAssembly_ExistsInTheEditorAndDevelopmentBuildsOnly()
        {
            var asmdef = File.ReadAllText(Path.Combine(Application.dataPath, "Hardlight", "Dev", "Hardlight.Dev.asmdef"));
            StringAssert.Contains("UNITY_EDITOR || DEVELOPMENT_BUILD || HL_DEVCONSOLE", asmdef, "a plain release player compiles it out; only the hosted web build defines HL_DEVCONSOLE (kr0 2026-11-23)");
            // and nothing that ships references it: only the dev tests do
            foreach (var f in Directory.GetFiles(Application.dataPath, "*.asmdef", SearchOption.AllDirectories))
            {
                if (f.Replace('\\', '/').Contains("/Hardlight/Dev/")) continue;
                Assert.IsFalse(File.ReadAllText(f).Contains("\"Hardlight.Dev\""), f + " must not reference the dev assembly");
            }
        }

        [Test] public void Tune_SetsAFieldOnTheRunnersNextRaid_AndResets()
        {
            var go = new GameObject("tune-test"); try
            {
                var run = go.AddComponent<HlRunner>(); var c = new DevConsole(DevContext.Of(run, null), new DevSession());
                StringAssert.Contains("MechScale = 0.5", c.Run("tune MechScale 0.5"));
                Assert.AreEqual(0.5f, run.Tune.MechScale); Assert.IsFalse(run.Tune.IsDefault);
                StringAssert.Contains("MechScale=0.5", c.Run("tune"));
                c.Run("tune MechScale 0.65"); Assert.IsNull(run.Tune, "back to the default value is the default tune");
                c.Run("tune GunRange 100"); c.Run("tune reset"); Assert.IsNull(run.Tune);
                StringAssert.Contains("no tune field", c.Run("tune Nonsense 3"));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Tune_MechSpeedAloneIsKept_AndBadValuesAreRefused()
        {
            var go = new GameObject("tune-test2"); try
            {
                var run = go.AddComponent<HlRunner>(); var c = new DevConsole(DevContext.Of(run, null), new DevSession());
                c.Run("tune MechSpeed 12"); Assert.IsNotNull(run.Tune); Assert.AreEqual(12f, run.Tune.MechSpeed);
                c.Run("tune reset");
                foreach (var bad in new[] { "tune MechScale 0", "tune MechScale -1", "tune MechScale 2", "tune MechScale 1000", "tune GunRange -5", "tune GunRange 0", "tune DroneSight -1", "tune DroneRange 99999", "tune WalkerEngage -2" })
                    StringAssert.Contains("error", c.Run(bad), bad);
                Assert.IsNull(run.Tune, "nothing refused was applied");
                c.Run("tune MechScale 0.3"); c.Run("tune MechScale 1.5"); Assert.AreEqual(1.5f, run.Tune.MechScale);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Tune_NeedsTheRunningGame()
        {
            StringAssert.Contains("running game", Console(NewRaid()).Run("tune MechScale 0.5"));
        }

        [Test] public void ReleaseBuilds_DoNotSetTheDevelopmentFlag()
        {
            var cs = File.ReadAllText(Path.Combine(Application.dataPath, "Hardlight", "Runtime", "Editor", "HardlightBuild.cs"));
            StringAssert.Contains("BuildOptions.Development", cs, "-hlDevBuild makes a development build");
            StringAssert.Contains("-hlDevBuild", cs);
        }
    }
}
