using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The State sensor lens (tech-artist slice K, StateFleet 2): sodium amber while a unit hunts, the tell red once it commits to an attack
    // (StatePalette.LensIsRed). Two carriers, both with no per-frame allocation and a write only when the state changes:
    //  - a small lens ball on the Tripo walker and drone, and the Bulwark's twin eyes, swap between two cached glow materials;
    //  - the bake's cyan lamps (HlInkLit _SkinLight repaint, set to amber on the shared material) go red through the view's property block,
    //    the same block the flash rides (ApplyBlock), so a shared material still gives every unit its own colour.
    // The red tells themselves (sniper ring and beam, ram lane, Bulwark fan, drone lead markers, throw ring) are other objects and untouched.
    public sealed partial class EnemyView
    {
        static readonly int SkinLightId = Shader.PropertyToID("_SkinLight");
        readonly List<Renderer> lensRends = new List<Renderer>();
        Material lensAmberMat, lensRedMat; bool lensRed, lensShown;
        Transform lensBall;

        /// True when this view's Tripo material carries the lamp repaint (the graded walker and drone): the property block may recolour it.
        bool LensBlockKind => Kind == EnemyKind.Walker || Kind == EnemyKind.Drone || Kind == EnemyKind.Tick;   // the tick's graded bake lamps too (review #5)
        /// The lens is red now (a test reads it). False under the old fleets.
        public bool LensIsRed => lensRed;
        public int LensRendererCount => lensRends.Count;

        internal static Material AmberLensMat() => Hardlight.InkKit.InkVolumeFactory.Lit(StatePalette.LensAmberBase, StatePalette.LensAmberBase * StatePalette.LensGlowAmber, PInk.Orange);

        void AddLensRenderer(Renderer r)
        {
            if (r == null) return;
            lensAmberMat ??= AmberLensMat(); lensRedMat ??= Hardlight.InkKit.InkVolumeFactory.Lit(StatePalette.LensRedBase, RosterLook.LineColour * StatePalette.LensGlowRed, PInk.Orange);   // cached by colour; a lower gain than the trim lights, so amber stays amber under bloom
            lensRends.Add(r); rendsDirty = true;
        }

        // The Tripo walker's and drone's lens: a small glow ball at the front of the hull, in the body's space.
        void BuildLensBall(Transform body, Vector3 at, float size)
        {
            // a flat lens plate, not a ball: the ink pass reads a small sphere's normals as edges and drew it solid black (captures 2026-11-16)
            lensBall = PInk.Box(body, at, new Vector3(size * 1.6f, size, size * 0.25f), AmberLensMat()).transform;
            AddLensRenderer(lensBall.GetComponent<Renderer>());
            lensBall.gameObject.SetActive(false);
        }

        // The lens anchor on the mesh's front face (+Z after the yaw): the frontmost vertex in a small window round (u, v) of the oriented box,
        // nudged out by half the ball, so the lens sits on the surface, never inside the hull or floating off it. Cached per mesh and window.
        static readonly Dictionary<(string, float, float, float), Vector3> frontCache = new Dictionary<(string, float, float, float), Vector3>();   // name, yaw, u, v (review #1)
        public static Vector3 FrontOf(TripoAsset a, float yaw, float u, float v)
        {
            var key = (a.Name, yaw, u, v);
            if (frontCache.TryGetValue(key, out var hit)) return hit;
            var o = TripoKit.Oriented(a, yaw); var rot = Quaternion.Euler(0, yaw, 0);
            float cx = o.min.x + o.size.x * u, cy = o.min.y + o.size.y * v, wx = o.size.x * 0.1f, wy = o.size.y * 0.1f;
            float best = float.NegativeInfinity;
            if (a.Mesh.isReadable)   // a mesh imported without read/write has no vertices on the CPU: the box's front face stands in (review #2)
            foreach (var p0 in a.Mesh.vertices)
            {
                var p = rot * p0;
                if (Mathf.Abs(p.x - cx) <= wx && Mathf.Abs(p.y - cy) <= wy && p.z > best) best = p.z;
            }
            if (float.IsNegativeInfinity(best)) best = o.max.z;
            hit = new Vector3(cx, cy, best);
            frontCache[key] = hit;
            return hit;
        }

        /// The lens's local position under body (TripoKit.Mount's seat and scale), on the front face at (u, v), pushed out by `out` metres.
        public static Vector3 LensAnchor(TripoAsset a, float yaw, float scale, Vector3 seat, float u, float v, float outBy)
        {
            var o = TripoKit.Oriented(a, yaw);
            return scale * (FrontOf(a, yaw, u, v) - TripoKit.Frac(o, seat)) + Vector3.forward * outBy;
        }

        // ---- P3 look (Undercity polish round, DP-16; `look lensnear`): a unit within NearLens metres of the chase lens filled a third of the frame
        // (a drone hovering past the TopDown lens). Its body draws only its shadow there, so the street and the shadow still say where it is; it shows
        // again past NearLensOut (hysteresis). Never the boss (the lens lifts over it, ChaseCamera.LiftOver) and never a tell (Kept).
        public const float NearLens = 8f, NearLensOut = 9.5f;
        readonly Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> nearWas = new Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode>();
        bool nearHid;
        public bool NearLensHidden => nearHid;

        /// The rule (EditMode tested): hide while the body's box comes within NearLens of the lens; once hidden, stay so until NearLensOut clear.
        public static bool NearLensWant(Vector3 lens, Bounds body, bool hidden)
        {
            float pad = hidden ? NearLensOut : NearLens;
            return body.SqrDistance(lens) < pad * pad;
        }

        void NearLensFade()
        {
            bool on = Dressing.LookProfile.LensNear && Kind != EnemyKind.Boss && rends.Count > 0 && LensAt.y > -1e5f;
            float reach = primH + primR + NearLensOut;
            if (on && !nearHid && (transform.position - LensAt).sqrMagnitude > reach * reach) on = false;   // far: no bounds walk
            bool want = false;
            if (on)
            {
                bool any = false; var body = new Bounds();
                foreach (var r in rends) { if (!r || !r.gameObject.activeInHierarchy || Kept(r)) continue; if (!any) { body = r.bounds; any = true; } else body.Encapsulate(r.bounds); }
                want = any && NearLensWant(LensAt, body, nearHid);
            }
            if (want == nearHid) return;
            nearHid = want;
            if (want)
            {
                foreach (var r in rends)
                {
                    if (!r || Kept(r) || nearWas.ContainsKey(r)) continue;
                    nearWas[r] = r.shadowCastingMode;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;   // the shadow stays on the street (a shadowless part casts one while hidden)
                }
            }
            else
            {
                foreach (var kv in nearWas) if (kv.Key) kv.Key.shadowCastingMode = kv.Value;
                nearWas.Clear();
            }
        }

        /// Called once a frame from Render before ApplyBlock: returns the lens bits of the block key (0 off, 1 amber, 2 red).
        int UpdateLens(Enemy e)
        {
            NearLensFade();
            bool fam = Dressing.LookProfile.Fleet >= 2;
            // the tick has no wind-up state: riding a mech is its tell, so its lamps go red while it is latched (review #5; TickView strobes its eye)
            bool red = fam && (StatePalette.LensIsRed(e.State) || (Kind == EnemyKind.Tick && e.Latch >= 0));
            if (fam != lensShown || red != lensRed)
            {
                lensShown = fam; lensRed = red;
                var m = red ? lensRedMat : lensAmberMat;
                if (m != null) foreach (var r in lensRends) if (r) r.sharedMaterial = m;
                if (lensBall != null) lensBall.gameObject.SetActive(fam);
            }
            return !fam ? 0 : red ? 2 : 1;
        }
    }
}
