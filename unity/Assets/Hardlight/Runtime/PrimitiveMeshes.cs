using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Unity's built-in primitive meshes, fetched once: the create-primitive, take its sharedMesh, destroy it dance runs one time per type
    // instead of in every view that wants a cube or a sphere. The meshes are Unity's shared built-ins (never copies), so callers must not
    // destroy or edit them. GroundQuad is the flat 1 m square on XZ the warning shades use.
    public static class PrimitiveMeshes
    {
        static readonly Dictionary<PrimitiveType, Mesh> cache = new Dictionary<PrimitiveType, Mesh>();
        static Mesh groundQuad;

        public static Mesh Get(PrimitiveType type)
        {
            if (cache.TryGetValue(type, out var m) && m != null) return m;
            var go = GameObject.CreatePrimitive(type);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go);
            cache[type] = m;
            return m;
        }

        // A unit quad lying flat (XZ, centred on the origin): the same geometry CreakFx and GroundTells each built for themselves.
        public static Mesh GroundQuad()
        {
            if (groundQuad != null) return groundQuad;
            groundQuad = new Mesh { name = "ground quad", hideFlags = HideFlags.HideAndDontSave };
            groundQuad.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
            groundQuad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; groundQuad.RecalculateBounds();
            return groundQuad;
        }
    }
}
