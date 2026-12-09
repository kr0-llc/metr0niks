using Hardlight.Lab;
using NUnit.Framework;

namespace Hardlight.LabTests
{
    // kr0 reports e1338679 and 37297ba7 (2026-12-09): F6 Back to Sandbox in a scene the Sandbox opened, and always in the Kitbash Preview.
    public class LabToolSceneTests
    {
        [Test] public void Panel_InKitbashPreview_AndScenesFromTheSandbox_NotTheSandboxOrShowroom()
        {
            Assert.IsTrue(LabToolScene.Wants("Assets/Scenes/Tools/KitbashPreview.unity", LabToolScene.KitbashPreview, false, false), "the preview always");
            Assert.IsTrue(LabToolScene.Wants("Assets/Scenes/Metr0niks - Latest Game.unity", "Metr0niks - Latest Game", true, false), "any scene the Sandbox opened");
            Assert.IsFalse(LabToolScene.Wants("Assets/Scenes/Metr0niks - Latest Game.unity", "Metr0niks - Latest Game", false, false), "not the game played on its own");
            Assert.IsFalse(LabToolScene.Wants(LabScenes.Sandbox, "Metr0niks - Sandbox", true, false), "not the Sandbox itself");
            Assert.IsFalse(LabToolScene.Wants(LabScenes.Showroom, "HardlightShowroom", true, true), "the Showroom has its own F10");
        }
    }
}
