using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Droids
{
    /// <summary>GDD-D278: the field repair droid's model. The licensed Protofactor Maintenance Orb, baked by Hardlight > Build > Bake Droid Kit
    /// (DroidKitBake, needs `npm run packs:link`) into the git-ignored Resources/Droids/ (DroidRepair green, DroidOverclock orange, the clips
    /// below on an Animator). Without the bake (a machine without the pack) the droid is a plain inked orb with a lens ring in the pod colour,
    /// and the missing kit is logged once. View only.</summary>
    public static class DroidKit
    {
        public const string Dir = "Droids", RepairName = "DroidRepair", OverclockName = "DroidOverclock";
        /// <summary>The Animator states the bake makes (the pack's own clip names). The Maintenance Orb has no fly clip (SailOut's "FlyNormal" is
        /// Orb 01's, another rig), so it flies on its hover Idle.</summary>
        public const string Idle = "Idle", LookAround = "IdleLookAround", Fly = Idle, Death = "Death", Pliers = "UsePliers1", Weld = "UseWeldingDevice", Hack = "UseElectronicHackingDevice";
        public static readonly string[] Clips = { Idle, LookAround, Death, Pliers, Weld, Hack };
        public const string MissingLine = "Droid kit missing: run npm run packs:link, then Hardlight > Build > Bake Droid Kit (the field repair droids draw as plain orbs)";
        /// <summary>The kit's scale in the world (the Orb is about 1 m across; 2 reads beside a 6.5 m mech, as SailOut's).</summary>
        public const float Scale = 2f, PlainBody = 1.6f;

        static bool loaded, logged;
        static GameObject repair, overclock;

        /// <summary>Both baked prefabs load from Resources/Droids.</summary>
        public static bool Baked { get { Load(); return repair != null && overclock != null; } }
        /// <summary>The missing kit was logged (tests).</summary>
        public static bool Logged => logged;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            repair = Resources.Load<GameObject>(Dir + "/" + RepairName);
            overclock = Resources.Load<GameObject>(Dir + "/" + OverclockName);
        }

        /// <summary>Tests: forget what was loaded and logged.</summary>
        public static void Reset() { loaded = logged = false; repair = overclock = null; }

        /// <summary>The droid's body under parent: the baked Orb (colliders off), else the plain orb. plain says which.</summary>
        public static GameObject Make(PodType t, Transform parent, out bool plain)
        {
            Load();
            var p = t == PodType.Repair ? repair : overclock;
            if (p != null)
            {
                plain = false;
                var go = Object.Instantiate(p, parent, false);
                go.name = t == PodType.Repair ? RepairName : OverclockName;
                go.transform.localScale = Vector3.one * Scale;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                var anim = go.GetComponentInChildren<Animator>();
                if (anim != null) anim.applyRootMotion = false;
                return go;
            }
            if (!logged) { logged = true; Debug.LogWarning(MissingLine); }
            plain = true;
            return Plain(t, parent);
        }

        /// <summary>The plain droid: a gunmetal sphere with a lens ring and a lens in the pod colour, facing +z.</summary>
        public static GameObject Plain(PodType t, Transform parent)
        {
            var root = new GameObject(t == PodType.Repair ? "droid repair (plain)" : "droid overclock (plain)");
            root.transform.SetParent(parent, false);
            var tint = DroidTag.Colour(t);
            float s = PlainBody;
            PInk.Prim(PrimitiveType.Sphere, root.transform, Vector3.zero, Vector3.one * s, PInk.Mat(PInk.Hex("3a3f48")), default, false, "body");
            PInk.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0f, s * 0.42f), new Vector3(s * 0.62f, s * 0.05f, s * 0.62f), PInk.Mat(tint), new Vector3(90f, 0f, 0f), false, "lens ring");
            PInk.Prim(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, s * 0.46f), Vector3.one * s * 0.32f, PInk.Glow(tint, 1.6f, tint), default, false, "lens");
            PInk.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0f, -s * 0.5f, 0f), new Vector3(s * 0.9f, s * 0.03f, s * 0.9f), PInk.Mat(tint), default, false, "skirt");
            return root;
        }
    }
}
