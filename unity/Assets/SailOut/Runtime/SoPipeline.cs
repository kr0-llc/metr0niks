using UnityEngine;
using UnityEngine.Rendering;

namespace SailOut
{
    // SailOut renders with its own URP asset (Flat Kit outline and fog features) so Hardlight's renderer stays untouched.
    // Swapped in while this scene is open and handed back when it closes.
    [ExecuteAlways]
    public class SoPipeline : MonoBehaviour
    {
        public RenderPipelineAsset Asset;
        RenderPipelineAsset before;
        bool swapped;

        void OnEnable() => Swap();
        void Update() { if (!swapped) Swap(); }

        void Swap()
        {
            if (!Asset || QualitySettings.renderPipeline == Asset) return;
            before = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = Asset;
            swapped = true;
        }

        void OnDisable()
        {
            if (!swapped) return;
            QualitySettings.renderPipeline = before;
            swapped = false;
        }
    }
}
