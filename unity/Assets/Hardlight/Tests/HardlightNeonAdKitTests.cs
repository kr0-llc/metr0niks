using System.IO;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Neon ads slice 3b-1: the baked, git-ignored, pack-derived NeonAdKit (Hardlight > Build > Bake Neon Ad Kit, needs `npm run packs:link`). A thread whose packs were never linked
    // Ignores these with a log line; a thread that linked them and has no kit fails with the one message every fail-clear place uses. Never a silent green.
    public class HardlightNeonAdKitTests
    {
        const string Msg = "Neon ad kit missing: run npm run packs:link, then Hardlight > Build > Bake Neon Ad Kit";
        const string AssetPath = "Assets/Hardlight/Resources/NeonAds/NeonAdKit.asset";

        static NeonAdKit Kit()
        {
            var k = NeonAdKit.TryLoad();
            if (k == null || k.pieces == null || k.pieces.Length < NeonAdKit.Expected)
            {
                if (!Directory.Exists(Path.Combine(Application.dataPath, "_DLNK/Neon props - Ads"))) { Debug.Log("[NeonAdKit] packs never linked in this project: the kit tests are ignored (" + Msg + ")"); Assert.Ignore(Msg); }
                Assert.Fail(Msg);
            }
            return k;
        }

        [Test] public void TheFailClearMessageIsTheOneTheBuildAndTheMountUse()
        {
            Assert.AreEqual(Msg, NeonAdKit.MissingMessage);
            string root = Path.Combine(Application.dataPath, "Hardlight/Runtime");
            StringAssert.Contains("NeonAdKit.MissingMessage", File.ReadAllText(Path.Combine(root, "Editor/HardlightBuild.cs")), "the build preflight throws it");
            StringAssert.Contains("RequireNeonAdKit();", File.ReadAllText(Path.Combine(root, "Editor/HardlightBuild.cs")));
            StringAssert.Contains("NeonAdKit.Require()", File.ReadAllText(Path.Combine(root, "Dressing/Undercity/UndercityLandmark.cs")), "the mount asserts the kit, no null fallback");
        }

        [Test] public void TheKitHasTwelvePiecesEachWithAMesh()
        {
            var k = Kit();
            Assert.AreEqual(NeonAdKit.Expected, k.pieces.Length);
            Assert.DoesNotThrow(() => NeonAdKit.Require());
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var p in k.pieces) { Assert.IsNotNull(p.mesh, p.id); Assert.Greater(p.mesh.vertexCount, 20, p.id); Assert.IsTrue(ids.Add(p.id), "unique id " + p.id); }
            foreach (var id in new[] { NeonAdKit.Vertical, NeonAdKit.Wide, NeonAdKit.Ultra, NeonAdKit.Square, NeonAdKit.CornerV, NeonAdKit.CornerW, NeonAdKit.CornerS, NeonAdKit.Post }) Assert.IsNotNull(k.Get(id), id);
        }

        [Test] public void EveryScreenMountNamesAKitPiece()
        {
            var k = Kit();
            foreach (AdMount m in System.Enum.GetValues(typeof(AdMount)))
            {
                if (m == AdMount.Sign || UndercityAdSites.IsRoof(m)) continue;
                Assert.IsNotNull(k.Get(NeonAdKit.IdFor(m)), m + " -> " + NeonAdKit.IdFor(m));
            }
            Assert.AreEqual(NeonAdKit.Vertical, NeonAdKit.IdFor(AdMount.WallV)); Assert.AreEqual(NeonAdKit.Wide, NeonAdKit.IdFor(AdMount.WallW));
            Assert.AreEqual(NeonAdKit.Ultra, NeonAdKit.IdFor(AdMount.WallU)); Assert.AreEqual(NeonAdKit.Square, NeonAdKit.IdFor(AdMount.WallS));
        }

        [Test] public void TheQuadAndStripRectsSitInsideTheFrameAndTheFaceLooksPlusZ()
        {
            var k = Kit();
            foreach (var id in new[] { NeonAdKit.Vertical, NeonAdKit.Wide, NeonAdKit.Ultra, NeonAdKit.Square })
            {
                var p = k.Get(id); var b = p.bounds;
                Assert.GreaterOrEqual(p.quad.xMin, b.min.x - 1e-3f, id); Assert.LessOrEqual(p.quad.xMax, b.max.x + 1e-3f, id);
                Assert.GreaterOrEqual(p.quad.yMin, b.min.y - 1e-3f, id); Assert.LessOrEqual(p.quad.yMax, b.max.y + 1e-3f, id);
                Assert.Greater(p.strip.width, p.quad.width - 1e-3f, id + " strip outlines the quad"); Assert.Greater(p.strip.height, p.quad.height - 1e-3f, id);
                Assert.LessOrEqual(p.strip.xMax, b.max.x + 1e-3f, id); Assert.LessOrEqual(p.strip.yMax, b.max.y + 1e-3f, id);
                Assert.AreEqual(1, p.wings, id);
                Assert.Less(b.min.z, -0.3f, id + ": the body stands behind the lit plane"); Assert.Less(b.max.z, 0.2f, id + ": nothing far in front of it");
            }
            foreach (var id in new[] { NeonAdKit.CornerV, NeonAdKit.CornerW, NeonAdKit.CornerS })
            {
                var p = k.Get(id); Assert.AreEqual(2, p.wings, id); Assert.AreEqual(1f, p.vertexSign.x, id + " canonical: the vertex at +x +z"); Assert.AreEqual(1f, p.vertexSign.y, id);
                Assert.Greater(p.quad.width, 3f, id + " wing width");
                Assert.LessOrEqual(p.bounds.max.x, 0.05f, id + " the L stands behind its vertex"); Assert.LessOrEqual(p.bounds.max.z, 0.05f, id);
            }
        }

        [Test] public void ThePiecesCarryVertexColourOnlyInTheRoleColoursAndNoPackTextureOrMaterial()
        {
            var k = Kit();
            Color G = HlRole("3a3f48"), D = HlRole("1e2126"), W = HlRole("555c66");
            foreach (var p in k.pieces)
            {
                var cols = p.mesh.colors; Assert.AreEqual(p.mesh.vertexCount, cols.Length, p.id + " has vertex colour");
                foreach (var c in cols) Assert.IsTrue(Near(c, G) || Near(c, D) || Near(c, W), p.id + " " + c + " is a role colour (gunmetal, dark steel, worn edge): no pack tint");
                Assert.AreEqual(0, p.mesh.uv.Length, p.id + " no uv: no pack texture");
            }
            var deps = UnityEditor.AssetDatabase.GetDependencies(AssetPath, true);
            foreach (var d in deps) Assert.IsTrue(d == AssetPath || d.EndsWith(".cs"), "the kit depends on nothing of the pack, only its own script: " + d);
        }

        [Test] public void NoRoleColourIsCyanOrTheKrewPink()
        {
            foreach (var h in new[] { "3a3f48", "1e2126", "555c66" })
            {
                var c = Color.white; ColorUtility.TryParseHtmlString("#" + h, out c); Color.RGBToHSV(c, out float hue, out _, out float v);
                Assert.IsFalse(hue > 0.45f && hue < 0.55f && v > 0.5f, "no cyan " + h);
                Assert.IsFalse(Mathf.Abs(hue - 0.93f) < 0.04f, "no ff4f9a " + h);
            }
        }

        [Test] public void TheFramesArePackLightTrisAndInsideTheBudget()
        {
            var k = Kit(); int tris = 0;
            foreach (var id in new[] { NeonAdKit.Vertical, NeonAdKit.Wide, NeonAdKit.Ultra, NeonAdKit.Square }) { int t = k.Get(id).mesh.triangles.Length / 3; Assert.LessOrEqual(t, 200, id); tris += t; }
            Assert.LessOrEqual(tris, 800);
            Assert.LessOrEqual(k.Get(NeonAdKit.Post).mesh.triangles.Length / 3, 400, "the mast beam");
        }

        static Color HlRole(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c.linear; }
        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) < 2e-3f && Mathf.Abs(a.g - b.g) < 2e-3f && Mathf.Abs(a.b - b.b) < 2e-3f;
    }
}
