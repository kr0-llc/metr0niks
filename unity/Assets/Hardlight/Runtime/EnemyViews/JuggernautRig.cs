using UnityEngine;

namespace Hardlight.Runtime
{
    // The Juggernaut's six Tripo parts (ASSET-048 v2, art/hardlight/meshes/juggernaut) seated by juggernaut.rig.json: every limb pivots at
    // its ball centre, and the A-pose (scale, ball position and rotation in torso units, torso height 1) is copied here from the rig file.
    // The rig's numbers are in glTF's scene frame (right-handed, +Y up, front +Z); glTFast flips X, so a point (x, y, z) reads (-x, y, z)
    // here and a rotation (x, y, z, w) reads (x, -y, -z, w). Each mesh hangs under a node turned and scaled exactly like the GLB's two
    // scene nodes (TripoKit.Yaw and NodeScale), so the mesh lands in the frame the rig was measured in.
    // Chain (the parent nearer the body): torso -> super upper arm -> super forearm; torso -> small arm; torso -> thigh -> shin (x2, the
    // left side mirrored). View only: BossView poses the pivots from the sim's Enemy.
    public sealed class JuggernautBody
    {
        public enum Part { Torso, SuperUpperArm, SuperForearm, SmallArm, ThighR, ShinR, ThighL, ShinL }
        public const int PartCount = 8;

        static Vector3 G(float x, float y, float z) => new Vector3(-x, y, z);
        static Quaternion Q(float x, float y, float z, float w) => new Quaternion(x, -y, -z, w);

        // per part: its mesh, the GLB mesh node's uniform scale, the ball centre (scene frame), the A-pose (scale, ball_at, rotation), mirror
        public struct Seat { public TripoPart Mesh; public float Node; public Vector3 Ball; public float Scale; public Vector3 At; public Quaternion Rot; public bool Mirror; public Part Parent; }

        // the GLB mesh node's scale (its matrix is a uniform scale times a small yaw); the yaw is TripoKit.Yaw
        public static float NodeScale(TripoPart p)
        {
            switch (p)
            {
                case TripoPart.JugTorso: return 1.00049f;
                case TripoPart.JugUpperArm: return 0.30015f;
                case TripoPart.JugForearm: return 0.37350f;
                case TripoPart.JugSmallArm: return 0.50024f;
                case TripoPart.JugThigh: return 0.20010f;
                case TripoPart.JugShin: return 0.50024f;
                case TripoPart.TickHull: return 0.50024f;
                case TripoPart.TickLeg: return 0.25012f;
                default: return 1f;
            }
        }

        public static readonly Seat[] Seats =
        {
            new Seat { Mesh = TripoPart.JugTorso, Node = NodeScale(TripoPart.JugTorso), Ball = Vector3.zero, Scale = 1f, At = Vector3.zero, Rot = Quaternion.identity, Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugUpperArm, Node = NodeScale(TripoPart.JugUpperArm), Ball = G(0.0824f, 0.1048f, 0.0494f),
                Scale = 1.8247f, At = G(-0.1268f, 0.1043f, -0.0966f), Rot = Q(0.2978f, 0.4167f, -0.1516f, 0.8454f), Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugForearm, Node = NodeScale(TripoPart.JugForearm), Ball = G(0.0351f, 0.117f, -0.1877f),
                Scale = 1.3442f, At = G(-0.3538f, -0.1897f, -0.0873f), Rot = Q(0.4217f, 0.4135f, -0.2091f, 0.7794f), Parent = Part.SuperUpperArm },
            new Seat { Mesh = TripoPart.JugSmallArm, Node = NodeScale(TripoPart.JugSmallArm), Ball = G(-0.0561f, 0.1813f, 0.0124f),
                Scale = 1.5557f, At = G(0.3412f, 0.1333f, -0.0099f), Rot = Q(0.1173f, -0.4732f, -0.0146f, 0.873f), Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugThigh, Node = NodeScale(TripoPart.JugThigh), Ball = G(0.0231f, 0.0769f, -0.0483f),
                Scale = 1.8224f, At = G(-0.1448f, -0.438f, 0.0037f), Rot = Q(0.2129f, 0.0645f, 0.1087f, 0.9689f), Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugShin, Node = NodeScale(TripoPart.JugShin), Ball = G(0.0436f, 0.1375f, -0.0894f),
                Scale = 0.929f, At = G(-0.1359f, -0.7044f, 0.0104f), Rot = Q(0f, 0.2249f, 0f, 0.9744f), Parent = Part.ThighR },
            new Seat { Mesh = TripoPart.JugThigh, Node = NodeScale(TripoPart.JugThigh), Ball = G(0.0231f, 0.0769f, -0.0483f),
                Scale = 1.8224f, At = G(0.1499f, -0.4385f, -0.0058f), Rot = Q(0.2129f, -0.0645f, -0.1087f, 0.9689f), Mirror = true, Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugShin, Node = NodeScale(TripoPart.JugShin), Ball = G(0.0436f, 0.1375f, -0.0894f),
                Scale = 0.929f, At = G(0.141f, -0.7049f, 0.0009f), Rot = Q(0f, -0.2249f, 0f, 0.9744f), Mirror = true, Parent = Part.ThighL },
        };

        // measured sockets (scene frame of the part that has the cup) and the fist, for the tests and the slam line
        public static readonly Vector3 UpperArmElbowSeat = G(0.0042f, -0.0812f, 0.0769f), ThighKneeSeat = G(-0.0073f, -0.0519f, 0.0141f);
        public static readonly Vector3 ForearmTip = G(-0.0312f, -0.1187f, 0.1855f);
        // the hip centre: the body pivot (lean and bob turn the torso and arms about it; the legs hang from the root)
        public static readonly Vector3 HipCentre = new Vector3(0f, -0.438f, 0f);

        public Transform Root, Body;
        public readonly Transform[] Pivots = new Transform[PartCount];
        public readonly Quaternion[] Rest = new Quaternion[PartCount];
        public readonly Renderer[] Renderers = new Renderer[PartCount];
        public float Height;          // torso units, foot sole to the top of the head, in the A-pose

        public Transform this[Part p] => Pivots[(int)p];

        // A torso-frame pose (position, rotation) as a pivot under parent, whose torso-frame pose is known.
        static Transform Pivot(Transform parent, string name, Vector3 parentAt, Quaternion parentRot, Vector3 at, Quaternion rot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            var inv = Quaternion.Inverse(parentRot);
            t.localPosition = inv * (at - parentAt);
            t.localRotation = inv * rot;
            return t;
        }

        /// Builds the body under parent, scaled so it stands height tall with its soles at parent's origin. Null if a part is missing.
        public static JuggernautBody Build(Transform parent, float height, System.Func<TripoAsset, Material> material)
        {
            for (int i = 0; i < PartCount; i++) if (TripoKit.Get(Seats[i].Mesh) == null) return null;
            var b = new JuggernautBody();
            b.Root = new GameObject("juggernaut").transform;
            b.Root.SetParent(parent, false);
            b.Body = Pivot(b.Root, "body", Vector3.zero, Quaternion.identity, HipCentre, Quaternion.identity);
            var mats = new Material[System.Enum.GetValues(typeof(TripoPart)).Length];
            for (int i = 0; i < PartCount; i++)
            {
                var s = Seats[i];
                Transform pivot;
                if (i == (int)Part.Torso) pivot = Pivot(b.Body, "torso", HipCentre, Quaternion.identity, Vector3.zero, Quaternion.identity);
                else
                {
                    var ps = Seats[(int)s.Parent];
                    // legs hang from the root (the body leans without them); arms ride the body
                    bool thigh = i == (int)Part.ThighR || i == (int)Part.ThighL;
                    var host = thigh ? b.Root : s.Parent == Part.Torso ? b.Body : b.Pivots[(int)s.Parent];
                    Vector3 hostAt = host == b.Root ? Vector3.zero : host == b.Body ? HipCentre : ps.At;
                    Quaternion hostRot = host == b.Root || host == b.Body ? Quaternion.identity : ps.Rot;
                    pivot = Pivot(host, ((Part)i).ToString(), hostAt, hostRot, s.At, s.Rot);
                }
                b.Pivots[i] = pivot; b.Rest[i] = pivot.localRotation;
                // holder: scene frame -> pivot frame (p - ball) * scale, mirrored in X for the left leg; node: the GLB's own nodes
                var holder = new GameObject("seat").transform;
                holder.SetParent(pivot, false);
                var sc = new Vector3(s.Mirror ? -s.Scale : s.Scale, s.Scale, s.Scale);
                holder.localScale = sc;
                holder.localPosition = -Vector3.Scale(sc, s.Ball);
                var a = TripoKit.Get(s.Mesh);
                var node = new GameObject("tripo " + a.Name).transform;
                node.SetParent(holder, false);
                node.localRotation = Quaternion.Euler(0, TripoKit.Yaw[(int)s.Mesh], 0);
                node.localScale = Vector3.one * s.Node;
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
                var mr = node.gameObject.AddComponent<MeshRenderer>();
                ref var m = ref mats[(int)s.Mesh];
                if (m == null) m = material(a);
                mr.sharedMaterial = m;
                mr.renderingLayerMask |= Feel.HlLook.ActorLayer | Feel.HlLook.EnemyLayer;
                b.Renderers[i] = mr;
            }
            // stand it on its soles and scale it to the sim's height
            float lo = float.MaxValue, hi = float.MinValue;
            var toRoot = b.Root.worldToLocalMatrix;
            foreach (var r in b.Renderers)
            {
                var mb = r.GetComponent<MeshFilter>().sharedMesh.bounds; var m = toRoot * r.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    float y = m.MultiplyPoint3x4(c).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
            }
            b.Height = hi - lo;
            float scale = height / b.Height;
            b.Root.localScale = Vector3.one * scale;
            b.Root.localPosition = new Vector3(0, -lo * scale, 0);
            return b;
        }

        /// The fist in world space (the slam line starts here).
        public Vector3 Fist()
        {
            var s = Seats[(int)Part.SuperForearm];
            return Pivots[(int)Part.SuperForearm].TransformPoint(s.Scale * (ForearmTip - s.Ball));
        }

        /// Sets a pivot to its A-pose turned by delta (degrees, about the parent's axes at the ball).
        public void Turn(Part p, Vector3 delta) => Pivots[(int)p].localRotation = Quaternion.Euler(delta) * Rest[(int)p];
    }
}
