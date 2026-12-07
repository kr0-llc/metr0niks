using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    /// The 3D models the garage's coming-soon frame cards preview (kr0 2026-12-07: Bell-E with a 3D preview, equip disabled). The asset in
    /// Resources/Ui/Garage/Frames/models.asset points at paid-pack prefabs (Bell-E: the FRAME Project pack's Frame_M_BW, git-ignored, see
    /// tools/packs/README.md). A checkout without the pack reads the reference as null, and the card shows a plain stand-in instead.
    [CreateAssetMenu(menuName = "Hardlight/Frame Models")]
    public sealed class FrameModels : ScriptableObject
    {
        public const string Path = "Ui/Garage/Frames/models";
        public GameObject BellE;

        static FrameModels loaded; static bool tried;
        /// The pack model for a frame id, or null (no asset, or the pack is not linked).
        public static GameObject For(string id)
        {
            if (!tried) { tried = true; loaded = Resources.Load<FrameModels>(Path); }
            if (loaded == null) return null;
            return id == GarageFrames.BellE ? loaded.BellE : null;
        }
    }
}
