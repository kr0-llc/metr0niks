// The sim tier's own setup (not in Unity): tests read files as Unity does, relative to the project folder ("Assets/Hardlight/..."),
// so the working folder is unity/ for the whole run. No namespace: an assembly-wide SetUpFixture.
using System.IO;
using NUnit.Framework;

[SetUpFixture]
public class SimTierSetup
{
    [OneTimeSetUp]
    public void UnityProjectFolder()
    {
        var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "unity", "Assets"))) d = d.Parent;
        if (d == null) throw new DirectoryNotFoundException("unity/Assets not found above " + TestContext.CurrentContext.TestDirectory);
        Directory.SetCurrentDirectory(Path.Combine(d.FullName, "unity"));
    }
}
