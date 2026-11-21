using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Pack A on the mech (plan A2, item 3: a part ships with a silhouette and a colour signature). Primitives parented to the
    // Breaker's own pivots, so they move with the rig. Plain views: they read the loadout once and never touch a rule.
    //   rail rifle     a long barrel between two cyan rails, three coils, a cyan tip (replaces the minigun's barrel cluster)
    //   plasma cutter  heavy arm (replaces the pile-bunker's lance): housing, fuel tank, energy-cell tube, flame while held (ItemMounts)
    //   mag-winch      heavy arm (replaces the lance): a cable drum and a hook boom that thrusts on the strike (ItemMounts)
    //   siege mortar   a shoulder turret ring on a post, twin tubes that yaw to the aim, clear of the body (ItemMounts)
    //   flash-vent     a finned cyan manifold between the shoulders
    //   Nanite core    a glass window mid-chest with two small repair hands and an energy field (ItemMounts)
    //   Reactor Mk2    two orange glowing stacks on the back
    //   the other ten  plain still silhouettes in ItemMounts (shotgun, buster, cryo, magnet, strider, treads, composite, slag, Mk3, fusion)
    public static class ItemViews
    {
        // Call after TripoRig.Attach so the item meshes are not swept into the rig's "primitives" (the Tripo toggle would switch them off).
        public static void Mount(Breaker b, Loadout l, Raid raid = null, int mechIdx = -1)
        {
            if (b == null || l == null) return;
            // with the r5/r6 Tripo look, TripoRig fits these anchors onto the kept meshes (ItemBody; the forearms move onto the gun and spike axes)
            var body = b.TorsoPitch == null ? null : (b.TorsoPitch.Find("ItemBody") ?? b.TorsoPitch.Find("Body"));
            var shoulder = b.TorsoPitch == null ? null : (b.TorsoPitch.Find("ItemShoulder") ?? body);   // r5/r6: seated on the light-gun pauldron
            var chest = b.TorsoPitch == null ? null : (b.TorsoPitch.Find("ItemChest") ?? body);         // r5/r6: on the torso's front
            var foreL = Deep(b.transform, "ForearmL");
            var foreR = Deep(b.transform, "ForearmR");
            var dark = PInk.Mat(PInk.Hex("3b3d52"), PInk.Pink); var grey = PInk.Mat(PInk.MechGrey, PInk.Pink); var cream = PInk.Mat(PInk.Cream, PInk.Pink);
            var cyanG = PInk.Glow(PInk.Cyan, 2.6f, PInk.Cyan); var orangeG = PInk.Glow(PInk.Orange, 2.6f, PInk.Orange); var pinkG = PInk.Glow(PInk.Pink, 2.4f, PInk.Pink);
            var rig = b.GetComponent<ItemRig>(); if (rig == null) rig = b.gameObject.AddComponent<ItemRig>();
            bool lightArm = false, heavyArm = false;
            foreach (var id in l.Fitted)
            {
                switch (id)
                {
                    case "rail": if (foreL != null) { Rail(b, foreL, dark, grey, cream, cyanG); lightArm = true; } break;
                    case "plasma": if (foreR != null) { ItemMounts.Plasma(b, rig, foreR, dark, grey, orangeG); heavyArm = true; } break;
                    case "winch": if (foreR != null) { ItemMounts.Winch(b, foreR, dark, grey, cyanG); heavyArm = true; } break;
                    case "mortar": if (shoulder != null) ItemMounts.Mortar(shoulder, rig, dark, grey, orangeG, cream); break;
                    case "vent": if (shoulder != null) Vent(shoulder, dark, cyanG); break;
                    case "nanite": if (chest != null) ItemMounts.Nanite(chest, rig, dark, grey, cream, cyanG); break;
                    case "mk2": if (body != null) Reactor(body, dark, orangeG); break;
                    // plain silhouettes for the rest (garage rework, commit 1), so every non-starter part reads on the mech
                    case "shotgun": if (foreL != null) { ItemMounts.Shotgun(b, foreL, dark, grey, pinkG); lightArm = true; } break;
                    case "buster": if (foreR != null) { ItemMounts.Buster(b, foreR, dark, grey, cream); heavyArm = true; } break;
                    case "cryo": if (shoulder != null) ItemMounts.Cryo(shoulder, dark, grey, cyanG); break;
                    case "magnet": if (shoulder != null) ItemMounts.Magnet(shoulder, dark, grey, pinkG); break;
                    case "uplink": if (shoulder != null) ItemMounts.Uplink(shoulder, dark, grey, cyanG); break;
                    case "strider": ItemMounts.Strider(b, dark, cyanG); break;
                    case "treads": ItemMounts.Treads(b, dark, grey); break;
                    case "composite": if (chest != null) ItemMounts.Composite(chest, cream, cyanG); break;
                    case "slag": if (chest != null) ItemMounts.Slag(chest, dark, grey); break;
                    case "mk3": if (body != null) ItemMounts.Mk3(body, dark, pinkG); break;
                    case "fusion": if (body != null) ItemMounts.Fusion(body, dark, cyanG); break;
                }
            }
            rig.Bind(raid, mechIdx);
            // a replaced weapon arm: the Tripo ink mesh holds the old weapon, so under Tripo the arm goes back to the rig's own primitives
            if ((lightArm || heavyArm) && b.GetComponent<TripoRig>() is TripoRig tripo)
            {
                tripo.ReplaceArms(lightArm, heavyArm);
                if (!tripo.FitsItems)   // r5/r6 keep the kept arms and drop only their barrels or spike; older looks bring the primitive arm back
                {
                    var keep = new System.Collections.Generic.List<Renderer>();
                    if (lightArm && b.ArmL != null) AddActive(keep, b.ArmL);
                    if (heavyArm && b.ArmR != null) AddActive(keep, b.ArmR);
                    rig.ForceOn = keep.ToArray();
                }
            }
            if (rig.CellFill == null && rig.Flame == null && rig.TurretYaw == null && rig.HandBase == null && rig.ForceOn == null) { if (Application.isPlaying) Object.Destroy(rig); else Object.DestroyImmediate(rig); }
        }

        static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Deep(c, name); if (f != null) return f; }
            return null;
        }

        static void AddActive(System.Collections.Generic.List<Renderer> into, Transform arm)
        {
            foreach (var r in arm.GetComponentsInChildren<Renderer>(false)) into.Add(r);   // inactive children (the hidden barrels, the hidden lance) are skipped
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

        static void Vent(Transform body, Material dark, Material cyan)
        {
            PInk.Box(body, new Vector3(0, 0.95f, -0.65f), new Vector3(1.0f, 0.14f, 0.55f), dark);
            for (int i = 0; i < 5; i++) PInk.Box(body, new Vector3(-0.4f + i * 0.2f, 1.22f, -0.65f), new Vector3(0.06f, 0.52f, 0.46f), cyan);   // the fins
            PInk.Ball(body, new Vector3(0, 1.0f, -0.4f), Vector3.one * 0.2f, cyan);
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
