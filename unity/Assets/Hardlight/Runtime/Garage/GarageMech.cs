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
                b.transform.localPosition = Vector3.zero;
                TripoRig.Attach(b);                          // the Tripo ink look, F1 flips it with the raid's
                ItemViews.Mount(b, l);                       // after Tripo, so the toggle does not hide the parts
                b.enabled = false;                           // a still pose; the turntable turns it
                sw.Stop(); LastBuildMs = (float)sw.Elapsed.TotalMilliseconds; Builds++;
                built[key] = b;
                var mine = new List<Material>();
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (!pre.Contains(m) && IsPrivate(m)) mine.Add(m);
                ownMats[key] = mine;
            }
            b.gameObject.SetActive(true);
            Mech = b; Key = key;
            recent.Remove(key); recent.Add(key);
            while (recent.Count > MaxCached) Evict(recent[0]);
            OnShown?.Invoke(focus, previewing);
            return true;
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

        void OnDestroy()
        {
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

        void Update()
        {
            if (Turntable == null) return;
            var centre = new Vector3(0f, 2.4f, 0f);
            var want = Turntable.TransformVector((SlotPoint(FocusSlot) - centre) * ActorViews.MechScale) * NudgeShare;
            CamNudge = Vector3.Lerp(CamNudge, want, 1f - Mathf.Exp(-NudgeRate * Time.unscaledDeltaTime));
        }
    }
}
