using UnityEngine;

namespace Hardlight.Units
{
    /// The handles of a built unit model: references only. No Update, no colliders, no physics; views drive
    /// these transforms (legs swing about X at the hip, TorsoYaw turns, Body tilts, Props spin about Y) and flash
    /// Renderers with a MaterialPropertyBlock (_Flash on InkLit), never with per-unit material copies. The flash
    /// colour is already set per side on the shared materials (gov red-white, crew pink); clear the block
    /// (SetPropertyBlock(null)) when the flash ends so the renderers return to the SRP Batcher.
    /// Scale: every model is authored at an 8 m crew mech. Scale all units by one shared factor
    /// (sim mech metres / 8), never each unit to its own height, or the size ratios between units are lost.
    public class UnitRig : MonoBehaviour
    {
        public UnitId Id;
        public UnitVariant Variant;
        public bool Provisional;

        /// Feet on the ground with +Z forward (the drone: its hover centre).
        public Transform Root;
        public Transform Hips, Body, TorsoYaw, TorsoPitch, Eye, Turret, Tell, Mark;

        /// Legs in the order the JSON lists them (walker: FL, FR, RL, RR). GaitA and GaitB are the diagonal
        /// pairs, so a two-leg gait can drive four legs.
        public Transform[] Legs = new Transform[0];
        public Transform[] GaitA = new Transform[0];
        public Transform[] GaitB = new Transform[0];
        public Transform[] Muzzles = new Transform[0];
        public Transform[] Rotors = new Transform[0];
        /// Drone propellers: spin these about their local Y (the Rotors are the tipped rings that hold them).
        public Transform[] Props = new Transform[0];

        public Renderer[] Renderers = new Renderer[0];
        public Renderer[] TrimRenderers = new Renderer[0];

        /// Native height in metres from the mesh bounds, at the 8 m mech scale.
        public float HeightMetres;
        /// Native bounds in Root space.
        public Bounds LocalBounds;
    }
}
