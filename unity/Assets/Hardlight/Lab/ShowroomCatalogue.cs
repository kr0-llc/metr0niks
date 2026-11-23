using System.Collections.Generic;
using System.IO;
using Hardlight.InkKit;
using Hardlight.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Lab
{
    // What the Showroom can show: the game's assets as the game draws them (the assembled Breaker, the riot drone, the police
    // walker and an Elite one) and every Tripo mesh the views mount (TripoPart), one by one. The parts come from the enum and
    // TripoKit, not a typed list, so a new part in the game appears here by itself.
    public sealed class ShowEntry
    {
        public string Name, Source;                        // Source: files under Assets/, joined with " + "
        public bool Assembled;                             // drawn by the real views (animated), else one static mesh
        public LabAnim.RigKind Rig; public bool Elite;     // assembled entries
        public string Frame;                               // optional TripoRig frame id ("breaker", "tim-o")
        public TripoPart Part;                             // single-mesh entries

        public bool Animated => Assembled;
        public string[] SourceFiles => Source.Split(new[] { " + " }, System.StringSplitOptions.None);
    }

    public struct ShowStats { public int Tris, Verts; public Bounds Bounds; public bool Ok; }

    public static class ShowroomCatalogue
    {
        public const string MeshDir = "Hardlight/Art/Meshes/";
        public const float PartFitMetres = 6f;              // a single mesh is shown scaled to this size (its native size is in the stats)

        public static List<ShowEntry> Build()
        {
            var l = new List<ShowEntry>
            {
                new ShowEntry { Name = "Breaker mech (game view)", Assembled = true, Rig = LabAnim.RigKind.Mech, Frame = "breaker",
                    Source = "Hardlight/Ink/Kit/Breaker.cs + Hardlight/Runtime/TripoRig.cs + " + MeshDir + "breaker-torso.glb" },
                new ShowEntry { Name = "Tim-o mech (game view)", Assembled = true, Rig = LabAnim.RigKind.Mech, Frame = "tim-o",
                    Source = "Hardlight/Ink/Kit/Breaker.cs + Hardlight/Runtime/TripoRig.cs + " + MeshDir + "tim-o-torso.glb" },
                new ShowEntry { Name = "Riot drone (game view)", Assembled = true, Rig = LabAnim.RigKind.Drone,
                    Source = "Hardlight/Runtime/ActorViews.cs + Hardlight/Runtime/EnemyView.Tripo.cs + " + MeshDir + "riot-drone.glb" },
                new ShowEntry { Name = "Police walker (game view)", Assembled = true, Rig = LabAnim.RigKind.Walker,
                    Source = "Hardlight/Runtime/ActorViews.cs + Hardlight/Runtime/EnemyView.Tripo.cs + " + MeshDir + "walker-body.glb" },
                new ShowEntry { Name = "Elite police walker (game view)", Assembled = true, Rig = LabAnim.RigKind.Walker, Elite = true,
                    Source = "Hardlight/Runtime/ActorViews.cs + Hardlight/Runtime/EnemyView.Tripo.cs + " + MeshDir + "walker-body.glb" },
            };
            foreach (TripoPart p in System.Enum.GetValues(typeof(TripoPart)))
            {
                var a = TripoKit.Get(p);
                string file = a != null ? a.Name : p.ToString();
                l.Add(new ShowEntry { Name = Nice(file) + " (mesh)", Part = p, Source = MeshDir + file + ".glb" });
            }
            return l;
        }

        static string Nice(string file) => char.ToUpper(file[0]) + file.Substring(1).Replace('-', ' ');

        public static bool SourceExists(ShowEntry e)
        {
            foreach (var f in e.SourceFiles) if (!File.Exists(Path.Combine(Application.dataPath, f))) return false;
            return true;
        }

        // Is this a crew part (graded like the mech) or a government one?
        public static bool IsCrew(TripoAsset a) => a.Name.StartsWith("breaker") || a.Name.StartsWith("tim-o");

        // A single mesh part on the origin: turned to face +Z, scaled to PartFitMetres, standing on y = footY.
        public static GameObject MakePart(ShowEntry e, float footY, out TripoAsset asset)
        {
            asset = TripoKit.Get(e.Part);
            if (asset == null) return null;
            float yaw = TripoKit.Yaw[(int)e.Part];
            var ob = TripoKit.Oriented(asset, yaw);
            float s = PartFitMetres / Mathf.Max(ob.size.x, ob.size.y, ob.size.z, 0.0001f);
            var mat = TripoKit.MakeMaterial(asset, IsCrew(asset) ? Ink.Pink : Ink.Orange);
            if (IsCrew(asset)) TripoKit.GradeCrew(mat); else TripoKit.GradeGov(mat);
            var go = new GameObject(e.Name);
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * s;
            go.transform.position = new Vector3(-s * ob.center.x, footY - s * ob.min.y, -s * ob.center.z);
            go.AddComponent<MeshFilter>().sharedMesh = asset.Mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            return go;
        }

        // Triangles, vertices and world bounds of the visible meshes under root.
        public static ShowStats Measure(GameObject root)
        {
            var st = new ShowStats(); bool first = true;
            if (root == null) return st;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Mesh m = null;
                if (r is MeshRenderer) { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                else if (r is SkinnedMeshRenderer sk) m = sk.sharedMesh;
                if (m == null) continue;
                st.Verts += m.vertexCount;
                for (int i = 0; i < m.subMeshCount; i++) if (m.GetTopology(i) == MeshTopology.Triangles) st.Tris += (int)(m.GetIndexCount(i) / 3);
                if (first) { st.Bounds = r.bounds; first = false; } else st.Bounds.Encapsulate(r.bounds);
            }
            st.Ok = !first && st.Tris > 0;
            return st;
        }

        // A part's own numbers: native mesh size (the mesh's bounds, in the GLB's metres).
        public static ShowStats MeasureNative(TripoAsset a)
        {
            var m = a.Mesh; var st = new ShowStats { Verts = m.vertexCount, Bounds = m.bounds };
            for (int i = 0; i < m.subMeshCount; i++) if (m.GetTopology(i) == MeshTopology.Triangles) st.Tris += (int)(m.GetIndexCount(i) / 3);
            st.Ok = st.Tris > 0 && m.bounds.size.sqrMagnitude > 0;
            return st;
        }
    }
}
