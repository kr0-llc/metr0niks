using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Maintenance droids (kr0 2026-12-01): Protofactor's Maintenance Orb, placed around the map as idle (hovering and wandering) or broken
    // (slumped on the ground). Hold E within reach to FIX a broken one (2 s, ring); E on a ready one ACTIVATES it: it flies to Bell-E,
    // works with its tool, applies the effect, and is used up for the run. TintBlue = repair (the game's Field repair, 40% of max armour),
    // Army = overdrive (the game's Overclock, 15 s: SoOverdrive). Prefabs come in through Install (runtime does not need the pack).
    public class SoMaintDroid : MonoBehaviour
    {
        public enum Kind { Repair, Overdrive }
        public enum State { Broken, Fixing, Rising, Ready, Coming, Working, Spent }
        public struct Spot { public Vector3 Pos; public Kind Kind; public bool Broken; public Spot(Vector3 pos, Kind kind, bool broken) { Pos = pos; Kind = kind; Broken = broken; } }

        public const float RepairFraction = 0.4f, OverdriveSeconds = 15f;
        public static float FixSeconds = 2f, Reach = 9f, Hover = 3f, Roam = 5f, ShowLabelWithin = 60f;
        public static readonly List<SoMaintDroid> All = new List<SoMaintDroid>();
        public static SoMech Mech;

        public Kind Type; public State Mode; public bool StartBroken;
        public Vector3 Home;                 // the spot, on the ground
        public float Fixed01;                // 0..1 fix progress while Fixing
        Animator anim; Transform root; Light glow; ParticleSystem sparks; GameObject beam; Renderer beamR;
        float t, wanderT, scale = 1f, ground;
        Vector3 target, floatPos;
        string playing;
        static readonly Color Blue = new Color(0.36f, 0.78f, 1f), Orange = new Color(1f, 0.62f, 0.2f);
        Color Tint => Type == Kind.Repair ? Blue : Orange;

        // ---- install ---------------------------------------------------------------------------------------------------------------

        // Spawns a droid per spot under a new "Maintenance droids" object (with the input and label driver). Spot positions are map x,z (y = ground
        // search start: a spot with y > 5 searches down from there, else from the sky). Returns the parent; calling again replaces the old set.
        public static Transform Install(IList<Spot> spots, GameObject repairPrefab, GameObject overdrivePrefab, SoMech mech, float scale = 2f)
        {
            var old = GameObject.Find("Maintenance droids"); if (old) Destroy(old);
            All.Clear(); Mech = mech;
            var parent = new GameObject("Maintenance droids");
            parent.AddComponent<SoMaintDroids>();
            foreach (var s in spots)
            {
                var prefab = s.Kind == Kind.Repair ? repairPrefab : overdrivePrefab;
                if (!prefab) continue;
                var go = Instantiate(prefab, parent.transform);
                go.name = "Droid " + s.Kind + " " + All.Count;
                var d = go.AddComponent<SoMaintDroid>();
                d.Type = s.Kind; d.StartBroken = s.Broken; d.scale = scale;
                float y = 1f;
                if (Physics.Raycast(new Vector3(s.Pos.x, s.Pos.y > 5f ? s.Pos.y : 250f, s.Pos.z), Vector3.down, out var hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore)) y = hit.point.y;
                d.Home = new Vector3(s.Pos.x, y, s.Pos.z);
                d.Begin();
                All.Add(d);
            }
            return parent.transform;
        }

        public static void ResetAll() { foreach (var d in All) if (d) d.Begin(); }

        // ---- life ------------------------------------------------------------------------------------------------------------------

        void Begin()
        {
            gameObject.SetActive(true);
            root = transform; anim = GetComponentInChildren<Animator>();
            if (anim) { anim.applyRootMotion = false; anim.enabled = true; anim.speed = 1f; }
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            ground = Home.y; transform.localScale = Vector3.one * scale;
            Fixed01 = 0f; t = 0f; playing = null;
            if (!glow)
            {
                glow = new GameObject("glow").AddComponent<Light>(); glow.transform.SetParent(transform, false);
                glow.type = LightType.Point; glow.range = 14f; glow.shadows = LightShadows.None;
                beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(beam.GetComponent<Collider>());
                beam.transform.SetParent(transform.parent, false);
                beamR = beam.GetComponent<Renderer>(); beamR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                beamR.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
                var go = new GameObject("sparks"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.5f;
                sparks = go.AddComponent<ParticleSystem>();
                var main = sparks.main; main.startLifetime = 0.5f; main.startSpeed = 3f; main.startSize = 0.12f; main.gravityModifier = 1.5f; main.startColor = new Color(1f, 0.9f, 0.5f);
                var em = sparks.emission; em.rateOverTime = 0f;
                var sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
                var pr = sparks.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            }
            beamR.sharedMaterial.color = Tint * new Color(1, 1, 1, 0.3f);
            beam.SetActive(true);
            beam.transform.localScale = new Vector3(0.9f, 14f, 0.9f);
            beam.transform.position = Home + Vector3.up * 14f;
            if (StartBroken)
            {
                Mode = State.Broken;
                transform.position = Home + Vector3.up * 0.1f; transform.rotation = Quaternion.Euler(0, Hash(Home) * 360f, 0);
                Pose("Death", 0.99f);   // lying where it died, held on the last frame
            }
            else { Mode = State.Ready; floatPos = Home + Vector3.up * Hover; transform.position = floatPos; target = floatPos; wanderT = Random.Range(0.5f, 2f); Play("Idle"); }
        }

        static float Hash(Vector3 p) => Mathf.Abs(Mathf.Sin(p.x * 12.9898f + p.z * 78.233f) * 43758.5453f) % 1f;

        // Plays a clip from its start; Pose holds one normalised frame instead.
        void Play(string clip, float fade = 0.2f)
        {
            if (!anim || playing == clip) return;
            playing = clip; anim.speed = 1f; anim.CrossFadeInFixedTime(clip, fade, 0, 0f);
        }
        void Pose(string clip, float at)
        {
            if (!anim) return;
            playing = clip; anim.speed = 0f; anim.Play(clip, 0, at); anim.Update(0f);
        }
        // One-shot clips restart when they end, so a hold looks like a continuous job.
        void Loop(string clip)
        {
            if (!anim) return;
            if (playing != clip) { Play(clip); return; }
            var st = anim.GetCurrentAnimatorStateInfo(0);
            if (st.normalizedTime >= 0.98f && !anim.IsInTransition(0)) { playing = null; Play(clip, 0.1f); }
        }

        void Update()
        {
            t += Time.deltaTime;
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 5f + Home.x);
            bool dead = Mode == State.Broken;
            glow.color = Tint; glow.intensity = Mode == State.Spent ? 0f : dead ? 0.5f + Mathf.PerlinNoise(Time.time * 9f, Home.z) * 2f : 4f * pulse;
            if (beam) { beam.SetActive(Mode != State.Spent && Mode != State.Working && Mode != State.Coming); beam.transform.position = Home + Vector3.up * 14f; }
            switch (Mode)
            {
                case State.Broken:
                    if (Random.value < Time.deltaTime * 0.8f) sparks.Emit(Random.Range(2, 6));
                    break;
                case State.Fixing:
                    Loop("UsePliers1");
                    if (Random.value < Time.deltaTime * 6f) sparks.Emit(3);
                    break;
                case State.Rising:
                {
                    float k = Mathf.SmoothStep(0, 1, t / 1.3f);
                    transform.position = Vector3.Lerp(Home + Vector3.up * 0.1f, Home + Vector3.up * Hover, k);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, transform.eulerAngles.y, 0), 0.1f);
                    if (t < 0.5f) Play("PliersUpToIdle"); else Play("FlyNormal");
                    if (t >= 1.3f) { Mode = State.Ready; floatPos = transform.position; target = floatPos; wanderT = 1f; Play("Idle"); Toast(Name + " droid online: E to use."); }
                    break;
                }
                case State.Ready: Wander(); break;
                case State.Coming:
                {
                    if (!Mech) { Mode = State.Ready; break; }
                    // Hover 4 m out in front of Bell-E at head height.
                    var goal = Mech.transform.position + Mech.transform.forward * 4f + Vector3.up * 3.5f;
                    Face(goal - transform.position);
                    transform.position = Vector3.MoveTowards(transform.position, goal, 22f * Time.deltaTime);
                    Play("FlyCombat");
                    if ((transform.position - goal).sqrMagnitude < 0.5f) { Mode = State.Working; t = 0f; applied = false; }
                    break;
                }
                case State.Working:
                {
                    if (Mech)
                    {
                        var goal = Mech.transform.position + Mech.transform.forward * 4f + Vector3.up * 3.5f;
                        transform.position = Vector3.Lerp(transform.position, goal, 6f * Time.deltaTime);
                        Face(Mech.transform.position + Vector3.up * 2f - transform.position);
                    }
                    Loop(Type == Kind.Repair ? "UseWeldingDevice" : "UseElectronicHackingDevice");
                    if (Random.value < Time.deltaTime * 14f) sparks.Emit(2);
                    glow.intensity = 9f * pulse;
                    if (!applied && t >= 1.2f) Apply();
                    if (t >= 2.4f) { Mode = State.Spent; t = 0f; Play("Death", 0.15f); }
                    break;
                }
                case State.Spent:
                {
                    // Powers down, sinks and shrinks away.
                    float k = Mathf.Clamp01((t - 0.8f) / 1.2f);
                    transform.position += Vector3.down * 1.2f * k * Time.deltaTime;
                    transform.localScale = Vector3.one * scale * (1f - k);
                    if (k >= 1f) gameObject.SetActive(false);
                    break;
                }
            }
        }
        bool applied;

        string Name => Type == Kind.Repair ? "REPAIR" : "OVERDRIVE";

        void Face(Vector3 dir)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * Time.deltaTime);
        }

        void Wander()
        {
            wanderT -= Time.deltaTime;
            float bob = Mathf.Sin(Time.time * 1.7f + Home.x) * 0.25f;
            var flat = new Vector3(target.x - floatPos.x, 0, target.z - floatPos.z);
            if (flat.sqrMagnitude > 0.25f)
            {
                Face(flat);
                floatPos += flat.normalized * 1.6f * Time.deltaTime;
                Play("FlyNormal");
            }
            else
            {
                if (wanderT <= 0f)
                {
                    var o = Random.insideUnitCircle * Roam;
                    target = new Vector3(Home.x + o.x, 0, Home.z + o.y);
                    wanderT = Random.Range(2f, 5f);
                    if (Random.value < 0.4f) { Play("IdleLookAround"); target = floatPos; wanderT = 3f; }
                }
                else if (playing == "FlyNormal") Play("Idle");
                else if (playing == "IdleLookAround" && anim && anim.GetCurrentAnimatorStateInfo(0).normalizedTime >= 0.98f) Play("Idle");
            }
            transform.position = new Vector3(floatPos.x, Home.y + Hover + bob, floatPos.z);
        }

        // ---- player actions --------------------------------------------------------------------------------------------------------

        public bool CanFix => Mode == State.Broken || Mode == State.Fixing;
        public bool CanUse => Mode == State.Ready;
        public float Dist => !Mech ? 1e9f : Vector3.Distance(Mech.transform.position + Vector3.up * 2f, Mode == State.Broken || Mode == State.Fixing ? Home : transform.position);

        public void FixNow() { if (!CanFix) return; Mode = State.Rising; t = 0f; Fixed01 = 0f; playing = null; anim.speed = 1f; Play("PliersUpToIdle"); }

        public void Slump() { Mode = State.Broken; Fixed01 = 0f; playing = null; Pose("Death", 0.99f); }

        public bool Activate()
        {
            if (!CanUse) return false;
            if (Type == Kind.Repair && SoHealth.Player != null && SoHealth.Player.Hp >= SoHealth.Player.Max - 0.5f) { Toast("Armour is full: keep the repair droid for later."); return false; }
            Mode = State.Coming; t = 0f; return true;
        }

        void Apply()
        {
            applied = true;
            if (Type == Kind.Repair)
            {
                var h = SoHealth.Player;
                if (h != null) { float was = h.Hp; h.Heal(h.Max * RepairFraction); Toast($"REPAIR: armour +{h.Hp - was:0} ({h.Hp:0} / {h.Max:0})."); }
                else Toast("REPAIR: armour restored.");
            }
            else { SoOverdrive.Start(OverdriveSeconds); Toast($"OVERDRIVE: {OverdriveSeconds:0} s of faster fire and harder hits."); }
            sparks.Emit(40);
        }

        // ---- toast -----------------------------------------------------------------------------------------------------------------

        public static string ToastText; public static float ToastUntil;
        public static void Toast(string s) { ToastText = s; ToastUntil = Time.time + 4f; }

        // ---- console ---------------------------------------------------------------------------------------------------------------

        [SoCommand("droids", "maintenance droids: list, reset (all back to their start), fix (repair every broken one)", Args = "list|reset|fix")]
        static string Cmd(string[] a)
        {
            if (All.Count == 0) return "no maintenance droids in this scene (the Uplink run has them)";
            string w = a.Length > 0 ? a[0] : "list";
            if (w == "reset") { ResetAll(); return "droids reset"; }
            if (w == "fix") { int n = 0; foreach (var d in All) if (d.CanFix) { d.FixNow(); n++; } return n + " fixed"; }
            var sb = new System.Text.StringBuilder();
            foreach (var d in All) sb.Append(d.Type).Append(' ').Append(d.Mode).Append(" at ").Append(d.Home.ToString("0")).Append(Mech ? $"  {d.Dist:0} m" : "").Append('\n');
            return sb.ToString().TrimEnd();
        }
    }

    // Input (E) and the world labels for every droid.
    public class SoMaintDroids : MonoBehaviour
    {
        SoMaintDroid fixing; float hold;

        void Update()
        {
            var mech = SoMaintDroid.Mech;
            var k = Keyboard.current;
            if (k == null || !mech || !mech.Controlled || SoInput.Blocked) { Cancel(); return; }
            SoMaintDroid best = null; float bd = SoMaintDroid.Reach;
            foreach (var d in SoMaintDroid.All) { if (!d || !(d.CanFix || d.CanUse)) continue; float x = d.Dist; if (x <= bd) { bd = x; best = d; } }
            if (fixing != null && best != fixing) Cancel();
            if (best == null) return;
            if (best.CanFix)
            {
                if (k.eKey.isPressed)
                {
                    if (fixing != best) { fixing = best; hold = 0f; best.Mode = SoMaintDroid.State.Fixing; best.Fixed01 = 0f; }
                    hold += Time.deltaTime; best.Fixed01 = hold / SoMaintDroid.FixSeconds;
                    if (hold >= SoMaintDroid.FixSeconds) { best.FixNow(); fixing = null; hold = 0f; }
                }
                else Cancel();
            }
            else if (k.eKey.wasPressedThisFrame) best.Activate();
        }

        void Cancel()
        {
            if (fixing != null && fixing.Mode == SoMaintDroid.State.Fixing) { fixing.Slump(); }
            fixing = null; hold = 0f;
        }

        GUIStyle small;
        void OnGUI()
        {
            var cam = Camera.main; var mech = SoMaintDroid.Mech;
            if (!cam || SoMaintDroid.All.Count == 0) return;
            var sz = SoUi.Begin();
            float s = Screen.height / 1080f;
            if (small == null) { small = new GUIStyle(SoUi.Small) { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold }; }
            foreach (var d in SoMaintDroid.All)
            {
                if (!d || d.Mode == SoMaintDroid.State.Spent) continue;
                var p = d.Mode == SoMaintDroid.State.Broken || d.Mode == SoMaintDroid.State.Fixing ? d.Home + Vector3.up * 3f : d.transform.position + Vector3.up * 3.2f;
                float dist = Vector3.Distance(cam.transform.position, p);
                if (dist > SoMaintDroid.ShowLabelWithin) continue;
                var sp = cam.WorldToScreenPoint(p); if (sp.z <= 0f) continue;
                float x = sp.x / s, y = (Screen.height - sp.y) / s;
                bool near = d.Dist <= SoMaintDroid.Reach;
                string kind = d.Type == SoMaintDroid.Kind.Repair ? "REPAIR" : "OVERDRIVE";
                string line = d.Mode == SoMaintDroid.State.Broken ? (near ? "BROKEN: HOLD E TO FIX" : "BROKEN")
                            : d.Mode == SoMaintDroid.State.Fixing ? "FIXING..."
                            : d.Mode == SoMaintDroid.State.Ready ? (near ? "E TO USE" : "READY") : "WORKING";
                var col = d.Type == SoMaintDroid.Kind.Repair ? SoUi.Cyan : new Color(1f, 0.62f, 0.2f);
                var card = new Rect(x - 110, y - 36, 220, 52);
                SoUi.Card(card, SoUi.Paper);
                SoUi.Fill(new Rect(card.x, card.y, 6, card.height), col);
                SoUi.Text(new Rect(card.x + 6, card.y + 2, card.width - 6, 24), kind, small, SoUi.Ink);
                SoUi.Text(new Rect(card.x + 6, card.y + 24, card.width - 6, 24), line, small, d.Mode == SoMaintDroid.State.Broken ? SoUi.Pink : SoUi.Dark);
                if (d.Mode == SoMaintDroid.State.Fixing) Ring(new Vector2(x, y + 50), d.Fixed01, col);
            }
            if (Time.time < SoMaintDroid.ToastUntil)
            {
                var r = new Rect(sz.x * 0.5f - 330, 130, 660, 40);
                SoUi.Card(r, SoUi.Paper);
                SoUi.Text(r, SoMaintDroid.ToastText, small, SoUi.Ink);
            }
            GUI.matrix = Matrix4x4.identity;
        }

        // A ring of 28 ticks that fills up with the hold.
        static void Ring(Vector2 c, float f, Color col)
        {
            const int N = 28; const float R = 22f;
            SoUi.Fill(new Rect(c.x - R - 8, c.y - R - 8, 2 * R + 16, 2 * R + 16), new Color(0.06f, 0.05f, 0.13f, 0.7f));
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2f - Mathf.PI / 2f;
                var q = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R;
                SoUi.Fill(new Rect(q.x - 3, q.y - 3, 6, 6), i / (float)N < f ? col : new Color(1, 1, 1, 0.2f));
            }
        }
    }
}

namespace SailOut
{
    // Scene holder: serialized prefabs and spots; installs the droids when the scene starts (or on demand).
    public class SoMaintDroidSet : MonoBehaviour
    {
        public GameObject Repair, Overdrive;
        public SoMech Mech;
        public float Scale = 2f;
        [System.Serializable] public struct Item { public Vector3 Pos; public SoMaintDroid.Kind Kind; public bool Broken; }
        public Item[] Items = new Item[0];
        public bool AutoInstall = true;
        void Start() { if (AutoInstall) Install(); }
        public void Install()
        {
            if (!Mech) Mech = FindFirstObjectByType<SoMech>();
            var list = new System.Collections.Generic.List<SoMaintDroid.Spot>();
            foreach (var i in Items) list.Add(new SoMaintDroid.Spot(i.Pos, i.Kind, i.Broken));
            SoMaintDroid.Install(list, Repair, Overdrive, Mech, Scale);
        }
    }
}
