using System;
using UnityEngine;

namespace FrameMech
{
    // A paint job for the pack's mech: repainted armour plates, tinted body and weapons, recoloured lights.
    // The pack's own textures are never edited; Plate is a copy repainted by FmSkinAssets.
    [Serializable]
    public class FmSkin
    {
        public string Name;
        [TextArea] public string Note;               // the lore it comes from
        public Texture2D Plate;                      // null = the pack's own plates (the look's camo)
        [ColorUsage(false, true)] public Color Glow = Color.white;   // HDR light colour
        public Color Body = Color.white, Weapon = Color.white;
        [Range(-1f, 1f)] public float Smooth = -1f;   // -1 keeps the pack's roughness map

        public bool Stock => Plate == null;
    }
}
