using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    public class HardlightShaderTests
    {
        [Test]
        public void EveryRequiredShaderIsHeldByTheResourcesAsset()
        {
            // The same path a build uses: only Resources assets (and what they reference) survive Shader.Find in a player.
            Assert.That(HlShaderRefs.Missing(), Is.Empty);
        }

        [Test]
        public void InkLit_CompilesForTheWebAndVulkan_EveryPass()
        {
            // a real compile of every HlInkLit pass for the web (GLES3) and Vulkan, vertex and fragment, with no graphics device needed;
            // ForwardLit also with its shadow, extra light, light layer and fog keywords on (the kit glow's _EmissionFromVertex path is a branch)
            var sh = HlShaderRefs.Find("Hardlight/InkLit");
            Assert.That(sh, Is.Not.Null);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(sh), "compiles on this graphics API");
            var sub = UnityEditor.ShaderUtil.GetShaderData(sh).GetSerializedSubshader(0);
            var lit = new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHTS", "_LIGHT_LAYERS", "FOG_LINEAR" };
            foreach (var (plat, target) in new[] { (UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x, UnityEditor.BuildTarget.WebGL), (UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan, UnityEditor.BuildTarget.StandaloneLinux64) })
                for (int i = 0; i < sub.PassCount; i++)
                    foreach (var kw in i == 0 ? new[] { new string[0], lit } : new[] { new string[0] })
                        foreach (var st in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment })
                        {
                            var r = sub.GetPass(i).CompileVariant(st, kw, plat, target);
                            var msg = new System.Text.StringBuilder(); foreach (var m in r.Messages) msg.Append(m.message).Append(" (line ").Append(m.line).Append(") ");
                            Assert.That(r.Success, Is.True, $"{plat} pass {i} {st} [{string.Join(" ", kw)}]: {msg}");
                        }
        }

        [Test]
        public void EveryRequiredShaderResolvesByName()
        {
            foreach (var n in HlShaderRefs.Required) Assert.That(Shader.Find(n), Is.Not.Null, n);
        }
    }
}
