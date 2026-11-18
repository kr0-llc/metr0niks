using System;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The Warden's 17 canon parts (ASSET-068, art/hardlight/meshes/warden): the hull and 16 instances seated by warden.rig.json, baked here
    // (HardlightWardenViewTests checks every number against the json). Rig units are hull widths (W = 1), the hull's frame (+Y up, face +Z,
    // hull base at y 0), in glTF's scene frame: glTFast flips X on import, so a point (x, y, z) reads (-x, y, z) here and a rotation
    // (x, y, z, w) reads (x, -y, -z, w); a part's mirror stays a mirror of its local X. The GLBs are one node each with no transform and
    // the pivot at the ball centre (the hull: base centre), so world = T(position) R(rotation) S(scale) Mirror, nothing else.
    // Note the sides: the rig's "_r" parts sit at glTF +X, which is Unity -X, the Warden's own left; names keep the rig's spelling.
    // View only: no sim reads. WardenGait poses it; WardenRig.Apply writes a WardenPose onto the transforms.
    public static class WardenRigData
    {
        public const int PartCount = 17, LegCount = 4;
        /// Ground to stack top in metres (plan W2: "about 22 m"); the rig's height_ground_to_stacks is 0.8366 hull widths.
        public const float HeightMetres = 22f;
        public const float HeightGroundToStacks = 0.8366f;
        /// stance.ground_y: where the rest foot tips stand, below the hull base (rig units).
        public const float GroundY = -0.3276f;
        public static float DefaultMpu => HeightMetres / HeightGroundToStacks;   // about 26.3 m per hull width

        public const int Hull = 0, UpperFR = 1, LowerFR = 2, UpperRR = 3, LowerRR = 4, ArmR = 5, PalmR = 6, PincerBR = 7, PincerAR = 8,
            UpperFL = 9, LowerFL = 10, UpperRL = 11, LowerRL = 12, ArmL = 13, PalmL = 14, PincerBL = 15, PincerAL = 16;

        public readonly struct Part
        {
            public readonly string Name, Glb; public readonly int Parent; public readonly bool Mirror; public readonly float Scale; public readonly Vector3 Pos; public readonly Quaternion Rot;
            public Part(string name, string glb, int parent, bool mirror, float scale, Vector3 pos, Quaternion rot) { Name = name; Glb = glb; Parent = parent; Mirror = mirror; Scale = scale; Pos = pos; Rot = rot; }
        }
        public readonly struct Joint
        {
            public readonly string Name, Parent, Child; public readonly float BallR, CupR; public readonly Vector3 At;
            public Joint(string name, string parent, string child, float ballR, float cupR, Vector3 at) { Name = name; Parent = parent; Child = child; BallR = ballR; CupR = cupR; At = at; }
        }

        static Vector3 P(float x, float y, float z) => new Vector3(-x, y, z);
        static Quaternion R(float x, float y, float z, float w) => Quat(x, y, z, w);
        /// A rig rotation (glTF, xyzw, five decimals) as a unit Unity rotation.
        public static Quaternion Quat(float x, float y, float z, float w) { var q = new Vector4(x, -y, -z, w).normalized; return new Quaternion(q.x, q.y, q.z, q.w); }

        // rig.json "instances", in order, after the hull (index 0)
        public static readonly Part[] Parts =
        {
            new Part("hull", "warden-hull", -1, false, 1f, Vector3.zero, Quaternion.identity),
            new Part("upper_leg_front_r", "warden-upper-leg", 0, false, 1.12f, P(0.23876f, 0.07458f, 0.11502f), R(-0.27509f, 0.62068f, 0.6514f, 0.33876f)),
            new Part("lower_leg_front_r", "warden-lower-leg", 1, false, 0.9f, P(0.36222f, 0.05479f, 0.27021f), R(-0.02834f, 0.32929f, 0.00582f, 0.94379f)),
            new Part("upper_leg_rear_r", "warden-upper-leg", 0, false, 1.12f, P(0.24188f, 0.07695f, -0.12232f), R(0.33876f, 0.6514f, 0.62068f, -0.27509f)),
            new Part("lower_leg_rear_r", "warden-lower-leg", 3, false, 0.9f, P(0.36521f, 0.05716f, -0.27761f), R(-0.01308f, 0.94371f, 0.02581f, 0.32949f)),
            new Part("claw_arm_r", "warden-claw-arm", 0, false, 0.89f, P(0.11238f, 0.03537f, 0.21014f), R(-0.07484f, 0.96431f, -0.25321f, -0.01956f)),
            new Part("claw_palm_r", "warden-claw-palm", 5, false, 1f, P(0.14797f, -0.07631f, 0.27415f), R(-0.09854f, 0f, 0f, 0.99513f)),
            new Part("pincer_b_r", "warden-pincer", 6, false, 1f, P(0.16532f, -0.16068f, 0.29083f), R(-0.0983f, 0.00687f, 0.06942f, 0.99271f)),
            new Part("pincer_a_r", "warden-pincer", 6, true, 1f, P(0.1307f, -0.16068f, 0.29086f), R(-0.0983f, -0.00687f, -0.06942f, 0.99271f)),
            new Part("upper_leg_front_l", "warden-upper-leg", 0, true, 1.12f, P(-0.23876f, 0.07458f, 0.11502f), R(0.27509f, 0.62068f, 0.6514f, -0.33876f)),
            new Part("lower_leg_front_l", "warden-lower-leg", 9, true, 0.9f, P(-0.36222f, 0.05479f, 0.27021f), R(-0.02834f, -0.32929f, -0.00582f, 0.94379f)),
            new Part("upper_leg_rear_l", "warden-upper-leg", 0, true, 1.12f, P(-0.24188f, 0.07695f, -0.12232f), R(-0.33876f, 0.6514f, 0.62068f, 0.27509f)),
            new Part("lower_leg_rear_l", "warden-lower-leg", 11, true, 0.9f, P(-0.36521f, 0.05716f, -0.27761f), R(0.01308f, 0.94371f, 0.02581f, -0.32949f)),
            new Part("claw_arm_l", "warden-claw-arm", 0, true, 0.89f, P(-0.11238f, 0.03537f, 0.21014f), R(0.07484f, 0.96431f, -0.25321f, 0.01956f)),
            new Part("claw_palm_l", "warden-claw-palm", 13, true, 1f, P(-0.14797f, -0.07631f, 0.27415f), R(-0.09854f, 0f, 0f, 0.99513f)),
            new Part("pincer_b_l", "warden-pincer", 14, true, 1f, P(-0.16532f, -0.16068f, 0.29083f), R(-0.0983f, -0.00687f, -0.06942f, 0.99271f)),
            new Part("pincer_a_l", "warden-pincer", 14, false, 1f, P(-0.1307f, -0.16068f, 0.29086f), R(-0.0983f, 0.00687f, 0.06942f, 0.99271f)),
        };

        // rig.json "joints" (the right side; the left mirrors it): the cup seat is the child's ball centre at rest
        public static readonly Joint[] Joints =
        {
            new Joint("hip_front", "hull", "upper_leg_front_r", 0.03214f, 0.03431f, P(0.2388f, 0.0746f, 0.115f)),
            new Joint("knee_front", "upper_leg_front_r", "lower_leg_front_r", 0.02745f, 0.02613f, P(0.3622f, 0.0548f, 0.2702f)),
            new Joint("hip_rear", "hull", "upper_leg_rear_r", 0.03214f, 0.03072f, P(0.2419f, 0.077f, -0.1223f)),
            new Joint("knee_rear", "upper_leg_rear_r", "lower_leg_rear_r", 0.02745f, 0.02613f, P(0.3652f, 0.0572f, -0.2776f)),
            new Joint("shoulder", "hull", "claw_arm_r", 0.01465f, 0.0141f, P(0.1124f, 0.0354f, 0.2101f)),
            new Joint("wrist", "claw_arm_r", "claw_palm_r", 0.01873f, 0.01927f, P(0.148f, -0.0763f, 0.2741f)),
            new Joint("pincer_b", "claw_palm_r", "pincer_b_r", 0.0106f, 0.01105f, P(0.1653f, -0.1607f, 0.2908f)),
            new Joint("pincer_a", "claw_palm_r", "pincer_a_r", 0.0106f, 0.01098f, P(0.1307f, -0.1607f, 0.2909f)),
        };

        /// parts["lower-leg"].tip and parts["pincer"].tip in the part's own GLB frame (glTF, before flip, mirror and scale).
        public static readonly Vector3 LowerLegTipGltf = new Vector3(0.0033f, -0.4293f, 0.0658f), PincerTipGltf = new Vector3(0.0305f, -0.0874f, 0f);
        /// hull.sockets: the two rider platforms (hull frame, already flipped). The rig's rider_platform_r is at glTF +X.
        public static readonly Vector3 RiderPlatformR = P(0.4f, 0.235f, -0.01f), RiderPlatformL = P(-0.4f, 0.235f, -0.01f);

        /// The four legs, as (upper, lower) part indices: front_r, rear_r, front_l, rear_l (rig names).
        public static readonly int[] LegUpper = { UpperFR, UpperRR, UpperFL, UpperRL }, LegLower = { LowerFR, LowerRR, LowerFL, LowerRL };
        public static readonly int[] ArmOf = { ArmR, ArmL }, PalmOf = { PalmR, PalmL };
        public static readonly int[,] PincersOf = { { PincerBR, PincerAR }, { PincerBL, PincerAL } };

        public static int IndexOf(string name) { for (int i = 0; i < Parts.Length; i++) if (Parts[i].Name == name) return i; return -1; }
        /// A point in a part's own GLB frame (glTF numbers) as Unity mesh-local, mirrored like the part.
        public static Vector3 Local(int part, Vector3 gltf) { var v = new Vector3(-gltf.x, gltf.y, gltf.z); if (Parts[part].Mirror) v.x = -v.x; return v * Parts[part].Scale; }
    }

    /// The rest pose in metres, built once per metres-per-unit: positions and rotations in the hull frame (origin: hull base centre) and
    /// the hull's rest place over the ground (the rig's root: ground at y 0).
    public sealed class WardenRest
    {
        public readonly float Mpu;
        public readonly Vector3[] Pos = new Vector3[WardenRigData.PartCount];
        public readonly Quaternion[] Rot = new Quaternion[WardenRigData.PartCount];
        public readonly Vector3[] TipLocal = new Vector3[WardenRigData.LegCount];   // the foot tip in its lower leg's pivot frame (metres)
        public readonly Vector3[] Tip = new Vector3[WardenRigData.LegCount];        // the rest foot tip, hull frame
        public readonly Vector3[] Home = new Vector3[WardenRigData.LegCount];       // the rest foot tip, root frame (on the ground)
        public readonly Vector3[] PincerTip = new Vector3[WardenRigData.PartCount]; // pincer tips, hull frame (zero for other parts)
        public readonly float HullY;                                                // the hull base over the ground at rest (metres)

        public WardenRest(float mpu)
        {
            Mpu = mpu;
            var parts = WardenRigData.Parts;
            for (int i = 0; i < parts.Length; i++) { Pos[i] = parts[i].Pos * mpu; Rot[i] = parts[i].Rot; }
            HullY = -WardenRigData.GroundY * mpu;
            for (int l = 0; l < WardenRigData.LegCount; l++)
            {
                int lo = WardenRigData.LegLower[l];
                TipLocal[l] = WardenRigData.Local(lo, WardenRigData.LowerLegTipGltf) * mpu;
                Tip[l] = Pos[lo] + Rot[lo] * TipLocal[l];
                Home[l] = new Vector3(Tip[l].x, 0f, Tip[l].z);
            }
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].Glb == "warden-pincer") PincerTip[i] = Pos[i] + Rot[i] * (WardenRigData.Local(i, WardenRigData.PincerTipGltf) * mpu);
        }

        static WardenRest standard;
        public static WardenRest Standard => standard != null && standard.Mpu == WardenRigData.DefaultMpu ? standard : standard = new WardenRest(WardenRigData.DefaultMpu);
    }

    /// The Warden built from its parts: Root (place it on the ground, turned to the heading) -> hull pivot -> the part pivots, each with a seat
    /// holding the mesh at its scale and mirror. Rider sockets ride the hull.
    public sealed class WardenRig
    {
        public Transform Root, RiderL, RiderR;
        public readonly Transform[] Pivots = new Transform[WardenRigData.PartCount];
        public readonly Renderer[] Renderers = new Renderer[WardenRigData.PartCount];
        public WardenRest Rest;
        public int Count;

        /// The part GLBs are in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs).
        public static bool Ready
        {
            get { foreach (var p in WardenRigData.Parts) if (!HlMeshRefs.TryGet(p.Glb, out _, out _)) return false; return true; }
        }

        static readonly System.Collections.Generic.Dictionary<string, TripoAsset> assets = new System.Collections.Generic.Dictionary<string, TripoAsset>();
        public static TripoAsset Asset(string glb)
        {
            if (assets.TryGetValue(glb, out var a) && a.Mesh != null) return a;
            if (!HlMeshRefs.TryGet(glb, out var mesh, out var tex)) return null;
            mesh.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            if (tex != null) tex.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            return assets[glb] = new TripoAsset { Name = glb, Mesh = mesh, Tex = tex, HadTexture = tex != null };
        }

        /// Builds the Warden under parent, ground at parent's origin, facing parent's +Z, with mpu metres per hull width (the default stands 22 m
        /// to the stack tops). material: one per GLB (called once per mesh). Null if a part's GLB is missing.
        public static WardenRig Build(Transform parent, Func<TripoAsset, Material> material, float mpu = 0f)
        {
            if (mpu <= 0f) mpu = WardenRigData.DefaultMpu;
            var parts = WardenRigData.Parts;
            foreach (var p in parts) if (Asset(p.Glb) == null) return null;
            var rig = new WardenRig { Rest = mpu == WardenRigData.DefaultMpu ? WardenRest.Standard : new WardenRest(mpu) };
            var rest = rig.Rest;
            rig.Root = new GameObject("warden").transform;
            rig.Root.SetParent(parent, false);
            var mats = new System.Collections.Generic.Dictionary<string, Material>();
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var host = p.Parent < 0 ? rig.Root : rig.Pivots[p.Parent];
                var pivot = new GameObject(p.Name).transform;
                pivot.SetParent(host, false);
                rig.Pivots[i] = pivot;
                var seat = new GameObject("seat " + p.Glb).transform;
                seat.SetParent(pivot, false);
                float s = p.Scale * mpu;
                seat.localScale = new Vector3(p.Mirror ? -s : s, s, s);
                var a = Asset(p.Glb);
                seat.gameObject.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
                var mr = seat.gameObject.AddComponent<MeshRenderer>();
                if (!mats.TryGetValue(p.Glb, out var m)) mats[p.Glb] = m = material(a);
                mr.sharedMaterial = m;
                mr.renderingLayerMask |= Feel.HlLook.ActorLayer;   // the actors' line, like the Juggernaut's parts
                rig.Renderers[i] = mr;
            }
            rig.Count = parts.Length;
            rig.RiderR = Socket(rig.Pivots[WardenRigData.Hull], "rider_platform_r", WardenRigData.RiderPlatformR * mpu);
            rig.RiderL = Socket(rig.Pivots[WardenRigData.Hull], "rider_platform_l", WardenRigData.RiderPlatformL * mpu);
            var pose = new WardenPose();
            WardenGait.RestPose(rest, pose);
            rig.Apply(pose);
            return rig;
        }

        static Transform Socket(Transform hull, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(hull, false);
            t.localPosition = at; t.localRotation = Quaternion.identity;   // rig: up +Y, forward +Z
            return t;
        }

        /// Writes a pose: the hull in the root's frame, every other part from its hull-frame pose into its parent's frame.
        public void Apply(WardenPose p)
        {
            var parts = WardenRigData.Parts;
            Pivots[0].localPosition = p.HullPos; Pivots[0].localRotation = p.HullRot;
            for (int i = 1; i < parts.Length; i++)
            {
                int q = parts[i].Parent;
                var inv = Quaternion.Inverse(p.Rot[q]);
                Pivots[i].localPosition = q == 0 ? p.Pos[i] : inv * (p.Pos[i] - p.Pos[q]);
                Pivots[i].localRotation = q == 0 ? p.Rot[i] : inv * p.Rot[i];
            }
        }
    }
}
