using System.IO;
using Hardlight.Sim;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Runtime
{
    // A pose sheet of the in-game Elite (EliteView on its rig, the game's materials) for before and after checks of the body and its
    // animation: rest front, three-quarter and side; two walk frames; the gun up and firing; the ram tell; the charge. Orthographic, one JPG.
    // Run: Hardlight > Capture > Elite probe, or eval Hardlight.Runtime.EliteProbe.Capture("<abs path>.jpg").
    public static class EliteProbe
    {
        [MenuItem("Hardlight/Capture/Elite probe")]
        static void Menu() => Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../../art/hardlight/meshes/elite/renders/unity-probe.jpg")));

        public static string Capture(string outPath, int panel = 520)
        {
            var root = new GameObject("elite probe") { hideFlags = HideFlags.DontSave };
            var ambMode = RenderSettings.ambientMode; var amb = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.75f, 0.75f, 0.78f);
            root.transform.position = new Vector3(5000, 0, 5000);
            GameObject lightGo = null, camGo = null; RenderTexture rt = null; Texture2D sheet = null, read = null;
            try
            {
                float h = HlTune.WalkerHeight * HlTune.EliteSize;
                var view = EliteView.Build(root.transform, h, a => TripoKit.MakeMaterial(a, Hardlight.InkKit.Ink.Orange));
                if (view == null) return "no elite meshes";
                lightGo = new GameObject("probe light") { hideFlags = HideFlags.DontSave };
                var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f;
                lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
                camGo = new GameObject("probe cam") { hideFlags = HideFlags.DontSave };
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.96f, 0.94f, 0.9f);
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
                rt = new RenderTexture(panel, panel, 24); cam.targetTexture = rt;
                var gun = ElitePose.Of(EState.Hunt, 0f, 0f, 0f); gun.ArmR += ElitePose.GunArm; gun.ElbowR += ElitePose.GunElbow;
                var shots = new (string name, float yaw, ElitePose pose, float ph, float walk, bool firing)[]
                {
                    ("rest front", 180f, ElitePose.Of(EState.Hunt, 0f, 0f, 0f), 0f, 0f, false),
                    ("rest 3/4", 145f, ElitePose.Of(EState.Hunt, 0f, 0f, 0f), 0f, 0f, false),
                    ("rest side", 90f, ElitePose.Of(EState.Hunt, 0f, 0f, 0f), 0f, 0f, false),
                    ("walk a", 90f, ElitePose.Of(EState.Hunt, 0f, 0f, 0f), 0.5f, 1f, false),
                    ("walk b", 90f, ElitePose.Of(EState.Hunt, 0f, 0f, 0f), 2.46f, 1f, false),
                    ("gun up", 125f, gun, 0f, 0f, true),
                    ("ram tell", 90f, ElitePose.Of(EState.Tell, 0f, 0f, 0f), 0f, 0f, false),
                    ("charge", 90f, ElitePose.Of(EState.Charge, 0f, 0f, 0f), 1.2f, 1f, false),
                };
                sheet = new Texture2D(panel * 4, panel * 2, TextureFormat.RGB24, false);
                read = new Texture2D(panel, panel, TextureFormat.RGB24, false);
                var c = root.transform.position + Vector3.up * h * 0.55f;
                for (int i = 0; i < shots.Length; i++)
                {
                    var s = shots[i];
                    view.Reset();
                    view.Apply(s.pose, s.ph, s.walk, 0f, false, 0f);
                    view.PoseGun(s.firing, s.firing ? 0.6f : 0f);
                    var dir = Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward;
                    camGo.transform.position = c - dir * 60f + Vector3.up * 6f; camGo.transform.LookAt(c);
                    lightGo.transform.rotation = camGo.transform.rotation * Quaternion.Euler(25f, -30f, 0f);   // key light over the camera's shoulder
                    cam.orthographicSize = h * 0.62f;
                    cam.Render();
                    RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, panel, panel), 0, 0); read.Apply(); RenderTexture.active = null;
                    int px = (i % 4) * panel, py = (1 - i / 4) * panel;
                    sheet.SetPixels(px, py, panel, panel, read.GetPixels());
                }
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                File.WriteAllBytes(outPath, sheet.EncodeToJPG(90));
                return outPath;
            }
            finally
            {
                RenderSettings.ambientMode = ambMode; RenderSettings.ambientLight = amb;
                if (camGo != null) Object.DestroyImmediate(camGo);
                if (lightGo != null) Object.DestroyImmediate(lightGo);
                Object.DestroyImmediate(root);
                if (rt != null) Object.DestroyImmediate(rt);
                if (sheet != null) Object.DestroyImmediate(sheet);
                if (read != null) Object.DestroyImmediate(read);
            }
        }
    }
}
