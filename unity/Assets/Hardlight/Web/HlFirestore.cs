using System;
using System.Text;
using UnityEngine;

namespace Hardlight.Web
{
    /// The Firestore intake for desktop and Lab builds (TDD-D53): the same create-only intake/{id} collection the web page writes
    /// (webapp/firestore.rules, webapp/shell/account.js sendReport), reached over the Firestore REST API with no SDK. The Tailscale
    /// Funnel it replaces was turned off 2026-11-23. Pure builders here; DesktopSink does the HTTP.
    public static class HlFirestore
    {
        /// The Firebase web config values are public (webapp/shell/firebase-config.js ships them to every browser); they name the project,
        /// they do not grant access. The rules only allow a create of a well-formed intake document.
        public const string ApiKey = "AIzaSyBvjneQ-6xFpS0SSiaUnrnB3xcsuTAY4pM", ProjectId = "metr0niks";
        /// HlWeb.BaseUrl value that means "Firestore"; HlWeb.Url(route) gives scheme + route and DesktopSink reads the route back.
        public const string Scheme = "firestore://";
        public const string BaseUrl = Scheme + ProjectId;
        public const string CommitUrl = "https://firestore.googleapis.com/v1/projects/" + ProjectId + "/databases/(default)/documents:commit?key=" + ApiKey;
        /// Body caps by route (firestore.rules); shots over ShotMaxBase64 are shrunk or dropped first.
        public const int FeedbackCap = 900000, RaidCap = 900000, EventCap = 4096, ShotMaxBase64 = 650000;

        public static bool IsFirestore(string url) => url != null && url.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase);
        /// "firestore://metr0niks/api/feedback" -> "/api/feedback".
        public static string RouteOf(string url)
        {
            if (!IsFirestore(url)) return "";
            int i = url.IndexOf('/', Scheme.Length);
            return i < 0 ? "" : url.Substring(i);
        }

        public static int Cap(string route) => route == "/api/feedback" ? FeedbackCap : route == "/api/raid" ? RaidCap : route == "/api/event" ? EventCap : 0;

        const string IdChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        /// A new 20-character document id, like Firestore's own auto ids.
        public static string NewId(System.Random rng = null)
        {
            var sb = new StringBuilder(20);
            if (rng == null) { var g = Guid.NewGuid().ToByteArray(); var g2 = Guid.NewGuid().ToByteArray(); for (int i = 0; i < 20; i++) sb.Append(IdChars[((i < 16 ? g[i] : g2[i - 16]) & 0xFF) % IdChars.Length]); }
            else for (int i = 0; i < 20; i++) sb.Append(IdChars[rng.Next(IdChars.Length)]);
            return sb.ToString();
        }

        /// Shrinks a base64 PNG to fit; null when it cannot. Tests swap it.
        public static Func<string, int, string> Shrink = ShrinkPng;

        /// Fits a feedback body under its cap: a shot over ShotMaxBase64 is shrunk (or dropped), then the body is checked. Returns null when the
        /// body still does not fit or is not a JSON object for feedback. Other routes pass unchanged if within their cap. The body is
        /// parsed only for feedback; "shot":"..." is a plain string field written by FeedbackPost.
        public static string FitBody(string route, string body)
        {
            int cap = Cap(route);
            if (cap == 0 || body == null) return null;
            if (route == "/api/feedback") body = FitShot(body);
            return body.Length <= cap ? body : null;
        }

        static string FitShot(string body)
        {
            const string key = "\"shot\":\"";
            int s = body.IndexOf(key, StringComparison.Ordinal);
            if (s < 0) return body;
            int a = s + key.Length, e = body.IndexOf('"', a);
            if (e < 0 || e - a <= ShotMaxBase64) return body;
            string small = null;
            try { small = Shrink?.Invoke(body.Substring(a, e - a), ShotMaxBase64); } catch (Exception) { }
            if (string.IsNullOrEmpty(small) || small.Length > ShotMaxBase64) return body.Substring(0, a) + body.Substring(e);   // drop the pixels, keep the report
            return body.Substring(0, a) + small + body.Substring(e);
        }

        /// The documents:commit body: one create of intake/{id} with route, body, uid "" (a desktop build is never signed in) and received
        /// set by the server to the request time, as the rules require. currentDocument.exists=false makes it a create.
        public static string BuildCommit(string route, string body, string id)
        {
            var j = new HlJson().Obj().Key("writes").Arr().Obj();
            j.Key("update").Obj()
                .Prop("name", "projects/" + ProjectId + "/databases/(default)/documents/intake/" + id)
                .Key("fields").Obj()
                    .Key("route").Obj().Prop("stringValue", route).EndObj()
                    .Key("body").Obj().Prop("stringValue", body).EndObj()
                    .Key("uid").Obj().Prop("stringValue", "").EndObj()
                .EndObj()
            .EndObj();
            j.Key("updateTransforms").Arr().Obj().Prop("fieldPath", "received").Prop("setToServerValue", "REQUEST_TIME").EndObj().EndArr();
            j.Key("currentDocument").Obj().Prop("exists", false).EndObj();
            return j.EndObj().EndArr().EndObj().ToString();
        }

        /// Whole job for the sink: the commit JSON for route/body, or null when the body cannot be sent (unknown route, over its cap).
        public static string Request(string route, string body, string id = null)
        {
            string fit = FitBody(route, body);
            return fit == null ? null : BuildCommit(route, fit, id ?? NewId());
        }

        static string ShrinkPng(string b64, int maxLen)
        {
            Texture2D t = null;
            try
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(t, Convert.FromBase64String(b64))) return null;
                int w = t.width, h = t.height;
                for (int n = 0; n < 4; n++)
                {
                    w = Math.Max(1, (int)(w * 0.7)); h = Math.Max(1, (int)(h * 0.7));
                    var bytes = ShotSize.Downscale(t.GetRawTextureData(), t.width, t.height, w, h);
                    if (bytes == null) return null;
                    var s = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    s.LoadRawTextureData(bytes); s.Apply(false);
                    string o = Convert.ToBase64String(ImageConversion.EncodeToPNG(s));
                    UnityEngine.Object.DestroyImmediate(s);
                    if (o.Length <= maxLen) return o;
                }
                return null;
            }
            catch (Exception) { return null; }
            finally { if (t != null) UnityEngine.Object.DestroyImmediate(t); }
        }
    }
}
