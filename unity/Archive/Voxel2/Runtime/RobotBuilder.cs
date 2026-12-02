using System.Collections.Generic;
using UnityEngine;

namespace Voxel2
{
    // Places Dev Pack ExtraContent modules on one robot instance, parented to real bones so they follow the
    // animation. Swap hides the robot's own renderers for a category and side; Restore brings them back.
    // Pack assets are never touched: modules are instances with URP Lit copies (Voxel2App.Restyle).
    public class RobotBuilder : MonoBehaviour
    {
        public class Live
        {
            public PlacedEntry Entry;
            public ModuleEntry Module;
            public GameObject Go;
            public Transform Bone;
            public List<Renderer> Hidden = new List<Renderer>();
        }

        public PartBuild Model = new PartBuild();
        public readonly List<Live> Parts = new List<Live>();
        public float Height = 1.87f;
        Voxel2App app;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();

        public void Init(Voxel2App owner, float height)
        {
            app = owner; Height = height;
            bones.Clear();
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.GetComponent<Renderer>() == null && t.GetComponent<Light>() == null && !bones.ContainsKey(t.name)) bones[t.name] = t;
        }

        public ICollection<string> BoneNames { get { return bones.Keys; } }
        public bool CanSwap(PartCategory c) { return PartSockets.RendererTokens(c).Length > 0; }

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        static Bounds WorldBounds(GameObject go)
        {
            bool first = true; Bounds b = default;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        List<Renderer> MatchingRenderers(PartCategory c, PartSide side)
        {
            var list = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (IsPlaced(r.transform)) continue;
                if (PartSockets.MatchesCategory(r.name, c) && PartSockets.MatchesSide(r.name, side)) list.Add(r);
            }
            return list;
        }

        bool IsPlaced(Transform t)
        {
            foreach (var p in Parts) if (p.Go != null && t.IsChildOf(p.Go.transform)) return true;
            return false;
        }

        // Place a module (or swap it in for the robot's own part). Returns null when no bone resolves.
        public Live Place(ModuleEntry m, PartSide side, bool swap)
        {
            if (m == null || m.prefab == null) return null;
            if (!PartSockets.UsesSide(m.category)) side = PartSide.None;
            else if (side == PartSide.None) side = PartSide.Left;
            string boneName = PartSockets.Resolve(bones.Keys, m.category, side);
            if (boneName == null) return null;
            var bone = bones[boneName];
            if (swap)
            {
                if (!CanSwap(m.category)) swap = false;
                else Restore(m.category, side);   // a second swap replaces the first
            }
            var live = Spawn(m, bone, side);
            live.Entry = Model.Place(m.name, m.category, side, swap, boneName);
            Parts.Add(live);   // before matching, so the module's own renderer is never hidden
            if (swap)
                foreach (var r in MatchingRenderers(m.category, side)) { if (r.enabled) { r.enabled = false; live.Hidden.Add(r); } }
            return live;
        }

        Live Spawn(ModuleEntry m, Transform bone, PartSide side)
        {
            var go = Instantiate(m.prefab);
            go.name = m.name;
            app.Restyle(go);
            go.transform.rotation = transform.rotation;
            go.transform.localScale = Vector3.one * PartSockets.FitScale(Height);
            PartSockets.Offset(m.category, out float lat, out float up, out float fwd);
            float sign = Vector3.Dot(bone.position - transform.position, transform.right) >= 0f ? 1f : -1f;
            if (Mathf.Abs(Vector3.Dot(bone.position - transform.position, transform.right)) < 0.01f * Height)
                sign = side == PartSide.Left ? -1f : 1f;
            var target = bone.position + transform.right * (lat * sign * Height) + transform.up * (up * Height) + transform.forward * (fwd * Height);
            go.transform.position += target - WorldBounds(go).center;   // module centre on the socket
            go.transform.SetParent(bone, true);
            return new Live { Module = m, Go = go, Bone = bone };
        }

        public bool Restore(PartCategory c, PartSide side)
        {
            bool any = false;
            for (int i = Parts.Count - 1; i >= 0; i--)
            {
                var p = Parts[i];
                if (!p.Entry.Swapped || p.Entry.Category != c || p.Entry.Side != side) continue;
                RemoveAt(i); any = true;
            }
            return any;
        }

        void RemoveAt(int i)
        {
            var p = Parts[i];
            foreach (var r in p.Hidden) if (r != null) r.enabled = true;
            if (p.Go != null) Kill(p.Go);
            Model.Remove(p.Entry);
            Parts.RemoveAt(i);
        }

        public bool Remove(Live p)
        {
            int i = Parts.IndexOf(p);
            if (i < 0) return false;
            RemoveAt(i);
            return true;
        }

        public void Clear()
        {
            for (int i = Parts.Count - 1; i >= 0; i--) RemoveAt(i);
            Model.Clear();
        }

        // Focus change: everything placed is destroyed and every hidden renderer comes back.
        public void Reset() { Clear(); Model.Reset(); }

        // Nudge in the robot's own axes (fractions of its height), yaw degrees about up, scale multiplier.
        public void Nudge(Live p, Vector3 deltaRootHeights, float yawDegrees, float scaleMul)
        {
            if (p == null || p.Go == null) return;
            p.Go.transform.position += transform.TransformVector(deltaRootHeights * Height);
            if (yawDegrees != 0f) p.Go.transform.rotation = Quaternion.AngleAxis(yawDegrees, transform.up) * p.Go.transform.rotation;
            if (scaleMul > 0f && scaleMul != 1f) p.Go.transform.localScale *= scaleMul;
        }

        // Rebuild another instance's build on this one (the drive copy of a robot keeps its parts).
        public void CopyFrom(RobotBuilder other)
        {
            Reset();
            foreach (var p in other.Parts)
            {
                if (p.Go == null || !bones.TryGetValue(p.Bone.name, out var bone)) continue;
                var go = Instantiate(p.Module.prefab);
                go.name = p.Module.name;
                app.Restyle(go);
                go.transform.SetParent(bone, false);
                go.transform.localPosition = p.Go.transform.localPosition;
                go.transform.localRotation = p.Go.transform.localRotation;
                go.transform.localScale = p.Go.transform.localScale;
                var live = new Live { Module = p.Module, Go = go, Bone = bone };
                live.Entry = Model.Place(p.Entry.Module, p.Entry.Category, p.Entry.Side, p.Entry.Swapped, p.Entry.Bone);
                Parts.Add(live);
                if (p.Entry.Swapped)
                    foreach (var r in MatchingRenderers(p.Entry.Category, p.Entry.Side)) { if (r.enabled) { r.enabled = false; live.Hidden.Add(r); } }
            }
        }
    }
}
