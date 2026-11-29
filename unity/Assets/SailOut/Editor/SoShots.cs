// SailOut: renders a camera to a PNG (Editor and Play mode) for review pages.
using System.IO;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoShots
    {
        public static string Shot(string path, Camera cam = null, int w = 1600, int h = 900)
        {
            cam = cam ? cam : Camera.main;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var old = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = old;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToJPG(88));
            Object.DestroyImmediate(tex);
            return path;
        }
    }
}
