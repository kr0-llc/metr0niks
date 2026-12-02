using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D214 (S7 Liberation cameras, kr0 2026-11-30: "Any time before LIBERATED"): three State cameras by the zone; one hit breaks one with the
    // vault camera's Crackdown noise; LIBERATED needs the fill at 100%, wave 5 ended and every camera down, checked every tick; a full bar with a
    // camera standing holds full with nobody inside while the Crackdown keeps landing patrols. Engine-free, one rule per test. Enemies frozen and
    // mechs god-moded unless a test says otherwise.
    public class HardlightLibCameraTests
    {
        static Raid Lib(int players = 1, int seed = 77)
        {
            var r = new Raid(RaidSpec.Liberation(1), seed, players);
            r.Dev.God = true; r.Dev.Freeze = true;
            return r;
        }

        static List<HlEvent> Run(Raid r, float secs, PilotInput[] inp = null, Action<Raid> each = null)
        {
            var seen = new List<HlEvent>();
            inp = inp ?? new PilotInput[r.Mechs.Count];
            int n = (int)Math.Round(secs * 60f);
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                r.Step(inp);
                seen.AddRange(r.Events); r.Events.Clear();
                each?.Invoke(r);
            }
            return seen;
        }

        static void InZone(Raid r, Mech m) => r.DevTeleport(m, r.LibX, r.LibZ, r.LibY);
        static void OutOfZone(Raid r, Mech m) => r.DevTeleport(m, r.LibX - r.LibR - 20f, r.LibZ, null);
        static int Count(List<HlEvent> ev, HlEv t) { int n = 0; foreach (var e in ev) if (e.Type == t) n++; return n; }
        static void KillAll(Raid x) { foreach (var e in x.Enemies.ToArray()) if (e.Alive && !e.Dropping) x.DevKill(e); }

        // Wave 5 in play with the fill full; its units killed each second until it ends (the cameras as the test left them).
        static Raid Wave5Ended(int players = 1)
        {
            var r = Lib(players); r.DevLibJump(5); r.DevLibFill(1f);
            int k = 0;
            for (int t = 0; t < 120 * 60 && r.LibWavesEnded < 5; t++) { r.Step(new PilotInput[players]); r.Events.Clear(); if (++k % 60 == 0) KillAll(r); }
            Assert.AreEqual(5, r.LibWavesEnded, "wave 5 ended");
            return r;
        }

        // ---- placement

        [Test] public void ALiberation_HasThreeCameras_AtTheMapsMarks_WatchingNoVault()
        {
            var r = Lib();
            Assert.AreEqual(LibTune.Cameras, r.LibCameras.Count); Assert.AreEqual(3, r.LibCamsLeft);
            int k = 0;
            foreach (var m in r.Level.Marks)
            {
                if (m.Kind != MarkKind.LibCamera) continue;
                var c = r.LibCameras[k++];
                Assert.AreEqual(m.X + 0.5f, c.X); Assert.AreEqual(m.Y + 1.5f, c.Y); Assert.AreEqual(m.Z + 0.5f, c.Z);
                Assert.AreEqual(-1, c.Vault); Assert.IsFalse(c.Broken);
            }
        }

        [Test] public void AnUplinkRaid_HasNoLibCameras_AndARayThroughTheirSpotsChangesNothing()
        {
            var lib = Lib(); var spot = lib.LibCameras[0];
            var a = new Raid(HlTune.Seed, 1); var b = new Raid(HlTune.Seed, 1);
            Assert.AreEqual(0, a.LibCameras.Count); Assert.AreEqual(0, a.LibCamsLeft);
            a.camRay(0, spot.X - 0.5f, spot.Y, spot.Z, 1, 0, 0, 1f);
            Assert.AreEqual(0, a.LibCamsBroken);
            a.Step(new PilotInput[1]); b.Step(new PilotInput[1]);
            Assert.AreEqual(b.StateHash(), a.StateHash());
        }

        // ---- the break: one hit of any weapon

        [Test] public void OneLightRay_BreaksOneCamera()
        {
            var r = Lib(); var c = r.LibCameras[1];
            r.camRay(0, c.X - 20f, c.Y, c.Z, 1, 0, 0, 40f);
            Assert.IsTrue(c.Broken); Assert.AreEqual(0, c.BrokenBy); Assert.AreEqual(1, r.LibCamsBroken); Assert.AreEqual(2, r.LibCamsLeft);
        }

        [Test] public void ARayPastTheLens_BreaksNothing()
        {
            var r = Lib(); var c = r.LibCameras[1];
            r.camRay(0, c.X - 20f, c.Y + VaultTune.CamHitR + 0.2f, c.Z, 1, 0, 0, 40f);
            Assert.AreEqual(3, r.LibCamsLeft);
        }

        [Test] public void ABlast_BreaksTheCameraInItsRadius()
        {
            var r = Lib(); var c = r.LibCameras[2];
            r.camBlast(0, c.X + 1f, c.Y, c.Z, HlTune.BusterBlast);
            Assert.IsTrue(c.Broken); Assert.AreEqual(2, r.LibCamsLeft);
        }

        [Test] public void TheLightGun_FromTheZonesEdgeOnTheStreet_BreaksEachCamera()   // GDD-D214 (1): each in clear sight of the zone's edge at street level
        {
            for (int i = 0; i < 3; i++)
            {
                var r = Lib(); Run(r, 0.1f); var c = r.LibCameras[i]; var m = r.Mechs[0];
                bool placed = false;
                for (int k = 0; k < 72 && !placed; k++)   // an edge point (1 m inside the ring) with a clear line from the gun's height to the lens
                {
                    float a = (float)(Math.Atan2(c.Z - r.LibZ, c.X - r.LibX) + (k % 2 == 0 ? 1 : -1) * (k / 2) * Math.PI / 36);
                    float x = r.LibX + (float)Math.Cos(a) * (r.LibR - 1f), z = r.LibZ + (float)Math.Sin(a) * (r.LibR - 1f);
                    r.DevTeleport(m, x, z, r.LibY);
                    if (r.Los(m.X, m.Y + HlTune.EyeHeight, m.Z, c.X, c.Y, c.Z)) placed = true;
                }
                Assert.IsTrue(placed, "camera " + i + ": a street spot on the zone's edge sees it");
                var inp = new PilotInput[1];
                inp[0].AimX = (int)Math.Round(c.X * 16); inp[0].AimY = (int)Math.Round(c.Y * 16); inp[0].AimZ = (int)Math.Round(c.Z * 16); inp[0].Buttons = PilotInput.Fire;
                for (int t = 0; t < 4 * 60 && !c.Broken; t++) { r.Step(inp); r.Events.Clear(); }
                Assert.IsTrue(c.Broken, "camera " + i + " falls to the light gun from the zone's edge");
            }
        }

        [Test] public void ABreak_AddsTheVaultCamerasCrackdownNoise()
        {
            var r = Lib(); Run(r, 0.1f); int before = r.CrackdownPts;
            r.DevLibCamBreak(0);
            Assert.AreEqual(before + VaultTune.CamNoise, r.CrackdownPts);
        }

        [Test] public void ABreak_SaysSo_WithTheCamerasLeftAndItsSector()
        {
            var r = Lib(); var c = r.LibCameras[0];
            r.DevLibCamBreak(0, 0);
            var e = r.Events.Find(x => x.Type == HlEv.LibCamBroken);
            Assert.AreEqual(HlEv.LibCamBroken, e.Type); Assert.AreEqual(0, e.A); Assert.AreEqual(0, e.B); Assert.AreEqual(2f, e.V);
            Assert.AreEqual(r.SectorOf(c.X, c.Z), (int)e.X2); Assert.AreEqual(c.X, e.X);
        }

        // ---- the cameras never gate the waves

        [Test] public void Wave1_IsCalledAt20Seconds_WithAllThreeStanding()
        {
            var r = Lib(); var ev = Run(r, 20.1f);
            Assert.AreEqual(1, Count(ev, HlEv.LibIncoming)); Assert.AreEqual(3, r.LibCamsLeft);
        }

        [Test] public void Wave1_IsCalledOnTheFirstZoneEntry_WithAllThreeStanding()
        {
            var r = Lib(); Run(r, 2f); InZone(r, r.Mechs[0]);
            var ev = Run(r, 0.1f);
            Assert.AreEqual(1, Count(ev, HlEv.LibIncoming)); Assert.AreEqual(3, r.LibCamsLeft);
        }

        [Test] public void ACamera_Breaks_BeforeWave1()
        {
            var r = Lib(); Run(r, 1f); Assert.IsFalse(r.LibStarted);
            r.DevLibCamBreak(0); Assert.AreEqual(2, r.LibCamsLeft);
        }

        [Test] public void ACamera_Breaks_InABreather()
        {
            var r = Lib(); r.DevLibJump(1); Run(r, 6f); r.DevLibFill(0.2f); KillAll(r); Run(r, 0.5f);
            Assert.Greater(r.Breather, 0f, "between waves");
            r.DevLibCamBreak(1); Assert.AreEqual(2, r.LibCamsLeft);
        }

        [Test] public void ACamera_Breaks_DuringAWave()
        {
            var r = Lib(); r.DevLibJump(3); Run(r, 3f);
            Assert.AreEqual(3, r.Wave); Assert.AreEqual(0, r.LibNext);
            r.DevLibCamBreak(2); Assert.AreEqual(2, r.LibCamsLeft);
        }

        [Test] public void TheNextWavesSide_StaysADraw_NotABrokenCamerasSector()   // GF-4 against EX-6: breaking draws nothing from the raid stream
        {
            var a = Lib(); var b = Lib();
            Run(a, 1f); Run(b, 1f);
            b.DevLibCamBreak(0); b.Events.Clear();
            Run(a, 19.5f); Run(b, 19.5f);
            Assert.IsTrue(a.LibStarted); Assert.AreEqual(a.LibSector, b.LibSector);
        }

        // ---- LIBERATED: the fill, wave 5 and every camera

        [Test] public void Full_AndWave5Ended_WithACameraStanding_IsNotLiberated()
        {
            var r = Wave5Ended(); var ev = Run(r, 5f);
            Assert.IsFalse(r.Liberated); Assert.IsFalse(r.Choosing); Assert.AreEqual(0, Count(ev, HlEv.Liberated));
            Assert.IsTrue(r.LibCamsWait);
        }

        [Test] public void TheWait_IsSaidOnce_WithTheCamerasStanding()
        {
            var r = Lib(); r.DevLibJump(5); r.DevLibFill(1f); r.DevLibCamBreak(0);
            var ev = Run(r, 120f, null, x => { if (x.LibWavesEnded < 5 && x.Tick % 60 == 0) KillAll(x); });
            Assert.AreEqual(1, Count(ev, HlEv.LibCamsWait));
            var e = ev.Find(x => x.Type == HlEv.LibCamsWait); Assert.AreEqual(2, e.A); Assert.AreEqual(3, e.B);
        }

        [Test] public void TheBar_HoldsFull_WithNobodyInside()
        {
            var r = Wave5Ended(); OutOfZone(r, r.Mechs[0]);
            Run(r, 20f);
            Assert.AreEqual(1f, r.LibFill, 1e-6f); Assert.AreEqual(0, r.LibInside); Assert.IsFalse(r.Liberated);
        }

        [Test] public void PatrolsKeepLanding_WhileACameraStands()
        {
            var r = Wave5Ended(); r.DevCrackdown(20000); r.Dev.Freeze = false; OutOfZone(r, r.Mechs[0]);
            var ev = Run(r, 30f);
            Assert.Greater(Count(ev, HlEv.CrackdownDrop), 0); Assert.IsFalse(r.Liberated);
        }

        [Test] public void TheCrackdown_CountsDouble_WhileACameraStands()
        {
            var r = Wave5Ended();
            Assert.IsTrue(r.CrackdownLate); Assert.IsFalse(r.PreClimax, "the full patrol cap");
        }

        [Test] public void TheLastCamera_Liberates_OnThatTick()
        {
            var r = Wave5Ended(); r.DevLibCamBreak(0); r.DevLibCamBreak(1); Run(r, 1f);
            Assert.IsFalse(r.Liberated, "one still stands");
            r.DevLibCamBreak(2);
            r.Step(new PilotInput[1]);
            Assert.IsTrue(r.Liberated); Assert.IsTrue(r.Choosing, "the Extract prompt");
            Assert.AreEqual(1, Count(new List<HlEvent>(r.Events), HlEv.Liberated));
        }

        [Test] public void EveryCameraDown_BeforeTheEnd_LiberatesAsWave5Ends()
        {
            var r = Lib(); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f);
            var ev = Run(r, 120f, null, x => { if (!x.Liberated && x.Tick % 60 == 0) KillAll(x); });
            Assert.IsTrue(r.Liberated); Assert.AreEqual(0, Count(ev, HlEv.LibCamsWait), "no wait to say");
        }

        [Test] public void LeavingTheZone_ToHuntACamera_PausesTheFill()
        {
            var r = Lib(); r.DevLibJump(2); r.DevLibFill(0.25f); OutOfZone(r, r.Mechs[0]);
            Run(r, 5f);
            Assert.AreEqual(0.25f, r.LibFill, 1e-6f);
        }

        [Test] public void APartnerInside_KeepsTheFillGoing_AtTheirShare()
        {
            var r = Lib(2); r.DevLibJump(2); r.DevLibFill(0.25f); InZone(r, r.Mechs[0]); OutOfZone(r, r.Mechs[1]);
            Run(r, 6f);
            Assert.AreEqual(0.25f + 3f / (LibTune.SegmentTime * LibTune.Segments), r.LibFill, 0.002f);   // GDD-D227: 100 s in all
        }

        // ---- kr0 2026-12-02: a broken camera sounds the alarm and a patrol lands near it

        static Raid LiveLib(RaidSpec spec) { var r = new Raid(spec, 77, 1); r.Dev.God = true; return r; }
        static List<Enemy> Landed(Raid r, List<HlEvent> ev)
        {
            var l = new List<Enemy>();
            foreach (var e in ev) if (e.Type == HlEv.CrackdownDrop) foreach (var u in r.Enemies) if (u.Id == e.A) l.Add(u);
            return l;
        }

        [Test] public void ABrokenCamera_LandsAPatrolOfTwoToFour_NearIt()
        {
            var r = LiveLib(RaidSpec.Liberation(1)); r.DevLibJump(2);
            var cam = r.LibCameras[0];
            r.DevLibCamBreak(0);
            var ev = Run(r, 0.1f);
            var units = Landed(r, ev);
            Assert.GreaterOrEqual(units.Count, LibTune.CamPatrolMin); Assert.LessOrEqual(units.Count, LibTune.CamPatrolMax);
            foreach (var u in units)
            {
                Assert.IsTrue(u.Crack && u.Trickle, "a normal patrol unit, not the wave");
                float d = (float)Math.Sqrt((u.X - cam.X) * (u.X - cam.X) + (u.Z - cam.Z) * (u.Z - cam.Z));
                Assert.LessOrEqual(d, LibTune.CamPatrolHi + 1f, "near the camera (or the usual spawn when no node is near)");
            }
        }

        [Test] public void FirstLight_ABrokenCamera_CallsNoPatrol_AndAddsNoNoise()
        {
            var r = LiveLib(RaidSpec.FirstLightMission(1)); Run(r, 0.1f);   // the hunt: the standing patrol drones replace the D254 camera patrol
            int pts = r.CrackdownPts;
            r.DevLibCamBreak(1);
            var ev = Run(r, 0.1f);
            Assert.AreEqual(0, Count(ev, HlEv.CrackdownDrop)); Assert.AreEqual(1, r.LibCamsBroken); Assert.AreEqual(pts, r.CrackdownPts);
        }

        [Test] public void OneCamera_LandsItsPatrolOnce()
        {
            var r = LiveLib(RaidSpec.Liberation(1)); r.DevLibJump(2);
            r.DevLibCamBreak(0);
            int first = Count(Run(r, 0.1f), HlEv.CrackdownDrop);
            Assert.GreaterOrEqual(first, 2);
            r.DevLibCamBreak(0);   // already down: no second call
            Assert.AreEqual(0, Count(Run(r, 0.1f), HlEv.CrackdownDrop));
            Assert.AreEqual(1, r.LibCamsBroken);
        }

        [Test] public void ThePatrol_DoesNotChangeTheCameraCount_OrHoldLiberated()
        {
            var r = LiveLib(RaidSpec.Liberation(1)); r.DevLibJump(2);
            r.DevLibCamBreak(0); Run(r, 0.1f);
            Assert.AreEqual(2, r.LibCamsLeft); Assert.AreEqual(LibTune.Cameras, r.LibCameras.Count);
            Assert.IsFalse(r.Liberated);
        }

        [Test] public void FrozenEnemies_LandNoCameraPatrol()
        {
            var r = Lib(); r.DevLibJump(2); r.DevLibCamBreak(0);
            Assert.AreEqual(0, Count(Run(r, 0.1f), HlEv.CrackdownDrop));
        }

        // ---- the hash

        [Test] public void TheHash_MovesWithABrokenCamera()
        {
            var a = Lib(); var b = Lib(); Run(a, 1f); Run(b, 1f);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.DevLibCamBreak(0); Run(a, 0.1f); Run(b, 0.1f);
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }
    }
}
