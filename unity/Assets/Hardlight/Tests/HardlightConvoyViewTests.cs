using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Foundry op 2, hand-off A: the Convoy's views and objective strip. Views only: every test builds a raid with ConvoyFixtures, hands the view its events and ticks, and reads
    // what the view shows. The sim is never changed by the view.
    public class HardlightConvoyViewTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        [TearDown] public void TearDown() { foreach (var g in made) if (g != null) Object.DestroyImmediate(g); made.Clear(); }

        ConvoyView NewView()
        {
            var go = new GameObject("convoy view test"); made.Add(go);
            var v = go.AddComponent<ConvoyView>(); v.Init(null, null); return v;
        }

        // Steps the raid `ticks` ticks on idle input and feeds every event and frame to the view, as the runner does.
        static void Play(ConvoyView v, Raid r, int ticks, bool use = false)
        {
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) { r.Mechs[i].Heat = 0; inp[i] = RaidFixtures.Idle(r.Mechs[i]).WithUse(use); }
                r.Step(inp);
                foreach (var e in r.Events) { var ev = e; v.OnSim(ev, r); }
                r.Events.Clear();
                v.Tick(1f / 60f, r, 0);
            }
        }

        // ---- the lamp and the chip (pure)

        [Test] public void Lamp_ByMeaning()
        {
            Assert.That(ConvoyLook.Lamp(true, 0), Is.EqualTo(ConvoyLook.Cyan), "rolling is cyan, whatever the old reason");
            Assert.That(ConvoyLook.Lamp(true, 3), Is.EqualTo(ConvoyLook.Cyan));
            foreach (int why in new[] { 0, 4 }) Assert.That(ConvoyLook.Lamp(false, why), Is.EqualTo(ConvoyLook.Sodium), "why " + why + " waits on a pilot or a spill");
            foreach (int why in new[] { 2, 3, 5 }) Assert.That(ConvoyLook.Lamp(false, why), Is.EqualTo(ConvoyLook.Red), "why " + why + " is blocked, contested or shut");
            Assert.That(ConvoyLook.Lamp(false, 1), Is.EqualTo(ConvoyLook.Bone), "stop work is bone");
        }

        [Test] public void Chip_EveryWhyAndEveryKind()
        {
            Assert.That(MissionHudText.Chip(true, 1, StopKind.Capture, false), Does.StartWith("ROLLING"));
            Assert.That(MissionHudText.Chip(false, 0, StopKind.Capture, false), Is.EqualTo("GET IN THE RING"));
            Assert.That(MissionHudText.Chip(false, 2, StopKind.Capture, false), Is.EqualTo("SHOOT THE BARRICADE"));
            Assert.That(MissionHudText.Chip(false, 3, StopKind.Capture, false), Is.EqualTo("CONTESTED · CLEAR THE RING"));
            Assert.That(MissionHudText.Chip(false, 4, StopKind.SlagSpill, false, 3), Is.EqualTo("SLAG · SHOOT THE VALVES"));
            Assert.That(MissionHudText.Chip(false, 4, StopKind.SlagSpill, false, 0), Is.EqualTo("CRUST FORMING"));
            Assert.That(MissionHudText.Chip(false, 5, StopKind.CraneGate, true), Is.EqualTo("GATE SHUT · CLEAR THE GUARDS"));
            Assert.That(MissionHudText.Chip(false, 5, StopKind.CraneGate, false), Is.EqualTo("WORK THE CONSOLE"), "no guards left: the console is the work");
            var seen = new HashSet<string>();
            foreach (StopKind k in System.Enum.GetValues(typeof(StopKind)))
            {
                string c = MissionHudText.Chip(false, 1, k, false); Assert.That(c, Is.Not.Empty, k.ToString()); seen.Add(c);
                Assert.That(c.ToLowerInvariant(), Does.Not.Contain("overtime"));
                Assert.LessOrEqual(c.Length, 28, "GDD-D272: a box line is 28 characters at most: " + c);
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(c, @"\b(HOLD E|PRESS|RMB|LMB|TAB|SHIFT|SPACE)\b"), "GDD-D272: no key name in a box line: " + c);
            }
            for (int why = 0; why <= 6; why++) foreach (bool g in new[] { true, false }) foreach (int v in new[] { 0, 2 })
            {
                string c = MissionHudText.Chip(why == 1, why, StopKind.Capture, g, v);
                Assert.LessOrEqual(c.Length, 28, "GDD-D272 (kr0 report: box lines fit): " + c);
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(c, @"\bHOLD E\b"), "no key name: " + c);
            }
            Assert.That(seen, Does.Contain("HOLD THE RING")); Assert.That(seen, Does.Contain("DEFEND THE LIFT")); Assert.That(seen, Does.Contain("REFUELLING")); Assert.That(seen, Does.Contain("UNLOADING"));
        }

        [Test] public void Title_StopNameEscortLastLoadDelivered()
        {
            var r = ConvoyFixtures.Make();
            Assert.That(MissionHudText.Title(r), Is.EqualTo("DEPOT"), "the depot is the first stop");
            r.DevConvoyTo(1);
            Assert.That(MissionHudText.Title(r), Is.EqualTo(r.Level.Mission.Stops[1].Name.ToUpperInvariant()));
            r.DevConvoyLeave();
            Assert.That(MissionHudText.Title(r), Is.EqualTo("ESCORT THE TRUCK"), "between stops");
            r.DevConvoyTo(9);
            Assert.That(MissionHudText.Title(r), Is.EqualTo(r.Level.Mission.Stops[9].Name.ToUpperInvariant()));
        }

        // ---- the world

        [Test] public void EveryStop_ShowsItsShape()
        {
            var expectRings = new Dictionary<StopKind, int> { { StopKind.Capture, 1 }, { StopKind.CraneGate, 1 }, { StopKind.RailCrossing, 1 }, { StopKind.Fork, 2 }, { StopKind.Checkpoint, 1 }, { StopKind.PlateStore, 0 }, { StopKind.Refuel, 0 }, { StopKind.SlagSpill, 0 }, { StopKind.QuayGate, 1 }, { StopKind.Dock, 0 } };
            for (int stop = 1; stop <= 9; stop++)
            {
                var r = ConvoyFixtures.Stage(stop, keepGuards: true); var v = NewView(); v.Bind(r);
                Assert.That(v.Built, Is.True, "stop " + stop);
                Play(v, r, 300);
                Assert.That(r.CurStop, Is.EqualTo(stop), "the stop is still being worked");
                Assert.That(v.StopShown(stop), Is.True, "stop " + stop + " shows its fixtures");
                var kind = r.Level.Mission.Stops[stop].Kind;
                Assert.That(v.StopRings(stop).Length, Is.EqualTo(expectRings[kind]), "rings of " + kind);
                for (int o = 1; o <= 9; o++) if (o != stop) Assert.That(v.StopShown(o), Is.False, "stop " + o + " stays off while " + stop + " is worked");
                Assert.That(v.TruckAt.x, Is.EqualTo(r.Truck.X).Within(1.5f), "the truck stands on its spot");
                Object.DestroyImmediate(v.gameObject); made.Clear();
            }
        }

        [Test] public void GateStops_ShowTheBarAndTheHook()
        {
            var r = ConvoyFixtures.Stage(2, keepGuards: true); var v = NewView(); v.Bind(r); Play(v, r, 30);
            Assert.That(v.GateBarShown(2), Is.True, "the red bar stands across the lane");
            float h0 = v.HookHeight(2);
            var e = new HlEvent { Type = HlEv.CraneHookDown, A = 1 }; v.OnSim(e, r);
            for (int i = 0; i < 90; i++) v.Tick(1f / 60f, r, 0);
            Assert.That(v.HookHeight(2), Is.LessThan(h0 - 1f), "the hook drops");
            var d = new HlEvent { Type = HlEv.StopDone, A = 2 }; v.OnSim(d, r);
            Assert.That(v.GateBarShown(2), Is.False, "the bar is gone on StopDone");
        }

        [Test] public void RailCrossing_TrainSlidesOff()
        {
            var r = ConvoyFixtures.Stage(3, keepGuards: true); var v = NewView(); v.Bind(r); Play(v, r, 10);
            Assert.That(v.TrainShown(3), Is.True);
            var e = new HlEvent { Type = HlEv.TrainShunt, V = 25f }; v.OnSim(e, r);
            for (int i = 0; i < 240; i++) v.Tick(1f / 60f, r, 0);
            Assert.That(v.TrainShown(3), Is.False, "the train is shunted clear");
        }

        [Test] public void SlagSpill_ValvesHideOnBreak()
        {
            var r = ConvoyFixtures.Stage(7, keepGuards: true); var v = NewView(); v.Bind(r); Play(v, r, 10);
            for (int i = 0; i < 3; i++) Assert.That(v.ValveShown(i), Is.True, "valve " + i);
            var e = new HlEvent { Type = HlEv.ValveBroken, A = 1 }; v.OnSim(e, r);
            Assert.That(v.ValveShown(1), Is.False); Assert.That(v.ValveShown(0), Is.True);
        }

        [Test] public void Rebuilds_NeverKillTheSharedInkMaterials()
        {
            var shared = Hardlight.InkKit.Ink.Mat(ConvoyLook.Cyan); var glow = Hardlight.InkKit.Ink.Glow(ConvoyLook.Cyan, 1.6f);
            var r = ConvoyFixtures.Make(); var v = NewView();
            v.Bind(r); v.Bind(r); v.OnSim(new HlEvent { Type = HlEv.BranchLocked, A = 0 }, r);
            Assert.That(shared != null, "the cached ink material outlives a rebind");
            Assert.That(glow != null, "the cached glow material outlives a rebind");
            Assert.That(Hardlight.InkKit.Ink.Mat(ConvoyLook.Cyan) == shared, "still the one cache entry");
            Object.DestroyImmediate(v.gameObject); made.Clear();
            Assert.That(shared != null, "and the view's destroy");
        }

        [Test] public void NearRing_IsTheStayNearRadius()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.RingRadius, Is.EqualTo(r.Tune.ConvoyNearR));
            Assert.That(v.LampColour, Is.Not.EqualTo(default(Color)));
        }

        [Test] public void LoadedStacks_OnlyWhenLoaded()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.StacksShown, Is.False);
            r.Truck.Loaded = true; v.Tick(1f / 60f, r, 0);
            Assert.That(v.StacksShown, Is.True);
            r.Truck.Loaded = false; v.Tick(1f / 60f, r, 0);
            Assert.That(v.StacksShown, Is.False);
        }

        [Test] public void Barricade_HidesOnBarricadeDown()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(r.BarOn, Is.True); Assert.That(v.BarricadeShown, Is.True);
            var e = new HlEvent { Type = HlEv.BarricadeDown }; v.OnSim(e, r);
            Assert.That(v.BarricadeShown, Is.False);
        }

        [Test] public void Route_DashesToTheDock_AndRebuildOnBranchB()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r);
            Assert.That(v.RouteDashes, Is.GreaterThan(100), "a dash every 4 m along the whole route");
            Assert.That(v.RouteEnd, Is.GreaterThanOrEqualTo(r.DockArc - ConvoyLook.DashEvery - 0.01f), "to the dock");
            float endA = v.RouteEnd; Assert.That(v.RouteBranch, Is.EqualTo(1), "GDD-D183: one route, branch A from the start (the branch B rebuild is retired with the fork)");
            Assert.That(v.Built, Is.True);
            Assert.That(endA, Is.GreaterThan(0f));
        }

        [Test] public void GhostPath_AheadIsCyan_BehindIsGrey_AndTheTruckIsScaledUp()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); r.Truck.Arc = 40f; r.Truck.Rolling = true; v.Tick(1f / 60f, r, 0);
            int done = v.DashesDone; Assert.That(done, Is.GreaterThanOrEqualTo(5));
            var ahead = v.DashColour(done + 2); var behind = v.DashColour(done - 2); var far = v.DashColour(done + ConvoyView.GhostDashes + 3);
            Assert.That(ahead.b, Is.GreaterThan(ahead.r), "the ghost ahead is cyan"); Assert.That(ahead.a, Is.GreaterThanOrEqualTo(ConvoyLook.GhostLow - 0.01f));
            Assert.That(Mathf.Abs(behind.r - behind.b), Is.LessThan(0.1f), "behind is grey"); Assert.That(behind.a, Is.EqualTo(ConvoyLook.DashAlpha).Within(0.01f));
            Assert.That(far.r, Is.EqualTo(ConvoyLook.Bone.r).Within(0.01f), "beyond the ghost stays bone");
            Assert.That(v.TruckScale.x, Is.EqualTo(ConvoyLook.TruckScale).Within(0.001f));
        }

        [Test] public void Uplink_BuildsNothing()
        {
            var r = RaidFixtures.Quiet(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Built, Is.False); Assert.That(v.WorldObjects, Is.EqualTo(0)); Assert.That(v.Hud.Shown, Is.False);
            var s = new Raid(RaidSpec.Strike(), 4, 1, true, 4); v.Bind(s); v.Tick(1f / 60f, s, 0);
            Assert.That(v.Built, Is.False, "a Strike raid builds nothing either");
        }

        [Test] public void BindTwice_LeavesNoOrphans()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            int n = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(n));
            v.Bind(null);
            Assert.That(v.Built, Is.False); Assert.That(v.WorldObjects, Is.EqualTo(0));
        }

        // ---- the strip

        [Test] public void Strip_Stamps_MarkDoneCurrentAhead_AndHideSkippedStops()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.Shown, Is.True);
            Assert.That(v.Hud.StampShown(0), Is.EqualTo(1), "at the start the depot is the current stamp");
            for (int i = 1; i < 10; i++) Assert.That(v.Hud.StampShown(i), Is.EqualTo(r.StopSkipped(i) ? -1 : 2), "stop " + i + (r.StopSkipped(i) ? " is skipped: no stamp (deep playtest 2026-11-23)" : " is ahead"));
            r.DevConvoyTo(3); v.Tick(1f / 60f, r, 0);
            for (int i = 0; i < 3; i++) Assert.That(v.Hud.StampShown(i), Is.EqualTo(0), "stop " + i + " is done");
            Assert.That(v.Hud.StampShown(3), Is.EqualTo(1)); Assert.That(v.Hud.StampShown(4), Is.EqualTo(2));
            r.DevConvoyLeave(); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.StampShown(3), Is.EqualTo(0), "the stop is left"); Assert.That(v.Hud.StampShown(4), Is.EqualTo(1), "the next one to reach is current");
            for (int i = 1; i < 10; i++) Assert.That(MissionHudText.StampFrac(r, i), Is.GreaterThan(MissionHudText.StampFrac(r, i - 1)), "stamps run along the strip in route order");
            Assert.That(MissionHudText.StampFrac(r, 9), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test] public void Hud_TitleChipAndProgress()
        {
            var r = ConvoyFixtures.Stage(1, keepGuards: true); var v = NewView(); v.Bind(r); Play(v, r, 20);
            Assert.That(v.Hud.TitleText, Is.EqualTo(r.Level.Mission.Stops[1].Name.ToUpperInvariant()));
            Assert.That(v.Hud.ChipText, Is.Not.Empty);
            Assert.That(v.Hud.ChipColour, Is.EqualTo(ConvoyLook.Lamp(r.Truck.Rolling, r.Truck.Why)));
            var e = new HlEvent { Type = HlEv.StopProgress, A = 1, V = 0.5f }; v.OnSim(e, r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.ProgressFill, Is.EqualTo(0.5f).Within(0.01f));
        }

        [Test] public void Hud_HiddenWhenNotPlayingOrNotConvoy()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.Shown, Is.True);
            r.State = RaidState.Lost; v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.Shown, Is.False, "no strip once the raid is over");
        }

        // playtest 2026-11-21: a pilot who wanders off a quiet truck gets the edge arrow back to it, not only when it is shot
        [Test] public void TruckArrow_LeadsBackWheneverEveryoneIsFar_UntilTheDelivery()
        {
            Assert.That(MissionHudText.ArrowDue(true, true, false), Is.True, "under fire");
            Assert.That(MissionHudText.ArrowDue(false, true, false), Is.True, "quiet, but everyone is far");
            Assert.That(MissionHudText.ArrowDue(false, false, false), Is.False, "a pilot is with it");
            Assert.That(MissionHudText.ArrowDue(false, true, true), Is.False, "delivered: the exit matters now");
        }

        // playtest 2026-11-21: the stop's own ring or console is pointed at and its metres said, the truck's ring steps back, the exit is named
        [Test] public void AControlStop_PointsAtItsRing_UntilThePilotStandsInIt()
        {
            var r = ConvoyFixtures.Stage(1); var m = r.Mechs[0];
            var st = r.Level.Mission.Stops[1]; Assume.That(st.Kind, Is.EqualTo(StopKind.Capture));
            r.CurStop = 1; r.Truck.Rolling = false; r.Truck.Why = 1;
            m.X = r.Truck.X; m.Z = r.Truck.Z;
            float far = Mathf.Sqrt((st.Controls[0][0] - m.X) * (st.Controls[0][0] - m.X) + (st.Controls[0][2] - m.Z) * (st.Controls[0][2] - m.Z));
            Assume.That(far, Is.GreaterThan(r.Tune.CaptureR), "the ring sits away from the truck");
            Assert.That(MissionHudText.Goal(r, m, out var at, out var word), Is.True);
            Assert.That(word, Is.EqualTo("RING")); Assert.That(at.x, Is.EqualTo(st.Controls[0][0]).Within(0.01f));
            Assert.That(MissionHudText.Chip(r, m), Does.StartWith(MissionHudText.Chip(r)).And.Contains("RING").And.EndsWith(" M"));
            m.X = st.Controls[0][0]; m.Z = st.Controls[0][2];
            Assert.That(MissionHudText.Goal(r, m, out _, out _), Is.False, "standing in it");
            Assert.That(MissionHudText.Chip(r, m), Is.EqualTo(MissionHudText.Chip(r)));
            Assert.That(ConvoyLook.RingQuiet(false, 1, true, StopKind.Capture), Is.True, "the truck's ring steps back");
            Assert.That(ConvoyLook.RingQuiet(false, 1, true, StopKind.Refuel), Is.False, "the refuel is at the truck");
            Assert.That(ConvoyLook.RingQuiet(true, 0, false, StopKind.Depot), Is.False);
            Assert.That(ConvoyLook.AwayStop(true, StopKind.Capture), Is.True, "playtest U3: at a capture the truck's ring is hidden, one ring on screen");
            Assert.That(ConvoyLook.AwayStop(true, StopKind.Refuel), Is.False, "the refuel works at the truck: its ring stays");
            Assert.That(ConvoyLook.AwayStop(false, StopKind.Capture), Is.False, "rolling: the ring is back");
        }

        [Test] public void AfterTheDelivery_TheChipSendsYouToTheExit_NotToTheCab()
        {
            var r = ConvoyFixtures.Make(); var m = r.Mechs[0];
            r.Delivered = true; r.ExitLit = true; r.ExitX = m.X + 40f; r.ExitZ = m.Z; r.CurStop = -1;
            Assert.That(MissionHudText.Chip(r, m), Is.EqualTo("GET TO THE EXIT · 40 M"));
            Assert.That(MissionHudText.Goal(r, m, out _, out var w), Is.True); Assert.That(w, Is.EqualTo("EXIT"));
            m.X = r.ExitX; Assert.That(MissionHudText.Goal(r, m, out _, out _), Is.False, "in the ring");
        }

        [Test] public void Bark_NeedsAHitAndEveryoneFar_AtMostOncePerSixSeconds()
        {
            Assert.That(MissionHudText.BarkDue(0.5f, true, 99f), Is.True);
            Assert.That(MissionHudText.BarkDue(0.5f, false, 99f), Is.False, "a mech within 30 m sees the truck: no bark");
            Assert.That(MissionHudText.BarkDue(3f, true, 99f), Is.False, "the hit was more than 2 s ago");
            Assert.That(MissionHudText.BarkDue(0.5f, true, 5f), Is.False, "not twice in six seconds");
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            var m = r.Mechs[0]; m.X = r.Truck.X + 80f; m.Z = r.Truck.Z;
            var e = new HlEvent { Type = HlEv.TruckHit, A = -1, V = 10f }; v.OnSim(e, r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.BarkShown, Is.True, "far from the truck and it is hit");
            for (int i = 0; i < 240; i++) v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.BarkShown, Is.False, "the bark leaves after a couple of seconds");
        }

        [Test] public void Toast_CheckpointShowsThenGoes_WhileAWipeCanStillResume()   // the resume path behind Raid.MaxResumes
        {
            int before = Raid.MaxResumes; Raid.MaxResumes = 1;
            try
            {
                var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
                Assert.That(r.ResumesLeft, Is.EqualTo(1));
                var e = new HlEvent { Type = HlEv.Checkpoint, A = 1, B = 1 }; v.OnSim(e, r); v.Tick(1f / 60f, r, 0);
                Assert.That(v.Hud.ToastText, Is.EqualTo("CHECKPOINT"));
                for (int i = 0; i < 180; i++) v.Tick(1f / 60f, r, 0);
                Assert.That(v.Hud.ToastText, Is.Empty);
            }
            finally { Raid.MaxResumes = before; }
        }

        // GDD-D156: a team wipe loses, so a checkpoint is no safety net and the HUD does not promise one; the after-delivery stand-up still says RESUMED.
        [Test] public void Toast_NoCheckpoint_WhenAWipeLoses_ButResumedStillShows()
        {
            var r = ConvoyFixtures.Make(); var v = NewView(); v.Bind(r); v.Tick(1f / 60f, r, 0);
            Assert.That(r.ResumesLeft, Is.EqualTo(0));
            v.OnSim(new HlEvent { Type = HlEv.Checkpoint, A = 1, B = 1 }, r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.ToastText, Is.Empty, "no CHECKPOINT toast");
            v.OnSim(new HlEvent { Type = HlEv.Checkpoint, A = 1, B = 1, V = 1f }, r); v.Tick(1f / 60f, r, 0);
            Assert.That(v.Hud.ToastText, Is.EqualTo("RESUMED"));
        }

        [Test] public void EdgePoint_LiesOnTheEdge()
        {
            var half = new Vector2(960f, 540f);
            var p = MissionHudText.EdgePoint(new Vector2(1f, 0f), half, 70f); Assert.That(p.x, Is.EqualTo(890f).Within(0.01f)); Assert.That(p.y, Is.EqualTo(0f).Within(0.01f));
            p = MissionHudText.EdgePoint(new Vector2(0f, -1f), half, 70f); Assert.That(p.y, Is.EqualTo(-470f).Within(0.01f));
            p = MissionHudText.EdgePoint(Vector2.zero, half, 70f); Assert.That(p.y, Is.GreaterThan(0f), "no direction: up");
        }

        // ---- the layout

        [TestCase(1920, 1080), TestCase(1920, 1200), TestCase(2520, 1080)]
        public void Box_ClearsTheOtherHudPieces(int w, int h)
        {
            var canvas = new Vector2(w, h);
            foreach (bool coop in new[] { false, true })
            {
                var box = MissionHudText.BoxRect(canvas, coop);
                Assert.That(box.yMax, Is.LessThanOrEqualTo(h - 16f + 0.01f).And.GreaterThanOrEqualTo(h - 150f - 0.01f), "between y 16 and 150 from the top");
                Assert.That(box.yMin, Is.GreaterThanOrEqualTo(h - 150f - 0.01f));
                var busy = new List<Rect>();
                // GDD-D272: the plate no longer draws (the OBJECTIVES box carries it); its rect still clears both columns, co-op or not
                HlHud.BusyFor(canvas, new HlHud.HudUp { Vitals = true, Scrap = true, Coop = coop, Box = Hardlight.Runtime.Ui.ObjectivesBox.MaxH }, busy);
                foreach (var b in busy) Assert.That(box.Overlaps(b), Is.False, "the mission strip clears " + b + " at " + w + "x" + h + (coop ? " co-op" : ""));
                Assert.That(box.center.x, Is.EqualTo(w * 0.5f).Within(0.01f), "centred, co-op or not (no partner card)");
                Assert.That(box.Overlaps(HlHud.VitalsRect(canvas)), Is.False);
            }
        }
    }
}
