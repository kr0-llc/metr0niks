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
        public const string OwnPrefix = "own ";   // a private material's name starts with this, so the garage can dispose of it with its mech
        static Material Own(Material shared) => new Material(shared) { name = OwnPrefix + shared.name };   // a private copy, so one mech's glow does not drive another's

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

        public const string WinchDrumName = "WinchDrum";

        /// The winch's drum pivot on a mech, or null when it carries no winch. A hierarchy search: call it once per rig and keep the answer.
        public static Transform WinchDrum(Breaker b)
        {
            if (b == null) return null;
            foreach (var t in b.GetComponentsInChildren<Transform>(true)) if (t.name == WinchDrumName) return t;
            return null;
        }

        public static void Winch(Breaker b, Transform fore, Material dark, Material grey, Material cyan)
        {
            HideLance(b);
            // the drum turns on its own pivot (axis along the forearm's X): ItemFx winds it a notch a reel pulse (GDD-D168), so its bolts show the turn
            var drum = PInk.Pivot(fore, WinchDrumName, new Vector3(0, 0.62f, 0.5f));
            PInk.Cyl(drum, Vector3.zero, 0.8f, 1.0f, grey, new Vector3(0, 0, 90));                                // the drum
            PInk.Cyl(drum, Vector3.zero, 0.86f, 0.14f, cyan, new Vector3(0, 0, 90));                             // a lit band round it
            for (int i = 0; i < 4; i++)
            {   // four dark bolts on each cheek, a quarter turn apart
                float a = i * Mathf.PI * 0.5f; var at = new Vector3(0, Mathf.Cos(a) * 0.27f, Mathf.Sin(a) * 0.27f);
                foreach (float x in new[] { -0.51f, 0.51f }) PInk.Box(drum, at + new Vector3(x, 0, 0), new Vector3(0.05f, 0.12f, 0.12f), dark);
            }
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

        // ---- plain mounts (garage rework, commit 1): every other non-starter part gets a still silhouette, so a fit reads on the mech.
        // No moving parts; ASSET-043 cards and later meshes may replace them.

        // shotgun: a short, fat double barrel with a pump grip, in place of the minigun's barrels
        public static void Shotgun(Breaker b, Transform fore, Material dark, Material grey, Material pink)
        {
            var bore = PInk.Mat(PInk.Ink0, PInk.Pink);
            if (b.Barrels != null) foreach (Transform t in b.Barrels) t.gameObject.SetActive(false);
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Cyl(fore, new Vector3(s * 0.2f, 0.05f, 1.45f), 0.38f, 1.3f, dark, new Vector3(90, 0, 0)).name = ShotgunBarrel;
                // N8 (verifier pass 2: the gun read as a pink box): a thin pink ring at each muzzle with a dark bore in front, so the two
                // barrels read from the front; the old glowing plate covered both muzzles
                PInk.Cyl(fore, new Vector3(s * 0.2f, 0.05f, 2.11f), 0.44f, 0.05f, pink, new Vector3(90, 0, 0)).name = ShotgunRing;
                PInk.Cyl(fore, new Vector3(s * 0.2f, 0.05f, 2.13f), 0.24f, 0.06f, bore, new Vector3(90, 0, 0)).name = ShotgunBore;
            }
            PInk.Box(fore, new Vector3(0, -0.24f, 1.15f), new Vector3(0.56f, 0.2f, 0.62f), grey);              // the pump
        }
        public const string ShotgunBarrel = "shotgun barrel", ShotgunRing = "shotgun muzzle ring", ShotgunBore = "shotgun bore";

        // bunker-buster: a fat shell tube with a hazard band, in place of the lance
        public static void Buster(Breaker b, Transform fore, Material dark, Material grey, Material cream)
        {
            HideLance(b);
            PInk.Cyl(fore, new Vector3(0, 0, 1.6f), 1.0f, 1.7f, grey, new Vector3(90, 0, 0));
            PInk.Cyl(fore, new Vector3(0, 0, 1.25f), 1.06f, 0.18f, cream, new Vector3(90, 0, 0));          // the band
            PInk.Cyl(fore, new Vector3(0, 0, 2.48f), 1.12f, 0.16f, dark, new Vector3(90, 0, 0));           // the muzzle rim
            PInk.Cyl(fore, new Vector3(0, 0, 2.5f), 0.7f, 0.14f, PInk.Mat(PInk.Ink0, PInk.Pink), new Vector3(90, 0, 0));   // the bore
        }

        // cryo-vent heatsink: twin coolant canisters with radiator fins over the light-gun shoulder
        public static void Cryo(Transform body, Material dark, Material grey, Material cyan)
        {
            foreach (var z in new[] { -0.25f, 0.2f }) PInk.Cyl(body, new Vector3(-0.95f, 1.12f, z), 0.32f, 0.7f, cyan);
            for (int i = 0; i < 4; i++) PInk.Box(body, new Vector3(-0.95f, 0.95f + i * 0.12f, -0.02f), new Vector3(0.62f, 0.04f, 0.2f), grey);
            PInk.Box(body, new Vector3(-0.95f, 0.78f, -0.02f), new Vector3(0.6f, 0.08f, 0.9f), dark);
        }

        // salvage magnet: a ring coil on a post over the light-gun shoulder, facing forward
        public static void Magnet(Transform body, Material dark, Material grey, Material pink)
        {
            PInk.Cyl(body, new Vector3(-1.0f, 1.1f, -0.1f), 0.22f, 0.5f, dark);
            PInk.Cyl(body, new Vector3(-1.0f, 1.62f, -0.1f), 1.0f, 0.12f, grey, new Vector3(90, 0, 0));
            PInk.Cyl(body, new Vector3(-1.0f, 1.62f, -0.04f), 0.62f, 0.1f, pink, new Vector3(90, 0, 0));
        }

        // Uplink antenna (GDD Parts list): a clamp plate on the light-gun shoulder, a two-section mast with a collar, a tilted
        // parabolic dish on a yoke with a three-leg feed arm and a cyan feed lamp, and a thin whip beside it. The dish pivot
        // idles in a slow sweep (UplinkDish, views only; still under reduced effects).
        public static void Uplink(Transform body, Material dark, Material grey, Material cyan)
        {
            var root = PInk.Pivot(body, "uplink", new Vector3(-1.0f, 0.95f, -0.1f));
            PInk.Box(root, new Vector3(0, 0.02f, 0), new Vector3(0.5f, 0.08f, 0.5f), dark);                   // clamp plate
            PInk.Cyl(root, new Vector3(0, 0.35f, 0), 0.16f, 0.7f, dark);                                      // lower mast
            PInk.Cyl(root, new Vector3(0, 0.72f, 0), 0.24f, 0.1f, grey);                                      // collar
            PInk.Cyl(root, new Vector3(0, 0.98f, 0), 0.1f, 0.5f, grey);                                       // upper mast
            PInk.Cyl(root, new Vector3(0.28f, 0.7f, -0.12f), 0.035f, 1.1f, dark, new Vector3(0, 0, -6));      // whip
            PInk.Ball(root, new Vector3(0.3f, 1.27f, -0.12f), Vector3.one * 0.08f, cyan);                     // whip tip
            var dish = PInk.Pivot(root, "dish", new Vector3(0, 1.28f, 0), new Vector3(-50, 0, 0));
            PInk.Box(dish, new Vector3(0, -0.02f, 0), new Vector3(0.22f, 0.16f, 0.14f), dark);                // yoke
            PInk.Ball(dish, new Vector3(0, 0.02f, 0.1f), new Vector3(1.3f, 1.3f, 0.2f), grey);                // the bowl
            PInk.Cyl(dish, new Vector3(0, 0.02f, 0.2f), 1.32f, 0.04f, dark, new Vector3(90, 0, 0));           // the rim
            foreach (var a in new[] { 0f, 120f, 240f })
            {
                float r = a * Mathf.Deg2Rad;
                PInk.Cyl(dish, new Vector3(Mathf.Sin(r) * 0.2f, Mathf.Cos(r) * 0.2f, 0.4f), 0.035f, 0.55f, dark, new Vector3(90 + Mathf.Cos(r) * 18f, Mathf.Sin(r) * -18f, 0));   // feed legs
            }
            PInk.Ball(dish, new Vector3(0, 0.02f, 0.68f), Vector3.one * 0.14f, cyan);                         // feed lamp
            root.gameObject.AddComponent<UplinkDish>().Dish = dish;
        }

        // strider servo-legs: a lit piston behind each shin and a heel spur
        public static void Strider(Breaker b, Material dark, Material cyan)
        {
            foreach (var name in new[] { "ThighL", "ThighR" })
            {
                var shin = b.Hips != null && b.Hips.Find(name) is Transform th ? th.Find("Shin") : null;
                if (shin == null) continue;
                shin = shin.Find("ItemShin") ?? shin;   // r5/r6: TripoRig's anchor fitted onto the kept shin
                PInk.Cyl(shin, new Vector3(0, -0.36f, -0.36f), 0.14f, 0.8f, cyan);
                PInk.Box(shin, new Vector3(0, -0.8f, -0.42f), new Vector3(0.18f, 0.12f, 0.36f), dark, new Vector3(30, 0, 0));
            }
        }

        // siege treads: a tread block with three road wheels under each foot
        public static void Treads(Breaker b, Material dark, Material grey)
        {
            foreach (var name in new[] { "ThighL", "ThighR" })
            {
                var th = b.Hips != null ? b.Hips.Find(name) : null;
                var foot = th != null && th.Find("Shin") is Transform sh ? (sh.Find("ItemShin/ItemFoot") ?? sh.Find("Foot")) : null;   // r5/r6: the fitted foot
                if (foot == null) continue;
                PInk.Box(foot, new Vector3(0, -0.1f, 0.12f), new Vector3(0.82f, 0.42f, 1.55f), dark);
                foreach (var z in new[] { -0.45f, 0.12f, 0.69f }) PInk.Cyl(foot, new Vector3(0, -0.12f, z), 0.38f, 0.88f, grey, new Vector3(0, 0, 90));
            }
        }

        // composite frame: thin cream lattice plates with a cyan stripe low on the chest
        public static void Composite(Transform body, Material cream, Material cyan)
        {
            foreach (var s in new[] { -1, 1 }) PInk.Box(body, new Vector3(s * 0.32f, -0.42f, 0.74f), new Vector3(0.44f, 0.34f, 0.06f), cream, new Vector3(0, s * -12, 0));
            PInk.Box(body, new Vector3(0, -0.62f, 0.78f), new Vector3(0.9f, 0.05f, 0.06f), cyan);
        }

        // ablative slag-plating: thick slabs over the lower chest and the flanks
        public static void Slag(Transform body, Material dark, Material grey)
        {
            PInk.Box(body, new Vector3(0, -0.45f, 0.78f), new Vector3(1.3f, 0.55f, 0.3f), grey, new Vector3(-8, 0, 0));
            foreach (var s in new[] { -1, 1 }) PInk.Box(body, new Vector3(s * 0.86f, -0.2f, 0.1f), new Vector3(0.3f, 0.9f, 1.1f), dark);
        }

        // Reactor Mk3: three tall pink stacks on the back
        public static void Mk3(Transform body, Material dark, Material pink)
        {
            foreach (var x in new[] { -0.36f, 0f, 0.36f })
            {
                PInk.Cyl(body, new Vector3(x, 0.45f, -1.05f), 0.3f, 1.25f, pink);
                PInk.Cyl(body, new Vector3(x, 1.1f, -1.05f), 0.36f, 0.1f, dark);
            }
        }

        // cold-fusion cell: a cyan core ball in a dark cage on the back
        public static void Fusion(Transform body, Material dark, Material cyan)
        {
            PInk.Ball(body, new Vector3(0, 0.4f, -1.15f), Vector3.one * 0.62f, cyan);
            foreach (var y in new[] { 0.1f, 0.4f, 0.7f }) PInk.Cyl(body, new Vector3(0, y, -1.15f), 0.74f, 0.06f, dark);
        }
    }
}
