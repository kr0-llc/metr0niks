using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Convoy fun rounds 1 and 1b, the juicer's views (plan design/plans/2026-11-23-convoy-fun-rounds.md, Views): the clock's pops and states, the
    // card hold, the pickup, clamp and gate pointers, the fork gone, checkpoint 2's chip, the level dressing, the race radio and its queue, the
    // cues. One rule a test. Views only: the tests set raid fields by hand or feed events; the sim is never stepped for a rule.
    public class HardlightConvoyRaceFeelTests
    {
        readonly List<GameObject> made = new List<GameObject>();
        [TearDown] public void TearDown() { foreach (var g in made) if (g != null) Object.DestroyImmediate(g); made.Clear(); }

        static Raid Make(int players = 1) => new Raid(RaidSpec.Convoy(2), 4, players, true, 4);

        ConvoyView NewView(Raid r)
        {
            var go = new GameObject("race view test"); made.Add(go);
            var v = go.AddComponent<ConvoyView>(); v.Init(null, null); v.Bind(r); return v;
        }

        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0f, float x = 0f) => new HlEvent { Type = t, A = a, B = b, V = v, X = x };

        // ---- the clock

        [Test] public void AddPop_ReadsTheAddInMinutes()
        {
            Assert.AreEqual("+1:30", ConvoyRaceText.AddPop(90));
            Assert.AreEqual("+2:30", ConvoyRaceText.AddPop(150));
            Assert.IsNull(ConvoyRaceText.AddPop(0), "the cap took it all: no add pop");
        }

        [Test] public void MaxPop_ReadsTheTimeLostToTheCap()
        {
            Assert.AreEqual("MAX -0:22", ConvoyRaceText.MaxPop(22f));
            Assert.IsNull(ConvoyRaceText.MaxPop(0.2f), "nothing lost: no MAX pop");
        }

        [Test] public void RaceAdd_PopsByTheClock_WithMaxForACappedAdd()
        {
            var hud = MissionHud.Create(null); made.Add(hud.gameObject);
            hud.OnSim(Ev(HlEv.RaceAdd, 68, 0, 22f), null);
            Assert.AreEqual("+1:08", hud.Race.AddShown);
            Assert.AreEqual("MAX -0:22", hud.Race.MaxShown);
        }

        [Test] public void Clock_ReadsStandbyBeforeTheDepot_AndDeliveredAfter()
        {
            Assert.AreEqual(ConvoyRaceText.Standby, ConvoyRaceText.Clock(ConvoyRaceText.Mode(false, false, false), 180f));
            Assert.AreEqual(ConvoyRaceText.Delivered, ConvoyRaceText.Clock(ConvoyRaceText.Mode(true, false, true), 42f));
            Assert.AreEqual("2:05", ConvoyRaceText.Clock(ConvoyRaceText.Mode(true, false, false), 124.3f));
        }

        [Test] public void Clock_PulsesAtThirty_SteadyUnderReducedEffects()
        {
            Assert.IsTrue(ConvoyRaceText.PulseDue(ConvoyRaceText.ClockMode.Running, 29f));
            Assert.IsFalse(ConvoyRaceText.PulseDue(ConvoyRaceText.ClockMode.Running, 31f));
            Assert.AreEqual(1f, ConvoyRaceText.PulseScaleAt(0.125f, true, true), "reduced effects: no pulse");
            Assert.Greater(ConvoyRaceText.PulseScaleAt(0.125f, true, false), 1f);
        }

        // ---- the cards hold

        [Test] public void Cards_HoldWhileAClamperCarries()
        {
            var r = Make(); r.ClamperId = 77;
            Assert.IsTrue(ConvoyRaceText.CardsHold(r));
        }

        [Test] public void Cards_HoldWhileAStopIsWorked_NotBetweenStops()
        {
            var r = Make(); r.DevConvoyTo(1);
            Assert.IsTrue(ConvoyRaceText.CardsHold(r), "the weigh-gate is being worked");
            r.DevConvoyLeave(); r.Truck.Rolling = true;
            Assert.IsFalse(ConvoyRaceText.CardsHold(r), "rolling between stops: the card may show");
        }

        [Test] public void Cards_DoNotHoldAfterTheDelivery()
        {
            var r = Make(); r.ClampOn = true; r.Delivered = true;
            Assert.IsFalse(ConvoyRaceText.CardsHold(r));
        }

        // ---- the pointers and chips

        [Test] public void PickupPointer_ReadsSecondsAndMetres()
            => Assert.AreEqual("PICKUP 24s · 40 M", ConvoyRaceText.Pickup(23.2f, 40.4f));

        [Test] public void ClampPointer_OnlyPastChevronRange()
        {
            Assert.IsTrue(ConvoyRaceText.ChevronDue(119f));
            Assert.IsFalse(ConvoyRaceText.ChevronDue(121f));
            Assert.AreEqual("CLAMP · 140 M", ConvoyRaceText.Clamp(140.2f));
        }

        [Test] public void GateArrow_SideFromTheLandingX()
        {
            Assert.AreEqual(0, ConvoyRaceText.GateOf(507.9f), "west of the bay");
            Assert.AreEqual(1, ConvoyRaceText.GateOf(556f), "east wall and past");
            Assert.AreEqual(-1, ConvoyRaceText.GateOf(530f), "inside the bay");
        }

        [Test] public void GateArrow_NamesTheBusierGate_ElseTheNextSurge()
        {
            Assert.AreEqual(1, ConvoyRaceText.GateCall(1, 3, 0));
            Assert.AreEqual(0, ConvoyRaceText.GateCall(0, 0, 0), "a tie goes to the sim's next gate");
            Assert.AreEqual("EAST GATE · 3", ConvoyRaceText.Gate(1, 3));
            Assert.AreEqual("WEST GATE · NEXT", ConvoyRaceText.Gate(0, 0));
        }

        [Test] public void GateArrow_CountsEnemiesOutsideThatGate()
        {
            var r = Make(); r.Enemies.Clear();
            var g = r.Level.Foundry.DockGates[0];
            r.Enemies.Add(new Enemy { Id = 9001, Kind = EnemyKind.Walker, X = g.X0 - 20f, Z = (g.Z0 + g.Z1) * 0.5f });
            Assert.AreEqual(1, ConvoyRaceText.GateCount(r, 0));
            Assert.AreEqual(0, ConvoyRaceText.GateCount(r, 1));
        }

        [Test] public void BackChip_ReadsTheMetresToTheTruck()
            => Assert.AreEqual("GET BACK TO THE TRUCK · 34 M", ConvoyRaceText.BackChip(33.6f));

        [Test] public void BailCard_SaysBailWithoutAPartnerWhoDropped()
            => StringAssert.Contains(ConvoyRaceText.PartnerDropped, MissionHudText.BailCard(true, 20f, 1, 1, true));

        [Test] public void Lobby_NamesTheRoomsConvoy()
            => Assert.AreEqual("OP 2 · FOUNDRY BELT · CONVOY", LobbyScreen.MissionLine(2, (byte)StepKind.Convoy));

        // ---- the fork is gone (GDD-D181)

        [Test] public void NoStopShowsAForkChip()
        {
            foreach (StopKind k in System.Enum.GetValues(typeof(StopKind)))
            {
                StringAssert.DoesNotContain("LANE", MissionHudText.ForKind(k), k.ToString());
                StringAssert.DoesNotContain("A OR B", MissionHudText.ForKind(k), k.ToString());
            }
        }

        [Test] public void NoStopShowsMoreThanOneRing()
        {
            var r = Make(); var v = NewView(r);
            for (int i = 0; i < r.Level.Mission.Stops.Length; i++) Assert.LessOrEqual(v.StopRings(i).Length, 1, "stop " + i + " (" + r.Level.Mission.Stops[i].Kind + ")");
        }

        [Test] public void CheckpointTwo_ChipText()
            => Assert.AreEqual("HOLD THE CHECKPOINT · 2 OF 3", MissionHudText.Chip(false, 1, StopKind.Checkpoint, false));

        // ---- the world pieces

        [Test] public void BailRing_FillsWithTheHold()
        {
            var r = Make(); var v = NewView(r);
            r.BailLit = true; r.BailT = 20f; r.BailX = r.Truck.X + 20f; r.BailY = r.Truck.Y; r.BailZ = r.Truck.Z; r.BailHoldT = r.Tune.BailHold * 0.5f;
            v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.BailRingShown);
            Assert.AreEqual(0.5f, v.BailFill, 0.01f);
        }

        [Test] public void BoltRing_FillsOverTheBoltTime()
        {
            var r = Make(); var v = NewView(r);
            var c = new Enemy { Id = 4242, Kind = EnemyKind.Walker, X = r.Truck.X + 4f, Y = r.Truck.Y, Z = r.Truck.Z, H = 4f };
            r.Enemies.Add(c); r.ClamperId = c.Id; r.ClampBoltT = 1.5f;
            v.OnSim(Ev(HlEv.ClampTell, c.Id, 0, 3f), r);
            v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.BoltRingShown); Assert.IsTrue(v.ClampPropShown, "the clamp rides the clamper's back");
            Assert.AreEqual(0.5f, v.BoltFill, 0.01f);
        }

        [Test] public void EveryConvoyLevelBlock_HasAProp()
        {
            var r = Make(); var v = NewView(r);
            var d = v.Dressing; Assert.IsNotNull(d);
            Assert.AreEqual(r.Level.Foundry.ConvoyBoxes.Count, d.PropCount);
            Assert.Greater(d.PropCount, 0);
            for (int i = 0; i < d.PropCount; i++) Assert.AreNotEqual(ConvoyLevelDressing.PropKind.None, d.Prop(i), "block " + i);
        }

        [Test] public void DockGateBeacons_LightWithTheLastLoad()
        {
            var r = Make(); var v = NewView(r);
            Assert.AreEqual(2, v.Dressing.GateBeacons);
            v.Tick(1f / 60f, r, 0); Assert.IsFalse(v.Dressing.GateBeaconsLit);
            r.LastLoadOn = true; v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.Dressing.GateBeaconsLit);
        }

        // ---- the race radio

        [Test] public void Radio_HasALinePerBeat_AtMostEightWords_NoApostrophe()
        {
            var w = RaceWords.Load();
            foreach (RaceBeat b in System.Enum.GetValues(typeof(RaceBeat)))
            {
                if (b == RaceBeat.None) continue;
                Assert.IsTrue(w.Has(b), b + " has words");
                for (int i = 0; i < w.Count(b); i++)
                {
                    var s = w.Variant(b, i);
                    Assert.LessOrEqual(s.Split(' ').Length, 8, s);
                    StringAssert.DoesNotContain("'", s, "the HUD letter font has no apostrophe");
                    StringAssert.DoesNotContain("fork", s.ToLowerInvariant(), "GDD-D181: no fork");
                    StringAssert.DoesNotContain("BOSS", s.ToUpperInvariant(), "never BOSS in player text");
                }
            }
            Assert.IsTrue(w.Proposed, "the lines stay proposed until kr0 accepts them");
            Assert.IsEmpty(w.Unknown);
        }

        [Test] public void Radio_DaoBailLine_NamesCheckpointTwoNotTheFork()
            => Assert.AreEqual("Checkpoint is clear. Bail for half, or push.", RaceLines.For(RaceBeat.BailLit)[0]);

        [Test] public void Radio_SaysTheClockStart_WhenTheRaceRolls()
        {
            var r = Make(); var radio = new RaceRadio(); r.RaceOn = true; r.CurStop = -1;
            bool said = false;
            for (int i = 0; i < 200 && !said; i++) said = radio.Tick(0.05f, r, null) == RaceBeat.ClockStart;
            Assert.IsTrue(said);
        }

        [Test] public void Radio_SaysTheBailLine_WhenThePickupLights()
        {
            var r = Make(); var radio = new RaceRadio(); r.CurStop = -1;
            radio.OnSim(Ev(HlEv.BailLit), r);
            Assert.AreEqual(RaceBeat.BailLit, radio.Tick(0.05f, r, null));
        }

        [Test] public void Radio_CallsTheGateASurgeLandsAt()
        {
            var r = Make(); var radio = new RaceRadio(); r.CurStop = -1; r.LastLoadOn = true;
            radio.OnSim(Ev(HlEv.EnemySpawn, 1, (int)EnemyKind.Walker, 0f, 600f), r);
            Assert.AreEqual(RaceBeat.DockGateEast, radio.Queue.Peek(0));
        }

        [Test] public void RaceQueue_DaoGoesFirst()
        {
            var q = new RaceQueue(); q.Push(RaceBeat.ClampBolted); q.Push(RaceBeat.BailLit);
            Assert.AreEqual(RaceBeat.BailLit, q.Step(0f, true));
        }

        [Test] public void RaceQueue_DropsANonDaoLineAfterFourSeconds_KeepsDao()
        {
            var q = new RaceQueue(); q.Push(RaceBeat.ClampBolted); q.Push(RaceBeat.Dock);
            Assert.AreEqual(RaceBeat.None, q.Step(4.5f, false), "the card is busy");
            Assert.AreEqual(1, q.Count, "Dz33's clamp line went stale; Dao's dock line waits");
            Assert.AreEqual(RaceBeat.Dock, q.Peek(0));
        }

        [Test] public void RaceQueue_OneLineEveryThreeSeconds()
        {
            var q = new RaceQueue(); q.Push(RaceBeat.Dock); q.Push(RaceBeat.LastLoad);
            Assert.AreEqual(RaceBeat.Dock, q.Step(0f, true));
            Assert.AreEqual(RaceBeat.None, q.Step(1f, true));
            Assert.AreEqual(RaceBeat.LastLoad, q.Step(2.1f, true));
        }

        [Test] public void CommsCard_WaitsForABeat_BeforeARaceLine()
        {
            var go = new GameObject("comms test", typeof(RectTransform)); made.Add(go);
            var card = CommsCard.Build(go.transform, null, null);
            var r = Make(); card.Tick(r, r.Mechs[0], 0.01f, true);   // the Convoy's opening beat is up
            Assert.IsFalse(card.CanSay);
            Assert.IsFalse(card.Say(KrewSpeaker.Dz33, "Thirty left. Find a stop."));
        }

        [Test] public void CommsCard_ShowsARaceLine_WithItsSpeaker()
        {
            var go = new GameObject("comms test", typeof(RectTransform)); made.Add(go);
            var card = CommsCard.Build(go.transform, null, null);
            var r = new Raid(4); card.Tick(r, r.Mechs[0], 0.01f, true);   // a plain raid: no Convoy opening beat holds the card
            Assert.IsTrue(card.Queue.Free);
            Assert.IsTrue(card.Say(KrewSpeaker.Dao, "Dock is ahead. Nearly paid."));
            card.Tick(r, r.Mechs[0], 0.5f, true);
            Assert.IsTrue(card.Visible);
            Assert.AreEqual(KrewSpeaker.Dao, card.Speaker);
            Assert.AreEqual("Dock is ahead. Nearly paid.", card.LineShown);
        }

        [Test] public void TruckStalled_QuietWhileThePickupIsLit()
        {
            var r = Make(); r.Truck.Arc = 50f; r.Truck.Rolling = false; r.Truck.Why = 0; r.CurStop = -1;
            foreach (var m in r.Mechs) { m.X = r.Truck.X + 80f; m.Z = r.Truck.Z; }
            Assert.IsTrue(CommsPicker.TruckStalled(r), "control: far and stalled");
            r.BailLit = true;
            Assert.IsFalse(CommsPicker.TruckStalled(r));
        }

        // ---- the cues

        [Test] public void Cues_EachRaceEventHasItsSound()
        {
            Assert.AreEqual(RaceCues.AddTick.Sound, RaceCues.For(Ev(HlEv.RaceAdd, 90)).Sound);
            Assert.AreEqual(RaceCues.MaxThud.Sound, RaceCues.For(Ev(HlEv.RaceAdd, 0, 0, 30f)).Sound, "all lost to the cap: the thud alone");
            Assert.AreEqual(RaceCues.MaxThud.Sound, RaceCues.Second(Ev(HlEv.RaceAdd, 60, 0, 30f)).Sound, "a part loss: the thud under the tick");
            Assert.AreEqual(RaceCues.BoltRatchet.Sound, RaceCues.For(Ev(HlEv.ClampTell, 1, 0, 3f)).Sound);
            Assert.AreEqual(Sfx.None, RaceCues.For(Ev(HlEv.ClampTell, 1, 1)).Sound, "a broken bolt is silent");
            Assert.AreEqual(RaceCues.OvertimeAlarm.Sound, RaceCues.For(Ev(HlEv.Overtime, 1)).Sound);
            Assert.AreEqual(Sfx.None, RaceCues.For(Ev(HlEv.Overtime, 0)).Sound);
        }
    }
}
