// The sim tier's stand-in for the few UnityEngine members engine-free tests touch (logging and the project folder). Anything more
// does not compile here, and tools/simtest leaves that file to the Unity tier. Never add engine behaviour: a test that needs it
// belongs in Unity.
namespace UnityEngine
{
    public static class Debug
    {
        public static void Log(object m) => System.Console.WriteLine(m);
        public static void LogWarning(object m) => System.Console.WriteLine("warning: " + m);
        public static void LogError(object m) => System.Console.Error.WriteLine("error: " + m);
        public static void LogFormat(string f, params object[] a) => System.Console.WriteLine(string.Format(f, a));
    }

    public static class Application
    {
        /// <summary>As in the Editor: the project's Assets folder (the run's working folder is unity/).</summary>
        public static string dataPath => System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Assets").Replace('\\', '/');
        public static bool isBatchMode => true;
        public static bool isEditor => false;
    }
}
