using System;
using System.Reflection;
using Hardlight.Runtime.Feel;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;

namespace Hardlight.Runtime
{
    // Tells AudioGate when a Test Runner run is active, so automated EditMode and PlayMode runs are silent (kr0 2026-11-13). The flag lives in
    // SessionState so it survives the domain reload a PlayMode run makes; a run that died without RunFinished is cleared on the next reload.
    [InitializeOnLoad]
    static class AudioGateTestHook
    {
        const string Key = "hl.audio.testRun";

        static AudioGateTestHook()
        {
            bool on = false;
            try { on = SessionState.GetBool(Key, false) && RunActive(); }
            finally { if (!on) SessionState.EraseBool(Key); AudioGate.TestRun = on; }   // anything doubtful: never leave the Editor muted
            Api().RegisterCallbacks(new Callbacks());
        }

        static TestRunnerApi Api() => UnityEngine.ScriptableObject.CreateInstance<TestRunnerApi>();

        // TestRunnerApi.IsRunActive is internal; when it cannot be read, assume no run (unmuted) rather than a stuck mute.
        static bool RunActive()
        {
            try
            {
                var m = typeof(TestRunnerApi).GetMethod("IsRunActive", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                return m != null && (bool)m.Invoke(null, null);
            }
            catch (Exception) { return false; }
        }

        sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { SessionState.SetBool(Key, true); AudioGate.TestRun = true; }
            public void RunFinished(ITestResultAdaptor result) { try { SessionState.EraseBool(Key); } finally { AudioGate.TestRun = false; } }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
