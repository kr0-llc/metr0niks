using System;
using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    [Serializable]
    public class FmLook
    {
        public string Name;
        public bool Ink;                             // Hardlight's ink look v2 instead of the pack's own materials
        public Material Armor;                       // one of the pack's four camo sets
        public float Glow = 1f;                      // gain on the shipped emission
        public Color Floor = Color.gray, Block = Color.gray;
        public Color Sun = Color.white;
        public float SunIntensity = 1f;
        public Vector3 SunAngle = new Vector3(50f, -30f, 0f);
        public Color Ambient = new Color(0.5f, 0.5f, 0.5f);
        public Color Sky = new Color(0.1f, 0.1f, 0.12f);
        public float FogDensity;
    }

    // Keys 1 to 9 restyle the range and swap the armour; the ink look swaps every surface to Hardlight's InkLit and turns the
    // ink pass on. Works on clones so the pack's materials stay as shipped.
    public class FmLooks : MonoBehaviour
    {
        public FmLook[] Looks;
        public Light Sun;
        public Camera Cam;
        public Material Floor, Block;
        public Transform[] Scenery, Dressed;
        public FmInk Ink;
        public Shader InkLit;
        public Color InkTint = new Color(1.25f, 1.25f, 1.3f);
        [Header("Skins (K cycles; Dressed roots wear FoeSkin)")]
        public FmSkin[] Skins;
        public int FoeSkin = 1;
        public Material PlateTemplate;
        public Texture2D GlowPlates, GlowCabine, GlowFrame;

        public int Index { get; private set; }
        public string LookName => Looks[Index].Name;
        public int SkinIndex { get; private set; }
        public string SkinName => Skins[SkinIndex].Name;

        struct Slot { public Renderer R; public Material[] Own; public bool Foe; }

        readonly List<Slot> slots = new List<Slot>();
        readonly Dictionary<(Material, FmSkin), Material> worn = new Dictionary<(Material, FmSkin), Material>();
        readonly Dictionary<FmSkin, Material> plates = new Dictionary<FmSkin, Material>();
        readonly List<(Material, FmSkin)> glowing = new List<(Material, FmSkin)>();
        readonly Dictionary<Material, Material> inked = new Dictionary<Material, Material>();
        Material inkFloor, inkBlock;

        void Awake()
        {
            // Copies, so Play leaves the range's material assets unchanged.
            Material floor = new Material(Floor), block = new Material(Block);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (r.sharedMaterial == Floor) r.sharedMaterial = floor;
                else if (r.sharedMaterial == Block) r.sharedMaterial = block;
            Floor = floor; Block = block;
            inkFloor = InkOf(Floor, true); inkBlock = InkOf(Block, true);
            foreach (var t in Scenery) Dress(t.gameObject, false);
            foreach (var t in Dressed) Dress(t.gameObject, true, true);
        }

        void Start() { Set(0); }

        // Keeps each renderer's own (pack) materials; Paint picks what it wears. Foes wear FoeSkin, the pilot the chosen skin.
        public void Dress(GameObject root, bool actor, bool foe = false)
        {
            slots.RemoveAll(s => s.R == null);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (actor) r.renderingLayerMask |= HlLook.ActorLayer;   // the ink look's jump-flood silhouette
                slots.Add(new Slot { R = r, Own = r.sharedMaterials, Foe = foe });
            }
            if (Looks.Length > 0) Paint(Looks[Index]);
        }

        public void Set(int i)
        {
            Index = Mathf.Clamp(i, 0, Looks.Length - 1);
            var l = Looks[Index];
            Paint(l);
            Ink.Set(l.Ink);
            Sun.color = l.Sun; Sun.intensity = l.SunIntensity;
            Sun.transform.rotation = Quaternion.Euler(l.SunAngle);
            Floor.SetColor("_BaseColor", l.Floor);
            Block.SetColor("_BaseColor", l.Block);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = l.Ambient;
            RenderSettings.fog = l.FogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = l.Sky;
            RenderSettings.fogDensity = l.FogDensity;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = l.Sky;
        }

        // The ink twin of a material: InkLit with the same base map. The range keeps its look's colours.
        Material InkOf(Material m, bool range = false)
        {
            if (inked.TryGetValue(m, out var c)) return c;
            c = new Material(InkLit) { name = "Ink " + m.name };
            // The pack's shader keeps its albedo in _MainTex and its tint in _Color; our range uses URP Lit's _BaseMap and _BaseColor.
            var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            if (tex == null && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
            c.SetTexture("_BaseMap", tex);
            if (range) c.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap"));
            c.SetColor("_BaseColor", range ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? InkTint * m.GetColor("_Color") : InkTint);
            c.SetFloat("_SeeThrough", 0f);
            c.SetFloat("_MapSaturation", 0.8f);
            c.enableInstancing = true;
            inked[m] = c;
            return c;
        }

        // The armour plates of a skin: the pack's plate material with a repainted base map and lights tinted to the skin's glow.
        Material PlateOf(FmSkin s)
        {
            if (plates.TryGetValue(s, out var m)) return m;
            m = new Material(PlateTemplate) { name = "Plates " + s.Name };
            // The pack's shader (Autodesk Interactive) reads _MainTex and _Color; _BaseMap is kept in step for the ink twin.
            m.SetTexture("_MainTex", s.Plate);
            m.SetTexture("_BaseMap", s.Plate);
            m.SetColor("_Color", Color.white);
            if (s.Smooth >= 0f) { m.SetFloat("_UseRoughnessMap", 0f); m.SetFloat("_Glossiness", s.Smooth); }
            Glow(m, GlowPlates, s);
            plates[s] = m;
            return m;
        }

        void Glow(Material m, Texture2D map, FmSkin s)
        {
            m.SetTexture("_EmissionMap", map);
            m.SetColor("_EmissionColor", s.Glow);
            m.SetFloat("_UseEmissiveMap", 1f);
            glowing.Add((m, s));
        }

        // A pack material in a skin's colours: body and weapon tint, and the cockpit and frame lights recoloured.
        Material WornBy(Material src, FmSkin s)
        {
            if (s.Stock) return src;
            if (worn.TryGetValue((src, s), out var m)) return m;
            m = new Material(src);
            bool weapon = src.name.StartsWith("Ballistic");
            m.SetColor("_Color", weapon ? s.Weapon : s.Body);
            if (src.name.StartsWith("Cabine")) Glow(m, GlowCabine, s);
            else if (src.name.StartsWith("Frame")) Glow(m, GlowFrame, s);
            worn[(src, s)] = m;
            return m;
        }

        public void SetSkin(int i)
        {
            SkinIndex = (i + Skins.Length) % Skins.Length;
            Paint(Looks[Index]);
        }

        void Paint(FmLook l)
        {
            if (l.Ink)
            {
                inkFloor.SetColor("_BaseColor", l.Floor); inkBlock.SetColor("_BaseColor", l.Block);
            }
            foreach (var s in slots)
            {
                if (s.R == null) continue;
                var skin = Skins[s.Foe ? FoeSkin : SkinIndex];
                var mats = new Material[s.Own.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = s.Own[i];
                    if (m != null && m != Floor && m != Block)
                        m = m.name.StartsWith("Armor_M_") ? (skin.Stock ? l.Armor : PlateOf(skin)) : WornBy(m, skin);
                    if (l.Ink && m != null) m = m == Floor ? inkFloor : m == Block ? inkBlock : InkOf(m);
                    mats[i] = m;
                }
                s.R.sharedMaterials = mats;
            }
            foreach (var (m, skin) in glowing) m.SetColor("_EmissionColor", skin.Glow * l.Glow);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.kKey.wasPressedThisFrame) SetSkin(SkinIndex + 1);
            for (int i = 0; i < Looks.Length && i < 9; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame) Set(i);
        }
    }
}
