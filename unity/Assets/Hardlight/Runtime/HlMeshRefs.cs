using System;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The Tripo meshes (and the Foundry kit's pieces and atlas) the views use, by direct reference. The GLBs live outside Resources (Hardlight/Art/Meshes) and this asset
    // (Resources/HlMeshRefs.asset, written by Hardlight > Build > Rebuild Mesh Refs) points at each GLB's Mesh and at a 2048 px
    // texture extracted from its 4096 px one, so a build carries one mesh and one block-compressed texture per model instead of
    // the whole imported prefab with its uncompressed 4096 px texture (64 MB each).
    public class HlMeshRefs : ScriptableObject
    {
        [Serializable] public class Entry { public string name; public Mesh mesh; public Texture2D texture; }

        public Entry[] entries = new Entry[0];
        // The Foundry kit's trim atlas strips the code-built pieces map to (KitMeshes.SetStrips: panel, trim, pane, door, each low and
        // high V), read from art/hardlight/kit/foundry/blender/trim_layout.json by the builder; empty when there is no atlas.
        public float[] foundryKitStrips = new float[0];
        // The housing set's (ASSET-086, slice 4b), from trim_layout_h.json for `foundry-kit-h-trim`; empty without it.
        public float[] foundryKitStripsH = new float[0];
        // The Juggernaut Robot V5 (GDD-D268): the skinned model as glTFast imported it (Art/Meshes/JuggernautV5/juggernaut-v5.glb) and its 19 clips,
        // written by Hardlight > Build > Rebuild Juggernaut V5 Refs (Rebuild Mesh Refs runs it too). JuggernautV5View instantiates the model.
        public GameObject juggernautV5;
        public AnimationClip[] juggernautV5Clips = new AnimationClip[0];

        static HlMeshRefs cached;
        public static HlMeshRefs Instance => cached != null ? cached : cached = Resources.Load<HlMeshRefs>("HlMeshRefs");

        public static bool TryGet(string name, out Mesh mesh, out Texture2D texture)
        {
            mesh = null; texture = null;
            var r = Instance;
            if (r == null || r.entries == null) return false;
            foreach (var e in r.entries)
                if (e != null && e.name == name && e.mesh != null) { mesh = e.mesh; texture = e.texture; return true; }
            return false;
        }

        /// A texture by name: an entry with no mesh holds one (the Foundry kit's trim atlas, `foundry-kit-f-trim`).
        public static Texture2D Texture(string name)
        {
            var r = Instance;
            if (r == null || r.entries == null) return null;
            foreach (var e in r.entries) if (e != null && e.name == name && e.texture != null) return e.texture;
            return null;
        }
    }
}
