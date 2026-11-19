using System;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The Elite walker's body (ASSET-075, kr0 2026-11-18: the Riot Captain, an officer torso on a four-legged ram base): 14 rigid part
    // instances of six GLBs, seated ball in cup by art/hardlight/meshes/elite/fit/assemble.py. EliteRigData.g.cs is generated from
    // elite.rig.json: per instance its parent, mirror, mesh scale and rest transform in the parent pivot's frame (rig units = base lengths,
    // Unity frame, +Z forward). Each GLB's pivot is its ball centre (the base: its mesh centre), so a joint turns about its pivot.
    // View only: no sim reads here. EliteView poses it from the sim's Enemy.
    public static partial class EliteRigData
    {
        public readonly struct Part
        {
            public readonly string Name, Glb; public readonly int Parent; public readonly bool Mirror; public readonly float Scale; public readonly Vector3 Pos; public readonly Quaternion Rot;
            public Part(string name, string glb, int parent, bool mirror, float scale, Vector3 pos, Quaternion rot) { Name = name; Glb = glb; Parent = parent; Mirror = mirror; Scale = scale; Pos = pos; Rot = rot; }
        }
        static Quaternion Q(float x, float y, float z, float w) { var q = new Vector4(x, y, z, w).normalized; return new Quaternion(q.x, q.y, q.z, q.w); }

        public static readonly string[] Glbs = { "elite-base", "elite-torso", "elite-upper-arm", "elite-forearm", "elite-thigh", "elite-shin", "elite-gun-forearm", "elite-spear" };   // ASSET-076: the riot gun forearm (right) and the spear (left fist)
        /// The four legs as (thigh, shin) in gait order: front-right, rear-left (one diagonal), front-left, rear-right (the other).
        public static readonly int[] Thighs = { ThighFr, ThighRl, ThighFl, ThighRr }, Shins = { ShinFr, ShinRl, ShinFl, ShinRr };
        public static readonly int[] Arms = { UpperArmR, UpperArmL }, Forearms = { ForearmR, ForearmL };
        /// Where the salvage crate rides: on the base's back, behind the torso (base frame, rig units).
        public static readonly Vector3 CrateSeat = new Vector3(0f, 0.38f, -0.26f);
        /// The red tell lamp on the chest (torso frame, rig units).
        public static readonly Vector3 ChestLamp = new Vector3(0f, 0.05f, 0.24f);
    }

    public sealed class EliteRig
    {
        public Transform Root;
        public readonly Transform[] Pivots = new Transform[EliteRigData.Parts.Length];
        public readonly Quaternion[] Rest = new Quaternion[EliteRigData.Parts.Length];
        public readonly Vector3[] RestPos = new Vector3[EliteRigData.Parts.Length];
        public float Mpu;
        public Transform Base => Pivots[EliteRigData.Base];
        public Transform Torso => Pivots[EliteRigData.Torso];

        /// The part GLBs are in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs).
        public static bool Ready { get { foreach (var g in EliteRigData.Glbs) if (!HlMeshRefs.TryGet(g, out _, out _)) return false; return true; } }

        static readonly System.Collections.Generic.Dictionary<string, TripoAsset> assets = new System.Collections.Generic.Dictionary<string, TripoAsset>();
        public static TripoAsset Asset(string glb)
        {
            if (assets.TryGetValue(glb, out var a) && a.Mesh != null) return a;
            if (!HlMeshRefs.TryGet(glb, out var mesh, out var tex)) return null;
            mesh.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            if (tex != null) tex.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            return assets[glb] = new TripoAsset { Name = glb, Mesh = mesh, Tex = tex, HadTexture = tex != null };
        }

        /// Builds the Elite under parent, hooves on parent's origin, facing +Z, height metres from ground to helmet top.
        /// material: one per GLB (called once per mesh). Null if a part's GLB is missing.
        public static EliteRig Build(Transform parent, float height, Func<TripoAsset, Material> material)
        {
            foreach (var g in EliteRigData.Glbs) if (Asset(g) == null) return null;
            var parts = EliteRigData.Parts;
            var rig = new EliteRig { Mpu = height / EliteRigData.HeightUnits };
            rig.Root = new GameObject("elite rig").transform;
            rig.Root.SetParent(parent, false);
            var mats = new System.Collections.Generic.Dictionary<string, Material>();
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var pivot = new GameObject(p.Name).transform;
                pivot.SetParent(p.Parent < 0 ? rig.Root : rig.Pivots[p.Parent], false);
                pivot.localPosition = rig.RestPos[i] = p.Pos * rig.Mpu;
                pivot.localRotation = rig.Rest[i] = p.Rot;
                rig.Pivots[i] = pivot;
                var seat = new GameObject("seat " + p.Glb).transform;
                seat.SetParent(pivot, false);
                float s = p.Scale * rig.Mpu;
                seat.localScale = new Vector3(p.Mirror ? -s : s, s, s);
                var a = Asset(p.Glb);
                seat.gameObject.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
                var mr = seat.gameObject.AddComponent<MeshRenderer>();
                if (!mats.TryGetValue(p.Glb, out var m)) mats[p.Glb] = m = material(a);
                mr.sharedMaterial = m;
            }
            return rig;
        }

        /// Back to the rest pose.
        public void ResetPose()
        {
            for (int i = 0; i < Pivots.Length; i++) { Pivots[i].localPosition = RestPos[i]; Pivots[i].localRotation = Rest[i]; }
        }
    }
}
