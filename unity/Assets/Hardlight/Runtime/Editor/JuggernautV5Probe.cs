using System.IO;
using Hardlight.Sim;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Captures of the Juggernaut Robot V5 in its game view (GDD-D268): BossView with v5 on, posed from sim states through JuggernautV5View, rendered
    // by the game's ink shader in an empty scene. One JPG per state in art/hardlight/meshes/juggernaut-v5/captures/.
    // Run: Hardlight > Capture > Juggernaut V5, or -executeMethod Hardlight.Runtime.JuggernautV5Probe.CaptureAll.
    public static class JuggernautV5Probe
    {
        [MenuItem("Hardlight/Capture/Juggernaut V5")]
        public static void CaptureAll() => Debug.Log("JUGV5 " + Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../../art/hardlight/meshes/juggernaut-v5/captures"))));

        public static string Capture(string outDir, int w = 960, int h = 720)
        {
            var root = new GameObject("jug v5 probe") { hideFlags = HideFlags.DontSave };
            var ambMode = RenderSettings.ambientMode; var amb = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
            bool v5Was = BossView.V5; BossView.V5 = true;
            var lens = EnemyView.LensAt; EnemyView.LensAt = new Vector3(-9999f, 0f, -9999f);
            GameObject camGo = null, lightGo = null; RenderTexture rt = null; Texture2D tex = null; BossView bv = null;
            var log = new System.Text.StringBuilder();
            try
            {
                var e = new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900, BlockCd = 999f, Aux = 999f };
                var v = EnemyView.Make(root.transform, e); v.Capture(e); v.Capture(e); v.Render(1f);
                bv = v.GetComponent<BossView>();
                if (bv == null || !bv.V5Showing) return "no v5 (the model did not load)";
                lightGo = new GameObject("probe light") { hideFlags = HideFlags.DontSave };
                var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f;
                camGo = new GameObject("probe cam") { hideFlags = HideFlags.DontSave };
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.16f, 0.24f); cam.fieldOfView = 40f; cam.nearClipPlane = 0.5f; cam.farClipPlane = 400f;
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                Directory.CreateDirectory(outDir);
                float H = e.H;
                // (name, set the state, frames to run, camera yaw about the boss: 0 in front of it, look-at height share)
                var shots = new (string name, System.Action<Enemy> set, int frames, float yaw, float at)[]
                {
                    ("walk", x => { x.State = EState.Hunt; x.Vz = 6f; }, 40, 35f, 0.5f),
                    ("slam-tell", x => { x.State = EState.Slam; x.Vz = 0f; x.T = HlRoster.BossSlamTell * 0.35f; x.Ax = 0f; x.Ay = 0f; x.Az = 30f; }, 30, 30f, 0.55f),
                    ("block", x => { x.State = EState.Block; x.Guard = true; x.T = HlRoster.BlockHold * 0.5f; }, 30, 20f, 0.55f),
                    ("block-ricochet", x => { x.State = EState.Block; x.Guard = true; x.Ricochet = true; x.T = HlRoster.BlockHold * 0.5f; }, 30, 20f, 0.55f),
                    ("grab", x => { x.State = EState.Grab; x.Guard = false; x.Ricochet = false; x.T = HlRoster.GrabTime * 0.2f; }, 30, 40f, 0.55f),
                    ("idle-front", x => { x.State = EState.Hunt; x.Vz = 0f; x.Guard = false; x.T = 0f; }, 30, 10f, 0.5f),
                    ("idle-side", x => { x.State = EState.Hunt; x.Vz = 0f; x.Guard = false; x.T = 0f; }, 100, 80f, 0.5f),   // 2 s further into the Idle loop, the feet in profile
                    ("core-open-back", x => { x.State = EState.Hunt; x.T = 0f; x.Weak = 2.5f; }, 40, 160f, 0.7f),
                };
                cam.targetTexture = rt; cam.transform.position = root.transform.position + new Vector3(0f, H * 0.6f, H * 2.6f); cam.transform.LookAt(root.transform.position + Vector3.up * H * 0.5f); cam.Render();   // a warm-up frame: the first render after the build drew the body unshaded grey
                foreach (var s in shots)
                {
                    s.set(e); v.Capture(e); v.Capture(e); v.Render(1f);
                    for (int f = 0; f < s.frames; f++) bv.Animate(1f / 60f, f / 60f);
                    var at = root.transform.position + Vector3.up * H * s.at;
                    var dir = Quaternion.Euler(0f, s.yaw, 0f) * Vector3.back;   // yaw 0: the camera in front (+Z) looking back at the boss
                    cam.transform.position = at - dir * H * 2.6f + Vector3.up * H * 0.15f; cam.transform.LookAt(at);
                    lightGo.transform.rotation = cam.transform.rotation * Quaternion.Euler(35f, -25f, 0f);
                    cam.targetTexture = rt; cam.Render();
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
                    var path = Path.Combine(outDir, s.name + ".jpg");
                    File.WriteAllBytes(path, tex.EncodeToJPG(90));
                    log.Append(s.name).Append(": ").Append(bv.V5View.Current).Append("; ");
                }
                cam.targetTexture = null;
                return log.ToString();
            }
            finally
            {
                bv?.V5View?.Dispose();
                if (bv != null) TripoKit.Unregister(bv);
                foreach (var ev in root.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(ev);
                Object.DestroyImmediate(root);
                if (camGo != null) Object.DestroyImmediate(camGo);
                if (lightGo != null) Object.DestroyImmediate(lightGo);
                if (rt != null) Object.DestroyImmediate(rt);
                if (tex != null) Object.DestroyImmediate(tex);
                RenderSettings.ambientMode = ambMode; RenderSettings.ambientLight = amb; BossView.V5 = v5Was; EnemyView.LensAt = lens;
            }
        }
    }
}
