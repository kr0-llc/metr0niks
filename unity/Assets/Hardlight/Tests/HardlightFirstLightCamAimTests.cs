using System;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 playtest 2026-12-02 ("i can't destroy the cameras"): the hunt's State cameras hang FlTune.LensUp over a street, and a weapon ray must pass within
    // VaultTune.CamHitR of the lens. These pin that the sim can hit every one from the street when the aim point is the lens (the view's camera lock,
    // HlAim.CamLock, supplies exactly that), and what a crosshair aim past the lens costs.
    public class HardlightFirstLightCamAimTests
    {
        static Raid Hunt(int seed) { var r = new Raid(RaidSpec.FirstLightMission(1), seed, 1); r.Dev.God = true; return r; }

        // A street node 45 to 90 m (plan) from the lens where the mech stands with a clear line from the gun's muzzle (aimed at the lens) to it; the mech is put there.
        static bool Spot(Raid r, VaultCamera c, out float x, out float y, out float z)
        {
            x = y = z = 0;
            var aim = new PilotInput[1];
            aim[0].AimX = (int)Math.Round(c.X * 16); aim[0].AimY = (int)Math.Round(c.Y * 16); aim[0].AimZ = (int)Math.Round(c.Z * 16);
            var m = r.Mechs[0];
            for (int n = 0; n < r.Nav.Count; n++)
            {
                if (!r.Nav.Alive[n]) continue;
                float dx = r.Nav.NX[n] + 0.5f - c.X, dz = r.Nav.NZ[n] + 0.5f - c.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < 45f || d > 90f || r.Nav.PathMetres(r.Flow, n) == float.MaxValue) continue;
                r.DevTeleport(m, r.Nav.NX[n] + 0.5f, r.Nav.NZ[n] + 0.5f, r.Nav.NY[n]);
                for (int t = 0; t < 30; t++) { r.Step(aim); r.Events.Clear(); }
                Raid.Muzzle(m, out float mx, out float my, out float mz, r.Move);
                if (!r.Los(mx, my, mz, c.X, c.Y, c.Z)) continue;
                x = m.X; y = m.Y; z = m.Z; return true;
            }
            return false;
        }

        static bool Shoot(Raid r, VaultCamera c, float ax, float ay, float az, float secs)
        {
            var inp = new PilotInput[1];
            inp[0].AimX = (int)Math.Round(ax * 16); inp[0].AimY = (int)Math.Round(ay * 16); inp[0].AimZ = (int)Math.Round(az * 16); inp[0].Buttons = PilotInput.Fire;
            for (int t = 0; t < (int)(secs * 60) && !c.Broken; t++) { r.Step(inp); r.Events.Clear(); }
            return c.Broken;
        }

        [Test] public void EveryCamera_FallsToTheLightGunFromTheStreet_WhenTheAimPointIsTheLens()
        {
            foreach (int seed in new[] { 77, 4, 467032618 })
            {
                var r = Hunt(seed); r.Step(new PilotInput[1]);
                for (int i = 0; i < r.LibCameras.Count; i++)
                {
                    var c = r.LibCameras[i];
                    Assert.IsTrue(Spot(r, c, out float x, out float y, out float z), $"seed {seed} camera {i}: a street spot sees it");
                    var m = r.Mechs[0]; Raid.Muzzle(m, out float mx, out float my, out float mz, r.Move);
                    string info = $"lens {c.X:0.0},{c.Y:0.0},{c.Z:0.0} spot {x:0.0},{y:0.0},{z:0.0} mech {m.X:0.0},{m.Y:0.0},{m.Z:0.0} muzzle {mx:0.0},{my:0.0},{mz:0.0} muzzleLos {r.Los(mx, my, mz, c.X, c.Y, c.Z)}";
                    Assert.IsTrue(Shoot(r, c, c.X, c.Y, c.Z, 6f), $"seed {seed} camera {i} falls to the light gun aimed at the lens: " + info);
                }
            }
        }

        [Test, Explicit("probe: how often a crosshair that meets a far wall behind the lens breaks the camera (the muzzle sits beside the lens' line)")]
        public void Probe_AimPastTheLens()
        {
            int hit = 0, all = 0;
            foreach (int seed in new[] { 77, 4, 467032618 })
            {
                var r = Hunt(seed); r.Step(new PilotInput[1]);
                for (int i = 0; i < r.LibCameras.Count; i++)
                {
                    var c = r.LibCameras[i];
                    if (!Spot(r, c, out float x, out float y, out float z)) continue;
                    float dx = c.X - x, dz = c.Z - z, d = (float)Math.Sqrt(dx * dx + dz * dz); dx /= d; dz /= d;
                    float vx = x - dx * 9f, vy = y + 5f, vz = z - dz * 9f;   // the chase lens: behind and over the mech
                    float ex = c.X - vx, ey = c.Y - vy, ez = c.Z - vz, el = (float)Math.Sqrt(ex * ex + ey * ey + ez * ez), k = 220f / el;
                    all++; if (Shoot(r, c, vx + ex * k, vy + ey * k, vz + ez * k, 3f)) hit++;
                }
            }
            TestContext.Out.WriteLine($"crosshair past the lens: {hit} of {all} cameras broke in 3 s");
        }
    }
}
