using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The fire feel of Pack A (plan A2, item 3), views only: it reads sim events and the raid's lists and never writes a rule.
    //   rail rifle     a thick cyan streak down the slug's line, a hard recoil kick and a camera push
    //   plasma cutter  a short orange kick and spark per shot (the base tracer draws the beam)
    //   siege mortar   a smoke puff at the pod, a glowing shell on an arc to the cursor, a shock ring where it lands
    //   flash-vent     an expanding cyan ring at the mech, steam
    //   mag-winch      a cable from the arm to the hook, held for the length of the reel
    //   Nanite core    green sparks on the mech while it repairs
    //   salvage crate  a gold crate and beam where the Elite fell, sparks when a mech takes it
    // Pooled: nothing is created per shot once the pools have grown.
    public sealed class ItemFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        Material railMat, plasmaMat, cableMat, ringMat, shellMat, crateMat, beamMat;
        Mesh sphere, cube, cyl;
        readonly Stack<LineRenderer> lines = new Stack<LineRenderer>();
        readonly List<Streak> streaks = new List<Streak>();
        readonly List<Arc> arcs = new List<Arc>();
        readonly List<Ring> rings = new List<Ring>();
        readonly List<Transform> crates = new List<Transform>(), beams = new List<Transform>();
        float lastSmoke;
        readonly Material[] openRings = new Material[3];
        readonly Dictionary<int, float> crateBorn = new Dictionary<int, float>();   // when a crate first showed: it falls in over DropTime
        static readonly Color Green = new Color(0.36f, 1f, 0.54f);

        public const float DropTime = 0.4f, DropHeight = 9f;

        struct Streak { public LineRenderer Lr; public float T, Life, Width; }
        struct Arc { public Transform Tr; public Vector3 A, B; public float T, Life, Height; }
        struct Ring { public LineRenderer Lr; public float T, Life, Radius; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            railMat = InkVolumeFactory.Blob(PInk.Cyan * 2.6f, 1f, 0f);
            plasmaMat = InkVolumeFactory.Blob(PInk.Orange * 2.2f, 1f, 0f);
            cableMat = InkVolumeFactory.Blob(PInk.Hex("c9c6d3") * 1.6f, 1f, 0f);
            ringMat = InkVolumeFactory.Blob(PInk.Cyan * 2.2f, 1f, 0f);
            shellMat = PInk.Glow(PInk.Orange, 3f, PInk.Orange);
            crateMat = PInk.Glow(PInk.Hex("ffd34d"), 2.2f, PInk.Hex("ffd34d"));
            beamMat = InkVolumeFactory.Blob(PInk.Hex("ffd34d") * 2f, 0f, 0f);
            var t = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere = t.GetComponent<MeshFilter>().sharedMesh; Destroy(t);
            t = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = t.GetComponent<MeshFilter>().sharedMesh; Destroy(t);
            t = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cyl = t.GetComponent<MeshFilter>().sharedMesh; Destroy(t);
        }

        // Called by HlFeel.OnSim after the sound and the shared bursts. cue is the map's answer for the event.
        public void OnSim(in HlEvent e, in Cue cue)
        {
            var raid = runner.Raid; if (raid == null) return;
            var at = new Vector3(e.X, e.Y, e.Z); var to = new Vector3(e.X2, e.Y2, e.Z2);
            switch (e.Type)
            {
                case HlEv.Shot:
                    if (e.V >= 3f)
                    {
                        AddStreak(at, to, railMat, 0.9f, 0.22f);
                        AddStreak(at, to, railMat, 0.2f, 0.9f);        // a thin hard tracer that lingers after the flash
                        Kick(e.A);
                        if (!Hardlight.Runtime.PilotScope.IsOther(e, runner.LocalIdx)) feel.CameraFx.PushToward(at - runner.Cam.transform.position, 0.5f);   // only my own rail kicks my lens
                        feel.Bursts.Emit(Burst.Muzzle, at, 3, (to - at).normalized, 2.2f, PInk.Cyan);
                    }
                    else if (e.V >= 2f)
                    {
                        feel.Bursts.Emit(Burst.Muzzle, at, 1, (to - at).normalized, 0.9f, PInk.Orange);
                        if (Random.value < 0.25f) Kick(e.A);
                    }
                    break;
                case HlEv.MortarLaunch:
                    feel.Bursts.Emit(Burst.Steam, at + Vector3.up * 1f, 16, Vector3.up, 1.4f);
                    AddArc(at, to, Mathf.Max(0.2f, e.V));
                    Kick(e.A);
                    break;
                case HlEv.MortarImpact:
                    feel.Bursts.Floor(at.y - 2f);
                    feel.Bursts.Emit(Burst.DustRing, at, 40, Vector3.zero, e.V * 0.5f);
                    feel.Bursts.Emit(Burst.Shards, at + Vector3.up, 36, Vector3.up, 1.6f);
                    AddRing(at, e.V, 0.4f, railMat);
                    break;
                case HlEv.VentDump:
                    feel.Bursts.Emit(Burst.Steam, at + Vector3.up * 3f, 40, Vector3.zero, 2.6f, PInk.Cyan);
                    AddRing(at + Vector3.up * 0.4f, e.V, 0.45f, ringMat);
                    break;
                case HlEv.WinchHook:
                    {
                        var from = MuzzleOf(e.A, at);
                        if (e.B != 0) feel.Bursts.Emit(Burst.Sparks, at, 14, (from - at).normalized, 1.2f);
                        if (e.B == 4)
                        {
                            feel.Bursts.Floor(at.y - 4f);
                            feel.Bursts.Emit(Burst.Shards, at, 40, Vector3.zero, 2f);
                            feel.Bursts.Emit(Burst.DustRing, at, 30, Vector3.zero, 2.5f);
                        }
                        Kick(e.A);
                        break;
                    }
                case HlEv.NaniteRepair:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 4f, e.B == 1 ? 18 : 8, Vector3.up, 0.9f, Green);
                    break;
                case HlEv.CrateDropped:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up, 30, Vector3.up, 1.6f, PInk.Hex("ffd34d"));
                    break;
                case HlEv.CratePicked:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up, 16, Vector3.up, 1.2f, PInk.Hex("ffd34d"));
                    break;
                case HlEv.CrateOpened:
                    {
                        // the reveal: a column of sparks and a shock ring, tinted by what the crate gave (gold part, pink Supply, cyan third slot)
                        var kind = ItemCues.CrateClass(e.B); var tint = kind == ItemCues.CrateKind.Supply ? PInk.Pink : kind == ItemCues.CrateKind.Slot ? PInk.Cyan : PInk.Hex("ffd34d");
                        bool calm = FeelSettings.Reduced; int mi = (int)kind;
                        feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 2f, calm ? 14 : 36, Vector3.up, 2.2f, tint);
                        if (openRings[mi] == null) openRings[mi] = InkVolumeFactory.Blob(tint * 2.2f, 1f, 0f);
                        AddRing(at + Vector3.up * 0.5f, calm ? 6f : 11f, calm ? 0.25f : 0.5f, openRings[mi]);
                        break;
                    }
                case HlEv.CrateLost:
                    feel.Bursts.Emit(Burst.Dust, at + Vector3.up, 14, Vector3.up, 1.2f, PInk.Hex("a39d93"));   // the crate left behind: a grey puff, no flash
                    break;
            }
        }

        void Kick(int mech)
        {
            var a = runner.Actors; if (a == null || mech < 0 || mech >= a.Mechs.Count || a.Mechs[mech].Breaker == null) return;
            a.Mechs[mech].Breaker.Kick();
        }

        Vector3 MuzzleOf(int mech, Vector3 fallback)
        {
            var raid = runner.Raid; if (mech < 0 || mech >= raid.Mechs.Count) return fallback;
            var m = raid.Mechs[mech]; float x, y, z;
            if (m.Stats.Heavy == Metr0niks.Core.HeavyKind.Winch) Raid.HeavyMuzzle(m, out x, out y, out z, raid.Move); else Raid.Muzzle(m, out x, out y, out z, raid.Move);   // the winch's cable leaves the heavy arm
            return new Vector3(x, y, z);
        }

        // ---- pooled visuals

        LineRenderer Line(Material m, float width)
        {
            var lr = lines.Count > 0 ? lines.Pop() : null;
            if (lr == null)
            {
                lr = new GameObject("itemfx line").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false);
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.numCapVertices = 2;
            }
            lr.gameObject.SetActive(true); lr.sharedMaterial = m; lr.widthMultiplier = width; lr.useWorldSpace = true; lr.loop = false;
            return lr;
        }

        void Free(LineRenderer lr) { lr.gameObject.SetActive(false); lines.Push(lr); }

        void AddStreak(Vector3 a, Vector3 b, Material m, float width, float life)
        {
            var lr = Line(m, width); lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b);
            streaks.Add(new Streak { Lr = lr, T = life, Life = life, Width = width });
        }

        void AddRing(Vector3 centre, float radius, float life, Material m)
        {
            var lr = Line(m, 0.7f); lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 48;
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48f; lr.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); }
            lr.transform.position = centre; lr.transform.localScale = Vector3.one * 0.1f;
            rings.Add(new Ring { Lr = lr, T = life, Life = life, Radius = radius });
        }

        void AddArc(Vector3 a, Vector3 b, float life)
        {
            var go = new GameObject("shell"); go.transform.SetParent(transform, false); go.transform.localScale = Vector3.one * 1.8f;
            go.AddComponent<MeshFilter>().sharedMesh = sphere; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = shellMat; mr.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.position = a;
            arcs.Add(new Arc { Tr = go.transform, A = a, B = b, T = life, Life = life, Height = 8f + Vector3.Distance(a, b) * 0.35f });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = streaks.Count - 1; i >= 0; i--)
            {
                var s = streaks[i]; s.T -= dt;
                if (s.T <= 0) { Free(s.Lr); streaks.RemoveAt(i); continue; }
                s.Lr.widthMultiplier = s.Width * s.T / s.Life; streaks[i] = s;
            }
            for (int i = arcs.Count - 1; i >= 0; i--)
            {
                var a = arcs[i]; a.T -= dt;
                if (a.T <= 0) { Destroy(a.Tr.gameObject); arcs.RemoveAt(i); continue; }
                float u = 1f - a.T / a.Life;
                a.Tr.position = Vector3.Lerp(a.A, a.B, u) + Vector3.up * (a.Height * 4f * u * (1f - u)); arcs[i] = a;
                if (Time.unscaledTime - lastSmoke > 0.04f) { lastSmoke = Time.unscaledTime; feel.Bursts.Emit(Burst.Steam, a.Tr.position, 1, Vector3.zero, 0.4f); }   // the shell's smoke trail
            }
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i]; r.T -= dt;
                if (r.T <= 0) { r.Lr.useWorldSpace = true; r.Lr.transform.localScale = Vector3.one; Free(r.Lr); rings.RemoveAt(i); continue; }
                float u = 1f - r.T / r.Life;
                r.Lr.transform.localScale = Vector3.one * Mathf.Max(0.1f, r.Radius * (1f - (1f - u) * (1f - u)));
                r.Lr.widthMultiplier = 0.7f * (1f - u); rings[i] = r;
            }
            SyncCrates();
        }

        // Salvage crates lying in the raid: a gold cube that bobs and turns, under a tall gold beam.
        void SyncCrates()
        {
            var raid = runner != null ? runner.Raid : null; int n = raid != null ? raid.Crates.Count : 0;
            while (crates.Count < n)
            {
                crates.Add(Prim("crate", cube, crateMat, 3f)); beams.Add(Prim("crate beam", cyl, beamMat, 1f));
            }
            for (int i = 0; i < crates.Count; i++) { crates[i].gameObject.SetActive(i < n); beams[i].gameObject.SetActive(i < n); }
            if (crateBorn.Count > n + 4) { crateBorn.Clear(); }       // crates are few: a stale id only costs a replayed fall
            for (int i = 0; i < n; i++)
            {
                var c = raid.Crates[i];
                if (!crateBorn.TryGetValue(c.Id, out float born)) crateBorn[c.Id] = born = Time.time;
                float u = Mathf.Clamp01((Time.time - born) / DropTime), fall = DropHeight * (1f - u * u);          // the drop: falls in with the Elite, then bobs
                float bob = Mathf.Sin(Time.time * 2.5f + i) * 0.4f * u;
                crates[i].position = new Vector3(c.X, c.Y + 2f + bob + fall, c.Z);
                crates[i].rotation = Quaternion.Euler(20, Time.time * 70f, 10);
                beams[i].position = new Vector3(c.X, c.Y + 24f, c.Z); beams[i].localScale = new Vector3(0.5f, 24f, 0.5f);
            }
        }

        Transform Prim(string name, Mesh mesh, Material m, float size)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }
    }
}
