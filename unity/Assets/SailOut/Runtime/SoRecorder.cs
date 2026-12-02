#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace SailOut
{
    // U-4: Editor-only frame grabber for the QA playthrough video (SoQaRun drives it). At the end of each frame it captures the Game view as
    // the player sees it, the IMGUI HUD included (ScreenCapture after WaitForEndOfFrame), scales it to Width x Height and writes a JPEG.
    // Time.captureFramerate fixes the game step, so the frames are evenly spaced in game time whatever the Editor's speed; Every > 1 keeps
    // one frame in Every (a time-lapse of a long walk). Not in builds.
    public class SoRecorder : MonoBehaviour
    {
        public static SoRecorder Instance;
        public string Dir = "/tmp/claude-1000/qa-run/frames/";
        public int Fps = 20, Width = 1280, Height = 720, Quality = 88;
        public int Every = 1;                     // keep one frame in this many
        public bool Paused;
        public int Written { get; private set; }  // frames on disk; the video's time is Written / Fps
        public int SourceW { get; private set; }
        public int SourceH { get; private set; }
        int seen; RenderTexture rt; Texture2D outTex;

        public float VideoTime => Written / (float)Fps;

        public static SoRecorder Begin(string dir, int fps)
        {
            if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir, "*.jpg")) File.Delete(f);
            Directory.CreateDirectory(dir);
            var go = new GameObject("SoRecorder"); DontDestroyOnLoad(go);
            var r = go.AddComponent<SoRecorder>(); r.Dir = dir; r.Fps = fps;
            Time.captureFramerate = fps;
            Instance = r;
            return r;
        }

        public void End() { Time.captureFramerate = 0; if (Instance == this) Instance = null; Destroy(gameObject); }

        void OnDestroy() { if (rt) rt.Release(); if (Instance == this) { Instance = null; Time.captureFramerate = 0; } }

        void Start() { StartCoroutine(Loop()); }

        IEnumerator Loop()
        {
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                if (Paused || !Application.isPlaying) continue;
                if (seen++ % Mathf.Max(1, Every) != 0) continue;
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                if (!shot) continue;
                SourceW = shot.width; SourceH = shot.height;
                if (!rt) { rt = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32); outTex = new Texture2D(Width, Height, TextureFormat.RGB24, false); }
                // fit by cropping to 16:9 around the centre, so a wider Game view keeps its middle
                float srcAsp = shot.width / (float)shot.height, dstAsp = Width / (float)Height;
                Vector2 scale = Vector2.one, off = Vector2.zero;
                if (srcAsp > dstAsp) { scale.x = dstAsp / srcAsp; off.x = (1f - scale.x) * 0.5f; }
                else if (srcAsp < dstAsp) { scale.y = srcAsp / dstAsp; off.y = (1f - scale.y) * 0.5f; }
                Graphics.Blit(shot, rt, scale, off);
                var keep = RenderTexture.active; RenderTexture.active = rt;
                outTex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); outTex.Apply(false);
                RenderTexture.active = keep;
                Destroy(shot);
                File.WriteAllBytes(Path.Combine(Dir, $"f{Written:00000}.jpg"), outTex.EncodeToJPG(Quality));
                Written++;
            }
        }
    }
}
#endif
