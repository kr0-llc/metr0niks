using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Runtime.CityMap;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The shared city map in co-op (GDD-D232, TDD-D56; plan "Ops Orbit city map", slice D1): two map screens wired as the game wires them, the
    // host's applying intents and the guest's following the host's state; the partner's cursor drawn where it points. EditMode, no scene, no
    // net layer for the state (the wire is NetMapSyncTests); the cursor test runs over the loopback wire.
    public sealed class HardlightCoopCityMapTests
    {
        GameObject hostRoot, guestRoot; CityMapScreen host, guest;

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(11));

        void OpenBoth()
        {
            hostRoot = new GameObject("host"); var hg = hostRoot.AddComponent<HlGame>(); hg.Campaign = Fresh();
            guestRoot = new GameObject("guest"); var gg = guestRoot.AddComponent<HlGame>(); gg.Campaign = Fresh();
            host = CityMapScreen.Create(hg); guest = CityMapScreen.Create(gg);
            host.Shared = true; guest.Shared = true;
            guest.Remote = (k, a) => { if (host.ApplyRemote(1, k, a)) Relay(); };   // the guest's click goes to the host; the host's new state comes back
            host.PrimeShared(); host.Show(true);
            guest.Show(true); guest.TakeState(host.Map.Encode(), true);
        }
        void Relay() => guest.TakeState(host.Map.Encode());
        void Settle() { host.Tick(OrbitWorld.DiveTime + 0.1f); guest.Tick(OrbitWorld.DiveTime + 0.1f); }

        [TearDown] public void Drop() { if (hostRoot != null) Object.DestroyImmediate(hostRoot); if (guestRoot != null) Object.DestroyImmediate(guestRoot); hostRoot = guestRoot = null; }

        [Test] public void BothMachines_StartOnTheSameMap()
        {
            OpenBoth();
            Assert.AreEqual(host.Phase, guest.Phase); Assert.AreEqual(host.Selected, guest.Selected);
            Assert.IsTrue(guest.Following); Assert.IsFalse(host.Following);
        }

        [Test] public void AGuestsDive_DivesBothMachines()
        {
            OpenBoth();
            Assert.IsNull(guest.PressStart(), "the guest's DIVE IN goes to the host");
            Assert.AreEqual(MapPhase.District, host.Map.Phase); Assert.AreEqual(MapPhase.District, guest.Map.Phase);
            Assert.IsTrue(guest.World.Busy, "the guest's camera dives too");
            Settle(); Assert.IsFalse(guest.Busy);
        }

        [Test] public void AGuestsStepView_ShowsOnTheHost_AndTheHostsOnTheGuest()
        {
            OpenBoth(); guest.PressStart(); Settle();
            Assert.IsTrue(guest.ViewStep(2)); Assert.AreEqual(2, host.Map.Viewed, "the guest's click moved the host's card");
            Assert.IsTrue(host.ViewStep(1)); Relay();
            Assert.AreEqual(1, guest.Map.Viewed, "and the host's moved the guest's: last action wins");
        }

        [Test] public void TheHostsOrbit_TakesTheGuestBackUp()
        {
            OpenBoth(); host.PressStart(); Relay(); Settle();
            Assert.AreEqual(MapPhase.District, guest.Phase);
            host.PressOrbit(); Relay(); Settle();
            Assert.AreEqual(MapPhase.Orbit, guest.Phase);
        }

        [Test] public void AGuest_NeverChangesItsOwnState()
        {
            OpenBoth(); var before = guest.Map.Seq;
            guest.Remote = (k, a) => { };   // the host never answers
            guest.PressStart(); guest.Select(0);
            Assert.AreEqual(MapPhase.Orbit, guest.Phase); Assert.AreEqual(before, guest.Map.Seq, "only the host's MapState moves a guest's map");
        }

        [Test] public void AGuestCannotDeployOrLeave_ThroughTheRoom()
        {
            OpenBoth(); host.PressStart(); Settle();
            Assert.IsFalse(host.ApplyRemote(1, MapIntent.Deploy, 0)); Assert.IsFalse(host.ApplyRemote(1, MapIntent.Left, 0));
            Assert.AreEqual(MapPhase.District, host.Map.Phase);
        }

        [Test] public void ALateLook_LandsWhereTheRoomIs_WithNoDive()
        {
            OpenBoth(); host.PressStart(); Settle(); host.ViewStep(2);
            guest.Show(false); guest.Show(true); guest.TakeState(host.Map.Encode(), true);
            Assert.AreEqual(MapPhase.District, guest.Phase); Assert.AreEqual(2, guest.Map.Viewed); Assert.IsFalse(guest.Busy, "instant: no dive replays");
        }

        [Test] public void AShowingHost_KeepsTheRoomsState()
        {
            OpenBoth(); host.PressStart(); Settle();
            host.Show(false); host.Show(true);
            Assert.AreEqual(MapPhase.District, host.Phase, "the room's map is not reset by a visit to the garage");
        }

        [Test] public void InCoop_DeployWaitsForTheRoom()
        {
            OpenBoth(); host.PressStart(); Settle();
            Assert.AreEqual(CityMapScreen.CoopDeployLine, host.PressDeploy());
            Assert.AreEqual(MapPhase.District, host.Map.Phase);
        }

        [Test] public void APointer_OnACard_IsSentInReferenceSpace_AndDrawnThereOnThePartner()
        {
            OpenBoth();
            var c = new MapCursor { Space = MapCursor.Card, X = 400, Y = -120 };
            Assert.IsTrue(host.CursorPoint(c, out var at)); Assert.AreEqual(new Vector2(400, -120), at);
        }

        [Test] public void APlanetPointer_ShowsInOrbitOnly()
        {
            OpenBoth();
            var front = OrbitWorld.MarkerDir(1) * OrbitWorld.R;   // a point on the planet's near side (the markers face the camera)
            var c = new MapCursor { Space = MapCursor.Planet, X = MapCursor.Dm(front.x), Y = MapCursor.Dm(front.y), Z = MapCursor.Dm(front.z) };
            Assert.IsTrue(guest.CursorPoint(c, out _), "in orbit");
            host.PressStart(); Relay(); Settle();
            Assert.IsFalse(guest.CursorPoint(c, out _), "not over the district");
            Assert.IsFalse(guest.CursorPoint(new MapCursor { Space = MapCursor.Off }, out _));
        }

        [Test] public void ThePartnersHand_IsDrawnWithItsName()
        {
            OpenBoth();
            double t = 10; var net = new LoopbackNet(() => t); var ht = net.Host();
            var nh = new NetHost(ht, () => t); nh.SetLocal("Ana", 1, 5, Loadout.Starter());
            var nc = new NetClient(net.Client(ht), () => t, "tok", "Bo", new NetConfig()); nc.SetLocal("Bo", 1, 5, Loadout.Starter());
            for (int i = 0; i < 30; i++) { t += 1.0 / 60; nh.Pump(); nc.Pump(); }
            nc.SendCursor(new MapCursor { Space = MapCursor.Card, X = 250, Y = 80 });
            for (int i = 0; i < 6; i++) { t += 1.0 / 60; nh.Pump(); nc.Pump(); }
            var hands = CoopCursors.Attach(host, (RectTransform)host.transform.GetChild(0), () => nh);
            hands.Tick(0f);
            Assert.IsTrue(hands.Shown(1)); Assert.IsFalse(hands.Shown(0), "never this pilot's own");
            Assert.AreEqual(new Vector2(250, 80), hands.HandAt(1)); StringAssert.Contains("Bo", hands.NameOf(1));
        }
    }
}
