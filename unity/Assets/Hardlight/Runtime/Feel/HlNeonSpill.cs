using System;
using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Cyberpunk lighting round 1 (BOARD.md plan items 5 and 6, tech-artist): every lit sign colours its wall (black-market-street-v1.jpg).
    // A pool of MaxLights unshadowed point lights made once; every PickEvery seconds they move to the signs nearest the camera, skipping
    // those more than Behind metres behind it (blade, fascia and vertical signs of HlDressing.Items, skipping chunks that fell). HlInkLit's two-band pool draws them
    // as ink bands. Each light carries only HlLook.SpillLayer, so it lights district and dressing renderers (which carry that bit) and never
    // an enemy or a mech (they keep Default only). Under neon the dressing's own 18 neon-pool lights (range 20) move to SpillLayer too, so
    // no sign tints a government unit pink; neon off puts them back on Default. Owned by HlLook; on only under LookProfile.Night and Neon.
    // Camera-local: which signs get a light depends on this machine's camera only, never on anything the sim or the other machine reads.
    public sealed class HlNeonSpill : MonoBehaviour
    {
        public const int MaxLights = 16;
        public const float Range = 8f, RangeMin = 6f, RangeMax = 10f, Intensity = 2f, OutFromFace = 1f, PickEvery = 0.5f, Behind = 6f;
        /// Round 1 retune (the cyan signs under the deck showed no pool): a small sign throws a wider, brighter pool than a big one, whose
        /// own halo already reads. Face area SmallArea m2 or less: SmallRange / SmallIntensity; BigArea or more: Range / Intensity; between, a smoothstep.
        public const float SmallArea = 4f, BigArea = 16f, SmallRange = 10f, SmallIntensity = 3f;

        /// The lit face of a sign in m2 (a blade shows its long side).
        public static float FaceArea(in HlDressing.Item it) => it.Size.y * (it.Kind == HlDressing.Kind.BladeSign ? it.Size.z : it.Size.x);
        static float Small(in HlDressing.Item it) => 1f - HlNeonMath.SmoothStep(SmallArea, BigArea, FaceArea(it));
        public static float RangeFor(in HlDressing.Item it) => ClampRange(Mathf.Lerp(Range, SmallRange, Small(it)));
        public static float IntensityFor(in HlDressing.Item it) => Mathf.Lerp(Intensity, SmallIntensity, Small(it));

        public static float ClampRange(float r) => Mathf.Clamp(r, RangeMin, RangeMax);
        /// The rendering layers a light lights (URP reads UniversalAdditionalLightData.renderingLayers, not Light.renderingLayerMask).
        public static uint LayersOf(Light l) => l.GetUniversalAdditionalLightData().renderingLayers;
        public static bool IsSign(HlDressing.Kind k) => k == HlDressing.Kind.BladeSign || k == HlDressing.Kind.FasciaSign || k == HlDressing.Kind.VerticalSign;

        readonly Light[] lights = new Light[MaxLights];
        readonly int[] picked = new int[MaxLights];
        readonly float[] pickedD = new float[MaxLights];
        Func<HlDressing> dressingSource; Func<Camera> camSource;
        float nextPick; bool on;
        HlDressing goneOf; Func<int, bool> goneFn;   // the dressing's IsGone as one cached delegate (no garbage per pick)

        public bool On => on;
        public IReadOnlyList<Light> Lights => lights;
        public int LightsLit { get { int n = 0; foreach (var l in lights) if (l != null && l.enabled) n++; return n; } }
        /// Light components made since Init (the pool is made once: tests check it stays MaxLights).
        public int LightsMade { get; private set; }

        public void Init(Func<HlDressing> dressing, Func<Camera> cam)
        {
            dressingSource = dressing; camSource = cam;
            if (lights[0] != null) return;
            for (int i = 0; i < MaxLights; i++)
            {
                var go = new GameObject("neon spill " + i); go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>(); LightsMade++;
                l.type = LightType.Point; l.range = ClampRange(Range); l.intensity = Intensity; l.shadows = LightShadows.None;
                l.GetUniversalAdditionalLightData().renderingLayers = HlLook.SpillLayer;
                l.enabled = false; lights[i] = l; picked[i] = -1;
            }
        }

        public void SetOn(bool neon)
        {
            on = neon;
            if (!neon) foreach (var l in lights) if (l != null) l.enabled = false;
            Relayer(dressingSource?.Invoke());
            nextPick = 0f;
        }

        void LateUpdate()
        {
            if (!on || camSource == null) return;
            if (Time.unscaledTime < nextPick) return;
            nextPick = Time.unscaledTime + PickEvery;
            var cam = camSource();
            var d = dressingSource?.Invoke();
            if (cam == null || d == null) return;
            Relayer(d);   // a dressing rebuild (look decals, signrule, kinds) makes new pool lights: keep them on the right layer
            if (goneOf != d) { goneOf = d; goneFn = d.IsGone; }
            Pick(d.Items, goneFn, cam.transform.position, cam.transform.forward);
        }

        /// The dressing's neon-pool lights: SpillLayer under neon, Default otherwise (today's look). Only writes when it differs.
        void Relayer(HlDressing d)
        {
            if (d == null) return;
            uint want = on ? HlLook.SpillLayer : RenderingLayerMask.defaultRenderingLayerMask;
            foreach (var l in d.PoolLights)
            {
                if (l == null) continue;
                var ad = l.GetUniversalAdditionalLightData();
                if ((uint)ad.renderingLayers != want) ad.renderingLayers = want;
            }
        }

        /// Moves the lights to the MaxLights signs nearest `near` (fallen chunks skipped); the rest switch off. No allocation.
        public int Pick(List<HlDressing.Item> items, Func<int, bool> gone, Vector3 near, Vector3 facing = default)
        {
            int n = SelectNearest(items, gone, near, picked, pickedD, facing);
            for (int i = 0; i < MaxLights; i++)
            {
                var l = lights[i];
                if (l == null) continue;
                if (i >= n) { l.enabled = false; continue; }
                var it = items[picked[i]];
                l.transform.position = SpillPos(it);
                l.color = it.Colour;
                l.range = RangeFor(it); l.intensity = IntensityFor(it);
                l.enabled = on;
            }
            return n;
        }

        /// Where a sign's light sits: OutFromFace metres out from its face, into the street.
        public static Vector3 SpillPos(in HlDressing.Item it)
        {
            var n = HlDressing.Outward(it.Dir);
            float half = it.Kind == HlDressing.Kind.BladeSign ? 0f : it.Size.z * 0.5f;   // a blade stands out of the wall: light its middle
            return it.Pos + n * (half + OutFromFace);
        }

        /// The indices of the (up to) idx.Length signs nearest `near`, nearest first; returns how many. Insertion into a fixed array.
        /// With a facing direction (the camera's forward) a sign more than Behind metres behind the lens is skipped: its pool is off screen.
        public static int SelectNearest(List<HlDressing.Item> items, Func<int, bool> gone, Vector3 near, int[] idx, float[] dist, Vector3 facing = default)
        {
            int cap = idx.Length, n = 0;
            bool cull = facing.sqrMagnitude > 0.01f;
            for (int k = 0; k < items.Count; k++)
            {
                var it = items[k];
                if (!IsSign(it.Kind) || (gone != null && gone(it.Chunk))) continue;
                if (cull && Vector3.Dot(it.Pos - near, facing) < -Behind) continue;
                float d = (it.Pos - near).sqrMagnitude;
                if (n == cap && d >= dist[n - 1]) continue;
                int j = n < cap ? n++ : cap - 1;
                while (j > 0 && dist[j - 1] > d) { dist[j] = dist[j - 1]; idx[j] = idx[j - 1]; j--; }
                dist[j] = d; idx[j] = k;
            }
            return n;
        }
    }
}
