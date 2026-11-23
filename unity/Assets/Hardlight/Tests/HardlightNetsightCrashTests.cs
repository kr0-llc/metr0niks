using System.Text;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // The Netsight crash (2026-11-23, kr0's Convoy playtest): opening Netsight on the Foundry turns the scene fog off, the first frame then
    // needs HlInkLit's no-fog ForwardLit variant, and the GLCore translator wrote a bool select in HlGround.hlsl's bay-line window as
    // "ERROR missing components in GetBitcastOp()". The GLSL failed to compile, the variant came out with no shader, and the URP SRP Batcher
    // died in Shader::GetShaderLabShader. The guards: never put a material with no shader on a renderer, and the floor shader translates
    // clean with fog on and off. One rule per test.
    public class HardlightNetsightCrashTests
    {
        GameObject root; Material holo, street;

        [SetUp]
        public void Make()
        {
            var sh = Shader.Find("Hidden/InternalErrorShader");
            holo = new Material(sh) { name = "holo" }; street = new Material(sh) { name = "street" };
            root = new GameObject("district");
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject($"column {i},0"); go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshRenderer>().sharedMaterials = new[] { street, street };
            }
        }

        [TearDown]
        public void Drop() { Object.DestroyImmediate(root); if (holo != null) Object.DestroyImmediate(holo); Object.DestroyImmediate(street); }

        MeshRenderer Col(int i) => root.transform.GetChild(i).GetComponent<MeshRenderer>();

        [Test]
        public void ColumnSwapRefusesAMissingHologram()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, null);
            Assert.IsFalse(s.On);
            CollectionAssert.AreEqual(new[] { street, street }, Col(2).sharedMaterials);
        }

        [Test]
        public void ColumnSwapGivesTheStreetBackWhenTheHologramIsDestroyed()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            Object.DestroyImmediate(holo);
            Assert.AreEqual(0, s.Sync());
            Assert.IsFalse(s.On);
            CollectionAssert.AreEqual(new[] { street, street }, Col(2).sharedMaterials);
        }

        [Test]
        public void NewMaterialOnAMissingShaderIsNull()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("missing"));
            Assert.IsNull(HlShaderRefs.NewMaterial("Hardlight/NoSuchShader", "nothing"));
            Assert.IsFalse(HlShaderRefs.Drawable(null));
        }

        // The root cause: every fog variant of HlInkLit's ForwardLit fragment (Netsight's no-fog one first) translates to GLSL with no
        // translator error. Web (GLES3) uses the same translator.
        [TestCase(ShaderCompilerPlatform.OpenGLCore, "")]
        [TestCase(ShaderCompilerPlatform.OpenGLCore, "FOG_LINEAR")]
        [TestCase(ShaderCompilerPlatform.OpenGLCore, "FOG_EXP2")]
        [TestCase(ShaderCompilerPlatform.GLES3x, "")]
        public void InkLitForwardLitTranslatesToGlslWithoutError(ShaderCompilerPlatform api, string fog)
        {
            var sh = HlShaderRefs.Find("Hardlight/InkLit"); Assert.IsNotNull(sh);
            var data = ShaderUtil.GetShaderData(sh);
            var sub = data.GetSubshader(0);
            ShaderData.Pass pass = null;
            for (int i = 0; i < sub.PassCount; i++) if (sub.GetPass(i).Name == "ForwardLit") pass = sub.GetPass(i);
            Assert.IsNotNull(pass, "ForwardLit pass");
            // the crashing variant's lighting keywords (read off the failed GLSL's uniforms): shadows, Forward+ lights, SSAO, light layers
            var kw = new System.Collections.Generic.List<string> { "_MAIN_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS", "_CLUSTER_LIGHT_LOOP", "_SCREEN_SPACE_OCCLUSION", "_LIGHT_LAYERS" };
            if (fog.Length > 0) kw.Add(fog);
            var target = api == ShaderCompilerPlatform.GLES3x ? BuildTarget.WebGL : BuildTarget.StandaloneLinux64;
            var r = pass.CompileVariant(ShaderType.Fragment, kw.ToArray(), api, target, true);   // true: the translated GLSL text
            var msg = new StringBuilder(); foreach (var m in r.Messages) msg.AppendLine(m.message);
            Assert.IsTrue(r.Success, msg.ToString());
            var glsl = r.ShaderData != null ? Encoding.ASCII.GetString(r.ShaderData) : "";
            StringAssert.DoesNotContain("GetBitcastOp", glsl, "the GLSL translator failed on a bool select (write it with step and lerp)");
            StringAssert.DoesNotContain("ERROR missing", glsl);
        }
    }
}
