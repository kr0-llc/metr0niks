using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    /// One drop-splash scene's layers (ASSET-055 r10 underpass, r12 smelter-row and freight-yard): the plates and cut layers live in
    /// Art/Splash/<scene> (over 2 MB together, so not in Resources); this small asset in Resources/Ui/Splash/Scenes pulls them into the build,
    /// as TitleLoops does for the title clips. One asset per scene, so only the splash that plays is loaded. DropSplash reads it.
    public sealed class SplashScene : ScriptableObject
    {
        /// The empty plate (the canon with the Breaker and its dust painted out), the canon that fades in after the landing (r12; null on r10),
        /// the canon pixels between the Breaker's limbs that fade in at impact (r10; null on r12), the Breaker cutout and the painted dust.
        public Texture2D Plate, Canon, Rest, Breaker, Dust;
        /// sequence.json (beats, timeline, text, lamps) and the dust.json / rest.json boxes in plate px, exactly as the art package ships them.
        public TextAsset Sequence, DustBox, RestBox;

        public const string Folder = "Ui/Splash/Scenes/";
        public static SplashScene Get(string scene) => Resources.Load<SplashScene>(Folder + scene);

        SplashSequence parsed;
        public SplashSequence Seq => parsed ??= Sequence != null ? SplashSequence.Parse(Sequence.text, DustBox != null ? DustBox.text : null, RestBox != null ? RestBox.text : null) : null;
    }
}
