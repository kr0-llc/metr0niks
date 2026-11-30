using Hardlight.Runtime;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    /// <summary>GDD-D191: Alert is gone as a player concept. No screen text the player reads says "alert" (the garage and the HUD are
    /// checked in their own tests while another thread edits them; dev toasts and the console keep the word).</summary>
    public class HardlightNoAlertWordsTests
    {
        static void None(string s, string what) => StringAssert.DoesNotContain("alert", (s ?? "").ToLowerInvariant(), what);
        static Raid Plain(int level) => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, level);

        [Test]
        public void ThePauseWhereLine_SaysNoAlert()
        {
            None(PauseScreen.WhereLine(Plain(2), new OpStamp { OpId = 2, Step = 1, Kind = StepKind.Convoy, Alert = 2 }), "op 2");
            None(PauseScreen.WhereLine(Plain(1), new OpStamp { OpId = Ops.FirstLight, Step = 0, Kind = StepKind.Liberation, Alert = 1 }), "First Light");
            None(PauseScreen.WhereLine(Plain(1), new OpStamp { OpId = Ops.FirstLight, Step = 2, Kind = StepKind.Uplink, Alert = 1 }), "op 1's Uplink raid");
            None(PauseScreen.WhereLine(Plain(3), OpStamp.None), "a co-op climb room");
        }

        [Test]
        public void TheDropSplashOpLine_SaysNoAlert()
        {
            None(DropSplash.OpLine(new OpStamp { OpId = Ops.FirstLight, Step = 0, Kind = StepKind.Liberation, Alert = 1 }), "First Light");
            None(DropSplash.OpLine(new OpStamp { OpId = Ops.FirstLight, Step = 2, Kind = StepKind.Uplink, Alert = 1 }), "op 1's Uplink raid");
            None(SplashWords.Job(StepKind.Liberation), "the Liberation's job line");
            None(DropSplash.OpLine(new OpStamp { OpId = 2, Step = 1, Kind = StepKind.Strike, Alert = 2 }), "a Sabotage");
        }

        [Test]
        public void TheCityMapCard_SaysNoAlert()
        {
            for (int id = 1; id <= 3; id++) None(CityMapScreen.SubLine(null, id), "op " + id);
        }

        [Test]
        public void TheDestroyedCard_SaysNoAlert()
        {
            None(PlayerWords.DestroyedLost(62, 1, "Rail rifle"), "lost line");
            None(PlayerWords.DestroyedReached(3, 4), "reached line");
            StringAssert.Contains("WAVE 4", PlayerWords.DestroyedReached(3, 4));
        }

        [Test]
        public void TheSabotageHud_SaysAlarmNotAlert()
        {
            None(StrikeHudText.Second, "second response");
        }

        [Test]
        public void TheGarageCardAndStatusLine_SayNoAlert()
        {
            None(PlayerWords.NextRaidLevel(4), "next raid card head");
            None(GarageScreen.StatusLine(new Campaign(CampaignSave.NewCampaign(11))), "status line");
        }

        [Test]
        public void TheKrewLinesAndTheBestiary_SayNoAlert()
        {
            foreach (var name in new[] { "Text/krew-comms", "Text/bestiary" })
            {
                var t = Resources.Load<TextAsset>(name);
                Assert.IsNotNull(t, name);
                None(t.text, name);
            }
        }
    }
}
