using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    public class CampaignCodeTests
    {
        static CampaignSave Rich()
        {
            var s = CampaignSave.NewCampaign(4242);
            s.Bank = 777; s.Level = 3; s.Highest = 4; s.ClimbSeed = 99123;
            s.Owned.Add(new OwnedPart { Id = "shotgun", Wear = 0.4f, Mk = 2 }); s.Fitted[(int)Slot.ArmR] = "shotgun";
            s.Owned.Add(new OwnedPart { Id = "slag", Wear = 0f, Mk = 1 }); s.Fitted[(int)Slot.Core] = "slag";
            s.Owned.Add(new OwnedPart { Id = "nanite" }); s.Salvaged.Add("nanite");
            s.Hand = new byte[] { 5, 4, 1 };   // a valid reordered hand: Structural mark is gone and Ping moved to R, so only 1, 4 and 5 are in the hand set
            s.Records.Extracts = 6; s.Records.Deaths = 2; s.Records.BestCombo = 4; s.Records.MostBanked = 120; s.Records.ClimbsComplete = 1;
            return s;
        }

        [Test] public void ACode_RoundTripsTheWholeCampaign()
        {
            var s = Rich(); var code = CampaignCode.Encode(s);
            Assert.IsNull(CampaignCode.Decode(code, RulesProfile.Default, out var b));
            Assert.AreEqual(s.Bank, b.Bank); Assert.AreEqual(3, b.Level); Assert.AreEqual(4, b.Highest); Assert.AreEqual(99123, b.ClimbSeed);
            CollectionAssert.AreEqual(s.Fitted, b.Fitted); CollectionAssert.AreEqual(s.Hand, b.Hand); CollectionAssert.AreEqual(s.Salvaged, b.Salvaged);
            Assert.AreEqual(s.Owned.Count, b.Owned.Count);
            for (int i = 0; i < s.Owned.Count; i++) { Assert.AreEqual(s.Owned[i].Id, b.Owned[i].Id); Assert.AreEqual(s.Owned[i].Mk, b.Owned[i].Mk); Assert.AreEqual(s.Owned[i].Wear, b.Owned[i].Wear, 1f / 255f); }
            Assert.AreEqual(6, b.Records.Extracts); Assert.AreEqual(120, b.Records.MostBanked);
            Assert.IsFalse(b.InRaid);
        }
        [Test] public void ACode_IsShortAndCopyable()
        {
            var code = CampaignCode.Encode(Rich());
            Assert.Less(code.Length, 220); StringAssert.StartsWith("HL1-", code);
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(code, "^HL1-[A-Za-z0-9_-]+$"));
        }
        [Test] public void ACode_SurvivesWhitespaceAndLineWraps()
        {
            var code = CampaignCode.Encode(Rich()); var wrapped = "  " + code.Substring(0, 30) + "\r\n" + code.Substring(30) + " \n";
            Assert.IsNull(CampaignCode.Decode(wrapped, RulesProfile.Default, out _));
        }
        [Test] public void AChangedCharacter_FailsTheChecksum()
        {
            var code = CampaignCode.Encode(Rich()); var bad = code.Substring(0, 10) + (code[10] == 'A' ? 'B' : 'A') + code.Substring(11);
            StringAssert.Contains("checksum", CampaignCode.Decode(bad, RulesProfile.Default, out var s)); Assert.IsNull(s);
        }
        [Test] public void ATruncatedCode_IsRefusedWithAReason()
        {
            var code = CampaignCode.Encode(Rich());
            Assert.IsNotNull(CampaignCode.Decode(code.Substring(0, code.Length - 9), RulesProfile.Default, out _));
        }
        [Test] public void NoPrefixOrBlank_SaysWhatIsWrong()
        {
            StringAssert.Contains("Paste", CampaignCode.Decode("", RulesProfile.Default, out _));
            StringAssert.Contains("not a resume code", CampaignCode.Decode("hello world", RulesProfile.Default, out _));
        }
        [Test] public void ACodeWithAnImpossibleCampaign_IsRefusedByValidate()
        {
            var s = Rich(); s.Level = 5; s.Highest = 2;     // level above highest + 1
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }
        [Test] public void ACodeNeverCarriesTheInRaidMark()
        {
            var s = Rich(); s.InRaid = true; s.InRaidLevel = 3;
            CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b); Assert.IsFalse(b.InRaid);
        }
        [Test] public void ANewCampaignCode_LoadsAsAFreshCampaign()
        {
            CampaignCode.Decode(CampaignCode.Encode(CampaignSave.NewCampaign(5)), RulesProfile.Default, out var b);
            Assert.AreEqual(1, b.Level); Assert.AreEqual(0, b.Bank); Assert.IsNull(b.Validate(RulesProfile.Default));
        }
    }
}
