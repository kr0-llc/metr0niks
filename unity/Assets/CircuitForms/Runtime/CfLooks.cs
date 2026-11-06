using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuitForms
{
    [Serializable]
    public class CfLook
    {
        public string Name;
        public Texture2D EnvPalette, MechPalette;    // null keeps the pack's own texture
        public Color Outline = Color.black;
        public float Glow = 1f;                      // gain on the shipped emission
        public Color Sun = Color.white;
        public float SunIntensity = 1f;
        public Color Ambient = new Color(0.5f, 0.5f, 0.5f);
        public Color Sky = new Color(0.1f, 0.1f, 0.12f);
        public Color Fog = Color.gray;
        public float FogDensity;
    }

    // Keys 1 to 9 restyle the scene. Works on clones so the pack's materials stay as shipped.
    public class CfLooks : MonoBehaviour
    {
        public CfLook[] Looks;
        public Light Sun;
        public Camera Cam;
        public Transform[] Dressed;

        public int Index { get; private set; }
        public string LookName => Looks[Index].Name;

        readonly Dictionary<Material, Material> clones = new Dictionary<Material, Material>();
        readonly Dictionary<Material, Texture> shipped = new Dictionary<Material, Texture>();
        readonly Dictionary<Material, Color> shippedGlow = new Dictionary<Material, Color>();

        void Awake()
        {
            foreach (var t in Dressed) Dress(t.gameObject);
        }

        void Start() { Set(0); }

        public void Dress(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is LineRenderer) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (!clones.TryGetValue(mats[i], out var c))
                    {
                        c = new Material(mats[i]);
                        clones[mats[i]] = c;
                        shipped[c] = c.GetTexture("_BaseMap");
                        shippedGlow[c] = c.HasProperty("_EmissionColor") ? c.GetColor("_EmissionColor") : Color.black;
                    }
                    mats[i] = c;
                }
                r.sharedMaterials = mats;
            }
            if (Looks.Length > 0) Paint(Looks[Index]);
        }

        public void Set(int i)
        {
            Index = Mathf.Clamp(i, 0, Looks.Length - 1);
            var l = Looks[Index];
            Paint(l);
            Sun.color = l.Sun; Sun.intensity = l.SunIntensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = l.Ambient;
            RenderSettings.fog = l.FogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = l.Fog;
            RenderSettings.fogDensity = l.FogDensity;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = l.Sky;
        }

        void Paint(CfLook l)
        {
            foreach (var pair in clones)
            {
                var c = pair.Value;
                string n = pair.Key.name;
                if (n.Contains("OutLine")) { c.SetColor("_BaseColor", l.Outline); continue; }
                if (n == "Light") continue;
                bool mech = n.StartsWith("Mech_") || n.StartsWith("Weapon_");
                var pal = mech ? l.MechPalette : l.EnvPalette;
                var tex = pal != null ? pal : shipped[c];
                c.SetTexture("_BaseMap", tex);
                if (c.HasProperty("_EmissionMap")) c.SetTexture("_EmissionMap", tex);
                if (c.HasProperty("_EmissionColor")) c.SetColor("_EmissionColor", shippedGlow[c] * l.Glow);
            }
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
