namespace Hardlight.Runtime.Feel
{
    /// <summary>
    /// GDD-D253: the minimap radar's feel numbers (Ui.MinimapRadar reads them), from the behaviour demo (art/hardlight/ui/minimap-radar/page-source.html,
    /// option B). Plain and linear for now; the juicer tunes them. Pixel widths are at the scope's full Size (285 px at 1080 p). Engine-free.
    /// </summary>
    public static class RadarFeel
    {
        // the pulse: one thin, low-contrast ring leaves the centre each period and fades to nothing at the rim; a wide faint glow rides with it
        public const float RingAlpha = 0.25f, RingWidth = 2f, GlowAlpha = 0.06f, GlowWidth = 10f;
        public static float RingAlphaAt(float phase) => RingAlpha * Clamp01(1f - phase);
        public static float GlowAlphaAt(float phase) => GlowAlpha * Clamp01(1f - phase);

        // a level-up ripple: one ring from the centre to the rim over RippleTime, fading as it goes; reduced effects: a colour fade of the rim
        public const float RippleTime = 1.2f, RippleWidth = 4f, RippleReducedWidth = 8f;
        public static float RippleAlpha(float age) => age < 0f || age >= RippleTime ? 0f : 1f - age / RippleTime;
        public static float RippleRadius(float age, bool reduced) => reduced ? 0.98f : Clamp01(age / RippleTime);   // a share of the face radius

        // the patrol chevron on the rim: blinks (the demo's sin(18 t) > -0.3 over its 2 s, t its share of the life) and dims as it goes;
        // reduced effects: a plain fade, no blink
        public const float ChevronBlink = 18f, ChevronOnFrom = -0.3f, ChevronLow = 0.35f, ChevronDim = 0.6f;
        public static float ChevronAlpha(float age, bool reduced)
        {
            if (age < 0f || age >= Ui.RadarRules.ChevronLife) return 0f;
            float t = age / Ui.RadarRules.ChevronLife;
            if (reduced) return 1f - t;
            return ((float)System.Math.Sin(t * ChevronBlink) > ChevronOnFrom ? 1f : ChevronLow) * (1f - t * ChevronDim);
        }

        // reduced effects: the whole scope refreshes at each period edge and a blip cross-fades in over ReducedFadeIn
        public const float ReducedFadeIn = 0.25f;
        public static float BlipAlpha(float age, bool reduced)
        {
            float a = Ui.RadarRules.Fade(age);
            if (reduced && age < ReducedFadeIn) a *= Clamp01(age / ReducedFadeIn);
            return a;
        }

        // the faint building outlines (map data, never a blip)
        public const float MapAlpha = 0.17f;

        // kr0 report f12b97b1: Trace's wave on the scope. It runs out from the cast point with the street's wave (HlTune.PingWaveTime, in the wave's
        // amber, not the pulse's cyan), a bright ring with a soft glow, then lingers PingLinger at its reach and fades; reduced effects: no growth
        public const float PingAlpha = 0.95f, PingGlowAlpha = 0.3f, PingLinger = 0.6f, PingWidth = 5f;
        public static float PingLife => Sim.HlTune.PingWaveTime + PingLinger;
        public static float PingAlphaAt(float age)
        {
            float run = Sim.HlTune.PingWaveTime;
            if (age < 0f || age >= PingLife) return 0f;   // one end-of-life sum (PingLife), so the fade never leaves a float crumb at its end
            return age <= run ? PingAlpha * (1f - 0.35f * age / run) : PingAlpha * 0.65f * Clamp01(1f - (age - run) / PingLinger);
        }
        public static float PingGrow(float age, bool reduced) => reduced ? 1f : Clamp01(age / Sim.HlTune.PingWaveTime);

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
