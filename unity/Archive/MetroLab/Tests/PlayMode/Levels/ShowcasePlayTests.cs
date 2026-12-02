using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Metr0niks.MetroLab.Levels.PlayTests
{
    // Showcase Street in Play (metrolab-tdd.md section 7): pick it from the picker, the street is ready, [ ] J L V answer to real key events,
    // the walk moves a mech-height eye at 8 m/s on the macro nav, swaps leave nothing behind, no console error.
    [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
    public class ShowcasePlayTests
    {
        MetroLevelHost host;
        int errors; string firstError; Keyboard kb; bool addedKeyboard;

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) { errors++; if (firstError == null) firstError = msg; }
        }

        [UnitySetUp] public IEnumerator Load()
        {
            errors = 0; firstError = null; Application.logMessageReceived += OnLog;
            Application.runInBackground = true;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/MetroLab/Scenes/MetroLab.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield break;
#endif
            host = Object.FindFirstObjectByType<MetroLevelHost>();
            Assert.IsNotNull(host);
            kb = Keyboard.current; addedKeyboard = false;
            if (kb == null) { kb = InputSystem.AddDevice<Keyboard>(); addedKeyboard = true; }
            yield return WaitReady(30f);
        }

        [UnityTearDown] public IEnumerator Unload()
        {
            Application.logMessageReceived -= OnLog;
            Assert.AreEqual(0, errors, "console errors: " + firstError);
            if (host != null) Object.Destroy(host.gameObject);
            if (addedKeyboard && kb != null) InputSystem.RemoveDevice(kb);
            yield return null; yield return null;
        }

        IEnumerator WaitReady(float seconds)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!host.Ready && Time.realtimeSinceStartup - t0 < seconds) yield return null;
            Assert.IsTrue(host.Ready, "the level is built: " + (host.Current != null ? host.Current.Name : "none"));
        }

        IEnumerator Swap(int level)
        {
            host.Load(level);
            yield return null;
            yield return WaitReady(90f);
            Assert.AreEqual(level, host.Index);
            for (int i = 0; i < 10; i++) yield return null;
        }

        // A real key press: a state event with the key down for a frame, then up.
        IEnumerator Press(Key key, int frames = 2)
        {
            InputSystem.QueueStateEvent(kb, new KeyboardState(key));
            for (int i = 0; i < frames; i++) yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(kb, new KeyboardState(key));
            for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < seconds;) yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        ShowcaseLevel Level => (ShowcaseLevel)host.Levels[MetroLevelHost.Showcase];

        [UnityTest] public IEnumerator Picker_LoadsShowcaseStreet_AndItIsReady()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level;
            Assert.AreSame(lv, host.Current);
            Assert.IsNotNull(lv.Plan); Assert.IsNotNull(lv.Plan.Gallery);
            Assert.AreEqual(2816, lv.Plan.SizeX); Assert.AreEqual(1024, lv.Plan.SizeZ);
            Assert.AreEqual(20, lv.Stops.Count); Assert.AreEqual(0, lv.Stop);
            Assert.IsFalse(lv.HasSeed);
            var cam = lv.Cam.transform.position;
            var e = ShowcaseLevel.EyeAt(lv.Plan, lv.Stops[0]);
            Assert.AreEqual(e.x, cam.x, .5f); Assert.AreEqual(e.y, cam.y, .5f); Assert.AreEqual(e.z, cam.z, .5f, "the camera starts at the first stop's eye shot");
            StringAssert.Contains("Showcase Street", host.HeadText);
        }

        [UnityTest] public IEnumerator BracketKeys_StepTheStops_AndWrap_AndLeaveTheSeedAlone()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level; int seed = lv.Seed;
            yield return Press(Key.RightBracket);
            Assert.AreEqual(1, lv.Stop);
            var s = lv.Stops[1]; var e = ShowcaseLevel.EyeAt(lv.Plan, s);
            Assert.AreEqual(e.x, lv.Cam.transform.position.x, .5f, "the eye shot of the next stop");
            yield return Press(Key.LeftBracket); yield return Press(Key.LeftBracket);
            Assert.AreEqual(19, lv.Stop, "[ wraps to the last stop");
            yield return Press(Key.RightBracket);
            Assert.AreEqual(0, lv.Stop, "] wraps to the first");
            Assert.AreEqual(seed, lv.Seed, "no seed here");
            yield return Press(Key.R);
            Assert.AreEqual(2816, lv.Plan.SizeX, "R does nothing: the street is hand-laid");
        }

        [UnityTest] public IEnumerator DigitKeys_GiveTheFiveShots()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level; var t = lv.Cam.transform;
            yield return Press(Key.Digit3);
            Assert.Greater(t.position.y, 400f, "the overview is high");
            yield return Press(Key.Digit4);
            Assert.Less(t.position.x, 440f, "the street's start"); Assert.Less(t.position.y, 30f);
            yield return Press(Key.Digit5);
            Assert.Greater(t.position.x, 1860f, "the street's end");
            yield return Press(Key.Digit2);
            var hero = ShowcaseLevel.HeroAt(lv.Plan, lv.Stops[lv.Stop]);
            Assert.AreEqual(hero.z, t.position.z, .5f, "the hero shot of the stop");
            yield return Press(Key.Digit1);
            var eye = ShowcaseLevel.EyeAt(lv.Plan, lv.Stops[lv.Stop]);
            Assert.AreEqual(eye.z, t.position.z, .5f, "the eye shot of the stop");
        }

        [UnityTest] public IEnumerator V_WalksAtAMechsEye_AtEightMetresASecond_OnTheStreet()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level; var cam = lv.Cam.GetComponent<MetroCamera>(); var t = cam.transform;
            yield return Press(Key.RightBracket);   // stop 1: the terminal, standing in the lane
            yield return Press(Key.V);
            Assert.IsTrue(lv.Walking);
            var s = lv.Stops[lv.Stop];
            Assert.AreEqual(s.StandX, t.position.x, .6f); Assert.AreEqual(s.StandZ, t.position.z, .6f);
            Assert.AreEqual(ShowcaseWalk.Eye, t.position.y, .01f, "a mech's eye: 5.8 m on flat ground");
            var p0 = t.position; float t0 = Time.realtimeSinceStartup;
            yield return Hold(Key.W, 1f);
            float dt = Time.realtimeSinceStartup - t0;
            float moved = Vector3.Distance(new Vector3(p0.x, 0, p0.z), new Vector3(t.position.x, 0, t.position.z));
            Assert.Greater(moved, 4f, "it walks: about 8 m in a second");
            Assert.LessOrEqual(moved, ShowcaseWalk.Speed * (dt + .25f), "never faster than 8 m/s");
            Assert.AreEqual(ShowcaseWalk.Eye, t.position.y, .01f);
            yield return Press(Key.V);
            Assert.IsFalse(lv.Walking, "V again leaves the walk");
        }

        [UnityTest] public IEnumerator Walk_IsStoppedByTheWestWall()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level; var cam = lv.Cam.GetComponent<MetroCamera>(); var t = cam.transform;
            yield return Press(Key.V);
            cam.Yaw = 270; t.rotation = Quaternion.Euler(0, 270, 0);   // west, down the street toward the closing wall at x 384 to 400
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W));
            float t0 = Time.realtimeSinceStartup;
            while (t.position.x > 412f && Time.realtimeSinceStartup - t0 < 8f) yield return null;   // 24 m to the wall at 8 m/s: about 2 s
            for (int i = 0; i < 60; i++) yield return null;                                      // keep pushing against it
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;
            Assert.GreaterOrEqual(t.position.x, 400f, "the wall closes the street");
            Assert.LessOrEqual(t.position.x, 412f);
        }

        // GF-1: V used to start facing the stop's eye shot, so the first W walked into the kerb.
        [UnityTest] public IEnumerator V_FacesDownTheStreet_AndTheFirstWalkGoesAlongIt()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level; var t = lv.Cam.transform;
            yield return Press(Key.RightBracket); yield return Press(Key.V);
            Assert.Greater(t.forward.x, .98f, "facing +x, down the street");
            Assert.AreEqual(0f, t.forward.y, .02f, "level");
            float x0 = t.position.x, z0 = t.position.z;
            yield return Hold(Key.W, 3f);
            Assert.Greater(t.position.x - x0, 12f, "the first W walks along the street");
            Assert.Less(Mathf.Abs(t.position.z - z0), 6f, "and stays in its lane, no kerb to grind on");
        }

        // GF-5: a marker dropped before a swap used to land at the plot's south edge, before the level moved the camera to its first stop.
        [UnityTest] public IEnumerator Marker_DroppedBeforeASwap_LandsNearTheStreetsFirstShot()
        {
            yield return Swap(MetroLevelHost.City);
            host.DropMarker(); Assert.IsTrue(host.MarkerOn);
            yield return Swap(MetroLevelHost.Showcase);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsTrue(host.Marker.activeSelf, "still on after the swap");
            var m = host.Marker.transform.position; var cam = Level.Cam.transform.position;
            Assert.Less(Vector3.Distance(m, cam), 80f, "in front of the camera, not at the plot's edge: " + m);
            Assert.Greater(m.x, 380f); Assert.Less(m.x, 1920f); Assert.Greater(m.z, 300f);
        }

        // GF-6, M4: a standing 6.5 m mech outline at every stop.
        [UnityTest] public IEnumerator EveryStop_HasAMechOutline_6_5mTall_NearItsRow()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level;
            Assert.AreEqual(lv.Stops.Count, lv.Outlines.Count, "one outline a stop");
            for (int i = 0; i < lv.Stops.Count; i++)
            {
                var o = lv.Outlines[i]; var s = lv.Stops[i];
                Assert.IsNotNull(o); Assert.IsTrue(o.activeInHierarchy);
                Assert.AreEqual(LevelMarker.Height, LevelMarker.OutlineHeight(o), .02f);
                var want = ShowcaseLevel.OutlineAt(lv.Plan, s);   // on the eye shot's line of sight, inside its frame (EditMode checks the frustum)
                Assert.Less(Vector3.Distance(o.transform.position, want), .05f, $"stop {s.Row}: the outline stands where the eye shot frames it");
            }
        }

        [UnityTest] public IEnumerator JAndL_OpenTheListAndTheLabels()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var lv = Level;
            Assert.IsFalse(lv.ShowList); Assert.IsFalse(lv.ShowLabels);
            yield return Press(Key.J); Assert.IsTrue(lv.ShowList);
            yield return Press(Key.L); Assert.IsTrue(lv.ShowLabels);
            yield return null; yield return null;   // the GUI draws both without an error
            yield return Press(Key.J); yield return Press(Key.L);
            Assert.IsFalse(lv.ShowList); Assert.IsFalse(lv.ShowLabels);
        }

        [UnityTest] public IEnumerator ThreeSwaps_LeaveOneCamera_OneListener_OneRunner_AndNoStrays()
        {
            var baseline = new List<string>(); foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects()) baseline.Add(go.name);
            baseline.Sort();
            foreach (int level in new[] { MetroLevelHost.Showcase, MetroLevelHost.City, MetroLevelHost.Showcase, MetroLevelHost.Sandbox, MetroLevelHost.Showcase })
            {
                yield return Swap(level);
                int cams = 0; foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.enabled) cams++;
                Assert.AreEqual(1, cams, "enabled cameras in " + host.Current.Name);
                int ears = 0; foreach (var a in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude)) if (a.enabled) ears++;
                Assert.AreEqual(1, ears, "listeners in " + host.Current.Name);
                int runners = Object.FindObjectsByType<MetroLabRunner>(FindObjectsInactive.Include).Length;
                Assert.AreEqual(level == MetroLevelHost.Showcase || level == MetroLevelHost.City ? 1 : 0, runners, "MetroLabRunner in " + host.Current.Name);
                var now = new List<string>(); foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects()) now.Add(go.name);
                now.Sort();
                CollectionAssert.AreEqual(baseline, now, "nothing stands outside the host in " + host.Current.Name);
                int roots = 0; foreach (Transform tr in host.transform) if (tr.name.StartsWith("level ")) roots++;
                Assert.AreEqual(1, roots, "one level root");
            }
        }

        [UnityTest] public IEnumerator SwapBackToTheStreet_StartsAtTheFirstStop_NotWalking()
        {
            yield return Swap(MetroLevelHost.Showcase);
            yield return Press(Key.RightBracket); yield return Press(Key.V);
            Assert.IsTrue(Level.Walking);
            yield return Swap(MetroLevelHost.Sandbox);
            yield return Swap(MetroLevelHost.Showcase);
            Assert.IsFalse(Level.Walking); Assert.AreEqual(0, Level.Stop);
            Assert.IsNull(Level.Cam.GetComponent<MetroCamera>().WalkStep, "the fly camera is free again");
        }

        [UnityTest] public IEnumerator Swap_IntoShowcase_IsReadyInUnderASecond()
        {
            yield return Swap(MetroLevelHost.Sandbox);
            float t0 = Time.realtimeSinceStartup;
            host.Load(MetroLevelHost.Showcase);
            yield return null; yield return WaitReady(30f);
            Assert.Less(Time.realtimeSinceStartup - t0, 1f, "the plan is hand-laid: a swap into the street takes under a second");
        }

        [UnityTest] public IEnumerator ShowcaseKeys_AreIgnored_WhileThePickerIsOpen()
        {
            yield return Swap(MetroLevelHost.Showcase);
            host.PickerOpen = true;
            yield return Press(Key.RightBracket); yield return Press(Key.V); yield return Press(Key.J);
            Assert.AreEqual(0, Level.Stop); Assert.IsFalse(Level.Walking); Assert.IsFalse(Level.ShowList);
            host.PickerOpen = false;
            yield return Press(Key.RightBracket);
            Assert.AreEqual(1, Level.Stop);
        }

        [UnityTest] public IEnumerator Streets_StreamChunks_AroundTheCamera()
        {
            yield return Swap(MetroLevelHost.Showcase);
            var r = Level.Runner;
            float t0 = Time.realtimeSinceStartup;
            while (r.LiveChunks < 4 && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            Assert.GreaterOrEqual(r.LiveChunks, 4, "chunks stream in around the first stop");
            Assert.Greater(r.Triangles, 1000);
        }
    }
}
