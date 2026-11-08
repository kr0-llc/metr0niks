using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Pure numbers behind the air-dash flare, so the tests can read them.
    public static class DashFlare
    {
        public const float Life = 0.75f;            // seconds the streak lives: the dash (HlTune.DashTime) plus a fade
        public const float MaxLength = 12f;         // metres of streak behind the mech
        public const int Points = 8, Pool = 4;

        // Where the tail has got to, 0 (still at the start of the dash) to 1 (caught up with the mech), by seconds since the dash began.
        public static float TailCatchUp(float age) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - HlTune.DashTime) / (Life - HlTune.DashTime)));

        // Width factor over the life: full for the dash, then thinning to nothing.
        public static float Width(float age) => age <= HlTune.DashTime ? 1f : Mathf.Clamp01(1f - (age - HlTune.DashTime) / (Life - HlTune.DashTime));
    }

    // The jet-flare streak behind an air dash (kr0's call of 2026-11-02, made readable): two hot twin trails from the mech's back, pink at the
    // head and cyan at the tail, drawn in HDR so they bloom, thinning out after the dash ends. The ground dash keeps its dust. Views only;
    // the head follows the mech view, the tail stays where the dash began and then catches up.
    public sealed class HlDashFx : MonoBehaviour
    {
        sealed class Streak { public LineRenderer A, B; public Vector3 Start, Dir; public float Age = 99; public int Mech; }
        HlRunner runner; HlFeel feel;
        readonly Streak[] pool = new Streak[DashFlare.Pool];
        Material mat; int next;
        readonly Vector3[] bufA = new Vector3[DashFlare.Points], bufB = new Vector3[DashFlare.Points];
        static readonly Color Hot = new Color(1f, 0.55f, 0.78f), Cool = new Color(0.27f, 0.88f, 1f);

        public int Live { get; private set; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            mat = new Material(HlPalette.Neon) { name = "hl dash flare" };
            mat.SetColor("_Back", Color.black); mat.SetFloat("_Hum", 0f); mat.SetFloat("_Intensity", 4.5f);
            for (int i = 0; i < pool.Length; i++)
            {
                var s = new Streak { A = Line("air dash flare a"), B = Line("air dash flare b") };
                pool[i] = s; s.A.gameObject.SetActive(false); s.B.gameObject.SetActive(false);
            }
        }

        LineRenderer Line(string name)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false); lr.sharedMaterial = mat; lr.positionCount = DashFlare.Points; lr.useWorldSpace = true;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.numCapVertices = 3; lr.alignment = LineAlignment.View;
            lr.startColor = Cool; lr.endColor = Hot;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.7f, 0.7f), new Keyframe(1f, 1f));   // tail (0) thin, head (1) full
            return lr;
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }

        public void Clear() { foreach (var s in pool) { s.Age = 99; if (s.A != null) { s.A.gameObject.SetActive(false); s.B.gameObject.SetActive(false); } } Live = 0; }

        // An HlEv.Dash with B = 1. The direction is the mech's velocity (the sim set it before the event left).
        public void OnAirDash(in HlEvent e)
        {
            var raid = runner.Raid;
            if (raid == null || e.A < 0 || e.A >= raid.Mechs.Count) return;
            var m = raid.Mechs[e.A];
            var dir = new Vector3(m.Vx, 0, m.Vz);
            if (dir.sqrMagnitude < 0.01f) dir = new Vector3(Mathf.Sin(m.Leg), 0, Mathf.Cos(m.Leg));
            var s = pool[next]; next = (next + 1) % pool.Length;
            s.Age = 0; s.Mech = e.A; s.Dir = dir.normalized;
            s.Start = new Vector3(e.X, e.Y + raid.Move.EyeHeight * 0.55f, e.Z);
            s.A.gameObject.SetActive(true); s.B.gameObject.SetActive(true);
            // a plume out of the back of the frame, thrown against the dash
            var back = -s.Dir;
            feel.Bursts.Emit(Burst.Jet, s.Start - s.Dir * 1.5f, 14, back, 2.2f);
            if (!FeelSettings.Reduced) feel.Bursts.Emit(Burst.Sparks, s.Start - s.Dir * 2f, 10, back, 1.2f, Hot);
        }

        void LateUpdate()
        {
            if (runner == null || runner.Raid == null) return;
            int live = 0;
            foreach (var s in pool)
            {
                if (s.Age > DashFlare.Life) { if (s.A.gameObject.activeSelf) { s.A.gameObject.SetActive(false); s.B.gameObject.SetActive(false); } continue; }
                s.Age += Time.deltaTime; live++;
                var head = HeadOf(s);
                var tail = Vector3.Lerp(s.Start, head, DashFlare.TailCatchUp(s.Age));
                var span = head - tail;
                if (span.magnitude > DashFlare.MaxLength) tail = head - span.normalized * DashFlare.MaxLength;
                var side = Vector3.Cross(Vector3.up, s.Dir) * 0.9f;
                float flicker = FeelSettings.Reduced ? 1f : 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 60f + s.Mech);
                for (int p = 0; p < DashFlare.Points; p++)
                {
                    float u = p / (float)(DashFlare.Points - 1);
                    var c = Vector3.Lerp(tail, head, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.35f);
                    float spread = (1f - u) * 0.6f + 0.3f;                    // the twin trails fan a little toward the tail
                    bufA[p] = c + side * spread; bufB[p] = c - side * spread;
                }
                float w = DashFlare.Width(s.Age) * flicker;
                s.A.SetPositions(bufA); s.B.SetPositions(bufB);
                s.A.widthMultiplier = s.B.widthMultiplier = 1.5f * w;
            }
            Live = live;
        }

        Vector3 HeadOf(Streak s)
        {
            var raid = runner.Raid;
            if (s.Mech >= 0 && runner.Actors != null && s.Mech < runner.Actors.Mechs.Count)
            {
                var mv = runner.Actors.Mechs[s.Mech];                     // any pilot's streak rides that mech's interpolated view
                var p = Vector3.Lerp(mv.Prev, mv.Cur, runner.Alpha);
                return p + Vector3.up * (raid.Move.EyeHeight * 0.55f);
            }
            var m = raid.Mechs[Mathf.Min(s.Mech, raid.Mechs.Count - 1)];
            return new Vector3(m.X, m.Y + raid.Move.EyeHeight * 0.55f, m.Z);
        }
    }
}
