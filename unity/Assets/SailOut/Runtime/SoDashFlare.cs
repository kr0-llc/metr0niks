using UnityEngine;
using UnityEngine.Rendering;

namespace SailOut
{
    // The air-dash jet-flare streak, ported from Hardlight's HlDashFx (Breaker): two twin trails from the mech's back, pink at the head and
    // cyan at the tail, drawn in HDR so they bloom. The head rides the mech, the tail stays where the dash began and then catches up
    // (smoothstep) as the streak thins to nothing. Pool of 4 (a pair of lines each), life 0.75 s, 8 points, up to 12 m, 60 Hz flicker.
    // Views only: it is given a start and a direction and reads the mech's position.
    public class SoDashFlare : MonoBehaviour
    {
        public const float Life = 0.75f, MaxLength = 12f;
        public const int Points = 8, Pool = 4;
        sealed class Streak { public LineRenderer A, B; public Vector3 Start, Dir; public float Age = 99f; }
        readonly Streak[] pool = new Streak[Pool];
        readonly Vector3[] bufA = new Vector3[Points], bufB = new Vector3[Points];
        Transform mech; float dashTime = 0.4f, lift = 1.7f, scale = 0.45f; int next;
        static readonly Color Hot = new Color(1f, 0.55f, 0.78f), Cool = new Color(0.27f, 0.88f, 1f);

        public static float TailCatchUp(float age, float dashTime) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - dashTime) / (Life - dashTime)));
        public static float Width(float age, float dashTime) => age <= dashTime ? 1f : Mathf.Clamp01(1f - (age - dashTime) / (Life - dashTime));

        public void Init(Transform mechT, float dashSeconds, float height, float sizeScale)
        {
            mech = mechT; dashTime = dashSeconds; lift = height; scale = sizeScale;
            var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoBellE.SoftDot(), color = new Color(3f, 3f, 3f, 1f) };   // HDR tint: it blooms
            for (int i = 0; i < Pool; i++)
            {
                pool[i] = new Streak { A = Line("air dash flare a", m), B = Line("air dash flare b", m) };
                pool[i].A.gameObject.SetActive(false); pool[i].B.gameObject.SetActive(false);
            }
        }

        LineRenderer Line(string n, Material m)
        {
            var lr = new GameObject("Bell-E " + n).AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false); lr.sharedMaterial = m; lr.positionCount = Points; lr.useWorldSpace = true;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.numCapVertices = 3; lr.alignment = LineAlignment.View;
            lr.startColor = Cool; lr.endColor = Hot;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.7f, 0.7f), new Keyframe(1f, 1f));   // tail thin, head full
            return lr;
        }

        public void Fire(Vector3 dir)
        {
            if (!mech) return;
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = mech.forward;
            var s = pool[next]; next = (next + 1) % Pool;
            s.Age = 0f; s.Dir = dir.normalized; s.Start = mech.position + Vector3.up * lift;
            s.A.gameObject.SetActive(true); s.B.gameObject.SetActive(true);
        }

        void OnDestroy() { foreach (var s in pool) if (s != null) { if (s.A) Destroy(s.A.gameObject); if (s.B) Destroy(s.B.gameObject); } }

        void LateUpdate()
        {
            if (!mech) return;
            foreach (var s in pool)
            {
                if (s == null || s.Age > Life) { if (s != null && s.A.gameObject.activeSelf) { s.A.gameObject.SetActive(false); s.B.gameObject.SetActive(false); } continue; }
                s.Age += Time.deltaTime;
                var head = mech.position + Vector3.up * lift;
                var tail = Vector3.Lerp(s.Start, head, TailCatchUp(s.Age, dashTime));
                var span = head - tail; float max = MaxLength * scale * 2f;
                if (span.magnitude > max) tail = head - span.normalized * max;
                var side = Vector3.Cross(Vector3.up, s.Dir) * 0.9f * scale;
                float flicker = SoDroneFx.Reduced ? 1f : 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 60f);
                for (int p = 0; p < Points; p++)
                {
                    float u = p / (float)(Points - 1);
                    var c = Vector3.Lerp(tail, head, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.35f * scale);
                    float spread = (1f - u) * 0.6f + 0.3f;   // the twin trails fan a little toward the tail
                    bufA[p] = c + side * spread; bufB[p] = c - side * spread;
                }
                float w = Width(s.Age, dashTime) * flicker;
                s.A.SetPositions(bufA); s.B.SetPositions(bufB);
                s.A.widthMultiplier = s.B.widthMultiplier = 1.5f * scale * w;
            }
        }
    }
}
