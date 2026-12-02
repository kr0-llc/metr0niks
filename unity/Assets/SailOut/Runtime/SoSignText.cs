using UnityEngine;

namespace SailOut
{
    /// <summary>
    /// Gives a legacy TextMesh the depth-tested SailOut/SignText shader. The font atlas of a dynamic font is a runtime texture,
    /// so the material takes it from the font itself at Awake and again whenever the font rebuilds its atlas.
    /// </summary>
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public class SoSignText : MonoBehaviour
    {
        public Shader Sh;   // set by the level builder so a player build keeps the shader
        Material mat;
        Font font;

        void Awake()
        {
            var tm = GetComponent<TextMesh>(); font = tm.font; if (!font) return;
            var sh = Sh ? Sh : Shader.Find("SailOut/SignText"); if (!sh) return;
            mat = new Material(sh) { name = "SoSignText (runtime)" };
            GetComponent<MeshRenderer>().sharedMaterial = mat;
            Apply(font);
            Font.textureRebuilt += OnRebuilt;
        }

        void OnRebuilt(Font f) { if (f == font) Apply(f); }
        void Apply(Font f) { if (mat && f && f.material) mat.mainTexture = f.material.mainTexture; }
        void OnDestroy() { Font.textureRebuilt -= OnRebuilt; if (mat) Destroy(mat); }
    }
}
