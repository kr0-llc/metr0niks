using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The juice leftovers (views only, reads sim events and the raid's lists, never writes a rule):
    //   plasma cutter  a jittering heat-shimmer ribbon along the beam and orange cut sparks where it bites
    //   mag-winch      a launch that latches nothing sags and falls back, a tear snaps and whips back; the held cable is ItemFx's, and when it
    //                  lets go (WinchRelease) it goes a way per reason: spent and home reel in, timeout drops slack, gone whips free, snap breaks
    //   jump jets      a hot core and a long pink-cyan streak behind the pack for as long as the jets burn
    //   Blackout       static flicker over every shut-off enemy, a reboot flash and chime, a thud for a drone that lands dead
    // Pooled lines; nothing is created per frame once the pools have grown.
    public sealed class PolishFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        Material shimmerMat, cableMat, flameMat, coreMat, letMat;
        readonly Stack<LineRenderer> pool = new Stack<LineRenderer>();
        readonly List<Shimmer> shimmers = new List<Shimmer>();
        readonly List<Cable> cables = new List<Cable>();
        readonly List<Transform> flames = new List<Transform>(), cores = new List<Transform>();
        Mesh sphere;
        float staticT;
        static readonly Color Cut = new Color(1f, 0.62f, 0.2f), Pink = new Color(1f, 0.31f, 0.6f);

        struct Shimmer { public LineRenderer Lr; public Vector3 A, B; public float T, Life; }
        struct Cable { public LineRenderer Lr; public Vector3 A, B; public float T, Life; public bool Snap; public int Mech; public int Let; public float Sag0; }

        public const float CableLife = 0.55f;

        // How slack the winch cable is at progress u in 0..1 of its life: it throws slack, then comes taut as it reels.
        public static float Sag(float u, bool snap) => snap ? Mathf.Lerp(0.5f, 0.02f, Mathf.Clamp01(u / 0.6f)) : 0.5f * (1f - u) * (1f - u);

        /// How long the held cable takes to let go, by WinchRelease B (GDD-D168): 0 for a dead, revived or teleported pilot (it just goes).
        public static float LetGoLife(int why)
        {
            switch (why)
            {
                case WinchCues.Spent: case WinchCues.Home: return 0.18f;   // the drum winds it in
                case WinchCues.Timeout: return 0.45f;                       // it drops slack and fades
                case WinchCues.Gone: return 0.28f;                          // the free end whips back
                case WinchCues.Snap: return 0.4f;                           // it breaks in the middle
                default: return 0f;
            }
        }
        /// Live let-go cables (tests).
        public int LettingGo { get { int n = 0; foreach (var c in cables) if (c.Let >= 0) n++; return n; } }

        /// The held cable (ItemFx) letting go: from the arm a to the anchor b, slack sag0 (a share of its length) at the moment.
        public void LetGo(int mech, Vector3 a, Vector3 b, int why, float sag0)
        {
            float life = LetGoLife(why); if (life <= 0f) return;
            var lr = Line(letMat, 0.3f, 14);
            cables.Add(new Cable { Lr = lr, A = a, B = b, T = life, Life = life, Snap = why == WinchCues.Snap, Mech = mech, Let = why, Sag0 = sag0 });
            if (why == WinchCues.Snap) feel.Bursts.Emit(Burst.Sparks, Vector3.Lerp(a, b, 0.5f), 18, Vector3.up, 1.4f);   // it breaks in the middle; no shake (GF-7: self, not an impact)
        }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            shimmerMat = InkVolumeFactory.Blob(PInk.Orange * 1.6f, 1f, 0f);
            cableMat = InkVolumeFactory.Blob(PInk.Hex("c9c6d3") * 1.8f, 1f, 0f);
            letMat = InkVolumeFactory.Blob(PInk.Cyan * 0.9f, 1f, 0f);   // the held cable's dim cyan (ItemFx, GF-7 build), so it lets go as itself
            flameMat = InkVolumeFactory.Blob(Pink * 2.4f, 1f, 0f);
            coreMat = PInk.Glow(PInk.Hex("fff0d0"), 3f, PInk.Cyan);
            sphere = PrimitiveMeshes.Get(PrimitiveType.Sphere);
        }

        LineRenderer Line(Material m, float width, int points)
        {
            var lr = pool.Count > 0 ? pool.Pop() : null;
            if (lr == null)
            {
                lr = new GameObject("polish line").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false);
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.numCapVertices = 2; lr.useWorldSpace = true;
            }
            lr.gameObject.SetActive(true); lr.sharedMaterial = m; lr.widthMultiplier = width; lr.positionCount = points;
            return lr;
        }
        void Free(LineRenderer lr) { lr.gameObject.SetActive(false); pool.Push(lr); }

        public void OnSim(in HlEvent e)
        {
            var at = new Vector3(e.X, e.Y, e.Z); var to = new Vector3(e.X2, e.Y2, e.Z2);
            switch (e.Type)
            {
                case HlEv.Shot:
                    if (e.V >= 2f && e.V < 3f)
                    {
                        var lr = Line(shimmerMat, 0.28f, 9);
                        shimmers.Add(new Shimmer { Lr = lr, A = at, B = to, T = 0.07f, Life = 0.07f });
                        if (e.B != 0) feel.Bursts.Emit(Burst.Sparks, to, 4, (at - to).normalized + Vector3.up * 0.4f, 0.8f, Cut);   // the cut
                    }
                    break;
                case HlEv.WinchHook:
                    {
                        if (e.B >= 1 && e.B <= 3) break;                  // it latched: ItemFx holds the cable until the release (GDD-D168)
                        var from = MuzzleOf(e.A, at);
                        var lr = Line(cableMat, 0.3f, 14);
                        bool snap = e.B == 4;
                        cables.Add(new Cable { Lr = lr, A = from, B = at, T = CableLife, Life = CableLife, Snap = snap, Mech = e.A, Let = -1 });
                        break;
                    }
                case HlEv.EnemyOff:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 1.5f, 10, Vector3.up, 0.8f, PInk.Cyan);
                    break;
                case HlEv.EnemyOn:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 1.5f, 16, Vector3.up, 1.2f, PInk.Hex("fff0d0"));
                    feel.Bursts.Emit(Burst.DustRing, at, 6, Vector3.zero, 0.8f);
                    break;
                case HlEv.DroneDown:
                    feel.Bursts.Floor(at.y);
                    feel.Bursts.Emit(Burst.DustRing, at, 16, Vector3.zero, 1.4f);
                    feel.Bursts.Emit(Burst.Chips, at + Vector3.up * 0.5f, 8, Vector3.up, 1.2f);
                    break;
            }
        }

        Vector3 MuzzleOf(int mech, Vector3 fallback)
        {
            var raid = runner.Raid; if (mech < 0 || mech >= raid.Mechs.Count) return fallback;
            var m = raid.Mechs[mech]; float x, y, z;
            if (m.Stats.Heavy == Metr0niks.Core.HeavyKind.Winch) Raid.HeavyMuzzle(m, out x, out y, out z, raid.Move); else Raid.Muzzle(m, out x, out y, out z, raid.Move);
            return new Vector3(x, y, z);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = shimmers.Count - 1; i >= 0; i--)
            {
                var s = shimmers[i]; s.T -= dt;
                if (s.T <= 0) { Free(s.Lr); shimmers.RemoveAt(i); continue; }
                var dir = s.B - s.A; var side = Vector3.Cross(dir, Vector3.up).normalized; var up = Vector3.Cross(side, dir).normalized;
                for (int k = 0; k < s.Lr.positionCount; k++)
                {
                    float t = k / (float)(s.Lr.positionCount - 1); float amp = Mathf.Sin(t * Mathf.PI) * 0.3f;
                    s.Lr.SetPosition(k, s.A + dir * t + (side * (Random.value - 0.5f) + up * (Random.value - 0.5f)) * amp * 2f);
                }
                s.Lr.widthMultiplier = 0.28f * s.T / s.Life; shimmers[i] = s;
            }
            for (int i = cables.Count - 1; i >= 0; i--)
            {
                var c = cables[i]; c.T -= dt;
                if (c.T <= 0) { Free(c.Lr); cables.RemoveAt(i); continue; }
                float u = 1f - c.T / c.Life;
                var a = MuzzleOf(c.Mech, c.A); var b = c.B;
                if (c.Let >= 0 && c.Let != WinchCues.Snap) { LetGoDraw(c, a, u); cables[i] = c; continue; }
                if (c.Let == WinchCues.Snap) u = 0.6f + 0.4f * u;   // a held cable snapping is already taut: it breaks at once
                float sag = Sag(u, c.Snap) * Vector3.Distance(a, b) * 0.25f;
                // a tear: past 60 % the cable lets go and both halves whip back to their ends
                float cut = c.Snap && u > 0.6f ? (u - 0.6f) / 0.4f : 0f;
                int n = c.Lr.positionCount;
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)(n - 1);
                    var p = Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1 - t);
                    if (cut > 0f) p = Vector3.Lerp(p, t < 0.5f ? Vector3.Lerp(a, b, t * 0.3f) : Vector3.Lerp(a, b, 1f - (1f - t) * 0.3f), cut) + Random.insideUnitSphere * 0.15f * cut;
                    c.Lr.SetPosition(k, p);
                }
                // taut cable hums: a little width pulse while it reels; thinner as it nears its end
                c.Lr.widthMultiplier = 0.3f * (c.Snap && u > 0.6f ? 1f - cut : 1f) * (1f + 0.15f * Mathf.Sin(Time.time * 60f) * u);
                if (c.Let < 0 && c.Snap && u > 0.6f && u - dt / c.Life <= 0.6f) { feel.Bursts.Emit(Burst.Sparks, Vector3.Lerp(a, b, 0.5f), 18, Vector3.up, 1.4f); feel.CameraFx.Shake.Add(0.2f); }
                cables[i] = c;
            }
            Jets(); Blackout(dt);
        }

        // spent and home: the end runs back into the arm; timeout: the cable sags to the street and thins out; gone: the free end swings back
        // toward the arm in a whip (a travelling wave), thinning
        void LetGoDraw(Cable c, Vector3 a, float u)
        {
            int n = c.Lr.positionCount; var b = c.B;
            var side = Vector3.Cross(b - a, Vector3.up); side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
            float len = Vector3.Distance(a, b);
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)(n - 1), bow = 4f * t * (1f - t); Vector3 p;
                switch (c.Let)
                {
                    case WinchCues.Timeout:
                        p = Vector3.Lerp(a, b, t) + Vector3.down * len * Mathf.Lerp(c.Sag0, 0.6f, u) * bow;
                        break;
                    case WinchCues.Gone:
                        {
                            float reach = 1f - u * u;   // the free end comes home
                            p = Vector3.Lerp(a, b, t * reach) + side * Mathf.Sin(t * 9f - u * 22f) * 1.6f * t * (1f - u) + Vector3.down * len * 0.1f * bow * u;
                            break;
                        }
                    default:   // spent, home: wound in
                        p = Vector3.Lerp(a, b, t * (1f - u)) + Vector3.down * len * c.Sag0 * (1f - u) * bow;
                        break;
                }
                c.Lr.SetPosition(k, p);
            }
            c.Lr.widthMultiplier = 0.3f * (c.Let == WinchCues.Timeout || c.Let == WinchCues.Gone ? 1f - u : 1f);
        }

        // A flame per jetting mech: a hot cream core and a streak, from the torso's back down, pulsing.
        void Jets()
        {
            var raid = runner != null ? runner.Raid : null; var actors = runner != null ? runner.Actors : null;
            if (raid == null || actors == null) return;
            int n = raid.Mechs.Count;
            while (flames.Count < n) { flames.Add(Prim("jet flame", flameMat)); cores.Add(Prim("jet core", coreMat)); }
            for (int i = 0; i < flames.Count; i++)
            {
                bool on = i < n && raid.Mechs[i].JetT > 0 && !raid.Mechs[i].Dead && i < actors.Mechs.Count && actors.Mechs[i].Breaker != null;
                flames[i].gameObject.SetActive(on); cores[i].gameObject.SetActive(on);
                if (!on) continue;
                var tor = actors.Mechs[i].Breaker.TorsoYaw;
                var origin = tor.TransformPoint(new Vector3(0f, 0.55f, -0.95f));
                float flick = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 30f, i * 7f);
                flames[i].position = origin + Vector3.down * 2.2f * flick; flames[i].localScale = new Vector3(0.9f, 4.4f * flick, 0.9f);
                cores[i].position = origin + Vector3.down * 0.5f; cores[i].localScale = Vector3.one * 1.1f * flick;
                if (Random.value < 0.5f) feel.Bursts.Emit(Burst.Jet, origin + Vector3.down * 3f, 1, Vector3.down, 1.1f, Random.value < 0.5f ? Pink : PInk.Cyan);
            }
        }

        Transform Prim(string name, Material m)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = sphere; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        // Shut-off enemies fizz: a spark of static now and then, more on the lamp-out walkers than the dead drones.
        void Blackout(float dt)
        {
            var raid = runner != null ? runner.Raid : null; if (raid == null) return;
            staticT -= dt; if (staticT > 0f) return;
            staticT = 0.12f;
            foreach (var e in raid.Enemies)
                if (e.Alive && e.Off > 0f && Random.value < 0.4f)
                    feel.Bursts.Emit(Burst.Sparks, new Vector3(e.X, e.Y + (e.Kind == EnemyKind.Drone ? 0f : e.H * 0.7f), e.Z) + Random.insideUnitSphere * e.R * 0.5f, 2, Vector3.up, 0.5f, PInk.Cyan);
        }
    }
}
