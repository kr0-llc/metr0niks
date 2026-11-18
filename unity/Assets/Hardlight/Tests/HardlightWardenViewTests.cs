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
        // the host and the per-GLB materials the build made
        static void Destroy(GameObject host)
        {
            var done = new System.Collections.Generic.HashSet<Material>();
            foreach (var r in host.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial != null && done.Add(r.sharedMaterial)) UnityEngine.Object.DestroyImmediate(r.sharedMaterial);
            UnityEngine.Object.DestroyImmediate(host);
        }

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
            finally { Destroy(host); }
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

        const float SeatTol = 0.02f;   // metres: a seated ball moves less than this off its cup seat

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
                        Assert.That((seat - pose.Pos[ch]).magnitude, Is.LessThanOrEqualTo(SeatTol), $"{what}: {jt.Name} {Sd(jt.Child)} left its cup");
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
                new WardenGaitInput { Velocity = new Vector2(float.NaN, 1f), TurnRate = float.NaN, Travel = 3f, Time = float.NaN },
                new WardenGaitInput { Broken = new Vector4(float.NaN, 1f, 0.5f, 0f), Ground = new Vector4(float.NaN, 2f, -1f, float.PositiveInfinity), Heading = float.NaN, Velocity = new Vector2(0f, Walk), Travel = 7f },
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
    
        // ---- round 1 (reviewer): the caller-held feet across transitions, two rigs agree, reach in the poses, the claws clear the hull, cones, broken legs, ground

        delegate void Schedule(float t, out Vector2 v, out float w);
        const int Hz = 600;   // the track's fine step: every frame rate below is a whole number of these
        sealed class Track { public Vector3[] P; public float[] H, Trav; public Vector2[] V; public float[] W; public int N; }

        // the sim's side, at a fine fixed step: position, heading, travel (distance walked + TurnRadius x |heading turned|) and velocities
        static Track Integrate(Schedule f, float seconds)
        {
            int n = Mathf.CeilToInt(seconds * Hz) + 1; float dt = 1f / Hz;
            var k = new Track { P = new Vector3[n], H = new float[n], Trav = new float[n], V = new Vector2[n], W = new float[n], N = n };
            Vector3 p = Vector3.zero; float h = 0f, trav = 0f;
            for (int i = 0; i < n; i++)
            {
                f(i * dt, out var v, out var w);
                k.P[i] = p; k.H[i] = h; k.Trav[i] = trav; k.V[i] = v; k.W[i] = w;
                p += Quaternion.AngleAxis(h * Mathf.Rad2Deg, Vector3.up) * new Vector3(v.x, 0f, v.y) * dt;
                h += w * dt; trav += WardenGait.TravelRate(v, w) * dt;
            }
            return k;
        }
        static WardenGaitInput At(Track k, int i) => new WardenGaitInput { Travel = k.Trav[i], Position = k.P[i], Heading = k.H[i], Velocity = k.V[i], TurnRate = k.W[i], Time = i / (float)Hz };
        static Vector3 WorldOf(Track k, int i, Vector3 root) => k.P[i] + Quaternion.AngleAxis(k.H[i] * Mathf.Rad2Deg, Vector3.up) * root;

        // plays the track at a frame rate (every sub fine steps) with a WardenFeet; returns the worst slip of a foot while it is down
        static float Slip(Track k, int sub, out float worstReach)
        {
            var feet = new WardenFeet(); var pose = new WardenPose();
            var plant = new Vector3[4]; var down = new bool[4]; float worst = 0f; worstReach = 0f;
            for (int i = 0; i < k.N; i += sub)
            {
                WardenGait.Evaluate(At(k, i), R, feet, pose);
                for (int l = 0; l < 4; l++)
                {
                    if (!pose.Stance[l]) { down[l] = false; continue; }
                    var p = WorldOf(k, i, pose.Tip[l]);
                    if (!down[l]) { plant[l] = p; down[l] = true; }
                    worst = Mathf.Max(worst, (p - plant[l]).magnitude);
                    worstReach = Mathf.Max(worstReach, (pose.Tip[l] - pose.Target[l]).magnitude);
                }
            }
            return worst;
        }

        static float Ramp(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static readonly (string, Schedule)[] Transitions =
        {
            ("stop and start over 0.5 s", (float t, out Vector2 v, out float w) => { w = 0f; v = new Vector2(0f, Walk * (1f - Ramp(t, 6f, 6.5f) + Ramp(t, 9.5f, 10f))); }),
            ("stop and start over 1 s", (float t, out Vector2 v, out float w) => { w = 0f; v = new Vector2(0f, Walk * (1f - Ramp(t, 6.3f, 7.3f) + Ramp(t, 10f, 11f))); }),
            ("walk to turn in place", (float t, out Vector2 v, out float w) => { float a = Ramp(t, 6f, 6.5f); v = new Vector2(0f, Walk * (1f - a)); w = 25f * Mathf.Deg2Rad * a; }),
            ("walk to crab", (float t, out Vector2 v, out float w) => { float a = Ramp(t, 6f, 6.5f) * Mathf.PI * 0.5f; v = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Walk; w = 0f; }),
            ("walk to back up", (float t, out Vector2 v, out float w) => { w = 0f; v = new Vector2(0f, Walk * (1f - 2f * Ramp(t, 6f, 7f))); }),
            ("walk, stop, turn, crab", (float t, out Vector2 v, out float w) =>
                { float stop = Ramp(t, 4f, 4.5f), turn = Ramp(t, 6f, 6.5f) * (1f - Ramp(t, 10f, 10.5f)), crab = Ramp(t, 10f, 10.5f);
                  v = new Vector2(Walk * crab, Walk * (1f - stop)); w = 25f * Mathf.Deg2Rad * turn; }),
        };

        [Test]
        public void PlantedFeet_HoldAcrossStopsStartsAndModeSwitches()
        {
            foreach (var (name, f) in Transitions)
            {
                var k = Integrate(f, 16f);
                float slip = Slip(k, Hz / 30, out float reach);
                Assert.That(slip, Is.LessThan(0.1f), name + ": planted foot slip (m)");
                Assert.That(reach, Is.LessThan(0.05f), name + ": a planted foot out of reach (m)");
            }
        }

        [Test]
        public void TwoRigs_AtDifferentFrameRates_AgreeAtTheSameInput()
        {
            var k = Integrate(Transitions[5].Item2, 14f);
            var fa = new WardenFeet(); var fb = new WardenFeet(); var pa = new WardenPose(); var pb = new WardenPose();
            int sa = Hz / 60, sb = Hz / 25, every = 120;   // 60 and 25 fps meet every 0.2 s
            float worst = 0f; int checks = 0;
            for (int i = 0; i < k.N; i++)
            {
                if (i % sa == 0) WardenGait.Evaluate(At(k, i), R, fa, pa);
                if (i % sb == 0) WardenGait.Evaluate(At(k, i), R, fb, pb);
                if (i % every != 0) continue;
                Assert.That((pa.HullPos - pb.HullPos).magnitude, Is.LessThan(1e-4f));
                for (int l = 0; l < 4; l++) { worst = Mathf.Max(worst, (pa.Tip[l] - pb.Tip[l]).magnitude); }
                checks++;
            }
            Assert.That(checks, Is.GreaterThan(50));
            Assert.That(worst, Is.LessThan(0.05f), "60 fps and 25 fps feet (m)");
            // and the same on two built rigs: every pivot where the other's is
            var ra = Build(out var ha); var rb = Build(out var hb);
            try
            {
                ra.Apply(pa); rb.Apply(pb);
                for (int i = 0; i < WardenRigData.PartCount; i++)
                    Assert.That((ra.Pivots[i].position - rb.Pivots[i].position).magnitude, Is.LessThan(0.05f), WardenRigData.Parts[i].Name);
            }
            finally { Destroy(ha); Destroy(hb); }
        }

        [Test]
        public void StompAndCollapse_FeetReachTheirTargets()
        {
            foreach (var g in new[] { new WardenGaitInput { Stomp = 1f }, new WardenGaitInput { Collapse = 1f }, new WardenGaitInput { Stomp = 1f, Velocity = new Vector2(0f, Walk), Travel = 2f },
                                      new WardenGaitInput { Collapse = 1f, Velocity = new Vector2(0f, Walk), Travel = 4f }, new WardenGaitInput { Stomp = 0.5f }, new WardenGaitInput { Collapse = 0.5f } })
            {
                var p = WardenGait.Evaluate(g);
                for (int l = 0; l < 4; l++) Assert.That((p.Tip[l] - p.Target[l]).magnitude, Is.LessThan(0.05f), $"stomp {g.Stomp} collapse {g.Collapse}: leg {l} short of its target");
            }
        }

        [Test]
        public void Claws_NeverSwingIntoTheHull()
        {
            float W = R.Mpu; var pose = new WardenPose(); int checks = 0;
            bool InHull(Vector3 q) => Mathf.Abs(q.x) < 0.5f * W && q.y > 0f && q.y < 0.5094f * W && Mathf.Abs(q.z) < 0.2841f * W;   // the hull mesh's bounds (hull frame)
            foreach (var g in PoseInputs())
                foreach (var tm in new[] { 0f, 2.2f, 4.5f })
                {
                    var gi = g; gi.Time = tm; WardenGait.Evaluate(gi, R, pose);
                    for (int c = 0; c < 2; c++)
                    {
                        Assert.That(InHull(pose.Pos[WardenRigData.PalmOf[c]]), Is.False, $"palm {c} in the hull (open {g.ClawOpen} strike {g.ClawStrike} stomp {g.Stomp} collapse {g.Collapse})");
                        for (int s = 0; s < 2; s++)
                        {
                            int pi = WardenRigData.PincersOf[c, s];
                            var tip = pose.Pos[pi] + pose.Rot[pi] * (WardenRigData.Local(pi, WardenRigData.PincerTipGltf) * W);
                            Assert.That(InHull(pose.Pos[pi]) || InHull(tip), Is.False, $"pincer {pi} in the hull (open {g.ClawOpen} strike {g.ClawStrike} stomp {g.Stomp} collapse {g.Collapse})");
                            checks++;
                        }
                    }
                }
            Assert.That(checks, Is.GreaterThan(1000));
        }

        // The hip: the upper leg stays in a cone about its hull cup's outward axis (rig.json hull.cups), so the strut never swings up into the hull.
        public const float HipConeDeg = 100f;   // measured worst 96.8 (a foot planted in the walk, then backing up); rest 37. The strut swings along the hull side, not into it. A regression envelope: the clip test below is the real check
        static readonly Vector3 CupFront = new Vector3(0.2957f, -0.6502f, 0.6999f), CupRear = new Vector3(0.3123f, -0.6924f, -0.6504f);   // glTF, the +X (rig "_r") side

        [Test]
        public void UpperLegs_StayInTheirHipCupCones()
        {
            var pose = new WardenPose(); float worst = 0f, elev = -90f; (float, string) worstBy = (0f, ""); string elevBy = "";
            void Check(string what)
            {
                for (int l = 0; l < 4; l++)
                {
                    var c = (WardenGait.SideZ(l) > 0f ? CupFront : CupRear).normalized;
                    var cup = new Vector3(WardenGait.SideX(l) * c.x, c.y, c.z);   // the glTF +X cup is Unity -X, the rig "_r" side (SideX -1)
                    var axis = pose.Pos[WardenRigData.LegLower[l]] - pose.Pos[WardenRigData.LegUpper[l]];
                    float a = Vector3.Angle(axis, cup); worst = Mathf.Max(worst, a); float e = Mathf.Asin(axis.normalized.y) * Mathf.Rad2Deg; if (e > elev) { elev = e; elevBy = what; } if (a > worstBy.Item1) worstBy = (a, what);
                    
                }
            }
            WardenGait.RestPose(R, pose); Check("rest");
            for (int i = 0; i < 48; i++) foreach (var (name, v, w) in Moves) { WardenGait.Evaluate(Steady(v, w, i * 0.25f), R, pose); Check(name); }
            foreach (var g in PoseInputs()) { WardenGait.Evaluate(g, R, pose); Check($"pose o{g.ClawOpen} s{g.ClawStrike} st{g.Stomp} c{g.Collapse} v{g.Velocity.y}"); }
            foreach (var (name, f) in Transitions)
            {
                var k = Integrate(f, 16f); var feet = new WardenFeet();
                for (int i = 0; i < k.N; i += Hz / 15) { WardenGait.Evaluate(At(k, i), R, feet, pose); Check(name); }
            }
            Assert.That(worst, Is.LessThan(HipConeDeg), $"the widest strut swing {worst:0.0} degrees off its cup axis at {worstBy.Item2}");
            Assert.That(elev, Is.LessThanOrEqualTo(WardenGait.KneeRiseDeg + 0.1f), $"the strut rose {elev:0.0} degrees at {elevBy}: past the knee ceiling");
            Debug.Log($"WARDEN hip cone: worst {worst:0.0} degrees at {worstBy.Item2}, max elevation {elev:0.0} at {elevBy} (limit {HipConeDeg})");
        }

        // The real check behind the cone: at the highest-strut poses of every gait, transition and pose weight, the upper legs' vertices stay
        // outside the hull mesh (generalised winding number against the hull's triangles; meshes in their Unity frame, mirror applied).
        const float GrazeM = 0.1f;   // metres: a strut may graze the skin, never cut in. Measured worst 0.093 m (after a stop or a switch to back-up; the hull is 26 m wide)

        [Test]
        public void UpperLegs_DoNotCutIntoTheHull_AtTheirHighestPoses()
        {
            Assert.That(HlMeshRefs.TryGet("warden-hull", out var hullMesh, out _), Is.True);
            Assert.That(HlMeshRefs.TryGet("warden-upper-leg", out var legMesh, out _), Is.True);
            var hv = hullMesh.vertices; var ht = hullMesh.triangles;
            var lv = legMesh.vertices;
            var samples = new System.Collections.Generic.List<Vector3>();
            // the ball (r 0.0287, local) sits in the hull's cup by design: seated 1.6 ball radii deep (seat_hip), so only the strut beyond 3 ball radii counts
            for (int i = 0; i < lv.Length; i += Mathf.Max(1, lv.Length / 160)) if (lv[i].magnitude > 0.086f) samples.Add(lv[i]);
            // candidate poses: keep the two highest struts per leg
            var best = new (float, WardenPose)[4, 2]; var tag = new string[4, 2]; string now = "";
            var cone = new (float, WardenPose)[4]; var coneTag = new string[4];
            void Offer(WardenPose p)
            {
                for (int l = 0; l < 4; l++)
                {
                    var axis = p.Pos[WardenRigData.LegLower[l]] - p.Pos[WardenRigData.LegUpper[l]];
                    float e = axis.normalized.y;
                    var cc = (WardenGait.SideZ(l) > 0f ? CupFront : CupRear).normalized; float ca = Vector3.Angle(axis, new Vector3(WardenGait.SideX(l) * cc.x, cc.y, cc.z));
                    if (cone[l].Item2 == null || ca > cone[l].Item1) { var cp = new WardenPose(); Copy(p, cp); cone[l] = (ca, cp); coneTag[l] = now + " (widest cone)"; }
                    int slot = best[l, 0].Item2 == null || e > best[l, 0].Item1 ? 0 : best[l, 1].Item2 == null || e > best[l, 1].Item1 ? 1 : -1;
                    if (slot < 0) continue;
                    var copy = new WardenPose(); Copy(p, copy);
                    if (slot == 0) { best[l, 1] = best[l, 0]; tag[l, 1] = tag[l, 0]; }
                    best[l, slot] = (e, copy); tag[l, slot] = now;
                }
            }
            var pose = new WardenPose();
            now = "rest"; WardenGait.RestPose(R, pose); Offer(pose);
            for (int i = 0; i < 48; i++) foreach (var (name, v, w) in Moves) { now = name; WardenGait.Evaluate(Steady(v, w, i * 0.25f), R, pose); Offer(pose); }
            foreach (var g in PoseInputs()) { now = $"pose st{g.Stomp} c{g.Collapse}"; WardenGait.Evaluate(g, R, pose); Offer(pose); }
            foreach (var (name, f) in Transitions) { now = name; var k = Integrate(f, 16f); var feet = new WardenFeet(); for (int i = 0; i < k.N; i += Hz / 15) { WardenGait.Evaluate(At(k, i), R, feet, pose); Offer(pose); } }
            var restPose = new WardenPose(); WardenGait.RestPose(R, restPose);
            var fails = new System.Collections.Generic.List<string>();
            for (int l = 0; l < 4; l++)
                for (int b = -1; b < 3; b++)
                {
                    var p = b < 0 ? restPose : b == 2 ? cone[l].Item2 : best[l, b].Item2; string why = b < 0 ? "rest" : b == 2 ? coneTag[l] : tag[l, b]; float el = b < 0 || b == 2 ? 0f : best[l, b].Item1; int up = WardenRigData.LegUpper[l]; var part = WardenRigData.Parts[up];
                    int inside = 0; float deep = 0f;
                    foreach (var q in samples)
                    {
                        var m = part.Mirror ? new Vector3(-q.x, q.y, q.z) : q;
                        var hullPt = (p.Pos[up] + p.Rot[up] * (m * part.Scale * R.Mpu)) / R.Mpu;   // hull mesh units
                        if (Winding(hullPt, hv, ht) <= 0.5f) continue;
                        inside++;
                        if (inside > 6) continue;   // the depth of the first few is enough to judge a graze from a cut
                        // its depth: the distance to the hull's surface (metres)
                        float best2 = float.MaxValue;
                        for (int t = 0; t < ht.Length; t += 3) best2 = Mathf.Min(best2, (ClosestOnTriangle(hullPt, hv[ht[t]], hv[ht[t + 1]], hv[ht[t + 2]]) - hullPt).sqrMagnitude);
                        deep = Mathf.Max(deep, Mathf.Sqrt(best2) * R.Mpu);
                    }
                    if (deep >= GrazeM) fails.Add($"leg {l} ({why}): an upper-leg strut vertex {deep:0.00} m deep in the hull at strut elevation {Mathf.Asin(el) * Mathf.Rad2Deg:0.0} degrees");
                    if (inside > 0) Debug.Log($"WARDEN graze leg {l} ({why}): {inside} of {samples.Count} strut vertices, {deep:0.000} m deep");
                }
            Assert.That(fails, Is.Empty, string.Join("; ", fails));
        }

        // Ericson, Real-Time Collision Detection 5.1.5
        static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float den = 1f / (va + vb + vc);
            return a + ab * (vb * den) + ac * (vc * den);
        }

        static void Copy(WardenPose a, WardenPose b)
        {
            b.HullPos = a.HullPos; b.HullRot = a.HullRot;
            System.Array.Copy(a.Pos, b.Pos, a.Pos.Length); System.Array.Copy(a.Rot, b.Rot, a.Rot.Length);
        }

        // generalised winding number of a closed triangle mesh around p (1 inside, 0 outside)
        static float Winding(Vector3 p, Vector3[] v, int[] t)
        {
            double sum = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]] - p, b = v[t[i + 1]] - p, c = v[t[i + 2]] - p;
                double la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
                double det = Vector3.Dot(a, Vector3.Cross(b, c));
                double div = la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb;
                sum += 2.0 * System.Math.Atan2(det, div);
            }
            return (float)System.Math.Abs(sum / (4.0 * System.Math.PI));
        }

        [Test]
        public void Standstill_AllFourFeetAreDown_AndTheWalkHasThree()
        {
            foreach (var trav in new[] { 0f, 0.7f, 1.6f, 3.1f, 4.4f, 5.9f })
            {
                var p = WardenGait.Evaluate(new WardenGaitInput { Travel = trav });
                for (int l = 0; l < 4; l++) { Assert.That(p.Stance[l], Is.True, $"travel {trav}: leg {l} down at a standstill"); Assert.That(p.Tip[l].y, Is.EqualTo(0f).Within(0.05f)); }
                var w = WardenGait.Evaluate(new WardenGaitInput { Travel = trav + 0.0123f, Velocity = new Vector2(0f, Walk) });
                int n = 0; for (int l = 0; l < 4; l++) if (w.Stance[l]) n++;
                Assert.That(n, Is.EqualTo(3), $"travel {trav}: the walk");
            }
        }

        [Test]
        public void BrokenLeg_Drags_OnTheFloor_AndTheHullLists6Degrees()
        {
            for (int l = 0; l < 4; l++)
            {
                var b = Vector4.zero; b[l] = 1f;
                var p = WardenGait.Evaluate(new WardenGaitInput { Broken = b });
                Assert.That(p.Stance[l], Is.False, "a dragging leg is not planted");
                Assert.That(p.Tip[l].y, Is.EqualTo(0f).Within(0.05f), $"leg {l} drags on the floor");
                Assert.That(Vector3.Angle(p.HullRot * Vector3.up, Vector3.up), Is.EqualTo(WardenGait.BrokenListDeg).Within(0.1f), $"leg {l}: the list");
                var corner = new Vector3(R.Pos[WardenRigData.LegUpper[l]].x, 0f, R.Pos[WardenRigData.LegUpper[l]].z);
                Assert.That(p.ToRoot(corner).y, Is.LessThan(p.ToRoot(-corner).y), $"leg {l}: the hull lists toward the broken leg");
                // walking on three: the broken foot stays on the floor, never lifts
                for (int i = 0; i < 40; i++)
                {
                    var q = WardenGait.Evaluate(new WardenGaitInput { Broken = b, Velocity = new Vector2(0f, Walk), Travel = i * 0.15f });
                    Assert.That(q.Tip[l].y, Is.EqualTo(0f).Within(0.05f), $"leg {l} drags while walking");
                    Assert.That(q.Stance[l], Is.False);
                }
            }
        }

        [Test]
        public void Feet_StandOnTheFloorHeightTheCallerGives()
        {
            var ground = new Vector4(1.2f, 0.4f, -0.6f, 0f);
            var p = WardenGait.Evaluate(new WardenGaitInput { Ground = ground });
            for (int l = 0; l < 4; l++) Assert.That(p.Tip[l].y, Is.EqualTo(ground[l]).Within(0.05f), "standing leg " + l);
            var feet = new WardenFeet(); var pose = new WardenPose();
            for (int i = 0; i < 120; i++)
            {
                WardenGait.Evaluate(new WardenGaitInput { Ground = ground, Velocity = new Vector2(0f, Walk), Travel = Walk * i / 30f, Position = new Vector3(0f, 0f, Walk * i / 30f) }, R, feet, pose);
                for (int l = 0; l < 4; l++) if (pose.Stance[l]) Assert.That(pose.Tip[l].y, Is.EqualTo(ground[l]).Within(0.05f), $"planted leg {l} at frame {i}");
            }
        }
    }
}
