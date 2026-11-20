using System;
using System.Globalization;

namespace Hardlight.Runtime.Dressing
{
    /// `look night`: Auto follows the sim's day-to-night blend (Raid.NightBlend; the default, so a raid starts in day), On is blend 1,
    /// Off is blend 0, Fixed holds LookProfile.FixedBlend (`look night 0.25`, for captures).
    public enum NightMode { Auto, On, Off, Fixed }

    // The look A/B (BOARD.md, District ambience and State skins; Cyberpunk lighting round 1 added neon; Juggernaut plan item 7 made night a
    // blend and item 8 added rain): seven switches. A dev command (`look old|new`, `look <switch> on|off`, `look night auto|on|off|<0..1>`,
    // `look quality low|high`) flips them at runtime so old and new can be compared at the same camera. View only; nothing here is a rule.
    // Dressing reads Decals, SignRule, Kinds, Boards, Props and BoardWords at Build; HlLook (tech-artist) reads Night, StateSkin, Neon, Rain and Quality.
    public static class LookProfile
    {
        public static readonly string[] Names = { "night", "decals", "signrule", "stateskin", "kinds", "neon", "rain", "boards", "props", "boardwords", "cel", "facade", "signwords", "roofs", "kit", "fog" };

        public static NightMode NightSwitch = NightMode.Auto;   // the day-to-night blend (HlLook, HlDayNight): auto = the sim's blend, a raid starts in day
        public static float FixedBlend;                          // the blend NightMode.Fixed holds
        /// True unless `look night off`: the night look may show (the blend decides how much).
        public static bool Night => NightSwitch != NightMode.Off;
        public static bool Decals = true;       // the quieter ground decals (HlDressing.Ground)
        public static bool SignRule = true;     // signs only over shutters and at corners (HlDressing)
        public static bool StateSkin = true;    // the State red grade on issued bodies (TripoKit)
        public static bool Kinds = true;        // five building kinds: one colour block, trim and roof prop each (HlDressing, BoardPalette)
        public static bool Neon = true;         // the cyberpunk lighting (HlLook): ink-pass grade, window runs, sign spill, haze, LUT, as the blend brings them in
        public static bool Rain = false;        // ambient rain at night (HlWeather); off by default (kr0 2026-11-14), `look rain on` for it
        public static bool RainSet;             // `look rain on|off` was typed since the last look old|new: it overrides op 2's night rain (HlFogRules.RainShown)
        public static bool Fog = true;          // op 2's street fog and sodium lamp glow (HlLookFog, Foundry kit step C); `look fog off` is the district as before
        public static bool Boards = true;       // propaganda and billboards (Billboards, HlDressing): paste-ups, wall, rooftop and pole boards, the plaza screen, the ad tower
        public static bool Props = true;        // the ASSET-032 street props (StreetProps): bollards, stencil plates, vending machines, kiosks, newspaper boxes, barrels
        public static bool BoardWords = false;  // off: boards crop the drawn lettering (text slots hold glyph blocks); on: the ASSET-042 cuts as kr0 kept them, words drawn
        public static int StateFleet = 2;       // the State colour family (TripoKit, tech-artist K): 0 old one-red grade, 1 the red ramp, 2 the family (red, gunmetal, white, grey, sodium orange). `look statefleet 0|1|2`
        public static bool LowQuality = false;  // `look quality low`: no spill lights, 4 pool lights, no LUT, no bloom, no rain (a look value, not an asset)
        // Cel look (JSR paper option 1, kr0 2026-11-18; tech-artist): flat two-band cel shading on mechs and enemies and a thick, even
        // jump-flood outline (mechs heavy, enemies lighter). Needs ink v2 (HlLook.InkV2); off is the v2 look exactly. `look cel on|off`.
        public static bool Cel = true;
        // Buildings pass (tech-artist, kr0 2026-11-18 "improve the buildings"; feedback/synthetic/tech-artist/2026-11-18-buildings-review.md items 1 to 3).
        // facade: the kind-aware facade in HlInkLit (window rhythm per building kind, lit and unlit window variety, sodium spill on the first
        // metres at night, a longer ink fade); DistrictView sets it per material. signwords: the Chinglish sign words (SignWords, SignAtlas)
        // on shop neon, State tickers and megacorp faces. roofs: a second roof prop and a crown per roof, by kind (HlDressing.Props).
        public static bool Facade = true, SignWords = true, Roofs = true;
        // The Foundry Belt building kit (TDD-D52 proposed, kit plan slice 1; DistrictView.Kit): skins on the halls and the flank shed. On by
        // default (tech-artist s2c verdict 2026-11-20: kit on beats kit off; it mounts only on the Foundry Belt, other districts are unchanged); off is
        // today's district exactly. `look kit on|off`; `look new` turns it on, `look old` off.
        public static bool Kit = true;
        // The kit's hall walls (`look kitwalls warm|slate`, coordinator's interim while kr0 decides the hall palette; tech-artist slice 2b
        // change 2): warm (true, the stored default, kr0 2026-11-20: concept A's rust-brown greige mass and
        // its darker partner as trim, DistrictView.KitWarmMass/KitWarmTrim) or slate (false: section 13's Slate mass and Rust trim). Roofs stay the Rust texture either way. Flipping it re-merges the kit.
        public static bool KitWarm = true;
        public const float DefaultFacadeFade = 140f, DefaultSodium = 0.8f, DefaultRoofVariety = 0.7f, DefaultGrime = 1f;
        public static float FacadeFade = DefaultFacadeFade;     // metres where the facade ink is gone (was 80 under ink v2); `look facadefade 140`, 60..220
        public static float Sodium = DefaultSodium;             // sodium street-light spill on the first 6 m of walls at night; `look sodium 0.8`, 0..1.5
        public static float RoofVariety = DefaultRoofVariety;   // share of roofs that get a second prop; `look roofvariety 0.7`, 0..1
        public static float Grime = DefaultGrime;               // facade grime: soot streaks and a dirty plinth; `look grime 1`, 0..2
        public const float DefaultCelBand = 0.4f, DefaultCelLine = 9f, DefaultCelEnemyLine = 4.5f;
        public static float CelBand = DefaultCelBand;            // where light turns to shadow (N.L times shadow, 0..1); `look celband 0.4`
        public static float CelLine = DefaultCelLine;            // the mech outline in px at 1080p; `look celline 9`
        public static float CelEnemyLine = DefaultCelEnemyLine;  // enemies and bosses, px at 1080p, never wider than a mech; `look celenemy 4.5`

        // Raised after any switch changes, so the owners can rebuild (the dressing) or re-apply (HlLook.ApplyProfile).
        public static event Action Changed;

        public static bool Get(string name)
        {
            switch (Norm(name))
            {
                case "night": return Night;
                case "decals": return Decals;
                case "signrule": return SignRule;
                case "stateskin": return StateSkin;
                case "kinds": return Kinds;
                case "neon": return Neon;
                case "rain": return Rain;
                case "boards": return Boards;
                case "props": return Props;
                case "boardwords": return BoardWords;
                case "cel": return Cel;
                case "facade": return Facade;
                case "signwords": return SignWords;
                case "roofs": return Roofs;
                case "kit": return Kit;
                case "fog": return Fog;
                default: throw new ArgumentException("no look switch " + name + " (" + string.Join(" ", Names) + ")");
            }
        }

        // Raises Changed only when the switch actually changes (a repeated `look decals on` rebuilds nothing). `night on` here means auto (the default).
        public static void Set(string name, bool on)
        {
            if (Norm(name) == "night") { SetNight(on ? NightMode.Auto : NightMode.Off); return; }
            if (Norm(name) == "rain" && !RainSet) { RainSet = true; Rain = on; Changed?.Invoke(); return; }   // the first typed rain is an override even when it matches
            if (Get(name) == on) return;
            switch (Norm(name))
            {
                case "decals": Decals = on; break;
                case "signrule": SignRule = on; break;
                case "stateskin": StateSkin = on; break;
                case "kinds": Kinds = on; break;
                case "neon": Neon = on; break;
                case "rain": Rain = on; break;
                case "boards": Boards = on; break;
                case "props": Props = on; break;
                case "boardwords": BoardWords = on; break;
                case "cel": Cel = on; break;
                case "facade": Facade = on; break;
                case "signwords": SignWords = on; break;
                case "roofs": Roofs = on; break;
                case "kit": Kit = on; break;
                case "fog": Fog = on; break;
            }
            Changed?.Invoke();
        }

        public static void SetNight(NightMode mode, float fixedBlend = 0f)
        {
            if (NightSwitch == mode && (mode != NightMode.Fixed || FixedBlend == fixedBlend)) return;
            NightSwitch = mode; FixedBlend = mode == NightMode.Fixed ? fixedBlend : 0f;
            Changed?.Invoke();
        }

        /// Parses the `look night` word: auto, on, off or a number 0..1 (a fixed blend).
        public static void SetNight(string word)
        {
            switch ((word ?? "").ToLowerInvariant())
            {
                case "auto": SetNight(NightMode.Auto); return;
                case "on": case "1": case "true": SetNight(NightMode.On); return;
                case "off": case "0": case "false": SetNight(NightMode.Off); return;
            }
            if (float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float t) && t >= 0f && t <= 1f) { SetNight(NightMode.Fixed, t); return; }
            throw new ArgumentException("look night auto|on|off|0..1");
        }

        /// The grade the State units draw: 0 when StateSkin is off (look old), else StateFleet (clamped 0..2).
        public static int Fleet => !StateSkin ? 0 : StateFleet < 0 ? 0 : StateFleet > 2 ? 2 : StateFleet;

        public static void SetStateFleet(int level)
        {
            level = level < 0 ? 0 : level > 2 ? 2 : level;
            if (StateFleet == level) return;
            StateFleet = level; Changed?.Invoke();
        }

        /// Parses the `look statefleet` word: 0, 1 or 2.
        public static void SetStateFleet(string word)
        {
            if (!int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n < 0 || n > 2) throw new ArgumentException("look statefleet 0|1|2");
            SetStateFleet(n);
        }

        public static void SetQuality(bool low)
        {
            if (LowQuality == low) return;
            LowQuality = low; Changed?.Invoke();
        }

        // look old: night off, the rest off; look new: the defaults (night auto, the eight on, rain and boardwords off: each is its own switch; kit on, and the kit walls warm either way)
        public static void SetAll(bool on)
        {
            var mode = on ? NightMode.Auto : NightMode.Off;
            // the world line weight: look new is its default (1), look old today's even line (0); the kit walls go back to warm either way
            float lw = on ? DefaultLineWeight : 0f;
            bool any = NightSwitch != mode || Decals != on || SignRule != on || StateSkin != on || Kinds != on || Neon != on || Boards != on || Props != on || Cel != on || Facade != on || SignWords != on || Roofs != on || Rain || RainSet || Fog != on || BoardWords || LowQuality || Kit != on || !KitWarm || Feel.HlLook.WorldLineWeight != lw;
            if (on && StateFleet != 2) { StateFleet = 2; any = true; }   // look new is the defaults, the family included
            NightSwitch = mode; FixedBlend = 0f; Decals = SignRule = StateSkin = Kinds = Neon = Boards = Props = Cel = Facade = SignWords = Roofs = on; Rain = false; RainSet = false; Fog = on; BoardWords = false; LowQuality = false; Kit = on; KitWarm = true;
            Feel.HlLook.WorldLineWeight = lw;
            if (any) Changed?.Invoke();
        }

        /// Sets a cel tunable (`look celband|celline|celenemy <n>`): band 0.05..0.95, lines 1..20 px at 1080p.
        public static void SetCelValue(string name, string word)
        {
            if (!float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentException("look " + name + " <number>");
            switch (Norm(name))
            {
                case "celband": CelBand = v < 0.05f ? 0.05f : v > 0.95f ? 0.95f : v; break;
                case "celline": CelLine = v < 1f ? 1f : v > 20f ? 20f : v; break;
                case "celenemy": CelEnemyLine = v < 1f ? 1f : v > 20f ? 20f : v; break;
                default: throw new ArgumentException("look celband|celline|celenemy <number>");
            }
            Changed?.Invoke();
        }

        /// Sets a buildings tunable (`look facadefade|sodium|roofvariety|grime <n>`), clamped (FacadeValue).
        public static void SetFacadeValue(string name, string word)
        {
            if (!float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentException("look " + name + " <number>");
            float c = FacadeValue(name, v);
            switch (Norm(name))
            {
                case "facadefade": FacadeFade = c; break;
                case "sodium": Sodium = c; break;
                case "roofvariety": RoofVariety = c; break;
                case "grime": Grime = c; break;
            }
            Changed?.Invoke();
        }

        /// The world line hierarchy (`look lineweight 0..1`, tech-artist slice 2b): writes HlLook.WorldLineWeight (the global
        /// _HlWorldLineWeight HlInkOutline reads), clamped 0..1; 0 is the even line of ink v2; DefaultLineWeight (1) since the slice 2b
        /// look review (tech-artist: "1 is better. Make it the default"). `look new` restores 1, `look old` 0.
        public static float LineWeight => Feel.HlLook.WorldLineWeightClamped;
        public const float DefaultLineWeight = 1f;

        /// Parses the `look kitwalls` word: warm or slate.
        public static void SetKitWalls(string word)
        {
            bool warm;
            switch ((word ?? "").ToLowerInvariant())
            {
                case "warm": warm = true; break;
                case "slate": warm = false; break;
                default: throw new ArgumentException("look kitwalls warm|slate");
            }
            if (KitWarm == warm) return;
            KitWarm = warm; Changed?.Invoke();
        }

        public static void SetLineWeight(string word)
        {
            if (!float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) throw new ArgumentException("look lineweight <0..1>");
            Feel.HlLook.WorldLineWeight = v < 0f ? 0f : v > 1f ? 1f : v;
            Changed?.Invoke();
        }

        /// The clamp of each buildings tunable: facadefade 60..220 m, sodium 0..1.5, roofvariety 0..1, grime 0..2.
        public static float FacadeValue(string name, float v)
        {
            switch (Norm(name))
            {
                case "facadefade": return v < 60f ? 60f : v > 220f ? 220f : v;
                case "sodium": return v < 0f ? 0f : v > 1.5f ? 1.5f : v;
                case "roofvariety": return v < 0f ? 0f : v > 1f ? 1f : v;
                case "grime": return v < 0f ? 0f : v > 2f ? 2f : v;
                default: throw new ArgumentException("look facadefade|sodium|roofvariety|grime <number>");
            }
        }

        static string Norm(string s) => (s ?? "").ToLowerInvariant().Replace("-", "").Replace("_", "");

        public static string Describe()
        {
            var sb = new System.Text.StringBuilder("look");
            foreach (var n in Names)
            {
                sb.Append(' ').Append(n).Append(' ');
                if (n == "night") sb.Append(NightSwitch == NightMode.Fixed ? FixedBlend.ToString("0.##", CultureInfo.InvariantCulture) : NightSwitch.ToString().ToLowerInvariant());
                else sb.Append(Get(n) ? "on" : "off");
            }
            sb.Append(" statefleet ").Append(StateFleet);
            sb.Append(" celband ").Append(CelBand.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(" celline ").Append(CelLine.ToString("0.#", CultureInfo.InvariantCulture))
              .Append(" celenemy ").Append(CelEnemyLine.ToString("0.#", CultureInfo.InvariantCulture));
            sb.Append(" facadefade ").Append(FacadeFade.ToString("0", CultureInfo.InvariantCulture))
              .Append(" sodium ").Append(Sodium.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(" roofvariety ").Append(RoofVariety.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(" grime ").Append(Grime.ToString("0.##", CultureInfo.InvariantCulture));
            sb.Append(" lineweight ").Append(LineWeight.ToString("0.##", CultureInfo.InvariantCulture));
            sb.Append(" kitwalls ").Append(KitWarm ? "warm" : "slate");
            sb.Append(" quality ").Append(LowQuality ? "low" : "high");
            return sb.ToString();
        }
    }
}
