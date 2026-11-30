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

        // retired: PickupPointer_ReadsSecondsAndMetres (GDD-D182, kr0 2026-11-23: "remove the bail mechanic its bad")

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

        // retired: BailCard_SaysBailWithoutAPartnerWhoDropped (GDD-D182, kr0 2026-11-23: "remove the bail mechanic its bad")

        [Test] public void Lobby_NamesTheRoomsConvoy()
            => Assert.AreEqual("OP 2 · FOUNDRY BELT · CONVOY", LobbyScreen.MissionLine(2, (byte)StepKind.Convoy));

        // ---- the fork is gone (GDD-D183)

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

        // retired: BailRing_FillsWithTheHold (GDD-D182, kr0 2026-11-23: "remove the bail mechanic its bad")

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

        [Test] public void Radio_EachHazardKind_CallsAFittingBeat()   // playtest U4: the crane sweep said "Hot floor"
        {
            Assert.AreEqual(RaceBeat.HazardPour, RaceLines.FireBeat(HazardKind.Pour), "a pour: the floor");
            Assert.AreEqual(RaceBeat.HazardSwing, RaceLines.FireBeat(HazardKind.Sweep), "a sweep: the arm");
            Assert.AreEqual(RaceBeat.HazardCrush, RaceLines.FireBeat(HazardKind.Drop), "a drop: what it landed on");
            var w = RaceWords.Load();
            for (int i = 0; i < w.Count(RaceBeat.HazardSwing); i++) StringAssert.DoesNotContain("floor", w.Variant(RaceBeat.HazardSwing, i).ToLowerInvariant());
        }

        // kr0 2026-11-30 ("so short they don't really read well ... reduce number"): five slots speak, one full sentence each, no variant pool
        [Test] public void Radio_EachSpeakingBeat_HasOneClearSentence()
        {
            var w = RaceWords.Load();
            CollectionAssert.AreEquivalent(new[] { RaceBeat.ClockStart, RaceBeat.Left30, RaceBeat.ClampBolted, RaceBeat.StopClear, RaceBeat.Impounded }, RaceLines.Speaking);
            foreach (var b in RaceLines.Speaking)
            {
                Assert.IsTrue(w.Has(b), b + " has words"); Assert.AreEqual(1, w.Count(b), b + ": one line, no variants");
                var s = w.Variant(b, 0);
                Assert.GreaterOrEqual(s.Split(' ').Length, 10, s + ": says what happened and what to do"); Assert.IsTrue(s.EndsWith("."), s);
                StringAssert.DoesNotContain("BOSS", s.ToUpperInvariant(), "never BOSS in player text");
            }
            Assert.IsTrue(w.Proposed, "the lines stay proposed until kr0 accepts them");
            Assert.IsEmpty(w.Unknown);
        }

        // kr0 2026-11-30: every other race beat is silent (the HUD's clock, clamp bar, tells and markers carry them)
        [Test] public void Radio_TheCutBeats_HaveNoWords()
        {
            var w = RaceWords.Load();
            foreach (RaceBeat b in System.Enum.GetValues(typeof(RaceBeat)))
                if (b != RaceBeat.None && !RaceLines.Speaks(b)) Assert.IsFalse(w.Has(b), b + " is cut");
        }

        // the ClockStart line names the clock's real start: MissionTune.RaceStart, 180 s
        [Test] public void Radio_TheClockStartLine_MatchesTheClock()
        {
            Assert.AreEqual(180f, new MissionTune().RaceStart, "three minutes");
            StringAssert.Contains("three minutes", RaceWords.Load().Variant(RaceBeat.ClockStart, 0));
        }

        // the impound (HlEv.Impounded, a view-side read: the sim already emits it) is Dao's line, and it goes up past the queue's gap
        [Test] public void Radio_TheImpound_IsDaosLine_AndSkipsTheGap()
        {
            Assert.AreEqual(RaceBeat.Impounded, new RacePicker().Note(Ev(HlEv.Impounded), null));
            Assert.AreEqual(KrewSpeaker.Dao, RaceWords.Load().Speaker(RaceBeat.Impounded));
            var q = new RaceQueue(); q.Push(RaceBeat.ClampBolted); Assert.AreEqual(RaceBeat.ClampBolted, q.Step(0f, true));
            q.Push(RaceBeat.Impounded); Assert.AreEqual(RaceBeat.Impounded, q.Step(0.5f, true), "no gap for the impound");
        }

        // retired: Radio_DaoBailLine_NamesCheckpointTwoNotTheFork (GDD-D182, kr0 2026-11-23: "remove the bail mechanic its bad")

        [Test] public void Radio_SaysTheClockStart_WhenTheRaceRolls()
        {
            var r = Make(); var radio = new RaceRadio(); r.RaceOn = true; r.CurStop = -1;
            bool said = false;
            for (int i = 0; i < 200 && !said; i++) said = radio.Tick(0.05f, r, null) == RaceBeat.ClockStart;
            Assert.IsTrue(said);
        }

        // retired: Radio_SaysTheBailLine_WhenThePickupLights (GDD-D182, kr0 2026-11-23: "remove the bail mechanic its bad")

        // kr0 2026-11-30: the dock's gate calls are cut, so a surge landing at a gate queues nothing
        [Test] public void Radio_AGateSurge_QueuesNothing()
        {
            var r = Make(); var radio = new RaceRadio(); r.CurStop = -1; r.LastLoadOn = true;
            radio.OnSim(Ev(HlEv.EnemySpawn, 1, (int)EnemyKind.Walker, 0f, 600f), r);
            Assert.AreEqual(0, radio.Queue.Count);
        }

        [Test] public void RaceQueue_DaoGoesFirst()
        {
            var q = new RaceQueue(); q.Push(RaceBeat.ClampBolted); q.Push(RaceBeat.Dock);
            Assert.AreEqual(RaceBeat.Dock, q.Step(0f, true));
        }

        [Test] public void RaceQueue_DropsANonDaoLineAfterEightSeconds_KeepsDao()
        {
            var q = new RaceQueue(); q.Push(RaceBeat.ClampBolted); q.Push(RaceBeat.Dock);
            Assert.AreEqual(RaceBeat.None, q.Step(7f, false), "the card is busy"); Assert.AreEqual(2, q.Count, "a clamp call outlives one other line");
            Assert.AreEqual(RaceBeat.None, q.Step(1.5f, false));
            Assert.AreEqual(1, q.Count, "Dz33's clamp line went stale; Dao's dock line waits");
            Assert.AreEqual(RaceBeat.Dock, q.Peek(0));
        }

        [Test] public void RaceQueue_OneLineEverySixSeconds()   // kr0 2026-11-30: no spam
        {
            var q = new RaceQueue(); q.Push(RaceBeat.Dock); q.Push(RaceBeat.LastLoad);
            Assert.AreEqual(RaceBeat.Dock, q.Step(0f, true));
            Assert.AreEqual(RaceBeat.None, q.Step(3f, true));
            Assert.AreEqual(RaceBeat.LastLoad, q.Step(3.1f, true));
        }

        // kr0 2026-11-30: two cards never stack: the radio waits until the card has been clear for RaceQueue.Quiet seconds
        [Test] public void Radio_WaitsForAClearCard_BeforeItsNextLine()
        {
            var go = new GameObject("comms test", typeof(RectTransform)); made.Add(go);
            var card = CommsCard.Build(go.transform, null, null);
            var plain = new Raid(4); card.Tick(plain, plain.Mechs[0], 0.01f, true);
            Assert.IsTrue(card.Say(KrewSpeaker.Dz33, "A line already up.")); card.Tick(plain, plain.Mechs[0], 2f, true);
            Assert.IsTrue(card.CanSay, "the comms card itself would let a new race line cut in");
            var r = Make(); var radio = new RaceRadio(); r.RaceOn = true; r.CurStop = -1;
            radio.Queue.Push(RaceBeat.ClampBolted);
            Assert.AreEqual(RaceBeat.None, radio.Tick(0.05f, r, card), "a race line is up: the next one waits");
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

        // retired: TruckStalled_QuietWhileThePickupIsLit (GDD-D182, kr0 2026-11-23: "remove the bail mechanic its bad")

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
