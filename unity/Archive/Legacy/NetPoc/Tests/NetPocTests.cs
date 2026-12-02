using System.IO;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;

namespace NetPoc.Tests
{
    public class NetPocTests
    {
        [Test]
        public void ParseReadsHostJoinAndTestFlags()
        {
            var a = NetPocRules.Parse(new[] { "game.exe", "-join", "ab cd-12", "-autopilot", "-shot", "x.png", "-shotafter", "7.5", "-quitafter", "12", "-profile", "g1" });
            Assert.AreEqual(StartMode.JoinRelay, a.Mode);
            Assert.AreEqual("ABCD12", a.Code);
            Assert.IsTrue(a.Autopilot);
            Assert.AreEqual("x.png", a.ShotPath);
            Assert.AreEqual(7.5f, a.ShotAfter);
            Assert.AreEqual(12f, a.QuitAfter);
            Assert.AreEqual("g1", a.Profile);
            Assert.AreEqual(StartMode.HostRelay, NetPocRules.Parse(new[] { "-host" }).Mode);
            Assert.AreEqual(StartMode.Menu, NetPocRules.Parse(new[] { "-batchmode", "-logFile", "a.log" }).Mode);
        }

        [Test]
        public void ParseReadsLanFlags()
        {
            var a = NetPocRules.Parse(new[] { "-ip", "192.168.1.20", "-port", "7800" });
            Assert.AreEqual(StartMode.JoinDirect, a.Mode);
            Assert.AreEqual("192.168.1.20", a.Ip);
            Assert.AreEqual(7800, a.Port);
            Assert.AreEqual(StartMode.HostDirect, NetPocRules.Parse(new[] { "-hostlan" }).Mode);
            Assert.AreEqual(NetPocRules.DefaultPort, NetPocRules.Parse(new[] { "-hostlan" }).Port);
        }

        [Test]
        public void WebGlQueryUsesTheSameFlags()
        {
            var a = NetPocRules.ParseQuery("https://example.test/netpoc/index.html?join=k7%20q2zz&autopilot");
            Assert.AreEqual(StartMode.JoinRelay, a.Mode);
            Assert.AreEqual("K7Q2ZZ", a.Code);
            Assert.IsTrue(a.Autopilot);
            Assert.AreEqual(StartMode.Menu, NetPocRules.ParseQuery("https://example.test/index.html").Mode);
        }

        [Test]
        public void CodesAreCleanedAndChecked()
        {
            Assert.AreEqual("WXYZ99", NetPocRules.CleanCode("  wx-yz 99\n"));
            Assert.IsTrue(NetPocRules.LooksLikeCode("WXYZ99"));
            Assert.IsFalse(NetPocRules.LooksLikeCode("AB"));
            Assert.IsFalse(NetPocRules.LooksLikeCode(""));
        }

        [Test]
        public void PylonBreaksOnceAtZeroAndIgnoresHitsWhileBroken()
        {
            var hp = NetPocRules.PylonHp;
            var breaks = 0;
            for (var i = 0; i < NetPocRules.PylonHp + 3; i++)
            {
                var (next, broke) = NetPocRules.Hit(hp, NetPocRules.ShotDamage);
                hp = next;
                if (broke) breaks++;
            }
            Assert.AreEqual(0, hp);
            Assert.AreEqual(1, breaks);
        }

        [Test]
        public void RespawnTimerCountsDownToZero()
        {
            Assert.AreEqual(3f, NetPocRules.TickRespawn(NetPocRules.PylonRespawn, 1f), 1e-5);
            Assert.AreEqual(0f, NetPocRules.TickRespawn(0.1f, 1f));
        }

        [Test]
        public void HostAndGuestSpawnApartInTheirOwnColours()
        {
            Assert.AreNotEqual(NetPocRules.SpawnPoint(0), NetPocRules.SpawnPoint(1));
            var host = NetPocRules.SlotColour(0);
            var guest = NetPocRules.SlotColour(1);
            Assert.Greater(host.r, host.b, "host is orange");
            Assert.Greater(guest.b, guest.r, "guest is cyan");
        }

        [Test]
        public void PylonsSitAheadOfTheSpawnLineAndApart()
        {
            for (var i = 0; i < NetPocRules.PylonCount; i++)
            {
                var (x, z) = NetPocRules.PylonPoint(i);
                Assert.Greater(z, NetPocRules.SpawnPoint(0).z + 10f);
                for (var j = i + 1; j < NetPocRules.PylonCount; j++)
                {
                    var (x2, z2) = NetPocRules.PylonPoint(j);
                    Assert.Greater((x - x2) * (x - x2) + (z - z2) * (z - z2), 16f);
                }
            }
        }
    
        [Test]
        public void QueryEdgeCasesFallBackToTheMenu()
        {
            Assert.AreEqual(StartMode.Menu, NetPocRules.ParseQuery("https://example.test/?").Mode);
            Assert.AreEqual(StartMode.Menu, NetPocRules.ParseQuery("https://example.test/?&&").Mode);
            var a = NetPocRules.ParseQuery("https://example.test/?join=");
            Assert.AreEqual(StartMode.JoinRelay, a.Mode);
            Assert.IsFalse(NetPocRules.LooksLikeCode(a.Code), "an empty code is caught before joining");
        }

        [Test]
        public void GuestsCanSpawnBothNetworkPrefabs()
        {
            // A prefab missing from the serialized list is silently skipped on the guest (the shared score vanished).
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/Legacy/NetPoc/Prefabs/NetPocPrefabs.asset");
            Assert.IsNotNull(list);
            Assert.IsTrue(list.Contains(AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Legacy/NetPoc/Prefabs/NetMech.prefab")));
            Assert.IsTrue(list.Contains(AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Legacy/NetPoc/Prefabs/NetMatch.prefab")));
            var guid = AssetDatabase.AssetPathToGUID("Assets/Legacy/NetPoc/Prefabs/NetPocPrefabs.asset");
            StringAssert.Contains(guid, File.ReadAllText("Assets/Legacy/Scenes/NetPoc.unity"), "the scene's NetworkManager uses the list");
        }
    }
}
