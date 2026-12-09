using System;
using System.Collections.Generic;

namespace Hardlight.Runtime.Dressing
{
    /// The whole look on now as plain data (Sandbox Look tab, plan 2026-12-09-sandbox-redesign slice 4, G4): the shader pick, the Flat Kit style, every
    /// tunable the console sets and every A/B switch. Unlike LookSet (the Settings profile slots: eight tunables), this keeps all of them, so
    /// Capture then Apply gives the same Describe(). Plain fields so JsonUtility reads and writes it. View only; nothing here is a rule.
    [Serializable]
    public sealed class LookSnapshot
    {
        public int version = 1;
        public string name = "";
        public int shader, style;
        public float flatSteps, flatShadow, flatGrade, celBand, celLine, celEnemyLine, facadeFade, sodium, roofVariety, grime, lineWeight;
        public int stateFleet;
        public bool kitWarm, lowQuality;
        public int night; public float fixedBlend;     // NightMode and the blend Fixed holds
        public bool rain, rainSet;
        public bool wet; public float wetHolo, wetRim;
        public float inkActorLine, inkEnemyLine, inkSilhouette, inkInterior;   // the Ink look's lines (0 = not stored: a version 1 file from before slice 5 keeps the defaults)
        public string[] switchNames = new string[0];   // every A/B switch by its console name (LookProfile.Get), with its value in switchValues
        public bool[] switchValues = new bool[0];
    }

    public static partial class LookProfile
    {
        /// The A/B switches a snapshot keeps, by console name: the pinned Names list (night and rain are kept apart, they are not plain on/off) and the by-name ones.
        // Lazy (QA 2026-12-09): a static initialiser here ran before LookProfile.cs's Names in the player build (partial-class file order),
        // so Names was null and the whole LookProfile type failed to load (TypeInitializationException every frame, no raid could start).
        static string[] snapshotSwitches;
        public static string[] SnapshotSwitches => snapshotSwitches ??= BuildSnapshotSwitches();
        static string[] BuildSnapshotSwitches()
        {
            var l = new List<string>();
            foreach (var n in Names) if (n != "night" && n != "rain") l.Add(n);
            l.AddRange(new[]
            {
                "heroes", "smoke", "ground", "undercity", "uckit", "uchousing", "ucbldg", "fade", "ucfloor", "smog", "uclanewires", "wetsheen", "indigo", "rimcyan", "crewpool", "ucpodium",
                "ucsafered", "covertone", "ucwindim", "ucholos", "holocanon", "adpics", "admotion", "adpirate", "adface", "washsrc", "linenear", "orbred", "lensnear", "bosslift", "hudkeep",
                "holostreet", "holocap", "adread",
            });
            return l.ToArray();
        }

        /// The look on now as a snapshot (every tunable and switch). Does not touch PlayerPrefs.
        public static LookSnapshot Capture()
        {
            var s = new LookSnapshot
            {
                shader = (int)Shader, style = (int)Style,
                flatSteps = FlatSteps, flatShadow = FlatShadow, flatGrade = FlatGrade, celBand = CelBand, celLine = CelLine, celEnemyLine = CelEnemyLine,
                facadeFade = FacadeFade, sodium = Sodium, roofVariety = RoofVariety, grime = Grime, lineWeight = LineWeight,
                stateFleet = StateFleet, kitWarm = KitWarm, lowQuality = LowQuality, night = (int)NightSwitch, fixedBlend = FixedBlend, rain = Rain, rainSet = RainSet,
                wet = Wet, wetHolo = WetHolo, wetRim = WetRim,
                inkActorLine = InkActorLine, inkEnemyLine = InkEnemyLine, inkSilhouette = InkSilhouette, inkInterior = InkInterior,
            };
            s.switchNames = (string[])SnapshotSwitches.Clone();
            s.switchValues = new bool[s.switchNames.Length];
            for (int i = 0; i < s.switchNames.Length; i++) s.switchValues[i] = Get(s.switchNames[i]);
            return s;
        }

        /// Puts a snapshot on: every value at once, one Changed. Values are clamped to the console ranges; a switch name this build does not know is skipped.
        /// Does not save anything (no PlayerPrefs): the Settings pick stays as the player left it.
        public static void Apply(LookSnapshot s)
        {
            if (s == null) return;
            var raise = Changed;
            Changed = null;   // the one Changed goes out at the end, not one per switch
            try
            {
                Shader = s.shader < 0 || s.shader > (int)ShaderLook.FlatKit ? DefaultShader : (ShaderLook)s.shader;
                Style = s.style < 0 || s.style >= StyleNames.Length ? DefaultStyle : (FlatKitStyle)s.style;
                FlatSteps = (float)Math.Round(Clamp(s.flatSteps, 1f, 4f)); FlatShadow = Clamp(s.flatShadow, 0.2f, 0.9f); FlatGrade = Clamp(s.flatGrade, 0f, 1f);
                CelBand = Clamp(s.celBand, 0.05f, 0.95f); CelLine = Clamp(s.celLine, 1f, 20f); CelEnemyLine = Clamp(s.celEnemyLine, 1f, 20f);
                FacadeFade = FacadeValue("facadefade", s.facadeFade); Sodium = FacadeValue("sodium", s.sodium); RoofVariety = FacadeValue("roofvariety", s.roofVariety); Grime = FacadeValue("grime", s.grime);
                Feel.HlLook.WorldLineWeight = Clamp(s.lineWeight, 0f, 1f);
                StateFleet = s.stateFleet < 0 ? 0 : s.stateFleet > 2 ? 2 : s.stateFleet;
                KitWarm = s.kitWarm; LowQuality = s.lowQuality;
                NightSwitch = s.night < 0 || s.night > (int)NightMode.Fixed ? NightMode.Auto : (NightMode)s.night;
                FixedBlend = NightSwitch == NightMode.Fixed ? Clamp(s.fixedBlend, 0f, 1f) : 0f;
                Rain = s.rain; RainSet = s.rainSet;
                Wet = s.wet; WetHolo = s.wetHolo; WetRim = s.wetRim;
                InkActorLine = s.inkActorLine > 0f ? InkLineValue("actorline", s.inkActorLine) : DefaultInkActorLine;
                InkEnemyLine = s.inkEnemyLine > 0f ? InkLineValue("enemyline", s.inkEnemyLine) : DefaultInkEnemyLine;
                InkSilhouette = s.inkSilhouette > 0f ? InkLineValue("silhouette", s.inkSilhouette) : DefaultInkSilhouette;
                InkInterior = s.inkInterior > 0f ? InkLineValue("interior", s.inkInterior) : DefaultInkInterior;
                if (s.switchNames != null && s.switchValues != null)
                    for (int i = 0; i < s.switchNames.Length && i < s.switchValues.Length; i++)
                    {
                        string n = s.switchNames[i];
                        if (n == "night" || n == "rain") continue;
                        try { Set(n, s.switchValues[i]); } catch (ArgumentException) { }   // an unknown name from an older or newer file
                    }
            }
            finally { Changed = raise; }
            Changed?.Invoke();
        }

        // ---- the Ink look's lines (Sandbox Look tab, slice 5). HlRunner.InkGrade rewrites the look's Silhouette, Interior and ActorLine on every Changed, so the tab's values
        // live here and HlLook.ApplyProfile puts them back over InkGrade (only under ink v2, where the Ink look uses them). The defaults are what InkGrade wrote before.
        public const float DefaultInkActorLine = 4.5f, DefaultInkEnemyLine = Feel.HlLook.DefaultEnemyLine, DefaultInkSilhouette = 2.2f, DefaultInkInterior = 1.2f;
        public static float InkActorLine = DefaultInkActorLine, InkEnemyLine = DefaultInkEnemyLine, InkSilhouette = DefaultInkSilhouette, InkInterior = DefaultInkInterior;

        /// The clamp of each Ink line (px at 1080p): actorline 2..10, enemyline 1..8, silhouette 1..6, interior 0.5..2.
        public static float InkLineValue(string name, float v)
        {
            switch (Norm(name))
            {
                case "actorline": return Clamp(v, 2f, 10f);
                case "enemyline": return Clamp(v, 1f, 8f);
                case "silhouette": return Clamp(v, 1f, 6f);
                case "interior": return Clamp(v, 0.5f, 2f);
                default: throw new ArgumentException("actorline|enemyline|silhouette|interior");
            }
        }

        public static float GetInkLine(string name)
        {
            switch (Norm(name))
            {
                case "actorline": return InkActorLine;
                case "enemyline": return InkEnemyLine;
                case "silhouette": return InkSilhouette;
                case "interior": return InkInterior;
                default: throw new ArgumentException("actorline|enemyline|silhouette|interior");
            }
        }

        /// Sets one Ink line (clamped) and puts it on the running look at once; raises no Changed (the line is read every frame), so a slider can preview it.
        public static void SetInkLine(string name, float v)
        {
            v = InkLineValue(name, v);
            switch (Norm(name))
            {
                case "actorline": InkActorLine = v; break;
                case "enemyline": InkEnemyLine = v; break;
                case "silhouette": InkSilhouette = v; break;
                case "interior": InkInterior = v; break;
            }
            PushInkLines();
        }

        /// Writes the four values onto the raid's HlLook now (none yet: nothing to do; HlLook.ApplyProfile reads them when it starts).
        public static void PushInkLines()
        {
            var r = HlRunner.Instance;
            var look = r != null && r.FeelLayer != null ? r.FeelLayer.Look : null;
            if (look != null) look.ApplyInkLines();
        }

        /// Rain as the tab shows it: 0 auto (op 2's night rain, nothing typed), 1 on, 2 off.
        public static int RainMode => !RainSet ? 0 : Rain ? 1 : 2;

        /// Sets rain to auto (0), on (1) or off (2). Auto clears the override `look rain on|off` set; raises Changed only when something changed.
        public static void SetRainMode(int mode)
        {
            if (mode == 0) { if (!RainSet && !Rain) return; RainSet = false; Rain = false; Changed?.Invoke(); return; }
            bool on = mode == 1;
            if (RainSet && Rain == on) return;
            RainSet = true; Rain = on; Changed?.Invoke();
        }

        /// Every tunable and switch back to the game's defaults in one Changed: SetAll(true) (switches, night, rain, quality, kit walls, line weight, state fleet) and the
        /// tunables it leaves alone (flat steps, shadow, grade, cel band and lines, facade fade, sodium, roof variety, grime, the Ink lines). The shader and style pick stay.
        public static void ResetLook()
        {
            var raise = Changed;
            Changed = null;
            try
            {
                SetAll(true); StateFleet = 2;
                FlatSteps = DefaultFlatSteps; FlatShadow = DefaultFlatShadow; FlatGrade = DefaultFlatGrade;
                CelBand = DefaultCelBand; CelLine = DefaultCelLine; CelEnemyLine = DefaultCelEnemyLine;
                FacadeFade = DefaultFacadeFade; Sodium = DefaultSodium; RoofVariety = DefaultRoofVariety; Grime = DefaultGrime;
                Feel.HlLook.WorldLineWeight = DefaultLineWeight;
                InkActorLine = DefaultInkActorLine; InkEnemyLine = DefaultInkEnemyLine; InkSilhouette = DefaultInkSilhouette; InkInterior = DefaultInkInterior;
                WetHolo = 1f; WetRim = 0f; Wet = true;
            }
            finally { Changed = raise; }
            Changed?.Invoke();
        }

        static float Clamp(float v, float lo, float hi) => float.IsNaN(v) ? lo : v < lo ? lo : v > hi ? hi : v;

        /// The snapshot as JSON text (UnityEngine.JsonUtility; no file, no PlayerPrefs).
        public static string ToJson(LookSnapshot s, bool pretty = true) => UnityEngine.JsonUtility.ToJson(s ?? new LookSnapshot(), pretty);

        /// Reads ToJson's text; false (and a null snapshot) for empty or broken text or a version this build does not read.
        public static bool TryFromJson(string json, out LookSnapshot s)
        {
            s = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try { s = UnityEngine.JsonUtility.FromJson<LookSnapshot>(json); }
            catch (Exception) { s = null; return false; }
            if (s == null || s.version != 1) { s = null; return false; }
            return true;
        }
    }
}
