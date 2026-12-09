using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Hardlight.Netplay;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // Sandbox seam 8c (kr0 2026-12-09, protocol 154): part stats override per raid. A PartsTune (Core) rides on the raid's move tune
    // (HlMoveTune.Parts): Power, Armor, Speed, Weight, Heat, Turn, Torso, DashMul and DashHeat per part, read where a mech's stats derive (the drop,
    // DevSetLoadout, so every Live push). Never Cost or Rarity, and no price reads it (exploit-hunter EX-3). Sparse; empty hashes like none.
    // Engine-free (sim tier). One rule per test.
    public class HardlightPartsTuneTests
    {
        static HlMoveTune Tune(params (string key, float v)[] sets)
        {
            var t = HlMoveTune.Default.With(_ => { });
            foreach (var (k, v) in sets) Assert.IsTrue(t.TrySet(k, v), k);
            return t;
        }
        static Loadout With(params string[] ids) { var l = Loadout.Starter(); foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id; return l; }
        static MechStats Plain(Loadout l) => MechStats.Of(l, RulesProfile.Default);
        static MechStats Tuned(Loadout l, HlMoveTune t) => MechStats.Of(l, RulesProfile.Default, t.Parts);
        static RaidSetup SetupOf(HlMoveTune t, Loadout l = null) =>
            new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { l ?? Loadout.Starter() }, Move = t };
        static RaidSetup RoundTrip(RaidSetup s) => new R(new W(MsgKind.Start).Setup(s).Done()).Setup();

        static ulong Walk(Raid r, int ticks = 120)
        {
            var m = r.Mechs[0];
            for (int i = 0; i < ticks; i++) r.Step(new[] { PilotInput.Make(1f, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, (byte)(i % 30 == 3 ? PilotInput.Dash : 0)) });
            return r.StateHash();
        }

        // ---- defaults

        [Test]
        public void AnEmptyPartsTune_IsTheDefault_AndARaidWithItHashesLikeARaidWithNone()
        {
            var t = HlMoveTune.Default.With(_ => { });
            Assert.IsTrue(t.Parts.IsDefault); Assert.IsTrue(t.IsDefault); Assert.IsTrue(t.SameAs(HlMoveTune.Default));
            var l = With("strider", "mk3", "slag");
            Assert.AreEqual(Walk(new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l })), Walk(new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l }, move: t)));
        }

        [Test]
        public void APartSetBackToItsOwnValue_DropsTheEntry_SoTheTuneIsDefaultAgain()
        {
            var t = Tune(("part.mk3.Power", 45f));
            Assert.AreEqual(1, t.Parts.Count); Assert.IsFalse(t.IsDefault);
            Assert.IsTrue(t.TrySet("part.mk3.Power", Parts.Get("mk3").Power));
            Assert.AreEqual(0, t.Parts.Count, "sparse: only overridden entries are kept"); Assert.IsTrue(t.IsDefault); Assert.IsTrue(t.SameAs(HlMoveTune.Default));
        }

        [Test]
        public void ADefaultTune_WritesTheSameSetupBytesAsNoTune()
        {
            var a = new W(MsgKind.Start).Setup(SetupOf(null)).Done();
            var b = new W(MsgKind.Start).Setup(SetupOf(Tune(("part.mk3.Power", 45f), ("part.mk3.Power", 30f)))).Done();
            CollectionAssert.AreEqual(a, b, "a reset tune is not on the wire: no TuneBit, no parts block");
        }

        [Test]
        public void TheEmptyPathOfMechStats_IsBitForBitTheOldOne_ForEveryPartAtEveryWear()
        {
            foreach (var p in Parts.All)
                foreach (float wear in new[] { 0f, 0.4f })
                {
                    var l = With(p.Id); l.Wear[p.Id] = wear;
                    var a = Plain(l); var b = MechStats.Of(l, RulesProfile.Default, new PartsTune());
                    foreach (var f in typeof(MechStats).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(x => x.FieldType == typeof(float)))
                        Assert.AreEqual(BitConverter.SingleToInt32Bits((float)f.GetValue(a)), BitConverter.SingleToInt32Bits((float)f.GetValue(b)), p.Id + " " + f.Name);
                }
        }

        // ---- each field reaches the derived stats

        [Test]
        public void Power_SetsThePowerBar_TheDamageAndTheRing()
        {
            var s = Tuned(With("mk3"), Tune(("part.mk3.Power", 50f)));
            Assert.AreEqual(150f, s.Power); Assert.AreEqual(1.5f, s.DmgMul, 1e-6f); Assert.AreEqual(1.5f, s.AtbRate, 1e-6f);
            Assert.AreEqual(130f, Plain(With("mk3")).Power, "the part's own number is untouched");
        }

        [Test]
        public void Armor_SetsMaxArmour()
        {
            var s = Tuned(With("slag"), Tune(("part.slag.Armor", 100f)));
            Assert.AreEqual(200f, s.Armor); Assert.AreEqual((float)Math.Round(RulesProfile.Default.MechArmor * 2f), s.MaxArmor);
        }

        [Test]
        public void Speed_SetsTopSpeed()
        {
            var l = With("strider"); var plain = Plain(l); var s = Tuned(l, Tune(("part.strider.Speed", 40f)));
            Assert.AreEqual(140f, s.Speed); Assert.AreEqual(plain.TopSpeedMul * 140f / 114f, s.TopSpeedMul, 1e-5f);
        }

        [Test]
        public void Weight_SetsTheWeightDrag()
        {
            var l = With("slag"); var s = Tuned(l, Tune(("part.slag.Weight", 0f)));
            Assert.AreEqual(Plain(l).Weight - 40f, s.Weight);
            float wf = 1f / (1f + (s.Weight - 100f) * MechStats.WeightDrag);
            Assert.AreEqual(wf, s.LegTurnMul, 1e-6f); Assert.Greater(s.LegTurnMul, Plain(l).LegTurnMul);
        }

        [Test]
        public void Heat_SetsTheDrainAndTheHeatMultiplier()
        {
            var l = With("cryo"); var s = Tuned(l, Tune(("part.cryo.Heat", 20f)));
            Assert.AreEqual(Plain(l).Heat - (-33f) + 20f, s.Heat, "Heat is a cost (lower is better), so wear never touches a plus");
            Assert.AreEqual(1f + (s.Heat - 100f) / 100f, s.HeatMul, 1e-6f);
            Assert.AreEqual(RulesProfile.Default.HeatDrain * Math.Max(0.4f, 1f + (100f - s.Heat) * MechStats.Cool), s.Drain, 1e-5f);
        }

        [Test]
        public void Turn_SetsTheLegTurn()
        {
            var l = With("treads"); var plain = Plain(l); var s = Tuned(l, Tune(("part.treads.Turn", 1f)));
            Assert.AreEqual(plain.LegTurnMul * 2f, s.LegTurnMul, 1e-6f); Assert.AreEqual(plain.TorsoTurnMul * 2f, s.TorsoTurnMul, 1e-6f, "the torso turns with the legs");
        }

        [Test]
        public void Torso_SetsTheTorsoTurnOnly()
        {
            var l = With("buster"); var plain = Plain(l); var s = Tuned(l, Tune(("part.buster.Torso", 1.5f)));
            Assert.AreEqual(plain.TorsoTurnMul * 2f, s.TorsoTurnMul, 1e-6f); Assert.AreEqual(plain.LegTurnMul, s.LegTurnMul);
        }

        [Test]
        public void DashMul_SetsTheDashCooldown()
        {
            var s = Tuned(With("strider"), Tune(("part.strider.DashMul", 1.5f)));
            Assert.AreEqual(RulesProfile.Default.DashCooldown * 1.5f, s.DashCooldown, 1e-6f);
        }

        [Test]
        public void DashHeat_SetsTheDashHeatMultiplier()
        {
            var s = Tuned(With("strider"), Tune(("part.strider.DashHeat", 0f)));
            Assert.AreEqual(0f, s.DashHeatMul);
        }

        [Test]
        public void AnOverride_OnAPartThatIsNotFitted_ChangesNothing_AndWearStillAppliesToATunedPlus()
        {
            var l = With("mk3");
            var s = Tuned(l, Tune(("part.mk2.Power", 60f)));
            Assert.AreEqual(Plain(l).Power, s.Power);
            l.Wear["mk3"] = 0.5f;
            Assert.AreEqual(100f + 50f * 0.5f, Tuned(l, Tune(("part.mk3.Power", 50f))).Power, 1e-5f, "a worn part gives (1 - wear) of a helpful change, tuned or not");
        }

        [Test]
        public void ATunedRaid_ClampsTheTotals_SoNoMixGivesANegativeBarOrAFrozenTurn()
        {
            var l = With("composite", "strider", "mk1");
            var t = Tune(("part.composite.Speed", -50f), ("part.strider.Speed", -50f), ("part.mk1.Speed", -50f), ("part.jets.Speed", -50f),
                ("part.composite.Weight", -50f), ("part.strider.Weight", -50f), ("part.mk1.Weight", -50f), ("part.jets.Weight", -50f), ("part.minigun.Weight", -50f), ("part.pile.Weight", -50f),
                ("part.strider.Turn", 0.25f), ("part.jets.Turn", 0.25f), ("part.mk1.Turn", 0.25f), ("part.composite.Turn", 0.25f));
            var s = Tuned(l, t);
            Assert.AreEqual(PartsTune.TunedBarMin, s.Speed); Assert.AreEqual(PartsTune.TunedBarMin, s.Weight);
            Assert.Greater(s.TopSpeedMul, 0f); Assert.Greater(s.LegTurnMul, 0f);
            Assert.AreEqual(PartsTune.TunedProductMin * (1f / (1f + (PartsTune.TunedBarMin - 100f) * MechStats.WeightDrag)), s.LegTurnMul, 1e-6f);
        }

        // One part per slot (the last of each), for the totals tests: every slot a tune can reach is fitted.
        static Loadout OnePerSlot(int pick)
        {
            var l = Loadout.Starter();
            foreach (Slot sl in Enum.GetValues(typeof(Slot)))
            {
                var inSlot = Parts.All.Where(p => p.Slot == sl).ToArray();
                if (inSlot.Length > 0) l.Fitted[(int)sl] = inSlot[pick == 0 ? 0 : inSlot.Length - 1].Id;
            }
            return l;
        }

        [Test]
        public void AFullyMaxedTunedLoadout_KeepsAllFiveBarsWithinStatMax_SoNoSaveRefusesTheCarriedArmour()
        {
            Assert.AreEqual(MechStats.StatMax, PartsTune.TunedBarMax, "EX-6: the tuned ceiling is the untuned one (the Garage bar and OpProgress.ArmorCap)");
            foreach (bool wide in new[] { false, true })
                foreach (var f in new[] { PartField.Power, PartField.Armor, PartField.Speed, PartField.Weight, PartField.Heat })
                    foreach (bool high in new[] { true, false })
                    {
                        var t = HlMoveTune.Default.With(_ => { });
                        var r = PartsTune.RangeOf(f);
                        foreach (var p in Parts.All) Assert.IsTrue(t.TrySet(PartsTune.Key(p.Id, f), high ? (wide ? r.Max : r.SliderMax) : (wide ? r.Min : r.SliderMin)));
                        foreach (int pick in new[] { 0, 1 })
                        {
                            var s = Tuned(OnePerSlot(pick), t);
                            foreach (var v in new[] { s.Power, s.Armor, s.Speed, s.Weight, s.Heat })
                                Assert.That(v, Is.InRange(PartsTune.TunedBarMin, MechStats.StatMax), f + " " + (high ? "high" : "low") + (wide ? " wide" : ""));
                        }
                    }
            // every bar at once, at the slider top: still within the Garage's 200
            var all = HlMoveTune.Default.With(_ => { });
            foreach (var p in Parts.All) foreach (var f in new[] { PartField.Power, PartField.Armor, PartField.Speed, PartField.Weight, PartField.Heat }) all.TrySet(PartsTune.Key(p.Id, f), PartsTune.RangeOf(f).SliderMax);
            var m = Tuned(OnePerSlot(1), all);
            Assert.AreEqual(MechStats.StatMax, m.Armor); Assert.LessOrEqual(m.MaxArmor, RulesProfile.Default.MechArmor * MechStats.StatMax / 100f);
        }

        [Test]
        public void ATunedDashProduct_IsFlooredSoTheCooldownStaysAtLeastTheDash()
        {
            Assert.GreaterOrEqual(PartsTune.TunedDashMin * RulesProfile.Default.DashCooldown, HlTune.DashTime, "EX-7: the floor is computed from the dash time and the default cooldown");
            Assert.AreEqual(PartsTune.TunedDashMin, PartsTune.RangeOf(PartField.DashMul).Min); Assert.AreEqual(PartsTune.TunedDashMin, PartsTune.RangeOf(PartField.DashMul).SliderMin);
            Assert.IsNotNull(HlMoveTune.CheckValue("part.strider.DashMul", PartsTune.TunedDashMin - 0.01f), "the check refuses a multiplier below the floor");
            Assert.IsNull(HlMoveTune.CheckValue("part.strider.DashMul", PartsTune.TunedDashMin));
            var t = HlMoveTune.Default.With(_ => { });
            foreach (var p in Parts.All) Assert.IsTrue(t.TrySet(PartsTune.Key(p.Id, PartField.DashMul), PartsTune.TunedDashMin));
            foreach (int pick in new[] { 0, 1 })
                Assert.GreaterOrEqual(Tuned(OnePerSlot(pick), t).DashCooldown, HlTune.DashTime, "several parts at the floor still multiply to a product at the floor, no lower");
            // a stray product below the floor (several in-range parts multiplied) is clamped too
            var two = Tune(("part.strider.DashMul", 0.4f), ("part.treads.DashMul", 0.4f), ("part.jets.DashMul", 0.4f));
            Assert.GreaterOrEqual(Tuned(With("strider", "treads", "jets"), two).DashCooldown, HlTune.DashTime);
        }

        [Test]
        public void ASetWithin1e6OfThePartsOwnValue_DropsTheEntry_SoASliderResetUnMarksTheRaid()
        {
            float b = Parts.Get("strider").DashMul;
            var t = Tune(("part.strider.DashMul", 0.8f));
            Assert.IsFalse(t.IsDefault);
            Assert.IsTrue(t.TrySet("part.strider.DashMul", b + 5e-7f));
            Assert.AreEqual(0, t.Parts.Count); Assert.IsTrue(t.IsDefault); Assert.IsTrue(t.SameAs(HlMoveTune.Default));
            Assert.IsTrue(t.TrySet("part.strider.DashMul", b + 1e-4f)); Assert.AreEqual(1, t.Parts.Count, "a real change stays");
            Assert.IsTrue(t.TrySet("part.mk3.Power", Parts.Get("mk3").Power - 9e-7f)); Assert.AreEqual(1, t.Parts.Count, "(mk3.Power near its own value is no entry)");
        }

        // ---- the raid reads it

        [Test]
        public void ARaid_DerivesItsMechsUnderItsOwnPartsTune_AndTheDefaultPartsStayUntouched()
        {
            var l = With("strider", "slag");
            var t = Tune(("part.slag.Armor", 120f), ("part.strider.Speed", 50f));
            var r = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l }, move: t);
            var want = l.Derive(RulesProfile.Default, t.Parts);
            Assert.AreEqual(want.MaxArmor, r.Mechs[0].MaxArmor); Assert.AreEqual(want.MaxArmor, r.Mechs[0].Armor); Assert.AreEqual(want.TopSpeedMul, r.Mechs[0].Stats.TopSpeedMul);
            Assert.AreEqual(60f, Parts.Get("slag").Armor); Assert.AreEqual(14f, Parts.Get("strider").Speed);
            Assert.IsTrue(HlMoveTune.Default.Parts.IsDefault, "the default tune never takes an override");
        }

        [Test]
        public void ATunedSpeed_MovesTheMechFurther_AndMovesTheStateHash()
        {
            var l = With("strider");
            var a = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l });
            var b = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l }, move: Tune(("part.strider.Speed", 50f)));
            ulong ha = Walk(a, 90), hb = Walk(b, 90);
            Assert.Greater(b.Mechs[0].X, a.Mechs[0].X + 1f); Assert.AreNotEqual(ha, hb);
        }

        [Test]
        public void EachField_MovesTheTuneHash()
        {
            var plain = StateHasher.Start(); HlMoveTune.Default.Hash(ref plain);
            foreach (var p in new[] { "mk3", "strider" })
                for (int i = 0; i < PartsTune.FieldCount; i++)
                {
                    var f = (PartField)i; var r = PartsTune.RangeOf(f);
                    float v = PartsTune.Base(Parts.Get(p), f) == r.SliderMax ? r.SliderMin : r.SliderMax;
                    var t = Tune((PartsTune.Key(p, f), v)); var h = StateHasher.Start(); t.Hash(ref h);
                    Assert.AreNotEqual(plain.Value, h.Value, PartsTune.Key(p, f)); Assert.IsFalse(t.IsDefault, PartsTune.Key(p, f));
                }
        }

        // ---- mid-run push: stats derive at the drop and at every re-derive (DevSetLoadout, so LabSession.PushLive), never per tick

        [Test]
        public void AMidRunWrite_ChangesNothingUntilARederive_ThenEqualsTheRebuild_KeepingTheArmourFraction()
        {
            var l = With("slag", "mk3");
            var r = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l }, move: HlMoveTune.Default.With(_ => { }));
            for (int i = 0; i < 40; i++) r.Step(new[] { Idle(r.Mechs[0]) });
            var m = r.Mechs[0]; m.Armor = m.MaxArmor * 0.5f; float max0 = m.MaxArmor, pow0 = m.Stats.Power;
            Assert.IsTrue(r.Move.TrySet("part.slag.Armor", 150f)); Assert.IsTrue(r.Move.TrySet("part.mk3.Power", 60f));
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(max0, m.MaxArmor, "nothing re-reads a part per tick"); Assert.AreEqual(pow0, m.Stats.Power);
            r.DevSetLoadout(m, m.Loadout);   // what PushLive does for every mech after a Live push
            var rebuilt = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l }, move: r.Move.With(_ => { }));
            Assert.AreEqual(rebuilt.Mechs[0].MaxArmor, m.MaxArmor); Assert.AreEqual(rebuilt.Mechs[0].Stats.Power, m.Stats.Power);
            Assert.AreEqual(0.5f, m.Armor / m.MaxArmor, 1e-4f, "armour keeps its fraction");
        }

        [Test]
        public void APushAtTheDrop_EqualsABuildWithTheTune()
        {
            var l = With("strider", "mk3");
            var t = Tune(("part.strider.Speed", 40f), ("part.mk3.Power", 55f), ("part.strider.DashMul", 1.2f));
            var built = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l }, move: t.With(_ => { }));
            var pushed = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { l }, move: HlMoveTune.Default.With(_ => { }));
            foreach (var (part, f, v) in t.Parts.Entries()) pushed.Move.Parts.Set(Parts.All[part].Id, f, v);
            var m = pushed.Mechs[0]; float be = m.BeamE, cd = m.AbilCd; bool lk = m.BeamLock, bm = m.Beaming;
            pushed.DevSetLoadout(m, m.Loadout); m.BeamE = be; m.AbilCd = cd; m.BeamLock = lk; m.Beaming = bm;   // as PushLive
            Assert.AreEqual(Walk(built, 200), Walk(pushed, 200));
        }

        // ---- the wire and the checks

        [Test]
        public void APartsTune_RoundTripsThroughTheSetupWire_AndBuildsTheSameRaid()
        {
            var l = With("strider", "slag", "mk3");
            var t = Tune(("part.slag.Armor", 100f), ("part.strider.Speed", 33f), ("part.mk3.Heat", -10f), ("part.strider.DashHeat", 0.25f));
            var s = SetupOf(t, l); var s2 = RoundTrip(s);
            Assert.IsTrue(s2.Move.SameAs(t)); Assert.AreEqual(4, s2.Move.Parts.Count);
            Assert.AreEqual(Walk(s.Build(), 150), Walk(s2.Build(), 150));
        }

        [Test]
        public void TheSetupWire_RefusesANaNNegativeInfiniteOrHugePartValue()
        {
            foreach (float v in new[] { float.NaN, -500f, float.PositiveInfinity, 1e6f })
            {
                var t = HlMoveTune.Default.With(_ => { }); t.Parts.Set("mk3", PartField.Power, v);   // Set stores; the check is the reader's
                var bytes = new W(MsgKind.Start).Setup(SetupOf(t)).Done();
                Assert.Throws<InvalidDataException>(() => new R(bytes).Setup(), "Power " + v);
            }
            var ok = HlMoveTune.Default.With(_ => { }); ok.Parts.Set("strider", PartField.Turn, 0f);   // a frozen turn: below the range
            Assert.Throws<InvalidDataException>(() => new R(new W(MsgKind.Start).Setup(SetupOf(ok)).Done()).Setup());
        }

        [Test]
        public void TheSetupWire_RefusesAPartsBlockFromADifferentPartList()
        {
            var bytes = new W(MsgKind.Start).Setup(SetupOf(Tune(("part.mk3.Power", 40f)))).Done();
            var hash = BitConverter.GetBytes(PartsTune.WireHash); int at = -1;
            for (int i = 0; i + 4 <= bytes.Length && at < 0; i++) if (bytes[i] == hash[0] && bytes[i + 1] == hash[1] && bytes[i + 2] == hash[2] && bytes[i + 3] == hash[3]) at = i;
            Assert.GreaterOrEqual(at, 0);
            bytes[at] ^= 0x5A;
            Assert.Throws<InvalidDataException>(() => new R(bytes).Setup());
        }

        [Test]
        public void ThePartsBlockReader_RefusesAnUnknownPartOrField_ARepeat_OrTooMany()
        {
            int mk3 = Parts.IndexOf("mk3");
            Assert.IsNotNull(HlMoveTune.PartsFromWire(new[] { mk3 }, new byte[] { 0 }, new[] { 40f }));
            Assert.IsNull(HlMoveTune.PartsFromWire(new[] { Parts.All.Length }, new byte[] { 0 }, new[] { 40f }), "part index past the list");
            Assert.IsNull(HlMoveTune.PartsFromWire(new[] { mk3 }, new byte[] { PartsTune.FieldCount }, new[] { 1f }), "field past the nine");
            Assert.IsNull(HlMoveTune.PartsFromWire(new[] { mk3, mk3 }, new byte[] { 0, 0 }, new[] { 40f, 41f }), "a repeat");
            int n = PartsTune.MaxEntries + 1;
            Assert.IsNull(HlMoveTune.PartsFromWire(new int[n], new byte[n], new float[n]), "more entries than parts x fields");
        }

        [Test]
        public void CheckValue_UsesTheOneRangeTable_AndRefusesUnknownKeys()
        {
            for (int i = 0; i < PartsTune.FieldCount; i++)
            {
                var f = (PartField)i; var r = PartsTune.RangeOf(f); string k = PartsTune.Key("mk3", f);
                Assert.IsNull(HlMoveTune.CheckValue(k, r.Min), k); Assert.IsNull(HlMoveTune.CheckValue(k, r.Max), k);
                Assert.IsNotNull(HlMoveTune.CheckValue(k, r.Min - 0.01f), k); Assert.IsNotNull(HlMoveTune.CheckValue(k, r.Max + 0.01f), k);
                Assert.IsNotNull(HlMoveTune.CheckValue(k, float.NaN), k);
                Assert.That(r.SliderMin, Is.GreaterThanOrEqualTo(r.Min), k); Assert.That(r.SliderMax, Is.LessThanOrEqualTo(r.Max), k);
                foreach (var p in Parts.All) Assert.That(PartsTune.Base(p, f), Is.InRange(r.SliderMin, r.SliderMax), p.Id + " " + f + ": every part's own number sits on the slider");
            }
            Assert.IsNotNull(HlMoveTune.CheckValue("part.nope.Power", 1f)); Assert.IsNotNull(HlMoveTune.CheckValue("part.mk3.Bogus", 1f));
            Assert.IsFalse(HlMoveTune.Default.With(_ => { }).TrySet("part.nope.Power", 1f));
            Assert.IsTrue(HlMoveTune.Default.With(_ => { }).TrySet("PART.mk3.power", 40f), "the console's field name is case-insensitive");
        }

        // ---- the dev mark and the economy (EX-3)

        [Test]
        public void APartsTune_MakesTheTuneNotDefault_OnTheWireToo_SoEveryDevCheckSeesIt()
        {
            // HlGame.DevRules and NetHost.DevSetup / GuestDevRoom (Unity tier, pinned in HardlightDevCampaignTests and NetCoreRaidTests) read exactly these
            var t = Tune(("part.mk3.Power", 40f));
            Assert.IsFalse(t.IsDefault); Assert.IsFalse(t.SameAs(HlMoveTune.Default));
            var back = RoundTrip(SetupOf(t));
            Assert.IsNotNull(back.Move, "a parts-only tune sets the Setup's tune bit"); Assert.IsFalse(back.Move.IsDefault); Assert.IsFalse(back.Move.SameAs(HlMoveTune.Default));
            Assert.IsNull(RoundTrip(SetupOf(HlMoveTune.Default.With(_ => { }))).Move, "a default tune is not sent");
        }

        [Test]
        public void ThereIsNoCostOrRarityField()
        {
            CollectionAssert.DoesNotContain(PartsTune.FieldNames, "Cost"); CollectionAssert.DoesNotContain(PartsTune.FieldNames, "Rarity");
            CollectionAssert.AreEqual(PartsTune.FieldNames, Enum.GetNames(typeof(PartField)));
            Assert.IsNotNull(HlMoveTune.CheckValue("part.mk3.Cost", 1f)); Assert.IsFalse(HlMoveTune.Default.With(_ => { }).TrySet("part.mk3.Cost", 1f));
            Assert.IsNotNull(HlMoveTune.CheckValue("part.mk3.Rarity", 0f));
        }

        [Test]
        public void NoPriceOrEconomyFunction_TakesAPartsTune_AndATuneLeavesEveryPriceAlone()
        {
            var core = typeof(Parts).Assembly;
            foreach (var type in core.GetTypes())
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (type == typeof(PartsTune) || type == typeof(MechStats) || type == typeof(Loadout)) continue;   // the tune itself and the one stat derivation
                    Assert.IsFalse(m.GetParameters().Any(p => p.ParameterType == typeof(PartsTune)), type.Name + "." + m.Name + " must not read a PartsTune");
                }
            var before = Parts.All.Select(p => (Parts.Price(p, RulesProfile.Default), Parts.SellPrice(p, 2, 0.3f, RulesProfile.Default), Parts.RepairPrice(p, 0.5f, RulesProfile.Default), Parts.UpgradePrice(p, 1, RulesProfile.Default))).ToArray();
            var t = HlMoveTune.Default.With(_ => { });
            foreach (var p in Parts.All) for (int i = 0; i < PartsTune.FieldCount; i++) t.Parts.Set(p.Id, (PartField)i, PartsTune.RangeOf((PartField)i).SliderMax);
            var r = new Raid(HlTune.Seed, 1, waves: false, loadouts: new[] { With("mk3", "slag") }, move: t);
            var after = Parts.All.Select(p => (Parts.Price(p, RulesProfile.Default), Parts.SellPrice(p, 2, 0.3f, RulesProfile.Default), Parts.RepairPrice(p, 0.5f, RulesProfile.Default), Parts.UpgradePrice(p, 1, RulesProfile.Default))).ToArray();
            CollectionAssert.AreEqual(before, after);
            Assert.AreEqual(30f, Parts.Get("mk3").Power); Assert.AreEqual(120, Parts.Get("mk3").Cost);
            Assert.Greater(r.Mechs[0].Stats.Power, 130f, "the raid did take the tune");
        }
    }
}
