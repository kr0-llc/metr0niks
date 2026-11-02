using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Metr0niks.MetroLab
{
    // A plan knob's range and group (design/city-planning.md section 8). Integers only.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class KnobAttribute : Attribute
    {
        public readonly int Min, Max, Step; public readonly string Group;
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
        [Knob("Zones", 0, 100)] public int WCore;
        [Knob("Zones", 0, 100)] public int WCorp;
        [Knob("Zones", 0, 100)] public int WIndustry;
        [Knob("Zones", 0, 100)] public int WStacks;
        [Knob("Zones", 0, 100)] public int WMedical;
        [Knob("Zones", 0, 100)] public int WUnder;
        [Knob("Zones", 0, 100)] public int WInfra;
        [Knob("Areas", 0, 4)] public int Districts;
        [Knob("Highways", 0, 1)] public int Highways;
        [Knob("Highways", 2, 4)] public int Legs;
        [Knob("Highways", 384, 768, 64)] public int RampSpacing;
        [Knob("Streets", 128, 256, 8)] public int ArtMin;
        [Knob("Streets", 128, 256, 8)] public int ArtMax;
        [Knob("Streets", 64, 128, 8)] public int BlockMax;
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
        [Knob("Density", 16, 48, 8)] public int LotMin;
        [Knob("Density", 16, 48, 8)] public int LotMax;
        [Knob("Density", 0, 1)] public int Alleys;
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
            Seed = seed, Length = MetroPlan.DefaultSize, Width = MetroPlan.DefaultSize, Avenue = 1, Plaza = 1, Interchange = 1,
            CoreR = 384, WCore = 50, WCorp = 50, WIndustry = 50, WStacks = 50, WMedical = 50, WUnder = 50, WInfra = 50,
            Districts = 4, Highways = 1, Legs = 4, RampSpacing = 448, ArtMin = 128, ArtMax = 192, BlockMax = 96,
            Rail = 1, CrossLines = 0, Freight = 0, StationSpacing = 320, Depot = 1, Metro = 1, MetroLines = 0, MetroSpacing = 320, Trams = 1,
            Types = 1, TMinistry = 50, TPolice = 50, TSpire = 50, THq = 50, TData = 50, TFactory = 50, TPower = 50,
            THospital = 50, TMega = 50, TMarket = 50,
            CoreCap = 416, EdgeCap = 64, Steep = 0, TowerChance = 5, ParkChance = 4, LotMin = 16, LotMax = 40, Alleys = 1,
            SpireSpacing = 128, Neon = 18, Tags = 50, SlumShare = 20, PatchMax = 6, Trash = 6, ShopKinds = 8, CampusScale = 100, Bases = 100,
        };

        // Today's plan: no networks, no zones or types, fillers capped at 160 m in the centre.
        public static MetroSettings Legacy(int seed = 4)
        {
            var s = Default(seed);
            s.Highways = 0; s.Rail = 0; s.Metro = 0; s.Trams = 0; s.Types = 0; s.CoreCap = 160;
            return s;
        }

        public static MetroSettings DenseCore(int seed = 4)
        {
            var s = Default(seed);
            s.CoreR = 512; s.WCore = 80; s.WCorp = 80; s.WStacks = 70; s.WIndustry = 20; s.CoreCap = 416; s.EdgeCap = 120;
            s.TowerChance = 15; s.ParkChance = 1; s.LotMax = 32; s.ArtMin = 128; s.ArtMax = 160; s.BlockMax = 80; s.Neon = 35;
            return s;
        }

        public static MetroSettings Sprawl(int seed = 4)
        {
            var s = Default(seed);
            s.Length = 2048; s.Width = 2048; s.CoreR = 256; s.SlumShare = 30; s.WUnder = 90; s.WStacks = 70; s.WCorp = 30; s.CoreCap = 240; s.EdgeCap = 32; s.Steep = 1;
            s.ArtMin = 192; s.ArtMax = 256; s.BlockMax = 128; s.TowerChance = 2; s.ParkChance = 8; s.Trams = 3; s.Tags = 90;
            return s;
        }

        public static MetroSettings Industrial(int seed = 4)
        {
            var s = Default(seed);
            s.WIndustry = 100; s.WInfra = 90; s.WCorp = 30; s.WStacks = 30; s.TFactory = 100; s.TData = 90; s.TPower = 100;
            s.Freight = 1; s.CampusScale = 150; s.EdgeCap = 48; s.LotMin = 32; s.LotMax = 48; s.Neon = 8;
            return s;
        }

        // kr0 round 1: bigger cities. District: two interchanges; Manhattan: an island strip, length-wise.
        public static MetroSettings District(int seed = 4) { var s = Default(seed); s.Length = 3072; s.Width = 2048; return s; }
        public static MetroSettings Manhattan(int seed = 4) { var s = Default(seed); s.Length = 6144; s.Width = 2304; s.SlumShare = 25; return s; }

        public static readonly string[] PresetNames = { "Legacy", "Default", "District", "Manhattan", "Dense core", "Sprawl", "Industrial" };

        public static MetroSettings Preset(int i, int seed) => i switch
        {
            0 => Legacy(seed), 2 => District(seed), 3 => Manhattan(seed), 4 => DenseCore(seed), 5 => Sprawl(seed), 6 => Industrial(seed), _ => Default(seed),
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

        // Clamps every knob into range and keeps paired knobs in order.
        public MetroSettings Clamped()
        {
            var s = this;
            for (int i = 0; i < Fields.Length; i++) s.Set(i, s.Get(i));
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
