using System;
using System.Collections.Generic;
using FrameMech;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProtofactorMech
{
    [Serializable]
    public class PfSkin
    {
        public string Name;
        public Material Hull, Cannon, Gun, Rack;   // one of the pack's four colour sets
    }

    [Serializable]
    public class PfLook
    {
        public string Name;
        public bool Ink;                             // Hardlight's ink look v2 instead of the pack's own materials
        public int Skin;
        public Color Floor = Color.gray, Block = Color.gray;
        public Color Sun = Color.white;
        public float SunIntensity = 1f;
        public Vector3 SunAngle = new Vector3(50f, -30f, 0f);
        public Color Ambient = new Color(0.5f, 0.5f, 0.5f);
        public Color Sky = new Color(0.1f, 0.1f, 0.12f);
        public float FogDensity;
    }

    // Keys 1 to 6 restyle the range and the pilot's skin; G steps the pilot's skin on its own. The target mechs keep their own colours.
    // The ink look swaps every surface to Hardlight's InkLit and turns the ink pass on. Works on copies so the pack's materials stay as shipped.
    public class PfLooks : MonoBehaviour
    {
        public PfLook[] Looks;
        public PfSkin[] Skins;
        public Light Sun;
        public Camera Cam;
        public Material Floor, Block;
        public Transform Pilot;
        public Transform[] Dressed, Scenery;
        public FmInk Ink;
        public Shader InkLit;
        public Color InkTint = new Color(0.75f, 0.75f, 0.8f);

        public int Index { get; private set; }
        public int Skin { get; private set; }
        public string LookName => Looks[Index].Name;
        public string SkinName => Skins[Skin].Name;

        struct Slot { public Renderer R; public Material[] Own; public bool Worn; }

        readonly List<Slot> slots = new List<Slot>();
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
            foreach (var t in Scenery) Dress(t, false, false);
            foreach (var t in Dressed) Dress(t, true, false);
            Dress(Pilot, true, true);
        }

        void Dress(Transform root, bool actor, bool worn)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (actor) r.renderingLayerMask |= HlLook.ActorLayer;   // the ink look's jump-flood silhouette
                slots.Add(new Slot { R = r, Own = r.sharedMaterials, Worn = worn });
            }
        }

        void Start() { Set(0); }

        public void Set(int i)
        {
            Index = Mathf.Clamp(i, 0, Looks.Length - 1);
            var l = Looks[Index];
            Skin = l.Skin;
            Paint();
            Ink.Set(l.Ink);
            Sun.color = l.Sun; Sun.intensity = l.SunIntensity;
            Sun.transform.rotation = Quaternion.Euler(l.SunAngle);
            Floor.SetColor("_BaseColor", l.Floor);
            Block.SetColor("_BaseColor", l.Block);
            inkFloor.SetColor("_BaseColor", l.Floor);
            inkBlock.SetColor("_BaseColor", l.Block);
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

        Material Worn(Material m)
        {
            var s = Skins[Skin];
            string n = m.name;
            if (n.StartsWith("M_QuadrapedMechCockpit")) return m;
            if (n.StartsWith("M_QuadrapedMech")) return s.Hull;
            if (n.StartsWith("M_Cannon")) return s.Cannon;
            if (n.StartsWith("M_Minigun")) return s.Gun;
            if (n.StartsWith("M_MissileRack")) return s.Rack;
            return m;
        }

        void Paint()
        {
            bool ink = Looks[Index].Ink;
            foreach (var s in slots)
            {
                var mats = new Material[s.Own.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = s.Own[i];
                    if (m != null && s.Worn) m = Worn(m);
                    if (ink && m != null) m = m == Floor ? inkFloor : m == Block ? inkBlock : InkOf(m);
                    mats[i] = m;
                }
                s.R.sharedMaterials = mats;
            }
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            for (int i = 0; i < Looks.Length && i < 9; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame) Set(i);
            if (k.gKey.wasPressedThisFrame) { Skin = (Skin + 1) % Skins.Length; Paint(); }
        }
    }
}
