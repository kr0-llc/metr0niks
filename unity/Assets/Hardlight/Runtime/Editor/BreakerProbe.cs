using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Runtime
{
    // A turnaround of the in-game Breaker (TripoRig on the rig, at rest, arms in the aim pose) for comparing with the canon sheet
    // (art/characters/breaker/canon/turnaround-v1.jpg): front, front three-quarter, side and back, orthographic, the mech's full
    // height filling each panel, plus close-ups of the shoulders and the hip and knee. Writes one JPG.
    // Run: Hardlight > Capture > Breaker probe, or eval Hardlight.Runtime.BreakerProbe.Capture("<abs path>.jpg").
    public static class BreakerProbe
    {
        [MenuItem("Hardlight/Capture/Breaker probe")]
        static void Menu() => Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../../art/hardlight/meshes/breaker/unity-probe.jpg")));

        public static bool NoArms;
        /// Fits parts to the probe's mech after the Tripo meshes (ItemViews.Mount), for the Breaker-with-item views.
        public static System.Action<Hardlight.InkKit.Breaker> Fit;

        /// ASSET-087's stand-in mounted views: for every part, the Breaker wearing only that part (the rest stock), front and three-quarter,
        /// one JPG per part id in outDir. Returns the ids written.
        public static string CaptureItems(string outDir, int panel = 500)
        {
            var done = new System.Collections.Generic.List<string>();
            try
            {
                foreach (var p in Metr0niks.Core.Parts.All)
                {
                    var id = p.Id; var slot = (int)p.Slot;
                    Fit = b => { var l = new Metr0niks.Core.Loadout(); l.Fitted[slot] = id; ItemViews.Mount(b, l); };
                    Capture(Path.Combine(outDir, id + ".jpg"), panel, 0f, new[] { 0, 1 });
                    done.Add(id);
                }
            }
            finally { Fit = null; }
            return string.Join(" ", done);
        }   // leave the arms out of every view (to see the torso's shoulders)
        static bool Under(Transform t, string prefix) { for (; t != null; t = t.parent) if (t.name.StartsWith(prefix)) return true; return false; }

        public static string Capture(string outPath, int panel = 600, float stride = 0f, int[] only = null)
        {
            var root = new GameObject("breaker probe") { hideFlags = HideFlags.DontSave };
            // a flat grey ambient, so an empty Editor scene (no lighting set up) does not render the mech black; put back after
            var ambMode = RenderSettings.ambientMode; var amb = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
            root.transform.position = new Vector3(5000, 0, 5000);
            try
            {
                var b = Hardlight.InkKit.Breaker.Build(root.transform);
                var rig = TripoRig.Attach(b);
                Fit?.Invoke(b);
                // one rest frame of the rig, then the Tripo meshes follow it (both are LateUpdates)
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(Hardlight.InkKit.Breaker).GetMethod("LateUpdate", flags).Invoke(b, null);
                if (stride != 0f)   // a mid-stride pose: the left leg forward with its knee bent, the right one back
                {
                    b.Hips.Find("ThighL").localRotation = Quaternion.Euler(-30f * stride, 0, 0); b.Hips.Find("ThighL/Shin").localRotation = Quaternion.Euler(52f * stride, 0, 0);
                    b.Hips.Find("ThighR").localRotation = Quaternion.Euler(30f * stride, 0, 0); b.Hips.Find("ThighR/Shin").localRotation = Quaternion.Euler(20f * stride, 0, 0);
                }
                typeof(TripoRig).GetMethod("LateUpdate", flags).Invoke(rig, null);

                var lightGo = new GameObject("probe light") { hideFlags = HideFlags.DontSave };
                var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f;
                                var camGo = new GameObject("probe cam") { hideFlags = HideFlags.DontSave };
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.96f, 0.94f, 0.9f);
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;

                var bounds = new Bounds(root.transform.position, Vector3.zero);
                foreach (var r in root.GetComponentsInChildren<Renderer>(false)) if (r.enabled && r.gameObject.activeInHierarchy) bounds.Encapsulate(r.bounds);
                float h = bounds.size.y;
                var c = bounds.center;
                // (yaw of the camera about the mech, focus point, ortho half-height)
                var shots = new (float yaw, Vector3 at, float half)[]
                {
                    (0f, c, h * 0.55f), (35f, c, h * 0.55f), (270f, c, h * 0.55f), (180f, c, h * 0.55f),
                    (0f, c + new Vector3(0, h * 0.3f, 0), h * 0.22f),                         // shoulders, front
                    (325f, c + new Vector3(0, h * 0.3f, 0), h * 0.22f),                       // shoulders, three-quarter from the minigun side
                    (0f, c + new Vector3(0, -h * 0.18f, 0), h * 0.22f),                       // hips and knees, front
                    (90f, c + new Vector3(0, -h * 0.18f, 0), h * 0.22f),                      // hips and knees, side (the bunker side: the minigun hides the legs)
                };
                var rt = new RenderTexture(panel, panel, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                var pick = only ?? new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
                var sheet = only == null ? new Texture2D(panel * 4, panel * 2, TextureFormat.RGB24, false) : new Texture2D(panel * only.Length, panel, TextureFormat.RGB24, false);
                var tex = new Texture2D(panel, panel, TextureFormat.RGB24, false);
                for (int k = 0; k < pick.Length; k++)
                {
                    int i = pick[k]; var s = shots[i];
                    // the leg close-ups leave the arms out, so the hip and knee read
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                        if (Under(r.transform, "tripo arm")) r.forceRenderingOff = i >= 6 || NoArms;
                    // yaw 0: the camera in front of the mech (+Z is its front) looking back at it; the key light comes from over the camera's shoulder
                    var dir = Quaternion.Euler(0, s.yaw, 0) * Vector3.back;
                    cam.transform.position = s.at - dir * 30f; cam.transform.rotation = Quaternion.LookRotation(dir);
                    lightGo.transform.rotation = cam.transform.rotation * Quaternion.Euler(35, -25, 0);
                    cam.orthographicSize = s.half; cam.targetTexture = rt; cam.Render();
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, panel, panel), 0, 0); tex.Apply();
                    int col = only == null ? i % 4 : k, row = only == null ? 1 - i / 4 : 0;
                    sheet.SetPixels(col * panel, row * panel, panel, panel, tex.GetPixels());
                }
                RenderTexture.active = null; cam.targetTexture = null;
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                File.WriteAllBytes(outPath, sheet.EncodeToJPG(90));
                Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet); Object.DestroyImmediate(tex);
                Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo);
                return outPath + " height " + h.ToString("0.00");
            }
            finally { Object.DestroyImmediate(root); RenderSettings.ambientMode = ambMode; RenderSettings.ambientLight = amb; }
        }
    }
}
