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

        // R-5 calls this at the activation: every response group not yet landed is cancelled (the units on the ground fight on; R-5 lifts the far ones).
        public void CancelResponses() { foreach (var r in responses) r.Cancelled = true; }

        // R-5 calls this at the activation, after CancelResponses: every response unit this far or farther from the mech lifts off paying nothing; the nearer ones fight on.
        public void LiftFarResponses(float metres)
        {
            if (!Mech) return;
            foreach (var r in responses) foreach (var u in r.Units) if (Live(u) && Vector3.Distance(u.transform.position, Mech.transform.position) >= metres) u.LiftOff();
        }

        // R-5 calls this at the activation: relay guards and their response drones leave (lift off), waking nothing as they go, and none come back this run.
        public void ClearGuards()
        {
            guardsOff = true;
            foreach (var g in guards) { if (g.Drone) { g.Drone.Asleep = false; g.Drone.LiftOff(); } foreach (var r in g.Sent) if (r) r.LiftOff(); }
            guards.Clear();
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
        void OnDestroy() { if (Instance == this) Instance = null; if (hooked && Mission) Mission.OnSpliced -= OnSpliced; }

        bool hooked;
        void Hook()
        {
            if (hooked || !Mission) return;
            hooked = true; Mission.OnSpliced += OnSpliced;
        }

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
            SoDroneFx.CameraKick(ch, amount);
        }

        bool Running => Enabled && Mission && Mission.Running && Mech && SoHealth.Player;

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            if (!Mission) Mission = FindFirstObjectByType<SoUplinkMission>();
            Hook();
            float dt = Time.deltaTime;
            hit = Mathf.Max(0f, hit - dt * 1.6f); banner -= dt;
            StepOrbs(dt);
            if (!Mission || !SoHealth.Player) return;

            if (Mission.RunId != runId) NewRun();
            if (!Mission.Running) { if (Mission.Over && failText == null && SoDrone.All.Count > 0) ClearDrones(true); return; }
            if (!Enabled) return;

            if (SoHealth.Player.Down) { Mission.Fail("BELL-E DOWN"); failText = "BELL-E DOWN"; banner = 999f; return; }

            StepResponses(dt);
            StepGuards(dt);
            StepTrickle(dt);

            if (!StreamOn || StreamHeld) return;   // a held stream sends no group and earns no credit
            Credits = Mathf.Min(CreditCap, Credits + CreditRate * dt);
            NextTry -= dt;
            if (NextTry <= 0f) Try();
        }

        void NewRun()
        {
            runId = Mission.RunId; failText = null; banner = 0f; Kills = 0;
            ClearDrones(false);
            responses.Clear(); guards.Clear(); guardsOff = false; trickleT = 0f; trickleNext = TrickleEvery; trickle.Clear(); TrickleLanded = 0;
            foreach (var o in orbs) if (o.Live) Recycle(o);
            SoHealth.Player.Hp = SoHealth.Player.Max;
            StreamOn = true; Credits = StartCredits; NextTry = FirstTry; opener = true;
            insertPos = Mech.transform.position; insertFwd = Mech.transform.forward; insertFwd.y = 0f;
            if (insertFwd.sqrMagnitude < 0.01f) insertFwd = Vector3.forward;
            insertFwd.Normalize();
            MakeGuards();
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

        // The next goal: the nearest relay not spliced yet, else the terminal (the mission's hook).
        Vector3 Goal() => Mission.NextGoal(Mech.transform.position);

        // n drones on a 4 m ring round the spot, the first on the pilot's side; the opener's hold their fire for 4 s (the drone default).
        void LandGroup(Vector3 spot, int n, bool isOpener, bool response = false, List<SoDrone> into = null)
        {
            var p = Mech.transform.position;
            float a0 = Mathf.Atan2(p.x - spot.x, p.z - spot.z) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                var at = spot + Quaternion.Euler(0f, a0 + i * 360f / n, 0f) * Vector3.forward * 4f;
                if (Physics.CheckSphere(at, 1.5f, LevelMask, QueryTriggerInteraction.Ignore)) at.y += 8f;
                var d = SpawnAt(at, response);
                if (d && into != null) into.Add(d);
            }
        }

        public void ClearDrones(bool pops)
        {
            foreach (var d in SoDrone.All.ToArray()) if (d) { if (pops) d.Die(); else Destroy(d.gameObject); }
        }

        // ------------------------------------------------------------------ splice responses (R-4): the drone part of the roster at tuning 1

        // The drones of the first, second and third splice's response (GDD roster table), the third in its two drone groups (half first), 6 s lull between groups.
        static readonly int[][] ResponseGroups = { new[] { 2 }, new[] { 2 }, new[] { 1, 2 } };
        public const float FirstDrop = 1.75f, Lull = 6f, LiftFar = 40f, HoldNear = 80f, HoldMax = 45f, StragglerFar = 120f, StragglerAfter = 10f, MarkAfter = 20f;

        class Response
        {
            public int Index; public int[] Groups; public int Next; public float T = FirstDrop, LullT = Lull, LastLand;
            public bool Cancelled, Stale; public List<SoDrone> Units = new List<SoDrone>();
            public bool AllLanded => Next >= Groups.Length;
        }
        readonly List<Response> responses = new List<Response>();

        public int ResponseCount => responses.Count;
        // True while a response holds the stream off its pilot: from the splice until its last unit lands, then while any unit is within 80 m (45 s at most).
        public bool StreamHeld
        {
            get
            {
                if (!Mech) return false;
                foreach (var r in responses)
                {
                    if (r.Cancelled) continue;
                    if (!r.AllLanded) return true;
                    if (Time.time - r.LastLand >= HoldMax) continue;
                    foreach (var u in r.Units) if (Live(u) && Flat(u.transform.position, Mech.transform.position) <= HoldNear) return true;
                }
                return false;
            }
        }

        static bool Live(SoDrone d) => d && !d.Dead && !d.Lifting;
        int AliveOf(Response r) { int n = 0; foreach (var u in r.Units) if (Live(u)) n++; return n; }

        void OnSpliced(int count, Vector3 pilot)
        {
            if (!Running || count < 1 || count > ResponseGroups.Length) return;
            responses.Add(new Response { Index = count, Groups = ResponseGroups[count - 1] });
        }

        void StepResponses(float dt)
        {
            var p = Mech.transform.position;
            foreach (var r in responses)
            {
                if (!r.Cancelled && !r.AllLanded)
                {
                    bool land;
                    if (r.Next == 0) { r.T -= dt; land = r.T <= 0f; }
                    else { if (AliveOf(r) > 0) r.LullT = Lull; else r.LullT -= dt; land = r.LullT <= 0f; }   // the next group lands 6 s after none of the response is left
                    if (land)
                    {
                        LandGroup(ResponseSpot(), r.Groups[r.Next], false, true, r.Units);
                        r.Next++; r.LastLand = Time.time; r.LullT = Lull;
                        if (r.Next == 1) LiftEarlier(r);
                    }
                }
                int alive = AliveOf(r);
                foreach (var u in r.Units)
                {
                    if (!Live(u)) continue;
                    u.Marked = r.AllLanded && (alive <= 2 || Time.time - r.LastLand >= MarkAfter);
                    if (r.Stale) { u.FarT = 0f; continue; }
                    // a straggler that cannot reach the fight drops in again near the pilot, out of sight
                    if (Flat(u.transform.position, p) > StragglerFar) { u.FarT += dt; if (u.FarT >= StragglerAfter) { u.transform.position = StragglerSpot(); u.FarT = 0f; } }
                    else u.FarT = 0f;
                }
            }
        }

        // 60 to 100 m from the pilot, toward the next relay or the terminal.
        Vector3 ResponseSpot()
        {
            var p = Mech.transform.position;
            var dir = Goal() - p; dir.y = 0f;
            dir = dir.sqrMagnitude < 1f ? Mech.transform.forward : dir.normalized;
            var all = Sample(p, dir, 35f, 60f, 100f, p + Vector3.up * 2.6f);
            if (all.Count == 0) all = Sample(p, dir, 90f, 60f, 100f, p + Vector3.up * 2.6f);
            return all.Count > 0 ? all[Random.Range(0, all.Count)].Pos : p + dir * 80f + Vector3.up * 12f;
        }

        Vector3 StragglerSpot()
        {
            var p = Mech.transform.position;
            var all = Sample(p, Mech.transform.forward, 180f, 35f, 60f, p + Vector3.up * 2.6f);
            var hid = all.FindAll(c => !c.Seen);
            var pick = hid.Count > 0 ? hid : all;
            return pick.Count > 0 ? pick[Random.Range(0, pick.Count)].Pos : p + Vector3.up * 20f;
        }

        // When a response's first unit lands, the earlier responses' units more than 40 m from the mech lift off, paying nothing; the nearer ones fight on, no stragglers.
        void LiftEarlier(Response now)
        {
            foreach (var r in responses)
            {
                if (r.Index >= now.Index) continue;
                r.Stale = true;
                foreach (var u in r.Units) if (Live(u) && Vector3.Distance(u.transform.position, Mech.transform.position) > LiftFar) u.LiftOff();
            }
        }

        // ------------------------------------------------------------------ relay guards (R-4): 1 riot drone on its post at each relay at tuning 1

        public const float WakeSee = 25f, WakeFire = 40f, GuardFirst = 5f, GuardEvery = 30f, GuardSleep = 20f;
        public const int GuardAlive = 1, GuardPerMission = 2;

        class Guard
        {
            public int Relay; public Vector3 Post; public SoDrone Drone; public bool Awake; public float RespT, Quiet; public int SentCount;
            public List<SoDrone> Sent = new List<SoDrone>();
        }
        readonly List<Guard> guards = new List<Guard>();
        bool guardsOff;
        SoBellE gun;

        public int GuardCount => guards.Count;

        void MakeGuards()
        {
            for (int i = 0; i < Mission.RelayCount; i++)
            {
                var b = Mission.RelayBase(i);
                var post = b + Vector3.up * 8f;
                for (int k = 0; k < 8; k++)   // 8 m up, 6 m to the side when the spot is not clear
                {
                    var c = k == 0 ? post : b + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * 6f + Vector3.up * 8f;
                    if (!Physics.CheckSphere(c, 2.5f, LevelMask, QueryTriggerInteraction.Ignore)) { post = c; break; }
                }
                var d = SpawnAt(post, true);
                if (!d) continue;
                d.Guard = true; d.Asleep = true; d.Post = post;
                guards.Add(new Guard { Relay = i, Post = post, Drone = d });
            }
        }

        bool Firing(Vector3 near)
        {
            if (!gun) gun = Mech ? Mech.GetComponentInChildren<SoBellE>(true) : null;
            if (!gun) gun = FindFirstObjectByType<SoBellE>();
            return gun && gun.ShotsLive > 0 && Vector3.Distance(Mech.transform.position, near) <= WakeFire;
        }

        void StepGuards(float dt)
        {
            if (guardsOff) return;
            var mp = Mech.transform.position;
            foreach (var g in guards)
            {
                if (!g.Drone || g.Drone.Dead) { g.Drone = null; }
                if (g.Drone == null && !g.Awake) continue;
                var at = g.Drone ? g.Drone.transform.position : g.Post;
                float dist = Vector3.Distance(mp, g.Post);
                bool held = Mission.Holding == g.Relay;
                bool near = dist <= WakeSee;
                bool fire = Firing(g.Post);
                bool sees = near && !Physics.Linecast(at, mp + Vector3.up * 2.6f, LevelMask, QueryTriggerInteraction.Ignore);
                bool woken = held || sees || fire || (g.Drone && !g.Drone.Asleep);
                if (!g.Awake && woken) { g.Awake = true; g.Quiet = 0f; g.RespT = g.SentCount == 0 ? GuardFirst : GuardEvery; if (g.Drone) g.Drone.Wake(); }
                if (!g.Awake) continue;
                // stays awake while a splice is held or a mech is within 25 m; with none of that (and no fire) for 20 s it goes home to sleep
                if (held || near || fire) g.Quiet = 0f; else g.Quiet += dt;
                if (g.Quiet >= GuardSleep && g.Drone && AliveSent(g) == 0) { g.Awake = false; g.Drone.Asleep = true; continue; }
                g.RespT -= dt;
                if (g.RespT <= 0f && g.SentCount < GuardPerMission && AliveSent(g) < GuardAlive)
                {
                    var spot = GuardSpot(g);
                    var d = SpawnAt(spot, true);
                    if (d) { g.Sent.Add(d); g.SentCount++; }
                    g.RespT = GuardEvery;
                }
            }
        }

        static int AliveSent(Guard g) { int n = 0; foreach (var d in g.Sent) if (Live(d)) n++; return n; }

        // A guard's response drone lands 30 to 50 m from its relay, out of the mech's sight when it can.
        Vector3 GuardSpot(Guard g)
        {
            var mp = Mech.transform.position;
            var all = Sample(g.Post, Vector3.forward, 180f, 30f, 50f, mp + Vector3.up * 2.6f).FindAll(c => Flat(c.Pos, mp) >= 25f);
            var hid = all.FindAll(c => !c.Seen);
            var pick = hid.Count > 0 ? hid : all;
            return pick.Count > 0 ? pick[Random.Range(0, pick.Count)].Pos : g.Post + Vector3.up * 4f;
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
            if (response) d.HoldFire = 0f;
            d.Setup(anim, ModelYaw);
            return d;
        }

        // ------------------------------------------------------------------ the charge trickle (R-5): the stream's return while the zone charges, riot drones only (no walkers, no boss adds)

        // GDD, Charge: drones land 80 to 120 m from the terminal every 8 s, one more a drop for every 20 s since it started, at most 4 of its own alive.
        public const float TrickleEvery = 8f, TrickleStep = 20f, TrickleLo = 80f, TrickleHi = 120f;
        public const int TrickleAlive = 4;
        readonly List<SoDrone> trickle = new List<SoDrone>();
        float trickleT, trickleNext;
        public float TrickleSeconds => trickleT;
        public int TrickleLanded { get; private set; }

        void StepTrickle(float dt)
        {
            if (!Mission || !Mission.ChargeOn) return;
            trickleT += dt; trickleNext -= dt;
            if (trickleNext > 0f) return;
            trickleNext = TrickleEvery;
            trickle.RemoveAll(u => !Live(u));
            int n = Mathf.Min(1 + Mathf.FloorToInt(trickleT / TrickleStep), TrickleAlive - trickle.Count);
            if (n <= 0) return;
            var origin = Mission.TerminalBase;
            var all = Sample(origin, Vector3.forward, 180f, TrickleLo, TrickleHi, origin + Vector3.up * 2.6f).FindAll(c => Flat(c.Pos, Mech.transform.position) >= 30f);
            var spot = all.Count > 0 ? all[Random.Range(0, all.Count)].Pos : origin + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 100f + Vector3.up * 12f;
            LandGroup(spot, n, false, false, trickle);
            TrickleLanded += n;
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
            SoDroneFx.Get().Muzzle(at, dir);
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
                    SoHealth.Player.Damage(OrbDamage, o.Pos); Pop(o.Pos, true); SoDroneFx.Get().Impact(o.Pos, -o.Vel.normalized, true); Recycle(o); continue;
                }
                if (len > 0f && Physics.SphereCast(o.Pos, 0.3f, step / len, out var h, len, LevelMask, QueryTriggerInteraction.Ignore))
                { Pop(h.point, true); SoDroneFx.Get().Impact(h.point, h.normal, false); Recycle(o); continue; }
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
            DrawMarks(sc, w, h);
            if (failText != null && banner > 0f && !SoGameHud.On)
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

        // Marked response units (2 or fewer left): a pink diamond on screen or on the edge toward them.
        void DrawMarks(float sc, float w, float h)
        {
            var cam = Camera.main; if (!cam) return;
            foreach (var d in SoDrone.All)
            {
                if (!d || !d.Marked || d.Guard || d.Dead || d.Lifting) continue;
                var s = cam.WorldToScreenPoint(d.transform.position + Vector3.up * 2f);
                bool behind = s.z <= 0f;
                float x = s.x / sc, y = (Screen.height - s.y) / sc;
                if (behind) { x = w - x; y = h; }
                x = Mathf.Clamp(x, 24f, w - 24f); y = Mathf.Clamp(y, 24f, h - 24f);
                var old = GUI.color; GUI.color = new Color(1f, 0.31f, 0.6f, 0.95f);
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
                GUI.DrawTexture(new Rect(x - 7f, y - 7f, 14f, 14f), Texture2D.whiteTexture);
                GUI.matrix = m; GUI.color = old;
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
                case "resp":
                {
                    var sb = new System.Text.StringBuilder($"held {d.StreamHeld}, {d.responses.Count} responses");
                    foreach (var r in d.responses) sb.Append($"; #{r.Index} landed {r.Next}/{r.Groups.Length} alive {d.AliveOf(r)}/{r.Units.Count}{(r.Stale ? " stale" : "")}{(r.Cancelled ? " cancelled" : "")}");
                    return sb.ToString();
                }
                case "guards":
                {
                    var sb = new System.Text.StringBuilder($"{d.guards.Count} guards");
                    foreach (var g in d.guards) sb.Append($"; relay {g.Relay} {(g.Drone ? (g.Awake ? "awake" : "asleep") : "dead")} sent {g.SentCount} alive {AliveSent(g)} resp in {g.RespT:0.0}");
                    return sb.ToString();
                }
                default: return $"drones {(d.Enabled ? "on" : "off")}: stream {(d.StreamOn ? "on" : "off")}, credits {d.Credits:0.0}, alive {StreamAlive}/{d.Cap} ({Alive} total), next try {Mathf.Max(0f, d.NextTry):0.0} s, {d.Kills} killed, run {(d.Mission && d.Mission.Running ? "going" : "not going")}, armour {(SoHealth.Player ? SoHealth.Player.Hp.ToString("0") : "-")}";
            }
        }
    }
}
