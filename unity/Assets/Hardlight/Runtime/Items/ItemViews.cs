using Hardlight.InkKit;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Pack A on the mech (plan A2, item 3: a part ships with a silhouette and a colour signature). Primitives parented to the
    // Breaker's own pivots, so they move with the rig. Plain views: they read the loadout once and never touch a rule.
    //   rail rifle     a long barrel between two cyan rails, three coils, a cyan tip (replaces the minigun's barrel cluster)
    //   plasma cutter  a fat grey housing, two fuel tanks, an orange nozzle that glows (also replaces the cluster)
    //   mag-winch      a cable drum on the heavy arm and a hook arm with a claw
    //   siege mortar   twin tubes tilted back over the shoulders, orange caps, a base plate
    //   flash-vent     a finned cyan manifold between the shoulders
    //   Nanite core    a green glowing core in the chest, in a dark ring
    //   Reactor Mk2    two orange glowing stacks on the back
    public static class ItemViews
    {
        public static void Mount(Breaker b, Loadout l)
        {
            if (b == null || l == null) return;
            var body = b.TorsoPitch != null ? b.TorsoPitch.Find("Body") : null;
            var foreL = b.ArmL != null ? b.ArmL.Find("ForearmL") : null;
            var foreR = b.ArmR != null ? b.ArmR.Find("ForearmR") : null;
            var dark = PInk.Mat(PInk.Hex("3b3d52"), PInk.Pink); var grey = PInk.Mat(PInk.MechGrey, PInk.Pink); var cream = PInk.Mat(PInk.Cream, PInk.Pink);
            var cyanG = PInk.Glow(PInk.Cyan, 2.6f, PInk.Cyan); var orangeG = PInk.Glow(PInk.Orange, 2.6f, PInk.Orange);
            var greenG = PInk.Glow(PInk.Hex("5dff8a"), 2.6f, PInk.Hex("5dff8a"));
            foreach (var id in l.Fitted)
            {
                switch (id)
                {
                    case "rail": if (foreL != null) Rail(b, foreL, dark, grey, cream, cyanG); break;
                    case "plasma": if (foreL != null) Plasma(b, foreL, dark, grey, orangeG); break;
                    case "winch": if (foreR != null) Winch(foreR, dark, grey, cyanG); break;
                    case "mortar": if (body != null) Mortar(body, dark, grey, orangeG); break;
                    case "vent": if (body != null) Vent(body, dark, cyanG); break;
                    case "nanite": if (body != null) Nanite(body, dark, greenG); break;
                    case "mk2": if (body != null) Reactor(body, dark, orangeG); break;
                }
            }
        }

        // The minigun's six barrels and its two collars are the Breaker's own children: switch them off, the new gun takes the place.
        static void HideBarrels(Breaker b) { if (b.Barrels != null) foreach (Transform t in b.Barrels) t.gameObject.SetActive(false); }

        static void Rail(Breaker b, Transform fore, Material dark, Material grey, Material cream, Material cyan)
        {
            HideBarrels(b);
            PInk.Cyl(fore, new Vector3(0, 0, 2.0f), 0.2f, 2.8f, dark, new Vector3(90, 0, 0));                     // the barrel
            foreach (var s in new[] { -1, 1 }) PInk.Box(fore, new Vector3(s * 0.15f, 0, 2.0f), new Vector3(0.05f, 0.06f, 2.8f), cyan);   // the rails
            foreach (float z in new[] { 1.1f, 1.8f, 2.5f }) PInk.Cyl(fore, new Vector3(0, 0, z), 0.46f, 0.12f, grey, new Vector3(90, 0, 0));   // coils
            PInk.Ball(fore, new Vector3(0, 0, 3.45f), Vector3.one * 0.22f, cyan);
            PInk.Box(fore, new Vector3(0, 0.36f, 0.75f), new Vector3(0.3f, 0.1f, 0.9f), cream);
        }

        static void Plasma(Breaker b, Transform fore, Material dark, Material grey, Material orange)
        {
            HideBarrels(b);
            PInk.Cyl(fore, new Vector3(0, 0, 1.45f), 0.72f, 1.0f, grey, new Vector3(90, 0, 0));                  // the housing
            foreach (var s in new[] { -1, 1 }) PInk.Cyl(fore, new Vector3(s * 0.46f, -0.05f, 1.0f), 0.3f, 0.8f, dark, new Vector3(90, 0, 0));   // fuel tanks
            PInk.Cyl(fore, new Vector3(0, 0, 2.0f), 0.52f, 0.22f, orange, new Vector3(90, 0, 0));                // the glowing nozzle ring
            PInk.Ball(fore, new Vector3(0, 0, 2.18f), Vector3.one * 0.34f, orange);
        }

        static void Winch(Transform fore, Material dark, Material grey, Material cyan)
        {
            PInk.Cyl(fore, new Vector3(0, 0.52f, 0.35f), 0.8f, 1.0f, grey, new Vector3(0, 0, 90));                // the drum
            PInk.Cyl(fore, new Vector3(0, 0.52f, 0.35f), 0.86f, 0.14f, cyan, new Vector3(0, 0, 90));             // a lit band round it
            PInk.Box(fore, new Vector3(0, 0.1f, 1.35f), new Vector3(0.16f, 0.16f, 0.8f), dark);                   // the hook arm
            PInk.ConeObj(fore, new Vector3(0, 0.1f, 1.9f), new Vector3(0.3f, 0.55f, 0.3f), grey, new Vector3(90, 0, 0));   // the claw
        }

        static void Mortar(Transform body, Material dark, Material grey, Material orange)
        {
            PInk.Box(body, new Vector3(0, 0.9f, -0.5f), new Vector3(1.5f, 0.12f, 0.75f), dark);                    // the base plate
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Cyl(body, new Vector3(s * 0.5f, 1.35f, -0.5f), 0.42f, 1.15f, grey, new Vector3(-14, 0, 0));    // a tube, tilted forward over the shoulder
                PInk.Cyl(body, new Vector3(s * 0.5f, 1.88f, -0.62f), 0.5f, 0.1f, dark, new Vector3(-14, 0, 0));     // its rim
                PInk.Ball(body, new Vector3(s * 0.5f, 1.86f, -0.62f), Vector3.one * 0.26f, orange);                 // the loaded shell
            }
        }

        static void Vent(Transform body, Material dark, Material cyan)
        {
            PInk.Box(body, new Vector3(0, 0.95f, -0.65f), new Vector3(1.0f, 0.14f, 0.55f), dark);
            for (int i = 0; i < 5; i++) PInk.Box(body, new Vector3(-0.4f + i * 0.2f, 1.22f, -0.65f), new Vector3(0.06f, 0.52f, 0.46f), cyan);   // the fins
            PInk.Ball(body, new Vector3(0, 1.0f, -0.4f), Vector3.one * 0.2f, cyan);
        }

        static void Nanite(Transform body, Material dark, Material green)
        {
            PInk.Cyl(body, new Vector3(0, 0.15f, 0.72f), 0.66f, 0.07f, dark, new Vector3(90, 0, 0));
            PInk.Ball(body, new Vector3(0, 0.15f, 0.76f), Vector3.one * 0.36f, green);
        }

        static void Reactor(Transform body, Material dark, Material orange)
        {
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Cyl(body, new Vector3(s * 0.22f, 0.3f, -1.0f), 0.36f, 0.95f, orange);
                PInk.Cyl(body, new Vector3(s * 0.22f, 0.8f, -1.0f), 0.42f, 0.1f, dark);
            }
        }
    }
}
