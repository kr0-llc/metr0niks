using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    /// The nine part numbers a raid may override (Sandbox seam 8c, kr0 2026-12-09): what MechStats.Of reads from a PartDef. Cost and Rarity are
    /// not here and never will be (exploit-hunter EX-3: they drive garage prices; they change only through Apply to game). The byte value is the wire's.
    public enum PartField : byte { Power, Armor, Speed, Weight, Heat, Turn, Torso, DashMul, DashHeat }

    /// A per-raid override of part stats (Sandbox seam 8c): a sparse map from (part, field) to a value over Parts.All. Only overridden entries are
    /// kept: setting a field back to its Parts.All value drops the entry, so an untouched or reset tune is empty, and an empty tune is the old code
    /// path (MechStats.Of reads PartDef as before: no hash, no golden moves). It rides on the raid's move tune (HlMoveTune.Parts), so the Setup, the
    /// input log, the Lab session, the `tune` command and profiles carry it, and the dev checks (HlMoveTune.IsDefault, SameAs) see it. It never
    /// touches Parts.All, and no price, sale, repair or salvage function reads it. Keys are `part.<id>.<Field>` (the Lab knob and profile key).
    public sealed class PartsTune
    {
        public static readonly string[] FieldNames = { "Power", "Armor", "Speed", "Weight", "Heat", "Turn", "Torso", "DashMul", "DashHeat" };
        public const int FieldCount = 9;
        public const string KeyPrefix = "part.";

        // Key: part index (Parts.All) * 16 + field, in order, so iteration (hash, wire) is the same on every machine.
        readonly SortedDictionary<int, float> over = new SortedDictionary<int, float>();

        public int Count => over.Count;
        public bool IsDefault => over.Count == 0;

        /// The "same as the part's own" test: LabSession.Changed's 1e-6, so a slider that lands one ulp off the base is still default.
        public const float DefaultTolerance = 1e-6f;

        static int KeyOf(int part, PartField f) => part * 16 + (int)f;

        /// The part's own number for a field (Parts.All, never tuned).
        public static float Base(PartDef p, PartField f)
        {
            switch (f)
            {
                case PartField.Power: return p.Power;
                case PartField.Armor: return p.Armor;
                case PartField.Speed: return p.Speed;
                case PartField.Weight: return p.Weight;
                case PartField.Heat: return p.Heat;
                case PartField.Turn: return p.Turn;
                case PartField.Torso: return p.Torso;
                case PartField.DashMul: return p.DashMul;
                default: return p.DashHeat;
            }
        }

        /// The value a raid with this tune uses: the override, or the part's own.
        public float Of(PartDef p, PartField f)
        {
            if (over.Count == 0) return Base(p, f);
            int i = Parts.IndexOf(p.Id);
            return i >= 0 && over.TryGetValue(KeyOf(i, f), out var v) ? v : Base(p, f);
        }
        public float Of(string id, PartField f) { var p = Parts.Get(id); return p == null ? 0f : Of(p, f); }

        /// Sets one override; false for an unknown part. A value within DefaultTolerance (1e-6, LabSession.Changed's) of the part's own drops the entry, so a slider reset un-marks the raid; NaN never drops (CheckValue refuses it first). The range is CheckValue's job
        /// (the caller's: the console, a profile, the wire, the slider clamp); this only stores.
        public bool Set(string id, PartField f, float v)
        {
            int i = Parts.IndexOf(id);
            if (i < 0) return false;
            if (Math.Abs(v - Base(Parts.All[i], f)) <= DefaultTolerance) over.Remove(KeyOf(i, f));
            else over[KeyOf(i, f)] = v;
            return true;
        }

        public void Clear() => over.Clear();
        public PartsTune Clone() { var c = new PartsTune(); foreach (var kv in over) c.over[kv.Key] = kv.Value; return c; }

        /// Every entry equal, bit for bit (the guest's dev-room check, EX-1, and HlMoveTune.SameAs).
        public bool SameAs(PartsTune o)
        {
            if (o == null) return over.Count == 0;
            if (o.over.Count != over.Count) return false;
            foreach (var kv in over)
                if (!o.over.TryGetValue(kv.Key, out var v) || BitConverter.SingleToInt32Bits(v) != BitConverter.SingleToInt32Bits(kv.Value)) return false;
            return true;
        }

        /// Hashed by HlMoveTune.Hash only when not default, so a raid without overrides hashes as before.
        public void Hash(ref StateHasher h)
        {
            h.U((ulong)over.Count);
            foreach (var kv in over) { h.U((ulong)kv.Key); h.F(kv.Value); }
        }

        /// The overrides in order: (part index in Parts.All, field, value). The wire writes these.
        public IEnumerable<(int part, PartField field, float value)> Entries()
        {
            foreach (var kv in over) yield return (kv.Key / 16, (PartField)(kv.Key % 16), kv.Value);
        }

        // ---- keys: part.<id>.<Field>

        public static string Key(string id, PartField f) => KeyPrefix + id + "." + FieldNames[(int)f];
        public static bool IsKey(string name) => name != null && name.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase);
        /// Parses `part.<id>.<Field>` (field name case-insensitive, the part id as Parts.All spells it); false when either is unknown.
        public static bool TryParseKey(string name, out string id, out PartField f)
        {
            id = null; f = PartField.Power;
            if (!IsKey(name)) return false;
            string rest = name.Substring(KeyPrefix.Length);
            int dot = rest.LastIndexOf('.');
            if (dot <= 0 || dot == rest.Length - 1) return false;
            string pid = rest.Substring(0, dot), fname = rest.Substring(dot + 1);
            if (Parts.Get(pid) == null) return false;
            for (int i = 0; i < FieldCount; i++)
                if (string.Equals(FieldNames[i], fname, StringComparison.OrdinalIgnoreCase)) { id = pid; f = (PartField)i; return true; }
            return false;
        }

        // ---- the one range table (EX-4's rule for this seam): CheckValue (the console, profiles, the Setup wire) and the Lab sliders read it.
        // Min to Max is what the check takes, a little wider than the slider; SliderMin to SliderMax is the slider. Every Parts.All value is inside the
        // slider. The five bars are additive deltas over the base 100 (60 weight); the four multipliers multiply over the fitted parts. A tuned raid also
        // clamps the totals (MechStats.Of: bars 10 to StatMax, products TunedProductMin to TunedProductMax, the dash product from TunedDashMin), so no mix of in-range values gives a negative speed,
        // power or armour, or a mech that cannot turn.
        public readonly struct PartRange
        {
            public readonly float Min, Max, SliderMin, SliderMax;
            public PartRange(float min, float max, float sliderMin, float sliderMax) { Min = min; Max = max; SliderMin = sliderMin; SliderMax = sliderMax; }
        }
        public static PartRange RangeOf(PartField f)
        {
            switch (f)
            {
                case PartField.Power: return new PartRange(-50f, 100f, -20f, 60f);
                case PartField.Armor: return new PartRange(-50f, 200f, -30f, 120f);
                case PartField.Speed: return new PartRange(-50f, 100f, -30f, 60f);
                case PartField.Weight: return new PartRange(-50f, 100f, -20f, 60f);
                case PartField.Heat: return new PartRange(-60f, 100f, -50f, 50f);
                case PartField.Turn: case PartField.Torso: return new PartRange(0.25f, 4f, 0.25f, 2f);
                case PartField.DashMul: return new PartRange(TunedDashMin, 4f, TunedDashMin, 2f);
                default: return new PartRange(0f, 4f, 0f, 2f);   // DashHeat
            }
        }

        /// Null when the value is fine for the key, else why not. Not finite, outside RangeOf, an unknown part or field: refused.
        public static string CheckValue(string key, float v)
        {
            if (!TryParseKey(key, out _, out var f)) return key + " is not a part field (part.<id>.<Field>, Field one of " + string.Join(", ", FieldNames) + ")";
            if (float.IsNaN(v) || float.IsInfinity(v)) return "not a finite number";
            var r = RangeOf(f);
            return v < r.Min || v > r.Max ? key + " must be " + Num(r.Min) + " to " + Num(r.Max) : null;
        }
        static string Num(float v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // A tuned raid's totals (MechStats.Of applies these only when the tune has an entry).
        // The bar ceiling is the untuned one (MechStats.StatMax, 200): the Garage bars and OpProgress.ArmorCap read it, so a tuned raid never shows a bar the
        // save refuses (EX-6). The dash product floor keeps DashCooldown >= the dash itself: HlTune.DashTime 0.4 s over RulesProfile.DashCooldown 1.3 s is
        // 0.3077, rounded up to 0.31 (EX-7); a mech never chains dashes for free. A test pins the constants against both.
        public const float TunedBarMin = 10f, TunedBarMax = MechStats.StatMax, TunedProductMin = 0.1f, TunedProductMax = 4f, TunedDashMin = 0.31f;

        /// The most entries a tune can hold (the wire refuses more).
        public static int MaxEntries => Parts.All.Length * FieldCount;

        /// FNV-1a over the part ids in Parts.All order and the field names: both ends of a Setup must agree on what a part index and a field byte mean.
        /// A property, not a static initialiser (nothing reads another type's statics at type load).
        public static uint WireHash
        {
            get
            {
                uint h = 2166136261;
                foreach (var p in Parts.All) { foreach (char c in p.Id) { h ^= c; h *= 16777619; } h ^= 0xFF; h *= 16777619; }
                foreach (var n in FieldNames) { foreach (char c in n) { h ^= c; h *= 16777619; } h ^= 0xFE; h *= 16777619; }
                return h;
            }
        }
    }
}
