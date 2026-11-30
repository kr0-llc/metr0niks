using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // A section lifted out of a Neon demo scene keeps that scene's baked lightmaps: on load it appends its lightmaps to the
    // global set and points each of its renderers back at its own texels. Sections are not static-batched (batching would
    // bake the old lightmap UVs into the combined mesh first).
    [DefaultExecutionOrder(-100)]
    public class SoBakedLight : MonoBehaviour
    {
        public Texture2D[] Color, Dir, Mask;
        public List<Renderer> Renderers = new List<Renderer>();
        public List<int> Index = new List<int>();
        public List<Vector4> ScaleOffset = new List<Vector4>();

        void Awake()
        {
            var have = new List<LightmapData>(LightmapSettings.lightmaps ?? new LightmapData[0]);
            int b = have.Count;
            for (int i = 0; i < (Color?.Length ?? 0); i++)
                have.Add(new LightmapData { lightmapColor = Color[i], lightmapDir = Dir != null && i < Dir.Length ? Dir[i] : null, shadowMask = Mask != null && i < Mask.Length ? Mask[i] : null });
            LightmapSettings.lightmaps = have.ToArray();
            for (int i = 0; i < Renderers.Count; i++)
            {
                var r = Renderers[i];
                if (!r || Index[i] < 0 || Index[i] >= 65534) continue;
                r.lightmapIndex = b + Index[i];
                r.lightmapScaleOffset = ScaleOffset[i];
            }
        }
    }
}
