using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The ricochet spray (GDD-D128, kr0 2026-11-16: "the ricochet bullets look weird they should spray back"). One Ricochet event per bolt (up to three per stopped
    // shot, jittered inside a 30 degree cone round the line to the shooter, GDD-D263): the shot arriving is a glint and a spark burst on the shield plates (once per volley), each
    // bolt a short trail fanning out of the plate, and a spark burst on the ground where it dies. Views only; the bolt itself is the sim's orb. Government red.
    // Capped like the sim: at most HlRoster.RicochetMax (24) trails, one pooled line each; reduced effects drop the trails and halve the sparks.

    /// Pure numbers behind the spray; the EditMode tests read them.
    public static class SprayFeel
    {
        public const int MaxBolts = HlRoster.RicochetMax;           // one trail per live red bolt the sim allows
        public const float TrailLife = 0.5f, TrailLength = 3.5f, TrailWidth = 0.3f;
        public const float Speed = HlRoster.RicochetSpeed, Life = HlRoster.RicochetLife;
        public const int PlateSparks = 10, PlateFlares = 2, DeathSparks = 7;

        /// The compass of a bolt, degrees: its direction on the floor plan from the plate toward the point on its line (X2..Z2). The three bolts of a volley differ by the
        /// sim's fixed spread, so the fan is drawn from the event data alone.
        public static float Yaw(in HlEvent e) => Mathf.Atan2(e.X2 - e.X, e.Z2 - e.Z) * Mathf.Rad2Deg;

        public static float Wrap(float deg) { deg %= 360f; if (deg > 180f) deg -= 360f; if (deg < -180f) deg += 360f; return deg; }

        /// The angle between two bolts of a volley in degrees (signed, wrapped).
        public static float Between(in HlEvent a, in HlEvent b) => Wrap(Yaw(b) - Yaw(a));

        public static Vector3 Dir(in HlEvent e) { var d = new Vector3(e.X2 - e.X, e.Y2 - e.Y, e.Z2 - e.Z); return d.sqrMagnitude < 1e-8f ? Vector3.forward : d.normalized; }

        /// The head of a bolt's trail at age seconds, and its tail (TrailLength behind, never behind the plate).
        public static Vector3 Head(Vector3 start, Vector3 dir, float age) => start + dir * (Speed * Mathf.Max(0f, age));
        public static Vector3 Tail(Vector3 start, Vector3 dir, float age) => start + dir * Mathf.Max(0f, Speed * age - TrailLength);

        /// Trail alpha at age: full, then fading to nothing at TrailLife.
        public static float Alpha(float age) => age >= TrailLife ? 0f : 1f - Mathf.Clamp01((age - TrailLife * 0.4f) / (TrailLife * 0.6f));

        /// Seconds from the plate to where the bolt dies: at the first wall on its line within its range, else when its life runs out. wallDist < 0: no wall.
        public static float DeathAge(float wallDist) => wallDist >= 0f && wallDist < Speed * Life ? wallDist / Speed : Life;

        /// A volley is the bolts of one boss in one tick: the plate burst and the glint play once for it.
        public static long VolleyKey(int tick, int boss) => ((long)tick << 20) ^ (uint)boss;

        public static int Sparks(int n, bool reduced) => reduced ? n / 2 : n;
    }

    /// Draws the spray. Pooled, no per-frame allocation after the pool has been touched; cleared on a raid change (EventViewsFx.Clear).
    public sealed class SprayFx : MonoBehaviour
    {
        struct Bolt { public bool On; public Vector3 Start, Dir, Die; public float Age, DieAge, ArriveAge, Dmg; public int Target; public bool Dead; public bool Sparked; }
        readonly Bolt[] bolts = new Bolt[SprayFeel.MaxBolts];
        readonly LineRenderer[] lines = new LineRenderer[SprayFeel.MaxBolts];
        Material mat; HlRunner runner; HlFeel feel; long lastVolley = -1;
        public int Active { get { int n = 0; for (int i = 0; i < bolts.Length; i++) if (bolts[i].On) n++; return n; } }
        public int Volleys { get; private set; }
        public int BoltsSeen { get; private set; }
        public int Dropped { get; private set; }
        public int GroundSparks { get; private set; }
        public int PlateBursts { get; private set; }
        public Vector3 DirOf(int i) => bolts[i].Dir;
        public bool IsOn(int i) => bolts[i].On;

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        public void Clear() { for (int i = 0; i < bolts.Length; i++) Off(i); lastVolley = -1; }

        void Off(int i) { bolts[i].On = false; if (lines[i] != null) lines[i].gameObject.SetActive(false); }

        /// One Ricochet event (one bolt). The first of its volley also plays the plate's spark burst and glint.
        public void OnSim(in HlEvent e, Raid raid)
        {
            BoltsSeen++;
            var start = new Vector3(e.X, e.Y, e.Z); var dir = SprayFeel.Dir(e); bool reduced = FeelSettings.Reduced;
            long key = SprayFeel.VolleyKey(raid != null ? raid.Tick : 0, e.A);
            if (key != lastVolley)
            {
                lastVolley = key; Volleys++;
                if (feel != null)
                {
                    PlateBursts++;
                    feel.Bursts.Emit(Burst.Sparks, start, SprayFeel.Sparks(SprayFeel.PlateSparks, reduced), dir, 1.1f);                       // sparks off the plates, toward the shooter
                    if (!reduced) feel.Bursts.Emit(Burst.RedFlare, start - dir * 0.3f, SprayFeel.PlateFlares, Vector3.zero, 1.6f);              // the glint where the shot arrived
                }
            }
            if (reduced) return;                                   // reduced effects drop the trails; the sim's bolt is still drawn by the actor views
            int slot = -1;
            for (int i = 0; i < bolts.Length; i++) if (!bolts[i].On) { slot = i; break; }
            if (slot < 0) { Dropped++; return; }
            float wall = -1f;
            if (raid != null && raid.District.Ray(start.x, start.y, start.z, dir.x, dir.y, dir.z, SprayFeel.Speed * SprayFeel.Life, out _, out _, out _, out float wd)) wall = wd;
            float td = Vector3.Distance(start, new Vector3(e.X2, e.Y2, e.Z2));
            ref var b = ref bolts[slot];
            b.On = true; b.Dead = false; b.Sparked = false; b.Age = 0f; b.Start = start; b.Dir = dir; b.Dmg = e.V; b.Target = e.B;
            b.DieAge = SprayFeel.DeathAge(wall); b.Die = start + dir * (b.DieAge * SprayFeel.Speed); b.ArriveAge = td / SprayFeel.Speed;
            if (lines[slot] == null) lines[slot] = Make();
            lines[slot].gameObject.SetActive(true);
        }

        /// A bolt that reached its mech: no ground sparks for it (the hit has its own cue).
        public void OnMechHit(in HlEvent e)
        {
            for (int i = 0; i < bolts.Length; i++)
            {
                ref var b = ref bolts[i];
                if (b.On && !b.Dead && b.Target == e.A && Mathf.Abs(b.Age - b.ArriveAge) < 0.3f && Mathf.Abs(b.Dmg - e.V) < 0.5f) { b.Dead = true; b.Sparked = true; return; }
            }
        }

        LineRenderer Make()
        {
            if (mat == null) mat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "spray trail" };
            var lr = new GameObject("bolt trail").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
            lr.sharedMaterial = mat; lr.useWorldSpace = true; lr.positionCount = 2; lr.shadowCastingMode = ShadowCastingMode.Off; lr.alignment = LineAlignment.View;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f)); lr.widthMultiplier = SprayFeel.TrailWidth; lr.numCapVertices = 2;
            return lr;
        }

        void Update() { Tick(Time.deltaTime); }

        public void Tick(float dt)
        {
            for (int i = 0; i < bolts.Length; i++)
            {
                if (!bolts[i].On) continue;
                ref var b = ref bolts[i]; b.Age += dt;
                if (b.Dead) { Off(i); continue; }                                                  // it reached its mech: the hit has its own cue
                if (b.Age >= b.DieAge) { DieSparks(ref b); Off(i); continue; }                      // the wall or the end of its life: sparks where it dies
                if (b.Age >= SprayFeel.TrailLife) { if (lines[i].gameObject.activeSelf) lines[i].gameObject.SetActive(false); continue; }   // the trail is short; the slot lives on for the sparks
                var lr = lines[i];
                lr.SetPosition(0, SprayFeel.Tail(b.Start, b.Dir, b.Age)); lr.SetPosition(1, SprayFeel.Head(b.Start, b.Dir, b.Age));
                var c = HlPalette.GovGlow; c.a = SprayFeel.Alpha(b.Age); lr.startColor = lr.endColor = c;
            }
        }

        void DieSparks(ref Bolt b)
        {
            b.Sparked = true;
            if (feel == null) return;
            GroundSparks++;
            feel.Bursts.Floor(b.Die.y - 0.4f);
            feel.Bursts.Emit(Burst.Sparks, b.Die, SprayFeel.Sparks(SprayFeel.DeathSparks, FeelSettings.Reduced), Vector3.up, 0.8f);
        }

        void OnDestroy() { if (mat != null) { if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat); } }
    }
}
