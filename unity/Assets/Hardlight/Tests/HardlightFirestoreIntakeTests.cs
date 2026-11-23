using System;
using NUnit.Framework;
using Hardlight.Web;

namespace Hardlight.Tests
{
    // Desktop and Lab feedback go to the Firestore intake over REST (HlFirestore). Pure builders; nothing here touches the network.
    public class HardlightFirestoreIntakeTests
    {
        Func<string, int, string> oldShrink;
        [SetUp] public void SetUp() { oldShrink = HlFirestore.Shrink; }
        [TearDown] public void TearDown() { HlFirestore.Shrink = oldShrink; }

        [Test] public void Commit_HasTheRuleShape_UidEmptyAndServerTimeTransform()
        {
            string c = HlFirestore.BuildCommit("/api/event", "{\"event\":\"desktop_intake_test\",\"surface\":\"test\"}", "abcdefghij0123456789");
            string expect = "{\"writes\":[{\"update\":{\"name\":\"projects/metr0niks/databases/(default)/documents/intake/abcdefghij0123456789\","
                + "\"fields\":{\"route\":{\"stringValue\":\"/api/event\"},\"body\":{\"stringValue\":\"{\\\"event\\\":\\\"desktop_intake_test\\\",\\\"surface\\\":\\\"test\\\"}\"},\"uid\":{\"stringValue\":\"\"}}},"
                + "\"updateTransforms\":[{\"fieldPath\":\"received\",\"setToServerValue\":\"REQUEST_TIME\"}],\"currentDocument\":{\"exists\":false}}]}";
            Assert.AreEqual(expect, c);
        }

        [Test] public void Url_RouteRoundTripsThroughTheFirestoreScheme()
        {
            string u = HlWeb.ResolveBaseUrl("", "", HlWeb.DefaultBaseUrl) + HlWeb.FeedbackRoute;
            Assert.IsTrue(HlFirestore.IsFirestore(u)); Assert.AreEqual("/api/feedback", HlFirestore.RouteOf(u));
            Assert.IsFalse(HlFirestore.IsFirestore("http://localhost:8377/api/feedback"), "an override URL keeps the serve.mjs post");
        }

        [Test] public void NewId_Is20AlphanumericAndDiffers()
        {
            string a = HlFirestore.NewId(), b = HlFirestore.NewId();
            Assert.AreEqual(20, a.Length); StringAssert.IsMatch("^[A-Za-z0-9]{20}$", a); Assert.AreNotEqual(a, b);
        }

        [Test] public void Body_CapsFollowTheRules()
        {
            Assert.AreEqual(900000, HlFirestore.Cap("/api/feedback")); Assert.AreEqual(900000, HlFirestore.Cap("/api/raid")); Assert.AreEqual(4096, HlFirestore.Cap("/api/event")); Assert.AreEqual(0, HlFirestore.Cap("/api/other"));
            Assert.IsNull(HlFirestore.Request("/api/event", new string('x', 4097)), "event over 4096 is refused");
            Assert.IsNotNull(HlFirestore.Request("/api/event", new string('x', 4096)));
            Assert.IsNull(HlFirestore.Request("/api/unknown", "{}"));
        }

        [Test] public void Shot_UnderTheLimitIsKept()
        {
            HlFirestore.Shrink = (s, m) => { Assert.Fail("not called"); return null; };
            string body = "{\"text\":\"hi\",\"shot\":\"" + new string('A', 600000) + "\"}";
            Assert.AreEqual(body, HlFirestore.FitBody("/api/feedback", body));
        }

        [Test] public void Shot_OverTheLimitIsShrunk()
        {
            HlFirestore.Shrink = (s, m) => "SMALL";
            string body = "{\"text\":\"hi\",\"shot\":\"" + new string('A', 700000) + "\",\"build\":\"b\"}";
            Assert.AreEqual("{\"text\":\"hi\",\"shot\":\"SMALL\",\"build\":\"b\"}", HlFirestore.FitBody("/api/feedback", body));
        }

        [Test] public void Shot_ThatCannotShrinkIsDroppedNotTheReport()
        {
            HlFirestore.Shrink = (s, m) => null;
            string body = "{\"text\":\"hi\",\"shot\":\"" + new string('A', 700000) + "\",\"build\":\"b\"}";
            Assert.AreEqual("{\"text\":\"hi\",\"shot\":\"\",\"build\":\"b\"}", HlFirestore.FitBody("/api/feedback", body));
        }

        [Test] public void Body_StillOverTheCapAfterTheShotIsNull()
        {
            HlFirestore.Shrink = (s, m) => null;
            Assert.IsNull(HlFirestore.FitBody("/api/feedback", "{\"text\":\"" + new string('x', 900001) + "\"}"));
        }

        [Test] public void Shrink_RealPngComesOutUnderTheLimit()
        {
            var t = new UnityEngine.Texture2D(1200, 800, UnityEngine.TextureFormat.RGBA32, false);
            var px = new UnityEngine.Color32[1200 * 800]; var r = new System.Random(3);
            for (int i = 0; i < px.Length; i++) px[i] = new UnityEngine.Color32((byte)r.Next(256), (byte)r.Next(256), (byte)r.Next(256), 255);
            t.SetPixels32(px); t.Apply(false);
            string b64 = Convert.ToBase64String(UnityEngine.ImageConversion.EncodeToPNG(t)); UnityEngine.Object.DestroyImmediate(t);
            Assert.Greater(b64.Length, HlFirestore.ShotMaxBase64);
            string small = HlFirestore.Shrink(b64, HlFirestore.ShotMaxBase64);
            Assert.IsNotNull(small); Assert.LessOrEqual(small.Length, HlFirestore.ShotMaxBase64);
        }
    }
}
