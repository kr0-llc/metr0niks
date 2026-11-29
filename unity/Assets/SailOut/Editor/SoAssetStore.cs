// SailOut: restores the paid Asset Store packs (kept out of git) from kr0's My Assets.
// Uses the Package Manager window's internal services by reflection; Unity 6000.6.
// Results go to Temp/sailout-store.txt because the store calls answer asynchronously.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;

namespace SailOut.EditorTools
{
    public static class SoAssetStore
    {
        const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        public const string Log = "Temp/sailout-store.txt";
        static Assembly Pm => typeof(UnityEditor.PackageManager.UI.Window).Assembly;
        static Type T(string n) => Pm.GetTypes().First(t => t.FullName == "UnityEditor.PackageManager.UI.Internal." + n);

        static object Service(string iface)
        {
            var c = T("ServicesContainer");
            var inst = typeof(ScriptableSingleton<>).MakeGenericType(c).GetProperty("instance", BF).GetValue(null);
            return c.GetMethod("Resolve", BF).MakeGenericMethod(T(iface)).Invoke(inst, null);
        }

        static void Write(string s) { File.AppendAllText(Log, DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); }

        /// Lists every purchase (product id, name) into the log.
        public static void ListPurchases(string search = "")
        {
            File.WriteAllText(Log, "");
            var api = Service("IAssetStoreRestAPI");
            var argsT = T("PurchasesQueryArgs");
            var args = argsT.GetConstructors(BF)[0].Invoke(new object[] { 0, 500, search, null });
            var purchasesT = T("AssetStorePurchases");
            var uiErrT = T("UIError");
            Action<object> ok = p =>
            {
                var sb = new StringBuilder();
                sb.AppendLine("total " + purchasesT.GetField("total", BF).GetValue(p));
                foreach (var info in (IEnumerable)purchasesT.GetField("list", BF).GetValue(p))
                {
                    var it = info.GetType();
                    sb.AppendLine(it.GetField("productId", BF).GetValue(info) + "\t" + it.GetField("displayName", BF).GetValue(info));
                }
                Write(sb.ToString());
            };
            Action<object> err = e => Write("ERROR " + e);
            var m = api.GetType().GetMethod("GetPurchases", BF);
            m.Invoke(api, new object[] { args, Cast(ok, typeof(Action<>).MakeGenericType(purchasesT)), Cast(err, typeof(Action<>).MakeGenericType(uiErrT)) });
            Write("asked");
        }

        /// Starts downloads of the given product ids into the Asset Store cache.
        public static void Download(params long[] ids)
        {
            var dm = Service("IAssetStoreDownloadManager");
            var opT = T("AssetStoreDownloadOperation");
            Action<object> fin = op => Write("finalized " + opT.GetProperty("productId", BF).GetValue(op) + " " + opT.GetProperty("state", BF).GetValue(op) + " " + opT.GetProperty("errorMessage", BF).GetValue(op) + " -> " + opT.GetProperty("packageNewPath", BF).GetValue(op));
            var add = dm.GetType().GetMethods(BF).First(x => x.Name == "add_onDownloadFinalized");
            add.Invoke(dm, new object[] { Cast(fin, add.GetParameters()[0].ParameterType) });
            var ok = dm.GetType().GetMethods(BF).First(x => x.Name == "Download" && x.GetParameters().Length == 1 && x.GetParameters()[0].ParameterType == typeof(System.Collections.Generic.IEnumerable<long>)).Invoke(dm, new object[] { ids.AsEnumerable() });
            Write("download started " + string.Join(",", ids) + " " + ok);
        }

        /// Progress of each download.
        public static string Status(params long[] ids)
        {
            var dm = Service("IAssetStoreDownloadManager");
            var sb = new StringBuilder();
            foreach (var id in ids)
            {
                var op = dm.GetType().GetMethods(BF).First(x => x.Name == "GetDownloadOperation").Invoke(dm, new object[] { (long?)id });
                if (op == null) { sb.AppendLine(id + " none"); continue; }
                var t = op.GetType();
                sb.AppendLine(id + " " + t.GetProperty("state", BF).GetValue(op) + " " + t.GetProperty("progressPercentage", BF).GetValue(op) + " " + t.GetProperty("errorMessage", BF).GetValue(op) + " " + t.GetProperty("packageNewPath", BF).GetValue(op));
            }
            return sb.ToString();
        }

        // Wraps an Action<object> as a strongly typed delegate of an internal type.
        static Delegate Cast(Action<object> a, Type delegateType)
        {
            var p = delegateType.GetMethod("Invoke").GetParameters()[0].ParameterType;
            var w = typeof(Box<>).MakeGenericType(p).GetConstructor(new[] { typeof(Action<object>) }).Invoke(new object[] { a });
            return Delegate.CreateDelegate(delegateType, w, w.GetType().GetMethod("Run"));
        }

        class Box<TArg>
        {
            readonly Action<object> a;
            public Box(Action<object> a) { this.a = a; }
            public void Run(TArg x) { a(x); }
        }
    }
}
