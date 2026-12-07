namespace Metr0niks.Feedback
{
    // The body POSTed to /api/feedback (the intake: Firestore intake/{id}, or serve.mjs). Engine-free. surface is the game id, so the existing
    // intake and the desk's surface filter keep working; source tags where it came from, so feedback/routes.json can route it to the owning
    // thread (tools/web/feedback-route.mjs). context is the scene's own JSON object, passed through as is; logs is the scrubbed session log
    // (FeedbackLogs, left out when empty); shot is a base64 JPEG (older builds: PNG) or "", written last (FeedbackFirestore.FitShot reads it from the end).
    public struct FeedbackReport
    {
        public const int MaxText = 500;

        public string Game, Scene, Build, Level, Platform, Uid, Kind, Text, SystemText, Context, Shot, Logs;
        public bool Marked, IncludeShot;

        public static string Trim(string text)
        {
            text = text ?? "";
            return text.Length > MaxText ? text.Substring(0, MaxText) : text;
        }

        /// A context is kept only when it looks like a JSON object; anything else is left out (a broken hook must not break the body).
        public static bool IsObject(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            string t = json.Trim();
            return t.Length >= 2 && t[0] == '{' && t[t.Length - 1] == '}';
        }

        public string ToJson()
        {
            var j = new FeedbackJson().Obj();
            j.Prop("build", Build ?? "").Prop("uid", Uid ?? "").Prop("surface", Game ?? "");
            j.Key("source").Obj().Prop("game", Game ?? "").Prop("scene", Scene ?? "").Prop("build", Build ?? "").Prop("level", Level ?? "").Prop("platform", Platform ?? "").EndObj();
            j.Prop("kind", Kind ?? "").Prop("text", Trim(Text)).Prop("marked", Marked && IncludeShot).Prop("includeShot", IncludeShot);
            j.Prop("system", SystemText ?? "");
            if (IsObject(Context)) j.Key("context").Raw(Context.Trim());
            if (!string.IsNullOrEmpty(Logs)) j.Prop("logs", Logs);
            j.Prop("shot", IncludeShot ? Shot ?? "" : "");
            return j.EndObj().ToString();
        }
    }
}
