using UnityEngine;
using UnityEngine.Video;

namespace Hardlight.Runtime.Ui
{
    /// The title loops (UI S4, canon ASSET-052 r6): VP8 WebM clips without audio in Art/Title, referenced from this small asset in
    /// Resources/Ui/Title (a clip in a Resources folder would break the 2 MB rule; this asset pulls the two clips into the build, as
    /// HlMeshRefs does for the meshes). TitleBackdrop reads it.
    public sealed class TitleLoops : ScriptableObject
    {
        public VideoClip Garage, Rooftop;
        public const string Path = "Ui/Title/TitleLoops";
        static TitleLoops loaded;
        public static TitleLoops Get() => loaded != null ? loaded : (loaded = Resources.Load<TitleLoops>(Path));
        public VideoClip For(TitleBackdrop.Clip c) => c == TitleBackdrop.Clip.Rooftop ? Rooftop : Garage;
    }
}
