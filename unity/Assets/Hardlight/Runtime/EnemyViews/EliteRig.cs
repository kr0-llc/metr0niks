using System;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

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
        /// kr0 2026-11-22 ("needs elbows ... carry a minigun like the player's"): the Breaker-style minigun on the right forearm. Gun is its mount
        /// (on the forearm pivot, recoil moves it), Barrels the cluster's spin pivot (about its own +Z), Muzzle the barrel mouths. All null when
        /// the Breaker's housing and barrel meshes are missing (the old gun forearm is worn instead).
        public Transform Gun, Barrels, Muzzle;
        public Vector3 GunRest;
        /// The elbow drums (gunmetal joints at each forearm's pivot), right then left.
        public readonly Transform[] Elbows = new Transform[2];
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
            var hou = TripoKit.Get(TripoPart.Housing); var bar = TripoKit.Get(TripoPart.Barrels);
            bool minigun = hou != null && bar != null;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                if (minigun && i == EliteRigData.ForearmR)
                {   // the minigun replaces the gun-forearm: the right arm wears the plain forearm (the left's, unmirrored) and the gun mounts on it
                    var l = parts[EliteRigData.ForearmL];
                    p = new EliteRigData.Part(p.Name, l.Glb, p.Parent, false, l.Scale, new Vector3(-l.Pos.x, l.Pos.y, l.Pos.z), p.Rot);
                }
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
            BuildJoints(rig);
            if (minigun) BuildMinigun(rig, hou, bar, material);
            return rig;
        }

        // The elbows read as joints: a gunmetal drum across each forearm's pivot (its hinge axis, the body's right) with a piston up the back of
        // the upper arm, so a bent arm shows where it bends. Shoulders get a smaller drum.
        public const float ElbowDia = 0.19f, ElbowLen = 0.17f, ShoulderDia = 0.15f;   // kr0 2026-12-07 (report a7cfcb5d): thicker arms (fit/thicken.py, elbow end x1.25), bigger drums; were 0.15, 0.12
        public static readonly Color Gunmetal = PInk.Hex("3d424c"), GunmetalLight = PInk.Hex("8a909c"), Sodium = PInk.Hex("ff9a2e");
        static Material jointMat, lampMat;
        static void BuildJoints(EliteRig rig)
        {
            if (jointMat == null) jointMat = PInk.Mat(Gunmetal, Sodium);
            if (lampMat == null) lampMat = PInk.Glow(Sodium, 2f, Sodium);
            float u = rig.Mpu;
            for (int a = 0; a < 2; a++)
            {
                var fa = rig.Pivots[EliteRigData.Forearms[a]]; var ua = rig.Pivots[EliteRigData.Arms[a]];
                var drum = PInk.Pivot(ua, "elbow joint", fa.localPosition);
                PInk.Cyl(drum, Vector3.zero, ElbowDia * u, ElbowLen * u, jointMat, new Vector3(0f, 0f, 90f));
                PInk.Ball(drum, new Vector3((a == 0 ? -1f : 1f) * ElbowLen * 0.55f * u, 0f, 0f), Vector3.one * 0.05f * u, lampMat);   // a sodium lamp on the outer cap
                PInk.Cyl(ua, fa.localPosition * 0.5f + new Vector3(0f, 0f, -0.07f * u), 0.04f * u, fa.localPosition.magnitude * 0.8f, jointMat, new Vector3(Vector3.SignedAngle(Vector3.down, fa.localPosition, Vector3.right), 0f, 0f));   // the bicep piston
                PInk.Cyl(rig.Torso, ua.localPosition, ShoulderDia * u, ElbowLen * 1.1f * u, jointMat, new Vector3(0f, 0f, 90f));
                rig.Elbows[a] = drum;
            }
        }

        // The Breaker's minigun (ASSET-033's housing and barrel cluster, as the crew's mech wore it before r5) in gunmetal on the right forearm, its axis
        // down the forearm (the forearm's -Y: the old gun's firing line) from the lower forearm past the fist.
        public const float GunFrom = 0.16f, HousingLen = 0.58f, BarrelLen = 0.42f, GunUp = 0.03f;   // rig units along the forearm; GunUp: toward the forearm's front
        static void BuildMinigun(EliteRig rig, TripoAsset hou, TripoAsset bar, Func<TripoAsset, Material> material)
        {
            float u = rig.Mpu;
            var fa = rig.Pivots[EliteRigData.ForearmR];
            rig.GunRest = new Vector3(0f, -GunFrom * u, GunUp * u);
            rig.Gun = PInk.Pivot(fa, "elite minigun", rig.GunRest, new Vector3(90f, 0f, 0f));   // +Z (the gun's axis) down the forearm
            float yh = TripoKit.Yaw[(int)TripoPart.Housing], yb = TripoKit.Yaw[(int)TripoPart.Barrels];
            float hs = HousingLen * u / Mathf.Max(0.001f, TripoKit.Oriented(hou, yh).size.z);
            float bs = BarrelLen * u / Mathf.Max(0.001f, TripoKit.Oriented(bar, yb).size.z);
            var mh = material(hou); GradeGunmetal(mh); var mb = material(bar); GradeGunmetal(mb);
            TripoKit.Mount(rig.Gun, hou, yh, hs, new Vector3(0.5f, 0.5f, 0f), Vector3.zero, mh, "minigun housing", enemy: true);
            var mouth = TripoKit.Point(hou, yh, hs, new Vector3(0.5f, 0.5f, 0f), Vector3.zero, new Vector3(0.5f, 0.5f, 1f));
            rig.Barrels = PInk.Pivot(rig.Gun, "minigun barrels", new Vector3(0f, 0f, mouth.z * 0.97f));
            TripoKit.Mount(rig.Barrels, bar, yb, bs, new Vector3(0.5f, 0.5f, 0f), Vector3.zero, mb, "minigun barrel cluster", enemy: true);
            rig.Muzzle = PInk.Pivot(rig.Barrels, "minigun muzzle", new Vector3(0f, 0f, BarrelLen * u));
        }

        /// The gun in gunmetal: the Tripo bake through a grey ramp (no crew pink, no State red), lit like the rest of the Elite.
        public static void GradeGunmetal(Material m)
        {
            m.SetFloat("_GradeAmount", 0.95f); m.SetFloat("_MapSaturation", 1f); m.SetFloat("_MapGamma", 1f); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_GradeKeep", 0f); m.SetFloat("_GradeKeepLo", 0.78f); m.SetFloat("_GradeKeepHi", 1f); m.SetFloat("_GradeGamma", 0.85f); m.SetFloat("_GradeGain", 1.0f);
            m.SetColor("_GradeDark", new Color(0.07f, 0.075f, 0.09f)); m.SetColor("_GradeMid", new Color(0.26f, 0.28f, 0.32f)); m.SetColor("_GradeLight", new Color(0.56f, 0.58f, 0.63f));
            m.SetVector("_GradeSplitAt", new Vector4(0.04f, 0.14f, 0f, 0f));
        }

        /// Back to the rest pose.
        public void ResetPose()
        {
            for (int i = 0; i < Pivots.Length; i++) { Pivots[i].localPosition = RestPos[i]; Pivots[i].localRotation = Rest[i]; }
            if (Gun != null) { Gun.localPosition = GunRest; Barrels.localRotation = Quaternion.identity; }
        }
    }
}
