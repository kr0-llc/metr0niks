using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Hardlight.Runtime.Diag;
using Hardlight.Sim;
using Hardlight.Web;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // TDD-D44: the game half of web telemetry. Pure parts (JSON writer, heat grid, recorder) and the bridge with a recording sink; nothing
    // here touches the network. The feedback modal, report, outbox and intake are tested in unity/Assets/Feedback/Tests.
    public class HardlightWebTests
    {
        sealed class FakeSink : IWebSink
        {
            public readonly List<(string route, string json, bool keepalive)> Posts = new List<(string, string, bool)>();
            public int Result = 1, EscLike;
            public int TakeEscLike() { int n = EscLike; EscLike = 0; return n; }
            public int Post(string route, string json, bool keepalive) { Posts.Add((route, json, keepalive)); return Posts.Count; }
            public int Status(int id) => Result;
            public int Released;
            public void GameReleased() => Released++;
            public bool Locked = true;
            public bool PointerLocked() => Locked;
        }

        IWebSink oldSink; FakeSink sink;
        [SetUp] public void SetUp() { oldSink = HlWeb.Sink; sink = new FakeSink(); HlWeb.Sink = sink; HlWeb.Override = null; HlWeb.Surface = null; HlWeb.BaseUrl = ""; }
        [TearDown] public void TearDown() { HlWeb.Sink = oldSink; HlWeb.Override = null; HlWeb.Surface = null; HlWeb.BaseUrl = ""; Guest.Uid = Guest.GuestUid; }

        // A small structural check: brackets balance outside strings, strings close, no NaN or Infinity literal.
        static void AssertJson(string j)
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
            StringAssert.DoesNotContain("NaN", j); StringAssert.DoesNotContain("Infinity", j);
            StringAssert.DoesNotContain(",,", j); StringAssert.DoesNotContain("[,", j); StringAssert.DoesNotContain(",]", j);
        }

        [Test] public void HlJson_EscapesQuotesBackslashesAndControls()
        {
            var j = new HlJson().Obj().Prop("t", "a\"b\\c\nd\te\u0001").EndObj().ToString();
            Assert.AreEqual("{\"t\":\"a\\\"b\\\\c\\nd\\te\\u0001\"}", j);
        }

        [Test] public void HlJson_NumbersUseInvariantCultureAndCommasAreSeparators()
        {
            var old = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                var j = new HlJson().Obj().Prop("x", 1.5, 1).Key("a").Arr().Int(1).Num(2.0).Num(double.NaN).EndArr().Prop("b", true).EndObj().ToString();
                Assert.AreEqual("{\"x\":1.5,\"a\":[1,2,0],\"b\":true}", j);
            }
            finally { Thread.CurrentThread.CurrentCulture = old; }
        }

        [Test] public void HeatGrid_FoldsPointsIntoFourMetreCellsAndClampsEdges()
        {
            var g = new HeatGrid(40, 20);
            Assert.AreEqual(10, g.Cols); Assert.AreEqual(5, g.Rows);
            g.Add(3.99f, 0.1f, 1); g.Add(4f, 0.1f, 2); g.Add(-5f, -5f, 1); g.Add(999f, 999f, 1); g.Add(float.NaN, 1, 5);
            Assert.AreEqual(2f, g.At(0, 0), 1e-4, "3.99 and the clamped negative land in cell 0,0");
            Assert.AreEqual(2f, g.At(1, 0), 1e-4); Assert.AreEqual(1f, g.At(9, 4), 1e-4, "far points land in the last cell");
            Assert.AreEqual(5f, g.Total, 1e-4); Assert.AreEqual(3, g.Filled);
            var j = new HlJson(); g.Write(j);
            Assert.AreEqual("[[0,0,2],[1,0,2],[9,4,1]]", j.ToString());
        }

        static Raid Playing(out List<HlEvent> events, int ticks)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true;
            events = new List<HlEvent>();
            var inp = new PilotInput[1]; inp[0].Buttons = PilotInput.Fire;
            for (int t = 0; t < ticks; t++) { r.Step(inp); events.AddRange(r.Events); r.Events.Clear(); }
            return r;
        }

        [Test] public void RaidRecorder_OneTrackPointPerSecondAndValidJson()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Dev.God = true;
            var rec = new RaidRecorder(r, HlTune.Seed, "b1", "u1");
            var inp = new PilotInput[1];
            for (int t = 0; t < 600; t++) { r.Step(inp); r.Events.Clear(); rec.Step(); }
            Assert.That(rec.TrackPoints(0), Is.InRange(10, 11), "1 Hz over 10 s");
            string j = rec.Build("extracted");
            AssertJson(j);
            StringAssert.Contains("\"build\":\"b1\"", j); StringAssert.Contains("\"outcome\":\"extracted\"", j); StringAssert.Contains("\"tracks\":[[", j);
            StringAssert.Contains("\"grid\":[", j); Assert.Less(j.Length, RaidRecorder.MaxBytes);
        }

        [Test] public void RaidRecorder_RecordsOneEventPerKeptSimEventAndIgnoresTheRest()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var rec = new RaidRecorder(r, HlTune.Seed, "b", "u");
            r.Mechs[0].X = 11f; r.Mechs[0].Z = 22f;
            rec.OnEvent(new HlEvent { Type = HlEv.CratePicked, A = 0, B = 3, X = 1, Z = 2 });
            rec.OnEvent(new HlEvent { Type = HlEv.EnemyKilled, A = 99, B = 1 });   // an id the raid does not know: position 0,0, no throw
            rec.OnEvent(new HlEvent { Type = HlEv.MechDead, A = 0 });
            rec.OnEvent(new HlEvent { Type = HlEv.Shot }); rec.OnEvent(new HlEvent { Type = HlEv.MechHit });
            Assert.AreEqual(3, rec.Events.Count);
            Assert.AreEqual("crate", rec.Events[0].E); Assert.AreEqual("kill", rec.Events[1].E);
            Assert.AreEqual("down", rec.Events[2].E, "MechDead is a mech down"); Assert.AreEqual(11f, rec.Events[2].X); Assert.AreEqual(22f, rec.Events[2].Z);
            Assert.AreEqual("lost", RaidRecorder.NameOf(HlEv.RaidLost), "the raid's own death");
        }

        [Test] public void RaidRecorder_KillsInARealRaidMatchTheEnemyKilledEvents()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Dev.God = true;
            var rec = new RaidRecorder(r, HlTune.Seed, "b", "u");
            var inp = new PilotInput[1]; int killed = 0;
            for (int t = 0; t < 1800; t++)
            {
                if (t == 300) { r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X + 8, r.Mechs[0].Z); r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 12, r.Mechs[0].Z); }
                if (t == 310) r.DevKillAll();
                r.Step(inp);
                foreach (var e in r.Events) { if (e.Type == HlEv.EnemyKilled) killed++; rec.OnEvent(e); }
                r.Events.Clear(); rec.Step();
            }
            int kills = 0; foreach (var e in rec.Events) if (e.E == "kill") kills++;
            Assert.Greater(killed, 0, "the scripted kill happened"); Assert.AreEqual(killed, kills);
            AssertJson(rec.Build("quit"));
        }

        [Test] public void RaidRecorder_CapsEventsAndDropsTheGridPastTheSizeCap()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var rec = new RaidRecorder(r, HlTune.Seed, "b", "u");
            for (int i = 0; i < RaidRecorder.MaxEvents + 25; i++) rec.OnEvent(new HlEvent { Type = HlEv.ZoneGrown });
            Assert.AreEqual(RaidRecorder.MaxEvents, rec.Events.Count); Assert.AreEqual(25, rec.Dropped);
            rec.Heat.Add(10, 10, 5);
            string full = rec.Build("quit"); AssertJson(full); StringAssert.Contains("\"grid\":[", full); Assert.IsFalse(rec.GridDropped);
            rec.MaxJsonBytes = 1000;
            string small = rec.Build("quit"); AssertJson(small);
            Assert.IsTrue(rec.GridDropped); StringAssert.Contains("\"gridDropped\":true", small); StringAssert.DoesNotContain("\"grid\":[", small);
            StringAssert.Contains("\"eventsDropped\":25", small);
        }

        [Test] public void HlWeb_DisabledOffTheWebSendsNothing()
        {
            Assert.IsFalse(HlWeb.Enabled, "the Editor is not a WebGL player");
            HlWeb.PostEvent("session_start"); HlWeb.PostRaid("{}");
            Assert.AreEqual(0, sink.Posts.Count);
        }

        [Test] public void HlWeb_EnabledPostsEventsWithKeepaliveAndRaidsWithout()
        {
            HlWeb.Override = true; Guest.Uid = () => "u-test";
            HlWeb.PostEvent("raid_start", j => j.Prop("level", 2)); HlWeb.PostRaid("{\"a\":1}");
            Assert.AreEqual(2, sink.Posts.Count);
            Assert.AreEqual("/api/event", sink.Posts[0].route); Assert.IsTrue(sink.Posts[0].keepalive);
            AssertJson(sink.Posts[0].json); StringAssert.Contains("\"event\":\"raid_start\"", sink.Posts[0].json); StringAssert.Contains("\"uid\":\"u-test\"", sink.Posts[0].json);
            Assert.AreEqual("/api/raid", sink.Posts[1].route); Assert.IsFalse(sink.Posts[1].keepalive);
        }

        [Test] public void PilotNames_WebUserAndBlankAreUnsetAndLongNamesCutTo20()
        {
            Assert.AreEqual("", Hardlight.Netplay.PilotNames.Clean(null));
            Assert.AreEqual("", Hardlight.Netplay.PilotNames.Clean("  "));
            Assert.AreEqual("", Hardlight.Netplay.PilotNames.Clean("web_user"));
            Assert.AreEqual("", Hardlight.Netplay.PilotNames.Clean("Web_User"));
            Assert.AreEqual("kr0", Hardlight.Netplay.PilotNames.Clean("kr0"));
            Assert.AreEqual(new string('a', 20), Hardlight.Netplay.PilotNames.Clean(new string('a', 30)));
            Assert.AreEqual("Pilot 2", Hardlight.Netplay.PilotNames.ForSlot("web_user", 1));
            Assert.AreEqual("Ace", Hardlight.Netplay.PilotNames.ForSlot("Ace", 1));
        }

        [Test] public void TakeEscLike_ReturnsAndClearsTheSinkCountAndIsZeroOffTheWeb()
        {
            sink.EscLike = 2;
            Assert.AreEqual(0, HlWeb.TakeEscLike(), "off WebGL nothing is read"); Assert.AreEqual(2, sink.EscLike);
            HlWeb.Override = true;
            Assert.AreEqual(2, HlWeb.TakeEscLike()); Assert.AreEqual(0, HlWeb.TakeEscLike());
        }

        [Test] public void EscLike_OpensThePauseButNeverClosesIt()
        {
            var g = new EscLikeGate();
            Assert.IsTrue(g.Opens(1, false, 10f), "running: opens");
            Assert.IsFalse(g.Opens(1, true, 10f), "paused: never closes");
            Assert.IsFalse(g.Opens(0, false, 10f), "nothing happened");
            Assert.IsTrue(g.Opens(3, false, 10f), "several events in one frame are one open (a bool)");
        }

        [Test] public void EscLike_IsIgnoredJustAfterARealEsc()
        {
            var g = new EscLikeGate(); g.RealEsc(5f);
            Assert.IsFalse(g.Opens(1, false, 5.1f), "a browser that sends both: the real Esc already toggled");
            Assert.IsFalse(g.Opens(1, true, 5.1f));
            Assert.IsTrue(g.Opens(1, false, 5f + EscLikeGate.Debounce + 0.01f), "later it counts again");
        }

        // ---- review round 1: the Esc-like count is drained every frame, a game-made release is no Esc, open then close cannot happen

        [Test] public void EscLike_ACountFromOutsideTheRaidNeverOpensTheNextRaid()
        {
            var g = new EscLikeGate();
            Assert.IsFalse(g.Frame(1, false, false, 10f, -100f), "the garage or the report: drained, nothing opens");
            Assert.IsFalse(g.Frame(0, true, false, 10.02f, -100f), "the first frame of the next raid sees nothing left");
        }

        [Test] public void EscLike_IsNotOpenedByAPointerReleaseTheGameMadeItself()
        {
            var g = new EscLikeGate();
            Assert.IsFalse(g.Frame(1, true, false, 10.1f, 10f), "the dev console or the raid end freed the cursor");
            Assert.IsTrue(g.Frame(1, true, false, 10f + EscLikeGate.Debounce + 0.01f, 10f), "a later browser Esc still opens");
        }

        [Test] public void EscLike_HlWebMarksTheGamesOwnRelease()
        {
            HlWeb.GameReleasedPointer(); Assert.AreEqual(0, sink.Released, "off the web the page is not told");
            HlWeb.Override = true; HlWeb.GameReleasedPointer();
            Assert.AreEqual(1, sink.Released); Assert.AreEqual(Time.unscaledTime, HlWeb.GameReleasedAt, 1e-4f);
        }

        [Test] public void PointerLocked_ReadsSinkOnWebAndStaysTrueOffWeb()
        {
            sink.Locked = false;
            Assert.IsTrue(HlWeb.PointerLocked, "off the web, Cursor.lockState is authoritative");
            HlWeb.Override = true;
            Assert.IsFalse(HlWeb.PointerLocked, "on the web, asks the sink");
            sink.Locked = true;
            Assert.IsTrue(HlWeb.PointerLocked);
        }

        [Test] public void EscLike_ARealEscJustAfterAnEscLikeOpenedThePauseDoesNotCloseIt()
        {
            var g = new EscLikeGate();
            Assert.IsTrue(g.Frame(1, true, false, 20f, -100f));
            Assert.IsFalse(g.RealEscToggles(20.1f), "the pointer-lock loss came a frame before the keydown: the same press");
            Assert.IsTrue(g.RealEscToggles(20f + EscLikeGate.Debounce + 0.01f), "a later Esc closes as usual");
        }

        // ---- the surface id and a configurable base URL (the Hardlight Lab posts from desktop)

        [Test] public void Surface_DefaultDesktopSendsNothing_EvenWithABaseUrl()
        {
            HlWeb.PostEvent("session_start"); Assert.AreEqual(0, sink.Posts.Count, "itch build: no surface, no URL");
            HlWeb.BaseUrl = "https://example.test"; HlWeb.PostEvent("session_start");
            Assert.AreEqual(0, sink.Posts.Count, "a URL alone is not enough: the surface must set itself");
            HlWeb.BaseUrl = ""; HlWeb.Surface = "lab"; HlWeb.PostEvent("session_start");
            Assert.AreEqual(0, sink.Posts.Count, "a surface without a URL sends nothing either");
        }

        [Test] public void Surface_AConfiguredSurfacePostsToTheBaseUrlWithItsId()
        {
            HlWeb.Surface = "lab"; HlWeb.BaseUrl = "https://example.test/";
            HlWeb.PostEvent("session_start");
            Assert.AreEqual(1, sink.Posts.Count); Assert.AreEqual("https://example.test/api/event", sink.Posts[0].route);
            StringAssert.Contains("\"surface\":\"lab\"", sink.Posts[0].json);
        }

        [Test] public void Surface_IsWebByDefaultOnEveryPost()
        {
            HlWeb.Override = true;
            Assert.AreEqual("web", HlWeb.Surface);
            HlWeb.PostEvent("raid_start"); StringAssert.Contains("\"surface\":\"web\"", sink.Posts[0].json); Assert.AreEqual("/api/event", sink.Posts[0].route);
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var rec = new RaidRecorder(r, HlTune.Seed, "b", "u");
            Assert.IsTrue(WebHost.Send(r, rec)); StringAssert.Contains("\"surface\":\"web\"", sink.Posts[sink.Posts.Count - 1].json);
        }

        [Test] public void Guest_UidIsStable32Hex()
        {
            PlayerPrefs.DeleteKey(Guest.Key); Guest.ResetCache();
            string a = Guest.GuestUid(); Guest.ResetCache(); string b = Guest.GuestUid();
            Assert.AreEqual(32, a.Length); Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(a, "^[0-9a-f]{32}$")); Assert.AreEqual(a, b);
            PlayerPrefs.DeleteKey(Guest.Key); Guest.ResetCache();
        }

        // ---- the desktop address (feedback itself moved to Metr0niks.Feedback: unity/Assets/Feedback/Tests)

        [Test] public void BaseUrl_ResolvesEnvThenPrefThenDefault()
        {
            Assert.AreEqual("http://env", HlWeb.ResolveBaseUrl("http://env/", "http://pref", "http://def"));
            Assert.AreEqual("http://pref", HlWeb.ResolveBaseUrl("", "http://pref", "http://def"));
            Assert.AreEqual("http://pref", HlWeb.ResolveBaseUrl(null, " http://pref/ ", "http://def"));
            Assert.AreEqual("http://def", HlWeb.ResolveBaseUrl("", null, "http://def"));
            Assert.AreEqual("firestore://metr0niks", HlWeb.ResolveBaseUrl("", "", HlWeb.DefaultBaseUrl), "off WebGL the default is the Firestore intake");
        }

        [Test] public void DefaultBaseUrl_IsFirestoreWithoutATrailingSlash()
        {
            StringAssert.StartsWith("firestore://", HlWeb.DefaultBaseUrl); Assert.IsFalse(HlWeb.DefaultBaseUrl.EndsWith("/"));
        }

        [Test] public void DefaultBaseUrl_DoesNotTurnOnTelemetryWithoutASurface()
        {
            HlWeb.Override = null; HlWeb.Surface = null; HlWeb.BaseUrl = HlWeb.DefaultBaseUrl;
            Assert.IsFalse(HlWeb.Enabled, "a desktop build with an address but no surface stays silent");
        }

        [Test] public void RaidRecorder_OutcomeEventsKeepTheLastSlotsWhenKillsFillTheCap()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var rec = new RaidRecorder(r, HlTune.Seed, "b", "u");
            for (int i = 0; i < 5000; i++) rec.OnEvent(new HlEvent { Type = HlEv.EnemyKilled, A = i });
            Assert.AreEqual(RaidRecorder.BulkCap, rec.Events.Count);
            rec.OnEvent(new HlEvent { Type = HlEv.BossDown }); rec.OnEvent(new HlEvent { Type = HlEv.Extracted });
            Assert.AreEqual(RaidRecorder.BulkCap + 2, rec.Events.Count); Assert.AreEqual("extracted", rec.Events[rec.Events.Count - 1].E);
        }

        [Test] public void WebHost_ARebuiltCoopRaidWithTheSameSeedAndLevelIsTheSameRaid()
        {
            var a = new Raid(5, 1, true, HlTune.Seed, null, null, 2); var same = new Raid(5, 1, true, HlTune.Seed, null, null, 2);
            var other = new Raid(6, 1, true, HlTune.Seed, null, null, 2);
            Assert.IsTrue(WebHost.IsResync(a, same, true, false));
            Assert.IsFalse(WebHost.IsResync(a, same, false, false), "solo: a restart is a new raid");
            Assert.IsFalse(WebHost.IsResync(a, other, true, false)); Assert.IsFalse(WebHost.IsResync(a, same, true, true), "a finished raid is not continued");
        }

        [Test] public void WebHost_SendPostsStartEndAndFileTogetherAndNothingForADevRaid()
        {
            HlWeb.Override = true; Guest.Uid = () => "u";
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var rec = new RaidRecorder(r, HlTune.Seed, "b", "u");
            Assert.IsTrue(WebHost.Send(r, rec));
            Assert.AreEqual(3, sink.Posts.Count); StringAssert.Contains("raid_start", sink.Posts[0].json); StringAssert.Contains("\"outcome\":\"quit\"", sink.Posts[1].json); Assert.AreEqual("/api/raid", sink.Posts[2].route);
            sink.Posts.Clear(); r.Dev.God = true;
            Assert.IsFalse(WebHost.Send(r, rec)); Assert.AreEqual(0, sink.Posts.Count);
        }

        // ---- GDD-D139: ? is the feedback key (the hotkey's guards are tested in unity/Assets/Feedback/Tests)

        [Test] public void KeyMap_SlashCannotBeBound()
        {
            Assert.IsFalse(Hardlight.Runtime.KeyMap.Allowed(UnityEngine.InputSystem.Key.Slash), "? is the feedback key");
            var m = new Hardlight.Runtime.KeyMap(); Assert.IsFalse(m.Set(Hardlight.Runtime.Act.Use, UnityEngine.InputSystem.Key.Slash));
        }

        [Test] public void PauseScreen_NamesWhoPausedTheRoom()
        {
            Assert.AreEqual("PAUSED BY YOU", Hardlight.Runtime.Ui.PauseScreen.NetLineFor("YOU"));
            Assert.AreEqual("PAUSED BY KR0", Hardlight.Runtime.Ui.PauseScreen.NetLineFor("KR0"));
            Assert.AreEqual("", Hardlight.Runtime.Ui.PauseScreen.NetLineFor(null), "solo: no line");
        }

        [Test] public void NetOverlay_CountsTheResumeDownInWholeSeconds()
        {
            Assert.AreEqual("RESUMING 3", Hardlight.Runtime.Ui.NetOverlay.ResumingText(3.0));
            Assert.AreEqual("RESUMING 3", Hardlight.Runtime.Ui.NetOverlay.ResumingText(2.01));
            Assert.AreEqual("RESUMING 1", Hardlight.Runtime.Ui.NetOverlay.ResumingText(0.4));
            Assert.AreEqual("RESUMING 1", Hardlight.Runtime.Ui.NetOverlay.ResumingText(0), "never 0 on screen");
        }
    }
}
