using UnityEngine;

namespace Metr0niks
{
    // Sim space is x east, y south, z up (sim.js). Unity space maps it to (x, z, -y), which keeps the
    // prototype's screen layout: with the camera yawed 315 degrees, W walks toward sim (-1,-1) = screen up.
    public static class Coords
    {
        public static Vector3 U(float x, float y, float z) => new Vector3(x, z, -y);
        public static Vector3 Sim(Vector3 u) => new Vector3(u.x, -u.z, u.y);
        // yaw of an object facing the sim angle a (radians, atan2(dy, dx))
        public static float Yaw(float a) => 90f + a * Mathf.Rad2Deg;
        public static Color C(uint rgb, float a = 1) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    }

    // Shared meshes with white vertex colours and 0..1 face UVs, so the Voxel shader's edges and tint work on them.
    public static class MeshKit
    {
        static Mesh cube, sphere, cylinder, capsule;

        public static Mesh Cube => cube ??= Build(PrimitiveType.Cube);
        public static Mesh Sphere => sphere ??= Build(PrimitiveType.Sphere);
        public static Mesh Cylinder => cylinder ??= Build(PrimitiveType.Cylinder);
        public static Mesh Capsule => capsule ??= Build(PrimitiveType.Capsule);

        static Mesh Build(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var src = go.GetComponent<MeshFilter>().sharedMesh;
            var m = Object.Instantiate(src);
            m.name = t + " (Metr0niks)";
            var cols = new Color[m.vertexCount];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            m.colors = cols;
            if (t != PrimitiveType.Cube)
            {
                // round shapes get UVs away from the edge band, so they never draw face lines
                var uv = new Vector2[m.vertexCount];
                for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(.5f, .5f);
                m.uv = uv;
            }
            if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go);
            return m;
        }
    }
}
