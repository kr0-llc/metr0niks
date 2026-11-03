using Hardlight.InkKit;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The meshes of Pack A's mounted items, built on the Breaker's own pivots and wired to an ItemRig that animates them.
    // Slot facts (kr0): the light gun (default minigun) is on the rig's ArmL, the heavy (default pile-bunker) on the rig's ArmR; a
    // heavy REPLACES the pile-bunker's lance, a light gun REPLACES the minigun's barrels. The shoulder item sits above the shoulder,
    // the Core in the middle of the chest, the Reactor on the back.
    public static class ItemMounts
    {
        static Material Own(Material shared) => new Material(shared);   // a private copy, so one mech's glow does not drive another's

        // The pile-bunker's lance and tip (the Breaker's own children): off, the new heavy takes the place.
        public static void HideLance(Breaker b) { if (b.Lance != null) foreach (Transform t in b.Lance) if (t.GetComponent<Renderer>() != null) t.gameObject.SetActive(false); }

        // ---- plasma cutter: a heavy-arm cutter with an energy-cell tube and a flame that burns while RMB is held

        public static void Plasma(Breaker b, ItemRig rig, Transform fore, Material dark, Material grey, Material orange)
        {
            HideLance(b);
            PInk.Cyl(fore, new Vector3(0, 0, 1.65f), 0.8f, 1.3f, grey, new Vector3(90, 0, 0));                         // the housing
            foreach (float z in new[] { 1.3f, 1.6f, 1.9f }) PInk.Cyl(fore, new Vector3(0, 0, z), 0.92f, 0.08f, dark, new Vector3(90, 0, 0));   // cooling fins
            PInk.Cyl(fore, new Vector3(0, 0.62f, 1.15f), 0.38f, 0.9f, dark, new Vector3(90, 0, 0));                    // the fuel tank on top
            PInk.Cyl(fore, new Vector3(0, 0, 2.32f), 0.62f, 0.16f, orange, new Vector3(90, 0, 0));                     // the nozzle ring
            // the energy cell: a glass tube on the outer plate with three bands; its fill is the meter
            foreach (float z in new[] { 0f, 0.5f, 1f }) PInk.Cyl(fore, new Vector3(0.55f, 0f, z), 0.36f, 0.07f, dark, new Vector3(90, 0, 0));
            var pivot = PInk.Pivot(fore, "CellFill", new Vector3(0.55f, 0f, 0f));
            rig.CellMat = Own(PInk.Glow(PInk.Orange, 2.6f, PInk.Orange));
            PInk.Cyl(pivot, new Vector3(0, 0, 0.5f), 0.24f, 1f, rig.CellMat, new Vector3(90, 0, 0));
            rig.CellFill = pivot;
            // the flame: a cone out of the nozzle, a white-hot core inside it; ItemRig sizes and flickers them
            rig.FlameMat = Own(PInk.Glow(PInk.Orange, 3.2f, PInk.Orange)); rig.CoreMat = Own(PInk.Glow(Color.white, 3.6f, PInk.Orange));
            rig.Flame = PInk.ConeObj(fore, new Vector3(0, 0, 2.4f), new Vector3(0.5f, 0.01f, 0.5f), rig.FlameMat, new Vector3(90, 0, 0)).transform;
            rig.FlameCore = PInk.ConeObj(fore, new Vector3(0, 0, 2.4f), new Vector3(0.26f, 0.01f, 0.26f), rig.CoreMat, new Vector3(90, 0, 0)).transform;
            rig.Flame.gameObject.SetActive(false);
            foreach (var r in fore.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            rig.FlameCore.gameObject.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.Flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---- mag-winch: a drum on the arm and a hook boom on the lance's slide, so the boom thrusts with the ring's strike

        public static void Winch(Breaker b, Transform fore, Material dark, Material grey, Material cyan)
        {
            HideLance(b);
            PInk.Cyl(fore, new Vector3(0, 0.62f, 0.5f), 0.8f, 1.0f, grey, new Vector3(0, 0, 90));                 // the drum
            PInk.Cyl(fore, new Vector3(0, 0.62f, 0.5f), 0.86f, 0.14f, cyan, new Vector3(0, 0, 90));              // a lit band round it
            PInk.Cyl(fore, new Vector3(0, 0, 1.0f), 0.62f, 0.3f, grey, new Vector3(90, 0, 0));                   // the boom's collar
            var lance = b.Lance != null ? b.Lance : fore;
            PInk.Box(lance, new Vector3(0, 0, 0.7f), new Vector3(0.2f, 0.2f, 1.4f), dark);                        // the boom
            PInk.Cyl(lance, new Vector3(0, 0.12f, 0.7f), 0.06f, 1.4f, cyan, new Vector3(90, 0, 0));             // the lit cable along it
            PInk.ConeObj(lance, new Vector3(0, 0, 1.55f), new Vector3(0.46f, 0.7f, 0.46f), grey, new Vector3(90, 0, 0));   // the claw
        }

        // ---- siege mortar: a turret ring on a post above the shoulder; the twin tubes yaw to the aim, all the way round, clear of the body

        public static void Mortar(Transform body, ItemRig rig, Material dark, Material grey, Material orange, Material cream)
        {
            PInk.Cyl(body, new Vector3(-1.0f, 1.12f, -0.05f), 0.3f, 0.5f, dark);                                   // the post up from the pauldron
            var yaw = PInk.Pivot(body, "TurretYaw", new Vector3(-1.0f, 1.42f, -0.05f));
            PInk.Cyl(yaw, Vector3.zero, 1.05f, 0.14f, dark);                                                       // the ring
            PInk.Cyl(yaw, new Vector3(0, 0.08f, 0), 0.85f, 0.06f, cream);                                          // its pale deck
            PInk.Box(yaw, new Vector3(0, 0.22f, -0.05f), new Vector3(0.72f, 0.24f, 0.5f), grey);                   // the cradle
            var shells = new System.Collections.Generic.List<GameObject>();
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Cyl(yaw, new Vector3(s * 0.22f, 0.62f, 0.2f), 0.36f, 1.05f, grey, new Vector3(55, 0, 0));    // a tube, elevated and pointing forward of the ring
                PInk.Cyl(yaw, new Vector3(s * 0.22f, 0.94f, 0.55f), 0.44f, 0.1f, dark, new Vector3(55, 0, 0));    // its rim
                shells.Add(PInk.Ball(yaw, new Vector3(s * 0.22f, 0.92f, 0.52f), Vector3.one * 0.24f, orange));    // the loaded shell, there while it is ready
            }
            rig.TurretYaw = yaw; rig.Shells = shells.ToArray();
            foreach (var r in yaw.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        // ---- Nanite core: a glass window in the middle of the chest; two small repair hands work an energy field behind it

        public static void Nanite(Transform body, ItemRig rig, Material dark, Material grey, Material cream, Material cyan)
        {
            const float y = -0.34f, z = 0.7f;
            PInk.Box(body, new Vector3(0, y, z), new Vector3(0.92f, 0.54f, 0.14f), dark);                           // the frame
            PInk.Box(body, new Vector3(0, y + 0.285f, z + 0.03f), new Vector3(0.96f, 0.04f, 0.16f), cyan);          // the glass edge, top
            PInk.Box(body, new Vector3(0, y - 0.285f, z + 0.03f), new Vector3(0.96f, 0.04f, 0.16f), cyan);          // and bottom
            foreach (var s in new[] { -1, 1 }) PInk.Box(body, new Vector3(s * 0.48f, y, z + 0.03f), new Vector3(0.04f, 0.58f, 0.16f), cyan);
            PInk.Box(body, new Vector3(0, y, z + 0.07f), new Vector3(0.8f, 0.42f, 0.04f), PInk.Mat(PInk.Hex("10261c"), PInk.Pink));   // the dark well behind the field
            rig.FieldMat = Own(PInk.Glow(PInk.Hex("5dff8a"), 2.2f, PInk.Hex("5dff8a")));
            rig.Field = PInk.Ball(body, new Vector3(0, y, z + 0.14f), new Vector3(0.4f, 0.28f, 0.12f), rig.FieldMat).transform;   // the energy field
            // the hands: a shoulder pivot at each side of the well; upper arm, elbow, forearm, palm and two fingers, reaching toward the field
            var baseP = new Transform[2]; var elbow = new Transform[2]; var palm = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float dir = i == 0 ? 1f : -1f;
                baseP[i] = PInk.Pivot(body, i == 0 ? "RepairHandL" : "RepairHandR", new Vector3(-dir * 0.38f, y - 0.1f, z + 0.12f));
                PInk.Ball(baseP[i], Vector3.zero, Vector3.one * 0.07f, dark);
                PInk.Cyl(baseP[i], new Vector3(dir * 0.08f, 0, 0), 0.045f, 0.16f, cream, new Vector3(0, 0, 90));
                elbow[i] = PInk.Pivot(baseP[i], "Elbow", new Vector3(dir * 0.16f, 0, 0));
                PInk.Ball(elbow[i], Vector3.zero, Vector3.one * 0.055f, grey);
                PInk.Cyl(elbow[i], new Vector3(dir * 0.07f, 0, 0), 0.04f, 0.14f, cream, new Vector3(0, 0, 90));
                palm[i] = PInk.Pivot(elbow[i], "Palm", new Vector3(dir * 0.14f, 0, 0));
                PInk.Box(palm[i], new Vector3(dir * 0.02f, 0, 0), new Vector3(0.05f, 0.06f, 0.04f), grey);
                foreach (float f in new[] { -0.022f, 0.022f }) PInk.Box(palm[i], new Vector3(dir * 0.06f, f, 0), new Vector3(0.05f, 0.018f, 0.025f), cream);
            }
            rig.HandBase = baseP; rig.HandElbow = elbow; rig.HandPalm = palm;
        }
    }
}
