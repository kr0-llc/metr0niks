using System.Collections;
using System.IO;
using Hardlight.Lab;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Hardlight.LabTests
{
    // The Showroom scene as kr0 meets it, menu included (UI Toolkit, read from its resolved styles and drawn to a RenderTexture).
    // Any error or exception logged while these run fails them (Unity's default): that is the zero-console-errors check.
    public class ShowroomPlayTests
    {
        const string ShowroomPath = "Assets/Scenes/HardlightShowroom.unity";
        ShowroomApp app; ShowroomUi ui;
        InputTestFixture fx; Mouse mouse; Keyboard kb;

        [SetUp] public void SetUp() { ShowroomApp.Draft = ""; }

        [TearDown]
        public void TearDown()
        {
            if (fx != null) { fx.TearDown(); fx = null; }
            ShowroomApp.Draft = "";
            Time.timeScale = 1f;
        }

        void StartInput()
        {
            fx = new InputTestFixture(); fx.Setup();
            kb = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
        }

        IEnumerator Load(string path)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                path, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 4; i++) yield return null;
        }

        // The Game view of a test run is 640 x 480 by default; the menu is meant for 1080p, so ask for that size.
        static void BigScreen()
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "lab");
#endif
        }

        IEnumerator LoadShowroom()
        {
            BigScreen();
            yield return null; yield return null;
            yield return Load(ShowroomPath);
            app = Object.FindFirstObjectByType<ShowroomApp>();
            Assert.NotNull(app, "HardlightShowroom.unity has no ShowroomApp");
            ui = app.Ui;
        }

        // Lay the menu out at a size by drawing the panel to a RenderTexture of that size.
        IEnumerator LayoutAt(int w, int h, bool noteOpen = false)
        {
            var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            ui.Settings.targetTexture = rt; ui.Settings.clearColor = true;
            app.NoteOpen = noteOpen;
            for (int i = 0; i < 6; i++) yield return null;
        }

        void EndLayout()
        {
            var rt = ui.Settings.targetTexture; ui.Settings.targetTexture = null; ui.Settings.clearColor = false;
            if (rt != null) { rt.Release(); Object.Destroy(rt); }
            app.NoteOpen = false;
        }

        static bool Inside(Rect inner, Rect outer, float tol = 1f) =>
            inner.xMin >= outer.xMin - tol && inner.xMax <= outer.xMax + tol && inner.yMin >= outer.yMin - tol && inner.yMax <= outer.yMax + tol;

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        IEnumerator ClickOn(VisualElement e)
        {
            var screen = ui.ToScreen(e.worldBound.center);
            fx.Move(mouse.position, screen); yield return null; yield return null;
            fx.Press(mouse.leftButton); yield return null; fx.Release(mouse.leftButton); yield return null; yield return null;
        }

        // ---- the scene

        [UnityTest]
        public IEnumerator TheShowroomLoadsWithNoRunnerNoRaidAndNoEnemies()
        {
            yield return LoadShowroom();
            Assert.That(Object.FindFirstObjectByType<HlRunner>(), Is.Null, "a runner would build the district and a raid");
            Assert.That(HlRunner.Instance, Is.Null);
            Assert.That(Object.FindFirstObjectByType<DistrictView>(), Is.Null); Assert.That(Object.FindFirstObjectByType<ActorViews>(), Is.Null);
            Assert.That(Object.FindObjectsByType<EnemyView>(FindObjectsInactive.Include), Has.Length.EqualTo(0), "entry 0 is the Breaker");
            Assert.That(Camera.main, Is.Not.Null); Assert.That(app.Entries.Count, Is.GreaterThanOrEqualTo(17));
            Assert.That(app.Cam.AutoRotate, Is.False, "auto-rotate starts off");
        }

        [UnityTest]
        public IEnumerator EveryAssetAndEveryClipSelectsAndMeasures()
        {
            yield return LoadShowroom();
            for (int i = 0; i < app.Entries.Count; i++)
            {
                app.Select(i);
                yield return null;
                var e = app.Entries[i];
                Assert.That(app.Stats.Ok, Is.True, e.Name + " has no visible mesh");
                Assert.That(app.Stats.Tris, Is.GreaterThan(0), e.Name); Assert.That(app.Stats.Bounds.size.magnitude, Is.GreaterThan(0.5f), e.Name);
                Assert.That(ui.AssetRows.Count, Is.EqualTo(app.Entries.Count));
                if (!e.Assembled) { Assert.That(app.Native.Ok, Is.True, e.Name); Assert.That(ui.ClipRows.Count, Is.EqualTo(0)); continue; }
                Assert.That(ui.ClipRows.Count, Is.EqualTo(app.Anim.Clips.Length), e.Name);
                for (int c = 0; c < app.Anim.Clips.Length; c++)
                {
                    app.SelectClip(c); yield return null; yield return null;
                    app.Anim.Step(1); yield return null; app.Anim.Hold(0.7f); yield return null; app.Anim.Play();
                }
                app.Anim.Speed = 0.1f; yield return null; app.Anim.Speed = 2f; yield return null; app.Anim.Loop = false;
                yield return Frames(4);
                app.Anim.Loop = true; app.Anim.Speed = 1f;
            }
        }

        [UnityTest]
        public IEnumerator TripoOffShowsThePrimitiveRigsAndOnBringsThemBack_AndTDoesNothingOnAPart()
        {
            yield return LoadShowroom();
            app.Select(0);
            var on = app.Stats.Tris;
            app.SetTripo(false); yield return null;
            int off = app.Stats.Tris;
            app.SetTripo(true); yield return null;
            Assert.That(off, Is.GreaterThan(0)); Assert.That(app.Stats.Tris, Is.EqualTo(on));
            app.Select(7);
            Assert.That(app.Entries[7].Animated, Is.False);
            bool before = TripoKit.Enabled; app.ToggleTripo();
            Assert.That(TripoKit.Enabled, Is.EqualTo(before), "T is for the assembled rigs only");
            yield return Frames(2);
            Assert.That(ui.Buttons["Tripo"].enabledSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator TheNoteCarriesTheAssetTheClipAndTheCamera()
        {
            yield return LoadShowroom();
            app.Select(0); app.SelectClip(2); app.Anim.Hold(0.5f); app.Anim.Speed = 0.5f;
            app.Cam.Yaw = 77f; yield return null;
            string t = LabNotes.Format(app.MakeNote("feels floaty"));
            Assert.That(t, Does.Contain(app.Entries[0].Name).And.Contain("breaker-torso.glb").And.Contain(app.Anim.CurrentClip.Name).And.Contain("at 0.50 s").And.Contain("speed 0.5").And.Contain("yaw 77").And.Contain("held pose approximate"));
        }

        // ---- the menu, read from what UI Toolkit resolved

        public static Vector2Int[] Sizes = { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) };

        [UnityTest]
        public IEnumerator TheMenuFitsAtEveryResolutionWithReadableText([ValueSource(nameof(Sizes))] Vector2Int size)
        {
            yield return LoadShowroom();
            yield return LayoutAt(size.x, size.y);
            float sc = ui.PanelScale;
            var root = ui.Root.worldBound;
            Assert.That(root.width * sc, Is.EqualTo(size.x).Within(2f), "panel width");
            Assert.That(root.height * sc, Is.EqualTo(size.y).Within(2f), "panel height");
            var col = ui.Column.worldBound;
            Assert.That(col.width / root.width, Is.InRange(0.24f, 0.30f), "the column is about 26% of the width");
            Assert.That(Inside(col, root), Is.True, "column on screen"); Assert.That(Inside(ui.HelpBar.worldBound, root), Is.True, "help bar on screen");
            foreach (var child in ui.Column.Children())
                if (child.resolvedStyle.display != DisplayStyle.None) Assert.That(Inside(child.worldBound, col), Is.True, $"{child.name} {child.worldBound} outside the column {col}");
            var kids = new System.Collections.Generic.List<VisualElement>(); foreach (var ch in ui.Column.Children()) if (ch.resolvedStyle.display != DisplayStyle.None) kids.Add(ch);
            for (int i = 0; i < kids.Count; i++) for (int j = i + 1; j < kids.Count; j++)
                Assert.That(kids[i].worldBound.yMax, Is.LessThanOrEqualTo(kids[j].worldBound.yMin + 1f), $"column rows overlap: {kids[i].name} {kids[i].worldBound} and {kids[j].name} {kids[j].worldBound} at {size}");
            Assert.That(ui.Approx.worldBound.yMin, Is.GreaterThanOrEqualTo(ui.Clips.worldBound.yMax - 1f), "the held-pose note sits under the clip list at " + size);
            // text is at least 18 px on screen
            foreach (var l in new[] { ui.Title, ui.Info, ui.Status, ui.Approx, ui.TimeLabel, ui.TurnLabel })
                Assert.That(ui.PixelFont(l), Is.GreaterThanOrEqualTo(18f - 0.01f), l.name + " font");
            Assert.That(ui.PixelFont(ui.AssetRows[0]), Is.GreaterThanOrEqualTo(18f)); Assert.That(ui.PixelFont(ui.ClipRows[0]), Is.GreaterThanOrEqualTo(18f));
            foreach (var b in ui.Buttons.Values) { Assert.That(ui.PixelFont(b), Is.GreaterThanOrEqualTo(18f), b.text); Assert.That(Inside(b.worldBound, col), Is.True, b.text + " inside the column"); }
            foreach (var c in ui.HelpBar.Children())
            {
                Assert.That(c.worldBound.yMax, Is.LessThanOrEqualTo(ui.HelpBar.worldBound.yMax + 1f), "key bar text is not cut off");
                Assert.That(ui.PixelFont(c), Is.GreaterThanOrEqualTo(18f));
            }
            var a = ui.Assets.worldBound; var cl = ui.Clips.worldBound;
            Assert.That(a.height, Is.GreaterThanOrEqualTo(3 * ShowroomUi.RowH), "asset list shows at least 3 rows");
            Assert.That(cl.height, Is.GreaterThanOrEqualTo(3 * ShowroomUi.RowH), "clip list shows at least 3 rows");
            Assert.That(a.Overlaps(cl), Is.False, "the two lists do not sit on top of each other");
            Assert.That(Inside(a, col) && Inside(cl, col), Is.True);
            if (size.y >= 1080) Assert.That(ui.PixelFont(ui.AssetRows[0]), Is.GreaterThanOrEqualTo(20f), "20 px or more at 1080p");
            Assert.That(ui.Assets.contentContainer.layout.height, Is.GreaterThanOrEqualTo(ui.Assets.contentViewport.layout.height - 1f), "asset list content fills its viewport at " + size);
            // the note box, open, stays on screen
            app.NoteOpen = true; yield return Frames(3);
            Assert.That(Inside(ui.NoteBox.worldBound, root), Is.True, "note box on screen at " + size);
            foreach (var c in ui.NoteBox.Children()) Assert.That(Inside(c.worldBound, ui.NoteBox.worldBound), Is.True, "note box child " + c.name);
            EndLayout();
        }

        [UnityTest]
        public IEnumerator ClickingAnAssetRowAndAClipRowSelectsThem()
        {
            StartInput();
            yield return LoadShowroom();
            yield return null;
            yield return ClickOn(ui.AssetRows[3]);
            Assert.That(app.Selected, Is.EqualTo(3), "a click on an asset row selects it");
            Assert.That(ui.ClipRows.Count, Is.EqualTo(app.Anim.Clips.Length));
            yield return ClickOn(ui.ClipRows[2]);
            Assert.That(app.Anim.ClipIndex, Is.EqualTo(2), "a click on a clip row selects it");
            yield return ClickOn(ui.AssetRows[6]);
            Assert.That(app.Selected, Is.EqualTo(6)); Assert.That(ui.ClipRows.Count, Is.EqualTo(0), "a static mesh has no clips");
            yield return ClickOn(ui.AssetRows[0]);
            Assert.That(app.Selected, Is.EqualTo(0)); Assert.That(ui.ClipRows.Count, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator ADragThatStartsOnThePanelNeverMovesTheCameraAndOverThePanelTheWheelDoesNotZoom()
        {
            StartInput();
            yield return LoadShowroom();
            yield return null;
            float yaw = app.Cam.Yaw, dist = app.Cam.Distance;
            var onPanel = ui.ToScreen(ui.Column.worldBound.center);
            var inView = ui.ToScreen(new Vector2(ui.Root.worldBound.xMax * 0.7f, ui.Root.worldBound.yMax * 0.4f));
            Assert.That(ui.OverUi(onPanel), Is.True); Assert.That(ui.OverUi(inView), Is.False);
            fx.Move(mouse.position, onPanel); yield return null; yield return null;
            fx.Press(mouse.leftButton); yield return null;
            fx.Move(mouse.position, inView); yield return null; yield return null;            // dragged out over the 3D view while still held
            fx.Release(mouse.leftButton); yield return null;
            Assert.That(app.Cam.Yaw, Is.EqualTo(yaw).Within(0.01f), "a drag that began on the panel does not orbit");
            fx.Move(mouse.position, onPanel); yield return null; yield return null;
            fx.Set(mouse.scroll, new Vector2(0, 120)); yield return null; yield return null;
            Assert.That(app.Cam.Distance, Is.EqualTo(dist).Within(0.01f), "the wheel over the panel scrolls the lists, not the camera");
            fx.Set(mouse.scroll, Vector2.zero); fx.Move(mouse.position, inView); yield return null; yield return null;
            fx.Press(mouse.leftButton); yield return null; fx.Move(mouse.position, inView + new Vector2(80, 0)); yield return null; yield return null; fx.Release(mouse.leftButton); yield return null;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(app.Cam.Yaw, yaw)), Is.GreaterThan(0.5f), "a drag in the 3D view orbits");
        }

        [UnityTest]
        public IEnumerator TheBreakerStartsFacingTheCameraWithNoTurnAround()
        {
            yield return LoadShowroom();
            app.Select(0); app.SelectClip(0);
            yield return null;
            var rig = app.Anim.Rig;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(rig.LegYaw, app.Anim.Turn)), Is.LessThan(1f), "the legs start on the facing yaw (no turn-round)");
            for (int frame = 0; frame < 3; frame++)
            {
                var toCam = app.Camera.transform.position - app.Anim.Root.transform.position; toCam.y = 0; toCam.Normalize();
                var fwd = rig.TorsoYaw.forward; fwd.y = 0; fwd.Normalize();
                var legs = rig.transform.forward; legs.y = 0; legs.Normalize();
                Assert.That(Vector3.Dot(fwd, toCam), Is.GreaterThan(0.7f), "torso faces the camera on frame " + frame);
                Assert.That(Vector3.Dot(legs, toCam), Is.GreaterThan(0.7f), "legs face the camera on frame " + frame);
                yield return null;
            }
            yield return new WaitForSeconds(1f);
            var tc = app.Camera.transform.position - app.Anim.Root.transform.position; tc.y = 0; tc.Normalize();
            var f2 = rig.TorsoYaw.forward; f2.y = 0; f2.Normalize();
            Assert.That(Vector3.Dot(f2, tc), Is.GreaterThan(0.7f), "still facing it a second later");
            app.Select(2); yield return null; app.Select(0); yield return null;
            var rig2 = app.Anim.Rig; var tc2 = app.Camera.transform.position - app.Anim.Root.transform.position; tc2.y = 0; tc2.Normalize();
            var f3 = rig2.TorsoYaw.forward; f3.y = 0; f3.Normalize();
            Assert.That(Vector3.Dot(f3, tc2), Is.GreaterThan(0.7f));
        }

        [UnityTest]
        public IEnumerator TheTurnSliderWorksWhileHeldAndTheEnemyFollowsIt()
        {
            yield return LoadShowroom();
            app.Select(2);                                        // the police walker
            app.SelectClip(0); app.Anim.Hold(0.5f); yield return Frames(3);
            var view = Object.FindFirstObjectByType<EnemyView>();
            Assert.NotNull(view);
            float before = view.transform.eulerAngles.y;
            app.Anim.Turn = 90f; yield return Frames(3);
            Assert.That(Mathf.DeltaAngle(before, view.transform.eulerAngles.y), Is.EqualTo(90f).Within(2f), "turned while held");
            Assert.That(app.Anim.Playing, Is.False);
        }

        [UnityTest]
        public IEnumerator PickingAnAssetKeepsTheClipWhenTheNewRigHasOneOfTheSameName()
        {
            yield return LoadShowroom();
            app.Select(2);                                        // walker
            int charge = System.Array.FindIndex(app.Anim.Clips, c => c.Name == "Charge");
            app.SelectClip(charge); app.Select(3);                // the Elite walker has the same clips
            Assert.That(app.Anim.CurrentClip.Name, Is.EqualTo("Charge"));
            app.Select(1);                                        // the drone has no "Charge"
            Assert.That(app.Anim.ClipIndex, Is.EqualTo(0));
        }

        // ---- scenes

        [UnityTest]
        public IEnumerator F10KeepsAnUnsavedNoteAsADraftAndAsksFirst()
        {
            StartInput();
            yield return LoadShowroom();
            ShowroomApp.Draft = "the shin is flat";
            fx.Press(kb.f10Key); yield return null; fx.Release(kb.f10Key); yield return null; yield return null;
            Assert.That(Object.FindFirstObjectByType<ShowroomApp>(), Is.Not.Null, "the first F10 only warns");
            Assert.That(app.Status, Does.Contain("unsaved note"));
            fx.Press(kb.f10Key); yield return null; fx.Release(kb.f10Key);
            yield return Frames(8);
            Assert.That(Object.FindFirstObjectByType<HlRunner>(), Is.Not.Null, "the second F10 leaves");
            Assert.That(ShowroomApp.Draft, Is.EqualTo("the shin is flat"), "the draft is kept");
            Assert.That(LabScenes.Load(LabScenes.Showroom), Is.True);
            yield return Frames(8);
            app = Object.FindFirstObjectByType<ShowroomApp>(); Assert.NotNull(app);
            Assert.That(app.NoteOpen, Is.True); Assert.That(app.Ui.Note.value, Is.EqualTo("the shin is flat"), "the draft is back in the box");
        }

        [UnityTest]
        public IEnumerator F10GoesToTheSandboxAndF10ComesBack()
        {
            StartInput();
            yield return LoadShowroom();
            fx.Press(kb.f10Key); yield return null; fx.Release(kb.f10Key);
            yield return Frames(8);
            Assert.That(Object.FindFirstObjectByType<HlRunner>(), Is.Not.Null); Assert.That(Object.FindFirstObjectByType<LabPanel>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<ShowroomApp>(), Is.Null);
            fx.Press(kb.f10Key); yield return null; fx.Release(kb.f10Key);
            yield return Frames(8);
            Assert.That(Object.FindFirstObjectByType<ShowroomApp>(), Is.Not.Null); Assert.That(Object.FindFirstObjectByType<HlRunner>(), Is.Null);
        }

        // With SHOWROOM_SHOTS=1: the real menu over the 3D view, drawn at three sizes, saved to art/hardlight/showroom-ui-*.png
        [UnityTest]
        public IEnumerator SavesPicturesOfTheMenuWhenAsked()
        {
            if (System.Environment.GetEnvironmentVariable("SHOWROOM_SHOTS") != "1") Assert.Ignore("set SHOWROOM_SHOTS=1 to save images");
            yield return LoadShowroom();
            string dir = Path.Combine(LabPaths.Root, "art", "hardlight");
            app.Select(0); app.SelectClip(1);
            foreach (var s in Sizes)
            {
                string p = Path.Combine(dir, $"showroom-ui-{s.x}x{s.y}.png");
                yield return app.CaptureComposite(s.x, s.y, p);
                Assert.That(File.Exists(p), Is.True);
            }
            app.Select(2); app.NoteOpen = true; ShowroomApp.Draft = "the walker legs look stiff when it charges";
            app.Ui.SetNote(ShowroomApp.Draft);
            yield return app.CaptureComposite(1920, 1080, Path.Combine(dir, "showroom-ui-note-1920x1080.png"));
            app.NoteOpen = false; app.Select(8);
            yield return app.CaptureComposite(1920, 1080, Path.Combine(dir, "showroom-ui-part-1920x1080.png"));
        }
    }
}
