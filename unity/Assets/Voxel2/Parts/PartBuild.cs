using System;
using System.Collections.Generic;

namespace Voxel2
{
    public enum PartCategory { Arm, Bag, Body, Head, Leg, Other }
    public enum PartSide { None, Left, Right }

    // Pure tables and the build model for placing Dev Pack ExtraContent modules on a robot. No UnityEngine.
    public static class PartSockets
    {
        public static readonly PartCategory[] Categories = (PartCategory[])Enum.GetValues(typeof(PartCategory));

        public static bool UsesSide(PartCategory c) { return c == PartCategory.Arm || c == PartCategory.Leg; }

        public static bool TryParseCategory(string moduleName, out PartCategory cat)
        {
            cat = PartCategory.Other;
            if (string.IsNullOrEmpty(moduleName)) return false;
            foreach (var c in Categories)
                if (moduleName.StartsWith(c.ToString(), StringComparison.Ordinal)) { cat = c; return true; }
            return false;
        }

        static readonly string[] Fallback = { "Spine2", "Spine_2", "Spine1", "Spine_1", "Spine", "Body", "Cabin", "Hips", "Hip", "Root" };

        // Bone name candidates, best first (Mixamo-style names, then the other robots' own).
        public static string[] Bones(PartCategory c, PartSide side)
        {
            bool left = side == PartSide.Left;
            string[] first;
            switch (c)
            {
                case PartCategory.Head: first = new[] { "Head", "Cabin", "Neck" }; break;
                case PartCategory.Arm:
                    first = left ? new[] { "LeftArm", "L_Arm", "L_Shoulder", "LeftShoulder", "L_Bag" }
                                 : new[] { "RightArm", "R_Arm", "R_Shoulder", "RightShoulder", "R_Bag" }; break;
                case PartCategory.Leg:
                    first = left ? new[] { "LeftUpLeg", "L_Thigh", "LF_Leg_1", "L_Leg_1" }
                                 : new[] { "RightUpLeg", "R_Thigh", "RF_Leg_1", "R_Leg_1" }; break;
                case PartCategory.Other: first = new[] { "Spine", "Spine_1", "Body", "Hips", "Hip", "Root" }; break;
                default: first = new string[0]; break;   // Body, Bag: the spine chain
            }
            var l = new List<string>(first);
            foreach (var f in Fallback) if (!l.Contains(f)) l.Add(f);
            return l.ToArray();
        }

        // First candidate present in the robot's bone names, else null.
        public static string Resolve(ICollection<string> boneNames, PartCategory c, PartSide side)
        {
            foreach (var b in Bones(c, side)) if (boneNames.Contains(b)) return b;
            return null;
        }

        // Offset from the bone, in robot-root axes, as fractions of the robot's height: lateral (outward), up, forward.
        public static void Offset(PartCategory c, out float lateral, out float up, out float forward)
        {
            lateral = 0f; up = 0f; forward = 0f;
            switch (c)
            {
                case PartCategory.Head: up = 0.10f; break;
                case PartCategory.Arm: lateral = 0.12f; up = -0.12f; break;
                case PartCategory.Leg: up = -0.22f; break;
                case PartCategory.Bag: up = 0.04f; forward = -0.18f; break;
                case PartCategory.Other: up = 0.10f; forward = 0.15f; break;
                default: break;   // Body: on the spine
            }
        }

        // Renderer-name tokens a Swap hides for a category (the robots name their meshes Head_Mesh, L_Arm_Mesh, ...).
        public static string[] RendererTokens(PartCategory c)
        {
            switch (c)
            {
                case PartCategory.Head: return new[] { "Head", "Hed" };
                case PartCategory.Arm: return new[] { "Arm", "Hand", "Gun", "Shoulder" };
                case PartCategory.Leg: return new[] { "Leg", "Thigh", "Thight", "Calf", "Foot" };
                case PartCategory.Bag: return new[] { "Bag", "Pouch", "Backpack" };
                case PartCategory.Body: return new[] { "Body", "Torso", "Cabin" };
                default: return new string[0];   // Other has no counterpart: Place only
            }
        }

        public static bool MatchesCategory(string rendererName, PartCategory c)
        {
            foreach (var t in RendererTokens(c)) if (rendererName.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public static bool MatchesSide(string n, PartSide side)
        {
            if (side == PartSide.None) return true;
            bool l = n.StartsWith("L_") || n.StartsWith("LF_") || n.StartsWith("LB_") || n.EndsWith("_L_Mesh") || n.Contains("Left");
            bool r = n.StartsWith("R_") || n.StartsWith("RF_") || n.StartsWith("RB_") || n.EndsWith("_R_Mesh") || n.Contains("Right");
            return side == PartSide.Left ? l : r;
        }

        // Fit a module to a robot: modules come on one voxel grid; robots are scaled to their own height.
        public const float ModuleScaleAtRefHeight = 0.0125f, RefHeight = 1.87f;
        public static float FitScale(float robotHeight)
        {
            return robotHeight > 0f ? ModuleScaleAtRefHeight * robotHeight / RefHeight : ModuleScaleAtRefHeight;
        }
    }

    public class PlacedEntry
    {
        public string Module;
        public PartCategory Category;
        public PartSide Side;
        public bool Swapped;
        public string Bone;
    }

    public class PartBuild
    {
        public readonly List<PlacedEntry> Placed = new List<PlacedEntry>();
        public int Count { get { return Placed.Count; } }

        public PlacedEntry Place(string module, PartCategory c, PartSide side, bool swapped, string bone)
        {
            if (!PartSockets.UsesSide(c)) side = PartSide.None;
            var e = new PlacedEntry { Module = module, Category = c, Side = side, Swapped = swapped, Bone = bone };
            Placed.Add(e);
            return e;
        }
        public bool IsSwapped(PartCategory c, PartSide side)
        {
            foreach (var e in Placed) if (e.Swapped && e.Category == c && e.Side == side) return true;
            return false;
        }
        public bool Remove(PlacedEntry e) { return Placed.Remove(e); }
        public void Clear() { Placed.Clear(); }
        public void Reset() { Placed.Clear(); }
    }
}
