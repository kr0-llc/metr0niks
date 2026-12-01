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
        public float ZoneRadius = 220f, HackSeconds = 60f, HoldSeconds = 2f, Reach = 12f;
        // GDD, The Uplink raid: a splice needs a living mech within 7 m in plan and 4 m up or down, a clear line from its chest, and E held 2.5 s; progress is kept.
        public float SpliceReach = 7f, SpliceHeight = 4f, SpliceSeconds = 2.5f, ActivateReach = 7f, ActivateHeight = 8f, ActivateSeconds = 2f;
        public Material[] KrewScreens, KrewHolos;

        enum Phase { Waiting, Relays, Ready, Hacking, Taken, Failed }
        Phase phase = Phase.Waiting;
        readonly List<Beacon> beacons = new List<Beacon>();
        Beacon terminal;
        float hold, hackT, msgT;

        // The drones' hooks (SoDrones): a run counter that grows at every (re)start, the splice count, whether the run is on, and Fail.
        public int RunId { get; private set; }
        public int Spliced => beacons.FindAll(b => b.Done).Count;
        public bool Running => phase == Phase.Relays || phase == Phase.Ready || phase == Phase.Hacking;
        public bool Over => phase == Phase.Taken || phase == Phase.Failed;
        public void Fail(string why) { if (!Running) return; phase = Phase.Failed; hold = 0f; Say(why + ". R: run it again.", 999f); }
        string msg;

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

        sealed class Beacon { public Transform Root; public Vector3 Base; public Renderer Beam; public Light Light; public bool Done; public string Name; public float Progress; public Renderer[] Segs; }
        sealed class Screen { public Renderer R; public Material[] Own, Krew; public float Next, Until; public bool OnKrew; }
        readonly List<Screen> screens = new List<Screen>();
        readonly List<(Light l, float i)> zoneLights = new List<(Light, float)>();
        MaterialPropertyBlock mpb;

        static readonly Color Cyan = new Color(0.36f, 0.95f, 1f), Pink = new Color(1f, 0.31f, 0.6f), Done = new Color(0.35f, 1f, 0.55f);

        void Update()
        {
            if (phase == Phase.Waiting)
            {
                if (Levels && !Levels.Loading && Levels.Current >= 0) Setup();
                return;
            }
            var k = Keyboard.current;
            if (k != null && !SoInput.Blocked && k.rKey.wasPressedThisFrame) { Restart(); return; }
            msgT -= Time.deltaTime;
            bool e = k != null && k.eKey.isPressed && Mech && Mech.Controlled;
            Holding = -1;

            switch (phase)
            {
                case Phase.Relays:
                {
                    var b = Nearest(false);
                    bool ok = b != null && e && !(SoHealth.Player && SoHealth.Player.Down);
                    if (ok) { Holding = beacons.IndexOf(b); b.Progress += Time.deltaTime; hold = b.Progress; if (b.Progress >= SpliceSeconds) Splice(b); }
                    else hold = b != null ? b.Progress : 0f;
                    if (k != null && k.eKey.wasPressedThisFrame && Mech && Mech.Controlled && Near(terminal, ActivateReach, ActivateHeight)) Say(LockedText(), 5f);
                    break;
                }
                case Phase.Ready:
                    if (Near(terminal, ActivateReach, ActivateHeight) && e && !(SoHealth.Player && SoHealth.Player.Down)) { hold += Time.deltaTime; if (hold >= ActivateSeconds) StartHack(); }
                    else hold = 0f;
                    break;
                case Phase.Hacking:
                    hackT += Time.deltaTime;
                    Glitch(hackT / HackSeconds);
                    if (hackT >= HackSeconds) Take();
                    break;
            }
            foreach (var b in beacons) Pulse(b);
            if (terminal != null) Pulse(terminal);
        }

        void Setup()
        {
            mpb = new MaterialPropertyBlock();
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
            terminal.Light.intensity = 3f;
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
            var mat = new Material(Shader.Find("Sprites/Default")) { color = c * new Color(1, 1, 1, 0.55f) };
            var r = beam.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pad.GetComponent<Collider>());
            pad.transform.SetParent(root, false); pad.transform.localPosition = new Vector3(0, 0.1f, 0); pad.transform.localScale = new Vector3(SpliceReach * 2f, 0.05f, SpliceReach * 2f);
            pad.GetComponent<Renderer>().sharedMaterial = new Material(mat) { color = c * new Color(1, 1, 1, 0.25f) };
            var l = new GameObject("light").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(0, 6f, 0);
            l.type = LightType.Point; l.range = 30f; l.intensity = 12f; l.color = c; l.shadows = LightShadows.None;
            return new Beacon { Root = root, Base = root.position, Beam = r, Light = l, Name = name };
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
            if (left > 0) { Say($"{b.Name} spliced. {left} to go."); return; }
            phase = Phase.Ready;
            terminal.Beam.sharedMaterial.color = Pink * new Color(1, 1, 1, 0.55f); terminal.Light.intensity = 12f;
            foreach (var sr in terminal.Segs) sr.sharedMaterial.color = Pink;
            Say("All relays spliced. The Uplink terminal is open: go to the pink beam on the podium and hold E to start the hack.");
        }

        void StartHack()
        {
            hold = 0f; hackT = 0f; phase = Phase.Hacking;
            screens.Clear(); zoneLights.Clear();
            var c = new Vector2(Terminal.x, Terminal.z);
            var level = Levels ? UnityEngine.SceneManagement.SceneManager.GetActiveScene() : default;
            foreach (var root in level.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    var p = r.bounds.center;
                    if (Vector2.Distance(new Vector2(p.x, p.z), c) > ZoneRadius) continue;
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
                    if (screen) screens.Add(new Screen { R = r, Own = own, Krew = krew, Next = Random.Range(0f, 1.5f) });
                }
                foreach (var l in root.GetComponentsInChildren<Light>())
                {
                    var p = l.transform.position;
                    if (Vector2.Distance(new Vector2(p.x, p.z), c) <= ZoneRadius) zoneLights.Add((l, l.intensity));
                }
            }
            Say($"UPLINK HACK STARTED. {screens.Count} screens in the zone. Hold the area for {HackSeconds:0} s.");
        }

        // Flicker every screen in the zone and cut it to Krew content for a moment, more often as the hack climbs.
        void Glitch(float progress)
        {
            float t = Time.time;
            foreach (var s in screens)
            {
                if (!s.R) continue;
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
            foreach (var (l, i) in zoneLights) if (l) l.intensity = i * (Random.value < 0.1f ? 0.1f : Random.Range(0.7f, 1.4f));
        }

        void Take()
        {
            phase = Phase.Taken;
            foreach (var s in screens) { if (!s.R) continue; s.R.sharedMaterials = s.Krew; mpb.Clear(); mpb.SetFloat("_Boost", 1.4f); s.R.SetPropertyBlock(mpb); }
            foreach (var (l, i) in zoneLights) if (l) { l.intensity = i; l.color = Pink; }
            terminal.Done = true;
            Say("UPLINK TAKEN. The Krew owns the Undercity's signal. Mission complete. R: run it again.", 999f);
        }

        void Restart()
        {
            foreach (var s in screens) if (s.R) { s.R.sharedMaterials = s.Own; s.R.SetPropertyBlock(null); }
            foreach (var (l, i) in zoneLights) if (l) l.intensity = i;
            screens.Clear(); zoneLights.Clear();
            foreach (var b in beacons) if (b.Root) Destroy(b.Root.gameObject);
            if (terminal != null && terminal.Root) Destroy(terminal.Root.gameObject);
            beacons.Clear(); terminal = null; hold = 0f; hackT = 0f;
            if (Levels) Levels.Spawn();
            SoMaintDroid.ResetAll();   // R brings the droids back
            Setup();
        }

        void Say(string s, float secs = 6f) { msg = s; msgT = secs; }

        GUIStyle big, small;
        void OnGUI()
        {
            if (phase == Phase.Waiting) return;
            if (big == null)
            {
                big = new GUIStyle { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true, normal = { textColor = Color.white } };
                small = new GUIStyle(big) { fontSize = 16, fontStyle = FontStyle.Normal };
            }
            float sc = Mathf.Max(1f, UnityEngine.Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float w = UnityEngine.Screen.width / sc;
            var box = new Rect(w * 0.5f - 330, 18, 660, 96);
            GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.04f, 0.03f, 0.08f, 0.8f), 0, 0);
            string title, line;
            int done = beacons.FindAll(b => b.Done).Count;
            switch (phase)
            {
                case Phase.Relays: title = $"<color=#5cf2ff>RELAYS {done} / {beacons.Count}</color>"; line = NextHint(); break;
                case Phase.Ready: title = "<color=#ff4f9a>UPLINK OPEN</color>"; line = $"Terminal {Dist(terminal):0} m: hold E in the pink ring ({ActivateSeconds:0} s)"; break;
                case Phase.Hacking:
                    float left = Mathf.Max(0f, HackSeconds - hackT);
                    title = $"<color=#ff4f9a>UPLINK HACK  {(int)left / 60}:{(int)left % 60:00}</color>"; line = $"Krew signal {hackT / HackSeconds * 100f:0}%"; break;
                case Phase.Failed: title = "<color=#ff4f9a>RUN FAILED</color>"; line = "Bell-E is down. R: run it again"; break;
                default: title = "<color=#ff4f9a>UPL1NK TAKEN</color>"; line = "Mission complete. R: run it again"; break;
            }
            GUI.Label(new Rect(box.x, box.y + 8, box.width, 40), title, big);
            GUI.Label(new Rect(box.x, box.y + 50, box.width, 30), line, small);
            if (hold > 0f)
            {
                var bar = new Rect(box.x + 80, box.yMax - 10, (box.width - 160) * Mathf.Clamp01(hold / (phase == Phase.Ready ? ActivateSeconds : SpliceSeconds)), 5);
                GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Pink, 0, 0);
            }
            if (phase == Phase.Hacking)
            {
                var bar = new Rect(box.x + 20, box.yMax + 6, (box.width - 40) * hackT / HackSeconds, 6);
                GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Pink, 0, 0);
            }
            DrawBeamLabels(sc);
            if (msgT > 0f && !string.IsNullOrEmpty(msg))
                GUI.Label(new Rect(w * 0.5f - 500, box.yMax + 20, 1000, 30), msg, small);
        }

        // Each beam's label stands in the sky with its name and distance, until it is spliced (the locked terminal's too).
        void DrawBeamLabels(float sc)
        {
            var cam = Camera.main; if (!cam || phase == Phase.Hacking || Over) return;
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
