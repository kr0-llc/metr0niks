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
        public float RedLo, RedHi;        // the bake's redness (r - max(g, b), linear) where the red block starts and is full: lower = more red (HlInkLit _GradeSplitAt.xy in the family)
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
        /// The lens ball's HDR gain: amber at 2.2 bloomed to pale yellow in the captures (2026-11-16), so it sits lower; the red lower still.
        /// The hunting lens plate's base: a dark red under the laser-line red emission, so bloom keeps it State red (a bright base went salmon-pink).
        /// The idle lens plate's base: a deep orange under the sodium emission and emission (sodium ff9a2a itself bloomed to hazard yellow, hue 40 to 45 in the captures; this lands near sodium orange).
        public static readonly Color LensAmberBase = new Color(0.62f, 0.2f, 0.02f);
        public static readonly Color LensRedBase = new Color(0.5f, 0.03f, 0.06f);
        public const float LensGlowAmber = 1.6f, LensGlowRed = 0.8f;   // red at 1.5 bloomed to crew pink (capture lens-front-tell-day); 0.8 stays State red (RosterLook.LineGlow)

        public static StateBlock Of(StateRole role)
        {
            switch (role)
            {
                case StateRole.WalkerLeg:   // gunmetal legs, red only on the kneecaps and panels
                    return new StateBlock { RedDark = Pal.Hex("3a0f14"), RedLight = Pal.Hex("b83a38"), MetalDark = Pal.Hex("5a6074"), MetalLight = Pal.Hex("a4abc0"), Keep = 0f, KeepLo = 0.78f, Bone = 0.5f, Hazard = true, RedLo = 0.2f, RedHi = 0.4f };
                case StateRole.Drone:       // slate and white, red face plate, hazard on the rotor rings
                    return new StateBlock { RedDark = Pal.Hex("3a1016"), RedLight = Pal.Hex("d6382e"), MetalDark = Pal.Hex("4c5468"), MetalLight = Pal.Hex("c0c8da"), Keep = 0f, KeepLo = 0.78f, Bone = 1f, Hazard = true, RedLo = 0.24f, RedHi = 0.44f };
                case StateRole.Tick:        // the red ball, gunmetal belly, bone plates, hazard belt
                    return new StateBlock { RedDark = Pal.Hex("4a1218"), RedLight = Pal.Hex("d84a40"), MetalDark = Pal.Hex("1c1e27"), MetalLight = Pal.Hex("3e4456"), Keep = 0.25f, KeepLo = 0.3f, Bone = 1f, Hazard = true, RedLo = 0.04f, RedHi = 0.14f };
                case StateRole.TickLeg:     // grey legs
                    return new StateBlock { RedDark = Pal.Hex("4a1218"), RedLight = Pal.Hex("c43c38"), MetalDark = Pal.Hex("3e4252"), MetalLight = Pal.Hex("9aa1b6"), Keep = 0f, KeepLo = 0.78f, Bone = 0f, Hazard = false, RedLo = 0.2f, RedHi = 0.42f };
                default:                    // Walker and Generic: red hull plates (brick) over gunmetal, white stencil, hazard shins
                    return new StateBlock { RedDark = Pal.Hex("3a0f14"), RedLight = Pal.Hex("c8473f"), MetalDark = Pal.Hex("565b70"), MetalLight = Pal.Hex("aab1c6"), Keep = 0f, KeepLo = 0.78f, Bone = 1f, Hazard = true, RedLo = 0.2f, RedHi = 0.4f };
            }
        }

        /// The keep the unit had before the family (EnemyView.Tripo's 0.08 / 0.05 overrides, GradeGov's 0.22): the old fleets restore it on a regrade.
        public static float LegacyKeep(StateRole role)
        {
            switch (role) { case StateRole.Walker: return 0.08f; case StateRole.WalkerLeg: return 0.05f; default: return 0.22f; }
        }

        /// The sensor lens: sodium amber while the unit hunts or recovers, the tell red while it commits (Tell, Charge, Jump, Slam, Roar, Grab, Throw).
        /// The states that turn the lens red: the unit has committed to an attack. An explicit list (review #6): a new EState stays amber until it is
        /// classified here or in LensAmberStates, and HardlightStateSkinTests fails until every state is in exactly one of the two.
        public static readonly Hardlight.Sim.EState[] LensRedStates =
        {
            Hardlight.Sim.EState.Tell, Hardlight.Sim.EState.Charge, Hardlight.Sim.EState.Jump, Hardlight.Sim.EState.Slam,
            Hardlight.Sim.EState.Roar, Hardlight.Sim.EState.Grab, Hardlight.Sim.EState.Throw, Hardlight.Sim.EState.Smash,   // Smash: GDD-D119, a committed attack
            Hardlight.Sim.EState.Spear, Hardlight.Sim.EState.Lock, Hardlight.Sim.EState.Surge,   // the Riot Captain's tells (GDD-D142)
            Hardlight.Sim.EState.Sprint, Hardlight.Sim.EState.Stomp, Hardlight.Sim.EState.Hurl,  // the walker's sprint and stomp (GDD-D146), the rubble hurl (GDD-D147): a stagger cancels each, as a tell
        };
        /// The states that keep it amber: hunting, recovering, holding a guard.
        public static readonly Hardlight.Sim.EState[] LensAmberStates = { Hardlight.Sim.EState.Hunt, Hardlight.Sim.EState.Recover, Hardlight.Sim.EState.Block };

        public static bool LensIsRed(Hardlight.Sim.EState s)
        {
            for (int i = 0; i < LensRedStates.Length; i++) if (LensRedStates[i] == s) return true;
            return false;
        }

        /// The lens colours as the game camera shows them after bloom and the ink grade (measured on lens-front-day.png and lens-front-tell-day.png,
        /// 2026-11-16, at the walker's lens): amber hue 34 to 35, red hue 353. A test pins these against crew pink and hazard yellow.
        public static readonly Color LensAmberSeen = new Color32(254, 179, 78, 255), LensRedSeen = new Color32(254, 83, 101, 255);
        /// The shader's red-block mask (HlInkLit, family branch), on a linear bake colour: redness between lo and hi, less the hazard yellow.
        public static float RedMask(Color lin, float lo, float hi)
        {
            float yel = Smooth(0.22f, 0.38f, Mathf.Min(lin.r, lin.g) - lin.b);
            return Smooth(lo, hi, lin.r - Mathf.Max(lin.g, lin.b)) * (1f - yel);
        }
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// The share of a bake's non-black texels (linear) that take the red block for a role: the test proxy for "how red the unit reads".
        public static float RedShare(Color[] linTexels, StateRole role)
        {
            var b = Of(role); float sum = 0f; int n = 0;
            foreach (var c in linTexels)
            {
                if (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f <= 0.02f) continue;
                sum += RedMask(c, b.RedLo, b.RedHi); n++;
            }
            return n == 0 ? 0f : sum / n;
        }

        /// The lit floor on gunmetal (HlInkLit family branch): a metal pixel never goes darker than this share of its lit colour, so shadow and hatch keep it grey, not ink.
        public const float MetalFloor = 0.5f;

        public static Color LensColour(bool red) => red ? Pal.GovGlow : SodiumAmber;
    }
}
