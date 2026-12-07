using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D230 (the Ops Orbit city map) and the slice-A ground for GDD-D232 (co-op votes): CityMapState, the map's engine-free state. The rows
    // and words come from the real op table and OpProgress (op 1: Liberation, ?, Uplink, GDD-D210). One rule per test.
    public class CityMapStateTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        [TearDown] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static CityMapState Map(Campaign c, bool opening = false) { var m = new CityMapState { Progress = c.Progress, Opening = opening }; m.Open(); return m; }
        static RaidResult Out(Campaign c) { var op = c.CurrentOp; return new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] }; }

        [Test] public void Op1_Rows_AreFirstLightStopUplink_FromTheOpTable()
        {
            var rows = Map(Fresh()).Rows(Ops.FirstLight);
            Assert.AreEqual(3, rows.Length);
            Assert.AreEqual(StepKind.FirstLight, rows[0].Kind); Assert.IsTrue(rows[1].Unknown); Assert.IsTrue(rows[2].Uplink);
        }

        [Test] public void Op1_Rows_MarkDoneCurrentAhead_FromARealOpProgress()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); Assert.IsNull(c.CompleteRaid(Out(c)));   // the Liberation won: the stop is next
            var rows = Map(c).Rows(Ops.FirstLight);
            Assert.AreEqual(StepMark.Done, rows[0].Mark); Assert.AreEqual(StepMark.Current, rows[1].Mark); Assert.AreEqual(StepMark.Ahead, rows[2].Mark);
        }

        [Test] public void Op2_HasFiveRows()
        {
            var c = Fresh(); c.Progress.Take(1);
            Assert.AreEqual(5, Map(c).Rows(2).Length);
        }

        [Test] public void TheDeployTarget_IsTheCurrentStep_WhateverIsViewed()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); Assert.IsNull(c.CompleteRaid(Out(c))); Assert.IsNull(c.LeaveRestStop());
            var m = Map(c); Assert.IsTrue(m.Apply(MapIntent.Dive));
            Assert.AreEqual(2, m.Viewed, "the dive opens on the current step");
            Assert.IsTrue(m.Apply(MapIntent.View, 0));
            Assert.AreEqual(2, m.DeployStep(Ops.FirstLight)); Assert.AreEqual("DEPLOY · STEP 3", m.DeployLabel(Ops.FirstLight));
        }

        [Test] public void AStopNext_ReadsRestStop_AndIsNotADeploy()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); Assert.IsNull(c.CompleteRaid(Out(c)));
            var m = Map(c); m.Apply(MapIntent.Dive);
            Assert.AreEqual(CityMapState.StopLabel, m.DeployLabel(Ops.FirstLight)); Assert.IsTrue(m.DeployIsStop(Ops.FirstLight));
            Assert.IsFalse(m.Apply(MapIntent.Deploy), "the view opens the stop; no rush"); Assert.AreEqual(MapPhase.District, m.Phase);
        }

        [Test] public void ALockedDistrict_NeverDives()
        {
            var m = Map(Fresh());
            Assert.IsTrue(m.Apply(MapIntent.Pick, 3), "a locked district can be picked to read its card (kr0 report 29ed79b3)"); Assert.IsFalse(m.CanDive(3)); Assert.AreEqual("LOCKED", m.OrbitLabel(3));
            Assert.IsFalse(m.Apply(MapIntent.Dive), "op 3 is locked"); Assert.AreEqual(MapPhase.Orbit, m.Phase);
        }

        [Test] public void AComingSoonDistrict_NeverDives()
        {
            var c = Fresh(); c.Progress.Take(1); c.Progress.Take(2);   // op 3 open, its district not built
            var m = Map(c);
            Assert.AreEqual(3, m.District, "the map opens on it, to read its card");
            Assert.AreEqual(CityMapState.ComingSoonLabel, m.OrbitLabel(3)); Assert.IsFalse(m.Apply(MapIntent.Dive)); Assert.AreEqual(MapPhase.Orbit, m.Phase);
        }

        [Test] public void AViewlessOp_IsComingSoon_ByThePlayableGate()
        {
            var c = Fresh(); c.Progress.Take(1);
            var m = new CityMapState { Progress = c.Progress, Playable = id => id != 2 }; m.Open();
            Assert.IsTrue(m.ComingSoon(2)); Assert.IsFalse(m.CanDive(2)); Assert.AreEqual(CityMapState.ComingSoonLabel, m.DeployLabel(2)); Assert.IsFalse(m.DeployEnabled(2));
        }

        [Test] public void TheOpening_AllowsOnlyTheGarage()
        {
            var m = Map(Fresh(), opening: true);
            Assert.AreEqual(CityMapState.Garage, m.District); Assert.AreEqual(CityMapState.GarageLabel, m.OrbitLabel(CityMapState.Garage));
            for (int id = 1; id <= Ops.Count; id++) { Assert.AreEqual(DistrictState.Locked, m.State(id)); Assert.IsFalse(m.Apply(MapIntent.Pick, id), "op " + id); }
            Assert.IsFalse(m.Apply(MapIntent.Dive), "the garage is a button, not a dive");
        }

        [Test] public void ATakenOp_ReadsSweep_WithEveryStepDone()
        {
            var c = Fresh(); c.Progress.Take(1);
            var m = Map(c);
            Assert.AreEqual("SWEEP", m.DeployLabel(1)); Assert.IsTrue(m.DeployEnabled(1));
            foreach (var r in m.Rows(1)) Assert.AreEqual(StepMark.Done, r.Mark);
        }

        [Test] public void AFreshOp_ReadsStart_AndAnotherOpInProgressBlocksIt()
        {
            var c = Fresh(); c.Progress.Take(1);
            var m = Map(c);
            Assert.AreEqual("START", m.DeployLabel(2));
            Assert.IsNull(c.StartOp(1, 7));   // a Sweep of op 1 in progress
            Assert.AreEqual("OP 1 IN PROGRESS", m.DeployLabel(2)); Assert.IsFalse(m.DeployEnabled(2));
        }

        [Test] public void LeaveOp_BringsTheMapBackToStep1()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); Assert.IsNull(c.CompleteRaid(Out(c))); Assert.IsNull(c.LeaveRestStop());
            var m = Map(c); m.Apply(MapIntent.Dive); Assert.AreEqual(2, m.Viewed);
            Assert.IsNull(c.LeaveOp()); Assert.IsTrue(m.Apply(MapIntent.Left));
            Assert.AreEqual(0, m.Viewed); Assert.AreEqual("START", m.DeployLabel(1)); Assert.AreEqual(StepMark.Current, m.Rows(1)[0].Mark);
        }

        [Test] public void Deploy_MovesToDeploying_AndCancelComesBack()
        {
            var m = Map(Fresh()); m.Apply(MapIntent.Dive);
            Assert.IsTrue(m.Apply(MapIntent.Deploy)); Assert.AreEqual(MapPhase.Deploying, m.Phase);
            Assert.IsFalse(m.Apply(MapIntent.View, 1), "no step change mid-rush");
            Assert.IsTrue(m.Apply(MapIntent.Cancel)); Assert.AreEqual(MapPhase.District, m.Phase);
        }

        [Test] public void Votes_ClearOnAPickADiveOrOrbit_NotOnAView()
        {
            var c = Fresh(); c.Progress.Take(1);
            var m = Map(c); m.Apply(MapIntent.Dive);
            m.SetReady(0, true); m.SetReady(1, true);
            Assert.IsTrue(m.Apply(MapIntent.View, 1)); Assert.AreEqual(3, m.Ready, "viewing a step keeps the votes");
            Assert.IsTrue(m.Apply(MapIntent.Orbit)); Assert.AreEqual(0, m.Ready, "orbit clears them");
            m.SetReady(1, true); Assert.IsTrue(m.Apply(MapIntent.Pick, 1)); Assert.AreEqual(0, m.Ready, "another district clears them");
        }

        static CityMapState InDistrict() { var m = Map(Fresh()); Assert.IsTrue(m.Apply(MapIntent.Dive)); return m; }

        [Test] public void AVote_CountsOnlyInTheDistrict()
        {
            var m = Map(Fresh());
            Assert.IsFalse(m.Vote(1, true), "in orbit nothing is on screen to deploy");
            Assert.IsTrue(m.Apply(MapIntent.Dive)); Assert.IsTrue(m.Vote(1, true)); Assert.IsTrue(m.IsReady(1));
            Assert.IsTrue(m.Vote(1, false), "a vote comes back off"); Assert.IsFalse(m.IsReady(1));
        }

        [Test] public void Deploy_NeedsEveryConnectedPilot()
        {
            var m = InDistrict(); byte both = 0b11;
            m.Vote(0, true); Assert.IsFalse(m.AllReady(both)); Assert.AreEqual(1, m.ReadyCount(both));
            m.Vote(1, true); Assert.IsTrue(m.AllReady(both));
            Assert.IsFalse(m.AllReady(0), "an empty room never deploys");
            Assert.IsTrue(m.AllReady(0b01), "a pilot alone in the room still deploys with its own vote");
        }

        [Test] public void IntentsFromAnySlot_LastWins_AndAPickClearsTheVotes()
        {
            var m = InDistrict(); m.Vote(0, true); m.Vote(1, true);
            Assert.IsTrue(m.Apply(MapIntent.View, 2)); Assert.AreEqual(0b11, m.Ready, "viewing a step keeps the votes");
            Assert.IsTrue(m.Apply(MapIntent.View, 1)); Assert.AreEqual(1, m.Viewed, "the later view wins");
            Assert.IsTrue(m.Apply(MapIntent.Orbit)); Assert.AreEqual(0, m.Ready, "backing out clears them");
        }

        [Test] public void TheDeployWords_SayWhoIsReady_AndWhoWeWaitOn()
        {
            var m = InDistrict(); byte both = 0b11; string Who(int s) => s == 0 ? "ANA" : "BO";
            Assert.AreEqual("DEPLOY · 0/2 READY", m.CoopDeployLabel(both, 0, Who));
            m.Vote(1, true); Assert.AreEqual("DEPLOY · 1/2 READY", m.CoopDeployLabel(both, 0, Who));
            Assert.AreEqual("WAITING ON ANA", m.CoopDeployLabel(both, 1, Who));
            m.Vote(0, true); Assert.AreEqual("DROPPING IN", m.CoopDeployLabel(both, 0, Who));
        }

        [Test] public void APilotInTheGarage_LosesItsVote()
        {
            var m = InDistrict(); m.Vote(1, true);
            Assert.IsTrue(m.SetInGarage(1, true)); Assert.IsFalse(m.IsReady(1)); Assert.IsTrue(m.IsInGarage(1));
            Assert.IsFalse(m.AllReady(0b11));
            Assert.IsTrue(m.SetInGarage(1, false)); Assert.IsFalse(m.SetInGarage(1, false), "no change, no seq");
        }

        [Test] public void ALateJoinersSnapshot_CarriesTheVotesAndTheGarage()
        {
            var m = InDistrict(); m.Apply(MapIntent.View, 2); m.Vote(0, true); m.SetInGarage(1, true);
            var late = new CityMapState(); Assert.IsNull(late.Decode(m.Encode()));
            Assert.AreEqual(MapPhase.District, late.Phase); Assert.AreEqual(2, late.Viewed); Assert.IsTrue(late.IsReady(0)); Assert.IsTrue(late.IsInGarage(1)); Assert.AreEqual(m.Seq, late.Seq);
        }

        [Test] public void TheRoom_StartsWhenEveryoneVoted_AndCancelsWhenTheCountdownStops()
        {
            var m = InDistrict(); byte both = 0b11;
            m.Vote(0, true); Assert.AreEqual(RoomDeploy.Wait, m.RoomCall(both, false, true), "one vote of two");
            m.Vote(1, true); Assert.AreEqual(RoomDeploy.Wait, m.RoomCall(both, false, false), "the host cannot deploy this district");
            Assert.AreEqual(RoomDeploy.Start, m.RoomCall(both, false, true));
            Assert.IsTrue(m.CoopDeploy()); Assert.AreEqual(MapPhase.Deploying, m.Phase);
            Assert.AreEqual(RoomDeploy.Wait, m.RoomCall(both, true, true), "the countdown runs");
            Assert.AreEqual(RoomDeploy.Cancel, m.RoomCall(both, false, true), "an un-ready stopped it");
            Assert.IsTrue(m.Apply(MapIntent.Cancel)); Assert.AreEqual(MapPhase.District, m.Phase);
        }

        // ---- the room view (co-op, fix pass M2, S3)

        static Campaign AtTheStop() { var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); Assert.IsNull(c.CompleteRaid(Out(c))); return c; }

        [Test] public void AGuest_ReadsTheRoomsRowsAndStates_NotItsOwn()
        {
            var host = Map(AtTheStop()); host.FillRoom(Ops.FirstLight, 2);   // the room plays the Uplink (the ? is skipped in co-op)
            var guest = new CityMapState { Progress = Fresh().Progress, Opening = true, UseRoom = true };
            Assert.IsNull(guest.Decode(host.Encode()));
            Assert.AreEqual(DistrictState.Open, guest.State(Ops.FirstLight), "the host's state, even in the guest's opening");
            var rows = guest.Rows(Ops.FirstLight);
            Assert.AreEqual(StepMark.Done, rows[0].Mark); Assert.AreEqual(StepMark.Current, rows[2].Mark, "the step the room plays");
            Assert.AreEqual(2, guest.DeployStep(Ops.FirstLight));
        }

        [Test] public void AStopNext_IsSkippedInTheRoom_AndSaysSo()
        {
            var m = Map(AtTheStop()); m.FillRoom(Ops.FirstLight, 2); m.UseRoom = true;
            Assert.IsTrue(m.Skipped(Ops.FirstLight, 1)); Assert.IsFalse(m.Skipped(Ops.FirstLight, 2));
            Assert.IsFalse(m.DeployIsStop(Ops.FirstLight), "a room never deploys into a ?");
            Assert.AreEqual("DEPLOY · STEP 3", m.DeployLabel(Ops.FirstLight));
        }

        [Test] public void TheRoomsDeployGate_IsTheHosts()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321));
            var host = Map(c); host.District = 2; host.FillRoom(Ops.FirstLight, 0);
            Assert.AreEqual(DeployBlock.Locked, host.RoomBlock);
            var guest = new CityMapState { UseRoom = true }; Assert.IsNull(guest.Decode(host.Encode()));
            Assert.IsFalse(guest.DeployEnabled(2)); Assert.AreEqual("LOCKED", guest.DeployLabel(2));
            host.District = Ops.FirstLight; Assert.IsTrue(host.FillRoom(Ops.FirstLight, 0), "a new gate is news"); Assert.IsNull(guest.Decode(host.Encode()));
            Assert.IsTrue(guest.DeployEnabled(Ops.FirstLight));
        }

        [Test] public void AConnectedChange_ClearsEveryVote()
        {
            var m = InDistrict(); m.SetConnected(0b11); m.Vote(0, true); m.Vote(1, true);
            Assert.IsFalse(m.SetConnected(0b11), "no change");
            Assert.IsTrue(m.SetConnected(0b01), "the guest left"); Assert.AreEqual(0, m.Ready);
            Assert.AreEqual(RoomDeploy.Wait, m.RoomCall(0b01, false, true), "the host alone never drops on the old votes");
        }

        [Test] public void EncodeDecode_RoundTrips()
        {
            var c = Fresh(); c.Progress.Take(1);
            var m = Map(c); m.Apply(MapIntent.Pick, 2); m.Apply(MapIntent.Dive); m.Apply(MapIntent.View, 3); m.SetReady(1, true); m.InGarage = 0b10;
            var back = new CityMapState();
            Assert.IsNull(back.Decode(m.Encode()));
            Assert.AreEqual(m.Seq, back.Seq); Assert.AreEqual(MapPhase.District, back.Phase); Assert.AreEqual(2, back.District); Assert.AreEqual(3, back.Viewed);
            Assert.AreEqual(m.Ready, back.Ready); Assert.AreEqual(0b10, back.InGarage);
        }

        [Test] public void Decode_RefusesAStepPastTheRoute()
        {
            var b = new CityMapState().Encode(); b[3] = 1; b[4] = 3;   // op 1 has 3 steps
            var m = new CityMapState(); Assert.IsNotNull(m.Decode(b)); Assert.AreEqual(0, m.District, "nothing changed");
        }
    }
}
