using System.Linq;
using Metr0niks.MetroLab.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.MetroLab.Tests
{
    // Window colour roles on Showcase Street (city-planning.md section 4, city-planner H2): brand pink and cyan windows only on
    // Slum, Market and Undercity lots, the Bazaar and the Chop Shop; the Junction's glass is a lit transit hall. The roles are
    // drawn by MetroLab/InkLit from a cell mask that MetroStreetLights builds; the procedural city is left as it was.
    public class MetroWindowColourTests
    {
        static MetroPlan showcase;
        static MetroPlan Showcase => showcase ??= MetroShowcase.Build();

        static Lot LotOf(Use use) => Showcase.Lots.First(l => l != null && l.Use == use);

        static byte RoleAt(MetroPlan p, byte[] roles, int x, int z) => roles[p.CellIndex(x, z)];

        [Test]
        public void Roles_ApplyOnlyToTheShowcase()
        {
            Assert.IsTrue(MetroStreetLights.RolesApply(Showcase));
            Assert.IsFalse(MetroStreetLights.RolesApply(MetroPlan.Generate(1)), "the procedural city keeps its old windows");
        }

        [Test]
        public void StateCorpAndStacksLots_NeverAllowCrewColour()
        {
            var p = Showcase; var roles = MetroStreetLights.WindowRoles(p);
            int bad = 0, checkedCells = 0;
            foreach (var l in p.Lots)
            {
                if (l == null || MetroStreetLights.CrewColourLot(l)) continue;
                if (l.Use != Use.Mega && l.Use != Use.Hq && l.Use != Use.Hospital && l.Use != Use.Post && l.Zone != Zone.Stacks && l.Zone != Zone.Xenu && l.Zone != Zone.Medical) continue;
                for (int z = l.Z0; z < l.Z1; z += MetroPlan.Cell)
                    for (int x = l.X0; x < l.X1; x += MetroPlan.Cell) { checkedCells++; if ((RoleAt(p, roles, x, z) & MetroStreetLights.RoleCrew) != 0) bad++; }
            }
            Assert.Greater(checkedCells, 100);
            Assert.AreEqual(0, bad, "cells of State, corporate, Stacks or Medical lots that allow pink or cyan windows");
        }

        [Test]
        public void SlumAndMarketLots_AllowCrewColour()
        {
            var p = Showcase; var roles = MetroStreetLights.WindowRoles(p);
            foreach (var use in new[] { Use.Slum, Use.Market })
            {
                var l = LotOf(use);
                Assert.AreNotEqual(0, RoleAt(p, roles, l.X0, l.Z0) & MetroStreetLights.RoleCrew, use.ToString());
            }
        }

        [Test]
        public void JunctionHall_IsTransitGlass_AndNoTallLotIsUnderIt()
        {
            var p = Showcase; var roles = MetroStreetLights.WindowRoles(p);
            Assert.AreNotEqual(0, RoleAt(p, roles, 812, ShowcaseManifest.Axis - 24) & MetroStreetLights.RoleTransit, "the Junction hall's west wall");
            for (int i = 0; i < roles.Length; i++)
                if ((roles[i] & MetroStreetLights.RoleTransit) != 0 && p.LotId[i] != 0)
                    Assert.Less(p.Lots[p.LotId[i]].Roof, MetroRail.Top - 2, "a lot's windows above the deck would read as station glass");
        }

        // ---- render: MetroLab/InkLit on a window wall placed on a lot, counted by hue ----

        const int Res = 1024;   // 8 px a metre on a 128 m wall: below about 6 px a pane is all ink frame

        // Renders a 2-sided window wall at the centre z of [x0, x1] x [z0, z1], 0..height m, facing -z, and counts brand pink and cyan pixels.
        static (int pink, int cyan, int lit) RenderWall(int x0, int x1, int zMid, float height, float mode, bool roles)
        {
            // -nographics runs use the Null GfxDevice: nothing is drawn (every pixel reads back the same), so a hue count means nothing
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a real graphics device (run the Editor or batchmode without -nographics)");
            var look = new GameObject("look").AddComponent<MetroInkLook>(); look.injectPass = false; look.Apply();
            var mat = new Material(Shader.Find("MetroLab/InkLit"));
            mat.SetFloat("_WindowMode", mode); mat.SetColor("_BaseColor", Color.grey);
            var roleTex = new Texture2D(Showcase.NX, Showcase.NZ, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point };
            var r = MetroStreetLights.WindowRoles(Showcase);
            roleTex.SetPixels32(r.Select(b => new Color32((b & 1) != 0 ? (byte)255 : (byte)0, (b & 2) != 0 ? (byte)255 : (byte)0, 0, 255)).ToArray()); roleTex.Apply();
            if (roles) MetroStreetLights.SetRoleGlobals(roleTex, Showcase); else MetroStreetLights.ClearRoleGlobals();

            var mesh = new Mesh();
            float z = zMid;
            mesh.vertices = new[] { new Vector3(x0, 0, z), new Vector3(x0, height, z), new Vector3(x1, height, z), new Vector3(x1, 0, z) };
            mesh.normals = Enumerable.Repeat(Vector3.back, 4).ToArray();
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };   // both windings
            var rt = new RenderTexture(Res, Res, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            float w = x1 - x0, cx = (x0 + x1) / 2f, cy = height / 2f, half = Mathf.Max(w, height) / 2f;
            var camPos = new Vector3(cx, cy, z - 60);
            var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(camPos, Quaternion.identity, Vector3.one).inverse;
            var proj = Matrix4x4.Ortho(-half, half, -half, half, 1f, 200f);
            var cmd = new CommandBuffer { name = "window roles test" };
            cmd.SetRenderTarget(rt); cmd.ClearRenderTarget(true, true, Color.black);
            cmd.SetViewProjectionMatrices(view, proj);
            cmd.SetGlobalVector("_WorldSpaceCameraPos", camPos);
            cmd.SetGlobalVector("_MainLightPosition", new Vector4(0, .6f, -.8f, 0));
            cmd.SetGlobalVector("_MainLightColor", Vector4.one);
            cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
            Graphics.ExecuteCommandBuffer(cmd);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(Res, Res, TextureFormat.RGBA32, false, true);
            tex.ReadPixels(new Rect(0, 0, Res, Res), 0, 0); tex.Apply(); RenderTexture.active = prev;
            int pink = 0, cyan = 0, lit = 0;
            foreach (var c in tex.GetPixels())
            {
                Color.RGBToHSV(c, out float h, out float s, out float v);
                if (v < .55f || s < .35f) { if (v > .55f) lit++; continue; }
                lit++;
                float deg = h * 360f;
                if (deg > 310f && deg < 350f) pink++;
                else if (deg > 170f && deg < 205f) cyan++;
            }
            MetroStreetLights.ClearRoleGlobals();
            cmd.Release(); rt.Release();
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(mesh); Object.DestroyImmediate(mat); Object.DestroyImmediate(roleTex);
            Object.DestroyImmediate(look.gameObject);
            return (pink, cyan, lit);
        }

        static int Mid(Lot l) => (l.Z0 + l.Z1) / 2;

        [Test]
        public void NoPinkOrCyanWindow_OnTheMegablockHqOrHospital()
        {
            foreach (var use in new[] { Use.Mega, Use.Hq, Use.Hospital })
            {
                var l = LotOf(use);
                foreach (float mode in new[] { 2f, 3f })
                {
                    var (pink, cyan, lit) = RenderWall(l.X0 + 1, l.X1 - 1, Mid(l), 96, mode, true);
                    Assert.Greater(lit, 500, $"{use} mode {mode}: the wall drew lit windows");
                    Assert.AreEqual(0, pink, $"{use} mode {mode}: brand pink window pixels");
                    Assert.AreEqual(0, cyan, $"{use} mode {mode}: cyan window pixels");
                }
            }
        }

        [Test]
        public void PinkWindows_StillShow_OnSlumLots_AndWithTheRolesOff()
        {
            var slum = LotOf(Use.Slum);
            Assert.Greater(RenderWall(400, 528, Mid(slum), 96, 2, true).pink, 0, "the tenement field (Slum lots) keeps its pink windows");
            var mega = LotOf(Use.Mega);
            Assert.Greater(RenderWall(mega.X0 + 1, mega.X1 - 1, Mid(mega), 96, 2, false).pink, 0, "with the gate off (the procedural city) the old windows draw, so the hue count can see pink");
        }
    }
}
