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
    // an enemy or a mech (they keep Default only). The dressing's own 18 neon-pool lights stay on Default and untouched (plan item 6), so
    // neon on is a pure add. A crew-pink sign's spill is tinted magenta (HlNeonMath.SpillColour) and HlInkLit shades a spill pool with the
    // wall's chroma cut to 0.3, so pink on warm brick never reads government red. Owned by HlLook; its level follows the day-to-night blend
    // (HlDayNight.Spill: none before 0.5, full at 1) and the Neon switch. Day to night (lights review 2026-11-14): the pool is 12, a light keeps its
    // sign while that sign stays among the nearest, and a light that must move fades out, moves and fades in (no 0.5 s teleport). The dressing's
    // own 18 neon-pool lights are driven here too: none in day, the PoolNear (6) nearest ahead of the camera at night (quality low: 4), faded the same way.
    // Camera-local: which signs get a light depends on this machine's camera only, never on anything the sim or the other machine reads.
    public sealed class HlNeonSpill : MonoBehaviour
    {
        public const int MaxLights = 12;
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

        public const float PoolIntensity = 2.4f;   // HlDressing's neon-pool light intensity (the dressing builds them at 2.4, range 20)

        readonly Light[] lights = new Light[MaxLights];
        readonly int[] picked = new int[MaxLights];
        readonly float[] pickedD = new float[MaxLights];
        readonly HlDayNight.Fade fade = new HlDayNight.Fade(MaxLights);
        Func<HlDressing> dressingSource; Func<Camera> camSource; Func<Vector3?> focusSource;
        /// The ground point the spill and pool lights are picked around (HlLook: the mech's x and z at the floor it last stood on); null is the lens, as before.
        /// A jump, a jet or a roof climb raises and pulls back the lens, and the street's lights must not change with it.
        public void SetFocus(Func<Vector3?> f) { focusSource = f; }
        float nextPick; bool on;
        float level, poolLevel; int cap, poolCap; List<HlDressing.Item> fadeItems;
        public HlDayNight.Fade Fader => fade;
        /// Undercity night (look swarm S3): bigger, brighter pools under signs, shop fronts and screens, inside the same 12 lights (1 and 1 elsewhere).
        float rangeScale = 1f, intensityScale = 1f;
        public const float UcRangeScale = 1.6f, UcIntensityScale = 1.5f;
        public void SetScale(float range, float intensity) { rangeScale = range; intensityScale = intensity; warm = range > 1f; }
        bool warm;   // Undercity night: spill takes HlNightPools.Policy (sodium and teal; pink and violet fall to sodium at a third)
        Color SpillTint(Color sign)
        {
            if (!warm) return HlNeonMath.SpillColour(sign);
            var c = HlNightPools.Policy(sign, out float k); if (k <= 0f) { c = HlNightPools.Sodium; k = 0.35f; }
            return c * k;
        }
        public float Level => level;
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

        /// The A/B and the tests' shape: on = the night level with the full budget, off = nothing.
        public void SetOn(bool neon) => SetBlend(neon ? 1f : 0f, neon ? MaxLights : 0, neon ? HlDayNight.PoolNear : 0);

        /// HlLook, every time the blend moves: the spill and pool levels follow the schedule (HlDayNight.Spill), the caps are the budget (spill
        /// MaxLights or 0, pool PoolNear, 4 or 0), and the signs' glow follows the sign schedule. Under CullBelow no light is on at all.
        public void SetBlend(float t, int spillCap, int poolCapIn)
        {
            float lv = t >= HlDayNight.CullBelow ? HlDayNight.Spill(t) : 0f;
            level = spillCap > 0 ? lv : 0f; cap = Mathf.Min(spillCap, MaxLights);
            poolLevel = poolCapIn > 0 ? lv : 0f; poolCap = poolCapIn;
            bool was = on; on = level > 0f && cap > 0;
            if (!on && was) foreach (var l in lights) if (l != null) l.enabled = false;
            if (on && !was) nextPick = 0f;
            var d = dressingSource?.Invoke();
            if (d != null) d.SetSignLevel(HlDayNight.SignGlow(t), HlDayNight.Signs(t));
        }

        void LateUpdate()
        {
            var cam = camSource != null ? camSource() : null;
            var d = dressingSource?.Invoke();
            if (cam == null || d == null) return;
            bool repick = Time.unscaledTime >= nextPick;
            if (repick) nextPick = Time.unscaledTime + PickEvery;
            Step(d, cam.transform, Time.unscaledDeltaTime, repick);
        }

        /// One frame of the fade-swap (LateUpdate calls it; the tests drive it with their own dt): the pools, then the spill lights.
        public void Step(HlDressing d, Transform cam, float dt, bool repick)
        {
            UpdatePools(d, cam, dt, repick);
            if (!on) return;
            if (repick)
            {
                if (goneOf != d) { goneOf = d; goneFn = d.IsGone; }
                var cands = d.SpillCandidates.Count > 0 ? d.SpillCandidates : d.Items;   // the signs plus the lit board faces (plaza screen, ad tower), inside the same 12
                int n = SelectNearest(cands, goneFn, focusSource?.Invoke() ?? cam.position, picked, pickedD, cam.forward);
                fade.Retarget(picked, Mathf.Min(n, cap));
                fadeItems = cands;
            }
            if (fadeItems == null) return;
            int moved = fade.Step(dt);
            for (int i = 0; i < MaxLights; i++)
            {
                var l = lights[i]; if (l == null) continue;
                int c = fade.Cur[i];
                if (((moved >> i) & 1) != 0 && c >= 0 && c < fadeItems.Count)
                {
                    var it = fadeItems[c];
                    l.transform.position = SpillPos(it); l.color = SpillTint(it.Colour); l.range = RangeFor(it) * rangeScale;
                }
                float k = c >= 0 && c < fadeItems.Count ? fade.Level[i] * level : 0f;
                if (k > 0.01f) { l.intensity = IntensityFor(fadeItems[c]) * intensityScale * k; l.enabled = true; }
                else l.enabled = false;
            }
        }

        // The dressing's neon pools use the same slot-stable fade-swap as the spill and the lamps: PoolNear slots, each holding one pool light;
        // a slot whose light stays among the poolCap nearest (to the point 20 m ahead of the camera, skipping those behind the lens) keeps it,
        // a slot that must change fades out before it takes the new light, so at most PoolNear (6) are on at any frame, never 12 mid-swap.
        readonly HlDayNight.Fade poolFade = new HlDayNight.Fade(HlDayNight.PoolNear);
        readonly int[] poolPick = new int[HlDayNight.PoolNear]; readonly bool[] poolTaken = new bool[64];
        public HlDayNight.Fade PoolFader => poolFade;
        void UpdatePools(HlDressing d, Transform cam, float dt, bool repick)
        {
            var pl = d.PoolLights; int n = Mathf.Min(pl.Count, poolTaken.Length);
            if (repick)
            {
                var near = focusSource?.Invoke() ?? cam.position + cam.forward * 20f;
                for (int i = 0; i < n; i++) poolTaken[i] = false;
                int want = 0;
                for (int k = 0; k < Mathf.Min(poolCap, poolPick.Length) && poolLevel > 0f; k++)
                {
                    int best = -1; float bd = float.MaxValue;
                    for (int i = 0; i < n; i++)
                    {
                        var l = pl[i]; if (l == null || poolTaken[i]) continue;
                        if (Vector3.Dot(l.transform.position - cam.position, cam.forward) < -Behind) continue;
                        float dd = (l.transform.position - near).sqrMagnitude;
                        if (dd < bd) { bd = dd; best = i; }
                    }
                    if (best < 0) break;
                    poolTaken[best] = true; poolPick[want++] = best;
                }
                poolFade.Retarget(poolPick, want);
            }
            poolFade.Step(dt);
            for (int i = 0; i < pl.Count; i++) if (pl[i] != null) pl[i].enabled = false;
            for (int s2 = 0; s2 < poolFade.Slots; s2++)
            {
                int c = poolFade.Cur[s2];
                if (c < 0 || c >= pl.Count || pl[c] == null) continue;
                float k = poolFade.Level[s2] * poolLevel;
                if (k > 0.01f) { pl[c].intensity = PoolIntensity * k; pl[c].enabled = true; }
            }
        }

        /// Moves the lights to the MaxLights signs nearest `near` (fallen chunks skipped); the rest switch off. No allocation.
        public int Pick(List<HlDressing.Item> items, Func<int, bool> gone, Vector3 near, Vector3 facing = default)
        {
            int n = Mathf.Min(SelectNearest(items, gone, near, picked, pickedD, facing), cap > 0 ? cap : MaxLights);
            fade.Snap(picked, n); fadeItems = items;
            for (int i = 0; i < MaxLights; i++)
            {
                var l = lights[i];
                if (l == null) continue;
                if (i >= n) { l.enabled = false; continue; }
                var it = items[picked[i]];
                l.transform.position = SpillPos(it);
                l.color = HlNeonMath.SpillColour(it.Colour);
                l.range = RangeFor(it); l.intensity = IntensityFor(it) * level;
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
                if (!IsSign(it.Kind) || it.Hidden || (gone != null && gone(it.Chunk))) continue;   // V3: a hidden piece throws no light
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
