using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Pure numbers behind the shut-off look (Blackout, GDD-D74 to D77; game-feel GF-1, GF-2, GF-7), so the tests can read them.
    public static class OffLook
    {
        public const float WarnSeconds = 2f;                  // the last two seconds of an enemy's Off: the glyph flickers faster
        public const float MinHz = 1.5f, MaxHz = 3f;          // never above three flickers a second (the photosensitivity ceiling), whatever the setting
        public const float MinAlpha = 0.35f;                  // a flicker dims the glyph, it never blinks it out
        public const float FallCue = 1.2f;                    // the drone's fall cue (whine, spark trail) holds at least this long after the shutoff
        public const int MaxGlyphs = 24, MaxWhines = 3, MaxTrailsPerFrame = 6;
        public const float BossTrauma = 0.14f;                // a boss's resist shake: well under a Perfect (0.55)
        public const float ShudderSeconds = 0.6f, ShudderMetres = 0.35f;
        public const float TrailGap = 0.05f, SmoulderGap = 0.2f;
        public const float MinFall = 0.3f;                    // shortest span the whine is stretched over
        public const string HintKey = "hl.hint.bossResist";
        public const string HintText = "Bosses resist Blackout";

        // The boss's longest shut-off: its share of the raid's Blackout time (the sim's clamp, Raid.shutOff). Sandbox 8a: read from the raid's tune;
        // the property is the default tune's (3 s).
        public static float BossOffSeconds => BossOffSecondsOf(null);
        public static float BossOffSecondsOf(HlMoveTune tune) => HlTune.BossBlackoutFrac * (tune ?? HlMoveTune.Default).BlackoutTime;

        // The glyph shows on a living, landed enemy while the sim says it is shut off, and never on a mech (mechs are not Enemies).
        public static bool ShowGlyph(bool alive, bool dropping, float off) => alive && !dropping && off > 0f;

        // Flicker rate: still until the last two seconds, then 1.5 Hz rising to 3 Hz at the reboot. Zero with reduced effects (a static glyph).
        public static float FlickerHz(float off, bool reduced)
        {
            if (reduced || off <= 0f || off > WarnSeconds) return 0f;
            return Mathf.Lerp(MinHz, MaxHz, 1f - off / WarnSeconds);
        }

        // 1 when steady, else a smooth dim between MinAlpha and 1 on the glyph's own phase (cycles); never an on/off blink.
        public static float Alpha(float phase, float hz) => hz <= 0f ? 1f : MinAlpha + (1f - MinAlpha) * (0.5f + 0.5f * Mathf.Cos(phase * Mathf.PI * 2f));

        public static float ResistShare(float off, HlMoveTune tune = null) { float s = BossOffSecondsOf(tune); return s > 0f ? Mathf.Clamp01(off / s) : 0f; }

        public static bool IsBoss(int kind) => kind == (int)EnemyKind.Boss;

        // The first time a boss is shut off, say so once (kr0 sees the 3 s shrug and knows it is the rule).
        public static bool HintDue(bool seen, int kind) => !seen && IsBoss(kind);

        // The fall of a shut-off drone from `height` metres under the sim's gravity, speed capped at 25 m/s: seconds, for the whine's pitch.
        public static float FallTime(float height)
        {
            if (height <= 0f) return MinFall;
            const float cap = 25f; float g = HlTune.DropGravity;
            float tCap = cap / g, hCap = 0.5f * g * tCap * tCap;
            float t = height <= hCap ? Mathf.Sqrt(2f * height / g) : tCap + (height - hCap) / cap;
            return Mathf.Max(MinFall, t);
        }

        // The whine clip is 1.4 s long; stretch it over the fall so it reaches its low note as the drone lands.
        public static float WhinePitch(float clipSeconds, float fall) => Mathf.Clamp(clipSeconds / Mathf.Max(MinFall, fall), 0.6f, 3f);

        // The spark trail runs while the drone falls and then smoulders on the ground until FallCue seconds after the shutoff (the sim's fall can be shorter).
        public static bool TrailOn(float age, bool falling) => falling || age < FallCue;
        public static float TrailInterval(bool falling, bool reduced) => (falling ? TrailGap : SmoulderGap) * (reduced ? 2f : 1f);

        // The boss's shudder: a sine over ShudderSeconds that dies away; metres of sideways shake. Smaller with reduced effects.
        public static float Shudder(float age, bool reduced)
        {
            if (age < 0f || age >= ShudderSeconds) return 0f;
            float k = 1f - age / ShudderSeconds;
            return Mathf.Sin(age * 70f) * ShudderMetres * k * (reduced ? 0.3f : 1f);
        }

        // Glyph shape in glyph units (u across, v up): two broken chain links facing each other and a zigzag of static between them.
        public const int LinkPoints = 10;
        public static Vector2 LinkPoint(int side, int i)
        {
            float th = Mathf.Lerp(40f, 320f, i / (float)(LinkPoints - 1)) * Mathf.Deg2Rad;     // an oval open on the inner side
            float u = Mathf.Cos(th) * 0.5f, v = Mathf.Sin(th) * 0.36f;
            return new Vector2(side * 0.68f + (side < 0 ? u : -u), v);
        }
        static readonly Vector2[] Zig = { new Vector2(-0.2f, 0f), new Vector2(-0.08f, 0.36f), new Vector2(0.04f, -0.34f), new Vector2(0.14f, 0.32f), new Vector2(0.22f, 0f) };
        public static Vector2 ZigPoint(int i) => Zig[i];
        public static int ZigCount => Zig.Length;
    }

    // Shut-off feedback in the street, views only (TDD-D16): it reads the raid's enemies and the EnemyOff / EnemyOn / DroneDown events, never writes a rule.
    //   one shared glyph over every shut-off enemy of every kind (two broken chain links and a bar of static, ink with a pink glow, no text), steady for
    //   the window and flickering faster in its last two seconds (a dim, never a blink; static with reduced effects; all glyphs share one phase so the
    //   screen never pulses faster than 3 Hz in total); glyphs are pooled;
    //   a shut-off drone's fall: a whine pitched to the fall that is cut dead on the landing (or when the drone is gone), and a spark trail that smoulders
    //   until 1.2 s after the shutoff if the sim's fall was shorter (the rule is untouched, only the view holds on);
    //   a boss's resist: its own low note (FeelCues), a spark burst here and a shudder in BossView.
    // The dome, ring and countdown are HlBlackoutFx / HlPowerFx; none of them reads the Netsight map, so closing the map never hides them.
    public sealed class HlOffFx : MonoBehaviour
    {
        sealed class Glyph { public GameObject Root; public LineRenderer[] Ink = new LineRenderer[3], Glow = new LineRenderer[3]; public bool Used; }
        sealed class Track { public float Start, Next; public bool Falling = true, Seen; }
        sealed class Whine { public AudioSource Source; public int Id = -1; public bool Stopping, Seen; public float Until; }

        HlRunner runner; HlFeel feel; Raid testRaid;
        readonly Dictionary<int, Glyph> glyphs = new Dictionary<int, Glyph>();
        readonly Stack<Glyph> pool = new Stack<Glyph>();
        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();
        readonly List<int> drop = new List<int>();
        readonly Whine[] whines = new Whine[OffLook.MaxWhines];
        Material ink, glow; AudioClip whineClip;
        float phase, clock;
        static readonly Color InkBlack = new Color(0.015f, 0.01f, 0.04f), Pink = new Color(1f, 0.31f, 0.6f);
        readonly Vector3[] buf = new Vector3[16];

        public int ActiveGlyphs { get; private set; }
        public int Pooled => pool.Count;
        public int TrailsLastFrame { get; private set; }
        public int ActiveWhines { get { int n = 0; foreach (var w in whines) if (w.Id >= 0) n++; return n; } }
        public int Tracked => tracks.Count;

        Raid Raid => testRaid != null ? testRaid : runner != null ? runner.Raid : null;

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; Setup(); }
        // EditMode tests: a raid and no runner or feel layer (no bursts, no audio bank).
        public void InitForTest(Raid raid) { testRaid = raid; Setup(); }

        void Setup()
        {
            var sh = HlPalette.Neon; if (sh == null) sh = Shader.Find("Sprites/Default");
            ink = new Material(sh) { name = "hl off glyph ink" };
            ink.SetColor("_Back", InkBlack); ink.SetFloat("_Hum", 0f); ink.SetFloat("_Intensity", 1f);
            glow = new Material(sh) { name = "hl off glyph glow" };
            glow.SetColor("_Back", InkBlack); glow.SetFloat("_Hum", 0f); glow.SetFloat("_Intensity", 3f);
            for (int i = 0; i < whines.Length; i++)
            {
                var go = new GameObject("fall whine " + i); go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 15; s.maxDistance = 260; s.spatialBlend = 0.55f;
                whines[i] = new Whine { Source = s };
            }
        }

        void OnDestroy()
        {
            if (ink != null) DestroyImmediate(ink);
            if (glow != null) DestroyImmediate(glow);
            if (whineClip != null) DestroyImmediate(whineClip);
        }

        public void Clear()
        {
            foreach (var g in glyphs.Values) Release(g);
            glyphs.Clear(); tracks.Clear();
            foreach (var w in whines) { w.Source.Stop(); w.Id = -1; w.Stopping = false; }
            ActiveGlyphs = 0;
        }

        void Release(Glyph g) { g.Root.SetActive(false); pool.Push(g); }

        LineRenderer Line(Transform parent, string name, Material m, Color c, int count)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(parent, false); lr.sharedMaterial = m; lr.positionCount = count; lr.loop = false;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.useWorldSpace = true;
            lr.numCornerVertices = 2; lr.numCapVertices = 2; lr.alignment = LineAlignment.View;
            lr.startColor = lr.endColor = c;
            return lr;
        }

        Glyph TakeGlyph()
        {
            if (pool.Count > 0) { var p = pool.Pop(); p.Root.SetActive(true); return p; }
            var g = new Glyph { Root = new GameObject("off glyph") };
            g.Root.transform.SetParent(transform, false);
            int[] counts = { OffLook.LinkPoints, OffLook.LinkPoints, OffLook.ZigCount };
            for (int i = 0; i < 3; i++) { g.Ink[i] = Line(g.Root.transform, "ink", ink, InkBlack, counts[i]); g.Glow[i] = Line(g.Root.transform, "glow", glow, Pink, counts[i]); }
            return g;
        }

        void Spark(Vector3 at, int n, Vector3 dir, float size)
        {
            if (feel != null && feel.Bursts != null) feel.Bursts.Emit(Burst.Sparks, at, n, dir, size, Pink);
        }

        // ---- events

        public void OnSim(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.EnemyOff:
                    if (OffLook.IsBoss(e.B)) Spark(new Vector3(e.X, e.Y, e.Z), 24, Vector3.up, 1.6f);
                    else if (e.B == (int)EnemyKind.Drone) StartFall(e);
                    break;
                case HlEv.DroneDown:
                    if (tracks.TryGetValue(e.A, out var t)) t.Falling = false;
                    foreach (var w in whines) if (w.Id == e.A) w.Stopping = true;          // silence on the landing; the thud is FeelCues
                    break;
                case HlEv.EnemyOn:
                    tracks.Remove(e.A);
                    foreach (var w in whines) if (w.Id == e.A) w.Stopping = true;
                    break;
            }
        }

        void StartFall(in HlEvent e)
        {
            tracks[e.A] = new Track { Start = clock, Next = clock };
            var raid = Raid;
            Whine slot = null;
            foreach (var w in whines) if (w.Id < 0) { slot = w; break; }
            if (slot == null || raid == null) return;           // all voices busy: the trail and the thud still say it
            if (whineClip == null) whineClip = HlSynth.Build(Sfx.FallWhine);
            float floor = raid.FloorAt(e.X, e.Z, 1f, e.Y) + HlTune.DroneRadius;
            float fall = OffLook.FallTime(e.Y - floor);
            slot.Id = e.A; slot.Stopping = false; slot.Seen = true;
            var s = slot.Source; s.clip = whineClip; s.pitch = OffLook.WhinePitch(whineClip.length, fall);
            slot.Until = clock + whineClip.length / s.pitch + 0.1f;
            s.volume = 0.4f * (feel != null && feel.Audio != null ? feel.Audio.Master : HlAudio.Mixed(0.8f, HlGame.EffectsVolume)); s.transform.position = new Vector3(e.X, e.Y, e.Z); s.Play();
        }

        // ---- per frame

        void Update()
        {
            var raid = Raid; if (raid == null) return;
            var camPos = runner != null && runner.Cam != null ? runner.Cam.transform.position : Vector3.zero;
            Tick(raid, camPos, Time.unscaledTime, Time.unscaledDeltaTime, FeelSettings.Reduced);
        }

        public void Tick(Raid raid, Vector3 camPos, float now, float dt, bool reduced)
        {
            clock = now;
            foreach (var g in glyphs.Values) g.Used = false;
            foreach (var t in tracks.Values) t.Seen = false;
            foreach (var w in whines) w.Seen = false;
            // one phase for every glyph: the screen pulses at the fastest glyph's rate, never faster than 3 Hz in total
            float maxHz = 0f;
            foreach (var en in raid.Enemies) if (OffLook.ShowGlyph(en.Alive, en.Dropping, en.Off)) maxHz = Mathf.Max(maxHz, OffLook.FlickerHz(en.Off, reduced));
            phase += maxHz * dt; if (phase > 1f) phase -= 1f;
            int shown = 0, trails = 0;
            foreach (var en in raid.Enemies)
            {
                bool off = OffLook.ShowGlyph(en.Alive, en.Dropping, en.Off);
                if (off && shown < OffLook.MaxGlyphs)
                {
                    shown++;
                    if (!glyphs.TryGetValue(en.Id, out var g)) glyphs[en.Id] = g = TakeGlyph();
                    g.Used = true;
                    Place(g, en, camPos, OffLook.Alpha(phase, OffLook.FlickerHz(en.Off, reduced)));
                }
                if (en.Alive && en.Off > 0f)
                {
                    if (tracks.TryGetValue(en.Id, out var tr))
                    {
                        tr.Seen = true;
                        bool falling = tr.Falling && en.OffFall;
                        tr.Falling = falling;
                        if (OffLook.TrailOn(now - tr.Start, falling) && now >= tr.Next && trails < OffLook.MaxTrailsPerFrame)
                        {
                            trails++; tr.Next = now + OffLook.TrailInterval(falling, reduced);
                            Spark(new Vector3(en.X, en.CentreY, en.Z), falling ? 2 : 1, falling ? Vector3.up : Vector3.up * 0.5f, 0.7f);
                        }
                    }
                    foreach (var w in whines) if (w.Id == en.Id) { w.Seen = true; w.Source.transform.position = new Vector3(en.X, en.Y, en.Z); }
                }
            }
            ActiveGlyphs = shown; TrailsLastFrame = trails;
            drop.Clear();
            foreach (var kv in glyphs) if (!kv.Value.Used) drop.Add(kv.Key);
            foreach (int id in drop) { Release(glyphs[id]); glyphs.Remove(id); }
            drop.Clear();
            foreach (var kv in tracks) if (!kv.Value.Seen) drop.Add(kv.Key);          // the enemy died or left while shut off
            foreach (int id in drop) tracks.Remove(id);
            foreach (var w in whines)
            {
                if (w.Id < 0) continue;
                if (w.Stopping || !w.Seen || now > w.Until) { w.Source.volume = 0f; w.Source.Stop(); w.Id = -1; w.Stopping = false; }      // cut dead: the landing ends in silence
            }
        }

        void Place(Glyph g, Enemy en, Vector3 camPos, float alpha)
        {
            var centre = new Vector3(en.X, en.CentreY + Mathf.Max(en.H * 0.5f, en.R) + 0.5f, en.Z);
            float size = Mathf.Clamp(en.R * 0.8f, 0.7f, 3f);
            centre.y += size * 0.9f;
            var toCam = camPos - centre; float dist = toCam.magnitude; toCam = dist > 0.01f ? toCam / dist : Vector3.back;
            var right = Vector3.Cross(Vector3.up, toCam).normalized;
            for (int part = 0; part < 3; part++)
            {
                int n = part == 2 ? OffLook.ZigCount : OffLook.LinkPoints;
                for (int i = 0; i < n; i++)
                {
                    var p = part == 2 ? OffLook.ZigPoint(i) : OffLook.LinkPoint(part == 0 ? -1 : 1, i);
                    buf[i] = centre + right * (p.x * size) + Vector3.up * (p.y * size);
                }
                g.Ink[part].SetPositions(buf); g.Ink[part].widthMultiplier = Mathf.Max(0.12f, size * 0.17f) * alpha;
                for (int i = 0; i < n; i++) buf[i] += toCam * 0.12f;                  // the pink static sits just in front of its black ink
                g.Glow[part].SetPositions(buf); g.Glow[part].widthMultiplier = Mathf.Max(0.05f, size * 0.06f) * alpha;
            }
        }
    }
}
