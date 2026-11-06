using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Voxel2
{
    // Runtime thumbnails of parts, rendered once into small RenderTextures and cached by key. Nothing is saved.
    // Each one is drawn by a throwaway camera that sees only layer ThumbLayer; the main camera's culling mask
    // excludes that layer (Voxel2App), so thumbnails never show up in the scene or on the turntable. The camera
    // and the temporary model are destroyed straight after the render, so no camera or light stays in the scene.
    public class PartThumbnails
    {
        public const int ThumbLayer = 31, Size = 128;
        public static readonly Vector3 Away = new Vector3(0f, -5000f, 0f);
        public const int MaxPerPump = 3;
        public const double BudgetMs = 4.0;

        readonly Voxel2App app;
        readonly Dictionary<string, RenderTexture> cache = new Dictionary<string, RenderTexture>();
        readonly Dictionary<string, Func<GameObject>> queue = new Dictionary<string, Func<GameObject>>();
        readonly List<string> order = new List<string>();

        public PartThumbnails(Voxel2App owner) { app = owner; }

        public int CacheCount { get { return cache.Count; } }
        public int Pending { get { return queue.Count; } }

        // Cached texture, or null while it is still queued. make builds the temporary model on demand.
        public Texture Get(string key, Func<GameObject> make)
        {
            if (cache.TryGetValue(key, out var rt)) return rt;
            if (!queue.ContainsKey(key)) { queue[key] = make; order.Add(key); }
            return null;
        }

        public static Func<GameObject> ForModule(Voxel2App app, ModuleEntry m)
        {
            return () => { var go = Object.Instantiate(m.prefab); go.name = m.name; app.Restyle(go); return go; };
        }

        public static Func<GameObject> ForPart(Voxel2App app, PackPart p)
        {
            return () =>
            {
                var go = new GameObject(p.name);
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = app.MaterialFor(p.texture);
                return go;
            };
        }

        // A few per frame, within a few milliseconds. Call from Update, never from OnGUI.
        public int Pump(int max = MaxPerPump, double budgetMs = BudgetMs)
        {
            var sw = Stopwatch.StartNew();
            int done = 0;
            while (order.Count > 0 && done < max && (done == 0 || sw.Elapsed.TotalMilliseconds < budgetMs))
            {
                var key = order[0]; order.RemoveAt(0);
                if (!queue.TryGetValue(key, out var make)) continue;
                queue.Remove(key);
                if (cache.ContainsKey(key)) continue;
                var rt = Render(make);
                if (rt != null) cache[key] = rt;
                done++;
            }
            return done;
        }

        RenderTexture Render(Func<GameObject> make)
        {
            var go = make();
            if (go == null) return null;
            GameObject camGo = null;
            RenderTexture rt = null;
            try
            {
                go.transform.position = Away;
                SetLayer(go.transform, ThumbLayer);
                bool first = true; Bounds b = default;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                if (first) return null;
                var f = ThumbFraming.Compute(b.size.x, b.size.y, b.size.z);
                camGo = new GameObject("PartThumbCamera") { hideFlags = HideFlags.HideAndDontSave };
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.cullingMask = 1 << ThumbLayer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.16f, 0.17f, 0.2f, 1f);
                cam.orthographic = true; cam.orthographicSize = f.OrthoSize;
                cam.nearClipPlane = Mathf.Max(0.01f, f.Near); cam.farClipPlane = f.Far;
                var dir = new Vector3(f.DirX, f.DirY, f.DirZ);
                camGo.transform.position = b.center + dir * f.Distance;
                camGo.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                rt = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32) { name = "PartThumb", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                var ok = rt; rt = null;
                return ok;
            }
            finally
            {
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                if (camGo != null) Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(go);
            }
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        // Frees every RenderTexture and drops the queue.
        public void Dispose()
        {
            foreach (var rt in cache.Values) if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
            cache.Clear(); queue.Clear(); order.Clear();
        }
    }
}
