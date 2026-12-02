using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    public enum SoFrame { BellE, Basic, Breaker }

    // P-1 (kr0 F2): three playable bodies for the one mech controller. Bell-E is the FRAME with weapons; Basic is the pack's other frame
    // (no weapons, its own jetpack, the same clips); the Breaker is Hardlight's own view (Breaker rig + TripoRig meshes, built as Hardlight builds
    // it, 4 m tall, no weapons) driven by SoMech's state: speed, grounded and jetting stand for its walk, run, jump, jet, dash and air dash.
    // Switching keeps SoMech (position, yaw, velocity, cooldowns): only the visible body and the animation driver change. F5 cycles.
    public class SoFrames : MonoBehaviour
    {
        public SoMech Mech;
        public GameObject BellBody, BasicBody;        // the two FRAME models under the mech root (wired by the scene builder)
        public Animator BellAnim, BasicAnim;
        public SoFrame Current = SoFrame.BellE;

        public const float Height = 4f, BreakerH = 4.05f;   // SailOut's mech height; the Breaker's built height in rig units (Hardlight ActorViews.BreakerHeight)
        public static readonly string[] Words = { "bell-e", "basic", "breaker" };
        static readonly string[] Labels = { "Bell-E", "FRAME Basic", "Breaker" };
        static readonly string[] Subs = { "FRAME  ·  Breaker feel", "FRAME  ·  unarmed", "Hardlight  ·  minigun + pile-bunker" };

        public static SoFrames Instance { get; private set; }
        public string Label => Labels[(int)Current];
        public static string Title => Instance ? Labels[(int)Instance.Current] : "Bell-E";
        public static string Sub => Instance ? Subs[(int)Instance.Current] : Subs[0];
        public static bool Armed => !Instance || Instance.Current == SoFrame.BellE;

        GameObject breakerView;                     // squash target (SoMoveFx scales it), holds the Breaker at its fit scale
        Hardlight.InkKit.Breaker breaker;
        Hardlight.Runtime.TripoRig rig;
        bool started;
        static System.Reflection.FieldInfo fxBody;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (!Mech) Mech = GetComponent<SoMech>();
            Apply(Current);
            started = true;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && !SoInput.Blocked && k.f5Key.wasPressedThisFrame) Cycle();
            if (Current == SoFrame.Breaker && breaker) Drive();
        }

        public void Cycle() { Set((SoFrame)(((int)Current + 1) % 3)); }

        public bool Set(string word)
        {
            word = (word ?? "").Trim().ToLowerInvariant().Replace("-", "").Replace("_", "").Replace(" ", "");
            switch (word)
            {
                case "belle": case "bell": case "e": case "armed": return Set(SoFrame.BellE);
                case "basic": case "frame": case "framebasic": case "unarmed": return Set(SoFrame.Basic);
                case "breaker": case "hardlight": return Set(SoFrame.Breaker);
            }
            return false;
        }

        public bool Set(SoFrame f)
        {
            if (started && f == Current) return true;
            Apply(f);
            return true;
        }

        void Apply(SoFrame f)
        {
            Current = f;
            if (BellBody) BellBody.SetActive(f == SoFrame.BellE);
            if (BasicBody) BasicBody.SetActive(f == SoFrame.Basic);
            if (f == SoFrame.Breaker) EnsureBreaker();
            if (breakerView) breakerView.SetActive(f == SoFrame.Breaker && breaker);
            Mech.Armed = f == SoFrame.BellE;
            if (f == SoFrame.Breaker && !GetComponent<SoBreakerArms>()) gameObject.AddComponent<SoBreakerArms>().Mech = Mech;   // U-2: the Breaker's starter kit
            var anim = f == SoFrame.BellE ? BellAnim : f == SoFrame.Basic ? BasicAnim : null;
            Mech.Rebind(anim);
            var fx = f == SoFrame.BellE ? BellBody : f == SoFrame.Basic ? BasicBody : breakerView;
            SetFxBody(fx ? fx.transform : null);
            if (f == SoFrame.Breaker && breaker) Drive();
        }

        // SoMoveFx squashes and stretches one body transform it finds at Start (the animator's parent); point it at the one in use.
        void SetFxBody(Transform t)
        {
            var fx = GetComponent<SoMoveFx>(); if (!fx) return;
            if (fxBody == null) fxBody = typeof(SoMoveFx).GetField("body", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (fxBody == null) return;
            if (fxBody.GetValue(fx) is Transform old && old) old.localScale = Vector3.one;
            fxBody.SetValue(fx, t);
        }

        // ---- the Breaker, built the way Hardlight's ActorViews builds it: Breaker.Build, then TripoRig.Attach for the Tripo ink meshes
        void EnsureBreaker()
        {
            if (breaker) return;
            breakerView = new GameObject("Breaker view");
            breakerView.transform.SetParent(transform, false);
            breaker = Hardlight.InkKit.Breaker.Build(breakerView.transform);
            rig = Hardlight.Runtime.TripoRig.Attach(breaker, 0);
            // 4 m tall in world metres whatever the mech root's scale (the FRAME bodies ride the same root scale)
            float rootScale = Mathf.Max(0.0001f, transform.lossyScale.x);
            breaker.transform.localScale = Vector3.one * (Height / BreakerH / rootScale);
            foreach (var r in breaker.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = 2;   // Ignore Raycast: the chase cam looks past it
            foreach (var t in breakerView.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            Dress();
        }

        // The Mechs look group: Bell-E's toon recipe (a clone of its toon material) on the Breaker's textures and colours; the lit look is URP Lit.
        void Dress()
        {
            var look = GetComponent<SoMechLook>();
            Material template = null;
            if (look && look.Entries != null)
                foreach (var e in look.Entries) if (e != null && e.Toon != null && e.Toon.Length > 0 && e.Toon[0] && e.Toon[0].shader.name.StartsWith("FlatKit")) { template = e.Toon[0]; break; }
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var cache = new Dictionary<Material, (Material pack, Material toon)>();
            var entries = new List<SoMechLook.Entry>();
            foreach (var r in breaker.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                var src = r.sharedMaterials; var pack = new Material[src.Length]; var toon = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    var m = src[i];
                    if (!m) { pack[i] = toon[i] = m; continue; }
                    if (!cache.TryGetValue(m, out var pair)) { pair = Convert(m, lit, template); cache[m] = pair; }
                    pack[i] = pair.pack; toon[i] = pair.toon;
                }
                entries.Add(new SoMechLook.Entry { R = r, Pack = pack, Toon = toon });
            }
            if (look) look.Add(entries);
            else foreach (var e in entries) e.R.sharedMaterials = SoLook.IsToon ? e.Toon : e.Pack;
        }

        static (Material pack, Material toon) Convert(Material src, Shader lit, Material template)
        {
            var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
            var col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
            Color em = src.HasProperty("_EmissionColor") ? src.GetColor("_EmissionColor") : Color.black;
            bool glow = em.maxColorComponent > 0.02f;
            var pack = new Material(lit) { name = src.name + " (lit)" };
            if (tex) pack.SetTexture("_BaseMap", tex);
            pack.SetColor("_BaseColor", col); pack.SetFloat("_Smoothness", 0.2f); pack.SetFloat("_Metallic", 0f);
            if (glow) { pack.EnableKeyword("_EMISSION"); pack.SetColor("_EmissionColor", em); }
            Material toon;
            if (template)
            {
                toon = new Material(template) { name = src.name + " (toon)" };
                if (tex) toon.SetTexture("_BaseMap", tex); else toon.SetTexture("_BaseMap", null);
                toon.SetColor("_BaseColor", col);
                toon.SetColor("_ColorDim", Color.Lerp(col * 0.35f, new Color(0.07f, 0.05f, 0.16f), 0.55f));
                if (glow) { toon.EnableKeyword("_EMISSION"); toon.SetColor("_EmissionColor", em); } else toon.DisableKeyword("_EMISSION");
            }
            else toon = pack;
            return (pack, toon);
        }

        // SoMech's state stands in for the Breaker's own sim state, as Hardlight's ActorViews feeds it: velocity in rig units (x2 with a
        // 3 unit stride gives the full swing at run speed), aim from the body and the camera, grounded and jetting from the move.
        void Drive()
        {
            float rigScale = Height / BreakerH;
            breaker.velocity = Mech.Velocity / rigScale * 2f;
            breaker.StrideLength = 3f;
            breaker.aimYaw = Mech.transform.eulerAngles.y;
            breaker.aimPitch = Mech.View ? Mathf.DeltaAngle(0f, Mech.View.eulerAngles.x) : 0f;
            breaker.grounded = Mech.Move == SoMove.Ground;
            breaker.jetting = Mech.Move == SoMove.Fly || (Mech.Move == SoMove.Air && (Mech.Dashing || Mech.JetLeft > Mech.JetCooldown - 0.45f));
            var arms = SoBreakerArms.Instance;   // U-2: the arms drive the view's gun, wind-back and lance
            breaker.firing = arms && arms.Firing;
            breaker.charge = arms ? (arms.RingActive ? Mathf.Clamp01(arms.RingT / SoLockRules.Window) : Mathf.MoveTowards(breaker.charge, 0f, 6f * Time.deltaTime)) : 0f;
            breaker.strike = arms ? arms.Strike : 0f;
        }
    }
}
