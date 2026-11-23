using System;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // ASSET-104 (S8, Undercity look swarm): the State kit's meshes by direct reference, so a build carries the six meshes and not the GLB
    // prefabs. Written by Hardlight > Build > Rebuild State Refs (Runtime/Editor/UcStateRefsBuilder.cs) from Art/Kitbash/state/*.glb into
    // Resources/Undercity/UcStateRefs.asset. A mesh has two submeshes: 0 lit (vertex colour is the colour), 1 glow (emission from the vertex colour).
    public class UcStateRefs : ScriptableObject
    {
        [Serializable] public class Entry { public string name; public Mesh mesh; }
        public Entry[] entries = new Entry[0];

        public const string Resource = "Undercity/UcStateRefs";
        static UcStateRefs cached;
        public static UcStateRefs Instance => cached != null ? cached : cached = Resources.Load<UcStateRefs>(Resource);

        public static Mesh Get(string name)
        {
            var r = Instance;
            if (r == null || r.entries == null) return null;
            foreach (var e in r.entries) if (e != null && e.name == name) return e.mesh;
            return null;
        }
    }
}
