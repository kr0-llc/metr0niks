using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hardlight.Runtime.Ui
{
    /// The ASSET-055 sequence.json of one drop-splash scene, read into plain numbers (the "game" variant, 2.5 s). Every beat, easing and
    /// value the splash plays comes from here; SplashPlayer.At turns it into a frame. Plate px: 1920 x 1080, origin top-left, y down.
    public sealed class SplashSequence
    {
        public string Scene;
        public float Duration = 2.5f, FallStart = 0.45f, FallDur = 0.15f, Impact = 0.6f;
        public float FootX, FootY, LensX, LensY;
        public Box Breaker, Dust, Rest;
        public float StretchX = 0.96f, StretchY = 1.06f; public int Afterimages = 3; public float AfterStep = 26f;
        public float SquashDur = 0.07f, SquashX = 1.07f, SquashY = 0.88f;
        public float ShadowRx = 170f, ShadowRy = 22f;
        public float RingDur = 1f, RingFrom = 70f, RingTo = 630f, RingSquashY = 0.16f; public int Puffs = 18;
        public float ShakeDur = 0.3f, ShakeX = 2.6f, ShakeY = 2.2f, PlateScale = 1f; public bool Overscan;
        public float LensDur = 0.4f, LensOuter = 110f, LensInner = 38f;
        public bool DustPunch; public float PunchX0 = 0.5f, PunchY0 = 0.6f, PunchDur = 0.2f, PunchAlphaIn = 0.06f;
        public bool Takeover; public float TakeoverAfter = 0.55f, TakeoverDur = 0.25f;
        public float ClipBottom = 950f;
        public float DarkA = 0.74f, DarkR = 8 / 255f, DarkG = 10 / 255f, DarkB = 26 / 255f, LampScale = 1.6f, LampAlpha = 0.35f, SignGlowR = 70f, SignGlowA = 0.35f;
        public readonly List<float[]> DarkLamps = new List<float[]>(), Lamps = new List<float[]>();
        public readonly List<Sign> Signs = new List<Sign>();
        public string Op = "", Name = "", Job = "", DropButton = "";
        public readonly List<Card> Cards = new List<Card>();
        public readonly List<Layer> Timeline = new List<Layer>();

        public struct Box { public float X, Y, W, H; }
        public struct Sign { public float X0, Y0, X1, Y1; public bool Cyan; }
        public sealed class Card { public string Head, HeadColor, Style, Value; }
        public sealed class Key { public float[] At, Val; public string Ease; }
        public sealed class Layer
        {
            public string Id; public float Start, Dur, RestRot, PivotX = 0.5f, PivotY = 0.5f;
            public Key Opacity, X, Y, Scale, Rot;
            public bool Kick; public float KickAfter, KickDur, KickAmp, KickFreq, KickY;
        }

        public Layer LayerOf(string id) { foreach (var l in Timeline) if (l.Id == id) return l; return null; }

        public static SplashSequence Parse(string json, string dustJson = null, string restJson = null, string variant = "game")
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var q = new SplashSequence { Scene = Str(root, "scene") };
            var v = Obj(Obj(root, "variants"), variant);
            q.Duration = F(v, "duration", 2.5f);
            var fall = Obj(v, "fall"); q.FallStart = F(fall, "start", q.FallStart); q.FallDur = F(fall, "dur", q.FallDur);
            q.Impact = F(v, "impact", q.FallStart + q.FallDur);
            var b = Obj(root, "breaker"); q.Breaker = BoxOf(Obj(b, "png"));
            var fp = Arr(b, "footPoint"); q.FootX = Num(fp[0]); q.FootY = Num(fp[1]);
            var lp = Arr(b, "lensPoint"); q.LensX = Num(lp[0]); q.LensY = Num(lp[1]);
            var beats = Obj(root, "beats");
            var fb = Obj(beats, "fall"); var st = Obj(fb, "stretch"); q.StretchX = F(st, "sx", q.StretchX); q.StretchY = F(st, "sy", q.StretchY);
            var ai = Obj(fb, "afterimages"); q.Afterimages = (int)F(ai, "count", 3); q.AfterStep = F(ai, "stepPx", 26f);
            var p1 = Obj(Obj(beats, "impactSquash"), "phase1"); q.SquashDur = F(p1, "dur", q.SquashDur);
            if (p1 != null) { q.SquashX = Num(Arr(p1, "sx")[1]); q.SquashY = Num(Arr(p1, "sy")[1]); }
            var cs = Obj(beats, "contactShadow"); q.ShadowRy = F(cs, "ry", q.ShadowRy);
            var dr = Obj(beats, "dustRing"); q.RingDur = F(dr, "dur", 1f); q.Puffs = (int)F(dr, "puffs", 18); q.RingSquashY = F(dr, "ellipseSquashY", 0.16f);
            var rp = Obj(dr, "radiusPx"); q.RingFrom = F(rp, "from", 70f); q.RingTo = F(rp, "to", 630f);
            var sh = Obj(beats, "plateShake"); q.ShakeDur = F(sh, "dur", 0.3f);
            if (sh != null && sh.ContainsKey("ampPx")) { var a = Arr(sh, "ampPx"); q.ShakeX = Num(a[0]); q.ShakeY = Num(a[1]); }
            q.Overscan = sh != null && sh.ContainsKey("overscan");
            var lf = Obj(beats, "lensFlash"); q.LensDur = F(lf, "dur", 0.4f); q.LensOuter = F(Obj(lf, "outer"), "radiusPx", 110f); q.LensInner = F(Obj(lf, "inner"), "radiusPx", 38f);
            var dp = Obj(beats, "dustPunch"); q.DustPunch = dp != null;
            if (dp != null)
            {
                var sc = Obj(dp, "scale"); q.PunchX0 = Num(Arr(sc, "x")[0]); q.PunchY0 = Num(Arr(sc, "y")[0]); q.PunchDur = F(sc, "dur", 0.2f); q.PunchAlphaIn = F(dp, "alphaIn", 0.06f);
            }
            var tk = Obj(beats, "canonTakeover"); q.Takeover = tk != null; if (tk != null) q.TakeoverDur = F(tk, "dur", 0.25f);
            var plate = Obj(root, "plate"); q.PlateScale = F(plate, "scale", 1f);
            var clip = Obj(root, "clip"); var pic = Obj(root, "picture");
            q.ClipBottom = clip != null ? Num(Arr(clip, "rect")[3]) : F(pic, "bottom", 950f);
            var dk = Obj(root, "darkness");
            if (dk != null)
            {
                Rgba(Str(dk, "color"), out q.DarkR, out q.DarkG, out q.DarkB, out q.DarkA);
                foreach (var l in Arr(dk, "lamps")) q.DarkLamps.Add(Nums(l));
                var lg = Obj(dk, "lampGlow"); q.LampScale = F(lg, "radiusScale", 1.6f); q.LampAlpha = F(lg, "alpha", 0.35f);
                var sg = Obj(dk, "signGlow"); q.SignGlowR = F(sg, "radiusPx", 70f); q.SignGlowA = F(sg, "alpha", 0.35f);
                if (dk.ContainsKey("signs")) foreach (var s in Arr(dk, "signs")) { var a = (List<object>)s; q.Signs.Add(new Sign { X0 = Num(a[0]), Y0 = Num(a[1]), X1 = Num(a[2]), Y1 = Num(a[3]), Cyan = (string)a[4] == "cyan" }); }
            }
            var amb = Obj(root, "ambient");
            if (amb != null && amb.ContainsKey("lamps")) foreach (var l in Arr(amb, "lamps")) q.Lamps.Add(Nums(l));
            else foreach (var l in q.DarkLamps) q.Lamps.Add(l);
            var tx = Obj(root, "text");
            q.Op = Str(tx, "op"); q.Name = Str(tx, "name"); q.Job = Str(tx, "job"); q.DropButton = Str(tx, "dropButton");
            foreach (var c in Arr(tx, "cards")) { var d = (Dictionary<string, object>)c; q.Cards.Add(new Card { Head = Str(d, "head"), HeadColor = Str(d, "headColor"), Style = Str(d, "card"), Value = Str(d, "value") }); }
            foreach (var o in Arr(v, "timeline"))
            {
                var d = (Dictionary<string, object>)o; var props = Obj(d, "props");
                var l = new Layer { Id = Str(d, "id"), Start = F(d, "start", 0), Dur = F(d, "dur", 0.01f), RestRot = F(d, "restRotDeg", 0) };
                l.Opacity = KeyOf(props, "opacity"); l.X = KeyOf(props, "x"); l.Y = KeyOf(props, "y"); l.Scale = KeyOf(props, "scale"); l.Rot = KeyOf(props, "rot");
                if (d.ContainsKey("pivot")) { var pv = Arr(d, "pivot"); l.PivotX = Num(pv[0]); l.PivotY = Num(pv[1]); }
                var k = Obj(d, "kick");
                if (k != null) { l.Kick = true; l.KickAfter = F(k, "after", 0.2f); l.KickDur = F(k, "dur", 0.14f); l.KickAmp = F(k, "ampPx", 7); l.KickFreq = F(k, "freqRad", 120); l.KickY = F(k, "yFactor", 0.6f); }
                q.Timeline.Add(l);
            }
            if (dustJson != null) q.Dust = BoxOf((Dictionary<string, object>)MiniJson.Parse(dustJson));
            if (restJson != null) q.Rest = BoxOf((Dictionary<string, object>)MiniJson.Parse(restJson));
            return q;
        }

        // ---- the sequence's easings ("easings": linear, outCubic = 1-(1-x)^3, inQuad = x^2) and keyframes

        public static float Ease(string name, float x)
        {
            x = x < 0f ? 0f : x > 1f ? 1f : x;
            switch (name)
            {
                case "outCubic": { float u = 1f - x; return 1f - u * u * u; }
                case "inQuad": return x * x;
                case "inCubic": return x * x * x;
                default: return x;
            }
        }

        /// The value of a keyframed prop at progress k (0..1): [progress, value] pairs, eased per segment (anim.html keyEval).
        public static float Eval(Key key, float k)
        {
            var a = key.At; var v = key.Val; int n = a.Length;
            if (k <= a[0]) return v[0];
            if (k >= a[n - 1]) return v[n - 1];
            for (int i = 1; i < n; i++) if (k <= a[i]) { float u = Ease(key.Ease, (k - a[i - 1]) / (a[i] - a[i - 1])); return v[i - 1] + (v[i] - v[i - 1]) * u; }
            return v[n - 1];
        }

        // ---- json helpers

        static Key KeyOf(Dictionary<string, object> props, string name)
        {
            var o = Obj(props, name); if (o == null) return null;
            var ks = Arr(o, "keys"); var k = new Key { At = new float[ks.Count], Val = new float[ks.Count], Ease = Str(o, "ease") ?? "linear" };
            for (int i = 0; i < ks.Count; i++) { var p = (List<object>)ks[i]; k.At[i] = Num(p[0]); k.Val[i] = Num(p[1]); }
            return k;
        }
        static Box BoxOf(Dictionary<string, object> d) => d == null ? default : new Box { X = F(d, "x", 0), Y = F(d, "y", 0), W = F(d, "w", 0), H = F(d, "h", 0) };
        static Dictionary<string, object> Obj(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var o) ? o as Dictionary<string, object> : null;
        static List<object> Arr(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var o) && o is List<object> l ? l : new List<object>();
        static string Str(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var o) ? o as string : null;
        static float F(Dictionary<string, object> d, string k, float def) => d != null && d.TryGetValue(k, out var o) && o is double x ? (float)x : def;
        static float Num(object o) => o is double x ? (float)x : 0f;
        static float[] Nums(object o) { var l = (List<object>)o; var r = new float[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = Num(l[i]); return r; }

        /// "rgba(8,10,26,0.74)" into 0..1 channels.
        static void Rgba(string s, out float r, out float g, out float b, out float a)
        {
            r = 8 / 255f; g = 10 / 255f; b = 26 / 255f; a = 0.74f;
            if (string.IsNullOrEmpty(s)) return;
            int o = s.IndexOf('('), c = s.IndexOf(')'); if (o < 0 || c < o) return;
            var p = s.Substring(o + 1, c - o - 1).Split(',');
            if (p.Length < 3) return;
            r = float.Parse(p[0], CultureInfo.InvariantCulture) / 255f; g = float.Parse(p[1], CultureInfo.InvariantCulture) / 255f; b = float.Parse(p[2], CultureInfo.InvariantCulture) / 255f;
            if (p.Length > 3) a = float.Parse(p[3], CultureInfo.InvariantCulture);
        }
    }

    /// A small JSON reader for the art package's files: objects become Dictionary<string, object>, arrays List<object>, numbers double.
    public static class MiniJson
    {
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); return v; }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("json: unexpected end");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); var k = Str(s, ref i); Ws(s, ref i);
                    if (s[i] != ':') throw new FormatException("json: ':' expected at " + i);
                    i++; d[k] = Value(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("json: ',' or '}' expected at " + i);
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException("json: ',' or ']' expected at " + i);
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == st) throw new FormatException("json: value expected at " + i);
            return double.Parse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("json: string expected at " + i);
            i++; var b = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { b.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u': b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: b.Append(e); break;
                }
            }
            i++; return b.ToString();
        }
    }
}
