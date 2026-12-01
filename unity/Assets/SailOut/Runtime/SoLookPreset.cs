using UnityEngine;

namespace SailOut
{
    // One named look (Assets/SailOut/Rendering/SoLook-<name>.asset): only kr0's saved copy lives here, as the profile's JSON.
    // The factory values are code (SoLookPresets), so Reset to default always has somewhere to go.
    [CreateAssetMenu(menuName = "Metr0niks/SailOut/Look")]
    public class SoLookPreset : ScriptableObject
    {
        public string Title = "Current";
        [TextArea] public string Note;
        [HideInInspector] public string Saved;
    }
}
