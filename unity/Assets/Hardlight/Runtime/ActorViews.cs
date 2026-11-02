using System.Collections.Generic;
using Hardlight.Sim;
using InkPoc.Render;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = InkPoc.Ink;

namespace Hardlight.Runtime
{
    // The mechs (InkPoc's Breaker, scaled to 10 m and driven by sim state), inked drones and walkers, drone orbs,
    // scrap cubes, minigun tracers and the marks over the last enemies. Positions are smoothed between ticks.
    // Plain views: the juicer adds hit-stop, shake and bursts in Runtime/Feel.
    public sealed class ActorViews : MonoBehaviour
    {
        public const float BreakerHeight = 3.7f;              // the PoC Breaker's built height
        public static float MechScale => HlTune.MechHeight / BreakerHeight;

        Raid raid;
        public readonly List<MechView> Mechs = new List<MechView>();
        readonly Dictionary<int, EnemyView> enemies = new Dictionary<int, EnemyView>();
        readonly List<Transform> orbs = new List<Transform>(), scraps = new List<Transform>(), podCrates = new List<Transform>(), podBeams = new List<Transform>();
        Material podRepairMat, podClockMat, podBeamMat; Mesh cyl;
        readonly List<(LineRenderer lr, float t)> tracers = new List<(LineRenderer, float)>();
        Material orbMat, scrapMat, tracerMat, markMat;
        Mesh cube, sphere;

        public sealed class MechView
        {
            public InkPoc.Breaker Breaker; public Vector3 Prev, Cur; public float PrevAim, CurAim;
        }

        public void Init(Raid r)
        {
            raid = r;
            if (orbMat == null)
            {
                orbMat = PInk.Glow(Feel.HlPalette.GovGlow, 3f, Feel.HlPalette.GovGlow);   // juicer hook: government shots are red
                scrapMat = PInk.Glow(PInk.Hex("7ff0ff"), 1.6f, PInk.Cyan);
                podRepairMat = PInk.Glow(PInk.Cyan, 1.4f, PInk.Cyan); podClockMat = PInk.Glow(PInk.Pink, 1.4f, PInk.Pink);
                podBeamMat = InkVolumeFactory.Blob(PInk.Cyan * 2f, 0f, 0f);
                var tc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cyl = tc.GetComponent<MeshFilter>().sharedMesh; Destroy(tc);
                tracerMat = InkVolumeFactory.Blob(PInk.Hex("ffd9a8") * 2f, 1f, 0f);
                markMat = PInk.Glow(PInk.Orange, 2.5f, PInk.Orange);
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = tmp.GetComponent<MeshFilter>().sharedMesh; Destroy(tmp);
                tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere = tmp.GetComponent<MeshFilter>().sharedMesh; Destroy(tmp);
            }
            foreach (var m in Mechs) if (m.Breaker) Destroy(m.Breaker.gameObject);
            Mechs.Clear();
            foreach (var e in enemies.Values) if (e) Destroy(e.gameObject);
            enemies.Clear();
            foreach (var m in r.Mechs)
            {
                var b = InkPoc.Breaker.Build(transform);
                b.transform.localScale = Vector3.one * MechScale;
                foreach (var rend in b.GetComponentsInChildren<Renderer>()) rend.shadowCastingMode = ShadowCastingMode.On;
                var p = new Vector3(m.X, m.Y, m.Z);
                Mechs.Add(new MechView { Breaker = b, Prev = p, Cur = p, PrevAim = m.Aim, CurAim = m.Aim });
                b.transform.position = p;
            }
        }

        // After every tick: shift current to previous and read the new state.
        public void Capture()
        {
            for (int i = 0; i < Mechs.Count; i++)
            {
                var m = raid.Mechs[i]; var v = Mechs[i];
                v.Prev = v.Cur; v.Cur = new Vector3(m.X, m.Y, m.Z); v.PrevAim = v.CurAim; v.CurAim = m.Aim;
            }
            foreach (var e in raid.Enemies)
            {
                if (!enemies.TryGetValue(e.Id, out var ev)) { ev = EnemyView.Make(transform, e); enemies[e.Id] = ev; }
                ev.Capture(e);
            }
            // views of enemies the sim has removed
            List<int> gone = null;
            foreach (var kv in enemies) { bool alive = false; foreach (var e in raid.Enemies) if (e.Id == kv.Key) { alive = true; break; } if (!alive) (gone ??= new List<int>()).Add(kv.Key); }
            if (gone != null) foreach (int id in gone) { if (enemies[id]) Destroy(enemies[id].gameObject); enemies.Remove(id); }
        }

        public void OnEvent(in HlEvent e)
        {
            if (e.Type == HlEv.Shot) Tracer(new Vector3(e.X, e.Y, e.Z), new Vector3(e.X2, e.Y2, e.Z2));
            else if (e.Type == HlEv.MechDead && e.A < Mechs.Count && Mechs[e.A].Breaker)
            {
                var t = Mechs[e.A].Breaker.transform; t.localRotation = Quaternion.Euler(0, t.eulerAngles.y, 70); // knocked over; the juicer owns the wreck
            }
        }

        public void Render(float alpha)
        {
            if (raid == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var m = raid.Mechs[i]; var v = Mechs[i]; var b = v.Breaker;
                if (m.Dead) { b.enabled = false; continue; }
                b.transform.position = Vector3.Lerp(v.Prev, v.Cur, alpha);
                // the Breaker animates in its own (unscaled) units: twice the local velocity with twice the stride length
                // gives a full 30 degree swing at 8 m/s and a step of about 4 m, so the feet stay locked to the ground
                b.velocity = new Vector3(m.Vx, m.Vy, m.Vz) / MechScale * 2f;
                b.StrideLength = 3f;
                b.aimYaw = Mathf.LerpAngle(v.PrevAim, v.CurAim, alpha) * Mathf.Rad2Deg;
                b.aimPitch = -m.AimPitch * Mathf.Rad2Deg;
                b.firing = m.Firing;
                b.grounded = m.Grounded;
                b.jetting = m.JetT > 0;
                b.charge = m.Ring >= 0 ? Mathf.Clamp01(m.Ring / HlTune.RingTarget) : Mathf.MoveTowards(b.charge, 0, 6 * dt);
                b.strike = Mathf.Clamp01(m.PileT / 0.4f);
            }
            foreach (var ev in enemies.Values) ev.Render(alpha);
            Sync(orbs, raid.Orbs.Count, orbMat, sphere, 1.1f);
            for (int i = 0; i < raid.Orbs.Count; i++) { var o = raid.Orbs[i]; orbs[i].position = new Vector3(o.X + o.Vx * HlTune.Dt * alpha, o.Y + o.Vy * HlTune.Dt * alpha, o.Z + o.Vz * HlTune.Dt * alpha); }
            // drop pods (M2): a beam marks where one lands, then the crate falls in over the 3 s marker
            Sync(podCrates, raid.Pods.Count, podRepairMat, cube, 2.6f);
            Sync(podBeams, raid.Pods.Count, podBeamMat, cyl, 1f);
            for (int i = 0; i < raid.Pods.Count; i++)
            {
                var o = raid.Pods[i];
                float fall = o.Landed ? 0f : o.T * o.T * 6f;
                podCrates[i].position = new Vector3(o.X, o.Y + 1.3f + fall, o.Z);
                podCrates[i].rotation = Quaternion.Euler(0, Time.time * 40f, 0);
                podCrates[i].GetComponent<MeshRenderer>().sharedMaterial = o.Type == PodType.Repair ? podRepairMat : podClockMat;
                podBeams[i].gameObject.SetActive(!o.Landed);
                podBeams[i].position = new Vector3(o.X, o.Y + 20f, o.Z); podBeams[i].localScale = new Vector3(0.4f, 20f, 0.4f);
            }
            Sync(scraps, raid.Scraps.Count, scrapMat, cube, 0.7f);
            for (int i = 0; i < raid.Scraps.Count; i++)
            {
                var s = raid.Scraps[i]; var t = scraps[i];
                t.position = new Vector3(s.X, s.Y + 0.35f + (s.Settled ? Mathf.Sin(Time.time * 3 + i) * 0.15f : 0), s.Z);
                t.rotation = Quaternion.Euler(30, Time.time * 90 + i * 37, 15);
            }
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                var (lr, t) = tracers[i]; t -= dt;
                if (t <= 0) { lr.gameObject.SetActive(false); tracers.RemoveAt(i); free.Push(lr); continue; }
                lr.widthMultiplier = 0.35f * t / 0.07f; tracers[i] = (lr, t);
            }
        }

        void Sync(List<Transform> pool, int n, Material m, Mesh mesh, float size)
        {
            while (pool.Count < n)
            {
                var go = new GameObject("bit");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * size;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
                pool.Add(go.transform);
            }
            for (int i = 0; i < pool.Count; i++) pool[i].gameObject.SetActive(i < n);
        }

        readonly Stack<LineRenderer> free = new Stack<LineRenderer>();

        void Tracer(Vector3 a, Vector3 b)
        {
            var lr = free.Count > 0 ? free.Pop() : null;
            if (lr == null)
            {
                lr = new GameObject("tracer").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false);
                lr.sharedMaterial = tracerMat; lr.positionCount = 2; lr.shadowCastingMode = ShadowCastingMode.Off;
            }
            lr.gameObject.SetActive(true);
            lr.SetPosition(0, a); lr.SetPosition(1, b);
            tracers.Add((lr, 0.07f));
        }

        public IEnumerable<EnemyView> EnemyViews => enemies.Values;
        public Material MarkMat => markMat;
    }

    // An inked enemy: the police walker (white and blue, cyan visor) or the riot drone (white disc, orange lamp),
    // after the PoC's dummies, sized to the sim. Flashes on hits, tilts in a stagger, a mark ring when it is one of the last.
    public sealed class EnemyView : MonoBehaviour
    {
        public int Id; public EnemyKind Kind; public bool Elite;
        Vector3 prev, cur; float prevHead, curHead;
        public Enemy Last;
        Transform body, head, legL, legR, mark, tell;
        readonly List<Material> mats = new List<Material>();
        float phase;

        Material M(Color c, bool glow = false)
        {
            var src = glow ? PInk.Glow(c, 2.2f, PInk.Orange) : PInk.Mat(c, PInk.Orange);
            var m = new Material(src); mats.Add(m); return m;
        }

        public static EnemyView Make(Transform parent, Enemy e)
        {
            var go = new GameObject(e.Kind == EnemyKind.Drone ? "drone" : e.Elite ? "elite walker" : "walker");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<EnemyView>();
            v.Id = e.Id; v.Kind = e.Kind; v.Elite = e.Elite;
            if (e.Kind == EnemyKind.Drone) v.BuildDrone(e.R); else v.BuildWalker(e.H);
            v.cur = v.prev = new Vector3(e.X, e.Y, e.Z); v.curHead = v.prevHead = e.Head;
            return v;
        }

        void BuildWalker(float h)
        {
            // juicer hook: government units are red (kr0, 2026-11-02); an Elite keeps an amber trim
            var white = M(Feel.HlPalette.GovRed); var blue = M(Elite ? Feel.HlPalette.EliteTrim : Feel.HlPalette.GovRedDeep); var dark = M(Feel.HlPalette.GovDark);
            var visor = M(Feel.HlPalette.GovGlow, true);
            var root = PInk.Pivot(transform, "scale", Vector3.zero);
            root.localScale = Vector3.one * (h / 3.2f);
            body = PInk.Pivot(root, "Body", new Vector3(0, 1.9f, 0));
            PInk.Box(body, Vector3.zero, new Vector3(1.9f, 1.4f, 1.4f), white);
            PInk.Box(body, new Vector3(0, -0.55f, 0), new Vector3(1.5f, 0.35f, 1.2f), blue);
            PInk.Box(body, new Vector3(0, 0.1f, 0.72f), new Vector3(1.2f, 0.7f, 0.1f), M(Feel.HlPalette.GovDark));
            PInk.Box(body, new Vector3(0, -0.2f, 0.95f), new Vector3(1.7f, 0.5f, 0.3f), dark);   // ram plow
            head = PInk.Pivot(body, "Head", new Vector3(0, 0.95f, 0.1f));
            PInk.Box(head, Vector3.zero, new Vector3(1.0f, 0.6f, 0.85f), white);
            PInk.Box(head, new Vector3(0, 0.02f, 0.43f), new Vector3(0.8f, 0.2f, 0.06f), visor);
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Box(body, new Vector3(s * 1.15f, 0.3f, 0), new Vector3(0.55f, 0.6f, 0.8f), white);
                PInk.Ball(body, new Vector3(s * 1.15f, -0.1f, 0), Vector3.one * 0.45f, blue);
                PInk.Box(body, new Vector3(s * 1.2f, -0.6f, 0.25f), new Vector3(0.45f, 0.8f, 0.5f), white);
            }
            legL = Leg(root, -1, white, blue, dark); legR = Leg(root, 1, white, blue, dark);
            tell = PInk.Pivot(body, "tell", new Vector3(0, 1.6f, 0));
            PInk.Ball(tell, Vector3.zero, Vector3.one * 0.5f, M(Feel.HlPalette.GovGlow, true));
            tell.gameObject.SetActive(false);
            Mark(h + 2f);
        }

        Transform Leg(Transform root, int s, Material white, Material blue, Material dark)
        {
            var hip = PInk.Pivot(root, "Leg", new Vector3(s * 0.55f, 1.25f, 0));
            PInk.Ball(hip, Vector3.zero, Vector3.one * 0.42f, blue);
            PInk.Box(hip, new Vector3(0, -0.45f, 0), new Vector3(0.4f, 0.7f, 0.45f), dark);
            PInk.Box(hip, new Vector3(0, -0.95f, 0.05f), new Vector3(0.55f, 0.55f, 0.6f), white);
            PInk.Box(hip, new Vector3(0, -1.2f, 0.15f), new Vector3(0.65f, 0.12f, 0.85f), blue);
            return hip;
        }

        void BuildDrone(float r)
        {
            var white = M(Feel.HlPalette.GovRed); var blue = M(Feel.HlPalette.GovDark); var lamp = M(Feel.HlPalette.GovGlow, true);   // juicer hook: red
            var root = PInk.Pivot(transform, "scale", Vector3.zero);
            root.localScale = Vector3.one * (r * 1.4f);   // drawn at the sim's hit radius (Raid.HitRadius) so it reads at range
            body = PInk.Pivot(root, "Body", Vector3.zero);
            PInk.Ball(body, Vector3.zero, new Vector3(1.3f, 0.8f, 1.3f), white);
            PInk.Cyl(body, new Vector3(0, -0.1f, 0), 1.35f, 0.18f, blue);
            PInk.Ball(body, new Vector3(0, -0.05f, 0.6f), Vector3.one * 0.3f, lamp);
            for (int i = 0; i < 4; i++)
            {
                var arm = PInk.Pivot(body, "Arm", Vector3.zero, new Vector3(0, 45 + i * 90, 0));
                PInk.Box(arm, new Vector3(0, 0.1f, 1.0f), new Vector3(0.15f, 0.12f, 1.1f), blue);
                PInk.Cyl(arm, new Vector3(0, 0.2f, 1.55f), 0.8f, 0.05f, M(Feel.HlPalette.GovRedDeep));
            }
            PInk.Cyl(body, new Vector3(0, -0.55f, 0.2f), 0.18f, 0.5f, M(PInk.Hex("3a4058")), new Vector3(70, 0, 0));
            Mark(r * 2.2f);
        }

        void Mark(float y)
        {
            mark = new GameObject("mark").transform;
            mark.SetParent(transform, false);
            mark.localPosition = new Vector3(0, y, 0);
            var lr = mark.gameObject.AddComponent<LineRenderer>();
            lr.sharedMaterial = PInk.Glow(PInk.Orange, 2.6f, PInk.Orange);
            lr.loop = true; lr.useWorldSpace = false; lr.positionCount = 3; lr.widthMultiplier = 0.35f;
            lr.SetPosition(0, new Vector3(-1.4f, 1.6f, 0)); lr.SetPosition(1, new Vector3(1.4f, 1.6f, 0)); lr.SetPosition(2, new Vector3(0, 0, 0));
            lr.shadowCastingMode = ShadowCastingMode.Off;
            mark.gameObject.SetActive(false);
        }

        public void Capture(Enemy e)
        {
            Last = e; prev = cur; prevHead = curHead;
            cur = new Vector3(e.X, e.Y, e.Z); curHead = e.Head;
        }

        public void Render(float alpha)
        {
            if (Last == null) return;
            var e = Last;
            transform.position = Vector3.Lerp(prev, cur, alpha);
            transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(prevHead, curHead, alpha) * Mathf.Rad2Deg, 0);
            float flash = Mathf.Clamp01(e.Flash / 0.12f);
            foreach (var m in mats) m.SetFloat("_Flash", flash * 0.8f);
            float t = Time.time + Id;
            float stag = e.Stag > 0 ? 1 : 0;
            if (Kind == EnemyKind.Drone)
                body.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6f + stag * 25f + (e.KnockT > 0 ? 30 : 0), 0, Mathf.Cos(t * 1.1f) * 6f);
            else
            {
                float speed = new Vector2(e.Vx, e.Vz).magnitude;
                if (e.State == EState.Charge) speed = HlTune.WalkerChargeSpeed;
                phase += speed * Time.deltaTime * 0.9f;
                float sw = Mathf.Sin(phase) * Mathf.Clamp01(speed / 2f) * 28f;
                legL.localRotation = Quaternion.Euler(sw, 0, 0); legR.localRotation = Quaternion.Euler(-sw, 0, 0);
                float lean = e.State == EState.Tell ? -12f : e.State == EState.Charge ? 18f : 0f;
                body.localRotation = Quaternion.Euler(lean - stag * 22f + Mathf.Sin(t * 9f) * stag * 6f, 0, 0);
                tell.gameObject.SetActive(e.State == EState.Tell || e.State == EState.Charge);
            }
            mark.gameObject.SetActive(e.Marked);
            if (e.Marked) mark.localRotation = Quaternion.Euler(0, Time.time * 120f, 0);
        }
    }
}
