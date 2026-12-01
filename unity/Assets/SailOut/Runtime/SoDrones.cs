using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // The Uplink run's Orb_01 drones (kr0 2026-12-01; GDD: the Uplink raid has no waves): the stream director (GDD, The Uplink raid, The stream),
    // solo at tuning 1 and Alert Level 0, riot drones only: credits 1 a second from 5, groups of up to 3 for 10 each, alive cap 2/3/4 by splices,
    // the opener (2 drones 40 to 60 m ahead of the insertion in sight, first try at 15 s). Splice responses are R-4's. They hunt Bell-E and shoot her
    // through SoHealth.Player.Damage. At 0 armour the Uplink run fails (SoUplinkMission.Fail) and R starts it again.
    // Wire it with SoDrones.Install(rig, spots, orbPrefab) from the Uplink scene builder.
    public class SoDrones : MonoBehaviour
    {
        public static SoDrones Instance;
        public static readonly int LevelMask = ~((1 << 2) | (1 << SoDrone.Layer));   // what blocks a drone's sight and flight: everything but the mech and drones

        public SoMech Mech;
        public SoUplinkMission Mission;
        public Vector3[] Spots;                 // air spots over the streets, map metres
        public GameObject Template;             // an inactive Orb_01 under this object
        public bool Enabled = true;
        public float Scale = 2.2f, ModelYaw = 0f;
        public float OrbDamage = 7f, OrbSpeed = 38f;
        public int Kills { get; private set; }

        class Orb { public GameObject Go; public TrailRenderer Trail; public Vector3 Pos, Vel; public float Life; public bool Live; }
        readonly List<Orb> orbs = new List<Orb>();
        readonly Stack<Orb> freeOrbs = new Stack<Orb>();
        Mesh orbMesh; Material orbMat;
        ParticleSystem pop;
        Material fxMat;
        int runId = -1;
        float hit, banner;
        string failText;

        // The stream director (GDD: The stream) at tuning 1, Alert Level 0, one pilot: base 1.0 x A 1 x N 1 credits a second.
        public const float CreditRate = 1f, StartCredits = 5f, DroneCost = 10f, FirstTry = 15f, TryAfterGroup = 6f, TryAfterEmpty = 10f;
        public const int GroupMax = 3;
        public float Credits { get; private set; }
        public float NextTry { get; private set; }          // seconds to the next try
        public bool StreamOn { get; private set; }
        bool opener;
        Vector3 insertPos, insertFwd;
        static float CreditCap => Mathf.Max(60f, DroneCost);
        static System.Reflection.FieldInfo fBeacons, fDone, fBase;

        public static int Alive => SoDrone.All.Count;

        // Stream units alive (splice responses, R-4's, do not count) and the pilot's cap: 2 until the first splice, 3 until the third, 4 after.
        public static int StreamAlive { get { int n = 0; foreach (var d in SoDrone.All) if (d && !d.Response && !d.Lifting && !d.Dead) n++; return n; } }
        public int Cap => Mission ? (Mission.Spliced < 1 ? 2 : Mission.Spliced < 3 ? 3 : 4) : 2;

        // R-5 calls this at the activation: the stream's units lift off paying nothing, its credits clear, nothing lands until the next run.
        public void StopStream()
        {
            StreamOn = false; Credits = 0f;
            foreach (var d in SoDrone.All.ToArray()) if (d && !d.Response) d.LiftOff();
        }

        // Claude calls this from the Uplink scene builder, in the edit session. rig: the mech rig (SoMech, SoBellE, SoHud on it or its children);
        // spots: air spawn spots; orbPrefab: the pack's Orb_01.prefab (an editor-time reference; the instance is stored inactive in the scene).
        public static SoDrones Install(GameObject rig, Vector3[] spots, GameObject orbPrefab)
        {
            var mech = rig.GetComponentInChildren<SoMech>(true);
            var d = rig.GetComponent<SoDrones>(); if (!d) d = rig.AddComponent<SoDrones>();
            d.Mech = mech;
            d.Spots = spots ?? new Vector3[0];
            if (mech && !mech.GetComponent<SoHealth>()) mech.gameObject.AddComponent<SoHealth>();
            if (d.Template) Object.DestroyImmediate(d.Template);
            if (orbPrefab)
            {
                var t = (GameObject)Object.Instantiate(orbPrefab, rig.transform);
                t.name = "Orb_01 template"; t.SetActive(false);
                d.Template = t;
            }
            return d;
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (!Mech) Mech = GetComponentInChildren<SoMech>(true) ?? FindFirstObjectByType<SoMech>();
            Mission = FindFirstObjectByType<SoUplinkMission>();
            Physics.IgnoreLayerCollision(SoDrone.Layer, 2, true);
            Physics.IgnoreLayerCollision(SoDrone.Layer, SoDrone.Layer, true);
            if (Template)
            {
                foreach (var r in Template.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("SM_Missile"))
                    {
                        if (r is SkinnedMeshRenderer sk) orbMesh = sk.sharedMesh;
                        else { var mf = r.GetComponent<MeshFilter>(); if (mf) orbMesh = mf.sharedMesh; }
                        if (orbMesh) break;
                    }
            }
            orbMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.25f, 0.6f) };
            fxMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoBellE.SoftDot() };
            BuildPop();
            if (SoHealth.Player) SoHealth.Player.OnDamage += OnDamage;
        }

        void OnDamage(float amount, Vector3 from)
        {
            hit = Mathf.Min(1f, hit + 0.45f);
            var ch = Mech && Mech.View ? Mech.View.GetComponent<SoChaseCam>() : null;
            if (ch) ch.Shake(0.12f, 0.12f);
        }

        bool Running => Enabled && Mission && Mission.Running && Mech && SoHealth.Player;

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            if (!Mission) Mission = FindFirstObjectByType<SoUplinkMission>();
            float dt = Time.deltaTime;
            hit = Mathf.Max(0f, hit - dt * 1.6f); banner -= dt;
            StepOrbs(dt);
            if (!Mission || !SoHealth.Player) return;

            if (Mission.RunId != runId) NewRun();
            if (!Mission.Running) { if (Mission.Over && failText == null && SoDrone.All.Count > 0) ClearDrones(true); return; }
            if (!Enabled) return;

            if (SoHealth.Player.Down) { Mission.Fail("BELL-E DOWN"); failText = "BELL-E DOWN"; banner = 999f; return; }

            if (!StreamOn) return;
            Credits = Mathf.Min(CreditCap, Credits + CreditRate * dt);
            NextTry -= dt;
            if (NextTry <= 0f) Try();
        }

        void NewRun()
        {
            runId = Mission.RunId; failText = null; banner = 0f; Kills = 0;
            ClearDrones(false);
            foreach (var o in orbs) if (o.Live) Recycle(o);
            SoHealth.Player.Hp = SoHealth.Player.Max;
            StreamOn = true; Credits = StartCredits; NextTry = FirstTry; opener = true;
            insertPos = Mech.transform.position; insertFwd = Mech.transform.forward; insertFwd.y = 0f;
            if (insertFwd.sqrMagnitude < 0.01f) insertFwd = Vector3.forward;
            insertFwd.Normalize();
        }

        // One director try: pick (the riot drone is the only unit), land a group at one spot, pay for each, set the next try.
        // The first try is the opener: exactly 2 drones (it pays 2 x 10, the 5 start credits plus 15 s of income) in sight of the insertion.
        void Try()
        {
            int room = Cap - StreamAlive;
            bool wasOpener = opener; opener = false;
            int n = wasOpener ? 2 : Mathf.Min(GroupMax, room, Mathf.FloorToInt(Credits / DroneCost));
            if (n <= 0 || Credits < DroneCost * n || room < n) { NextTry = TryAfterEmpty; return; }
            var spot = wasOpener ? OpenerSpot() : GroupSpot();
            LandGroup(spot, n, wasOpener);
            Credits -= DroneCost * n;
            NextTry = TryAfterGroup;
        }

        // ------------------------------------------------------------------ landing spots (raycast samples: ground under a candidate, sight from an eye point)

        struct Cand { public Vector3 Pos; public bool Seen; }

        // 40 samples in a cone (half angle) around dir, min..max metres from origin; each needs open air (no geometry in a 2.5 m sphere).
        List<Cand> Sample(Vector3 origin, Vector3 dir, float half, float min, float max, Vector3 eye)
        {
            var list = new List<Cand>();
            for (int i = 0; i < 40; i++)
            {
                var d = Quaternion.Euler(0f, Random.Range(-half, half), 0f) * dir;
                var xz = origin + d * Random.Range(min, max);
                float y = origin.y + 8f;
                if (Physics.Raycast(new Vector3(xz.x, origin.y + 150f, xz.z), Vector3.down, out var g, 400f, LevelMask, QueryTriggerInteraction.Ignore))
                    y = Mathf.Clamp(g.point.y + 9f, origin.y + 4f, origin.y + 25f);
                var pos = new Vector3(xz.x, y, xz.z);
                if (Physics.CheckSphere(pos, 2.5f, LevelMask, QueryTriggerInteraction.Ignore)) continue;
                list.Add(new Cand { Pos = pos, Seen = !Physics.Linecast(eye, pos, LevelMask, QueryTriggerInteraction.Ignore) });
            }
            return list;
        }

        // The opener: 40 to 60 m ahead of the insertion, in sight of it (and not within 30 m of the mech).
        Vector3 OpenerSpot()
        {
            var eye = insertPos + Vector3.up * 2.6f;
            for (float half = 35f; half <= 90f; half += 55f)
            {
                var seen = Sample(insertPos, insertFwd, half, 40f, 60f, eye).FindAll(c => c.Seen && Flat(c.Pos, Mech.transform.position) >= 30f);
                if (seen.Count > 0) return seen[Random.Range(0, seen.Count)].Pos;
            }
            return insertPos + insertFwd * 50f + Vector3.up * 12f;
        }

        // A group: one spot 35 to 60 m from the pilot, within 60 degrees of the way to the next unspliced relay (or the terminal), at least 30 m from the mech,
        // out of sight when such a spot exists, else in sight.
        Vector3 GroupSpot()
        {
            var p = Mech.transform.position;
            var dir = Goal() - p; dir.y = 0f;
            dir = dir.sqrMagnitude < 1f ? Mech.transform.forward : dir.normalized;
            var all = Sample(p, dir, 60f, 35f, 60f, p + Vector3.up * 2.6f).FindAll(c => Flat(c.Pos, p) >= 30f);
            var hidden = all.FindAll(c => !c.Seen);
            var pick = hidden.Count > 0 ? hidden : all;
            return pick.Count > 0 ? pick[Random.Range(0, pick.Count)].Pos : p + dir * 45f + Vector3.up * 12f;
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        // The next goal: the nearest relay not spliced yet, else the terminal. The mission keeps its beacons private, so read them once through reflection.
        Vector3 Goal()
        {
            var p = Mech.transform.position; var best = Mission.Terminal; float bd = float.MaxValue; bool any = false;
            try
            {
                if (fBeacons == null)
                {
                    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    var bt = typeof(SoUplinkMission).GetNestedType("Beacon", System.Reflection.BindingFlags.NonPublic);
                    fBeacons = typeof(SoUplinkMission).GetField("beacons", F); fDone = bt.GetField("Done"); fBase = bt.GetField("Base");
                }
                foreach (var b in (System.Collections.IEnumerable)fBeacons.GetValue(Mission))
                {
                    if ((bool)fDone.GetValue(b)) continue;
                    var at = (Vector3)fBase.GetValue(b); float d = Flat(at, p);
                    if (d < bd) { bd = d; best = at; any = true; }
                }
            }
            catch { }
            return any ? best : Mission.Terminal;
        }

        // n drones on a 4 m ring round the spot, the first on the pilot's side; the opener's hold their fire for 4 s (the drone default).
        void LandGroup(Vector3 spot, int n, bool isOpener)
        {
            var p = Mech.transform.position;
            float a0 = Mathf.Atan2(p.x - spot.x, p.z - spot.z) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                var at = spot + Quaternion.Euler(0f, a0 + i * 360f / n, 0f) * Vector3.forward * 4f;
                if (Physics.CheckSphere(at, 1.5f, LevelMask, QueryTriggerInteraction.Ignore)) at.y += 8f;
                SpawnAt(at, false);
            }
        }

        public void ClearDrones(bool pops)
        {
            foreach (var d in SoDrone.All.ToArray()) if (d) { if (pops) d.Die(); else Destroy(d.gameObject); }
        }

        // ------------------------------------------------------------------ spawning

        // A spot from the list between min and max metres from Bell-E (preferring one in front when asked); a ring spot when none fit.
        Vector3 PickSpot(float min, float max, Vector3 prefer)
        {
            var p = Mech.transform.position;
            var good = new List<Vector3>();
            if (Spots != null)
                foreach (var s in Spots)
                {
                    float d = Vector2.Distance(new Vector2(s.x, s.z), new Vector2(p.x, p.z));
                    if (d < min || d > max) continue;
                    if (prefer.sqrMagnitude > 0.1f && Vector3.Dot(new Vector3(s.x - p.x, 0f, s.z - p.z).normalized, new Vector3(prefer.x, 0f, prefer.z).normalized) < 0.3f) continue;
                    good.Add(s);
                }
            if (good.Count > 0) return good[Random.Range(0, good.Count)];
            var dir = prefer.sqrMagnitude > 0.1f ? new Vector3(prefer.x, 0f, prefer.z).normalized : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            return p + dir * Mathf.Min(max, (min + max) * 0.5f) + Vector3.up * 10f;
        }

        public SoDrone SpawnAt(Vector3 at, bool response)
        {
            if (!Template) return null;
            var go = new GameObject("Orb drone");
            go.layer = SoDrone.Layer;
            go.transform.position = at;
            if (Mech) go.transform.rotation = Quaternion.LookRotation(new Vector3(Mech.transform.position.x - at.x, 0f, Mech.transform.position.z - at.z) + Vector3.forward * 0.001f);
            var m = Instantiate(Template, go.transform);
            m.SetActive(true);
            m.transform.localScale = Vector3.one * Scale;
            m.transform.localPosition = Vector3.down * 0.62f * Scale;   // the model's pivot is its base; centre it on the root
            m.transform.localRotation = Quaternion.identity;
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            var anim = m.GetComponent<Animator>();
            if (anim) { anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            var col = go.AddComponent<SphereCollider>(); col.radius = 0.8f * Scale * 0.65f + 0.2f;
            var d = go.AddComponent<SoDrone>();
            d.Response = response;
            d.Setup(anim, ModelYaw);
            return d;
        }

        // ------------------------------------------------------------------ the drones' orbs (the pack's missile mesh, pink)

        public void Fire(SoDrone from, Vector3 at, Vector3 target, Vector3 targetVel)
        {
            var o = freeOrbs.Count > 0 ? freeOrbs.Pop() : MakeOrb();
            float t = Vector3.Distance(at, target) / OrbSpeed;
            var aim = target + new Vector3(targetVel.x, 0f, targetVel.z) * t * 0.5f;   // half the lead: a moving mech can dodge
            var dir = (aim - at).normalized;
            o.Pos = at; o.Vel = dir * OrbSpeed; o.Life = 3f; o.Live = true;
            o.Go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir));
            o.Go.SetActive(true); if (o.Trail) o.Trail.Clear();
        }

        Orb MakeOrb()
        {
            var go = new GameObject("Drone orb"); go.layer = 2; go.transform.SetParent(transform, false);
            if (orbMesh)
            {
                var v = new GameObject("mesh"); v.layer = 2; v.transform.SetParent(go.transform, false);
                v.AddComponent<MeshFilter>().sharedMesh = orbMesh;
                var r = v.AddComponent<MeshRenderer>(); r.sharedMaterial = orbMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                v.transform.localScale = Vector3.one * 6f;
            }
            else
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(s.GetComponent<Collider>());
                s.layer = 2; s.transform.SetParent(go.transform, false); s.transform.localScale = Vector3.one * 0.7f;
                s.GetComponent<Renderer>().sharedMaterial = orbMat;
            }
            var tr = go.AddComponent<TrailRenderer>();
            tr.material = fxMat; tr.time = 0.25f; tr.widthMultiplier = 0.5f; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.25f, 0.6f), 0.3f), new GradientColorKey(new Color(0.5f, 0.1f, 0.3f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g; tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            var l = new GameObject("light").AddComponent<Light>(); l.transform.SetParent(go.transform, false);
            l.type = LightType.Point; l.range = 7f; l.intensity = 3f; l.color = new Color(1f, 0.3f, 0.65f); l.shadows = LightShadows.None;
            var orb = new Orb { Go = go, Trail = tr };
            orbs.Add(orb);
            return orb;
        }

        void Recycle(Orb o) { o.Live = false; o.Go.SetActive(false); freeOrbs.Push(o); }

        void StepOrbs(float dt)
        {
            if (!Mech || !SoHealth.Player) return;
            var feet = Mech.transform.position;
            foreach (var o in orbs)
            {
                if (!o.Live) continue;
                var step = o.Vel * dt; float len = step.magnitude;
                o.Life -= dt;
                // Bell-E: a 3 m tall column from her feet
                var a = feet + Vector3.up * 0.6f; var b = feet + Vector3.up * 3.8f;
                var ab = b - a; float k = Mathf.Clamp01(Vector3.Dot(o.Pos - a, ab) / ab.sqrMagnitude);
                if (Vector3.Distance(o.Pos, a + ab * k) < 1.7f && !SoHealth.Player.Down)
                {
                    SoHealth.Player.Damage(OrbDamage, o.Pos); Pop(o.Pos, true); Recycle(o); continue;
                }
                if (len > 0f && Physics.SphereCast(o.Pos, 0.3f, step / len, out var h, len, LevelMask, QueryTriggerInteraction.Ignore))
                { Pop(h.point, true); Recycle(o); continue; }
                o.Pos += step; o.Go.transform.position = o.Pos;
                if (o.Life <= 0f) Recycle(o);
            }
        }

        // ------------------------------------------------------------------ pop (death and impact): one world-space particle burst

        void BuildPop()
        {
            var go = new GameObject("drone pop"); go.transform.SetParent(transform, false);
            pop = go.AddComponent<ParticleSystem>();
            var main = pop.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f); main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 1.2f); main.gravityModifier = 0.8f; main.maxParticles = 400;
            var em = pop.emission; em.enabled = false;
            var sh = pop.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
            var col = pop.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.3f, 0.65f), 0.4f), new GradientColorKey(new Color(0.4f, 0.05f, 0.25f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = fxMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Pop(Vector3 at, bool small)
        {
            if (pop) { var ep = new ParticleSystem.EmitParams { position = at }; pop.Emit(ep, small ? 8 : 40); }
            if (!small) Kills++;
        }

        // ------------------------------------------------------------------ screen: red edge flash when hit, the fail banner

        GUIStyle big, small;
        void OnGUI()
        {
            if (SoInput.HideUi) return;
            float sc = Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float w = Screen.width / sc, h = Screen.height / sc;
            if (hit > 0f)
            {
                var c = new Color(1f, 0.1f, 0.2f, 0.35f * hit); float e = 70f;
                var old = GUI.color; GUI.color = c;
                GUI.DrawTexture(new Rect(0, 0, w, e), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, h - e, w, e), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0, 0, e, h), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(w - e, 0, e, h), Texture2D.whiteTexture);
                GUI.color = old;
            }
            if (failText != null && banner > 0f)
            {
                if (big == null)
                {
                    big = new GUIStyle { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true, normal = { textColor = Color.white } };
                    small = new GUIStyle(big) { fontSize = 22, fontStyle = FontStyle.Normal };
                }
                GUI.DrawTexture(new Rect(0, h * 0.38f, w, 150f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.04f, 0.02f, 0.06f, 0.78f), 0, 0);
                GUI.Label(new Rect(0, h * 0.38f + 14f, w, 80f), "<color=#ff4f9a>" + failText + "</color>", big);
                GUI.Label(new Rect(0, h * 0.38f + 96f, w, 36f), "The Uplink run failed.  R: start it again", small);
            }
        }

        // ------------------------------------------------------------------ console: drones on|off|spawn <n>|clear|status

        [SoCommand("drones", "Orb drones: on, off, spawn <n>, clear, stop (the stream), status", Args = "on|off|spawn|clear|stop|status")]
        static string Cmd(string[] a)
        {
            var d = Instance;
            if (d == null) return "no drones in this scene (the Uplink run has them)";
            string w = a.Length > 0 ? a[0].ToLowerInvariant() : "status";
            switch (w)
            {
                case "on": d.Enabled = true; return "drones on";
                case "off": d.Enabled = false; d.ClearDrones(false); return "drones off";
                case "clear": d.ClearDrones(true); return "cleared";
                case "spawn":
                {
                    int n = 1; if (a.Length > 1) int.TryParse(a[1], out n);
                    if (!d.Mech) return "no mech";
                    int made = 0;
                    for (int i = 0; i < Mathf.Clamp(n, 1, 12); i++)
                        if (d.SpawnAt(d.PickSpot(30f, 90f, Vector3.zero), false)) made++;
                    return made + " spawned";
                }
                case "stop": d.StopStream(); return "stream stopped";
                default: return $"drones {(d.Enabled ? "on" : "off")}: stream {(d.StreamOn ? "on" : "off")}, credits {d.Credits:0.0}, alive {StreamAlive}/{d.Cap} ({Alive} total), next try {Mathf.Max(0f, d.NextTry):0.0} s, {d.Kills} killed, run {(d.Mission && d.Mission.Running ? "going" : "not going")}, armour {(SoHealth.Player ? SoHealth.Player.Hp.ToString("0") : "-")}";
            }
        }
    }
}
