using System.Collections.Generic;

namespace Hardlight.Gen.Maps
{
    // An authored map (design/plans/2026-11-23-authored-maps.md): one hand-made district read from
    // Resources/Maps/<map>.json by AuthoredMap.Parse. Engine-free, integer metres everywhere: x along the map, z across, y up from the street
    // top (grid row = 1 + y). A value that needs a fraction is an integer in millimetres and its field name ends in Mm.
    // The seed never moves anything in here: it drives waves, loot and the pick among authored options only.

    public sealed class MapSpec
    {
        public const int Format = 1;                 // the only format this reader takes; bump on any breaking change
        public string Map;                           // "undercity", "foundry", ...
        public int L, D, H;                          // bounds in metres (the grid is L x (H + 1) x D at 1 voxel a metre)
        public ulong SourceHash;                     // FNV-1a of the JSON's UTF-16 chars: two peers with the same build read the same map
        public readonly List<MapLot> Lots = new List<MapLot>();
        public readonly List<MapRect> Streets = new List<MapRect>();
        public readonly List<MapDeck> Decks = new List<MapDeck>();
        public readonly List<MapRamp> Ramps = new List<MapRamp>();
        public readonly List<MapMark> Landmarks = new List<MapMark>();
        public readonly List<MapVault> Vaults = new List<MapVault>();
        public readonly List<MapRelay> Relays = new List<MapRelay>();
        public readonly List<MapPocket> Pockets = new List<MapPocket>();
        public readonly List<MapPrim> Prims = new List<MapPrim>();
        // Per-map extensions (ext.<name> lists): Foundry rail, trenches, docks, zones, convoy route and stops, hazards; Undercity may use it too.
        // Names in ordinal order, items in file order, integer-only values: the same file gives the same lists on every peer.
        public readonly SortedDictionary<string, List<MapExt>> Ext = new SortedDictionary<string, List<MapExt>>(System.StringComparer.Ordinal);
        public MapPoint Insert;
        public int[] Bands;                          // x where bands 2, 3, 4 and 5 start (4 values, rising): band 1 is x < Bands[0]
    }

    public struct MapPoint { public int X, Y, Z; }

    // One item of an ext list: its integer, string and integer-array fields by key (ordinal order). The map's own loader gives them meaning.
    public sealed class MapExt
    {
        public readonly SortedDictionary<string, int> Ints = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
        public readonly SortedDictionary<string, string> Strs = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
        public readonly SortedDictionary<string, int[]> Arrays = new SortedDictionary<string, int[]>(System.StringComparer.Ordinal);
        public int Int(string k) => Ints.TryGetValue(k, out var v) ? v : throw new System.FormatException("ext item: " + k + " missing");
        public int Int(string k, int def) => Ints.TryGetValue(k, out var v) ? v : def;
        public string Str(string k, string def = null) => Strs.TryGetValue(k, out var v) ? v : def;
        public int[] Arr(string k) => Arrays.TryGetValue(k, out var v) ? v : null;
    }

    // One whole kit building. Shape is "kit/pack/piece" (IKitShapes resolves it). X, Z: the min corner of the placed footprint after Rot;
    // Rot r = Unity yaw 90 r about the footprint centre; Y: the ground it stands on (0 = the street).
    // ScalePct (format 1, optional, default 100; 100, 150 or 200): the piece stamped and drawn at that scale (coordinator 2026-11-23, Undercity
    // pass C: slum pieces at 2x so a shop reads at 768 m), nearest-cell resampled in integers (KitStamp); X, Z are the scaled footprint's corner.
    public struct MapLot { public string Shape; public int X, Z, Rot, Y, ScalePct, Tint; }
    // Y above 0 on a kit lot is a stacked composite (Undercity look S6): the piece stands on the roof of a lot beneath it, its footprint inside that lot's, from
    // the lower piece's commonest roof height; KitStamp stamps it as any lot. Tint (optional int 0 to 255, 0 = none): the building's recolour index, an int the
    // kit view and the shader read as a per-building hue and value offset (UcLot.Tint).

    // Open ground the validator keeps clear: Kind "street", "lane", "plaza", "yard", "alley".
    public struct MapRect { public string Kind; public int X, Z, W, D; }

    // An elevated deck on capped pillar pairs, as RaidGen.Deck (Sim/District carves it into pillars, cap beams and spans).
    // Kind "transit", "station", "canopy", "colonnade"; Skin: an optional kit key the view lays over each span (pack_03 highway decks).
    public sealed class MapDeck
    {
        public string Kind, Skin;
        public bool AlongX; public int A0, W, L0, L1, Top, Floor;
        public int[] Pairs;
    }

    // A solid ramp, 1 m up for every 2 m along by default. Dir 0 +x, 1 -x, 2 +z, 3 -z: the way it rises.
    public struct MapRamp { public int X, Z, W, L, Y0, Y1, Dir; public string Ink; }

    // A named landmark: Kind "hospital", "metro", "terminal", "extract", "podium", "monument" ... X, Y, Z its min corner (a point for
    // "terminal"), W, D, H its box (0 for a point); R a radius where one applies (the extraction zone).
    public struct MapMark { public string Kind; public int X, Y, Z, W, D, H, R; }

    // A State vault: its door cell, the face the door is set in, its band, and its two cameras.
    public struct MapVault { public int X, Y, Z, Dir, Band; public MapPoint[] Cams; }

    // An Uplink relay spot and the lowest alert tier that uses it (GDD-D167, D180).
    // GDD-D197 (kr0 2026-11-23): the map's N relays, every one needed to open the Uplink, at every alert. Id: an optional unique label. Alert is
    // read for old files and ignored (D197 dropped the tiers). Build places these and skips RelaySites when the list is not empty.
    public struct MapRelay { public int X, Y, Z, Alert; public string Id; }

    // A spawn pocket: centre, radius, its band, and the waves that may land in it (empty = every wave of its band).
    public struct MapPocket { public int X, Y, Z, R, Band; public int[] Waves; }

    // A voxel-only primitive for what is not a kit piece: Kind "box" (W x H x D from X, Y, Z) or "ramp" (as MapRamp, rising along Dir).
    // Ink: a name in Gen/Ink.cs ("Slate", "Stone", "Rust" ...).
    public struct MapPrim { public string Kind, Ink; public int X, Y, Z, W, H, D, Dir; }

    // ---- kit shapes, kit-agnostic

    // A kit building as voxels: W x D footprint at rot 0 (W along x), H its top; Runs[lz * W + lx] the column's solid runs as
    // (y0, y1, ink) triples, y in metres above its ground. Front: the face with its shopfront (0 +x, 1 -x, 2 +z, 3 -z).
    public sealed class KitShape
    {
        public string Key;                            // "kit/pack/piece", e.g. "uc/pack_08/Retro_Night_Neon_Block_B"
        public int W, D, H, Front;
        public byte[][] Runs;
        public ulong Hash;                            // FNV-1a of the decoded runs, written by the bake
        public string Kit => Key.Substring(0, Key.IndexOf('/'));
        public string Piece => Key.Substring(Key.LastIndexOf('/') + 1);
        /// <summary>The view's mesh name: "&lt;kit&gt;-bldg-&lt;piece&gt;".</summary>
        public string MeshName => Kit + "-bldg-" + Piece;
    }

    // One provider per kit: the Undercity's UcKitShapes.g.cs ("uc/..."), the Foundry's ("foundry/..."). KitShapeSet joins them.
    public interface IKitShapes
    {
        bool TryGet(string key, out KitShape shape);
    }

    public sealed class KitShapeSet : IKitShapes
    {
        readonly List<IKitShapes> providers = new List<IKitShapes>();
        public KitShapeSet Add(IKitShapes p) { providers.Add(p); return this; }
        public bool TryGet(string key, out KitShape shape)
        {
            foreach (var p in providers) if (p.TryGet(key, out shape)) return true;
            shape = null; return false;
        }
    }
}
