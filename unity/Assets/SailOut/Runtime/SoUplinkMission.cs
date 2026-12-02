using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // An Uplink run in the Neon Undercity with no enemies (kr0 2026-11-30): splice the map's 3 relays (hold E at each),
    // then start the hack at the Uplink terminal (hold E). For 60 s every screen in the zone flickers and keeps glitching
    // into Krew pirate content, as if the Krew has hacked the area; then UPLINK TAKEN and every screen there stays Krew.
    // R runs it again. Relay spots come from the game's undercity.json; each beacon drops onto whatever stands there now.
    public class SoUplinkMission : MonoBehaviour
    {
        public SoLevels Levels;
        public SoMech Mech;
        public Vector3[] Relays;              // map x, y, z (y unused: the beacon drops onto the roof or street below)
        public string[] RelayNames;
        public Vector3 Terminal;              // the Uplink terminal, map metres (y = the podium floor)
        // GDD, Activate / Charge / Extract: the zone grows from nothing to 55 m over 8 s; with every living mech inside the charge fills in 90 s; the extract prompt runs 6 s.
        public float ZoneMax = 55f, ZoneGrow = 8f, ChargeSeconds = 90f, ExtractSeconds = 6f, ZoneDown = 12f, ZoneAir = 24f, FarLift = 160f;
        // GDD, The Uplink raid: a splice needs a living mech within 7 m in plan and 4 m up or down, a clear line from its chest, and E held 2.5 s; progress is kept.
        public float SpliceReach = 7f, SpliceHeight = 4f, SpliceSeconds = 2.5f, ActivateReach = 7f, ActivateHeight = 8f, ActivateSeconds = 2f;
        public Material[] KrewScreens, KrewHolos;
        // U-1: the Juggernaut's body (Assets/SailOut/Enemies/so_juggernaut.prefab, Hardlight's r12 parts baked by SoJuggernautModel); null: a primitive stand-in.
        public GameObject JuggernautPrefab;
        public bool BossAlive => SoJuggernaut.Instance && !SoJuggernaut.Instance.Dead;

        enum Phase { Waiting, Relays, Ready, Charging, Extract, Taken, Failed }
        Phase phase = Phase.Waiting;
        readonly List<Beacon> beacons = new List<Beacon>();
        Beacon terminal;
        float hold, zoneT, charge, extractT, runT, msgT, zoneR;
        LineRenderer ring; string summary, sumTime, sumDrones, sumArmour, sumScrap;
        SoUplinkFx fx; readonly Vector3[] ringPts = new Vector3[97]; float cascadeAt = -1f, finishAt; const float Cascade = 1.6f;

        // The drones' hooks (SoDrones): a run counter that grows at every (re)start, the splice count, whether the run is on, and Fail.
        public int RunId { get; private set; }
        public int Spliced => beacons.FindAll(b => b.Done).Count;
        public SoUplinkFx Fx => fx;
        public bool EHeld { get; private set; }   // E is held by a living, controlled mech (the key or TestE): the vaults read it too
        public bool Hold;   // P-2: the pilot intro holds the clock, the drones and the vaults until control passes to the mech
        public bool Running => !Hold && (phase == Phase.Relays || phase == Phase.Ready || phase == Phase.Charging);
        public bool Over => phase == Phase.Extract || phase == Phase.Taken || phase == Phase.Failed;
        public bool Charging => phase == Phase.Charging;
        public bool ChargeOn => phase == Phase.Charging && zoneT >= ZoneGrow;   // the charge (and the trickle) runs once the zone is full
        public float Charge => charge;
        public float ZoneRadiusNow => zoneR;
        public void Fail(string why) { if (!Running) return; phase = Phase.Failed; hold = 0f; Say(why + ". R: run it again.", 999f, true); }
        string msg;
        // Test hooks (Editor/SoUplinkCheck): E held as if from the keyboard, and read-outs for the timeline.
        [System.NonSerialized] public bool TestE;
        public string PhaseName => phase.ToString();
        public float RunTime => runT;
        public string Summary => summary;
        // U-3 (SoGameHud) read-outs: hold progress 0..1, the extract run-out, a relay's splice progress.
        public float ExtractLeft => Mathf.Max(0f, extractT);
        public float TerminalHold01 => phase == Phase.Ready ? Mathf.Clamp01(hold / ActivateSeconds) : 0f;
        public float RelayProgress01(int i) => beacons[i].Done ? 1f : Mathf.Clamp01(beacons[i].Progress / SpliceSeconds);
        public string RelayName(int i) => beacons[i].Name;
        public bool InZone => Mech && Inside(Mech.transform.position, Airborne());
        public float ZoneGrown => Mathf.Clamp01(zoneT / ZoneGrow);

        // R-4's hooks (SoDrones): the splice event (count so far, the splicing pilot's spot), the next goal, the relay spots, and which relay a pilot is holding.
        public event System.Action<int, Vector3> OnSpliced;
        public int RelayCount => beacons.Count;
        public Vector3 RelayBase(int i) => beacons[i].Base;
        public bool RelayDone(int i) => beacons[i].Done;
        public int Holding { get; private set; } = -1;    // the relay whose splice a living mech is holding E on right now, else -1
        public Vector3 TerminalBase => terminal != null ? terminal.Base : Terminal;
        // The next goal from a spot: the nearest relay not spliced yet (in plan), else the terminal.
        public Vector3 NextGoal(Vector3 from)
        {
            Beacon best = null; float bd = float.MaxValue;
            foreach (var b in beacons) if (!b.Done) { float d = new Vector2(b.Base.x - from.x, b.Base.z - from.z).magnitude; if (d < bd) { bd = d; best = b; } }
            return best != null ? best.Base : TerminalBase;
        }

        sealed class Beacon { public Transform Root; public Vector3 Base; public Renderer Beam; public Light Light; public bool Done; public string Name; public float Progress; public Renderer[] Segs; public int Pad = -1; }
        sealed class Screen { public Renderer R; public Material[] Own, Krew; public float Next, Until, Dist, KrewAt; public bool OnKrew, Cut; }
        readonly List<Screen> screens = new List<Screen>();
        readonly List<(Light l, float i, float d)> zoneLights = new List<(Light, float, float)>();
        MaterialPropertyBlock mpb;

        static readonly Color Cyan = new Color(0.36f, 0.95f, 1f), Pink = new Color(1f, 0.31f, 0.6f), Done = new Color(0.35f, 1f, 0.55f);

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            if (phase == Phase.Waiting)
            {
                if (Levels && !Levels.Loading && Levels.Current >= 0) Setup();
                return;
            }
            var k = Keyboard.current;
            if (k != null && !SoInput.Blocked && k.rKey.wasPressedThisFrame) { Restart(); return; }
            msgT -= Time.deltaTime;
            if (Running) runT += Time.deltaTime;
            bool e = (TestE || (k != null && k.eKey.isPressed)) && Mech && Mech.Controlled;
            Holding = -1; EHeld = e;

            switch (phase)
            {
                case Phase.Relays:
                {
                    var b = Nearest(false);
                    bool ok = b != null && e && !(SoHealth.Player && SoHealth.Player.Down);
                    if (ok) { Holding = beacons.IndexOf(b); b.Progress += Time.deltaTime; hold = b.Progress; if (b.Progress >= SpliceSeconds) Splice(b); }
                    else hold = b != null ? b.Progress : 0f;
                    if (k != null && k.eKey.wasPressedThisFrame && Mech && Mech.Controlled && Near(terminal, ActivateReach, ActivateHeight)) Say(LockedText(), 5f, true);
                    break;
                }
                case Phase.Ready:
                    if (Near(terminal, ActivateReach, ActivateHeight) && e && !(SoHealth.Player && SoHealth.Player.Down)) { hold += Time.deltaTime; if (hold >= ActivateSeconds) Activate(); }
                    else hold = 0f;
                    break;
                case Phase.Charging: StepCharging(Time.deltaTime); break;
                case Phase.Extract:
                    extractT -= Time.deltaTime;
                    if (extractT <= 0f || (k != null && !SoInput.Blocked && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))) Finish();
                    break;
            }
            foreach (var b in beacons) Pulse(b);
            if (terminal != null) Pulse(terminal);
            if (cascadeAt >= 0f) StepCascade();
            if (fx) for (int i = 0; i < beacons.Count; i++) fx.PadSet(beacons[i].Pad, beacons[i].Done ? 1f : beacons[i].Progress / SpliceSeconds, Holding == i, !beacons[i].Done);
            if (fx && terminal != null && phase != Phase.Charging && !Over) fx.PadSet(terminal.Pad, phase == Phase.Ready ? Mathf.Clamp01(hold / ActivateSeconds) : 0f, phase == Phase.Ready && hold > 0f, phase == Phase.Ready);
        }

        void Setup()
        {
            mpb = new MaterialPropertyBlock();
            if (!fx) fx = gameObject.AddComponent<SoUplinkFx>();
            fx.Init(Mech); fx.ClearPads(); fx.ResetAll();
            for (int i = 0; i < Relays.Length; i++)
                beacons.Add(MakeBeacon(Relays[i], RelayNames != null && i < RelayNames.Length ? RelayNames[i] : "relay " + (i + 1), Cyan));
            terminal = MakeBeacon(Terminal, "Uplink terminal", Pink);
            terminal.Beam.sharedMaterial.color = Pink * new Color(1, 1, 1, 0.22f);   // locked: dim, one segment per splice
            terminal.Segs = new Renderer[Relays.Length];
            for (int i = 0; i < terminal.Segs.Length; i++)
            {
                var sg = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(sg.GetComponent<Collider>());
                sg.transform.SetParent(terminal.Root, false);
                sg.transform.localPosition = new Vector3((i - (Relays.Length - 1) * 0.5f) * 3.2f, 10f, 0f); sg.transform.localScale = new Vector3(2.6f, 1.2f, 2.6f);
                var sr = sg.GetComponent<Renderer>(); sr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.25f, 0.2f, 0.3f, 0.8f) };
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; terminal.Segs[i] = sr;
            }
            terminal.Light.intensity = 3f; fx.SetSegments(terminal.Segs);
            phase = Phase.Relays; RunId++;
            Say($"Splice the {Relays.Length} relays: fly or climb to each cyan beam and hold E.");
        }

        Beacon MakeBeacon(Vector3 at, string name, Color c)
        {
            float y = 1f;   // the drop starts at the spot's own height when it gives one (under the towers), else from the sky
            if (Physics.Raycast(new Vector3(at.x, at.y > 5f ? at.y : 250f, at.z), Vector3.down, out var hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore)) y = hit.point.y;
            var root = new GameObject("Beacon " + name).transform;
            root.SetParent(transform);
            root.position = new Vector3(at.x, y, at.z);
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(beam.GetComponent<Collider>());
            beam.transform.SetParent(root, false);
            beam.transform.localPosition = new Vector3(0, 60f, 0);
            beam.transform.localScale = new Vector3(2.2f, 60f, 2.2f);
            var mat = SoBeamMat.Make(c * new Color(1, 1, 1, 0.55f));
            var r = beam.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pad.GetComponent<Collider>());
            pad.transform.SetParent(root, false); pad.transform.localPosition = new Vector3(0, 0.1f, 0); pad.transform.localScale = new Vector3(SpliceReach * 2f, 0.05f, SpliceReach * 2f);
            pad.GetComponent<Renderer>().sharedMaterial = new Material(mat) { color = c * new Color(1, 1, 1, 0.25f) };
            var l = new GameObject("light").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(0, 6f, 0);
            l.type = LightType.Point; l.range = 30f; l.intensity = 12f; l.color = c; l.shadows = LightShadows.None;
            return new Beacon { Root = root, Base = root.position, Beam = r, Light = l, Name = name, Pad = fx ? fx.AddPad(root, SpliceReach * 0.75f, c) : -1 };
        }

        void Pulse(Beacon b)
        {
            if (!b.Root.gameObject.activeSelf) return;
            float s = b.Done ? 0.6f : 1f + 0.15f * Mathf.Sin(Time.time * 4f);
            b.Beam.transform.localScale = new Vector3(2.2f * s, b.Done ? 20f : 60f, 2.2f * s);
            b.Beam.transform.localPosition = new Vector3(0, b.Done ? 20f : 60f, 0);
        }

        bool Near(Beacon b) => Near(b, SpliceReach, SpliceHeight);
        // In plan and height reach, with a clear line from the mech's chest to the console (level geometry only).
        bool Near(Beacon b, float plan, float height)
        {
            if (b == null || !Mech) return false;
            var d = Mech.transform.position - b.Base;
            if (new Vector2(d.x, d.z).magnitude > plan || Mathf.Abs(d.y) > height) return false;
            var chest = Mech.transform.position + Vector3.up * 2.6f;
            return !Physics.Linecast(chest, b.Base + Vector3.up * 1.5f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore);
        }

        string LockedText()
        {
            var left = beacons.FindAll(b => !b.Done);
            return $"Terminal locked: {left.Count} relay{(left.Count == 1 ? "" : "s")} left ({string.Join(", ", left.ConvertAll(b => b.Name + " " + Dist(b).ToString("0") + " m"))}).";
        }

        Beacon Nearest(bool any)
        {
            foreach (var b in beacons) if ((any || !b.Done) && Near(b)) return b;
            return null;
        }

        void Splice(Beacon b)
        {
            hold = 0f; b.Done = true; b.Progress = SpliceSeconds;
            if (terminal != null && terminal.Segs != null) { int n = beacons.FindAll(x => x.Done).Count; for (int i = 0; i < terminal.Segs.Length; i++) if (i < n) terminal.Segs[i].sharedMaterial.color = Cyan; }
            b.Beam.sharedMaterial.color = Done * new Color(1, 1, 1, 0.55f); b.Light.color = Done;
            int left = beacons.FindAll(x => !x.Done).Count;
            OnSpliced?.Invoke(Spliced, Mech ? Mech.transform.position : b.Base);
            if (fx)
            {
                int n = Spliced, pn = n - 1; var pilot = Mech ? Mech.transform.position : b.Base;
                fx.PadDone(b.Pad); fx.SegPop(pn);
                if (left == 0) for (int i = 0; i < terminal.Segs.Length; i++) if (i != pn) fx.SegPop(i);
                fx.Spliced(b.Base, beacons.IndexOf(b) + 1, n, beacons.Count, pilot, NextGoal(pilot));
            }
            if (left > 0) { Say($"{b.Name} spliced. {left} to go."); return; }
            phase = Phase.Ready;
            terminal.Beam.sharedMaterial.color = Pink * new Color(1, 1, 1, 0.55f); terminal.Light.intensity = 12f;
            foreach (var sr in terminal.Segs) sr.sharedMaterial.color = Pink;
            if (fx) for (int i = 0; i < terminal.Segs.Length; i++) fx.SegPop(i);
            Say("All relays spliced. The Uplink terminal is open: go to the pink beam on the podium and hold E for 2 s to activate it.");
        }

        void Activate()
        {
            hold = 0f; zoneT = 0f; charge = 0f; zoneR = 0f; phase = Phase.Charging;
            var dr = SoDrones.Instance;
            if (dr)
            {
                dr.ClearGuards(); dr.StopStream(); dr.CancelResponses(); dr.LiftFarResponses(FarLift);
            }
            screens.Clear(); zoneLights.Clear();
            var c = new Vector2(TerminalBase.x, TerminalBase.z);
            var level = Levels ? UnityEngine.SceneManagement.SceneManager.GetActiveScene() : default;
            foreach (var root in level.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    var p = r.bounds.center;
                    if (Vector2.Distance(new Vector2(p.x, p.z), c) > ZoneMax) continue;
                    var own = r.sharedMaterials;
                    bool screen = false;
                    var krew = new Material[own.Length];
                    for (int i = 0; i < own.Length; i++)
                    {
                        krew[i] = own[i];
                        if (own[i] && own[i].shader.name == "SailOut/NeonScreen")
                        {
                            screen = true;
                            bool holo = own[i].GetFloat("_SoTransparent") > 0.5f;
                            var pool = holo && KrewHolos != null && KrewHolos.Length > 0 ? KrewHolos : KrewScreens;
                            if (pool != null && pool.Length > 0) krew[i] = pool[Random.Range(0, pool.Length)];
                        }
                    }
                    if (screen) screens.Add(new Screen { R = r, Own = own, Krew = krew, Next = Random.Range(0f, 1.5f), Dist = Vector2.Distance(new Vector2(p.x, p.z), c) });
                }
                foreach (var l in root.GetComponentsInChildren<Light>())
                {
                    var p = l.transform.position;
                    if (Vector2.Distance(new Vector2(p.x, p.z), c) <= ZoneMax) zoneLights.Add((l, l.intensity, Vector2.Distance(new Vector2(p.x, p.z), c)));
                }
            }
            MakeRing();
            if (fx) { fx.Activated(TerminalBase); fx.PadHide(terminal.Pad); }
            // GDD, Activate: the boss's marker goes up 18 m from the terminal, away from the pilot; it lands 8 s later and the charge starts then
            SoJuggernaut.Begin(this, JuggernautPrefab, TerminalBase, Mech ? Mech.transform.position : TerminalBase);
            Say($"UPLINK ACTIVATED. The Juggernaut is coming: kill it and hold the zone ({ChargeSeconds:0} s). {screens.Count} screens in the zone.");
        }

        // The zone's ring on the ground: 96 points, each dropped onto whatever is under it near the terminal's floor.
        void MakeRing()
        {
            if (ring) Destroy(ring.gameObject);
            var go = new GameObject("Uplink zone ring"); go.transform.SetParent(transform);
            ring = go.AddComponent<LineRenderer>();
            ring.loop = false; ring.positionCount = 97; ring.useWorldSpace = true; ring.widthMultiplier = 0.9f;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = Pink };
            ring.startColor = ring.endColor = Pink;
            ring.enabled = false;
            if (fx) fx.DecorateRing(ring);
        }

        void UpdateRing()
        {
            if (!ring) return;
            ring.enabled = zoneR > 0.5f;
            if (!ring.enabled) return;
            var c = TerminalBase;
            for (int i = 0; i < 96; i++)
            {
                float a = i / 96f * Mathf.PI * 2f;
                var p = new Vector3(c.x + Mathf.Cos(a) * zoneR, c.y + 2f, c.z + Mathf.Sin(a) * zoneR);
                float y = c.y;
                if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var h, 90f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore)) y = h.point.y;
                ringPts[i] = new Vector3(p.x, y + 0.35f, p.z);
            }
            ringPts[96] = ringPts[0];
            ring.positionCount = 97; ring.SetPositions(ringPts);
            if (fx) fx.ZoneFrame(ringPts, zoneT >= ZoneGrow, Mech && Inside(Mech.transform.position, Airborne()), charge);
            else ring.startColor = ring.endColor = Pink * new Color(1, 1, 1, 0.75f + 0.25f * Mathf.Sin(Time.time * 5f));
        }

        // GDD, Inside the zone: within the radius in plan and 12 m above or below the terminal's floor, or in the air up to 24 m above it.
        public bool Inside(Vector3 p, bool airborne)
        {
            var b = TerminalBase;
            if (new Vector2(p.x - b.x, p.z - b.z).magnitude > zoneR) return false;
            float dy = p.y - b.y;
            return Mathf.Abs(dy) <= ZoneDown || (airborne && dy > 0f && dy <= ZoneAir);
        }

        bool Airborne()
        {
            if (!Mech) return false;
            var cc = Mech.GetComponent<CharacterController>();
            return cc ? !cc.isGrounded : false;
        }

        void StepCharging(float dt)
        {
            zoneT += dt;
            zoneR = ZoneMax * Mathf.Clamp01(zoneT / ZoneGrow);
            UpdateRing();
            Glitch(charge);
            if (zoneT < ZoneGrow) return;
            var boss = SoJuggernaut.Instance;
            if (boss && !boss.Landed) return;   // the charge starts at the boss's landing
            // the charge: the share of living mechs inside; nobody inside pauses it, it never drains
            int living = 0, inside = 0;
            if (Mech && !(SoHealth.Player && SoHealth.Player.Down)) { living = 1; if (Inside(Mech.transform.position, Airborne())) inside = 1; }
            if (living > 0) charge = Mathf.Min(1f, charge + dt / ChargeSeconds * inside / living);
            if (charge >= 1f && (!boss || boss.Dead)) Charged();   // at 100% with the boss alive it holds: CHARGED, KILL THE BOSS
        }

        // Flicker every screen in the zone and cut it to Krew content for a moment, more often as the hack climbs.
        void Glitch(float progress)
        {
            float t = Time.time;
            foreach (var s in screens)
            {
                if (!s.R || s.Cut) continue;
                if (t >= s.Next)
                {
                    if (s.OnKrew) { s.R.sharedMaterials = s.Own; s.OnKrew = false; s.Next = t + Random.Range(0.4f, 2.5f) * (1.2f - progress); }
                    else if (Random.value < 0.35f + 0.5f * progress) { s.R.sharedMaterials = s.Krew; s.OnKrew = true; s.Next = t + Random.Range(0.15f, 1.2f) + 2f * progress; }
                    else s.Next = t + Random.Range(0.2f, 1.2f);
                }
                float flick = Random.value < 0.12f ? Random.Range(0f, 0.3f) : Random.Range(0.8f, 1.8f);
                mpb.Clear(); mpb.SetFloat("_Boost", flick);
                s.R.SetPropertyBlock(mpb);
            }
            foreach (var (l, i, d) in zoneLights) if (l && !(cascadeAt >= 0f && Time.time - cascadeAt >= d / ZoneMax * Cascade)) l.intensity = i * (Random.value < 0.1f ? 0.1f : Random.Range(0.7f, 1.4f));
        }

        // 100%: the Uplink goes Krew (screens, lights, UPL1NK TAKEN) and the extract prompt runs.
        void Charged()
        {
            phase = Phase.Extract; extractT = ExtractSeconds; charge = 1f;
            cascadeAt = Time.time;   // screens and lights go Krew outward from the terminal over 1.6 s (StepCascade)
            terminal.Done = true;
            if (fx) { fx.ZoneFull(ringPts); fx.Taken(TerminalBase, ZoneMax, Cascade); }
            Say("UPLINK TAKEN. The Krew owns the Undercity's signal. Press Enter to extract.", 999f);
        }

        // The takeover wave: each screen cuts to Krew (with a bright flash) and each light sweeps pink when the wave reaches its distance from the terminal.
        void StepCascade()
        {
            float el = Time.time - cascadeAt, spread = el / Cascade * ZoneMax;
            Glitch(1f);   // what the wave has not reached yet keeps flickering
            foreach (var s in screens)
            {
                if (!s.R) continue;
                if (!s.Cut && s.Dist <= spread) { s.Cut = true; s.KrewAt = Time.time; s.R.sharedMaterials = s.Krew; mpb.Clear(); mpb.SetFloat("_Boost", SoDroneFx.Reduced ? 2f : 3.4f); s.R.SetPropertyBlock(mpb); }
                else if (s.Cut && Time.time - s.KrewAt > 0.22f && Time.time - s.KrewAt < 0.5f) { mpb.Clear(); mpb.SetFloat("_Boost", 1.4f); s.R.SetPropertyBlock(mpb); s.KrewAt -= 1f; }
            }
            foreach (var (l, i, d) in zoneLights)
            {
                if (!l || d > spread) continue;
                float k = Mathf.Clamp01((spread - d) / 12f);   // a bright pink flash that settles over the next 12 m of the wave
                l.color = Pink; l.intensity = i * (1f + 1.8f * (1f - k));
            }
            if (el > Cascade + 0.6f) { cascadeAt = -1f; foreach (var (l, i, d) in zoneLights) if (l) l.intensity = i; }
        }

        // Enter or the 6 s running out: the run ends with its summary.
        void Finish()
        {
            phase = Phase.Taken;
            var dr = SoDrones.Instance;
            int m = (int)runT / 60;
            finishAt = Time.unscaledTime; sumTime = $"{m}:{runT - m * 60f:00.0}"; sumDrones = (dr ? dr.Kills : 0).ToString();
            sumScrap = (SoVault.Instance ? SoVault.Instance.Scrap : 0).ToString();
            sumArmour = (SoHealth.Player ? SoHealth.Player.Hp.ToString("0") : "-") + " / " + (SoHealth.Player ? SoHealth.Player.Max.ToString("0") : "-");
            summary = $"Time {m}:{runT - m * 60f:00.0}    Drones downed {(dr ? dr.Kills : 0)}    Armour left {(SoHealth.Player ? SoHealth.Player.Hp.ToString("0") : "-")} / {(SoHealth.Player ? SoHealth.Player.Max.ToString("0") : "-")}    Scrap {sumScrap}";
            Say("EXTRACTED. " + summary + ". R: run it again.", 999f);
        }

        // Dev (console `uplink activate`, `uplink charge`): activate from anywhere once the relays are done; set the charge.
        public string DevActivate()
        {
            if (phase == Phase.Relays) foreach (var b in beacons.ToArray()) if (!b.Done) Splice(b);
            if (phase == Phase.Ready) Activate();
            return "phase " + phase;
        }
        public string DevCharge(float f)
        {
            if (phase != Phase.Charging) return "not charging (phase " + phase + ")";
            charge = Mathf.Clamp01(f);
            if (charge >= 1f && BossAlive) SoJuggernaut.Instance.DevKill();   // dev `uplink charge 1` / `uplink win`: the boss goes down too
            if (charge >= 1f) Charged();
            return $"charge {charge * 100f:0}%";
        }

        void Restart()
        {
            foreach (var s in screens) if (s.R) { s.R.sharedMaterials = s.Own; s.R.SetPropertyBlock(null); }
            foreach (var (l, i, d) in zoneLights) if (l) l.intensity = i;
            cascadeAt = -1f; if (fx) { fx.ClearPads(); fx.ResetAll(); }
            screens.Clear(); zoneLights.Clear();
            foreach (var b in beacons) if (b.Root) Destroy(b.Root.gameObject);
            if (terminal != null && terminal.Root) Destroy(terminal.Root.gameObject);
            beacons.Clear(); terminal = null; hold = 0f; zoneT = 0f; charge = 0f; zoneR = 0f; runT = 0f; extractT = 0f; summary = null;
            if (ring) Destroy(ring.gameObject);
            SoJuggernaut.Clear();
            if (Levels) Levels.Spawn();
            SoMaintDroid.ResetAll();   // R brings the droids back
            Setup();
        }

        // keep: only lines the strip and banners do not already say are shown under the strip.
        bool msgKeep;
        void Say(string s, float secs = 6f, bool keep = false) { msg = s; msgT = secs; msgKeep = keep; }

        GUIStyle big, small;
        void OnGUI()
        {
            if (phase == Phase.Waiting || SoGameHud.On) return;
            if (big == null)
            {
                big = new GUIStyle { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true, normal = { textColor = Color.white } };
                small = new GUIStyle(big) { fontSize = 16, fontStyle = FontStyle.Normal };
            }
            float sc = Mathf.Max(0.5f, UnityEngine.Screen.height / 1080f);
            float w = SoUi.Begin().x;
            var box = new Rect(w * 0.5f - 330, 18, 660, 96);
            GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.04f, 0.03f, 0.08f, 0.8f), 0, 0);
            string title, line;
            int done = beacons.FindAll(b => b.Done).Count;
            switch (phase)
            {
                case Phase.Relays: title = $"<color=#5cf2ff>SPLICE {done} OF {beacons.Count}</color>"; line = NextHint() + (SoVault.Instance ? SoVault.Instance.StripText : ""); break;
                case Phase.Ready: title = "<color=#ff4f9a>ACTIVATE THE UPLINK</color>"; line = $"Terminal {Dist(terminal):0} m: hold E in the pink ring ({ActivateSeconds:0} s)" + (SoVault.Instance ? SoVault.Instance.StripText : ""); break;
                case Phase.Charging:
                {
                    title = $"<color=#ff4f9a>HOLD THE ZONE  {charge * 100f:0}%</color>";
                    bool grown = zoneT >= ZoneGrow, inZone = Mech && Inside(Mech.transform.position, Airborne());
                    var boss = SoJuggernaut.Instance;
                    if (charge >= 1f && boss && !boss.Dead) { title = "<color=#ff4f9a>CHARGED · KILL THE BOSS</color>"; line = "The Juggernaut still stands: kill it to extract"; break; }
                    line = boss && !boss.Landed ? $"JUGGERNAUT INBOUND {boss.LandIn:0.0} s: get clear of the red ring" : !grown ? $"The zone is growing ({zoneR:0} / {ZoneMax:0} m)"
                        : (inZone ? "Charging" : "Paused: get back inside the ring") + (boss && !boss.Dead ? ": kill the Juggernaut" : ": the Juggernaut is down, hold the ring");
                    break;
                }
                case Phase.Extract: title = $"<color=#ff4f9a>EXTRACT  {Mathf.Max(0f, extractT):0}</color>"; line = "UPL1NK TAKEN. Press Enter to go now"; break;
                case Phase.Failed: title = "<color=#ff4f9a>RUN FAILED</color>"; line = "Bell-E is down. R: run it again"; break;
                default: title = "<color=#ff4f9a>UPL1NK TAKEN</color>"; line = "Extracted. R: run it again"; break;
            }
            GUI.Label(new Rect(box.x, box.y + 8, box.width, 40), title, big);
            GUI.Label(new Rect(box.x, box.y + 50, box.width, 30), line, small);
            if (hold > 0f)
            {
                var bar = new Rect(box.x + 80, box.yMax - 10, (box.width - 160) * Mathf.Clamp01(hold / (phase == Phase.Ready ? ActivateSeconds : SpliceSeconds)), 5);
                GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Pink, 0, 0);
            }
            if (phase == Phase.Charging)
            {
                var bar = new Rect(box.x + 20, box.yMax + 6, (box.width - 40) * charge, 6);
                GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Pink, 0, 0);
            }
            if (phase == Phase.Extract) DrawExtractRing(box);
            DrawBeamLabels(sc);
            if (msgKeep && msgT > 0f && !string.IsNullOrEmpty(msg))
                GUI.Label(new Rect(w * 0.5f - 500, box.yMax + 14, 1000, 30), msg, small);
            if (phase == Phase.Taken && summary != null) DrawSummary(sc);
        }

        // The extract prompt's countdown: 48 ticks around the number that go dark one by one over the 6 s; the last 2 s the ring pulses.
        void DrawExtractRing(Rect box)
        {
            var c = new Vector2(box.xMax + 62f, box.y + 48f);
            float left = Mathf.Clamp01(extractT / ExtractSeconds), pulse = extractT < 2f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 14f) : 0f;
            SoUi.Fill(new Rect(c.x - 48f, c.y - 48f, 96f, 96f), new Color(0.04f, 0.03f, 0.08f, 0.8f));
            var m = GUI.matrix;
            for (int i = 0; i < 48; i++)
            {
                bool on = i < Mathf.CeilToInt(left * 48f);
                GUI.matrix = m; GUIUtility.RotateAroundPivot(i * 7.5f, c);
                SoUi.Fill(new Rect(c.x - 2f, c.y - 44f, 4f, on ? 12f + 4f * pulse : 6f), on ? Color.Lerp(Pink, Color.white, pulse) : new Color(0.3f, 0.25f, 0.4f, 0.8f));
            }
            GUI.matrix = m;
            GUI.Label(new Rect(c.x - 30f, c.y - 22f, 60f, 44f), Mathf.Max(0f, Mathf.Ceil(extractT)).ToString("0"), big);
        }

        // The end summary: a paper card in the SoUi style that slides in, with the run's three numbers.
        void DrawSummary(float sc)
        {
            var keep = GUI.matrix; var keepC = GUI.color;
            var sz = SoUi.Begin();
            float k = Mathf.Clamp01((Time.unscaledTime - finishAt) / 0.35f), e = 1f - (1f - k) * (1f - k);
            GUI.color = new Color(1f, 1f, 1f, e);
            var r = new Rect(sz.x * 0.5f - 380f, 330f + (1f - e) * 40f, 760f, 300f);
            SoUi.Card(r);
            SoUi.Fill(new Rect(r.x, r.y, r.width, 10f), Pink);
            GUI.Label(new Rect(r.x, r.y + 24f, r.width, 80f), "UPL<color=#ff4f9a>1</color>NK TAKEN", SoUi.Big);
            SoUi.Text(new Rect(r.x + 40f, r.y + 112f, r.width - 80f, 26f), "Extracted. The Krew owns the signal.", SoUi.Small, SoUi.Dark);
            string[] heads = { "TIME", "DRONES DOWNED", "ARMOUR LEFT", "SCRAP" }, vals = { sumTime, sumDrones, sumArmour, sumScrap };
            for (int i = 0; i < 4; i++)
            {
                var c = new Rect(r.x + 24f + i * 180f, r.y + 152f, 166f, 90f);
                SoUi.Fill(c, SoUi.Hex("efe6d2"));
                SoUi.Text(new Rect(c.x + 12f, c.y + 6f, c.width - 12f, 24f), heads[i], SoUi.Small, SoUi.Dark);
                SoUi.Text(new Rect(c.x + 12f, c.y + 32f, c.width - 12f, 52f), "<b>" + vals[i] + "</b>", SoUi.Label, SoUi.Ink);
            }
            SoUi.Text(new Rect(r.x + 40f, r.y + 256f, r.width - 80f, 30f), "R: run it again", SoUi.Small, SoUi.Dark);
            GUI.matrix = keep; GUI.color = keepC;
        }

        // Each beam's label stands in the sky with its name and distance, until it is spliced (the locked terminal's too).
        void DrawBeamLabels(float sc)
        {
            var cam = Camera.main; if (!cam || phase == Phase.Charging || Over) return;
            var all = new List<Beacon>(beacons); if (terminal != null) all.Add(terminal);
            foreach (var b in all)
            {
                if (b.Done || !b.Root) continue;
                var p = cam.WorldToScreenPoint(b.Base + Vector3.up * 45f);
                if (p.z <= 0f) continue;
                string t = $"{b.Name}  {Dist(b):0} m" + (b == terminal && phase != Phase.Ready ? "  LOCKED" : "");
                var r = new Rect(p.x / sc - 120f, (UnityEngine.Screen.height - p.y) / sc - 14f, 240f, 28f);
                GUI.Label(r, "<color=" + (b == terminal ? "#ff4f9a" : "#5cf2ff") + ">" + t + "</color>", small);
            }
        }

        string NextHint()
        {
            Beacon best = null; float bd = float.MaxValue;
            foreach (var b in beacons) if (!b.Done) { float d = Dist(b); if (d < bd) { bd = d; best = b; } }
            if (best == null) return "";
            return Near(best) ? $"{best.Name}: hold E to splice ({best.Progress / SpliceSeconds * 100f:0}%)" : $"Nearest: {best.Name}, {bd:0} m (follow the cyan beam)";
        }

        float Dist(Beacon b) => b == null || !Mech ? 0f : Vector3.Distance(Mech.transform.position, b.Base);
    }
}
