using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Krew's signs (UcColour.Crew pieces, and at most one old shop neon per block tinted Crew) keep the Krew's hot pink through S1's shop palette pass
    // (ShopGlow, the sign table) and S5's Undercity recolour (UndercityRole, the kit palette remap). Pink and cyan are the Krew's only; a shop sign is
    // amber, orange, warm white or red.
    public class HardlightUndercityKrewSignsTests
    {
        static readonly Color KrewPink = HlPaletteHex("ff4f9a");
        static Color HlPaletteHex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityKitView.ClearCache(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); }

        static bool IsPink(Color c) => Mathf.Abs(c.r - KrewPink.r) + Mathf.Abs(c.g - KrewPink.g) + Mathf.Abs(c.b - KrewPink.b) < 0.06f;

        [Test]
        public void KrewSigns_AreTheKrewPink_AsPlannedAndAsDrawn()
        {
            var d = new District(4, new List<HlEvent>());
            Assume.That(d.Level.Under != null, "no Undercity in this build");
            var go = new GameObject("krew signs dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(d, 4);
                int crew = 0;
                foreach (var p in dr.Uc)
                {
                    if (p.Colour != UcColour.Crew) continue;
                    crew++;
                    Assert.That(IsPink(UndercityPlan.ColourOf(p.Colour)), Is.True, "a Krew sign piece at " + p.Pos + " is not the Krew pink");
                }
                Assert.That(crew, Is.GreaterThan(0), "the plan places Krew signs");
                Assert.That(IsPink(UndercityPlan.ColourOf(UcColour.Crew)), Is.True);
                // the old shop neon tinted Crew keeps the pink; every other tint is a shop colour, never cyan, lime or violet
                foreach (var it in dr.Items)
                {
                    if (!UndercityDressing.OldShopNeon(it, d.Level)) continue;
                    var c = dr.DrawnColour(it);
                    if (IsPink(c)) continue;
                    Color.RGBToHSV(c, out float h, out float s, out _);
                    Assert.That(s > 0.3f && h * 360f > 65f && h * 360f < 345f, Is.False, "a shop sign at " + it.Pos + " is off palette: #" + ColorUtility.ToHtmlStringRGB(c));
                }
                // as drawn: the dressing's neon meshes carry the Krew pink in the linear colour the pieces were given
                int pinkVerts = 0; var lin = KrewPink.linear;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.name != "neon" || mf.sharedMesh == null) continue;
                    foreach (var c in mf.sharedMesh.colors) if (Mathf.Abs(c.r - lin.r) + Mathf.Abs(c.g - lin.g) + Mathf.Abs(c.b - lin.b) < 0.06f) pinkVerts++;
                }
                Assert.That(pinkVerts, Is.GreaterThan(0), "the Krew pink reaches the drawn neon mesh");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
