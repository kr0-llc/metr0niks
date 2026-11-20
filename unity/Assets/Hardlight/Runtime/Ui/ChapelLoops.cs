using UnityEngine;
using UnityEngine.Video;

namespace Hardlight.Runtime.Ui
{
    /// The Safehouse chapel loops (ASSET-077, GDD-D144; kr0 2026-11-20: "full screen and animated like the start screen. Cyber punk Catholic.
    /// Friendly."). Three scenes, each a 24 s seamless 1920x1080 VP8 WebM without audio in Art/Safehouse, made like the title loops
    /// (TitleLoops): a fixed frame, candles, a neon halo that stutters once, plants, rain, a cat. This small asset in Resources/Ui/Safehouse
    /// pulls the clips into the build; each scene's poster sits beside it as a sprite and shows first, and stays with reduced effects, in
    /// batch mode or when the clip fails (the same rule as TitleBackdrop.KeepPoster). The chapel's focus sits in the left ~53% of the frame;
    /// the right side is quiet for the Safehouse panel. A view: no rule reads it.
    public sealed class ChapelLoops : ScriptableObject
    {
        public enum Scene { Foundry = 0, Overpass = 1, Glasshouse = 2 }   // a: a cold furnace mouth; b: a shrine under an overpass; c: a rooftop glasshouse
        public const int Count = 3;
        public const string Path = "Ui/Safehouse/ChapelLoops";
        static readonly string[] posters = { "Ui/Safehouse/chapel-a-poster", "Ui/Safehouse/chapel-b-poster", "Ui/Safehouse/chapel-c-poster" };

        public VideoClip[] Scenes;
        /// GDD-D153: the other Unknown stops' loops, by Metr0niks.Core.StopType - 1: [0] the Night Bazaar stall (ASSET-083), [1] the Defector's
        /// back alley (ASSET-084). Same format and rule as the chapel scenes: the poster first, then the clip.
        public VideoClip[] StopScenes;
        static readonly string[] stopPosters = { "Ui/Safehouse/stop-bazaar-poster", "Ui/Safehouse/stop-defector-poster" };

        static ChapelLoops loaded;
        public static ChapelLoops Get() => loaded != null ? loaded : (loaded = Resources.Load<ChapelLoops>(Path));

        /// The clip for a scene (null when the asset or the clip is missing: the poster stays).
        public VideoClip For(int scene) => Scenes != null && scene >= 0 && scene < Scenes.Length ? Scenes[scene] : null;
        public static VideoClip ClipFor(int scene) { var refs = Get(); return refs != null ? refs.For(scene) : null; }

        /// GDD-D153: the loop for a stop type that is not the Chapel (null for the Chapel, which picks a chapel scene, or when it is missing).
        public VideoClip ForStop(Metr0niks.Core.StopType t) { int i = (int)t - 1; return t != Metr0niks.Core.StopType.Chapel && StopScenes != null && i >= 0 && i < StopScenes.Length ? StopScenes[i] : null; }
        public static VideoClip StopClipFor(Metr0niks.Core.StopType t) { var refs = Get(); return refs != null ? refs.ForStop(t) : null; }
        /// The Resources path of a non-Chapel stop's poster (null for the Chapel).
        public static string StopPosterPath(Metr0niks.Core.StopType t) { int i = (int)t - 1; return i >= 0 && i < stopPosters.Length ? stopPosters[i] : null; }

        /// The Resources path of a scene's poster (load it as a Sprite or a Texture2D).
        public static string PosterPath(int scene) => posters[Wrap(scene)];

        /// Which chapel a visit shows, so repeat visits vary (pure). `seed` is anything that changes per visit, e.g. the campaign's
        /// seed plus the op and step; the same seed always gives the same chapel. A Foundry Belt op leans to its own furnace chapel:
        /// half its visits show it, the other half split between the other two.
        public static int Pick(int seed, bool foundry = false)
        {
            uint h = Mix((uint)seed);
            if (!foundry) return (int)(h % Count);
            return (h & 1u) == 0u ? (int)Scene.Foundry : 1 + (int)((h >> 1) % 2u);
        }

        static int Wrap(int i) => ((i % Count) + Count) % Count;
        static uint Mix(uint x) { x ^= x >> 16; x *= 0x7feb352dU; x ^= x >> 15; x *= 0x846ca68bU; x ^= x >> 16; return x; }
    }
}
