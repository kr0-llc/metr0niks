using System;
using System.Text;

namespace Metr0niks.Feedback
{
    /// The Firestore intake for desktop builds of every scene (TDD-D53; moved here from Hardlight.Web's HlFirestore): the same create-only
    /// intake/{id} collection the web page writes (webapp/firestore.rules, webapp/shell/account.js sendReport), reached over the Firestore
    /// REST API with no SDK. Pure builders here; FeedbackHttpSink does the HTTP (Hardlight's events and raids go through it too).
    public static class FeedbackFirestore
    {
        /// The Firebase web config values are public (webapp/shell/firebase-config.js ships them to every browser); they name the project,
        /// they do not grant access. The rules only allow a create of a well-formed intake document.
        public const string ApiKey = "AIzaSyBvjneQ-6xFpS0SSiaUnrnB3xcsuTAY4pM", ProjectId = "metr0niks";
        /// The base URL that means "Firestore"; base + route is what a sink is handed, and FeedbackHttpSink reads the route back.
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

        /// Shrinks a base64 shot to fit; null when it cannot. Tests swap it.
        public static Func<string, int, string> Shrink = FeedbackShot.ShrinkShot;

        /// Fits a feedback body under its cap: a shot over ShotMaxBase64 is shrunk (or dropped), then the body is checked. Returns null when the
        /// body still does not fit or is not a JSON object for feedback. Other routes pass unchanged if within their cap. The body is
        /// parsed only for feedback; "shot":"..." is a plain string field written by FeedbackReport.
        public static string FitBody(string route, string body)
        {
            int cap = Cap(route);
            if (cap == 0 || body == null) return null;
            if (route == "/api/feedback") { body = FitShot(body); if (body.Length > cap) body = DropLogs(body); }
            return body.Length <= cap ? body : null;
        }

        public const string LogsDropped = "[logs dropped: the report was over the size cap]";

        /// The "logs" string (written after the context, before the shot) replaced by a short note; the body unchanged when it has none.
        public static string DropLogs(string body)
        {
            const string key = "\"logs\":\"";
            int s = body.LastIndexOf(key, StringComparison.Ordinal);
            if (s < 0) return body;
            int a = s + key.Length, e = a;
            while (e < body.Length && body[e] != '"') e += body[e] == '\\' ? 2 : 1;
            if (e >= body.Length) return body;
            return body.Substring(0, a) + LogsDropped + body.Substring(e);
        }

        static string FitShot(string body)
        {
            const string key = "\"shot\":\"";
            int s = body.LastIndexOf(key, StringComparison.Ordinal);   // the report writes shot last; a context may carry its own "shot" key earlier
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
            var j = new FeedbackJson().Obj().Key("writes").Arr().Obj();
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
    }
}
