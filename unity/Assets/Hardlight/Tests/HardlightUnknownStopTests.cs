using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // GDD-D153 slice 1: the Unknown stop ("?") in the op flow. Core's draw is StopsTests; these check the Runtime wiring: the step's name,
    // where a solo Drop in lands, the room's op, the op kind byte, and the stop screen titling itself by the drawn type. EditMode, no scene.
    public sealed class HardlightUnknownStopTests
    {
        GameObject root;

        [SetUp] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); }
        [TearDown] public void Drop() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        // op 2 at its first stop (route step 1), seed base 77
        static Campaign AtFirstStop()
        {
            var c = new Campaign(CampaignSave.NewCampaign(11)); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77));
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            c.BeginRaid(OpFlow.RaidSeed(c.Progress.OpSeed, s.Step));
            var res = new RaidResult { Scrap = 30, MaxArmor = RulesProfile.Default.MechArmor, ArmorEnd = 50, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = true };
            Assert.AreEqual(OpAfter.RestStop, OpFlow.Extracted(c, s, res, true, out _), "the stop's screen follows the report");
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); return c;
        }

        HlGame Game(Campaign c) { root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        [Test] public void TheUnknownStep_IsNamedUnknown_OnTheRouteAndInCaps()
        {
            Assert.AreEqual("Unknown", OpFlow.Name(StepKind.Unknown));
            Assert.AreEqual("UNKNOWN", PlayerWords.MissionKindCaps(StepKind.Unknown));
        }

        [Test] public void TheOpKindByte_Renumbered_AndTheProtocolMovedWithIt()
        {
            Assert.AreEqual(0, (int)(byte)StepKind.Uplink); Assert.AreEqual(1, (int)(byte)StepKind.Strike); Assert.AreEqual(2, (int)(byte)StepKind.Convoy);
            Assert.AreEqual(3, (int)(byte)StepKind.Unknown); Assert.AreEqual(4, (int)(byte)StepKind.Hold);
            Assert.AreEqual(28, HlBuild.Protocol);
        }

        [Test] public void ASoloDropIn_AtAnUnknownStop_StandsAtTheStop()
        {
            var c = AtFirstStop();
            Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(c, 77, out var s)); Assert.IsFalse(s.IsOp);
            Assert.IsFalse(OpFlow.Current(c).IsOp, "a stop is no mission to drop into");
        }

        [Test] public void TheRoomsOp_SkipsTheStop_ToTheNextMission()
        {
            var c = AtFirstStop(); var room = OpFlow.RoomOp(c);
            Assert.AreEqual(2, room.OpId); Assert.AreEqual(2, room.Step); Assert.AreEqual(StepKind.Strike, room.Kind);
            Assert.IsFalse(OpFlow.CheckRoomStamp(2, 1, (byte)StepKind.Unknown, 2, 2, RulesProfile.Default).IsOp, "a stop is never a room's mission");
        }

        [Test] public void TheGamesStop_IsTheCampaignsDraw_AndNoneAtAMission()
        {
            var c = AtFirstStop(); var g = Game(c);
            Assert.AreEqual(StopType.Chapel, g.CurrentStop, "only the Chapel is built: every stop is a Chapel");
            Assert.AreEqual(c.CurrentStop, g.CurrentStop);
            Assert.IsNull(c.LeaveRestStop()); Assert.IsNull(g.CurrentStop, "the Sabotage step is a mission");
        }

        [Test] public void TheStopScreen_TitlesAChapel_CHAPEL_WithVowsAndRepair()
        {
            var c = AtFirstStop(); var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("CHAPEL", sh.Title.text);
            Assert.IsTrue(sh.Cards[0].gameObject.activeSelf, "the Chapel offers its vows"); Assert.IsTrue(sh.Repair.gameObject.activeSelf);
        }

        [Test] public void TheStopScreen_OnADrawnDefector_TitlesIt_AndOffersNoVowsOrRepair()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Defector, true);   // slice 2's type, forced for the wiring
            var c = AtFirstStop(); var g = Game(c);
            Assert.AreEqual(StopType.Defector, g.CurrentStop);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("THE DEFECTOR", sh.Title.text);
            Assert.IsFalse(sh.Cards[0].gameObject.activeSelf); Assert.IsFalse(sh.Repair.gameObject.activeSelf);
            Assert.IsTrue(sh.Continue.interactable, "nothing to answer: the team can move on");
        }

        [Test] public void AnOpWhoseDistrictIsNotBuilt_ReadsNotBuiltYet_ByDistrict()
        {
            Assert.AreEqual("not built yet (the Stacks district)", OpFlow.NotBuiltLine(4));
            Assert.IsFalse(OpFlow.Playable(4)); Assert.IsTrue(OpFlow.Playable(2));
        }
    }
}
