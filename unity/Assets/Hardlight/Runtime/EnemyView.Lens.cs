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
        bool LensBlockKind => Kind == EnemyKind.Walker || Kind == EnemyKind.Drone;
        /// The lens is red now (a test reads it). False under the old fleets.
        public bool LensIsRed => lensRed;
        public int LensRendererCount => lensRends.Count;

        void AddLensRenderer(Renderer r)
        {
            if (r == null) return;
            lensAmberMat ??= M(StatePalette.SodiumAmber, true); lensRedMat ??= M(Pal.GovGlow, true);
            lensRends.Add(r); rendsDirty = true;
        }

        // The Tripo walker's and drone's lens: a small glow ball at the front of the hull, in the body's space.
        void BuildLensBall(Transform body, Vector3 at, float size)
        {
            lensBall = PInk.Ball(body, at, Vector3.one * size, M(StatePalette.SodiumAmber, true)).transform;
            AddLensRenderer(lensBall.GetComponent<Renderer>());
            lensBall.gameObject.SetActive(false);
        }

        /// Called once a frame from Render before ApplyBlock: returns the lens bits of the block key (0 off, 1 amber, 2 red).
        int UpdateLens(Enemy e)
        {
            bool fam = Dressing.LookProfile.Fleet >= 2;
            bool red = fam && StatePalette.LensIsRed(e.State);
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
