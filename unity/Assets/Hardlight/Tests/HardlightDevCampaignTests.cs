using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // TDD-D50 (Accepted, kr0 2026-11-19; exploit-hunter EX-1): a dev campaign banks nothing from a raid, the code carries the mark, the garage
    // and the title show DEV, and a dev pilot in a co-op room makes that raid bank nothing for everyone. HlGame's end path without a scene:
    // EndBankingNothing is what EndDevRaid runs first in OnExtracted and EndByDeath, before anything banks (the extract and the death take
    // the same call). One rule per test; no save is written (PersistCampaign is off by default).
    public class HardlightDevCampaignTests
    {
        GameObject go; HlGame g;

        [SetUp] public void Make() { go = new GameObject("dev-campaign-game"); g = go.AddComponent<HlGame>(); }
        [TearDown] public void Drop() { Object.DestroyImmediate(go); }

        static Raid NewRaid(int level = 2) => new Raid(77, 1, true, HlTune.Seed, HlTune.MechSpeed, null, level);

        // a campaign with something in every field a raid end could move: bank, level, highest, worn part, records, crate flag
        static Campaign Rich(bool dev)
        {
            var c = new Campaign(CampaignSave.NewCampaign(4242));
            c.Save.Bank = 120; c.Save.Level = 2; c.Save.Highest = 3;
            c.Save.Owned.Add(new OwnedPart { Id = "shotgun", Wear = 0.25f, Mk = 2 }); c.Save.Fitted[(int)Slot.ArmR] = "shotgun";
            c.Save.Records.Extracts = 4; c.Save.Records.Deaths = 1; c.Save.Records.MostBanked = 60;
            if (dev) c.MarkDev();
            return c;
        }

        // the raid carried scrap and a crate item out: a bank would take both
        static Raid Haul() { var r = NewRaid(); r.Mechs[0].Scrap = 300; r.Mechs[0].CrateItem = SalvageRules.SupplyItem; return r; }

        // ---- which note ends a raid that banks nothing

        [Test] public void NothingBankedNote_DevRaidFirst_ThenTheDevCampaign_ThenTheDevRoom()
        {
            Assert.AreEqual(HlGame.DevRaidNote, HlGame.NothingBankedNote(true, true, true));
            Assert.AreEqual(HlGame.DevCampaignNote, HlGame.NothingBankedNote(false, true, true), "a dev pilot banks nothing by (a)");
            Assert.AreEqual(HlGame.DevRoomNote, HlGame.NothingBankedNote(false, false, true), "a clean pilot in a dev room");
            Assert.IsNull(HlGame.NothingBankedNote(false, false, false), "a clean raid banks");
            Assert.AreEqual("Dev campaign: nothing banked", HlGame.DevCampaignNote);
            Assert.AreEqual("Mission with a dev pilot: nothing banked", HlGame.DevRoomNote);
        }

        // ---- (a) a dev campaign banks nothing

        [Test] public void OnADevCampaign_ARaidEnd_BanksNothing()
        {
            g.Campaign = Rich(dev: true); g.Campaign.BeginRaid(77, -1, 0);
            var before = CampaignCode.Encode(g.Campaign.Save);
            Assert.IsTrue(g.EndBankingNothing(Haul(), false, false));
            Assert.AreEqual(before, CampaignCode.Encode(g.Campaign.Save), "bank, level, highest, op step, wear, records and crate item all unchanged");
            Assert.AreEqual(120, g.Campaign.Save.Bank); Assert.AreEqual(2, g.Campaign.Save.Level); Assert.AreEqual(0.25f, g.Campaign.Owned("shotgun").Wear);
            Assert.IsFalse(g.Campaign.Save.NetUnlocked[NetsightRules.Supply], "no crate item"); Assert.AreEqual(1, g.Campaign.Save.Records.Deaths, "no death");
            Assert.IsFalse(g.Campaign.Save.InRaid, "the in-raid mark is cleared");
            Assert.IsFalse(g.LastWasDeath);
            Assert.AreEqual(HlGame.DevCampaignNote, g.Toast);
            Assert.IsTrue(g.IsDevCampaign, "the campaign stays dev");
        }

        [Test] public void OnADevCampaign_AnOpRaid_DoesNotMoveTheOpStep()
        {
            g.Campaign = Rich(dev: true);
            Assert.IsNull(g.Campaign.StartOp(Ops.FirstLight, 99)); g.Campaign.BeginRaid(99, Ops.FirstLight, 0);
            var before = CampaignCode.Encode(g.Campaign.Save);
            Assert.IsTrue(g.EndBankingNothing(Haul(), false, false));
            Assert.AreEqual(before, CampaignCode.Encode(g.Campaign.Save));
            Assert.IsTrue(g.Campaign.Progress.InOp); Assert.AreEqual(0, g.Campaign.Progress.Step); Assert.IsFalse(g.Campaign.Progress.IsDone(Ops.FirstLight));
        }

        [Test] public void OnACleanCampaign_TheSameRaid_BanksAsBefore()
        {
            g.Campaign = Rich(dev: false); g.Campaign.BeginRaid(77, -1, 0);
            var raid = Haul();
            Assert.IsFalse(g.EndBankingNothing(raid, false, false), "a clean raid takes the normal end");
            Assert.IsTrue(g.Campaign.Save.InRaid, "and this path changed nothing"); Assert.IsNull(g.Toast);
            g.Campaign.Advance(raid, 0);
            Assert.Greater(g.Campaign.Save.Bank, 120, "the normal end banks the haul"); Assert.AreEqual(3, g.Campaign.Save.Level);
        }

        [Test] public void ADevRaid_OnADevCampaign_StillSaysDevRaid()
        {
            g.Campaign = Rich(dev: true); g.Campaign.BeginRaid(77, -1, 0);
            var r = Haul(); r.Dev.Used = true;
            Assert.IsTrue(g.EndBankingNothing(r, false, false)); Assert.AreEqual(HlGame.DevRaidNote, g.Toast);
        }

        // ---- (c) a dev room banks nothing for anyone

        [Test] public void ADevRoom_OnACleanCampaign_BanksNothing()
        {
            g.Campaign = Rich(dev: false); g.Campaign.BeginRaid(77, -1, 0);
            var before = CampaignCode.Encode(g.Campaign.Save);
            Assert.IsTrue(g.EndBankingNothing(Haul(), false, true));
            Assert.AreEqual(before, CampaignCode.Encode(g.Campaign.Save)); Assert.IsFalse(g.Campaign.Save.InRaid);
            Assert.AreEqual(HlGame.DevRoomNote, g.Toast);
            Assert.IsFalse(g.IsDevCampaign, "the clean pilot's campaign stays clean (option 1 not picked)");
        }

        [Test] public void ADevRoom_OnADevCampaign_BanksNothing()
        {
            g.Campaign = Rich(dev: true); g.Campaign.BeginRaid(77, -1, 0);
            var before = CampaignCode.Encode(g.Campaign.Save);
            Assert.IsTrue(g.EndBankingNothing(Haul(), false, true));
            Assert.AreEqual(before, CampaignCode.Encode(g.Campaign.Save)); Assert.AreEqual(HlGame.DevCampaignNote, g.Toast);
        }

        [Test] public void ARoomWithNoDevPilot_BanksAsBefore()
        {
            g.Campaign = Rich(dev: false); g.Campaign.BeginRaid(77, -1, 0);
            Assert.IsFalse(g.EndBankingNothing(Haul(), false, false));
            Assert.IsFalse(g.RaidDevRoom, "no co-op raid started: no dev room");
        }

        // ---- the mark on the campaign

        [Test] public void MarkDevCampaign_MarksTheCampaignInMemory()
        {
            g.Campaign = Rich(dev: false); Assert.IsFalse(g.IsDevCampaign);
            g.MarkDevCampaign(); Assert.IsTrue(g.IsDevCampaign);
            g.MarkDevCampaign(); Assert.IsTrue(g.IsDevCampaign);
            Assert.IsTrue(CampaignCode.Encode(g.Campaign.Save) != CampaignCode.Encode(Rich(false).Save), "the code carries it");
        }

        [Test] public void ANewCampaign_IsClean()
        {
            g.Campaign = Rich(dev: true);
            g.NewCampaign();
            Assert.IsFalse(g.IsDevCampaign);
        }

        [Test] public void ResumingADevCode_LoadsADevCampaign_AndSaysSo()
        {
            Assert.IsNull(g.ResumeFromCode(CampaignCode.Encode(Rich(dev: true).Save)));
            Assert.IsTrue(g.IsDevCampaign);
            StringAssert.StartsWith(HlGame.DevCodeNote, g.Toast);
            Assert.AreEqual("Dev campaign: made with dev tools", HlGame.DevCodeNote);
        }

        [Test] public void ResumingACleanCode_LoadsACleanCampaign()
        {
            g.Campaign = Rich(dev: true);
            Assert.IsNull(g.ResumeFromCode(CampaignCode.Encode(Rich(dev: false).Save)));
            Assert.IsFalse(g.IsDevCampaign, "a load takes the code's own mark");
            StringAssert.StartsWith("Campaign loaded from the code", g.Toast);
        }

        [Test] public void TheJsonSave_KeepsTheMark()
        {
            var back = JsonUtility.FromJson<CampaignSave>(JsonUtility.ToJson(Rich(dev: true).Save));
            Assert.IsTrue(back.Dev); Assert.IsNull(back.Validate(RulesProfile.Default));
        }

        // ---- the DEV chip

        [Test] public void TheGarage_ShowsDev_OnlyForADevCampaign()
        {
            g.Campaign = Rich(dev: false);
            var s = GarageScreen.Create(g); s.Refresh();
            Assert.IsFalse(s.DevChip.gameObject.activeSelf);
            g.MarkDevCampaign(); s.Refresh();
            Assert.IsTrue(s.DevChip.gameObject.activeSelf); Assert.AreEqual("DEV", s.DevChip.text);
            Assert.GreaterOrEqual(s.DevChip.fontSize, GarageScreen.MinText);
        }

        [Test] public void TheTitleCodeCard_ShowsDev_OnlyForADevCampaign()
        {
            g.Campaign = Rich(dev: false);
            var t = TitleScreen.Create(g); t.Show(true);
            Assert.IsFalse(t.DevTag.gameObject.activeSelf);
            g.MarkDevCampaign(); t.Show(true);
            Assert.IsTrue(t.DevTag.gameObject.activeSelf);
            t.Show(false);
        }

        [Test] public void TheLobbyTag_IsPinkDev() => StringAssert.Contains("<color=#ff4f9a>DEV</color>", LobbyScreen.DevTag);

        // ---- round 2 (exploit-hunter EX-1..EX-3, review M1, M2, m1)

        [Test] public void DevRules_ATuneOrAWardenSwitch_IsDev_TheDefaultsAreNot()   // EX-1
        {
            Assert.IsFalse(HlGame.DevRules(null, null)); Assert.IsFalse(HlGame.DevRules(new HlMoveTune(), RulesProfile.Default));
            Assert.IsTrue(HlGame.DevRules(HlMoveTune.Default.With(m => m.MechScale = 0.5f), null));
            Assert.IsTrue(HlGame.DevRules(null, RulesProfile.WardenUplink));
        }

        [Test] public void DevRules_APartsTune_IsDev_AndAResetOneIsNot()   // Sandbox 8c, exploit-hunter EX-3
        {
            var t = HlMoveTune.Default.With(m => m.TrySet("part.mk3.Power", 45f));
            Assert.IsTrue(HlGame.DevRules(t, null)); Assert.IsTrue(HlGame.DevDrop(false, t, null), "a solo drop under a parts tune marks the campaign");
            t.TrySet("part.mk3.Power", Parts.Get("mk3").Power);
            Assert.IsFalse(HlGame.DevRules(t, null), "back to the part's own number: no override left");
        }

        [Test] public void DevDrop_ADevClimbRaid_IsDev()   // EX-3, review M2
        {
            Assert.IsTrue(HlGame.DevDrop(true, null, null), "`restart` / `level N`: the climb raid outside the op flow");
            Assert.IsFalse(HlGame.DevDrop(false, null, null), "an op raid under the default numbers");
            Assert.IsTrue(HlGame.DevDrop(false, null, RulesProfile.WardenUplink));
        }

        [Test] public void CampaignReplaced_FiresOnANewCampaignOverAnOld_AndOnACodeLoad_NotOnTheFirst()   // EX-2
        {
            int fired = 0; System.Action count = () => fired++;
            HlGame.CampaignReplaced += count;
            try
            {
                g.NewCampaign(); Assert.AreEqual(0, fired, "the first campaign replaces nothing");
                g.NewCampaign(); Assert.AreEqual(1, fired, "NEW CLIMB / freshsave over a campaign");
                Assert.IsNull(g.ResumeFromCode(CampaignCode.Encode(CampaignSave.NewCampaign(9)))); Assert.AreEqual(2, fired, "a resume code");
                Assert.IsNotNull(g.ResumeFromCode("HL1-nonsense")); Assert.AreEqual(2, fired, "a bad code replaces nothing");
            }
            finally { HlGame.CampaignReplaced -= count; }
        }

        [Test] public void ANewCampaign_DropsTheDevClimb()   // review M2: NEW CLIMB never drops into the dev climb raid
        {
            g.Campaign = Rich(dev: false); g.DevClimb = true;
            g.NewCampaign();
            Assert.IsFalse(g.DevClimb); Assert.IsFalse(g.IsDevCampaign);
        }

        [Test] public void EndBankingNothing_LeavesNoReportLineFromAnEarlierRaid()   // review m1
        {
            g.Campaign = Rich(dev: true); g.Campaign.BeginRaid(77, -1, 0);
            g.LastCrateItem = SalvageRules.SupplyItem; g.LastCrateLeft = true; g.LastCubesLost = 7;
            Assert.IsTrue(g.EndBankingNothing(Haul(), false, false));
            Assert.AreEqual(0, g.LastCrateItem); Assert.IsFalse(g.LastCrateLeft); Assert.AreEqual(0, g.LastCubesLost);
            Assert.IsFalse(g.LastNothingBankedDeath, "an extract");
        }

        [Test] public void EndBankingNothing_ADeath_IsSaidAsADeath()   // review m1
        {
            g.Campaign = Rich(dev: true); g.Campaign.BeginRaid(77, -1, 0);
            Assert.IsTrue(g.EndBankingNothing(Haul(), false, false, death: true));
            Assert.IsTrue(g.LastNothingBankedDeath); Assert.IsFalse(g.LastWasDeath, "still no death counted");
            Assert.AreEqual(1, g.Campaign.Save.Records.Deaths);
        }

        [Test] public void ReceiptTitle_ADeathThatBankedNothing_IsMechDestroyed()   // review m1
        {
            Assert.AreEqual(PlayerWords.MechDestroyed, ReportScreen.ReceiptTitle(false, true));
            Assert.AreEqual(PlayerWords.MechDestroyed, ReportScreen.ReceiptTitle(true, true));
            Assert.AreEqual(PlayerWords.ClimbComplete, ReportScreen.ReceiptTitle(true, false));
            Assert.AreEqual(PlayerWords.Extracted, ReportScreen.ReceiptTitle(false, false));
        }
    }
}
