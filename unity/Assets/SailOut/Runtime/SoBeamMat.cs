using UnityEngine;

namespace SailOut
{
    // The one material for every light beam: SailOut/Beam fades out near the camera so standing in a beam does not wash the screen.
    public static class SoBeamMat
    {
        public static Material Make(Color c)
        {
            var sh = Shader.Find("SailOut/Beam");
            return new Material(sh ? sh : Shader.Find("Sprites/Default")) { color = c, name = "SoBeam" };
        }
    }
}
