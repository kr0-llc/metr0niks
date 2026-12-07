using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Metr0niks.Feedback.Tests
{
    // A small structural check shared by the fixtures: brackets balance outside strings, strings close, no NaN or Infinity literal.
    static class Json
    {
        public static void Check(string j)
        {
            var stack = new Stack<char>(); bool str = false;
            for (int i = 0; i < j.Length; i++)
            {
                char c = j[i];
                if (str) { if (c == '\\') i++; else if (c == '"') str = false; continue; }
                if (c == '"') str = true;
                else if (c == '{' || c == '[') stack.Push(c);
                else if (c == '}') Assert.AreEqual('{', stack.Pop());
                else if (c == ']') Assert.AreEqual('[', stack.Pop());
            }
            Assert.IsFalse(str, "unterminated string"); Assert.AreEqual(0, stack.Count);
            StringAssert.DoesNotContain("NaN", j); StringAssert.DoesNotContain(",,", j);
        }
    }

    sealed class RecordingSink : IFeedbackSink
    {
        public readonly List<(string url, string json)> Posts = new List<(string, string)>();
        public int Result = 1;
        public int Post(string url, string json, bool keepalive) { Posts.Add((url, json)); return Posts.Count; }
        public int Status(int id) => Result;
    }

    // GDD-D139 and kr0 2026-12-01 (ported from HardlightWebTests): F2 opens on every screen, a text field never blocks it, ? is guarded.
    public class FeedbackHotkeyTests
    {
        [TearDown] public void Drop() => FeedbackSource.Reset();

        [TestCase('?', false, false, false, true)]
        [TestCase('?', true, false, false, false)]    // a text field has focus (seed, name, the card's own note)
        [TestCase('?', false, true, false, false)]    // the scene is blocked (a dev console is open)
        [TestCase('?', false, false, true, false)]    // the modal is already open
        [TestCase('/', false, false, false, false)]   // only the typed ? counts, whatever key made it
        public void Question_OnlyATypedQuestionMarkOutsideAField(char ch, bool field, bool blocked, bool open, bool want)
            => Assert.AreEqual(want, FeedbackHotkey.Wants(ch, field, blocked, open));

        [Test] public void F2_OpensEvenWithATextFieldFocused_NotWhenBlocked()
        {
            Assert.IsTrue(FeedbackHotkey.WantsF2(true, false));
            Assert.IsFalse(FeedbackHotkey.WantsF2(true, true), "a dev console takes every key");
            Assert.IsFalse(FeedbackHotkey.WantsF2(false, false));
        }

        [Test] public void Stuck_LetsGoOfAnOpenThatNeverReachedTheCard()
        {
            float late = FeedbackHotkey.StuckAfter + 1f;
            Assert.IsTrue(FeedbackHotkey.Stuck(true, false, false, false, late), "a stopped open frees F2 again");
            Assert.IsFalse(FeedbackHotkey.Stuck(true, false, false, false, 0.5f), "a grab still on its way");
            Assert.IsFalse(FeedbackHotkey.Stuck(true, true, false, false, late), "still capturing");
            Assert.IsFalse(FeedbackHotkey.Stuck(true, false, true, false, late), "the card is up");
            Assert.IsFalse(FeedbackHotkey.Stuck(true, false, false, true, late));
            Assert.IsFalse(FeedbackHotkey.Stuck(false, false, false, false, late));
        }

        [Test] public void TextFocus_TheScenesHookCounts()
        {
            Assert.IsFalse(FeedbackHotkey.TextFieldFocused());
            FeedbackSource.TextFocus = () => true; Assert.IsTrue(FeedbackHotkey.TextFieldFocused());
            FeedbackSource.TextFocus = () => throw new InvalidOperationException(); Assert.IsFalse(FeedbackHotkey.TextFieldFocused(), "a broken hook is no focus");
        }

        [Test] public void Blocked_IsTheScenesHook()
        {
            Assert.IsFalse(FeedbackSource.IsBlocked);
            FeedbackSource.Register("t", blocked: () => true); Assert.IsTrue(FeedbackSource.IsBlocked);
        }
    }

    public class FeedbackReportTests
    {
        static FeedbackReport Sample() => new FeedbackReport
        {
            Game = "sailout", Scene = "SailOutLab", Build = "2026-12-01.abc", Level = "Neon City 1", Platform = "LinuxEditor", Uid = "u1",
            Kind = "look", Text = "say \"hi\"", SystemText = "OS: x\n", Context = "{\"look\":\"toon\",\"camPos\":[1.5,2,3]}", Shot = "QUJD", IncludeShot = true, Marked = true,
        };

        [Test] public void Body_CarriesTheIntakeFieldsAndTheSourceTags()
        {
            string j = Sample().ToJson(); Json.Check(j);
            StringAssert.Contains("\"build\":\"2026-12-01.abc\"", j); StringAssert.Contains("\"uid\":\"u1\"", j);
            StringAssert.Contains("\"surface\":\"sailout\"", j, "surface is the game, so the desk filter keeps working");
            StringAssert.Contains("\"source\":{\"game\":\"sailout\",\"scene\":\"SailOutLab\",\"build\":\"2026-12-01.abc\",\"level\":\"Neon City 1\",\"platform\":\"LinuxEditor\"}", j);
            StringAssert.Contains("\"kind\":\"look\"", j); StringAssert.Contains("\"marked\":true", j); StringAssert.Contains("\"includeShot\":true", j);
            StringAssert.Contains("\"text\":\"say \\\"hi\\\"\"", j); StringAssert.Contains("\"system\":\"OS: x\\n\"", j);
            StringAssert.EndsWith("\"shot\":\"QUJD\"}", j, "the shot goes last (FeedbackFirestore shrinks it there)");
        }

        [Test] public void Context_IsRawJson_AndLeftOutWhenNotAnObject()
        {
            StringAssert.Contains("\"context\":{\"look\":\"toon\",\"camPos\":[1.5,2,3]}", Sample().ToJson());
            var r = Sample(); r.Context = null; StringAssert.DoesNotContain("\"context\"", r.ToJson());
            r.Context = "not json"; StringAssert.DoesNotContain("\"context\"", r.ToJson()); Json.Check(r.ToJson());
            r.Context = "  {\"a\":1} "; StringAssert.Contains("\"context\":{\"a\":1}", r.ToJson());
        }

        [Test] public void Text_IsCutTo500()
        {
            var r = Sample(); r.Text = new string('a', 700);
            StringAssert.Contains("\"text\":\"" + new string('a', 500) + "\"", r.ToJson());
            Assert.AreEqual(500, FeedbackReport.Trim(new string('b', 501)).Length); Assert.AreEqual("", FeedbackReport.Trim(null));
        }

        [Test] public void Shot_IsEmptyWhenNotIncluded_AndMarksNeedTheShot()
        {
            var r = Sample(); r.IncludeShot = false;
            string j = r.ToJson();
            StringAssert.Contains("\"shot\":\"\"", j); StringAssert.Contains("\"includeShot\":false", j); StringAssert.Contains("\"marked\":false", j);
        }

        [Test] public void SourceLine_LeavesEmptyPartsOut()
        {
            Assert.AreEqual("sailout · SailOutLab · Neon City 1 · build 7", FeedbackSource.SourceLine("sailout", "SailOutLab", "Neon City 1", "7"));
            Assert.AreEqual("hardlight · Hardlight", FeedbackSource.SourceLine("hardlight", "Hardlight", "", ""));
        }

        [Test] public void Json_NumbersUseTheInvariantCulture()
        {
            var old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                Assert.AreEqual("{\"x\":1.5,\"a\":[1,0]}", new FeedbackJson().Obj().Prop("x", 1.5, 1).Key("a").Arr().Int(1).Num(double.NaN).EndArr().EndObj().ToString());
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        }
    }

    // The screenshot's pure parts (ported from HardlightWebTests and HardlightGarageFeedbackTests) and the pen.
    public class FeedbackShotTests
    {
        [Test] public void Fit_CapsWidthAt1280KeepingAspect()
        {
            FeedbackShot.Fit(3840, 2160, out int w, out int h); Assert.AreEqual(1280, w); Assert.AreEqual(720, h);
            FeedbackShot.Fit(1280, 800, out w, out h); Assert.AreEqual(1280, w); Assert.AreEqual(800, h);
            FeedbackShot.Fit(1000, 500, out w, out h); Assert.AreEqual(1000, w); Assert.AreEqual(500, h);
        }

        [Test] public void Downscale_KeepsAFlatColourExactly_AndAveragesBlocks()
        {
            int w = 2560, h = 1140; var src = new byte[w * h * 4];
            for (int i = 0; i < w * h; i++) { src[i * 4] = 255; src[i * 4 + 1] = 126; src[i * 4 + 2] = 219; src[i * 4 + 3] = 255; }
            FeedbackShot.Fit(w, h, out int ow, out int oh);
            var dst = FeedbackShot.Downscale(src, w, h, ow, oh);
            Assert.AreEqual(ow * oh * 4, dst.Length);
            for (int i = 0; i < ow * oh; i += 997) { Assert.AreEqual(255, dst[i * 4]); Assert.AreEqual(126, dst[i * 4 + 1], "not washed to 186"); Assert.AreEqual(219, dst[i * 4 + 2]); }
            CollectionAssert.AreEqual(new byte[] { 100, 50, 25, 255 }, FeedbackShot.Downscale(new byte[] { 0, 0, 0, 255, 200, 100, 50, 255 }, 2, 1, 1, 1), "a 2:1 box average");
            Assert.IsNull(FeedbackShot.Downscale(new byte[3], 2, 2, 1, 1), "too few bytes");
        }

        [Test] public void Opaque_ForcesEveryAlphaTo255_SoAShotNeverWashesOutOverALightPage()
        {
            var px = new[] { new Color32(255, 79, 154, 55), new Color32(0, 0, 0, 0) };
            FeedbackShot.Opaque(px);
            Assert.AreEqual(255, px[0].a); Assert.AreEqual(255, px[1].a); Assert.AreEqual(79, px[0].g);
        }

        [Test] public void Flat_AOneColourPictureIsNoScreenshot()
        {
            var flat = new Color32[25]; for (int i = 0; i < flat.Length; i++) flat[i] = new Color32(255, 255, 255, 255);
            Assert.IsTrue(FeedbackShot.Flat(flat));
            flat[12] = new Color32(20, 30, 40, 255); Assert.IsFalse(FeedbackShot.Flat(flat));
            Assert.IsTrue(FeedbackShot.Flat((Color32[])null));
        }

        [Test] public void Fit_TextureComesOutRgba32AndAtMost1280Wide()
        {
            var t = new Texture2D(2000, 1000, TextureFormat.RGB24, false);
            var small = FeedbackShot.Fit(t);
            try { Assert.AreEqual(1280, small.width); Assert.AreEqual(640, small.height); Assert.AreEqual(TextureFormat.RGBA32, small.format); }
            finally { UnityEngine.Object.DestroyImmediate(small); if (t != null) UnityEngine.Object.DestroyImmediate(t); }
        }

        [Test] public void Stamp_DrawsARoundStrokeClippedToThePicture()
        {
            int w = 40, h = 20; var buf = new Color32[w * h]; var ink = new Color32(255, 79, 154, 255);
            Assert.IsTrue(FeedbackShot.Stamp(buf, w, h, 5, 10, 30, 10, 3, ink));
            Assert.AreEqual(ink, buf[10 * w + 5]); Assert.AreEqual(ink, buf[10 * w + 18], "the line between the ends is filled"); Assert.AreEqual(ink, buf[10 * w + 30]);
            Assert.AreNotEqual(ink, buf[10 * w + 34], "past the end and its radius"); Assert.AreNotEqual(ink, buf[0]);
            Assert.IsFalse(FeedbackShot.Stamp(buf, w, h, 5, 10, 30, 10, 3, ink), "the same stroke again changes nothing");
            Assert.IsTrue(FeedbackShot.Stamp(buf, w, h, -5, -5, 1, 1, 3, new Color32(1, 2, 3, 255)), "a stroke off the edge is clipped, not thrown");
            Assert.IsFalse(FeedbackShot.Stamp(null, w, h, 0, 0, 1, 1, 3, ink)); Assert.IsFalse(FeedbackShot.Stamp(new Color32[3], w, h, 0, 0, 1, 1, 3, ink));
            Assert.AreEqual(3, FeedbackShot.PenRadius(100)); Assert.AreEqual(5, FeedbackShot.PenRadius(1280));
        }
    }

    // Desktop feedback always submits: a post with no address or a failed one waits in the outbox (kr0 2026-11-18). Ported from HardlightWebTests.
    public class FeedbackOutboxTests
    {
        string dir; RecordingSink sink;
        [SetUp] public void SetUp() { dir = Path.Combine(Path.GetTempPath(), "fb-outbox-" + Guid.NewGuid().ToString("N")); FeedbackOutbox.DirOverride = dir; sink = new RecordingSink(); }
        [TearDown] public void TearDown() { FeedbackOutbox.DirOverride = null; try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { } }

        [Test] public void Enqueue_WritesOneJsonFilePerPostOldestFirst()
        {
            var box = new FeedbackOutbox(dir);
            var a = box.Enqueue("{\"n\":1}", new DateTime(2026, 11, 18, 10, 0, 0)); var b = box.Enqueue("{\"n\":2}", new DateTime(2026, 11, 18, 10, 0, 0));
            Assert.AreNotEqual(a, b, "two posts in the same millisecond are two files");
            CollectionAssert.AreEqual(new[] { a, b }, box.Pending()); Assert.AreEqual("{\"n\":1}", File.ReadAllText(a));
        }

        [Test] public void PastTheCap_TheOldestAreDropped()
        {
            var box = new FeedbackOutbox(dir, 3); var t = new DateTime(2026, 11, 18, 10, 0, 0);
            for (int i = 0; i < 5; i++) box.Enqueue("{\"n\":" + i + "}", t.AddSeconds(i));
            var left = box.Pending(); Assert.AreEqual(3, left.Count);
            Assert.AreEqual("{\"n\":2}", File.ReadAllText(left[0])); Assert.AreEqual("{\"n\":4}", File.ReadAllText(left[2]));
            Assert.AreEqual(50, FeedbackOutbox.Cap);
        }

        [Test] public void Sender_SendsOnTheFirstTick_DeletesEachSentFile_AndChainsToTheNext()
        {
            var box = new FeedbackOutbox(dir); box.Enqueue("A", new DateTime(2026, 11, 18, 10, 0, 0)); box.Enqueue("B", new DateTime(2026, 11, 18, 10, 0, 1));
            var snd = new OutboxSender(box);
            snd.Tick(0f, sink, "http://x/api/feedback");
            Assert.AreEqual(1, sink.Posts.Count); Assert.AreEqual("A", sink.Posts[0].json); Assert.AreEqual(2, box.Pending().Count, "kept until it is sent");
            snd.Tick(0.1f, sink, "http://x/api/feedback");
            Assert.AreEqual(2, sink.Posts.Count); Assert.AreEqual("B", sink.Posts[1].json); Assert.AreEqual(1, box.Pending().Count);
            snd.Tick(0.2f, sink, "http://x/api/feedback");
            Assert.AreEqual(0, box.Pending().Count); Assert.AreEqual(2, sink.Posts.Count);
        }

        [Test] public void Sender_AFailedSendKeepsTheFileAndRetriesEveryFiveMinutes()
        {
            var box = new FeedbackOutbox(dir); box.Enqueue("A", new DateTime(2026, 11, 18, 10, 0, 0));
            var snd = new OutboxSender(box); sink.Result = 2;
            snd.Tick(0f, sink, "http://x/api/feedback"); snd.Tick(0.1f, sink, "http://x/api/feedback");
            Assert.AreEqual(1, box.Pending().Count, "a failed send keeps the file");
            snd.Tick(200f, sink, "http://x/api/feedback"); Assert.AreEqual(1, sink.Posts.Count, "not before five minutes");
            sink.Result = 1; snd.Tick(OutboxSender.RetrySeconds + 1f, sink, "http://x/api/feedback");
            snd.Tick(OutboxSender.RetrySeconds + 1.1f, sink, "http://x/api/feedback");
            Assert.AreEqual(2, sink.Posts.Count); Assert.AreEqual(0, box.Pending().Count);
        }

        [Test] public void Sender_WithNoAddressSendsNothingAndTheFileStays()
        {
            var box = new FeedbackOutbox(dir); box.Enqueue("A", new DateTime(2026, 11, 18, 10, 0, 0));
            var snd = new OutboxSender(box); snd.Tick(0f, sink, ""); snd.Tick(400f, sink, "");
            Assert.AreEqual(0, sink.Posts.Count); Assert.AreEqual(1, box.Pending().Count);
        }
    }

    // The intake and the card's send: the address, the post, the outbox on desktop, the text kept on the web.
    public class FeedbackIntakeTests
    {
        string dir; RecordingSink sink; IFeedbackSink oldSink;
        [SetUp] public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "fb-intake-" + Guid.NewGuid().ToString("N")); FeedbackOutbox.DirOverride = dir;
            oldSink = FeedbackIntake.Sink; sink = new RecordingSink(); FeedbackIntake.Sink = sink; FeedbackIntake.BaseUrl = ""; FeedbackIntake.QueuesOverride = true;
            FeedbackSource.Register("test-game", build: () => "b7", level: () => "level 2", context: () => "{\"seed\":5}", systemText: () => "sys");
            FeedbackSource.Uid = () => "u-test";
        }
        [TearDown] public void TearDown()
        {
            FeedbackModal.DestroyNow();
            FeedbackIntake.Sink = oldSink; FeedbackIntake.BaseUrl = null; FeedbackIntake.QueuesOverride = null; FeedbackSource.Reset(); FeedbackOutbox.DirOverride = null;
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
        }

        [Test] public void BaseUrl_ResolvesEnvThenPrefThenDefault_AndTheDesktopDefaultIsFirestore()
        {
            Assert.AreEqual("http://env", FeedbackIntake.ResolveBaseUrl("http://env/", "http://pref", "http://def"));
            Assert.AreEqual("http://pref", FeedbackIntake.ResolveBaseUrl(null, " http://pref/ ", "http://def"));
            Assert.AreEqual("firestore://metr0niks", FeedbackIntake.ResolveBaseUrl("", "", FeedbackIntake.DefaultBaseUrl));
        }

        [Test] public void Post_DesktopWithNoAddressSendsNothing_WebPostsRelativeToThePage()
        {
            Assert.AreEqual(0, FeedbackIntake.Post("{}")); Assert.AreEqual(0, sink.Posts.Count);
            FeedbackIntake.QueuesOverride = false; Assert.AreEqual(1, FeedbackIntake.Post("{}")); Assert.AreEqual("/api/feedback", sink.Posts[0].url);
            FeedbackIntake.QueuesOverride = true; FeedbackIntake.BaseUrl = "https://example.test/";
            FeedbackIntake.Post("{}"); Assert.AreEqual("https://example.test/api/feedback", sink.Posts[1].url);
        }

        [Test] public void Build_TagsTheReportWithTheRegisteredSource()
        {
            string j = FeedbackModal.Build("the deck snapped", "bug", "QUJD", true, true); Json.Check(j);
            StringAssert.Contains("\"surface\":\"test-game\"", j); StringAssert.Contains("\"game\":\"test-game\"", j); StringAssert.Contains("\"build\":\"b7\"", j);
            StringAssert.Contains("\"level\":\"level 2\"", j); StringAssert.Contains("\"context\":{\"seed\":5}", j); StringAssert.Contains("\"uid\":\"u-test\"", j);
            StringAssert.Contains("\"system\":\"sys\"", j); StringAssert.Contains("\"kind\":\"bug\"", j); StringAssert.Contains("\"shot\":\"QUJD\"", j);
            FeedbackSource.Context = () => throw new InvalidOperationException("broken");
            StringAssert.DoesNotContain("\"context\"", FeedbackModal.Build("t", "", "", false, false), "a broken hook leaves the context out, the report still goes");
        }

        [Test] public void Card_SentClosesAndResumes()
        {
            int opened = 0, closed = 0; FeedbackSource.Opened = () => opened++; FeedbackSource.Closed = () => closed++;
            FeedbackIntake.BaseUrl = "http://example.test";
            var m = FeedbackModal.Ensure(); m.Open(null);
            Assert.IsTrue(FeedbackModal.IsOpen); Assert.AreEqual(1, opened); StringAssert.StartsWith("test-game", m.SourceLine); StringAssert.EndsWith("level 2 · build b7", m.SourceLine);
            m.Note = "the deck snapped"; m.Send();
            Assert.AreEqual(1, sink.Posts.Count); StringAssert.Contains("\"text\":\"the deck snapped\"", sink.Posts[0].json); StringAssert.Contains("\"includeShot\":false", sink.Posts[0].json);
            Assert.AreEqual(FeedbackModal.Sending, m.Status); Assert.IsTrue(FeedbackModal.IsOpen);
            m.Send(); Assert.AreEqual(1, sink.Posts.Count, "no second post while one is in flight");
            m.Poll();
            Assert.IsFalse(FeedbackModal.IsOpen); Assert.AreEqual(FeedbackModal.Sent, m.Status); Assert.AreEqual(FeedbackModal.Sent, m.Toast); Assert.AreEqual(1, closed);
        }

        [Test] public void Card_DesktopWithNoAddressQueuesAndSaysSavedSendsWhenOnline()
        {
            var m = FeedbackModal.Ensure(); m.Open(null); m.Note = "no address yet"; m.Kind = "idea"; m.Send();
            Assert.AreEqual(0, sink.Posts.Count); Assert.AreEqual(FeedbackModal.Saved, m.Status); Assert.IsFalse(FeedbackModal.IsOpen);
            var files = FeedbackOutbox.Default.Pending(); Assert.AreEqual(1, files.Count);
            var j = File.ReadAllText(files[0]); Json.Check(j); StringAssert.Contains("\"surface\":\"test-game\"", j); StringAssert.Contains("\"kind\":\"idea\"", j);
        }

        [Test] public void Card_DesktopAFailedSendIsQueued_WebKeepsTheText()
        {
            FeedbackIntake.BaseUrl = "http://example.test";
            var m = FeedbackModal.Ensure(); m.Open(null); m.Note = "x"; m.Send(); sink.Result = 2; m.Poll();
            Assert.AreEqual(FeedbackModal.Saved, m.Status); Assert.AreEqual(1, FeedbackOutbox.Default.Pending().Count);
            FeedbackIntake.QueuesOverride = false;
            m.Open(null); m.Note = "keep me"; m.Send(); m.Poll();
            Assert.AreEqual(FeedbackModal.NotSent, m.Status); Assert.IsTrue(FeedbackModal.IsOpen, "the web card stays open"); Assert.AreEqual("keep me", m.Note);
            m.Close(); Assert.IsFalse(FeedbackModal.IsOpen); Assert.IsTrue(FeedbackModal.OwnsKeys, "the frame it closed on still belongs to it");
        }

        [Test] public void Card_ALateResultNeverClosesANewerCard()
        {
            FeedbackIntake.BaseUrl = "http://example.test";
            var m = FeedbackModal.Ensure(); m.Open(null); m.Note = "first"; sink.Result = 0; m.Send();
            Assert.AreEqual(FeedbackModal.Sending, m.Status);
            m.Close(); m.Open(null); m.Note = "second, still typing";
            Assert.IsNull(m.Status, "the new card is not Sending");
            sink.Result = 1; m.Poll();
            Assert.IsTrue(FeedbackModal.IsOpen, "the first post's Sent does not close the second card");
            Assert.AreEqual("second, still typing", m.Note); Assert.AreEqual(FeedbackModal.Sent, m.Toast, "it only toasts"); Assert.IsNull(m.Status, "the new card's line is untouched");
            m.Send(); Assert.AreEqual(2, sink.Posts.Count, "the new card can send");
            m.Close();
        }

        [Test] public void Style_TheCardFitsAShortOrNarrowWindow()
        {
            Assert.AreEqual(1f, FeedbackStyle.ScaleFor(1920, 1080), 1e-4f);
            float s = FeedbackStyle.ScaleFor(960, 540);
            Assert.LessOrEqual(800f * s, 540f, "the 800-high card fits a 540 px tall window"); Assert.LessOrEqual(1040f * s, 960f);
            s = FeedbackStyle.ScaleFor(800, 1200);
            Assert.LessOrEqual(1040f * s, 800f, "a narrow window scales by width");
        }

        [Test] public void Card_PenMarksTheShotAndClearMarksPutsItBack()
        {
            var tex = new Texture2D(200, 100, TextureFormat.RGBA32, false);
            var m = FeedbackModal.Ensure(); m.Open(tex);
            Assert.IsTrue(m.HasShot); Assert.IsFalse(m.Marked);
            m.Ink = 1; m.Mark(10, 10, 100, 50);
            Assert.IsTrue(m.Marked); Assert.AreEqual(new Color32(92, 242, 255, 255), (Color32)tex.GetPixel(10, 10), "cyan, stamped into the picture that is sent");
            m.ClearMarks(); Assert.IsFalse(m.Marked); Assert.AreNotEqual(new Color32(92, 242, 255, 255), (Color32)tex.GetPixel(10, 10));
            m.Close();
        }
    }

    // The Firestore intake builders (ported from HardlightFirestoreIntakeTests). Nothing here touches the network.
    public class FeedbackFirestoreTests
    {
        Func<string, int, string> oldShrink;
        [SetUp] public void SetUp() { oldShrink = FeedbackFirestore.Shrink; }
        [TearDown] public void TearDown() { FeedbackFirestore.Shrink = oldShrink; }

        [Test] public void Commit_HasTheRuleShape_UidEmptyAndServerTimeTransform()
        {
            string c = FeedbackFirestore.BuildCommit("/api/event", "{\"event\":\"desktop_intake_test\",\"surface\":\"test\"}", "abcdefghij0123456789");
            string expect = "{\"writes\":[{\"update\":{\"name\":\"projects/metr0niks/databases/(default)/documents/intake/abcdefghij0123456789\","
                + "\"fields\":{\"route\":{\"stringValue\":\"/api/event\"},\"body\":{\"stringValue\":\"{\\\"event\\\":\\\"desktop_intake_test\\\",\\\"surface\\\":\\\"test\\\"}\"},\"uid\":{\"stringValue\":\"\"}}},"
                + "\"updateTransforms\":[{\"fieldPath\":\"received\",\"setToServerValue\":\"REQUEST_TIME\"}],\"currentDocument\":{\"exists\":false}}]}";
            Assert.AreEqual(expect, c);
        }

        [Test] public void Url_RouteRoundTripsThroughTheFirestoreScheme()
        {
            string u = FeedbackIntake.ResolveBaseUrl("", "", FeedbackIntake.DefaultBaseUrl) + FeedbackIntake.Route;
            Assert.IsTrue(FeedbackFirestore.IsFirestore(u)); Assert.AreEqual("/api/feedback", FeedbackFirestore.RouteOf(u));
            Assert.IsFalse(FeedbackFirestore.IsFirestore("http://localhost:8377/api/feedback"), "an override URL keeps the serve.mjs post");
        }

        [Test] public void NewId_Is20AlphanumericAndDiffers()
        {
            string a = FeedbackFirestore.NewId(), b = FeedbackFirestore.NewId();
            Assert.AreEqual(20, a.Length); StringAssert.IsMatch("^[A-Za-z0-9]{20}$", a); Assert.AreNotEqual(a, b);
        }

        [Test] public void Body_CapsFollowTheRules()
        {
            Assert.AreEqual(900000, FeedbackFirestore.Cap("/api/feedback")); Assert.AreEqual(900000, FeedbackFirestore.Cap("/api/raid")); Assert.AreEqual(4096, FeedbackFirestore.Cap("/api/event")); Assert.AreEqual(0, FeedbackFirestore.Cap("/api/other"));
            Assert.IsNull(FeedbackFirestore.Request("/api/event", new string('x', 4097)), "event over 4096 is refused");
            Assert.IsNotNull(FeedbackFirestore.Request("/api/event", new string('x', 4096)));
            Assert.IsNull(FeedbackFirestore.Request("/api/unknown", "{}"));
        }

        [Test] public void Shot_UnderTheLimitIsKept()
        {
            FeedbackFirestore.Shrink = (s, m) => { Assert.Fail("not called"); return null; };
            string body = "{\"text\":\"hi\",\"shot\":\"" + new string('A', 600000) + "\"}";
            Assert.AreEqual(body, FeedbackFirestore.FitBody("/api/feedback", body));
        }

        [Test] public void Shot_OverTheLimitIsShrunk_TheLastShotKeyIsTheReportsOwn()
        {
            FeedbackFirestore.Shrink = (s, m) => "SMALL";
            string body = "{\"text\":\"hi\",\"shot\":\"" + new string('A', 700000) + "\",\"build\":\"b\"}";
            Assert.AreEqual("{\"text\":\"hi\",\"shot\":\"SMALL\",\"build\":\"b\"}", FeedbackFirestore.FitBody("/api/feedback", body));
            string ctx = "{\"context\":{\"shot\":\"x\"},\"shot\":\"" + new string('A', 700000) + "\"}";
            Assert.AreEqual("{\"context\":{\"shot\":\"x\"},\"shot\":\"SMALL\"}", FeedbackFirestore.FitBody("/api/feedback", ctx), "a context's own shot key is left alone");
        }

        [Test] public void Shot_ThatCannotShrinkIsDroppedNotTheReport()
        {
            FeedbackFirestore.Shrink = (s, m) => null;
            string body = "{\"text\":\"hi\",\"shot\":\"" + new string('A', 700000) + "\",\"build\":\"b\"}";
            Assert.AreEqual("{\"text\":\"hi\",\"shot\":\"\",\"build\":\"b\"}", FeedbackFirestore.FitBody("/api/feedback", body));
        }

        [Test] public void Body_StillOverTheCapAfterTheShotIsNull()
        {
            FeedbackFirestore.Shrink = (s, m) => null;
            Assert.IsNull(FeedbackFirestore.FitBody("/api/feedback", "{\"text\":\"" + new string('x', 900001) + "\"}"));
        }

        [Test] public void Encode_IsJpegAndAFullSizeShotFitsTheCap()
        {
            var t = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            var px = new Color32[1280 * 720];
            for (int y = 0; y < 720; y++) for (int x = 0; x < 1280; x++) px[y * 1280 + x] = new Color32((byte)(x / 5), (byte)(y / 3), (byte)((x + y) / 8), 255);
            t.SetPixels32(px); t.Apply(false);
            string b64 = FeedbackShot.Encode(t); UnityEngine.Object.DestroyImmediate(t);
            var b = Convert.FromBase64String(b64);
            Assert.AreEqual(0xFF, b[0]); Assert.AreEqual(0xD8, b[1]);
            Assert.LessOrEqual(b64.Length, FeedbackFirestore.ShotMaxBase64, "a 1280 x 720 frame goes at full size");
        }

        [Test] public void Shrink_RealPngComesOutUnderTheLimit()
        {
            var t = new Texture2D(1200, 800, TextureFormat.RGBA32, false);
            var px = new Color32[1200 * 800]; var r = new System.Random(3);
            for (int i = 0; i < px.Length; i++) px[i] = new Color32((byte)r.Next(256), (byte)r.Next(256), (byte)r.Next(256), 255);
            t.SetPixels32(px); t.Apply(false);
            string b64 = Convert.ToBase64String(ImageConversion.EncodeToPNG(t)); UnityEngine.Object.DestroyImmediate(t);
            Assert.Greater(b64.Length, FeedbackFirestore.ShotMaxBase64);
            string small = FeedbackFirestore.Shrink(b64, FeedbackFirestore.ShotMaxBase64);
            Assert.IsNotNull(small); Assert.LessOrEqual(small.Length, FeedbackFirestore.ShotMaxBase64);
        }
    }
    // kr0 2026-12-01: every report arrives with its logs, scrubbed of home folders and secrets, under a cap, and never in the way of the shot.
    public class FeedbackLogTests
    {
        [Test] public void Scrub_HidesHomeFoldersEmailsAndSecrets()
        {
            string s = FeedbackLogText.Scrub("at /home/kr0/Developer/x.cs C:\\Users\\Kel\\AppData mail me@example.com token=abc123 Authorization: Bearer eyJhbGciOi.x password: \"hunter2\"");
            StringAssert.DoesNotContain("kr0", s); StringAssert.DoesNotContain("Kel", s); StringAssert.DoesNotContain("me@example.com", s);
            StringAssert.DoesNotContain("abc123", s); StringAssert.DoesNotContain("eyJhbGciOi", s); StringAssert.DoesNotContain("hunter2", s);
            StringAssert.Contains("~/Developer/x.cs", s); StringAssert.Contains("token=***", s);
        }

        [Test] public void Fit_KeepsTheHeadAndTheNewestTail_UnderTheCap()
        {
            var sb = new System.Text.StringBuilder("GPU: test device\n");
            for (int i = 0; i < 5000; i++) sb.Append("line ").Append(i).Append(" of the run\n");
            string f = FeedbackLogText.Fit(sb.ToString(), 4000, 500);
            Assert.LessOrEqual(f.Length, 4000); StringAssert.StartsWith("GPU: test device", f); StringAssert.Contains("line 4999 of the run", f); StringAssert.Contains("KB of log cut", f);
            Assert.AreEqual("short", FeedbackLogText.Fit("short", 4000, 500));
        }

        [Test] public void Line_ErrorsKeepTheirStack_LogsDoNot()
        {
            string e = FeedbackLogText.Line(new DateTime(2026, 12, 1, 12, 3, 4), "Exception", "NullReferenceException: x", "A.B()\nC.D()\n");
            StringAssert.StartsWith("[12:03:04] [Exception] NullReferenceException: x\n    A.B()", e);
            Assert.AreEqual("[12:03:04] hello", FeedbackLogText.Line(new DateTime(2026, 12, 1, 12, 3, 4), "Log", "hello", "A.B()"));
            Assert.AreEqual(1, FeedbackLogText.CountErrors(e + "\n[12:00:00] fine"));
        }

        [Test] public void Body_CarriesLogsBeforeTheShot_AndLeavesThemOutWhenEmpty()
        {
            string j = FeedbackModal.Build("n", "bug", "QUJD", true, false, "[12:00:00] [Error] \"shot\":\"x\" boom"); Json.Check(j);
            StringAssert.Contains("\"logs\":\"[12:00:00] [Error] \\\"shot\\\":\\\"x\\\" boom\"", j);
            StringAssert.EndsWith("\"shot\":\"QUJD\"}", j);
            StringAssert.DoesNotContain("\"logs\"", FeedbackModal.Build("n", "", "", false, false));
        }

        [Test] public void Firestore_DropsTheLogsBeforeTheReport_WhenTheBodyIsOverTheCap()
        {
            string logs = new string('x', FeedbackFirestore.FeedbackCap);
            string body = FeedbackModal.Build("keep me", "bug", "", false, false, logs);
            string fit = FeedbackFirestore.FitBody("/api/feedback", body);
            Assert.IsNotNull(fit, "the report still goes"); Json.Check(fit);
            StringAssert.Contains(FeedbackFirestore.LogsDropped, fit); StringAssert.Contains("keep me", fit);
        }

        [Test] public void TheNote_NeverSeesTheVerticalCaretKeys_TheyCrashUnityNatively()
        {
            foreach (var k in new[] { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.PageUp, KeyCode.PageDown }) Assert.IsTrue(FeedbackModal.BlocksNoteKey(k), k.ToString());
            foreach (var k in new[] { KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Backspace, KeyCode.A, KeyCode.Return }) Assert.IsFalse(FeedbackModal.BlocksNoteKey(k), k.ToString());
        }

        [Test] public void Collect_ScrubsAndCapsWhatTheSourceGives()
        {
            var old = FeedbackLogs.Source;
            try
            {
                FeedbackLogs.Source = () => "/home/someone/game.log\n" + new string('y', FeedbackLogText.MaxChars * 2);
                string c = FeedbackLogs.Collect();
                Assert.LessOrEqual(c.Length, FeedbackLogText.MaxChars); StringAssert.DoesNotContain("someone", c);
            }
            finally { FeedbackLogs.Source = old; }
        }
    }
}
