using System;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Day to night (BOARD.md, Juggernaut plan item 7; tech-artist lights review 2026-11-14): the whole look as one pure function of the blend
    // t in [0, 1]. t comes from the sim (Raid.NightBlend, a function of the Tick, so both co-op machines read the same value) or from the
    // `look night` switch; nothing here reads a clock, a random number or the frame rate. Three keys over the sky, fog, ambient, key light,
    // facade grade and the post: Day (0, the ink v2 look, exactly HlLook.Day), Dusk (0.5, a warm key and a pink horizon: a straight
    // Day-to-Night lerp passes through grey) and Night (1, exactly HlLook.Night). The sim's blend is already a smoothstep, so the segments
    // between keys are linear in t. The post (saturation, bloom, LUT) goes straight Day to Night on its own schedule.
    // Schedules are smoothsteps over [on, full]: lamps first, then signs, then windows room by room, then spill and pool lights.
    public static class HlDayNight
    {
        public const float LampOn = 0.15f, LampFull = 0.45f;
        public const float SignOn = 0.25f, SignFull = 0.65f;
        public const float WindowOn = 0.40f, WindowFull = 0.85f;   // with the ease-out blend: lamps on at 3.5 s and full at 12 s, signs 6 to 18 s, windows 10 to 27 s
        public const float SpillOn = 0.50f, SpillFull = 1.00f;
        public const float PostOn = 0.30f, PostFull = 1.00f;
        /// No additional light is switched on under this blend (day is the cheap case); every light schedule starts at or above it.
        public const float CullBelow = 0.15f;
        /// Rain (when the `look rain` switch is on) shows only above this blend.
        public const float RainFrom = 0.3f;
        /// A day sign's glow (the share of its night intensity) and the old day window cells' fade-out end, as a share of the window schedule.
        public const float DaySignGlow = 0.25f, DayCellsGoneAt = 0.5f;
        /// A room's own switch-on is spread over this share of the window schedule (the rest is its stagger).
        public const float RoomRamp = 0.25f, RoomSpread = 0.75f;
        /// Fade-swap of a moving light (out, move, in), seconds.
        public const float SwapTime = 0.25f;

        public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        public static float Lamps(float t) => Smooth(LampOn, LampFull, t);
        public static float Signs(float t) => Smooth(SignOn, SignFull, t);
        public static float Windows(float t) => Smooth(WindowOn, WindowFull, t);
        public static float Spill(float t) => Smooth(SpillOn, SpillFull, t);
        public static float Post(float t) => Smooth(PostOn, PostFull, t);

        /// One room's share lit when the window schedule is at w: r in [0, 1] is the room's own hash (HlNeonMath.RoomStagger), so rooms
        /// light one by one between w = 0 and 1. Mirrored by HlRoom in HlInkLit.shader.
        public static float RoomOn(float w, float r) => Smooth(r * RoomSpread, r * RoomSpread + RoomRamp, w);

        /// The old day window cells' weight (they fade out as the lit rooms come in).
        public static float DayCells(float w) => 1f - Smooth(0f, DayCellsGoneAt, w);

        /// A sign's glow as a share of its night glow: DaySignGlow in day, 1 once the signs are on. The halo is the schedule alone.
        public static float SignGlow(float t) => Mathf.Lerp(DaySignGlow, 1f, Signs(t));

        // ---- the Dusk key (sRGB colours, as HlLook's)
        public static readonly HlLook.LookValues Dusk = new HlLook.LookValues
        {
            FogColor = new Color(0.34f, 0.27f, 0.40f), FogStart = 140f, FogEnd = 640f,
            Ambient = new Color(0.30f, 0.28f, 0.42f), Background = new Color(0.30f, 0.23f, 0.40f),
            Key = HlPalette.Hex("ffa07a"), KeyIntensity = 0.9f,
            // sky colours from ASSET-063 avenue-dusk-boss (indigo top, orange-pink horizon); its lamp and sign strength is NOT copied (that frame reads nearer 65%)
            SkyTop = new Color(0.24f, 0.22f, 0.42f), SkyBottom = new Color(0.92f, 0.52f, 0.44f),
            Haze = new Color(1f, 0.46f, 0.66f, 0.22f),
            LobePink = HlPalette.Hex("ff4f9a"), LobeCyan = HlPalette.Hex("38e1ff"), Lobes = 0.7f,
            Saturation = -9f,
            Facade = true, ShadowTint = new Color(0.66f, 0.64f, 0.82f), PaperTint = 0.14f, Grade = new Vector4(0.36f, 1.34f, 0.92f, 0.055f),
            BloomThreshold = 1.05f, BloomIntensity = 0.95f, BloomScatter = 0.6f, BloomTint = new Color(1f, 0.78f, 0.94f), LutWeight = 0.2f,
        };

        // ---- the Foundry's day key (fix round W, item e: the walkthrough's and the final captures' day pass read as night blue, not a
        // working day). An overcast industrial day: a grey-white sky with a little blue, a soft warm-white key, neutral shadows (the Day key's
        // shadow tint leans blue: 0.78, 0.82, 0.92), a lighter grey haze, a touch more gain and lift. Only the Foundry Belt reads it
        // (HlLook.ApplyAt, HlFogRules.At with FoundryDayOn); the Undercity keeps HlLook.Day exactly. Post (bloom, saturation) as Day.
        public static readonly HlLook.LookValues FoundryDay = new HlLook.LookValues
        {
            FogColor = new Color(0.62f, 0.63f, 0.67f), FogStart = 160f, FogEnd = 720f,
            Ambient = new Color(0.46f, 0.47f, 0.52f), Background = new Color(0.70f, 0.72f, 0.76f),
            Key = HlPalette.Hex("f2ebe0"), KeyIntensity = 1.15f,
            SkyTop = new Color(0.60f, 0.66f, 0.76f), SkyBottom = new Color(0.86f, 0.86f, 0.86f),
            Haze = new Color(1f, 0.5f, 0.78f, 0.06f),
            LobePink = HlPalette.Hex("ff4f9a"), LobeCyan = HlPalette.Hex("38e1ff"), Lobes = 0f,
            Saturation = 0f,
            Facade = true, ShadowTint = new Color(0.86f, 0.86f, 0.89f), PaperTint = 0.2f, Grade = new Vector4(0.32f, 1.22f, 1.0f, 0.085f),
            BloomThreshold = HlNeonPost.DayThreshold, BloomIntensity = HlNeonPost.DayIntensity, BloomScatter = HlNeonPost.DayScatter, BloomTint = HlNeonPost.DayTint, LutWeight = 0f,
        };
        /// The A/B switch for the Foundry day key (on: FoundryDay; off: HlLook.Day everywhere, the look before fix round W).
        public static bool FoundryDayOn = true;

        static Color C(Color a, Color b, float u)   // a linear-space lerp of two sRGB colours
        {
            if (u <= 0f) return a; if (u >= 1f) return b;
            var l = Color.Lerp(a.linear, b.linear, u); l.a = Mathf.Lerp(a.a, b.a, u);
            return l.gamma;
        }
        static float L(float a, float b, float u) => a + (b - a) * u;
        static Vector4 V(Vector4 a, Vector4 b, float u) => new Vector4(L(a.x, b.x, u), L(a.y, b.y, u), L(a.z, b.z, u), L(a.w, b.w, u));

        /// The look at blend t (clamped): Blend(0) is HlLook.Day and Blend(1) is HlLook.Night exactly. Facade is always set (Day writes
        /// InkGrade's own values, so writing it every frame changes nothing at t = 0). Pure.
        public static HlLook.LookValues Blend(float t) => Blend(t, false);

        /// The look at blend t with the day key of the district: foundry (and FoundryDayOn) takes FoundryDay at t = 0, else HlLook.Day.
        /// Dusk and Night are shared. Pure.
        public static HlLook.LookValues Blend(float t, bool foundry) => Blend(t, foundry, false);

        /// The same with the district's night: the Undercity (look swarm S3) ends on HlLook.UndercityNight, every other district on HlLook.Night.
        public static HlLook.LookValues Blend(float t, bool foundry, bool undercity)
        {
            var d = foundry && FoundryDayOn ? FoundryDay : HlLook.Day; var n = undercity ? HlLook.UndercityNight : HlLook.Night;
            if (!(t > 0f)) return d;        // also NaN
            if (t >= 1f) return n;
            bool lo = t < 0.5f; var a = lo ? d : Dusk; var b = lo ? Dusk : n; float u = lo ? t * 2f : (t - 0.5f) * 2f;
            var r = new HlLook.LookValues
            {
                FogColor = C(a.FogColor, b.FogColor, u), FogStart = L(a.FogStart, b.FogStart, u), FogEnd = L(a.FogEnd, b.FogEnd, u),
                Ambient = C(a.Ambient, b.Ambient, u), Background = C(a.Background, b.Background, u),
                Key = C(a.Key, b.Key, u), KeyIntensity = L(a.KeyIntensity, b.KeyIntensity, u),
                SkyTop = C(a.SkyTop, b.SkyTop, u), SkyBottom = C(a.SkyBottom, b.SkyBottom, u),
                Haze = C(a.Haze, b.Haze, u),
                LobePink = n.LobePink, LobeCyan = n.LobeCyan, Lobes = L(a.Lobes, b.Lobes, u),
                Facade = true, ShadowTint = C(a.ShadowTint, b.ShadowTint, u), PaperTint = L(a.PaperTint, b.PaperTint, u), Grade = V(a.Grade, b.Grade, u),
            };
            float p = Post(t);
            r.Saturation = L(d.Saturation, n.Saturation, p);
            r.BloomThreshold = L(d.BloomThreshold, n.BloomThreshold, p); r.BloomIntensity = L(d.BloomIntensity, n.BloomIntensity, p);
            r.BloomScatter = L(d.BloomScatter, n.BloomScatter, p); r.BloomTint = C(d.BloomTint, n.BloomTint, p);
            r.LutWeight = L(d.LutWeight, n.LutWeight, p);
            r.LutKind = n.LutKind; r.PostExposure = L(d.PostExposure, n.PostExposure, p); r.ContrastAdd = L(d.ContrastAdd, n.ContrastAdd, p);
            r.FlatShadow = n.FlatShadow; r.FlatShadow.a = n.FlatShadow.a * p;   // the weight of the night's flat shadow tint
            return r;
        }

        // ---- the driver

        /// The blend the Undercity shows under the default switch (look swarm S3, kr0 2026-11-23: the Undercity plays at night in rain; `look night off`
        /// is the day switch, `look night 0.3` a fixed one). In a raid with the Undercity look on and the switch at auto, the sim's blend is not read. Pure.
        public static float TargetFor(Hardlight.Runtime.Dressing.NightMode mode, float fixedT, float raidBlend, bool menu, bool undercityLook)
            => Target(mode, fixedT, undercityLook && !menu && mode == Hardlight.Runtime.Dressing.NightMode.Auto ? 1f : raidBlend, menu);

        /// The blend a look shows: the switch (`look night auto|on|off|<0..1>`), else the sim's blend; the title, garage, briefing and
        /// lobby screens, and no raid at all, show day. Pure.
        public static float Target(Hardlight.Runtime.Dressing.NightMode mode, float fixedT, float raidBlend, bool menu)
        {
            switch (mode)
            {
                case Hardlight.Runtime.Dressing.NightMode.On: return 1f;
                case Hardlight.Runtime.Dressing.NightMode.Off: return 0f;
                case Hardlight.Runtime.Dressing.NightMode.Fixed: return Mathf.Clamp01(fixedT);
                default: return menu ? 0f : Mathf.Clamp01(raidBlend);
            }
        }

        /// What the light budget allows at blend t with the quality switch: the most spill and pool lights lit, and whether the LUT and bloom run.
        public struct Budget { public int Spill, Pool, Lamps; public bool Lut, Bloom, Rain; }
        public const int PoolNear = 6, PoolNearLow = 4;
        public static Budget BudgetFor(float t, bool low, bool rainSwitch)
        {
            var b = new Budget { Lamps = t >= CullBelow ? 4 : 0, Spill = t >= SpillOn ? (low ? 0 : HlNeonSpill.MaxLights) : 0, Pool = t >= SpillOn ? (low ? PoolNearLow : PoolNear) : 0 };
            b.Lut = !low; b.Bloom = !low; b.Rain = rainSwitch && !low && t > RainFrom;
            return b;
        }

        // ---- light fade-swap: a light never teleports (it fades out, moves, fades in) and keeps its slot while its target stays picked

        /// Slots of moving lights. Retarget(want, n) hands the new nearest set; Step(dt) advances every fade and returns a bit mask of the
        /// slots that finished fading out and now sit on their new target (Cur) - the caller moves those lights. Allocation free; at most 31 slots.
        public sealed class Fade
        {
            public readonly int[] Cur, Tgt; public readonly float[] Level;
            public Fade(int slots) { Cur = new int[slots]; Tgt = new int[slots]; Level = new float[slots]; for (int i = 0; i < slots; i++) Cur[i] = Tgt[i] = -1; }
            public int Slots => Cur.Length;

            /// Slots whose target is still wanted keep it; the free slots take the remaining wants in order. A slot with no want fades out.
            public void Retarget(int[] want, int n)
            {
                int used = 0;
                for (int i = 0; i < Tgt.Length; i++)
                {
                    Tgt[i] = -1;
                    for (int k = 0; k < n; k++) if (want[k] == Cur[i] && Cur[i] >= 0 && ((used >> k) & 1) == 0) { Tgt[i] = Cur[i]; used |= 1 << k; break; }
                }
                int next = 0;
                for (int i = 0; i < Tgt.Length; i++)
                {
                    if (Tgt[i] >= 0) continue;
                    while (next < n && ((used >> next) & 1) == 1) next++;
                    if (next < n) { Tgt[i] = want[next]; used |= 1 << next; }
                }
            }

            public int Step(float dt)
            {
                int moved = 0; float k = dt / SwapTime;
                for (int i = 0; i < Cur.Length; i++)
                {
                    if (Tgt[i] != Cur[i])
                    {
                        Level[i] -= k;
                        if (Level[i] <= 0f) { Level[i] = 0f; Cur[i] = Tgt[i]; moved |= 1 << i; }
                    }
                    else if (Cur[i] >= 0) Level[i] = Mathf.Min(1f, Level[i] + k);
                    else Level[i] = 0f;
                }
                return moved;
            }

            /// Snap: slot i holds want[i] at full level (the immediate pick, and what tests read); the rest are empty.
            public void Snap(int[] want, int n)
            {
                for (int i = 0; i < Cur.Length; i++) { Cur[i] = Tgt[i] = i < n ? want[i] : -1; Level[i] = i < n ? 1f : 0f; }
            }
        }
    }
}
