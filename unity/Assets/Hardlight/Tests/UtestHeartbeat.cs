using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(Hardlight.Tests.UtestHeartbeat))]

namespace Hardlight.Tests
{
    // A line per test in a batch run's log (2026-11-23 final pass): Unity writes nothing per test in batch mode, so a shard that ran
    // longer than the sentinel's silence limit (tools/editors, 20 min) looked hung and was closed. Each started test now writes one
    // line, which also names the test a really hung shard stopped on. Batch mode only; the Editor's console stays quiet.
    public sealed class UtestHeartbeat : ITestRunCallback
    {
        public void RunStarted(ITest testsToRun) { }
        public void RunFinished(ITestResult testResults) { }
        public void TestStarted(ITest test)
        {
            if (!Application.isBatchMode || test.IsSuite) return;
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[utest] start {0}", test.FullName);
        }
        public void TestFinished(ITestResult result) { }
    }
}
