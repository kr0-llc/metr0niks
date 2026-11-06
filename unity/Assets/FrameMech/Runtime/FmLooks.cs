using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    [Serializable]
    public class FmLook
    {
        public string Name;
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

    // Keys 1 to 9 restyle the range and swap the armour. Works on clones so the pack's materials stay as shipped.
    public class FmLooks : MonoBehaviour
    {
        public FmLook[] Looks;
        public Light Sun;
        public Camera Cam;
        public Material Floor, Block;
        public Transform[] Dressed;

        public int Index { get; private set; }
        public string LookName => Looks[Index].Name;

        readonly List<Renderer> armoured = new List<Renderer>();
        readonly Dictionary<Material, Material> clones = new Dictionary<Material, Material>();
        readonly Dictionary<Material, Color> shipped = new Dictionary<Material, Color>();

        void Awake()
        {
            // Copies, so Play leaves the range's material assets unchanged.
            Material floor = new Material(Floor), block = new Material(Block);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (r.sharedMaterial == Floor) r.sharedMaterial = floor;
                else if (r.sharedMaterial == Block) r.sharedMaterial = block;
            Floor = floor; Block = block;
            foreach (var t in Dressed) Dress(t.gameObject);
        }

        void Start() { Set(0); }

        public void Dress(GameObject root)
        {
            armoured.RemoveAll(r => r == null);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool armour = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i] == Block || mats[i] == Floor) continue;
                    if (mats[i].name.StartsWith("Armor_M_")) { armour = true; continue; }
                    if (!clones.TryGetValue(mats[i], out var c))
                    {
                        c = new Material(mats[i]);
                        clones[mats[i]] = c;
                        shipped[c] = c.HasProperty("_EmissionColor") ? c.GetColor("_EmissionColor") : Color.black;
                    }
                    mats[i] = c;
                }
                r.sharedMaterials = mats;
                if (armour) armoured.Add(r);
            }
            if (Looks.Length > 0) Paint(Looks[Index]);
        }

        public void Set(int i)
        {
            Index = Mathf.Clamp(i, 0, Looks.Length - 1);
            var l = Looks[Index];
            Paint(l);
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

        void Paint(FmLook l)
        {
            foreach (var r in armoured)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.StartsWith("Armor_M_")) mats[i] = l.Armor;
                r.sharedMaterials = mats;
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
