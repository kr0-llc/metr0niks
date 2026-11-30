using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime
{
    // The followed mech never fills the screen from inside (Foundry op 2 playthrough bug 1, 2026-11-21: against a wall the chase lens
    // pulled in to LensMin, 0.6 m from a pivot only 1 to 3 m over the head, and the screen was the mech's shoulder or torso). When the
    // lens comes within HidePad (1 m) of the mech's drawn body (the union of its mesh bounds, guns and plates included) the mech's meshes switch
    // to shadows only, so its shadow and the street stay and the wall fight reads; it shows again once the lens is ShowPad clear
    // (hysteresis: a lens easing along a wall does not flicker). View only: the sim and the aim never see it.
    public sealed class MechLensHide
    {
        public const float HidePad = 1f, ShowPad = 1.6f;   // 1 m: the near plane (0.5) and a little; a lens 2 to 3 m over the head is a normal close chase and keeps the mech
        public static bool On = true;
        public const float FarSkip = 20f;   // A/B switch for a look check (eval); off draws the mech whatever the lens does, as before

        /// The rule (EditMode tested): hide while the lens is within HidePad of the body; once hidden, stay hidden until ShowPad clear.
        public static bool Want(Vector3 lens, Bounds body, bool hidden)
        {
            float pad = hidden ? ShowPad : HidePad;
            body.Expand(2f * pad);
            return body.Contains(lens);
        }

        readonly List<Renderer> scan = new List<Renderer>(64);
        readonly Dictionary<Renderer, ShadowCastingMode> was = new Dictionary<Renderer, ShadowCastingMode>(64);
        Transform target;
        public bool Hidden { get; private set; }

        /// Call once a frame after the chase camera has moved. root: the followed mech (null shows everything again).
        public void Tick(Transform root, Vector3 lens, bool allowed)
        {
            if (root != target) { Restore(); target = root; }
            if (root == null) return;
            // slice5-webperf: a lens FarSkip metres from the mech's root cannot be near its body (a mech is at most about 9 m tall): skip the renderer scan
            if (!Hidden && (lens - root.position).sqrMagnitude > FarSkip * FarSkip) return;
            scan.Clear();
            root.GetComponentsInChildren(false, scan);
            bool any = false; var body = new Bounds();
            for (int i = 0; i < scan.Count; i++)
            {
                var r = scan[i];
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || !r.enabled) continue;
                if (!any) { body = r.bounds; any = true; } else body.Encapsulate(r.bounds);
            }
            bool want = On && allowed && any && Want(lens, body, Hidden);
            if (!want) { Restore(); return; }
            Hidden = true;
            for (int i = 0; i < scan.Count; i++)   // every frame, so a part mounted while hidden hides too
            {
                var r = scan[i];
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || was.ContainsKey(r)) continue;
                was[r] = r.shadowCastingMode;
                if (r.shadowCastingMode == ShadowCastingMode.Off) r.forceRenderingOff = true;   // a part with no shadow just goes
                else r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        public void Restore()
        {
            if (was.Count > 0)
                foreach (var kv in was) if (kv.Key != null) { kv.Key.shadowCastingMode = kv.Value; kv.Key.forceRenderingOff = false; }
            was.Clear(); Hidden = false;
        }
    }
}
