using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Metr0niks.Core;
using Hardlight.Web;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // TDD-D53 cloud save: the pure rule (HlCloud.Decide) and the store hooks, driven by a fake sink. One rule per test.
    public class HlCloudTests
    {
        sealed class Fake : IAccountSink
        {
            public int St = 2; public string Json; public double At; public readonly List<string> Pushed = new List<string>(); public int Started;
            public int State() => St; public string PendingJson() => Json; public double PendingSavedAt() => At;
            public void Push(string j) { Pushed.Add(j); } public void GameStarted() { Started++; }
        }

        const double Now = 1.8e12;   // a sane local time in ms
        static string TempDir() => Path.Combine(Path.GetTempPath(), "hl-cloud-test-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        static CampaignSave Save(int seed, int bank) { var s = CampaignSave.NewCampaign(seed); s.Bank = bank; return s; }
        static string Json(CampaignSave s) => JsonUtility.ToJson(s, true);
        static HlSaveStore Store(Fake f, string dir = null) => new HlSaveStore(dir ?? TempDir()) { Cloud = f };

        // ---- Decide

        [Test] public void Decide_NothingAnywhere() => Assert.AreEqual(CloudChoice.Nothing, HlCloud.Decide(false, 0, false, 0));
        [Test] public void Decide_LocalOnly_PushesLocal() => Assert.AreEqual(CloudChoice.PushLocal, HlCloud.Decide(true, Now, false, 0));
        [Test] public void Decide_CloudOnly_UsesCloud() => Assert.AreEqual(CloudChoice.UseCloud, HlCloud.Decide(false, 0, true, Now));
        [Test] public void Decide_CloudNewerPastSkew_UsesCloud() => Assert.AreEqual(CloudChoice.UseCloud, HlCloud.Decide(true, Now, true, Now + HlCloud.SkewMs + 1));
        [Test] public void Decide_CloudInsideSkew_KeepsLocal() => Assert.AreEqual(CloudChoice.UseLocal, HlCloud.Decide(true, Now, true, Now + HlCloud.SkewMs));
        [Test] public void Decide_LocalNewer_KeepsLocal() => Assert.AreEqual(CloudChoice.UseLocal, HlCloud.Decide(true, Now, true, Now - 5000));
        [Test] public void Decide_BadLocalClock_CountsAsNewer() => Assert.AreEqual(CloudChoice.UseLocal, HlCloud.Decide(true, 0, true, Now));

        // ---- TryAdoptCloud

        [Test] public void Adopt_ValidNewerCloud_WinsAndBacksUpTheOldLocal_AndIsWrittenLocally()
        {
            var dir = TempDir(); var local = Save(3, 10); new HlSaveStore(dir).Write(local);
            File.SetLastWriteTimeUtc(Path.Combine(dir, "player-0.json"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            var cloud = Save(9, 777);
            var f = new Fake { Json = Json(cloud), At = HlCloud.ToUtcMs(DateTime.UtcNow) };
            var st = Store(f, dir);
            var got = st.TryAdoptCloud();
            Assert.NotNull(got); Assert.AreEqual(777, got.Bank); Assert.IsTrue(st.CloudDecided);
            Assert.AreEqual(1, st.Backups().Length, "the old local file is kept");
            Assert.AreEqual(777, new HlSaveStore(dir).Load().Bank, "the adopted save is on disk");
            Assert.AreEqual(0, f.Pushed.Count, "adopting pushes nothing back");
        }

        [Test] public void Adopt_BadCloudJson_IsIgnored_WithLastError_AndStillDecides()
        {
            var dir = TempDir(); new HlSaveStore(dir).Write(Save(3, 10));
            File.SetLastWriteTimeUtc(Path.Combine(dir, "player-0.json"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            var f = new Fake { Json = "{ not a save", At = HlCloud.ToUtcMs(DateTime.UtcNow) };
            var st = Store(f, dir);
            Assert.IsNull(st.TryAdoptCloud());
            StringAssert.StartsWith("the cloud save is bad", st.LastError);
            Assert.IsTrue(st.CloudDecided);
            Assert.AreEqual(10, new HlSaveStore(dir).Load().Bank, "the local save is untouched");
        }

        [Test] public void Adopt_Guest_NeverAdoptsOrPushes()
        {
            var f = new Fake { St = 1, Json = Json(Save(9, 777)), At = Now };
            var st = Store(f);
            Assert.IsNull(st.TryAdoptCloud()); Assert.IsTrue(st.CloudDecided);
            st.Write(Save(3, 10));
            Assert.AreEqual(0, f.Pushed.Count);
        }

        [Test] public void Adopt_PageNotReady_Defers_AndDropsPushes()
        {
            var f = new Fake { St = 0 };
            var st = Store(f);
            Assert.IsNull(st.TryAdoptCloud()); Assert.IsFalse(st.CloudDecided);
            st.Write(Save(3, 10));
            Assert.AreEqual(0, f.Pushed.Count, "an early write never overwrites a newer cloud save");
            f.St = 2;
            st.TryAdoptCloud();
            Assert.IsTrue(st.CloudDecided);
        }

        [Test] public void Adopt_LocalOnly_PushesTheLocalFileOnce()
        {
            var dir = TempDir(); new HlSaveStore(dir).Write(Save(3, 10));
            var f = new Fake(); var st = Store(f, dir);
            Assert.IsNull(st.TryAdoptCloud());
            Assert.AreEqual(1, f.Pushed.Count);
            Assert.AreEqual(10, JsonUtility.FromJson<CampaignSave>(f.Pushed[0]).Bank);
            st.TryAdoptCloud();
            Assert.AreEqual(1, f.Pushed.Count, "decided once");
        }

        [Test] public void Adopt_LocalNewerThanCloud_KeepsLocal()
        {
            var dir = TempDir(); new HlSaveStore(dir).Write(Save(3, 10));
            var f = new Fake { Json = Json(Save(9, 777)), At = HlCloud.ToUtcMs(DateTime.UtcNow) - 3600000 };
            var st = Store(f, dir);
            Assert.IsNull(st.TryAdoptCloud());
            Assert.AreEqual(10, new HlSaveStore(dir).Load().Bank);
        }

        // ---- Write

        [Test] public void Write_PushesTheExactJson_OnceDecided()
        {
            var dir = TempDir(); var f = new Fake { St = 2 }; var st = Store(f, dir);
            st.TryAdoptCloud();
            var s = Save(3, 10);
            Assert.IsTrue(st.Write(s));
            Assert.AreEqual(1, f.Pushed.Count);
            Assert.AreEqual(File.ReadAllText(Path.Combine(dir, "player-0.json")), f.Pushed[0]);
        }

        [Test] public void Write_WithNoSink_BehavesAsBefore()
        {
            var dir = TempDir(); var st = new HlSaveStore(dir);
            Assert.IsNull(st.Cloud); Assert.IsTrue(st.Write(Save(3, 10)));
            Assert.IsNull(st.TryAdoptCloud());
            Assert.AreEqual(10, st.Load().Bank);
        }

        [Test] public void AStoreOnATestOrSandboxFolder_HasNoSink()
        {
            Assert.IsNull(new HlSaveStore(TempDir()).Cloud);
            Assert.IsNull(new HlSaveStore(HlSaveStore.EditorSandbox).Cloud);
            Assert.IsNull(new HlSaveStore().Cloud, "off WebGL (the Editor) the real folder has no sink either");
            Assert.IsNull(HlCloud.DefaultSink());
        }
    }
}
