using System;
using UnityEngine;

namespace Voxel2
{
    [Serializable]
    public class PackPart
    {
        public string name;
        public Mesh mesh;
        public Texture2D texture;
    }

    [Serializable]
    public class PackGroup
    {
        public string name;   // folder name as shipped
        public PackPart[] parts = new PackPart[0];
    }

    [Serializable]
    public class RobotEntry
    {
        public string name;
        public GameObject prefab;                      // the shipped game-ready prefab (no controller assigned in the pack)
        public RuntimeAnimatorController controller;   // <Name>_Animator
        public AnimationClip[] clips = new AnimationClip[0];   // clips found in the robot's FBX
    }

    [Serializable]
    public class ModuleEntry
    {
        public string name;
        public PartCategory category;
        public GameObject prefab;   // Dev Pack ExtraContent "Modules Prefab"
        public int vertices;
    }

    // Written by Metr0niks > Voxel2 > Build Scene. Holds references to the shipped assets only.
    public class PackCatalogue : ScriptableObject
    {
        public PackGroup[] people = new PackGroup[0];
        public PackGroup extras = new PackGroup();      // Extra Content kit: listed, never placed
        public PackGroup mechParts = new PackGroup();   // the 14 OBJ parts of Mecha01
        public GameObject mechFbx;                      // skinned build
        public Texture2D mechColor;
        public Texture2D mechEmissive;
        public ModuleEntry[] modules = new ModuleEntry[0];   // Dev Pack ExtraContent: Arm, Bag, Body, Head, Leg, Other
        public RobotEntry[] robots = new RobotEntry[0];  // Voxel Robots Dev Pack, Game Ready Robots
        public GameObject[] roads = new GameObject[0], sidewalks = new GameObject[0], buildings = new GameObject[0],
            blocks = new GameObject[0], fullBuildings = new GameObject[0], billboards = new GameObject[0], props = new GameObject[0];
        public string[] mechFbxClips = new string[0];   // animation clips found in the FBX (none, today)

        public static readonly string[] MechPartNames =
        {
            "Body", "Head", "Shoulder_L", "Shoulder_R", "Arm1_L", "Arm1_R", "Arm2_L", "Arm2_R",
            "Gun_L", "Gun_R", "Leg_L", "Leg1_R", "Foot_L", "Foot_R"
        };

        // Torso = everything above the hips; Legs = legs and feet.
        public static bool IsLegPart(string partName)
        {
            return partName.StartsWith("Leg") || partName.StartsWith("Foot");
        }
    }
}
