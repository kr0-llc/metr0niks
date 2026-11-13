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
            bool on = SessionState.GetBool(Key, false);
            if (on && !RunActive()) { on = false; SessionState.EraseBool(Key); }
            AudioGate.TestRun = on;
            Api().RegisterCallbacks(new Callbacks());
        }

        static TestRunnerApi Api() => UnityEngine.ScriptableObject.CreateInstance<TestRunnerApi>();

        // TestRunnerApi.IsRunActive is internal; when it cannot be read, trust the flag.
        static bool RunActive()
        {
            var m = typeof(TestRunnerApi).GetMethod("IsRunActive", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            try { return m == null || (bool)m.Invoke(null, null); } catch (Exception) { return true; }
        }

        sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { SessionState.SetBool(Key, true); AudioGate.TestRun = true; }
            public void RunFinished(ITestResultAdaptor result) { SessionState.EraseBool(Key); AudioGate.TestRun = false; }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
