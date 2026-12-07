using System.Collections.Generic;
using System.Diagnostics;
using Hardlight.InkKit;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Garage
{
    // The Breaker on the garage gantry (garage rework, commit 1). It shows the fitted set with the selected tile's part in its slot,
    // so a part is on the mech before it is bought. A rebuild is Breaker.Build, TripoRig.Attach and ItemViews.Mount; built mechs are
    // kept by loadout key (a few, least recently shown first out) so clicking back and forth between tiles does not rebuild.
    // A plain view: it reads a Loadout and never touches the campaign.
    public sealed class GarageMech : MonoBehaviour
    {
        public const int MaxCached = 6;                     // built mechs kept hidden for a quick switch back
        public const float CacheAboveMs = 50f;              // the plan's budget: a rebuild slower than this is worth keeping

        public Transform Turntable { get; private set; }    // HlGame turns this; the shown mech sits on it
        public Breaker Mech { get; private set; }           // the mech on show
        public string Key { get; private set; }             // the shown loadout's key (the six fitted ids)
        public bool Previewing { get; private set; }        // the shown part is the selected tile's, not the fitted one (the juicer reads it)
        public Slot FocusSlot { get; private set; } = Slot.ArmR;
        public float LastBuildMs { get; private set; }      // the last real rebuild, for the plan's measure
        public int Builds { get; private set; }             // real rebuilds so far (cache hits do not count)
        public Vector3 CamNudge { get; private set; }       // world offset HlGame adds to the garage camera's look point: eases toward the chosen slot

        // the juicer's hooks: a new mech went on show (a fit or a preview), with the slot that changed
        public event System.Action<Slot, bool> OnShown;

        readonly Dictionary<string, Breaker> built = new Dictionary<string, Breaker>();
        readonly List<string> recent = new List<string>();   // least recently shown first
        readonly Dictionary<string, List<Material>> ownMats = new Dictionary<string, List<Material>>();   // per built mech: the private materials its build made

        public static GarageMech Create(Transform garageRoot)
        {
            var go = new GameObject("GarageMech");
            go.transform.SetParent(garageRoot, false);
            var g = go.AddComponent<GarageMech>();
            g.Turntable = new GameObject("Turntable").transform;
            g.Turntable.SetParent(go.transform, false);
            // the frame's chest lamp breathes pink while it hangs in the bay (Garage finish slice b)
            var lamp = new GameObject("chest lamp"); lamp.transform.SetParent(g.Turntable, false);
            lamp.transform.localPosition = (SlotPoint(Slot.Core) + new Vector3(0f, 0.4f, 1.4f)) * ActorViews.MechScale;
            g.lamp = lamp.AddComponent<Light>(); g.lamp.type = LightType.Point; g.lamp.color = Brand.Pink; g.lamp.range = 4.5f; g.lamp.intensity = 0f; g.lamp.shadows = LightShadows.None;
            return g;
        }

        public static string KeyOf(Loadout l) => l == null ? "" : string.Join("|", l.Fitted);

        // The loadout the garage shows: the fitted set, with `selected` (null = Empty) in `slot`.
        public static Loadout Shown(Loadout fitted, Slot slot, string selected)
        {
            var l = new Loadout();                           // the view only reads the fitted ids
            for (int i = 0; i < l.Fitted.Length; i++) l.Fitted[i] = fitted.Fitted[i];
            l.Fitted[(int)slot] = selected;
            return l;
        }

        // Puts this loadout on the gantry. Returns true when the shown mech changed.
        public bool Show(Loadout l, Slot focus, bool previewing)
        {
            FocusSlot = focus;
            string key = KeyOf(l);
            // kr0 2026-11-23 (17921464): a pick, a slot change or a menu change keeps the facing the player turned it to (it no longer snaps back to the lens)
            bool changed = key != Key;
            Previewing = previewing;
            if (!changed && Mech != null) return false;
            if (Mech != null) Mech.gameObject.SetActive(false);
            if (!built.TryGetValue(key, out var b) || b == null)
            {
                var pre = new HashSet<Material>(Resources.FindObjectsOfTypeAll<Material>());   // to find what this build makes (Tripo makes some it never uses)
                var sw = Stopwatch.StartNew();
                b = Breaker.Build(Turntable);
                b.transform.localScale = Vector3.one * ActorViews.MechScale;
                b.transform.localPosition = Vector3.up * PadLift;
                TripoRig.Attach(b);                          // the Tripo ink look, F1 flips it with the raid's
                CoolTagGlow(b.gameObject);
                ItemViews.Mount(b, l);                       // after Tripo, so the toggle does not hide the parts
                b.enabled = false;                           // a still pose; the turntable turns it
                sw.Stop(); LastBuildMs = (float)sw.Elapsed.TotalMilliseconds; Builds++;
                built[key] = b;
                var mine = new List<Material>();
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (!pre.Contains(m) && IsPrivate(m)) mine.Add(m);
                ownMats[key] = mine;
            }
            b.gameObject.SetActive(Frame == null);   // a coming-soon frame's model holds the bay until it is put away
            Mech = b; Key = key;
            recent.Remove(key); recent.Add(key);
            while (recent.Count > MaxCached) Evict(recent[0]);
            OnShown?.Invoke(focus, previewing);
            return true;
        }

        /// QA 2026-12-02 (16): the skin's pink tag glow (HDR gain 2.6, tuned for the raid street) blooms the whole mech hot magenta in the garage's close, bright frame.
        /// The glow lives on each rig's own materials ("tripo ..."), so the garage turns its copies down and the raid's stay as they are.
        public const float GarageTagGlow = 0.7f;
        static void CoolTagGlow(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name.StartsWith("tripo ") && m.HasProperty("_SkinGlow")) { var g = m.GetVector("_SkinGlow"); if (g.x > GarageTagGlow) { g.x = GarageTagGlow; m.SetVector("_SkinGlow", g); } }
        }

        void Evict(string key)
        {
            recent.Remove(key);
            if (!built.TryGetValue(key, out var b)) return;
            built.Remove(key);
            if (b != null) Dispose(b.gameObject);
            if (ownMats.TryGetValue(key, out var mats)) { foreach (var m in mats) if (m != null) Kill(m); ownMats.Remove(key); }
        }

        public int CachedCount => built.Count;

        // Destroys a built mech and the materials only it used (Tripo's per-rig copies and the items' own glow copies); the shared
        // ink materials stay, they are cached by colour for every mech.
        public static void Dispose(GameObject go)
        {
            var mats = new HashSet<Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) if (m != null && IsPrivate(m)) mats.Add(m);
            Kill(go);
            foreach (var m in mats) Kill(m);
        }

        public static bool IsPrivate(Material m) => m.name.StartsWith("tripo ") || m.name.StartsWith(ItemMounts.OwnPrefix);

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // ---- a coming-soon frame in the bay (kr0 2026-12-07: Bell-E "should show up in the center of the garage and be rotatable")
        /// The coming-soon frame's model on the turntable (null while the Breaker shows).
        public GameObject Frame { get; private set; }
        public string FrameId { get; private set; }
        /// True when the frame model is the paid pack's, false for the stand-in.
        public bool FrameFromPack { get; private set; }

        /// Puts a coming-soon frame's model on the turntable in the Breaker's place (scaled to the Breaker's height, feet on the pad), or with
        /// null takes it away and shows the Breaker again. The turntable's drag turns it like the Breaker. It never touches the loadout.
        public void ShowFrame(string id)
        {
            if (id == FrameId && (id == null || Frame != null)) return;
            if (Frame != null) { Kill(Frame); Frame = null; }
            FrameId = id;
            if (id == null) { if (Mech != null) Mech.gameObject.SetActive(true); return; }
            float h = BreakerShownHeight();
            if (Mech != null) Mech.gameObject.SetActive(false);
            var m = Ui.GarageFramePreview.Build(id, out bool pack); FrameFromPack = pack;
            m.transform.SetParent(Turntable, false); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            var b = Ui.GarageFramePreview.Bounds(m);
            float s = h / Mathf.Max(0.1f, b.size.y);
            m.transform.localScale = m.transform.localScale * s;
            b = Ui.GarageFramePreview.Bounds(m);
            var off = Turntable.InverseTransformVector(new Vector3(Turntable.position.x - b.center.x, 0f, Turntable.position.z - b.center.z));
            m.transform.localPosition = new Vector3(off.x, PadLift + (Turntable.position.y - b.min.y) / Mathf.Max(1e-4f, Turntable.lossyScale.y), off.z);   // centred, feet on the pad
            Frame = m;
        }

        /// The Breaker's height as the bay shows it (its renderers' bounds), or its build height when none is built.
        float BreakerShownHeight()
        {
            if (Mech != null) { bool was = Mech.gameObject.activeSelf; Mech.gameObject.SetActive(true); var b = Ui.GarageFramePreview.Bounds(Mech.gameObject); Mech.gameObject.SetActive(was); if (b.size.y > 0.5f) return b.size.y; }
            return 4.05f * ActorViews.MechScale;
        }

        void OnDestroy()
        {
            if (Frame != null) Kill(Frame);
            foreach (var b in built.Values) if (b != null) Dispose(b.gameObject);
            foreach (var l in ownMats.Values) foreach (var m in l) if (m != null) Kill(m);
            built.Clear(); recent.Clear(); ownMats.Clear();
        }

        // Where each slot sits on the mech, in rig units before the mech's scale (light gun on the rig's left arm, heavy on its right).
        public static Vector3 SlotPoint(Slot s)
        {
            switch (s)
            {
                case Slot.ArmR: return new Vector3(-1.2f, 2.0f, 1.0f);
                case Slot.ArmL: return new Vector3(1.2f, 2.0f, 1.0f);
                case Slot.Shoulder: return new Vector3(-0.9f, 3.6f, 0f);
                case Slot.Legs: return new Vector3(0f, 0.9f, 0.2f);
                case Slot.Reactor: return new Vector3(0f, 2.8f, -1.0f);
                default: return new Vector3(0f, 2.6f, 0.7f);      // Core: mid chest
            }
        }

        public const float NudgeShare = 0.35f, NudgeRate = 3f;
        /// Round 3: the Breaker's soles reach 0.44 m below its origin and the turntable's top is at 0.19 m, so the frame stands this much
        /// higher in the bay (its feet sat inside the pad and read as floating).
        public const float PadLift = 0.6f;

        Light lamp; float joltAt = -99f, joltAmp;

        /// Where a slot sits in the world now (the turntable's turn included): sparks and the glint of a fit land here.
        public Vector3 SlotWorld(Slot s) => Turntable != null ? Turntable.TransformPoint(SlotPoint(s) * ActorViews.MechScale) : transform.position;
        /// The reactor's vent on the mech's back: GarageFx puffs steam from it now and then.
        public Vector3 VentWorld => Turntable != null ? Turntable.TransformPoint((SlotPoint(Slot.Reactor) + new Vector3(0f, 0.6f, -0.6f)) * ActorViews.MechScale) : transform.position;
        // ---- the turntable (garage rework, kr0 2026-11-20: "turnstile hero by dragging, recenter on item selection or change")

        /// The idle sway's reach and speed, the drag's degrees per canvas pixel, how fast a recenter eases, and how long after a drag the
        /// sway waits before it comes back.
        public const float BaseYaw = 160f, SwayDeg = 0f,   // kr0 2026-11-23 (17921464): no idle sway by default; the player turns the frame by dragging
             SwaySpeed = 0.35f, DragDegPerPx = 0.4f, RecenterRate = 6f, SwayRest = 3f, SwayBack = 1.5f;
        float dragYaw, targetYaw, lastDrag = -99f; bool dragging;
        public float DragYaw => dragYaw;
        public bool Dragging => dragging;
        /// A drag on the bay turns the frame (degrees; positive turns it to the lens's left). The sway holds still while the player turns it.
        public void Drag(float deg) { dragging = true; dragYaw += deg; targetYaw = dragYaw; lastDrag = Time.unscaledTime; }
        public void EndDrag() { dragging = false; lastDrag = Time.unscaledTime; }
        /// Turns the frame back to face the lens with the focused slot toward it (a pick or a slot change).
        public void Recenter() { dragging = false; targetYaw = RecenterYaw(FocusSlot); dragYaw = Mathf.Repeat(dragYaw - targetYaw + 180f, 360f) - 180f + targetYaw; }
        /// The yaw (on top of BaseYaw) that turns a slot toward the lens: the gun arm and the heavy arm a quarter turn each way.
        public static float RecenterYaw(Slot s) => s == Slot.ArmR ? -22f : s == Slot.ArmL ? 22f : 0f;
        /// How much of the idle sway shows: none while dragging and for SwayRest after, then back over SwayBack.
        public static float SwayWeight(float sinceDrag, bool dragging) => dragging ? 0f : Mathf.Clamp01((sinceDrag - SwayRest) / SwayBack);
        /// The turntable's yaw now: the base, the player's turn (eased to its target), and the idle sway when nobody is turning it.
        public float TurnYaw(float t) => BaseYaw + dragYaw + SwayWeight(t - lastDrag, dragging) * Mathf.Sin(t * SwaySpeed) * SwayDeg;

        /// Feedback 4d4d1b25: picking items must not make the mech grow or shrink in the frame. The camera's slot nudge keeps its sideways drift but never
        /// moves the view up or down (the height change the player saw), so the mech stands at one height and size whichever slot or item is picked.
        public static Vector3 LevelNudge(Vector3 n) => new Vector3(n.x, 0f, n.z);

        /// A part clamped on: the frame drops on its slings and settles (GarageMotion.Jolt, scaled 0..1). Reduced effects: nothing.
        public void Jolt(float amp) { joltAt = Time.unscaledTime; joltAmp = Mathf.Clamp01(amp); }

        void Update()
        {
            if (Turntable == null) return;
            float t = Time.unscaledTime; bool reduced = Feel.FeelSettings.Reduced;
            if (Mech != null) Mech.transform.localPosition = Vector3.up * (PadLift + Feel.GarageMotion.Idle(t, reduced) + Feel.GarageMotion.Jolt(t - joltAt, reduced) * joltAmp);
            if (lamp != null) lamp.intensity = 2.2f * Feel.GarageMotion.Lamp(t, reduced) + (t - joltAt < 0.25f ? 3f * (1f - (t - joltAt) / 0.25f) : 0f);
            if (!dragging) dragYaw = Mathf.Lerp(dragYaw, targetYaw, 1f - Mathf.Exp(-RecenterRate * Time.unscaledDeltaTime));
            var centre = new Vector3(0f, 2.4f, 0f);
            var want = LevelNudge(Turntable.TransformVector((SlotPoint(FocusSlot) - centre) * ActorViews.MechScale) * NudgeShare);
            CamNudge = Vector3.Lerp(CamNudge, want, 1f - Mathf.Exp(-NudgeRate * Time.unscaledDeltaTime));
        }
    }
}
