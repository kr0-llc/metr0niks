using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // Pure numbers behind the Blackout street cue (juice pass 2), so the tests can read them.
    public static class BlackoutLook
    {
        public const float NearBand = 16f;          // the vignette starts this far outside the edge
        public const float MaxVignette = 0.85f;     // opacity at the deepest point inside
        public const float AtEdge = 0.6f;           // opacity right on the edge
        public const int Ribs = 12, RibPoints = 9;
        public const float DomeHeight = 0.55f;      // dome height as a share of the radius

        // Screen-edge vignette from the player's distance to the circle's edge (negative = inside) and the cue alpha (PowerFx.BrownoutAlpha).
        // Continuous across the edge; deeper inside is darker; reduced effects dim it. Never opaque.
        public static float Vignette(float edgeDist, float alpha, bool reduced, float radius = HlTune.BlackoutRadius)
        {
            float k;
            if (edgeDist >= NearBand) k = 0f;
            else if (edgeDist >= 0f) { float u = 1f - edgeDist / NearBand; k = AtEdge * u * u; }
            else k = AtEdge + (MaxVignette - AtEdge) * Mathf.Clamp01(-edgeDist / Mathf.Max(0.01f, radius * 0.5f));
            k *= Mathf.Clamp01(alpha);
            return reduced ? k * 0.55f : k;
        }

        // How big the scribble over a blind enemy lamp is: scales with the enemy, never smaller than a metre.
        public static float ScribbleSize(float enemyRadius, float eliteScale = 1f) => Mathf.Max(1f, enemyRadius * 1.5f) * eliteScale;
    }

    // The Blackout cue you cannot miss from the chase camera (kr0 asked; the M3 playtest found the ring too subtle). Views only; it reads
    // the raid's circles every frame, so it cannot disagree with the sim:
    //   an ink-black dome of brush strokes round the circle (ribs, a heavy ground ring, two latitude bands) that boils a few times a second,
    //   a ragged ink vignette on the screen edge when the mech (or the camera) is inside or within sixteen metres,
    //   a black scribble over the eye lamps of every enemy the circle has shut off (Enemy.Off > 0; GDD-D76 removed the sight rule), with a static crackle
    //   the first moment each one goes dark, and a low static thump when the mech crosses the edge.
    // The old cyan ring and static columns (HlPowerFx) stay: they say "power", the dome says "here".
    public sealed class HlBlackoutFx : MonoBehaviour
    {
        sealed class Dome { public LineRenderer Ground; public LineRenderer[] Ribs, Bands; public Vector3[] Buf; }
        sealed class Scribble { public LineRenderer Line, Glow; public bool Used; }

        HlRunner runner; HlFeel feel;
        readonly List<Dome> domes = new List<Dome>();
        readonly Dictionary<int, Scribble> scribbles = new Dictionary<int, Scribble>();
        readonly List<int> drop = new List<int>();
        readonly HashSet<int> blind = new HashSet<int>();
        Material ink, glow;
        Image vignette; Texture2D vignetteTex; Sprite vignetteSprite;
        bool wasInside; float lastZap = -9;
        static readonly Color InkBlack = new Color(0.015f, 0.01f, 0.04f);
        const int Pts = 48, ScribblePts = 11;
        readonly Vector3[] ringBuf = new Vector3[Pts];
        readonly Vector3[] scribBuf = new Vector3[ScribblePts];

        public int ActiveDomes { get; private set; }
        public int BlindEnemies { get; private set; }
        public float VignetteAlpha { get; private set; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            ink = new Material(HlPalette.Neon) { name = "hl blackout ink" };
            ink.SetColor("_Back", InkBlack); ink.SetFloat("_Hum", 0f); ink.SetFloat("_Intensity", 1f);
            glow = new Material(HlPalette.Neon) { name = "hl blackout scribble" };
            glow.SetColor("_Back", InkBlack); glow.SetFloat("_Hum", 0f); glow.SetFloat("_Intensity", 3f);
            BuildVignette();
        }

        void BuildVignette()
        {
            var go = new GameObject("BlackoutVignette");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 7;     // under the feel layer (9) and the HUD
            var imgGo = new GameObject("Vignette", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(go.transform, false);
            vignette = imgGo.GetComponent<Image>(); vignette.raycastTarget = false;
            var rt = vignette.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            // a ragged ink edge: opacity rises from 0.45 to 1 of the way out to the corner, its inner border bitten by angle-keyed noise
            const int N = 128;
            vignetteTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "hl blackout vignette" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.2f, ang = Mathf.Atan2(dy, dx);
                    float rag = 0.06f * Mathf.Sin(ang * 9f + 1f) + 0.04f * Mathf.Sin(ang * 23f) + 0.03f * Mathf.Sin(ang * 51f + 2f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f + rag, 1.0f, r));
                    px[y * N + x] = new Color32((byte)(InkBlack.r * 255), (byte)(InkBlack.g * 255), (byte)(InkBlack.b * 255), (byte)(a * 255));
                }
            vignetteTex.SetPixels32(px); vignetteTex.Apply(false, true);
            vignetteSprite = Sprite.Create(vignetteTex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            vignette.sprite = vignetteSprite; vignette.color = new Color(1, 1, 1, 0);
            vignette.enabled = false;
        }

        void OnDestroy()
        {
            if (vignetteSprite != null) Destroy(vignetteSprite);
            if (vignetteTex != null) Destroy(vignetteTex);
            if (ink != null) Destroy(ink);
            if (glow != null) Destroy(glow);
        }

        LineRenderer Line(string name, float width, bool loop, int count)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false); lr.sharedMaterial = ink; lr.widthMultiplier = width; lr.loop = loop; lr.positionCount = count;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.useWorldSpace = true;
            lr.numCornerVertices = 2; lr.numCapVertices = 2; lr.alignment = LineAlignment.View;
            lr.startColor = lr.endColor = InkBlack;
            return lr;
        }

        Dome MakeDome()
        {
            var d = new Dome { Ribs = new LineRenderer[BlackoutLook.Ribs], Bands = new LineRenderer[2], Buf = new Vector3[BlackoutLook.RibPoints] };
            d.Ground = Line("blackout ground ink", 3f, true, Pts);
            for (int i = 0; i < d.Ribs.Length; i++) d.Ribs[i] = Line("blackout rib", 0.6f, false, BlackoutLook.RibPoints);
            for (int i = 0; i < d.Bands.Length; i++) d.Bands[i] = Line("blackout band", 0.5f, true, Pts);
            return d;
        }

        static void SetActive(Dome d, bool on)
        {
            d.Ground.gameObject.SetActive(on);
            foreach (var r in d.Ribs) r.gameObject.SetActive(on);
            foreach (var b in d.Bands) b.gameObject.SetActive(on);
        }

        public void Clear()
        {
            foreach (var d in domes) { Destroy(d.Ground.gameObject); foreach (var r in d.Ribs) Destroy(r.gameObject); foreach (var b in d.Bands) Destroy(b.gameObject); }
            domes.Clear();
            foreach (var s in scribbles.Values) { Destroy(s.Line.gameObject); Destroy(s.Glow.gameObject); }
            scribbles.Clear(); blind.Clear(); wasInside = false; VignetteAlpha = 0;
            if (vignette != null) vignette.enabled = false;
        }

        static float Hash(int a, int b) { float h = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return h - Mathf.Floor(h); }

        void Update()
        {
            if (runner == null || runner.Raid == null) return;
            var raid = runner.Raid; float t = Time.unscaledTime;
            int n = raid.Blackouts.Count; ActiveDomes = n;
            while (domes.Count < n) domes.Add(MakeDome());
            int boil = FeelSettings.Reduced ? 0 : (int)(t * 8f);          // the ink redraws itself eight times a second
            float R = raid.Move.BlackoutRadius, H = R * BlackoutLook.DomeHeight;   // the raid's tune (Sandbox 8a), as the sim reads it each tick
            float vig = 0f; bool inside = false;
            var m = raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)]; var camPos = runner.Cam != null ? runner.Cam.transform.position : new Vector3(m.X, m.Y, m.Z);
            for (int i = 0; i < domes.Count; i++)
            {
                var d = domes[i]; bool on = i < n;
                if (domes[i].Ground.gameObject.activeSelf != on) SetActive(d, on);
                if (!on) continue;
                var b = raid.Blackouts[i];
                float a = PowerFx.BrownoutAlpha(b.T, raid.Move.BlackoutTime);
                float y = raid.FloorAt(b.X, b.Z, 1, 40) + 0.4f;
                // ground ring, heavy
                for (int s = 0; s < Pts; s++)
                {
                    float ang = s * Mathf.PI * 2 / Pts, r = R + (Hash(s, boil) - 0.5f) * 0.9f;
                    ringBuf[s] = new Vector3(b.X + Mathf.Cos(ang) * r, y, b.Z + Mathf.Sin(ang) * r);
                }
                d.Ground.SetPositions(ringBuf); d.Ground.widthMultiplier = 2.2f * a;
                // ribs: brush strokes from the ring up and in to the apex, each its own length so the dome reads as a hand-drawn cage
                for (int k = 0; k < d.Ribs.Length; k++)
                {
                    float ang = k * Mathf.PI * 2 / d.Ribs.Length + (Hash(k, 3) - 0.5f) * 0.12f;
                    float reach = 0.55f + 0.45f * Hash(k, 17 + boil / 4);          // how far up this stroke runs
                    float cx = Mathf.Cos(ang), cz = Mathf.Sin(ang);
                    for (int p = 0; p < BlackoutLook.RibPoints; p++)
                    {
                        float e = p / (float)(BlackoutLook.RibPoints - 1) * reach * 1.25f;       // elevation, radians
                        float rr = R * Mathf.Cos(e) + (Hash(k * 31 + p, boil) - 0.5f) * 0.5f;
                        d.Buf[p] = new Vector3(b.X + cx * rr, y + Mathf.Sin(e) * H / 0.95f, b.Z + cz * rr);
                    }
                    d.Ribs[k].SetPositions(d.Buf); d.Ribs[k].widthMultiplier = (0.45f + 0.35f * Hash(k, 5)) * a * 1.0f;
                }
                // two latitude bands
                for (int bnd = 0; bnd < d.Bands.Length; bnd++)
                {
                    float e = (bnd == 0 ? 0.38f : 0.78f);
                    for (int s = 0; s < Pts; s++)
                    {
                        float ang = s * Mathf.PI * 2 / Pts, rr = R * Mathf.Cos(e) + (Hash(s + bnd * 97, boil) - 0.5f) * 0.7f;
                        ringBuf[s] = new Vector3(b.X + Mathf.Cos(ang) * rr, y + Mathf.Sin(e) * H / 0.95f, b.Z + Mathf.Sin(ang) * rr);
                    }
                    d.Bands[bnd].SetPositions(ringBuf); d.Bands[bnd].widthMultiplier = 0.55f * a;
                }
                // vignette: the nearer of the mech and the camera, whichever is deeper in
                float dm = Mathf.Sqrt((m.X - b.X) * (m.X - b.X) + (m.Z - b.Z) * (m.Z - b.Z)) - R;
                float dc = Mathf.Sqrt((camPos.x - b.X) * (camPos.x - b.X) + (camPos.z - b.Z) * (camPos.z - b.Z)) - R;
                vig = Mathf.Max(vig, BlackoutLook.Vignette(Mathf.Min(dm, dc), a, FeelSettings.Reduced, R));
                if (dm < 0f) inside = true;
            }
            TickVignette(vig, t);
            if (inside != wasInside && feel.Audio != null && raid.State == RaidState.Playing)
            {
                feel.Audio.Play(Sfx.BlackoutZap, inside ? 0.45f : 0.3f, inside ? 0.7f : 1.1f, null);
                if (inside && !FeelSettings.Reduced) feel.CameraFx.Shake.Add(0.05f);
            }
            wasInside = inside;
            TickBlind(raid, t, camPos);
        }

        void TickVignette(float target, float t)
        {
            // quick in, slower out; a faint breath inside so it is not a static frame
            VignetteAlpha = Mathf.MoveTowards(VignetteAlpha, target, Time.unscaledDeltaTime * (target > VignetteAlpha ? 3f : 1.2f));
            float breath = FeelSettings.Reduced || VignetteAlpha < 0.5f ? 1f : 0.92f + 0.08f * Mathf.Sin(t * 4f);
            bool show = VignetteAlpha > 0.01f;
            if (vignette.enabled != show) vignette.enabled = show;
            if (show) vignette.color = new Color(1, 1, 1, Mathf.Clamp01(VignetteAlpha * breath));
        }

        // A scribbled-out eye on every shut-off enemy: a zigzag of black strokes hung just in front of the lamps, facing the camera.
        void TickBlind(Raid raid, float t, Vector3 camPos)
        {
            foreach (var s in scribbles.Values) s.Used = false;
            int count = 0;
            {
                foreach (var en in raid.Enemies)
                {
                    if (!en.Alive || en.Dropping || en.Off <= 0f) continue;       // shut off by the sim, not merely inside a circle
                    count++;
                    if (!scribbles.TryGetValue(en.Id, out var sc))
                    {
                        sc = new Scribble { Line = Line("blind scribble", 0.3f, false, ScribblePts), Glow = Line("blind scribble glow", 0.1f, false, ScribblePts) };
                        sc.Glow.sharedMaterial = glow; sc.Glow.startColor = sc.Glow.endColor = new Color(1f, 0.45f, 0.7f);
                        scribbles[en.Id] = sc;
                    }
                    sc.Used = true;
                    var centre = new Vector3(en.X, en.CentreY, en.Z);
                    var toCam = camPos - centre; float dist = toCam.magnitude; toCam = dist > 0.01f ? toCam / dist : Vector3.back;
                    float size = BlackoutLook.ScribbleSize(en.R, en.Elite ? HlTune.EliteSize : 1f);
                    var at = centre + toCam * (en.R * 0.9f) + Vector3.up * (en.Kind == EnemyKind.Walker ? en.H * 0.3f : 0.2f);
                    var right = Vector3.Cross(Vector3.up, toCam).normalized;
                    int cell = FeelSettings.Reduced ? 0 : (int)(t * 12f);                  // the scribble re-scratches itself, not a flash
                    for (int p = 0; p < ScribblePts; p++)
                    {
                        float u = p / (float)(ScribblePts - 1) * 2f - 1f;
                        float v = ((p & 1) == 0 ? 0.55f : -0.55f) * (0.8f + 0.4f * Hash(p + en.Id, cell));
                        scribBuf[p] = at + right * (u * size * 0.5f) + Vector3.up * (v * size * 0.35f);
                    }
                    sc.Line.SetPositions(scribBuf);
                    sc.Line.widthMultiplier = Mathf.Max(0.3f, size * 0.24f);
                    for (int p = 0; p < ScribblePts; p++) scribBuf[p] += toCam * 0.15f;     // the pink static sits just in front of its black ink
                    sc.Glow.SetPositions(scribBuf); sc.Glow.widthMultiplier = Mathf.Max(0.12f, size * 0.08f);
                    if (blind.Add(en.Id) && feel.Audio != null && t - lastZap > 0.12f)
                    {
                        lastZap = t;
                        feel.Audio.Play(Sfx.BlackoutZap, 0.34f, 0.9f + 0.2f * Hash(en.Id, 1), centre);
                        feel.Bursts.Emit(Burst.Sparks, centre + toCam * en.R, 6, toCam, 0.8f, InkBlack);
                    }
                }
            }
            BlindEnemies = count;
            drop.Clear();
            foreach (var kv in scribbles) if (!kv.Value.Used) drop.Add(kv.Key);
            foreach (int id in drop) { Destroy(scribbles[id].Line.gameObject); Destroy(scribbles[id].Glow.gameObject); scribbles.Remove(id); blind.Remove(id); }
        }
    }
}
