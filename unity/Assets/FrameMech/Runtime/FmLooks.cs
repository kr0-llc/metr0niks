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
        public Color InkTint = new Color(0.75f, 0.75f, 0.8f);

        public int Index { get; private set; }
        public string LookName => Looks[Index].Name;

        struct Slot { public Renderer R; public Material[] Own; }

        readonly List<Slot> slots = new List<Slot>();
        readonly Dictionary<Material, Material> clones = new Dictionary<Material, Material>();
        readonly Dictionary<Material, Color> shipped = new Dictionary<Material, Color>();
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
            foreach (var t in Dressed) Dress(t.gameObject, true);
        }

        void Start() { Set(0); }

        public void Dress(GameObject root, bool actor)
        {
            slots.RemoveAll(s => s.R == null);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i] == Block || mats[i] == Floor) continue;
                    if (mats[i].name.StartsWith("Armor_M_")) continue;
                    if (!clones.TryGetValue(mats[i], out var c))
                    {
                        c = new Material(mats[i]);
                        clones[mats[i]] = c;
                        shipped[c] = c.HasProperty("_EmissionColor") ? c.GetColor("_EmissionColor") : Color.black;
                    }
                    mats[i] = c;
                }
                r.sharedMaterials = mats;
                if (actor) r.renderingLayerMask |= HlLook.ActorLayer;   // the ink look's jump-flood silhouette
                slots.Add(new Slot { R = r, Own = mats });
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
            if (m.HasProperty("_BaseMap")) c.SetTexture("_BaseMap", m.GetTexture("_BaseMap"));
            if (m.HasProperty("_BaseMap")) c.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap"));
            c.SetColor("_BaseColor", range ? m.GetColor("_BaseColor") : InkTint);
            c.SetFloat("_SeeThrough", 0f);
            c.SetFloat("_MapSaturation", 0.8f);
            c.enableInstancing = true;
            inked[m] = c;
            return c;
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
                var mats = new Material[s.Own.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = s.Own[i];
                    if (m != null && m.name.StartsWith("Armor_M_")) m = l.Armor;
                    if (l.Ink && m != null) m = m == Floor ? inkFloor : m == Block ? inkBlock : InkOf(m);
                    mats[i] = m;
                }
                s.R.sharedMaterials = mats;
            }
            foreach (var pair in clones)
                if (pair.Value.HasProperty("_EmissionColor")) pair.Value.SetColor("_EmissionColor", shipped[pair.Value] * l.Glow);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            for (int i = 0; i < Looks.Length && i < 9; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame) Set(i);
        }
    }
}
