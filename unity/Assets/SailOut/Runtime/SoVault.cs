using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // The State vaults in the Uplink run (GDD: State vaults; plan 2026-12-01 task V-2), solo at tuning 1, riot drones only.
    // Breach: a living mech within 10 m of the door in plan and 7 m in height, with a clear line from its chest, holds E for 2.5 s; the progress is
    // kept until the doors seal (the Uplink is activated). A door glows within 40 m. Each vault opens once a run.
    // The price: a squad of 2 riot drones lands 35 to 55 m from the breacher out of their sight and hunts them (nothing lifts them off).
    // The payout: a spray of 10 scrap cubes (a visual: picked up by walking through, counted in the run summary) and one pod 6 to 8 m from the door
    // along the spray, Field repair (70%: +40% armour) or Overclock (30%: 15 s of SoOverdrive), taken by touching it.
    // Cameras: two a vault (props from SoRebuild.VaultSpots); one hit from any Bell-E weapon breaks one (a disabled SoTarget on the camera takes the hit).
    // Wire it with SoVault.Install(host, SoRebuild.VaultSpots()) from the Uplink scene builder; it finds the built "Vaults" props by name at run time.
    public class SoVault : MonoBehaviour
    {
        public static SoVault Instance;
        public SoUplinkMission Mission;
        public SoMech Mech;

        public string[] Names; public Vector3[] Doors, Forwards, Cam1, Cam2;   // SoRebuild.VaultSpots(), the fallback when the props are missing

        public const float Reach = 10f, Height = 7f, HoldSeconds = 2.5f, GlowRange = 40f;
        public const int CubeCount = 10, SquadSize = 2;
        public const float SquadMin = 35f, SquadMax = 55f, PodMin = 6f, PodMax = 8f, PodFromMech = 4f;
        public const float RepairChance = 0.7f, RepairShare = 0.4f, OverclockSeconds = 15f;
        public const float NoLiftSeconds = 30f;   // the squad is never lifted off by the run's rules (only a won run or R removes it); here as the GDD's number

        sealed class Cam { public Transform T; public SoTarget Target; public Renderer[] Rends; public Collider[] Cols; public bool Broken; }
        sealed class Vault
        {
            public string Name; public Transform Root; public Vector3 Door, Fwd; public Cam[] Cams = new Cam[2];
            public float Progress; public bool Opened; public int Pad = -1; public Renderer Glow; public Light Lamp; public Material GlowMat;
        }
        sealed class Cube { public Transform T; public Vector3 Vel, Rest; public bool Landed, Taken; public float Spin, Gone; public int Bounces; }
        sealed class Pod { public Transform T; public bool Repair, Landed, Taken; public Vector3 At; public float Fall; public Light Lamp; public Renderer R; }

        readonly List<Vault> vaults = new List<Vault>();
        readonly List<Cube> cubes = new List<Cube>();
        readonly List<GameObject> debris = new List<GameObject>();
        readonly List<Pod> pods = new List<Pod>();
        public readonly List<SoDrone> Squad = new List<SoDrone>();
        bool bound; float bindT; int runId = -1;
        string toast; float toastT;
        Material goldMat, darkMat, glowMat, podMat;
        public string DevPodKind;   // "repair" or "overclock": forces the next pod (dev and the check); null = the 70/30 roll

        // read by the check and the console
        public int Scrap { get; private set; }
        public int Opened { get { int n = 0; foreach (var v in vaults) if (v.Opened) n++; return n; } }
        public int Count => vaults.Count;
        public int CubesAlive { get { int n = 0; foreach (var c in cubes) if (!c.Taken) n++; return n; } }
        public int PodsAlive { get { int n = 0; foreach (var p in pods) if (!p.Taken) n++; return n; } }
        public string LastPod { get; private set; }
        public float LastSquadMin { get; private set; }
        public float LastSquadMax { get; private set; }
        public bool LastSquadSeen { get; private set; }
        public float LastPodDist { get; private set; }
        public Vector3 LastPodAt { get; private set; }
        public Vector3 LastBreacher { get; private set; }
        public bool Sealed => Mission == null || !(Mission.Running && !Mission.Charging);
        public int Left { get { int n = 0; foreach (var v in vaults) if (!v.Opened) n++; return n; } }
        public string StripText => bound && !Sealed && Left > 0 ? "  ·  <color=#ffb340>" + Left + (Left == 1 ? " VAULT" : " VAULTS") + " LEFT</color>" : "";
        public Vector3 Door(int i) => vaults[i].Door;
        public float Progress01(int i) => Mathf.Clamp01(vaults[i].Progress / HoldSeconds);   // U-3 (SoGameHud)
        public bool InReachOf(int i) => !Sealed && Alive && !vaults[i].Opened && InReach(vaults[i]);
        public string ToastNow => toastT > 0f ? toast : null;
        public Vector3 Forward(int i) => vaults[i].Fwd;
        public bool IsOpened(int i) => vaults[i].Opened;
        public int CamsStanding(int i) { int n = 0; foreach (var c in vaults[i].Cams) if (c != null && !c.Broken) n++; return n; }
        public Vector3[] CubePositions() { var l = new List<Vector3>(); foreach (var c in cubes) if (!c.Taken) l.Add(c.T.position); return l.ToArray(); }
        public Vector3? PodPosition() { foreach (var p in pods) if (!p.Taken) return p.T.position; return null; }
        public bool PodLanded() { foreach (var p in pods) if (!p.Taken) return p.Landed; return false; }

        public static SoVault Install(GameObject host, (string name, Vector3 door, Vector3 forward, Vector3 camera1, Vector3 camera2)[] spots)
        {
            var v = host.GetComponent<SoVault>() ?? host.AddComponent<SoVault>();
            v.Names = new string[spots.Length]; v.Doors = new Vector3[spots.Length]; v.Forwards = new Vector3[spots.Length]; v.Cam1 = new Vector3[spots.Length]; v.Cam2 = new Vector3[spots.Length];
            for (int i = 0; i < spots.Length; i++) { v.Names[i] = spots[i].name; v.Doors[i] = spots[i].door; v.Forwards[i] = spots[i].forward; v.Cam1[i] = spots[i].camera1; v.Cam2[i] = spots[i].camera2; }
            return v;
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ binding to the built props

        void Bind()
        {
            vaults.Clear();
            var group = GameObject.Find("Vaults");
            if (!group || Names == null) return;
            for (int i = 0; i < Names.Length; i++)
            {
                var t = group.transform.Find(Names[i]);
                if (!t) continue;
                var v = new Vault { Name = Names[i], Root = t, Door = t.position, Fwd = t.forward };
                for (int c = 0; c < 2; c++)
                {
                    var ct = t.Find("Camera " + (c + 1)); if (!ct) continue;
                    v.Cams[c] = new Cam { T = ct, Rends = ct.GetComponentsInChildren<Renderer>(true), Cols = ct.GetComponentsInChildren<Collider>(true) };
                }
                // the glow: a translucent amber plane over the door and a lamp, both lit only while the vault can be breached and Bell-E is within 40 m
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>());
                g.name = "Vault glow"; g.transform.SetParent(t, false); g.transform.localPosition = new Vector3(0f, 2.15f, 0.85f); g.transform.localScale = new Vector3(6.4f, 4.3f, 1f);
                v.Glow = g.GetComponent<Renderer>(); v.Glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                v.GlowMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.7f, 0.2f, 0.16f) }; v.Glow.sharedMaterial = v.GlowMat; v.Glow.enabled = false;
                var lg = new GameObject("Vault lamp"); lg.transform.SetParent(t, false); lg.transform.localPosition = new Vector3(0f, 3f, 3f);
                v.Lamp = lg.AddComponent<Light>(); v.Lamp.type = LightType.Point; v.Lamp.color = new Color(1f, 0.7f, 0.25f); v.Lamp.range = 16f; v.Lamp.intensity = 6f; v.Lamp.shadows = LightShadows.None; v.Lamp.enabled = false;
                vaults.Add(v);
            }
            bound = vaults.Count > 0;
            if (goldMat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                goldMat = new Material(sh) { color = new Color(1f, 0.78f, 0.22f) };
                darkMat = new Material(sh) { color = new Color(0.05f, 0.05f, 0.06f) };
                podMat = new Material(sh);
            }
            runId = -1;
        }

        // A new run (first Setup or R): everything back to closed, cameras up, pads re-added, props of the last run gone.
        void NewRun()
        {
            runId = Mission.RunId; Scrap = 0; toast = null;
            ClearProps();
            var fx = Mission.Fx;
            foreach (var v in vaults)
            {
                v.Progress = 0f; v.Opened = false;
                for (int c = 0; c < 2; c++)
                {
                    var cm = v.Cams[c]; if (cm == null) continue;
                    cm.Broken = false;
                    foreach (var r in cm.Rends) if (r) r.enabled = true;
                    foreach (var col in cm.Cols) if (col) col.enabled = true;
                    if (cm.Target) Destroy(cm.Target);
                    cm.Target = cm.T.gameObject.AddComponent<SoTarget>(); cm.Target.Health = cm.Target.Max = 1f; cm.Target.enabled = false;   // takes the weapon's hit; its own dummy motion stays off
                }
                v.Pad = fx ? fx.AddPad(v.Root, 4f, new Color(1f, 0.7f, 0.2f)) : -1;
            }
        }

        void ClearProps()
        {
            foreach (var c in cubes) if (c.T) Destroy(c.T.gameObject);
            foreach (var p in pods) if (p.T) Destroy(p.T.gameObject);
            foreach (var d in debris) if (d) Destroy(d);
            cubes.Clear(); pods.Clear(); debris.Clear(); Squad.Clear();
        }

        // ------------------------------------------------------------------ the run

        bool Alive => SoHealth.Player != null && !SoHealth.Player.Down && Mech && Mech.Controlled;

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            if (!Mission) { Mission = FindFirstObjectByType<SoUplinkMission>(); if (!Mission) return; }
            if (!Mech) Mech = Mission.Mech;
            if (!Mech || Mission.RunId <= 0) return;
            float dt = Time.deltaTime;
            if (!bound) { bindT -= Time.unscaledDeltaTime; if (bindT <= 0f) { bindT = 1f; Bind(); } if (!bound) return; }
            if (Mission.RunId != runId) NewRun();
            toastT -= dt;

            bool sealedNow = Sealed;
            var fx = Mission.Fx;
            var mp = Mech.transform.position;
            Vault holdV = null;
            if (!sealedNow && Alive && Mission.EHeld)
            {
                float best = float.MaxValue;
                foreach (var v in vaults) if (!v.Opened && InReach(v)) { float d = Flat(v.Door, mp); if (d < best) { best = d; holdV = v; } }
            }
            foreach (var v in vaults)
            {
                bool live = !v.Opened && !sealedNow;
                if (v == holdV) { v.Progress += dt; if (v.Progress >= HoldSeconds) Open(v, null); }
                float near = Flat(v.Door, mp);
                bool glow = live && near <= GlowRange;
                if (v.Glow) { v.Glow.enabled = glow; if (glow) { float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f + v.Door.x); v.GlowMat.color = new Color(1f, 0.7f, 0.2f, 0.10f + 0.12f * k); } }
                if (v.Lamp) { v.Lamp.enabled = glow && !SoDroneFx.Reduced; if (v.Lamp.enabled) v.Lamp.intensity = 4f + 3f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3f + v.Door.x)); }
                if (fx && v.Pad >= 0)
                {
                    if (v.Opened) fx.PadDone(v.Pad);
                    else if (sealedNow) fx.PadHide(v.Pad);
                    else fx.PadSet(v.Pad, v.Progress / HoldSeconds, v == holdV, near <= Reach * 3f);
                }
                foreach (var cm in v.Cams) if (cm != null && !cm.Broken && cm.Target && cm.Target.Down) BreakCam(cm);
            }
            StepCubes(dt, mp);
            StepPods(dt, mp);
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        static readonly int Mask = SoDrones.LevelMask;

        // In plan and height reach of the door, with a clear line from the mech's chest to it (the vault's own props do not block).
        bool InReach(Vault v)
        {
            var mp = Mech.transform.position;
            if (Flat(v.Door, mp) > Reach || Mathf.Abs(mp.y - v.Door.y) > Height) return false;
            var chest = mp + Vector3.up * 2.6f;
            return !Physics.Linecast(chest, v.Door + Vector3.up * 1.5f, out var h, Mask, QueryTriggerInteraction.Ignore) || h.collider.transform.IsChildOf(v.Root);
        }

        // ------------------------------------------------------------------ cameras

        // One hit breaks it: sparks, the lens goes dark and the body falls off its bracket.
        void BreakCam(Cam cm)
        {
            cm.Broken = true;
            var at = cm.T.position;
            foreach (var r in cm.Rends) if (r) r.enabled = false;
            foreach (var c in cm.Cols) if (c) c.enabled = false;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube); body.name = "Broken camera"; body.transform.SetPositionAndRotation(at, cm.T.rotation); body.transform.localScale = new Vector3(0.5f, 0.45f, 1f);
            var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere); lens.name = "Dark lens"; lens.transform.SetParent(body.transform, false); lens.transform.localPosition = new Vector3(0f, 0f, 0.5f); lens.transform.localScale = Vector3.one * 0.6f; Destroy(lens.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = darkMat; lens.GetComponent<Renderer>().sharedMaterial = darkMat;
            var rb = body.AddComponent<Rigidbody>(); rb.mass = 20f; rb.AddForce(Random.insideUnitSphere * 40f + Vector3.down * 20f, ForceMode.Impulse); rb.AddTorque(Random.insideUnitSphere * 30f, ForceMode.Impulse);
            debris.Add(body); Destroy(body, 6f);
            var fx = SoDroneFx.Get(); fx.Hit(at, Vector3.down, 40f); fx.Death(at, Vector3.down * 3f);
        }

        public string DevHitCamera(int vault, int cam)
        {
            if (vault < 0 || vault >= vaults.Count || cam < 0 || cam > 1 || vaults[vault].Cams[cam] == null || !vaults[vault].Cams[cam].Target) return "no such camera";
            var cm = vaults[vault].Cams[cam]; cm.Target.Hit(100f, cm.T.position, Vector3.zero);   // the same call the weapons make
            return "hit camera " + (cam + 1);
        }

        // ------------------------------------------------------------------ the breach

        void Open(Vault v, string podKind)
        {
            if (v.Opened) return;
            v.Opened = true; v.Progress = HoldSeconds;
            var breacher = Mech.transform.position; LastBreacher = breacher;
            var fx = Mission.Fx;
            if (fx) fx.Banner("VAULT BREACHED · SQUAD INBOUND", v.Name + ": scrap and a pod at the door", new Color(1f, 0.7f, 0.2f));
            SpawnSquad(breacher);
            Spray(v);
            DropPod(v, podKind ?? DevPodKind);
            DevPodKind = null;
        }

        // ------------------------------------------------------------------ the price: the response squad

        struct Cand { public Vector3 Pos; public bool Seen; public float D; }

        void SpawnSquad(Vector3 breacher)
        {
            var dr = SoDrones.Instance; if (!dr) return;
            var eye = breacher + Vector3.up * 2.6f;
            var all = new List<Cand>();
            for (int i = 0; i < 60; i++)
            {
                var d = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                float dist = Random.Range(SquadMin + 3f, SquadMax - 3f);   // the ring of 4 m round the spot stays inside 35 to 55
                var xz = breacher + d * dist;
                float y = breacher.y + 8f;
                if (Physics.Raycast(new Vector3(xz.x, breacher.y + 150f, xz.z), Vector3.down, out var g, 400f, Mask, QueryTriggerInteraction.Ignore))
                    y = Mathf.Clamp(g.point.y + 9f, breacher.y + 4f, breacher.y + 25f);
                var pos = new Vector3(xz.x, y, xz.z);
                if (Physics.CheckSphere(pos, 2.5f, Mask, QueryTriggerInteraction.Ignore)) continue;
                all.Add(new Cand { Pos = pos, D = dist, Seen = !Physics.Linecast(eye, pos, Mask, QueryTriggerInteraction.Ignore) });
            }
            var hidden = all.FindAll(c => !c.Seen);
            var pick = hidden.Count > 0 ? hidden : all;
            Vector3 spot = pick.Count > 0 ? pick[Random.Range(0, pick.Count)].Pos : breacher + Vector3.forward * 45f + Vector3.up * 12f;
            float a0 = Mathf.Atan2(breacher.x - spot.x, breacher.z - spot.z) * Mathf.Rad2Deg;
            Squad.Clear(); LastSquadMin = float.MaxValue; LastSquadMax = 0f; LastSquadSeen = false;
            for (int i = 0; i < SquadSize; i++)
            {
                var at = spot + Quaternion.Euler(0f, a0 + i * 360f / SquadSize, 0f) * Vector3.forward * 4f;
                if (Physics.CheckSphere(at, 1.5f, Mask, QueryTriggerInteraction.Ignore)) at.y += 8f;
                var d = dr.SpawnAt(at, true);
                if (!d) continue;
                Squad.Add(d);
                float dd = Flat(at, breacher);
                LastSquadMin = Mathf.Min(LastSquadMin, dd); LastSquadMax = Mathf.Max(LastSquadMax, dd);
                if (!Physics.Linecast(eye, at, Mask, QueryTriggerInteraction.Ignore)) LastSquadSeen = true;
            }
        }

        // ------------------------------------------------------------------ the payout

        void Spray(Vault v)
        {
            var origin = v.Door + Vector3.up * 1.2f + v.Fwd * 1.5f;
            for (int i = 0; i < CubeCount; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(go.GetComponent<Collider>());
                go.name = "Scrap cube"; go.transform.position = origin; go.transform.localScale = Vector3.one * 0.5f;
                go.transform.rotation = Random.rotation;
                var r = go.GetComponent<Renderer>(); r.sharedMaterial = goldMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var dir = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * v.Fwd;
                cubes.Add(new Cube { T = go.transform, Vel = dir * Random.Range(5f, 10f) + Vector3.up * Random.Range(6f, 9f), Spin = Random.Range(180f, 540f) });
            }
        }

        void StepCubes(float dt, Vector3 mp)
        {
            for (int i = cubes.Count - 1; i >= 0; i--)
            {
                var c = cubes[i];
                if (!c.T) { cubes.RemoveAt(i); continue; }
                if (c.Taken)
                {
                    c.Gone += dt; c.T.localScale = Vector3.one * 0.5f * Mathf.Max(0f, 1f - c.Gone / 0.15f); c.T.position += Vector3.up * 6f * dt;
                    if (c.Gone >= 0.15f) { Destroy(c.T.gameObject); cubes.RemoveAt(i); }
                    continue;
                }
                var p = c.T.position;
                if (!c.Landed)
                {
                    c.Vel += Vector3.down * 22f * dt;
                    var next = p + c.Vel * dt;
                    if (c.Vel.y < 0f && Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var h, 0.3f + -c.Vel.y * dt + 0.25f, Mask, QueryTriggerInteraction.Ignore))
                    {
                        next = new Vector3(next.x, h.point.y + 0.25f, next.z);
                        if (c.Bounces++ >= 1 || c.Vel.y > -4f) { c.Landed = true; c.Rest = next; }
                        else { c.Vel = new Vector3(c.Vel.x * 0.5f, -c.Vel.y * 0.4f, c.Vel.z * 0.5f); }
                    }
                    c.T.position = next; c.T.Rotate(Vector3.one * c.Spin * dt, Space.World);
                }
                else c.T.Rotate(Vector3.up * 90f * dt, Space.World);
                // picked up by walking through
                if (Alive && Flat(c.T.position, mp) <= 2.6f && Mathf.Abs(c.T.position.y - mp.y) <= 4f) { c.Taken = true; Scrap++; }
            }
        }

        // One pod, 6 to 8 m from the door along the spray, on the door's floor, 4 m or more from the mech, in clear sight of the door.
        void DropPod(Vault v, string kind)
        {
            var mp = Mech.transform.position;
            Vector3 best = Vector3.zero; float bestScore = float.MinValue;
            for (int i = 0; i < 24; i++)
            {
                var dir = Quaternion.Euler(0f, i == 0 ? 0f : Random.Range(-30f, 30f), 0f) * v.Fwd;
                var xz = v.Door + dir * Random.Range(PodMin, PodMax);
                if (!Physics.Raycast(new Vector3(xz.x, v.Door.y + 4f, xz.z), Vector3.down, out var g, 10f, Mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y - v.Door.y) > 1.2f) continue;
                var at = g.point;
                if (Physics.CheckSphere(at + Vector3.up * 1.6f, 1.3f, Mask, QueryTriggerInteraction.Ignore)) continue;   // inside a wall or a prop: the mech could not reach it
                bool sight = !Physics.Linecast(v.Door + Vector3.up * 1.5f + v.Fwd * 1.2f, at + Vector3.up * 1f, Mask, QueryTriggerInteraction.Ignore);
                float dm = Vector3.Distance(at, mp);
                float score = (sight ? 100f : 0f) + (dm >= PodFromMech ? 50f : dm);
                if (score > bestScore) { bestScore = score; best = at; }
            }
            if (bestScore == float.MinValue) { best = v.Door + v.Fwd * (PodMin + 1f); if (Physics.Raycast(best + Vector3.up * 4f, Vector3.down, out var g2, 10f, Mask, QueryTriggerInteraction.Ignore)) best = g2.point; }
            bool repair = kind != null ? kind == "repair" : Random.value < RepairChance;
            var col = repair ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.62f, 0.2f);
            var root = new GameObject(repair ? "Pod: Field repair" : "Pod: Overclock");
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(body.GetComponent<Collider>()); body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f); body.transform.localScale = new Vector3(1.6f, 0.9f, 1.6f);
            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(cap.GetComponent<Collider>()); cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 1.9f, 0f); cap.transform.localScale = Vector3.one * 1.1f;
            var m = new Material(Shader.Find("Sprites/Default")) { color = col };
            body.GetComponent<Renderer>().sharedMaterial = m; cap.GetComponent<Renderer>().sharedMaterial = m;
            var lg = new GameObject("Pod lamp"); lg.transform.SetParent(root.transform, false); lg.transform.localPosition = new Vector3(0f, 2f, 0f);
            var lamp = lg.AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = col; lamp.range = 10f; lamp.intensity = 5f; lamp.shadows = LightShadows.None; lamp.enabled = !SoDroneFx.Reduced;
            root.transform.position = best + Vector3.up * 30f;
            pods.Add(new Pod { T = root.transform, Repair = repair, At = best, Lamp = lamp });
            LastPod = repair ? "repair" : "overclock"; LastPodAt = best; LastPodDist = Flat(best, v.Door);
        }

        void StepPods(float dt, Vector3 mp)
        {
            for (int i = pods.Count - 1; i >= 0; i--)
            {
                var p = pods[i];
                if (!p.T) { pods.RemoveAt(i); continue; }
                if (p.Taken) { Destroy(p.T.gameObject); pods.RemoveAt(i); continue; }
                if (!p.Landed)
                {
                    p.Fall += dt / 0.8f; float k = Mathf.Clamp01(p.Fall);
                    p.T.position = p.At + Vector3.up * (30f * (1f - k * k));
                    if (k >= 1f) { p.Landed = true; var fx = SoDroneFx.Get(); fx.Hit(p.At + Vector3.up * 0.3f, Vector3.up, 40f); }
                    continue;
                }
                p.T.Rotate(Vector3.up * 40f * dt, Space.World);
                if (Alive && Flat(p.At, mp) <= 3.2f && Mathf.Abs(p.At.y - mp.y) <= 4f) Take(p);
            }
        }

        void Take(Pod p)
        {
            if (p.Repair)
            {
                var h = SoHealth.Player;
                if (h.Hp >= h.Max - 0.5f) { if (toastT <= 0f) Toast("Armour is full: the repair pod waits for you."); return; }
                float was = h.Hp; h.Heal(h.Max * RepairShare);
                Toast($"FIELD REPAIR: armour +{h.Hp - was:0} ({h.Hp:0} / {h.Max:0}).");
            }
            else { SoOverdrive.Start(OverclockSeconds); Toast($"OVERCLOCK: {OverclockSeconds:0} s of faster fire and harder hits."); }
            p.Taken = true;
        }

        void Toast(string s) { toast = s; toastT = 3.5f; }

        // ------------------------------------------------------------------ dev and the check

        public string DevBreach(int n, string kind)
        {
            if (!bound) return "vaults not bound yet (is the run started?)";
            if (n < 1 || n > vaults.Count) return $"vault 1..{vaults.Count}";
            var v = vaults[n - 1];
            if (v.Opened) return v.Name + " is already open";
            if (Sealed) return "the doors are sealed";
            Open(v, kind);
            return $"{v.Name} breached: squad {Squad.Count} ({LastSquadMin:0} to {LastSquadMax:0} m), {LastPod} pod {LastPodDist:0.0} m from the door";
        }

        public string DevList()
        {
            if (!bound) return "no vaults bound (load the Uplink scene and start the run)";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < vaults.Count; i++)
            {
                var v = vaults[i];
                sb.Append($"{i + 1} {v.Name}: door ({v.Door.x:0},{v.Door.y:0.0},{v.Door.z:0}) {(Mech ? Flat(v.Door, Mech.transform.position) : 0f):0} m, {(v.Opened ? "OPEN" : Sealed ? "sealed" : v.Progress > 0f ? $"closed {v.Progress / HoldSeconds * 100f:0}%" : "closed")}, cameras {CamsStanding(i)}/2\n");
            }
            sb.Append($"scrap {Scrap}, cubes left {CubesAlive}, pods left {PodsAlive}");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ UI

        void OnGUI()
        {
            if (!bound || !Mission || !Mech || Mission.RunId <= 0 || SoGameHud.On) return;
            var keep = GUI.matrix; var keepC = GUI.color;
            var sz = SoUi.Begin(); float sc = Mathf.Max(0.5f, UnityEngine.Screen.height / 1080f);
            if (!Sealed && Alive)
            {
                foreach (var v in vaults)
                {
                    if (v.Opened || !InReach(v)) continue;
                    string t = v.Progress > 0f ? $"VAULT: hold E to breach ({v.Progress / HoldSeconds * 100f:0}%)" : "VAULT: hold E to breach (2.5 s)";
                    var r = new Rect(sz.x * 0.5f - 300f, sz.y - 200f, 600f, 34f);
                    SoUi.Fill(r, new Color(0.04f, 0.03f, 0.08f, 0.8f));
                    SoUi.Fill(new Rect(r.x, r.yMax - 5f, r.width * Mathf.Clamp01(v.Progress / HoldSeconds), 5f), new Color(1f, 0.7f, 0.2f));
                    SoUi.Text(r, "<color=#ffb340>" + t + "</color>", SoUi.Small, Color.white);
                    break;
                }
            }
            var cam = Camera.main;
            if (cam)
                foreach (var p in pods)
                {
                    if (!p.Landed || p.Taken) continue;
                    var sp = cam.WorldToScreenPoint(p.At + Vector3.up * 3.6f);
                    if (sp.z <= 0f) continue;
                    var r = new Rect(sp.x / sc - 120f, (UnityEngine.Screen.height - sp.y) / sc - 14f, 240f, 28f);
                    SoUi.Text(r, "<color=" + (p.Repair ? "#59ff8c" : "#ff9e33") + ">" + (p.Repair ? "FIELD REPAIR +40%" : "OVERCLOCK 15 s") + "</color>", SoUi.Small, Color.white);
                }
            if (toastT > 0f && !string.IsNullOrEmpty(toast)) SoUi.Text(new Rect(sz.x * 0.5f - 400f, sz.y - 240f, 800f, 32f), "<color=#ffb340>" + toast + "</color>", SoUi.Small, Color.white);
            GUI.matrix = keep; GUI.color = keepC;
        }
    }
}
