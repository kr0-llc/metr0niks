using UnityEditor;

namespace Hardlight.Runtime
{
    // Foundry 6a review H1: in the Editor the game saves to a sandbox (HlSaveStore.EditorSandbox) unless kr0 ticks this. Agents never tick
    // it, and the Test Runner, batchmode, -hlnosave and the automated flags ignore it.
    static class HlSaveMenu
    {
        const string Item = "Hardlight/Save/Use Real Save In Editor";

        [MenuItem(Item)] static void Toggle() { HlSaveStore.UseRealSaveInEditor = !HlSaveStore.UseRealSaveInEditor; }
        [MenuItem(Item, true)] static bool Check() { Menu.SetChecked(Item, HlSaveStore.UseRealSaveInEditor); return true; }
        [MenuItem("Hardlight/Save/Reveal Editor Sandbox")] static void Reveal() { System.IO.Directory.CreateDirectory(HlSaveStore.EditorSandbox); EditorUtility.RevealInFinder(HlSaveStore.EditorSandbox); }
    }
}
