using UnityEngine;

namespace SailOut
{
    // J-2: the Uplink mission's beats, view only. SoUplinkMission calls in with where and when; nothing here changes a rule, a number or a timing in the mission.
    // Everything is pooled and built once (pads, flares, shock rings, lamps, streaks, one zone arc); no per-frame allocation. SoDroneFx.Reduced drops shake, big flares and the light flashes.
    public class SoUplinkFx : MonoBehaviour
    {
        static readonly Color Pink = new Color(1f, 0.31f, 0.6f), Cyan = new Color(0.36f, 0.95f, 1f), Green = new Color(0.35f, 1f, 0.55f), Red = new Color(1f, 0.16f, 0.2f);
        const int Arc = 96;

        SoMech mech; SoChaseCam chase; Material lineMat;
        bool Reduced => SoDroneFx.Reduced;

        public void Init(SoMech m)
        {
            mech = m; chase = m && m.View ? m.View.GetComponent<SoChaseCam>() : null;
            if (lineMat) return;
            SoUi.Styles();
            lineMat = new Material(Shader.Find("Sprites/Default"));
            for (int i = 0; i < flares.Length; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>());
                g.name = "flare"; g.transform.SetParent(transform, false); g.layer = 2;
                var r = g.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mt = new Material(lineMat); r.sharedMaterial = mt; g.SetActive(false);
                flares[i] = new Flare { T = g.transform, M = mt };
            }
            for (int i = 0; i < shocks.Length; i++) shocks[i] = new Shock { R = NewLine(transform, "shock", 65, false) };
            for (int i = 0; i < lamps.Length; i++)
            {
                var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(transform, false);
                l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false; lamps[i] = new Lamp { L = l };
            }
            for (int i = 0; i < streaks.Length; i++) streaks[i] = new Streak { R = NewLine(transform, "response streak", 2, false) };
            charge = NewLine(transform, "zone charge arc", Arc + 1, false); charge.widthMultiplier = 1.7f; charge.sortingOrder = 2; charge.enabled = false;
            dash = new Texture2D(8, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < 8; i++) dash.SetPixel(i, 0, new Color(1f, 1f, 1f, i < 5 ? 1f : 0.25f));
            dash.Apply();
        }

        LineRenderer NewLine(Transform parent, string name, int pts, bool local)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = pts; lr.useWorldSpace = !local; lr.sharedMaterial = lineMat; lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.enabled = false;
            return lr;
        }

        static float EaseOut(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u); }

        // ---------------------------------------------------------------- pads: a progress ring on each console's pad

        sealed class Pad { public LineRenderer Base, Fill; public Vector3[] Pts; public Color C; public float K; public bool Hold, Lit, Done, Hidden; public int N; }
        readonly Pad[] pads = new Pad[8]; int padN;

        // Registers a ring of this radius on the pad under root; returns its index (-1 when full).
        public int AddPad(Transform root, float radius, Color c)
        {
            if (padN >= pads.Length) return -1;
            var p = new Pad { C = c, Pts = new Vector3[Arc + 1] };
            for (int i = 0; i <= Arc; i++) { float a = Mathf.PI * 0.5f - i / (float)Arc * Mathf.PI * 2f; p.Pts[i] = new Vector3(Mathf.Cos(a) * radius, 0.3f, Mathf.Sin(a) * radius); }
            p.Base = NewLine(root, "pad ring", Arc + 1, true); p.Base.SetPositions(p.Pts); p.Base.widthMultiplier = 0.4f;
            p.Fill = NewLine(root, "pad fill", Arc + 1, true); p.Fill.widthMultiplier = 1.1f; p.Fill.sortingOrder = 1;
            p.Base.enabled = true;
            pads[padN] = p; return padN++;
        }

        public void ClearPads() { for (int i = 0; i < padN; i++) pads[i] = null; padN = 0; segs = null; }

        // k 0..1 progress, holding = a living mech is holding E on it, lit = it is the live goal (else dim).
        public void PadSet(int i, float k, bool holding, bool lit)
        {
            if (i < 0 || i >= padN || pads[i] == null) return;
            var p = pads[i]; p.K = k; p.Hold = holding; p.Lit = lit;
        }
        public void PadDone(int i) { if (i >= 0 && i < padN && pads[i] != null) { pads[i].Done = true; pads[i].K = 1f; pads[i].Hold = false; } }
        public void PadHide(int i) { if (i >= 0 && i < padN && pads[i] != null) { pads[i].Hidden = true; pads[i].Base.enabled = false; pads[i].Fill.enabled = false; } }

        void StepPads(float t)
        {
            for (int i = 0; i < padN; i++)
            {
                var p = pads[i]; if (p == null || !p.Base) continue;
                if (p.Hidden) continue;
                var c = p.Done ? Green : p.C;
                float pulse = p.Hold ? 0.5f + 0.5f * Mathf.Sin(t * (10f + 12f * p.K)) : 0f;
                float ba = p.Done ? 0.3f : p.Lit ? 0.55f + 0.35f * pulse : 0.2f;
                p.Base.startColor = p.Base.endColor = new Color(c.r, c.g, c.b, ba);
                p.Base.widthMultiplier = p.Hold ? 0.4f + 0.35f * pulse : 0.4f;
                int n = p.K <= 0.001f ? 0 : Mathf.Clamp(Mathf.RoundToInt(p.K * Arc) + 1, 2, Arc + 1);
                if (n != p.N) { p.N = n; if (n > 0) { p.Fill.positionCount = n; p.Fill.SetPositions(p.Pts); } }
                p.Fill.enabled = n > 0 && p.Base.enabled;
                if (n > 0)
                {
                    var f = Color.Lerp(c, Color.white, p.Done ? 0.1f : 0.55f + 0.4f * pulse);
                    p.Fill.startColor = p.Fill.endColor = f;
                    p.Fill.widthMultiplier = p.Hold ? 1.1f + 0.5f * pulse : 1.1f;
                }
            }
        }

        // ---------------------------------------------------------------- the terminal's segments pop on each splice

        sealed class Seg { public Renderer R; public Vector3 Base; public Color To; public float T = 9f; }
        Seg[] segs;

        public void SetSegments(Renderer[] rs)
        {
            segs = new Seg[rs.Length];
            for (int i = 0; i < rs.Length; i++) segs[i] = new Seg { R = rs[i], Base = rs[i].transform.localScale };
        }

        // Call after the mission set the segment's colour: that colour is where the pop settles.
        public void SegPop(int i)
        {
            if (segs == null || i < 0 || i >= segs.Length || !segs[i].R) return;
            var s = segs[i]; s.To = s.R.sharedMaterial.color; s.T = 0f;
        }

        void StepSegs(float dt)
        {
            if (segs == null) return;
            foreach (var s in segs)
            {
                if (s.T >= 0.45f || !s.R) continue;
                s.T += dt; float k = Mathf.Clamp01(s.T / 0.45f);
                float pop = Mathf.Sin(Mathf.PI * k) * (Reduced ? 0.25f : 0.7f);
                s.R.transform.localScale = new Vector3(s.Base.x * (1f + pop * 0.5f), s.Base.y * (1f + pop), s.Base.z * (1f + pop * 0.5f));
                s.R.sharedMaterial.color = Color.Lerp(Color.white, s.To, EaseOut(k));
            }
        }

        // ---------------------------------------------------------------- flares (a beam that flares and collapses, or surges), shock rings, lamps

        sealed class Flare { public Transform T; public Material M; public Vector3 At; public Color C; public float Age, Dur; public int Kind; public bool Live; }
        readonly Flare[] flares = new Flare[4]; int flareAt;
        sealed class Shock { public LineRenderer R; public Vector3 At; public Color C; public float Age, Dur, R1, W; public bool Live; }
        readonly Shock[] shocks = new Shock[6]; int shockAt;
        sealed class Lamp { public Light L; public float T, Life, Peak; }
        readonly Lamp[] lamps = new Lamp[4]; int lampAt;

        void StartFlare(Vector3 at, Color c, int kind, float dur)
        {
            var f = flares[flareAt++ % flares.Length];
            f.At = at; f.C = c; f.Kind = kind; f.Age = 0f; f.Dur = dur; f.Live = true; f.T.gameObject.SetActive(true);
        }

        void StartShock(Vector3 at, Color c, float r1, float dur, float width)
        {
            var s = shocks[shockAt++ % shocks.Length];
            s.At = at; s.C = c; s.R1 = r1; s.Dur = dur; s.W = width; s.Age = 0f; s.Live = true; s.R.enabled = true;
        }

        void Glow(Vector3 at, Color c, float peak, float range, float life)
        {
            if (Reduced) peak *= 0.4f;
            var l = lamps[lampAt++ % lamps.Length];
            l.L.transform.position = at; l.L.color = c; l.L.range = range; l.Peak = peak; l.Life = life; l.T = 0f; l.L.intensity = peak; l.L.enabled = true;
        }

        void Kick(float pitch, float shake)
        {
            if (!chase) return;
            chase.Punch(pitch, 0f);
            if (!Reduced && shake > 0f) chase.Shake(shake, 0.2f);
        }

        void StepFx(float dt)
        {
            foreach (var f in flares)
            {
                if (!f.Live) continue;
                f.Age += dt; float k = f.Age / f.Dur;
                if (k >= 1f) { f.Live = false; f.T.gameObject.SetActive(false); continue; }
                float w, h, a;
                if (f.Kind == 0)   // collapse: flare up in 25%, then fall into the relay
                {
                    if (k < 0.25f) { float u = k / 0.25f; w = Mathf.Lerp(2.2f, 5.5f, u); h = Mathf.Lerp(30f, 75f, u); a = 1f; }
                    else { float u = (k - 0.25f) / 0.75f; w = Mathf.Lerp(5.5f, 0.4f, u * u); h = Mathf.Lerp(75f, 0.3f, u * (2f - u)); a = 1f - u * u; }
                }
                else   // surge: swell wide and tall, then thin out
                {
                    float u = EaseOut(k); w = Mathf.Lerp(2.2f, 9f, u); h = Mathf.Lerp(30f, 100f, u); a = 1f - k * k;
                }
                if (Reduced) { w = Mathf.Min(w, 3.2f); a *= 0.5f; }
                f.T.position = f.At + Vector3.up * h; f.T.localScale = new Vector3(w, h, w);
                var c = Color.Lerp(Color.white, f.C, Mathf.Clamp01(k * 2.5f)); c.a = a * 0.8f; f.M.color = c;
            }
            foreach (var s in shocks)
            {
                if (!s.Live) continue;
                s.Age += dt; float k = s.Age / s.Dur;
                if (k >= 1f) { s.Live = false; s.R.enabled = false; continue; }
                float r = s.R1 * EaseOut(k);
                for (int i = 0; i <= 64; i++)
                {
                    float an = i / 64f * Mathf.PI * 2f;
                    var p = new Vector3(s.At.x + Mathf.Cos(an) * r, s.At.y + 2f, s.At.z + Mathf.Sin(an) * r);
                    float y = s.At.y;
                    if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var h, 90f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore)) y = h.point.y;
                    s.R.SetPosition(i, new Vector3(p.x, y + 0.4f, p.z));
                }
                var c = Color.Lerp(Color.white, s.C, Mathf.Clamp01(k * 3f)); c.a = 1f - k;
                s.R.startColor = s.R.endColor = c; s.R.widthMultiplier = s.W * (1f - k * 0.6f);
            }
            foreach (var l in lamps)
            {
                if (!l.L.enabled) continue;
                l.T += dt; float k = 1f - l.T / l.Life;
                if (k <= 0f) l.L.enabled = false; else l.L.intensity = l.Peak * k * k;
            }
            foreach (var s in streaks)
            {
                if (!s.Live) continue;
                s.Age += dt; float u = s.Age / s.Dur;
                if (u >= 1f)
                {
                    s.Live = false; s.R.enabled = false;
                    StartShock(s.To, Red, 9f, 0.5f, 0.6f); Glow(s.To + Vector3.up * 2f, Red, 8f, 24f, 0.35f);
                    continue;
                }
                float head = u * u, tail = Mathf.Max(0f, u - 0.22f); tail *= tail;
                s.R.SetPosition(0, Vector3.LerpUnclamped(s.From, s.To, tail)); s.R.SetPosition(1, Vector3.LerpUnclamped(s.From, s.To, head));
                s.R.startColor = new Color(1f, 0.16f, 0.2f, 0f); s.R.endColor = new Color(1f, 0.55f, 0.55f, Mathf.Clamp01(u * 4f));
            }
        }

        // ---------------------------------------------------------------- response inbound: a red streak down the sky toward the landing estimate

        sealed class Streak { public LineRenderer R; public Vector3 From, To; public float Age, Dur; public bool Live; }
        readonly Streak[] streaks = new Streak[3]; int streakAt;

        // The landing is 60 to 100 m from the pilot toward the next goal (SoDrones picks the exact spot as it lands); the marker aims at the middle of that band.
        void Inbound(Vector3 pilot, Vector3 goal)
        {
            var dir = goal - pilot; dir.y = 0f;
            dir = dir.sqrMagnitude < 1f ? (mech ? mech.transform.forward : Vector3.forward) : dir.normalized;
            var s = streaks[streakAt++ % streaks.Length];
            s.To = pilot + dir * 80f + Vector3.up * 6f; s.From = s.To + Vector3.up * 150f - dir * 55f;
            s.Age = 0f; s.Dur = SoDrones.FirstDrop; s.Live = true; s.R.widthMultiplier = Reduced ? 0.7f : 1.1f; s.R.enabled = true;
        }

        // ---------------------------------------------------------------- beats

        // A relay was spliced (n of total; relay is its 1-based number).
        public void Spliced(Vector3 at, int relay, int n, int total, Vector3 pilot, Vector3 goal)
        {
            StartFlare(at, Cyan, 0, 0.55f); StartShock(at, Cyan, 14f, 0.6f, 0.9f); Glow(at + Vector3.up * 3f, Cyan, 14f, 30f, 0.4f);
            SoDroneFx.Get().Impact(at + Vector3.up * 0.8f, Vector3.up, false);
            Kick(1.1f, 0.12f);
            Inbound(pilot, goal);
            Banner($"RELAY {relay} SPLICED · RESPONSE INBOUND", $"{n} OF {total} RELAYS", Cyan);
        }

        public void Activated(Vector3 at)
        {
            StartFlare(at, Pink, 1, 1.1f); StartShock(at, Pink, 22f, 0.9f, 1.3f); Glow(at + Vector3.up * 5f, Pink, 22f, 40f, 0.7f);
            SoDroneFx.Get().Impact(at + Vector3.up * 1f, Vector3.up, false);
            Kick(1.6f, 0.18f);
            Banner("UPLINK ACTIVATED · HOLD THE ZONE", "STAY INSIDE THE RING TO CHARGE", Pink);
        }

        public void Taken(Vector3 at, float zoneMax, float cascade)
        {
            taken = true;
            StartShock(at, Pink, zoneMax, cascade, 2.2f); StartFlare(at, Pink, 1, 1.4f); Glow(at + Vector3.up * 6f, Pink, 24f, 50f, 0.9f);
            Kick(1.8f, 0.22f);
            Banner("UPL<color=#ff4f9a>1</color>NK TAKEN", "THE SIGNAL IS KREW NOW · ENTER TO EXTRACT", Pink);
        }

        public void ResetAll()
        {
            taken = false; ring = null; if (charge) charge.enabled = false;
            foreach (var f in flares) if (f != null) { f.Live = false; f.T.gameObject.SetActive(false); }
            foreach (var s in shocks) if (s != null) { s.Live = false; s.R.enabled = false; }
            foreach (var s in streaks) if (s != null) { s.Live = false; s.R.enabled = false; }
            foreach (var l in lamps) if (l != null) l.L.enabled = false;
            qN = 0; cur = null;
        }

        // ---------------------------------------------------------------- the zone ring: a dashed edge that scrolls, pulses with Bell-E inside, dims outside, and the charge arc on top

        LineRenderer ring, charge; Texture2D dash; bool taken;

        public void DecorateRing(LineRenderer r)
        {
            ring = r; r.textureMode = LineTextureMode.Tile; r.sortingOrder = 0;
            r.sharedMaterial.mainTexture = dash; r.sharedMaterial.mainTextureScale = new Vector2(0.5f, 1f);
            taken = false; charge.enabled = false;
        }

        // pts: the ring's 97 points (the first repeated at the end), already on the ground. Called each frame while the zone is up.
        public void ZoneFrame(Vector3[] pts, bool grown, bool inside, float chargeK)
        {
            if (!ring) return;
            float t = Time.time; Color c; float w;
            if (!grown) { c = new Color(Pink.r, Pink.g, Pink.b, 0.7f + 0.2f * Mathf.Sin(t * 5f)); w = 0.9f; }
            else if (inside) { float s = 0.5f + 0.5f * Mathf.Sin(t * 6f); var q = Color.Lerp(Pink, Color.white, 0.3f * s); c = new Color(q.r, q.g, q.b, 0.8f + 0.2f * s); w = 0.9f + 0.55f * s; }
            else { c = new Color(0.7f, 0.45f, 0.58f, 0.3f); w = 0.6f; }
            ring.startColor = ring.endColor = c; ring.widthMultiplier = w;
            int n = chargeK <= 0.002f ? 0 : Mathf.Clamp(Mathf.RoundToInt(chargeK * Arc) + 1, 2, Arc + 1);
            charge.enabled = n > 0;
            if (n > 0)
            {
                charge.positionCount = n; charge.SetPositions(pts);
                float s = grown && inside ? 0.5f + 0.5f * Mathf.Sin(t * 9f) : 0f;
                var q = Color.Lerp(Color.white, Pink, 0.25f); q.a = grown && !inside ? 0.55f : 1f;
                charge.startColor = charge.endColor = q; charge.widthMultiplier = 1.6f + 0.5f * s;
            }
        }

        // 100%: the whole arc stays, pink and white, pulsing.
        public void ZoneFull(Vector3[] pts)
        {
            if (!charge) return;
            charge.positionCount = Arc + 1; charge.SetPositions(pts); charge.enabled = true;
        }

        void StepRing(float t)
        {
            if (!ring) return;
            ring.sharedMaterial.mainTextureOffset = new Vector2(-t * 0.6f, 0f);
            if (taken)
            {
                float s = 0.5f + 0.5f * Mathf.Sin(t * 4f);
                ring.startColor = ring.endColor = new Color(1f, Mathf.Lerp(0.31f, 0.8f, s), Mathf.Lerp(0.6f, 0.9f, s), 0.9f); ring.widthMultiplier = 1f + 0.4f * s;
                charge.startColor = charge.endColor = Color.Lerp(Color.white, Pink, 0.3f + 0.4f * s); charge.widthMultiplier = 1.7f + 0.4f * s;
            }
        }

        // ---------------------------------------------------------------- banners: paper cards under the objective strip, easing in and out

        struct Msg { public string A, B; public Color C; public float W; }
        readonly Msg[] queue = new Msg[4]; int qN;
        Msg? cur; float bT; const float BannerSecs = 2.8f, BIn = 0.25f, BOut = 0.4f;
        GUIStyle bTitle, bSub;

        public void Banner(string title, string sub, Color accent)
        {
            Styles();
            var m = new Msg { A = title, B = sub, C = accent, W = Mathf.Max(560f, bTitle.CalcSize(new GUIContent(title)).x + 90f) };
            if (cur == null) { cur = m; bT = 0f; return; }
            if (qN < queue.Length) queue[qN++] = m;
            else { queue[queue.Length - 1] = m; }
            if (bT < BannerSecs - BOut) bT = Mathf.Max(bT, BannerSecs - BOut - 0.9f);   // a waiting banner shortens the one on screen
        }

        void Styles()
        {
            if (bTitle != null) return;
            SoUi.Styles();
            bTitle = new GUIStyle(SoUi.Label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            bSub = new GUIStyle(SoUi.Small) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        }

        void StepBanner(float dt)
        {
            if (cur == null) return;
            bT += dt;
            if (bT < BannerSecs) return;
            if (qN > 0) { cur = queue[0]; for (int i = 1; i < qN; i++) queue[i - 1] = queue[i]; qN--; bT = 0f; }
            else cur = null;
        }

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            if (lineMat == null) return;
            float dt = Time.unscaledDeltaTime;
            StepPads(Time.time); StepSegs(Time.deltaTime); StepFx(Time.deltaTime); StepRing(Time.time); StepBanner(dt);
        }

        void OnGUI()
        {
            if (cur == null) return;
            var m = cur.Value;
            float sc = Mathf.Max(1f, Screen.height / 1080f);
            var keep = GUI.matrix; var keepC = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float w = Screen.width / sc;
            float tin = Mathf.Clamp01(bT / BIn), tout = Mathf.Clamp01((BannerSecs - bT) / BOut);
            float back = 1f + 1.2f * Mathf.Pow(tin - 1f, 3f) + 0.6f * Mathf.Pow(tin - 1f, 2f);   // ease out with a small overshoot
            float a = Mathf.Min(EaseOut(tin), tout * tout);
            float y = 176f + (1f - Mathf.Min(back, 1.08f)) * -36f - (1f - tout) * 14f;
            var r = new Rect(w * 0.5f - m.W * 0.5f, y, m.W, 84f);
            GUI.color = new Color(1f, 1f, 1f, a);
            SoUi.Card(r);
            SoUi.Fill(new Rect(r.x, r.y, 12f, r.height), m.C);
            SoUi.Fill(new Rect(r.xMax - 12f, r.y, 12f, r.height), m.C);
            GUI.Label(new Rect(r.x, r.y + 6f, r.width, 48f), m.A, bTitle);
            GUI.Label(new Rect(r.x, r.y + 54f, r.width, 24f), m.B, bSub);
            GUI.matrix = keep; GUI.color = keepC;
        }
    }
}
