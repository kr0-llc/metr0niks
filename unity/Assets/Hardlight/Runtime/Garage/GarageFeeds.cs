using UnityEngine;

namespace Hardlight.Runtime.Garage
{
    // The crew's webcam feeds (garage rework, kr0 2026-11-20: "for sure the webcam feeds", direction C): two small cameras on Spooky J and
    // Dz33 (Dao's went with his garage tab, GDD-D222: his feed is on the city map), each into its own low-res RenderTexture that the garage's crew tabs show. They render only while the garage is up
    // (GarageScreen.Show switches them), so a raid never pays for them. Views only.
    public sealed class GarageFeeds : MonoBehaviour
    {
        public const int Count = 2, W = 292, H = 152;
        public const float Fov = 30f, Back = 7.5f, EyeY = 3.9f, LookY = 3.5f;
        static GarageFeeds current;
        readonly Camera[] cams = new Camera[Count];
        readonly RenderTexture[] rts = new RenderTexture[Count];
        public bool Live { get; private set; }

        /// Feed i (0 Spooky J, 1 Dz33), or null before the bay is built.
        public static RenderTexture Feed(int i) => current != null && i >= 0 && i < Count ? current.rts[i] : null;
        /// Turns every feed camera on or off (the garage shows them; nothing else does).
        public static void SetLive(bool on) { if (current != null) current.Set(on); }

        /// Where a feed camera stands for a crew member at `foot`, facing the lens at `lens` (both in the stage's frame): back toward the
        /// lens and up at eye height, so the standee (turned to the main lens) faces it too.
        public static void Pose(Vector3 foot, Vector3 lens, out Vector3 pos, out Vector3 look)
        {
            var d = lens - foot; d.y = 0f; if (d.sqrMagnitude < 1e-4f) d = Vector3.back; d.Normalize();
            pos = foot + d * Back + Vector3.up * EyeY;
            look = foot + Vector3.up * LookY;
        }

        public static GarageFeeds Build(Transform stage, Vector3[] feet, Vector3 lens)
        {
            var f = stage.gameObject.AddComponent<GarageFeeds>();
            for (int i = 0; i < Count && i < feet.Length; i++)
            {
                var go = new GameObject("feed cam " + i);
                go.transform.SetParent(stage, false);
                Pose(feet[i], lens, out var p, out var l);
                go.transform.localPosition = p;
                go.transform.localRotation = Quaternion.LookRotation(l - p, Vector3.up);
                var cam = go.AddComponent<Camera>();
                cam.fieldOfView = Fov; cam.nearClipPlane = 0.3f; cam.farClipPlane = 80f; cam.allowMSAA = false; cam.allowHDR = false;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.07f, 0.12f, 1f);
                var rt = new RenderTexture(W, H, 16, RenderTextureFormat.ARGB32) { name = "garage feed " + i, filterMode = FilterMode.Bilinear };
                rt.Create();
                cam.targetTexture = rt; cam.enabled = false;
                f.cams[i] = cam; f.rts[i] = rt;
            }
            current = f;
            return f;
        }

        void Set(bool on)
        {
            Live = on;
            foreach (var c in cams) if (c != null) c.enabled = on;
        }

        void OnDestroy()
        {
            if (current == this) current = null;
            foreach (var r in rts) if (r != null) { r.Release(); if (Application.isPlaying) Destroy(r); else DestroyImmediate(r); }
        }
    }
}
