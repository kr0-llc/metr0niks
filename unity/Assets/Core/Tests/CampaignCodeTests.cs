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
            s.Owned.Add(new OwnedPart { Id = "nanite" });
            s.Hand = new byte[] { 4, 1, 0 };   // a valid reordered hand: Supply and slot 3 are locked (GDD-D79), Ping is on R
            s.Records.Extracts = 6; s.Records.Deaths = 2; s.Records.BestCombo = 4; s.Records.MostBanked = 120; s.Records.ClimbsComplete = 1;
            return s;
        }

        [Test] public void ACode_RoundTripsTheWholeCampaign()
        {
            var s = Rich(); var code = CampaignCode.Encode(s);
            Assert.IsNull(CampaignCode.Decode(code, RulesProfile.Default, out var b));
            Assert.AreEqual(s.Bank, b.Bank); Assert.AreEqual(3, b.Level); Assert.AreEqual(4, b.Highest); Assert.AreEqual(99123, b.ClimbSeed);
            CollectionAssert.AreEqual(s.Fitted, b.Fitted); CollectionAssert.AreEqual(s.Hand, b.Hand);
            Assert.AreEqual(s.Owned.Count, b.Owned.Count);
            for (int i = 0; i < s.Owned.Count; i++) { Assert.AreEqual(s.Owned[i].Id, b.Owned[i].Id); Assert.AreEqual(s.Owned[i].Mk, b.Owned[i].Mk); Assert.AreEqual(s.Owned[i].Wear, b.Owned[i].Wear, 1f / 255f); }
            Assert.AreEqual(6, b.Records.Extracts); Assert.AreEqual(120, b.Records.MostBanked);
            Assert.IsFalse(b.InRaid);
        }
        [Test] public void AVersion2Code_StillReads_AndTheOldSalvagedListIsDropped()
        {
            // a version 2 body: ... hand, salvaged count + part indexes (nanite), Netsight levels, Supply flag, open slots
            var s = Rich(); var v3 = CampaignCode.Encode(s);
            var all = System.Convert.FromBase64String(Pad(v3.Substring(4)));
            var body = new List<byte>(all); body.RemoveRange(body.Count - 4, 4);
            body.RemoveRange(body.Count - CampaignCode.OpBlockBytes, CampaignCode.OpBlockBytes);   // nor the op block (version 5)
            body.RemoveAt(body.Count - 1);                   // a version 2 code has no crate-taken flag
            int at = body.Count - (4 + 1 + 1);               // before the four NetMk bytes, Supply flag and HandOpen
            body.InsertRange(at, new byte[] { 1, (byte)Parts.IndexOf("nanite") });   // salvaged: one part
            body[0] = 2;
            var bytes = body.ToArray(); uint h = 2166136261u; foreach (var x in bytes) { h ^= x; h *= 16777619u; }
            var full = new List<byte>(bytes); for (int i = 0; i < 4; i++) full.Add((byte)(h >> (8 * i)));
            var code = "HL1-" + System.Convert.ToBase64String(full.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            Assert.IsNull(CampaignCode.Decode(code, RulesProfile.Default, out var b));
            Assert.AreEqual(s.Bank, b.Bank); CollectionAssert.AreEqual(s.Fitted, b.Fitted); Assert.AreEqual(s.Owned.Count, b.Owned.Count);
            Assert.AreEqual(CampaignSave.CurrentVersion, b.Version);
        }
        [Test] public void TheCrateTakenFlag_RoundTripsInTheCode_AndAnOlderCodeReadsItFalse()
        {
            var s = Rich(); s.CrateTaken = true;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b)); Assert.IsTrue(b.CrateTaken);
            s.CrateTaken = false; Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out b)); Assert.IsFalse(b.CrateTaken);
            // a version 3 code is the v5 body without the op block and the crate byte
            s.CrateTaken = true; var all = System.Convert.FromBase64String(Pad(CampaignCode.Encode(s).Substring(4)));
            var body = new List<byte>(all); body.RemoveRange(body.Count - 4, 4);
            body.RemoveRange(body.Count - CampaignCode.OpBlockBytes, CampaignCode.OpBlockBytes); body.RemoveAt(body.Count - 1); body[0] = 3;
            uint h = 2166136261u; foreach (var x in body) { h ^= x; h *= 16777619u; }
            for (int i = 0; i < 4; i++) body.Add((byte)(h >> (8 * i)));
            var v3 = "HL1-" + System.Convert.ToBase64String(body.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            Assert.IsNull(CampaignCode.Decode(v3, RulesProfile.Default, out b)); Assert.IsFalse(b.CrateTaken);
        }
        [Test] public void AVersion6Code_RoundTripsTorn()
        {
            var s = Rich(); s.Records.Torn = 314;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b));
            Assert.AreEqual(314, b.Records.Torn);
        }
        [Test] public void AVersion5Code_ReadsTornAsZero()
        {
            var s = Rich(); s.Records.Torn = 314;
            var all = System.Convert.FromBase64String(Pad(CampaignCode.Encode(s).Substring(4)));
            var body = new List<byte>(all); body.RemoveRange(body.Count - 4, 4);
            body.RemoveRange(body.Count - CampaignCode.TornBytes, CampaignCode.TornBytes); body[0] = 5;   // a version 5 code ends at the op block
            uint h = 2166136261u; foreach (var x in body) { h ^= x; h *= 16777619u; }
            for (int i = 0; i < 4; i++) body.Add((byte)(h >> (8 * i)));
            var v5 = "HL1-" + System.Convert.ToBase64String(body.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            Assert.IsNull(CampaignCode.Decode(v5, RulesProfile.Default, out var b));
            Assert.AreEqual(0, b.Records.Torn); Assert.AreEqual(s.Bank, b.Bank);
        }
        [Test] public void ACodeWithTornOutOfRange_IsRefusedByValidate()
        {
            var s = Rich(); s.Records.Torn = SaveRecords.MaxTorn + 1;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
            s.Records.Torn = -1;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }
        static string Pad(string t) { t = t.Replace('-', '+').Replace('_', '/'); return t.PadRight((t.Length + 3) / 4 * 4, '='); }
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
            StringAssert.Contains("not a save code", CampaignCode.Decode("hello world", RulesProfile.Default, out _));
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
