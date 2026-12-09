using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using static Hardlight.Tests.JuggernautV5ViewTests;

namespace Hardlight.Tests
{
    // A tuning report for the Juggernaut V5's arm shield (JuggernautV5Shield), run by hand: env SHIELD_DIAG names the output file.
    [Explicit("tuning report: env SHIELD_DIAG")]
    public class JuggernautV5ShieldFit
    {
        bool v5Before, tripoBefore, domeBefore; Transform parent;
        // the arm shield's tests run with the plates block (kr0 2026-12-09 made the dome the default; `jug block plates` is the arm shield)
        [SetUp] public void Before() { domeBefore = JuggernautV5View.DomeBlock; JuggernautV5View.DomeBlock = false; v5Before = BossView.V5; BossView.V5 = true; tripoBefore = TripoKit.Enabled; TripoKit.Set(true); parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) { b.V5View?.Dispose(); TripoKit.Unregister(b); }
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(tripoBefore); BossView.V5 = v5Before; JuggernautV5View.DomeBlock = domeBefore;
        }
        static Enemy Boss() => new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900, BlockCd = 999f, Aux = 999f };
        BossView MakeBoss(Enemy e) { var v = EnemyView.Make(parent, e); v.Capture(e); v.Render(1f); var b = v.GetComponent<BossView>(); b.Animate(1f / 60f, 0f); return b; }
        static void Run(BossView b, int frames) { for (int i = 0; i < frames; i++) b.Animate(1f / 60f, i / 60f); }

        [Test]
        public void TheArmShield_FitReport()
        {
            var path = System.Environment.GetEnvironmentVariable("SHIELD_DIAG"); Assume.That(path, Is.Not.Empty);
            var e = Boss(); var b = MakeBoss(e); var s = Shield(b); var v = b.V5View; var baked = new Mesh(); var sb = new System.Text.StringBuilder();
            {
                var bm = new Mesh(); var smr = v.Skin;
                void Box(string tag, Mesh mesh, Matrix4x4 mm) { var lo = new Vector3(9e9f, 9e9f, 9e9f); var hi = -lo; foreach (var p in mesh.vertices) { var q = b.transform.InverseTransformPoint(mm.MultiplyPoint3x4(p)); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); } sb.AppendLine($"bake {tag}: {lo} .. {hi}"); }
                smr.BakeMesh(bm, true); Box("scale, TRS no scale", bm, Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one)); Box("scale, l2w", bm, smr.transform.localToWorldMatrix);
                smr.BakeMesh(bm, false); Box("no scale, TRS no scale", bm, Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one)); Box("no scale, l2w", bm, smr.transform.localToWorldMatrix);
                sb.AppendLine($"skin lossy {smr.transform.lossyScale} root bone {(smr.rootBone != null ? smr.rootBone.name + " " + smr.rootBone.lossyScale : "none")}");
                Object.DestroyImmediate(bm);
            }
            {   // the guard forearm's own armour in the mount's frame (it rides the forearm, so any pose): its extent round the elbow-palm axis
                var bm = new Mesh(); v.Skin.BakeMesh(bm, false); var mm = Matrix4x4.TRS(v.Skin.transform.position, v.Skin.transform.rotation, Vector3.one);
                var bones = v.Skin.bones; var bw = v.Skin.sharedMesh.boneWeights; var vs = bm.vertices;
                var ax = (v.GuardHand - v.GuardElbow).normalized; var lo = new Vector3(9e9f, 9e9f, 9e9f); var hi = -lo; float tmin = 9e9f, tmax = -9e9f; int n = 0;
                for (int i = 0; i < vs.Length; i++)
                {
                    if (bones[bw[i].boneIndex0] != v.ShieldArm) continue;
                    var q = v.ShieldMount.InverseTransformPoint(mm.MultiplyPoint3x4(vs[i])); float t = Vector3.Dot(q, ax); var r = q - ax * t;
                    lo = Vector3.Min(lo, r); hi = Vector3.Max(hi, r); tmin = Mathf.Min(tmin, t); tmax = Mathf.Max(tmax, t); n++;
                }
                sb.AppendLine($"forearm armour ({n} verts): along the axis {tmin:0.00} .. {tmax:0.00} m; across it {lo} .. {hi} (mount frame, axis {ax})");
                Object.DestroyImmediate(bm);
            }
            {   // folded (idle): body vertices inside each stacked stave and the rail, and whether they are drawn
                var bm = new Mesh(); v.Skin.BakeMesh(bm, false); var mm = Matrix4x4.TRS(v.Skin.transform.position, v.Skin.transform.rotation, Vector3.one); var vs = bm.vertices;
                int Inside(Transform t, Vector3 size) { int c = 0; foreach (var p in vs) { var q = t.InverseTransformPoint(mm.MultiplyPoint3x4(p)); if (Mathf.Abs(q.x) < size.x * 0.5f && Mathf.Abs(q.y) < size.y * 0.5f && Mathf.Abs(q.z) < size.z * 0.5f) c++; } return c; }
                for (int i = 0; i < JuggernautV5Shield.Staves; i++) { var st = s.Stave(i); sb.AppendLine($"folded stave {i}: active {st.gameObject.activeInHierarchy} at {b.transform.InverseTransformPoint(st.position)} scale {st.lossyScale} body verts inside {Inside(st, new Vector3(JuggernautV5Shield.StaveW, JuggernautV5Shield.StaveH, JuggernautV5Shield.StaveT))}"); }
                var rr = s.Rail.GetComponentInChildren<Renderer>(); sb.AppendLine($"rail: active {s.Rail.gameObject.activeInHierarchy} renderer {(rr != null ? rr.enabled + " " + rr.bounds : "none")} root active {s.Root.gameObject.activeInHierarchy}");
                Object.DestroyImmediate(bm);
            }
            sb.AppendLine($"guard (mount frame, m): elbow {v.GuardElbow} hand {v.GuardHand} chest {v.GuardChest}; mount at {b.transform.InverseTransformPoint(v.ShieldMount.position)} (boss frame)");
            foreach (float share in new[] { 0.99f, 0.6f, 0.3f, 0.01f })
            {
                Block(e, true, HlRoster.BlockHold * share); Set(b, e); Run(b, 20);
                v.Skin.BakeMesh(baked, false);   // unscaled: the skin sits under the scaled holder, so its position and rotation place the vertices in metres
                var m = Matrix4x4.TRS(v.Skin.transform.position, v.Skin.transform.rotation, Vector3.one); var verts = baked.vertices;
                var bodyMin = new Vector3(9e9f, 9e9f, 9e9f); var bodyMax = -bodyMin;
                foreach (var p in verts) { var q = b.transform.InverseTransformPoint(m.MultiplyPoint3x4(p)); bodyMin = Vector3.Min(bodyMin, q); bodyMax = Vector3.Max(bodyMax, q); }
                sb.AppendLine($"hold {share:P0}: body box {bodyMin} .. {bodyMax}; wall centre {b.transform.InverseTransformPoint(s.Carriage.position)} (boss frame)");
                for (int i = 0; i < JuggernautV5Shield.Staves; i++)
                {
                    var st = s.Stave(i); var half = new Vector3(JuggernautV5Shield.StaveW, JuggernautV5Shield.StaveH, JuggernautV5Shield.StaveT) * 0.5f;
                    float gap = 99f; int n = 0;
                    foreach (var p in verts)
                    {
                        var q = st.InverseTransformPoint(m.MultiplyPoint3x4(p));
                        if (Mathf.Abs(q.x) < half.x && Mathf.Abs(q.y) < half.y) { n++; gap = Mathf.Min(gap, -half.z - q.z); }
                    }
                    sb.AppendLine($"  stave {i}: at {b.transform.InverseTransformPoint(st.position)}, {n} body verts behind it, nearest {gap:0.00} m behind its back");
                }
            }
            Object.DestroyImmediate(baked);
            System.IO.File.WriteAllText(path, sb.ToString());
        }

    }
}
