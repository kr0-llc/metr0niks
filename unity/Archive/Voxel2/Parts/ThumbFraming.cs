using System;

namespace Voxel2
{
    // Pure framing for part thumbnails: the same 3/4 view for every part, auto-fitted to the bounds. No UnityEngine.
    public static class ThumbFraming
    {
        public const float Yaw = 35f, Pitch = 25f, Margin = 1.12f;

        public struct Frame
        {
            public float OrthoSize, Distance, Near, Far;
            public float DirX, DirY, DirZ;   // unit vector from the centre toward the camera
        }

        // sizeX/Y/Z are the bounds' full extents. Orthographic: half the bounding sphere's diameter fits the view.
        public static Frame Compute(float sizeX, float sizeY, float sizeZ)
        {
            float radius = 0.5f * (float)Math.Sqrt(sizeX * sizeX + sizeY * sizeY + sizeZ * sizeZ);
            if (float.IsNaN(radius) || radius < 1e-5f) radius = 1e-3f;
            double yaw = Yaw * Math.PI / 180.0, pitch = Pitch * Math.PI / 180.0;
            var f = new Frame
            {
                OrthoSize = radius * Margin,
                Distance = radius * 3f,
                DirX = (float)(Math.Sin(yaw) * Math.Cos(pitch)),
                DirY = (float)Math.Sin(pitch),
                DirZ = (float)(Math.Cos(yaw) * Math.Cos(pitch)),
            };
            f.Near = f.Distance - radius * 1.5f;
            f.Far = f.Distance + radius * 1.5f;
            return f;
        }
    }
}
