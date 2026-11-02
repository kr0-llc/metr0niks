using System;

namespace Hardlight.Units
{
    // JsonUtility DTOs for the part trees in Resources/HardlightUnits. The same JSON is read by
    // tools/unit-models (the Node preview renderer), so field names follow the JSON, not C# style.
    // Pivots are a flat list in parent-first order; a pivot without a parent hangs off Root.

    [Serializable]
    public class UnitSpec
    {
        public string id;
        public string name;
        public string side;          // "gov" or "crew"
        public bool provisional;
        public string sheet;
        public SizeSpec size;
        public string root;          // "feet" (Root at ground, +Z forward) or "hover" (Root at the hover centre)
        public RigSpec rig;
        public PivotSpec[] pivots;
    }

    [Serializable]
    public class SizeSpec
    {
        public float metres;
        public string axis;          // "y" for height, "x" for width across (the drone)
    }

    [Serializable]
    public class RigSpec
    {
        public string hips, body, torsoYaw, torsoPitch, eye, mark, tell, turret;
        public string[] muzzles, legs, gaitA, gaitB, rotors, props;
    }

    [Serializable]
    public class PivotSpec
    {
        public string name;
        public string parent;
        public float[] pos;
        public float[] euler;
        public PartSpec[] parts;
    }

    [Serializable]
    public class PartSpec
    {
        public string shape;         // box, ball, cyl, cone, capsule
        public float[] pos;
        public float[] size;         // full extents in metres; cyl, cone and capsule run along local Y
        public float[] euler;
        public string paint;         // a key in palette.json
        public bool glow;
        public string slot;          // "trim": swapped to GovAmber on the Elite variant
    }

    [Serializable]
    public class PaletteSpec
    {
        public PaletteColor[] colors;
    }

    [Serializable]
    public class PaletteColor
    {
        public string key;
        public string hex;
    }
}
