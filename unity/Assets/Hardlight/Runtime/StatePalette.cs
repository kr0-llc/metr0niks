using UnityEngine;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    /// Which State unit a graded Tripo material belongs to (the family grade picks its colours from this). Generic is what a showroom
    /// or an unnamed material gets: the walker's colours, and the old caller-set keep of 0.22.
    public enum StateRole { Generic, Walker, WalkerLeg, Drone, Tick, TickLeg }

    /// One role's two colour blocks and its trim (tech-artist slice K, art/bible.md State palette: "red, gun metal, white, grey, sodium orange, etc."):
    /// the red block (body) and the gunmetal block (accent) are a dark and a light each; the shader's three-step ramp lerps between them.
    public struct StateBlock
    {
        public Color RedDark, RedLight, MetalDark, MetalLight;
        public float Keep, KeepLo;        // how much of the bake's own red survives (HlInkLit _GradeKeep, _GradeKeepLo)
        public float Bone;                // how much of the bake's bright warm neutral becomes the bone stencil (0 off)
        public bool Hazard;               // the bake's yellow becomes matte hazard
        public Color RedMid => Color.Lerp(RedDark, RedLight, 0.5f);
        public Color MetalMid => Color.Lerp(MetalDark, MetalLight, 0.5f);
    }

    /// The State colour family: a per-unit role-red table, gunmetal, bone stencil, matte hazard and sodium orange lamps. View data only (no rule).
    /// Every red is hue 350 to 12 degrees (never within 25 of the crew's pink, never cyan); orange and hazard are off the red axis.
    public static class StatePalette
    {
        public static readonly Color Bone = Pal.Hex("e8dcc4");             // number plates and stencils: the paper cream of the canon base sheets
        public static readonly Color BoneDark = Pal.Hex("7e7666");         // the shaded step of a bone plate
        public static readonly Color HazardLight = Pal.Hex("ffc21a");      // matte, never glowing (so it is not Elite gold)
        public static readonly Color HazardDark = Pal.Hex("6e5008");
        public static readonly Color Ink = Pal.Hex("15121c");
        public static readonly Color Gunmetal = Pal.Hex("3a3d4d");         // mid
        public static readonly Color GunmetalLight = Pal.Hex("5c6074");
        public static readonly Color GunmetalDark = Pal.Hex("22232e");
        public static readonly Color Grey = Pal.Hex("8a8f9c");             // cool grey for rings and panels
        public static readonly Color SodiumAmber = Pal.Hex("ff9a2a");      // idle lens, lamps, hazard lights (off the pink/cyan axis, never a unit's red)
        public static readonly Color EliteWhiteGold = Pal.Hex("f2e4b4");   // the Elite's trim in the family: the gilt turned white-gold

        /// Lens glow gain (HDR) on the bake's lamps; the idle amber and the hunting red share it.
        public const float LampGlow = 1.5f;

        public static StateBlock Of(StateRole role)
        {
            switch (role)
            {
                case StateRole.WalkerLeg:   // gunmetal legs, red only on the kneecaps and panels
                    return new StateBlock { RedDark = Pal.Hex("3a0f14"), RedLight = Pal.Hex("b83a38"), MetalDark = Pal.Hex("343848"), MetalLight = Pal.Hex("a0a7bd"), Keep = 0f, KeepLo = 0.78f, Bone = 0.5f, Hazard = true };
                case StateRole.Drone:       // slate and white, red face plate, hazard on the rotor rings
                    return new StateBlock { RedDark = Pal.Hex("3a1016"), RedLight = Pal.Hex("d6382e"), MetalDark = Pal.Hex("384056"), MetalLight = Pal.Hex("b4bdd2"), Keep = 0f, KeepLo = 0.78f, Bone = 1f, Hazard = true };
                case StateRole.Tick:        // the red ball, gunmetal belly, bone plates, hazard belt
                    return new StateBlock { RedDark = Pal.Hex("4a1218"), RedLight = Pal.Hex("d84a40"), MetalDark = Pal.Hex("1c1e27"), MetalLight = Pal.Hex("3e4456"), Keep = 0.25f, KeepLo = 0.3f, Bone = 1f, Hazard = true };
                case StateRole.TickLeg:     // grey legs
                    return new StateBlock { RedDark = Pal.Hex("4a1218"), RedLight = Pal.Hex("c43c38"), MetalDark = Pal.Hex("2e323f"), MetalLight = Pal.Hex("8a90a6"), Keep = 0f, KeepLo = 0.78f, Bone = 0f, Hazard = false };
                default:                    // Walker and Generic: red hull plates (brick) over gunmetal, white stencil, hazard shins
                    return new StateBlock { RedDark = Pal.Hex("3a0f14"), RedLight = Pal.Hex("c8473f"), MetalDark = Pal.Hex("3a3e50"), MetalLight = Pal.Hex("9aa1b8"), Keep = 0f, KeepLo = 0.78f, Bone = 1f, Hazard = true };
            }
        }

        /// The keep the unit had before the family (EnemyView.Tripo's 0.08 / 0.05 overrides, GradeGov's 0.22): the old fleets restore it on a regrade.
        public static float LegacyKeep(StateRole role)
        {
            switch (role) { case StateRole.Walker: return 0.08f; case StateRole.WalkerLeg: return 0.05f; default: return 0.22f; }
        }

        /// The sensor lens: sodium amber while the unit hunts or recovers, the tell red while it commits (Tell, Charge, Jump, Slam, Roar, Grab, Throw).
        public static bool LensIsRed(Hardlight.Sim.EState s)
        {
            return s != Hardlight.Sim.EState.Hunt && s != Hardlight.Sim.EState.Recover && s != Hardlight.Sim.EState.Block;
        }
        public static Color LensColour(bool red) => red ? Pal.GovGlow : SodiumAmber;
    }
}
