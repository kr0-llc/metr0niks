using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Metr0niks
{
    // A look is a set of values for the one Voxel shader, the sun, the sky, fog and post-processing.
    // Switching looks never touches the sim, which is the point of GDD-D46: the renderer is swappable.
    public sealed class Look
    {
        public string Name;
        public Color Sky, Ambient, Sun, EdgeColor, Fog;
        public float SunIntensity = 1.2f, ToonSteps, EdgeWidth = .05f, EdgeAmount = .22f, Glow = 1.2f, Saturation = 1, ShadowStrength = .65f;
        public float CharacterGlow, VoxelScale = 1, Bloom = .3f, BloomThreshold = 1, FogDensity, Vignette = .15f, Particles = 1, Exposure;
        public bool TiltShift;
        public Vector3 SunAngles = new Vector3(52, 330, 0);
        public Color Ground;
        // Grime Micro: a 20-per-cell lattice in the shader (0 = off, looks 1 to 4 are untouched) and the mech style it implies
        public float Micro, MicroNoise = 1, MicroChip = 1, MicroGrime = 1.4f, MicroTag = 1, MicroWet = 1, MicroLine = .16f;
        public ModelStyle? Style;
    }

    public static class Looks
    {
        public static readonly Look[] All =
        {
            new Look
            {
                Name = "Voxel day", Sky = new Color(.62f, .72f, .8f), Ambient = new Color(.42f, .45f, .52f), Sun = new Color(1, .95f, .86f), SunIntensity = 1.25f,
                EdgeColor = Color.black, EdgeWidth = .05f, EdgeAmount = .2f, Glow = 1.1f, Saturation = 1, Bloom = .35f, Ground = new Color(.82f, .8f, .78f)
            },
            new Look
            {
                Name = "Ink", Sky = new Color(.93f, .9f, .84f), Ambient = new Color(.66f, .64f, .6f), Sun = new Color(1, .98f, .94f), SunIntensity = .7f,
                ToonSteps = 2, EdgeColor = new Color(.08f, .07f, .07f), EdgeWidth = .09f, EdgeAmount = .92f, Glow = .5f, Saturation = .45f, ShadowStrength = .55f,
                Bloom = 0, Vignette = 0, Particles = .7f, Ground = new Color(1, .98f, .94f)
            },
            new Look
            {
                Name = "Neon night", Sky = new Color(.02f, .025f, .06f), Ambient = new Color(.1f, .11f, .2f), Sun = new Color(.45f, .55f, 1f), SunIntensity = .45f,
                EdgeColor = new Color(.15f, .85f, 1f), EdgeWidth = .04f, EdgeAmount = .28f, Glow = 4.5f, Saturation = 1.25f, ShadowStrength = .8f,
                Bloom = 1.6f, BloomThreshold = .75f, Fog = new Color(.04f, .05f, .12f), FogDensity = .018f, Vignette = .35f, Particles = 1.4f, CharacterGlow = .55f, SunAngles = new Vector3(40, 200, 0),
                Ground = new Color(.45f, .45f, .55f)
            },
            new Look
            {
                Name = "Miniature", Sky = new Color(.82f, .9f, .95f), Ambient = new Color(.55f, .56f, .6f), Sun = new Color(1, .97f, .9f), SunIntensity = 1.1f,
                EdgeColor = Color.black, EdgeWidth = .06f, EdgeAmount = .1f, Glow = 1, Saturation = 1.45f, ShadowStrength = .5f, VoxelScale = .9f,
                Bloom = .2f, TiltShift = true, Vignette = .25f, Ground = new Color(.92f, .9f, .86f), Exposure = .2f
            },
            // Grime Micro (board B): wet night street, low sodium sun, navy sky, a 0.05 m lattice on every wall
            new Look
            {
                Name = "Grime Micro", Sky = new Color(.02f, .03f, .07f), Ambient = new Color(.22f, .25f, .4f), Sun = new Color(1f, .72f, .45f), SunIntensity = .7f,
                EdgeColor = Color.black, EdgeWidth = .03f, EdgeAmount = 0, Glow = 2.2f, CharacterGlow = .3f, Saturation = 1.05f, ShadowStrength = .8f,
                Bloom = .3f, BloomThreshold = 1, Vignette = .25f, Exposure = 0f, SunAngles = new Vector3(30, 150, 0),
                Ground = new Color(.2f, .23f, .33f), Particles = 1,
                Micro = 20, MicroNoise = 1, MicroChip = 1, MicroGrime = 1.4f, MicroTag = 1, MicroWet = 1, Style = ModelStyle.Micro,
            },
        };

        static Volume volume;
        static Bloom bloom; static Vignette vignette; static DepthOfField dof; static ColorAdjustments color; static Tonemapping tone;

        public static void EnsureVolume()
        {
            if (volume != null) return;
            var go = new GameObject("look volume");
            volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = prof.Add<Bloom>(true); vignette = prof.Add<Vignette>(true); dof = prof.Add<DepthOfField>(true); color = prof.Add<ColorAdjustments>(true); tone = prof.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            volume.sharedProfile = prof;
        }

        public static void Apply(Look l, Material voxel, Material ground, Light sun, Camera cam, float camDist)
        {
            EnsureVolume();
            foreach (var m in new[] { voxel, ground })
            {
                m.SetColor("_Ambient", l.Ambient); m.SetFloat("_ToonSteps", l.ToonSteps); m.SetFloat("_ShadowStrength", l.ShadowStrength);
                m.SetFloat("_EdgeWidth", l.EdgeWidth); m.SetFloat("_EdgeAmount", l.EdgeAmount); m.SetColor("_EdgeColor", l.EdgeColor);
                m.SetFloat("_Glow", l.Glow); m.SetFloat("_Saturation", l.Saturation);
            }
            foreach (var m in new[] { voxel, ground })
            {
                m.SetFloat("_Micro", l.Micro); m.SetFloat("_MicroNoise", l.MicroNoise); m.SetFloat("_MicroChip", l.MicroChip); m.SetFloat("_MicroGrime", l.MicroGrime);
                m.SetFloat("_MicroTag", l.MicroTag); m.SetFloat("_MicroLine", l.MicroLine); m.SetFloat("_Baked", 0);
            }
            voxel.SetFloat("_MicroWet", 0); ground.SetFloat("_MicroWet", l.MicroWet);
            ground.SetColor("_Tint", l.Ground);
            ground.SetFloat("_EdgeAmount", l.EdgeAmount * .6f);
            Models.EmissionBoost = l.CharacterGlow;
            Models.SyncLook(voxel);
            sun.color = l.Sun; sun.intensity = l.SunIntensity; sun.transform.rotation = Quaternion.Euler(l.SunAngles);
            cam.backgroundColor = l.Sky; cam.clearFlags = CameraClearFlags.SolidColor;
            RenderSettings.ambientLight = l.Ambient;
            RenderSettings.fog = l.FogDensity > 0; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = l.FogDensity; RenderSettings.fogColor = l.Fog;
            bloom.intensity.Override(l.Bloom); bloom.threshold.Override(l.BloomThreshold); bloom.active = l.Bloom > 0;
            vignette.intensity.Override(l.Vignette); vignette.active = l.Vignette > 0;
            color.saturation.Override(0); color.postExposure.Override(l.Exposure);
            dof.active = l.TiltShift;
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(camDist + 2); dof.gaussianEnd.Override(camDist + 14); dof.gaussianMaxRadius.Override(1.5f); dof.highQualitySampling.Override(true);
        }
    }
}
