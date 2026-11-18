using System;
using System.IO;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Warden W2 (tech-artist): the canon parts (ASSET-068) build into the rig, the baked rig numbers match warden.rig.json, and the crab gait
    // (WardenGait) keeps every joint seated, plants its feet, keeps three feet down at the walk, never makes a NaN and is a pure function of its input.
    public class HardlightWardenViewTests
    {
        static WardenRest R => WardenRest.Standard;
        const float Walk = 1.5f;   // GDD-D133's walk (proposed)

        // ---- the rig numbers against the json in art/
        [Serializable] class Inst { public string name, mesh, parent; public bool mirror_x; public float scale; public float[] rotation, position; }
        [Serializable] class JointJ { public string joint, parent, child; public float ball_r, cup_r; public float[] at; }
        [Serializable] class Stance { public float ground_y, height_ground_to_stacks; }
        [Serializable] class Sock { public float[] position; }
        [Serializable] class Sockets { public Sock rider_platform_r, rider_platform_l; }
        [Serializable] class HullJ { public string mesh; public Sockets sockets; }
        [Serializable] class Tip { public float[] tip; }
        [Serializable] class PartsJ { public Tip lower_leg, pincer; }
        [Serializable] class RigJ { public Stance stance; public HullJ hull; public PartsJ parts; public Inst[] instances; public JointJ[] joints; }

        static RigJ Json()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../art/hardlight/meshes/warden/warden.rig.json"));
            Assert.That(File.Exists(path), Is.True, path);
            string text = File.ReadAllText(path).Replace("\"lower-leg\"", "\"lower_leg\"");
            return JsonUtility.FromJson<RigJ>(text);
        }

        static void Near(Vector3 got, float[] gltf, string what, float eps = 1e-5f)
        {
            Assert.That(got.x, Is.EqualTo(-gltf[0]).Within(eps), what + " x (glTF x is flipped)");
            Assert.That(got.y, Is.EqualTo(gltf[1]).Within(eps), what + " y");
            Assert.That(got.z, Is.EqualTo(gltf[2]).Within(eps), what + " z");
        }

        [Test]
        public void RigConstants_MatchTheRigJson()
        {
            var j = Json();
            Assert.That(WardenRigData.GroundY, Is.EqualTo(j.stance.ground_y).Within(1e-6f));
            Assert.That(WardenRigData.HeightGroundToStacks, Is.EqualTo(j.stance.height_ground_to_stacks).Within(1e-6f));
            Assert.That(j.instances.Length, Is.EqualTo(WardenRigData.PartCount - 1));
            for (int i = 0; i < j.instances.Length; i++)
            {
                var a = j.instances[i]; var p = WardenRigData.Parts[i + 1];
                Assert.That(p.Name, Is.EqualTo(a.name)); Assert.That(p.Glb + ".glb", Is.EqualTo(a.mesh), a.name);
                Assert.That(WardenRigData.Parts[p.Parent].Name, Is.EqualTo(a.parent), a.name);
                Assert.That(p.Mirror, Is.EqualTo(a.mirror_x), a.name); Assert.That(p.Scale, Is.EqualTo(a.scale).Within(1e-6f), a.name);
                Near(p.Pos, a.position, a.name + " position");
                var q = WardenRigData.Quat(a.rotation[0], a.rotation[1], a.rotation[2], a.rotation[3]);
                Assert.That(Mathf.Abs(new Vector4(a.rotation[0], a.rotation[1], a.rotation[2], a.rotation[3]).magnitude - 1f), Is.LessThan(2e-4f), a.name + " a unit rotation in the json");
                Assert.That(Quaternion.Angle(p.Rot, q), Is.LessThan(0.01f), a.name + " rotation");
            }
            Assert.That(j.joints.Length, Is.EqualTo(WardenRigData.Joints.Length));
            for (int i = 0; i < j.joints.Length; i++)
            {
                var a = j.joints[i]; var b = WardenRigData.Joints[i];
                Assert.That(b.Name, Is.EqualTo(a.joint)); Assert.That(b.Parent, Is.EqualTo(a.parent)); Assert.That(b.Child, Is.EqualTo(a.child));
                Assert.That(b.BallR, Is.EqualTo(a.ball_r).Within(1e-6f)); Assert.That(b.CupR, Is.EqualTo(a.cup_r).Within(1e-6f));
                Near(b.At, a.at, a.joint + " at");
            }
            Assert.That(j.hull.mesh, Is.EqualTo(WardenRigData.Parts[0].Glb + ".glb"));
            Near(WardenRigData.RiderPlatformR, j.hull.sockets.rider_platform_r.position, "rider_platform_r");
            Near(WardenRigData.RiderPlatformL, j.hull.sockets.rider_platform_l.position, "rider_platform_l");
            for (int k = 0; k < 3; k++)
            {
                Assert.That(WardenRigData.LowerLegTipGltf[k], Is.EqualTo(j.parts.lower_leg.tip[k]).Within(1e-6f), "lower-leg tip");
                Assert.That(WardenRigData.PincerTipGltf[k], Is.EqualTo(j.parts.pincer.tip[k]).Within(1e-6f), "pincer tip");
            }
        }

        // ---- the built rig
        static WardenRig Build(out GameObject host)
        {
            Assert.That(WardenRig.Ready, Is.True, "the Warden GLBs are not in HlMeshRefs: run Hardlight > Build > Rebuild Mesh Refs");
            host = new GameObject("warden test");
            var rig = WardenRig.Build(host.transform, a => new Material(Shader.Find("Hidden/InternalErrorShader")));
            Assert.That(rig, Is.Not.Null);
            return rig;
        }

        [Test]
        public void Rig_BuildsAllSeventeenParts_StandsOnTheGround_22mTall()
        {
            var rig = Build(out var host);
            try
            {
                Assert.That(rig.Count, Is.EqualTo(17));
                for (int i = 0; i < WardenRigData.PartCount; i++)
                {
                    Assert.That(rig.Pivots[i], Is.Not.Null, WardenRigData.Parts[i].Name);
                    Assert.That(rig.Pivots[i].name, Is.EqualTo(WardenRigData.Parts[i].Name));
                    Assert.That(rig.Renderers[i].GetComponent<MeshFilter>().sharedMesh, Is.Not.Null, WardenRigData.Parts[i].Name);
                }
                Assert.That(rig.RiderL, Is.Not.Null); Assert.That(rig.RiderR, Is.Not.Null);
                Assert.That(rig.RiderL.parent, Is.EqualTo(rig.Pivots[WardenRigData.Hull]));
                // glTFast flips X on import: the upper leg runs along glTF -X (ball at 0, knee at -0.2), so +X in Unity
                HlMeshRefs.TryGet("warden-upper-leg", out var ul, out _);
                Assert.That(ul.bounds.max.x, Is.EqualTo(0.2014f).Within(0.002f), "the importer's X flip, which every rig number assumes");
                // stack top about 22 m over the ground, nothing under it
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var r in rig.Renderers) { lo = Mathf.Min(lo, r.bounds.min.y); hi = Mathf.Max(hi, r.bounds.max.y); }
                Assert.That(hi, Is.EqualTo(22f).Within(0.5f), "ground to stack top");
                Assert.That(lo, Is.GreaterThan(-0.6f), "nothing far under the ground at rest");
                // the transforms carry the pose: each pivot where the pose says, the foot tips on the ground, left and right mirror each other
                var pose = new WardenPose(); WardenGait.RestPose(R, pose);
                for (int i = 0; i < WardenRigData.PartCount; i++)
                    Assert.That((rig.Pivots[i].position - pose.ToRoot(pose.Pos[i])).magnitude, Is.LessThan(1e-3f), WardenRigData.Parts[i].Name);
                for (int l = 0; l < 4; l++)
                {
                    var seat = rig.Pivots[WardenRigData.LegLower[l]].GetChild(0);
                    var t = WardenRigData.LowerLegTipGltf;
                    var tip = seat.TransformPoint(new Vector3(-t.x, t.y, t.z));
                    Assert.That(tip.y, Is.EqualTo(0f).Within(0.25f), "leg " + l + " tip on the ground");
                }
                for (int i = 1; i <= 8; i++)
                {
                    var a = rig.Renderers[i].bounds; var b = rig.Renderers[i + 8].bounds;
                    Assert.That(a.center.x, Is.EqualTo(-b.center.x).Within(0.05f), WardenRigData.Parts[i].Name + " mirrors " + WardenRigData.Parts[i + 8].Name);
                    Assert.That(a.size.x, Is.EqualTo(b.size.x).Within(0.05f), WardenRigData.Parts[i].Name + " width"); Assert.That(a.center.y, Is.EqualTo(b.center.y).Within(0.05f), WardenRigData.Parts[i].Name + " height");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        // ---- the gait
        struct Walker { public Vector3 Pos; public float Heading; }
        // a steady walk at v (body frame) and w (rad/s) from the origin: the root's place and heading at time t (exact for a constant twist)
        static Walker At(Vector2 v, float w, float t)
        {
            float h = w * t;
            Vector2 d;
            if (Mathf.Abs(w) < 1e-6f) d = v * t;
            else
            {
                float C = Mathf.Sin(h) / w, S = (1f - Mathf.Cos(h)) / w;   // the integral of the heading's rotation applied to v
                d = new Vector2(v.x * C + v.y * S, -v.x * S + v.y * C);
            }
            return new Walker { Pos = new Vector3(d.x, 0f, d.y), Heading = h };
        }
        static Vector3 World(Walker w, Vector3 root) => w.Pos + Quaternion.Euler(0f, w.Heading * Mathf.Rad2Deg, 0f) * root;
        static WardenGaitInput Steady(Vector2 v, float w, float t) => new WardenGaitInput { Velocity = v, TurnRate = w, Travel = WardenGait.TravelRate(v, w) * t, Time = t };

        static readonly (string, Vector2, float)[] Moves =
        {
            ("walk", new Vector2(0f, Walk), 0f), ("arc", new Vector2(0f, Walk), Walk / 20f), ("turn in place", Vector2.zero, 25f * Mathf.Deg2Rad),
            ("crab sideways", new Vector2(Walk, 0f), 0f), ("back up", new Vector2(0f, -Walk), 0f),
        };

        [Test]
        public void PlantedFeet_SlipUnderTenCentimetres_AndThreeFeetAreDownAtTheWalk()
        {
            const float dt = 1f / 30f;
            foreach (var (name, v, w) in Moves)
            {
                float cycleT = WardenGait.Stride / WardenGait.TravelRate(v, w);
                int n = Mathf.CeilToInt(2f * cycleT / dt);
                var plant = new Vector3[4]; var down = new bool[4]; float worst = 0f, reach = 0f;
                var pose = new WardenPose();
                for (int i = 0; i < n; i++)
                {
                    float t = 0.0123f + i * dt;
                    WardenGait.Evaluate(Steady(v, w, t), R, pose);
                    var at = At(v, w, t);
                    int stance = 0;
                    for (int l = 0; l < 4; l++)
                    {
                        if (!pose.Stance[l]) { down[l] = false; continue; }
                        stance++;
                        var p = World(at, pose.Tip[l]);
                        if (!down[l]) { plant[l] = p; down[l] = true; }
                        worst = Mathf.Max(worst, (p - plant[l]).magnitude);
                        reach = Mathf.Max(reach, (pose.Tip[l] - pose.Target[l]).magnitude);
                        Assert.That(pose.Tip[l].y, Is.EqualTo(0f).Within(0.05f), $"{name}: leg {l} planted on the ground at {t:0.00} s");
                    }
                    Assert.That(stance, Is.EqualTo(3), $"{name}: three feet down at {t:0.00} s");
                }
                Assert.That(worst, Is.LessThan(0.1f), name + ": planted foot slip (m)");
                Assert.That(reach, Is.LessThan(0.02f), name + ": every planted target is in reach");
            }
        }

        [Test]
        public void Joints_StaySeated_ThroughACycleAndEveryPose()
        {
            var pose = new WardenPose(); int checks = 0;
            void Check(string what)
            {
                foreach (var jt in WardenRigData.Joints)
                    for (int side = 0; side < 2; side++)
                    {
                        string Sd(string s) => side == 0 || s == "hull" ? s : s.Substring(0, s.Length - 1) + "l";
                        int par = WardenRigData.IndexOf(Sd(jt.Parent)), ch = WardenRigData.IndexOf(Sd(jt.Child));
                        Assert.That(par, Is.GreaterThanOrEqualTo(0)); Assert.That(ch, Is.GreaterThanOrEqualTo(0));
                        var at = jt.At * R.Mpu; if (side == 1) at.x = -at.x;
                        var seatLocal = Quaternion.Inverse(R.Rot[par]) * (at - R.Pos[par]);
                        var seat = pose.Pos[par] + pose.Rot[par] * seatLocal;
                        Assert.That((seat - pose.Pos[ch]).magnitude, Is.LessThanOrEqualTo(jt.CupR * R.Mpu), $"{what}: {jt.Name} {Sd(jt.Child)} left its cup");
                        checks++;
                    }
            }
            for (int i = 0; i < 48; i++)
            {
                float t = i * 0.25f;
                foreach (var (name, v, w) in Moves) { WardenGait.Evaluate(Steady(v, w, t), R, pose); Check(name + " " + t); }
            }
            foreach (var g in PoseInputs()) { WardenGait.Evaluate(g, R, pose); Check("pose"); }
            Assert.That(checks, Is.GreaterThan(1000));
        }

        static System.Collections.Generic.IEnumerable<WardenGaitInput> PoseInputs()
        {
            float[] ws = { 0f, 0.5f, 1f };
            foreach (var open in ws) foreach (var strike in ws) foreach (var stomp in ws) foreach (var fall in ws)
                foreach (var speed in new[] { 0f, Walk, 6f })
                    yield return new WardenGaitInput { ClawOpen = open, ClawStrike = strike, Stomp = stomp, Collapse = fall, Velocity = new Vector2(0f, speed), TurnRate = speed > 3f ? 0.4f : 0f, Travel = 3.7f * speed, Time = 1.3f };
        }

        static bool Finite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
        static bool Finite(Quaternion q) => !(float.IsNaN(q.x) || float.IsNaN(q.y) || float.IsNaN(q.z) || float.IsNaN(q.w)) && Mathf.Abs(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w - 1f) < 1e-3f;

        [Test]
        public void NoPose_MakesANaN()
        {
            var pose = new WardenPose();
            var inputs = new System.Collections.Generic.List<WardenGaitInput>(PoseInputs())
            {
                default, new WardenGaitInput { Travel = 1e6f, Velocity = new Vector2(0f, Walk) }, new WardenGaitInput { Travel = float.NaN, Velocity = new Vector2(0f, Walk) },
                new WardenGaitInput { Velocity = new Vector2(1e-7f, 0f), Travel = 2f }, new WardenGaitInput { TurnRate = -3f, Travel = 11f }, new WardenGaitInput { ClawOpen = 5f, Stomp = -2f, Collapse = 9f },
            };
            foreach (var g in inputs)
            {
                WardenGait.Evaluate(g, R, pose);
                Assert.That(Finite(pose.HullPos) && Finite(pose.HullRot), Is.True, "hull");
                for (int i = 0; i < WardenRigData.PartCount; i++) Assert.That(Finite(pose.Pos[i]) && Finite(pose.Rot[i]), Is.True, WardenRigData.Parts[i].Name);
                for (int l = 0; l < 4; l++) Assert.That(Finite(pose.Tip[l]), Is.True, "tip " + l);
            }
        }

        [Test]
        public void Gait_IsPureOfItsInput()
        {
            var g = new WardenGaitInput { Travel = 17.3f, Velocity = new Vector2(0.4f, Walk), TurnRate = 0.2f, Time = 4.2f, ClawOpen = 0.6f, Stomp = 0.3f };
            var a = WardenGait.Evaluate(g);
            // other inputs in between change nothing
            var scratch = new WardenPose();
            foreach (var h in PoseInputs()) WardenGait.Evaluate(h, R, scratch);
            WardenGait.Evaluate(g, R, scratch);
            Assert.That(scratch.HullPos, Is.EqualTo(a.HullPos)); Assert.That(scratch.HullRot, Is.EqualTo(a.HullRot));
            for (int i = 0; i < WardenRigData.PartCount; i++) { Assert.That(scratch.Pos[i], Is.EqualTo(a.Pos[i])); Assert.That(scratch.Rot[i], Is.EqualTo(a.Rot[i])); }
            for (int l = 0; l < 4; l++) { Assert.That(scratch.Tip[l], Is.EqualTo(a.Tip[l])); Assert.That(scratch.Stance[l], Is.EqualTo(a.Stance[l])); }
        }

        [Test]
        public void Collapse_DropsTheHullToItsBelly_FeetOnTheGround()
        {
            float prev = float.MaxValue;
            for (int i = 0; i <= 10; i++)
            {
                var p = WardenGait.Evaluate(new WardenGaitInput { Collapse = i / 10f, Velocity = new Vector2(0f, Walk), Travel = 5f });
                Assert.That(p.HullPos.y, Is.LessThan(prev + 1e-4f), "the hull only goes down");
                prev = p.HullPos.y;
                for (int l = 0; l < 4; l++) Assert.That(p.Tip[l].y, Is.LessThan(i == 10 ? 0.3f : 2f));
            }
            Assert.That(prev, Is.EqualTo(WardenGait.CollapseBaseY).Within(1e-3f), "the belly on the floor at full collapse");
            var rest = WardenGait.Evaluate(default);
            Assert.That(rest.HullPos.y, Is.EqualTo(R.HullY).Within(0.1f), "at rest the hull stands at the rig's height (belly about 8.6 m up)");
        }
    }
}
