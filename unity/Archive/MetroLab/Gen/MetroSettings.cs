using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Metr0niks.MetroLab
{
    // A plan knob's range and group (design/city-planning.md section 7). Integers only.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class KnobAttribute : Attribute
    {
        public readonly int Min, Max, Step; public readonly string Group;
        public string Label;       // panel label when the field name reads badly
        public bool Hidden;        // not shown in the panel (the knob has no effect yet)
        public KnobAttribute(string group, int min, int max, int step = 1) { Group = group; Min = min; Max = max; Step = step; }
    }

    // Every generation knob as a plain struct of integers (flags are 0 or 1, weights 0 to 100, chances per cent).
    // Legacy = every new system off and today's numbers: it must give today's plan, hash for hash.
    // The settings string is "seed=4" plus every knob that differs from Default, ';'-separated.
    public struct MetroSettings : IEquatable<MetroSettings>
    {
        [Knob("City", 0, int.MaxValue)] public int Seed;
        [Knob("City", 1280, 6144, 256)] public int Length;   // L, along the avenue (x)
        [Knob("City", 1280, 3072, 256)] public int Width;    // W, across it (z)
        [Knob("Areas", 0, 1)] public int Avenue;
        [Knob("Areas", 0, 1)] public int Plaza;
        [Knob("Areas", 0, 1)] public int Interchange;
        [Knob("Zones", 192, 512, 32)] public int CoreR;
        [Knob("Zones", 0, 100, Hidden = true)] public int WCore;
        [Knob("Zones", 0, 100)] public int WCorp;
        [Knob("Zones", 0, 100)] public int WIndustry;
        [Knob("Zones", 0, 100)] public int WStacks;
        [Knob("Zones", 0, 100, Hidden = true)] public int WMedical;
        [Knob("Zones", 0, 100)] public int WUnder;
        [Knob("Zones", 0, 100)] public int WInfra;
        [Knob("Areas", 0, 4)] public int Districts;
        [Knob("Highways", 0, 1)] public int Highways;
        [Knob("Highways", 2, 4)] public int Legs;
        [Knob("Highways", 384, 768, 64)] public int RampSpacing;
        [Knob("Streets", 128, 384, 8, Label = "Arterial spacing min")] public int ArtMin;
        [Knob("Streets", 128, 384, 8, Label = "Arterial spacing max")] public int ArtMax;
        [Knob("Streets", 64, 256, 8, Label = "Block size")] public int BlockMax;   // longest block side before a local street cuts it
        [Knob("Streets", 24, 64, 8, Label = "Street width")] public int ArtW;      // arterials; frontage under a highway is wider with Mech
        [Knob("Streets", 16, 40, 8, Label = "Local street width")] public int LocalW;
        [Knob("Rail", 0, 1)] public int Rail;
        [Knob("Rail", 0, 4)] public int CrossLines;   // El cross lines; 0 = one per 1536 m of L
        [Knob("Rail", 0, 1)] public int Freight;      // Line 3
        [Knob("Rail", 256, 448, 32)] public int StationSpacing;
        [Knob("Rail", 0, 1)] public int Depot;
        [Knob("Rail", 0, 1)] public int Metro;
        [Knob("Rail", 0, 4)] public int MetroLines;   // 0 = one per 1536 m of the longer side, at most 4
        [Knob("Rail", 256, 384, 32)] public int MetroSpacing;
        [Knob("Rail", 0, 3)] public int Trams;
        [Knob("Types", 0, 1)] public int Types;
        [Knob("Types", 0, 100)] public int TMinistry;
        [Knob("Types", 0, 100)] public int TPolice;
        [Knob("Types", 0, 100)] public int TSpire;
        [Knob("Types", 0, 100)] public int THq;
        [Knob("Types", 0, 100)] public int TData;
        [Knob("Types", 0, 100)] public int TFactory;
        [Knob("Types", 0, 100)] public int TPower;
        [Knob("Types", 0, 100)] public int THospital;
        [Knob("Types", 0, 100)] public int TMega;
        [Knob("Types", 0, 100)] public int TMarket;
        [Knob("Height", 160, 416, 8)] public int CoreCap;
        [Knob("Height", 24, 160, 8)] public int EdgeCap;
        [Knob("Height", 0, 1)] public int Steep;
        [Knob("Density", 0, 20)] public int TowerChance;
        [Knob("Density", 0, 15)] public int ParkChance;
        [Knob("Density", 16, 96, 8, Label = "Lot width min")] public int LotMin;   // the lot rect along the street, building gap included
        [Knob("Density", 16, 96, 8, Label = "Lot width max")] public int LotMax;
        [Knob("Density", 0, 1)] public int Alleys;
        [Knob("Density", 0, 16, 8, Label = "Setback")] public int Setback;          // building to street edge, metres
        [Knob("Density", 0, 32, 8, Label = "Building gap")] public int FootGap;     // between neighbouring buildings, metres
        [Knob("Density", 0, 30, 1, Label = "Open space")] public int OpenSpace;     // percent of lots left as plazas, yards, rubble, courtyards
        [Knob("Density", 0, 256, 32, Label = "Tower spacing")] public int TowerGap;  // tower to tower, metres
        [Knob("Density", 0, 1, 1, Label = "Mech-scale guards")] public int Mech;     // clamps widths and gaps to the 6 m mech
        [Knob("Look", 96, 384, 32)] public int SpireSpacing;
        [Knob("Look", 0, 50)] public int Neon;
        [Knob("Look", 0, 100)] public int Tags;
        [Knob("Slum", 0, 40)] public int SlumShare;    // percent of tiles within 600 m of the plaza
        [Knob("Slum", 2, 6)] public int PatchMax;      // tiles per patch, 2 to this
        [Knob("Slum", 0, 12)] public int Trash;        // trash heaps per slum tile
        [Knob("Slum", 4, 8)] public int ShopKinds;
        [Knob("Types", 50, 150, 10)] public int CampusScale;   // percent of factory, power and data site sizes
        [Knob("Types", 50, 200, 10)] public int Bases;         // security bases per 2.4 km2, in percent

        public static MetroSettings Default(int seed = 4) => new MetroSettings
        {
            Seed = seed, Length = 2560, Width = 2560, Avenue = 1, Plaza = 1, Interchange = 1,
            CoreR = 384, WCore = 50, WCorp = 50, WIndustry = 50, WStacks = 50, WMedical = 50, WUnder = 50, WInfra = 50,
            Districts = 4, Highways = 1, Legs = 4, RampSpacing = 448, ArtMin = 256, ArtMax = 352, BlockMax = 192, ArtW = 40, LocalW = 24,
            Rail = 1, CrossLines = 0, Freight = 0, StationSpacing = 320, Depot = 1, Metro = 1, MetroLines = 0, MetroSpacing = 320, Trams = 1,
            Types = 1, TMinistry = 50, TPolice = 50, TSpire = 50, THq = 50, TData = 50, TFactory = 50, TPower = 50,
            THospital = 50, TMega = 50, TMarket = 50,
            CoreCap = 416, EdgeCap = 64, Steep = 0, TowerChance = 5, ParkChance = 4, LotMin = 48, LotMax = 80, Alleys = 1,
            Setback = 8, FootGap = 16, OpenSpace = 12, TowerGap = 96, Mech = 1,
            SpireSpacing = 128, Neon = 18, Tags = 50, SlumShare = 16, PatchMax = 6, Trash = 6, ShopKinds = 8, CampusScale = 100, Bases = 100,
        };

        // Today's plan: no networks, no zones or types, fillers capped at 160 m in the centre.
        public static MetroSettings Legacy(int seed = 4)
        {
            var s = Default(seed);
            s.Highways = 0; s.Rail = 0; s.Metro = 0; s.Trams = 0; s.Types = 0; s.CoreCap = 160;
            s.Length = MetroPlan.LegacySize; s.Width = MetroPlan.LegacySize; s.ArtMin = 128; s.ArtMax = 192; s.BlockMax = 96; s.ArtW = 24; s.LocalW = 16;
            s.LotMin = 16; s.LotMax = 40; s.Setback = 0; s.FootGap = 0; s.OpenSpace = 0; s.TowerGap = 0; s.Mech = 0;
            return s;
        }

        public static MetroSettings DenseCore(int seed = 4)
        {
            var s = Default(seed);
            s.CoreR = 512; s.WCore = 80; s.WCorp = 80; s.WStacks = 70; s.WIndustry = 20; s.CoreCap = 416; s.EdgeCap = 120;
            s.TowerChance = 15; s.ParkChance = 1; s.LotMin = 32 + 16; s.LotMax = 64; s.ArtMin = 224; s.ArtMax = 288; s.BlockMax = 160; s.Neon = 35;
            s.OpenSpace = 8; s.TowerGap = 64;
            return s;
        }

        public static MetroSettings Sprawl(int seed = 4)
        {
            var s = Default(seed);
            s.Length = 3072; s.Width = 3072; s.CoreR = 256; s.SlumShare = 20; s.WUnder = 90; s.WStacks = 70; s.WCorp = 30; s.CoreCap = 240; s.EdgeCap = 32; s.Steep = 1;
            s.ArtMin = 288; s.ArtMax = 384; s.BlockMax = 224; s.TowerChance = 2; s.ParkChance = 8; s.Trams = 3; s.Tags = 90;
            s.OpenSpace = 20; s.Setback = 16; s.TowerGap = 192; s.LotMin = 48; s.LotMax = 96;
            return s;
        }

        public static MetroSettings Industrial(int seed = 4)
        {
            var s = Default(seed);
            s.WIndustry = 100; s.WInfra = 90; s.WCorp = 30; s.WStacks = 30; s.TFactory = 100; s.TData = 90; s.TPower = 100;
            s.Freight = 1; s.CampusScale = 150; s.EdgeCap = 48; s.LotMin = 64; s.LotMax = 96; s.Neon = 8; s.OpenSpace = 14; s.BlockMax = 224; s.ArtMin = 288; s.ArtMax = 384;
            return s;
        }

        // kr0 round 1: bigger cities. District: two interchanges; Manhattan: an island strip, length-wise.
        public static MetroSettings District(int seed = 4) { var s = Default(seed); s.Length = 3584; s.Width = 2560; return s; }
        public static MetroSettings Manhattan(int seed = 4) { var s = Default(seed); s.Length = 6144; s.Width = 2560; return s; }

        public static readonly string[] PresetNames = { "Legacy", "Default", "District", "Manhattan", "Dense core", "Sprawl", "Industrial" };

        public static MetroSettings Preset(int i, int seed) => i switch
        {
            0 => Legacy(seed), 2 => District(seed), 3 => Manhattan(seed), 4 => DenseCore(seed).Clamped(), 5 => Sprawl(seed).Clamped(), 6 => Industrial(seed).Clamped(), _ => Default(seed),
        };

        // ---- fields, in declaration order ----

        public static readonly FieldInfo[] Fields = Sorted();

        static FieldInfo[] Sorted()
        {
            var f = typeof(MetroSettings).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(f, (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
            return f;
        }

        public static KnobAttribute KnobOf(FieldInfo f) => (KnobAttribute)f.GetCustomAttribute(typeof(KnobAttribute));

        public int Get(int field) => (int)Fields[field].GetValue(this);

        public void Set(int field, int value)
        {
            var k = KnobOf(Fields[field]);
            value = Math.Max(k.Min, Math.Min(k.Max, value));
            if (k.Step > 1) value = k.Min + (value - k.Min + k.Step / 2) / k.Step * k.Step;
            object box = this; Fields[field].SetValue(box, value); this = (MetroSettings)box;
        }

        // Mech-scale guards (a mech is 6 m wide): an arterial lane is at least 4 widths, a local street 3 and two
        // non-slum buildings stand at least 2 widths apart. Cells are 8 m, so 24, 24 and 16.
        public const int MechWidth = 6, MechArterial = 4 * MechWidth, MechLocal = (3 * MechWidth + 7) / 8 * 8, MechGap = (2 * MechWidth + 7) / 8 * 8;

        // The lowest value a slider may take for this field under the current guards.
        public int EffectiveMin(int field)
        {
            int m = KnobOf(Fields[field]).Min;
            if (Mech == 0) return m;
            switch (Fields[field].Name)
            {
                case "ArtW": return Math.Max(m, MechArterial);
                case "LocalW": return Math.Max(m, MechLocal);
                case "FootGap": return Math.Max(m, MechGap);
                case "ArtMin": return Math.Max(m, ArtW + 2 * MechGap + 2 * MechLocal + 64);
                case "LotMin": return Math.Max(m, FootGap + Setback + 24);
                case "BlockMax": return Math.Max(m, 96);
                default: return m;
            }
        }

        // Clamps every knob into range and keeps paired knobs in order.
        public MetroSettings Clamped()
        {
            var s = this;
            for (int i = 0; i < Fields.Length; i++) s.Set(i, s.Get(i));
            if (s.Mech != 0)
            {
                s.ArtW = Math.Max(s.ArtW, MechArterial); s.LocalW = Math.Max(s.LocalW, MechLocal); s.FootGap = Math.Max(s.FootGap, MechGap);
                s.ArtMin = Math.Max(s.ArtMin, s.ArtW + 2 * MechGap + 2 * MechLocal + 64);
                s.LotMin = Math.Max(s.LotMin, s.FootGap + s.Setback + 24);   // a 24 m building at least
                s.BlockMax = Math.Max(s.BlockMax, 96);
            }
            if (s.ArtMax < s.ArtMin) s.ArtMax = s.ArtMin;
            if (s.LotMax < s.LotMin) s.LotMax = s.LotMin;
            return s;
        }

        public override string ToString()
        {
            var d = Default(Seed); var sb = new StringBuilder("seed=").Append(Seed);
            for (int i = 1; i < Fields.Length; i++)
            {
                int v = Get(i);
                if (v != d.Get(i)) sb.Append(';').Append(Fields[i].Name.ToLowerInvariant()).Append('=').Append(v);
            }
            return sb.ToString();
        }

        // Parses a settings string; unknown keys and bad numbers are skipped. Starts from Default.
        public static MetroSettings Parse(string text)
        {
            var s = Default();
            if (string.IsNullOrEmpty(text)) return s;
            var names = new Dictionary<string, int>();
            for (int i = 0; i < Fields.Length; i++) names[Fields[i].Name.ToLowerInvariant()] = i;
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                if (!names.TryGetValue(part.Substring(0, eq).Trim().ToLowerInvariant(), out int f)) continue;
                if (int.TryParse(part.Substring(eq + 1).Trim(), out int v)) s.Set(f, v);
            }
            return s.Clamped();
        }

        public bool Equals(MetroSettings o)
        {
            for (int i = 0; i < Fields.Length; i++) if (Get(i) != o.Get(i)) return false;
            return true;
        }

        public override bool Equals(object o) => o is MetroSettings s && Equals(s);

        public override int GetHashCode()
        {
            int h = 17;
            for (int i = 0; i < Fields.Length; i++) h = unchecked(h * 31 + Get(i));
            return h;
        }

        public bool IsLegacy => Equals(Legacy(Seed));
    }
}
