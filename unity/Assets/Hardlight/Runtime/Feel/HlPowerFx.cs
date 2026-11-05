using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The street-side feel of the Netsight powers (M3 juice), views only. It reads the raid's Brownout circles and
    // marked pillars and the Bandwidth meter every frame, so it can never disagree with the sim:
    //   Brownout: a cyan ink ring on the ground, a dark rim ring above it, flickering static columns between them and
    //             ink puffs bleeding up from the edge, all fading out over the circle's last 2 s, a tick for the last 3 s.
    //   Structural mark: a pulsing crack glow up the pillar and a creak hum until it breaks.
    //   Bandwidth: a tick on every gain, pitched up as the meter fills.
    //   Netsight: the Tab whoosh in and out and the held-breath audio (slower, low-passed) while it is open.
    public sealed partial class HlPowerFx : MonoBehaviour
    {
        sealed class Dome { public LineRenderer Ground, Rim, Statics; public Material Mat; public float PrevT = -1, Puff; }
        sealed class Crack { public int Chunk; public LineRenderer[] Lines; }

        HlRunner runner; HlFeel feel;
        readonly List<Dome> domes = new List<Dome>();
        readonly List<Crack> cracks = new List<Crack>();
        Material crackMat;
        float prevBw = -1; bool wasOpen; float lastTick = -9;
        static readonly Color Cyan = new Color(0.27f, 0.88f, 1f), InkDark = new Color(0.05f, 0.04f, 0.12f), Hot = new Color(1f, 0.31f, 0.6f);
        const int Seg = 64, Columns = 22;
        uint rng = 4242u;

        public int ActiveDomes { get; private set; }
        public int ActiveCracks => cracks.Count;

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffff) / 65535f; }

        Material NewNeon(string name)
        {
            var m = new Material(HlPalette.Neon) { name = name };
            m.SetColor("_Back", InkDark); m.SetFloat("_Hum", 0f); m.SetFloat("_Intensity", 2.5f);
            return m;
        }

        LineRenderer Line(string name, Material m, float width, bool loop)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false); lr.sharedMaterial = m; lr.widthMultiplier = width; lr.loop = loop;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.useWorldSpace = true;
            lr.numCornerVertices = 2; lr.alignment = LineAlignment.View;
            return lr;
        }

        // The local pilot's own meter (GDD-D79): a partner's gain never ticks here. -1 with no raid.
        float LocalBw()
        {
            if (runner == null || runner.Raid == null || runner.Raid.Mechs.Count == 0) return -1;
            return runner.Raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, runner.Raid.Mechs.Count - 1)].Bw.Value;
        }

        public void Clear()
        {
            foreach (var d in domes) { Destroy(d.Ground.gameObject); Destroy(d.Rim.gameObject); Destroy(d.Statics.gameObject); Destroy(d.Mat); }
            domes.Clear();
            foreach (var c in cracks) foreach (var l in c.Lines) Destroy(l.gameObject);
            cracks.Clear(); HandClear();
            prevBw = LocalBw();
            if (feel != null && feel.Audio != null) feel.Audio.SetMarkHum(null, 0);
        }

        public void OnSim(in HlEvent e)
        {
            // a cast stamps the street too: a ring of dust in the power's colour and a spatter of ink drops where the footprint lands (the map's splat is NetsightScreen)
            if (e.Type == HlEv.PowerCast && feel != null && feel.Bursts != null && runner != null && runner.Raid != null)
            {
                var at = new Vector3(e.X, runner.Raid.FloorAt(e.X, e.Z, 1, 40) + 0.6f, e.Z);
                feel.Bursts.Emit(Burst.DustRing, at, 22, Vector3.up, 1.3f, NetsightView.ColourOf((Power)e.B));
                feel.Bursts.Emit(Burst.Sparks, at, 14, Vector3.up, 1.1f, InkDark);
            }
            HandOnSim(e);
        }

        // ---- Structural mark: jagged cracks climbing all four faces of the pillar

        void AddCrack(int id)
        {
            var d = runner.Raid.District;
            if (id < 0 || id >= d.Chunks.Count) return;
            foreach (var c0 in cracks) if (c0.Chunk == id) return;
            var c = d.Chunks[id];
            if (crackMat == null) crackMat = NewNeon("hl mark crack");
            var crack = new Crack { Chunk = id, Lines = new LineRenderer[4] };
            uint s = (uint)(id * 2654435761u + 17u);
            float y0 = c.MinY + 0.5f, y1 = c.MaxY + 1f;
            int n = Mathf.Clamp(Mathf.RoundToInt((y1 - y0) / 1.2f), 5, 28);
            for (int f = 0; f < 4; f++)
            {
                var lr = Line("mark crack " + f, crackMat, 0.22f, false);
                lr.positionCount = n + 1; lr.startColor = Hot; lr.endColor = new Color(1f, 0.8f, 0.45f);
                float u = 0.5f;
                for (int i = 0; i <= n; i++)
                {
                    s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                    u = Mathf.Clamp(u + ((s & 0xffff) / 65535f - 0.5f) * 0.45f, 0.1f, 0.9f);
                    float y = Mathf.Lerp(y0, y1, i / (float)n);
                    Vector3 p;
                    switch (f)
                    {
                        case 0: p = new Vector3(Mathf.Lerp(c.MinX, c.MaxX + 1, u), y, c.MinZ - 0.08f); break;
                        case 1: p = new Vector3(Mathf.Lerp(c.MinX, c.MaxX + 1, u), y, c.MaxZ + 1.08f); break;
                        case 2: p = new Vector3(c.MinX - 0.08f, y, Mathf.Lerp(c.MinZ, c.MaxZ + 1, u)); break;
                        default: p = new Vector3(c.MaxX + 1.08f, y, Mathf.Lerp(c.MinZ, c.MaxZ + 1, u)); break;
                    }
                    lr.SetPosition(i, p);
                }
                crack.Lines[f] = lr;
            }
            cracks.Add(crack);
        }

        void TickCracks(float t)
        {
            var d = runner.Raid.District;
            Vector3? hum = null; float humVol = 0;
            var focus = runner.Chase != null ? runner.Chase.Pivot : Vector3.zero;
            for (int i = cracks.Count - 1; i >= 0; i--)
            {
                var k = cracks[i]; var c = d.Chunks[k.Chunk];
                if (c.State == ChunkState.Falling || c.State == ChunkState.Gone)
                {
                    foreach (var l in k.Lines) Destroy(l.gameObject);
                    cracks.RemoveAt(i); continue;
                }
                var centre = new Vector3(c.CentreX, c.CentreY, c.CentreZ);
                float v = 0.55f * FeelCues.Falloff(Vector3.Distance(centre, focus));
                if (v > humVol) { humVol = v; hum = centre; }
            }
            if (crackMat != null) crackMat.SetFloat("_Intensity", 1.2f + 3.2f * PowerFx.MarkPulse(t, FeelSettings.Reduced));
            // quiet: a warning under the fight, not a sound of its own
            feel.Audio.SetMarkHum(hum, humVol * 0.5f);
        }

        // ---- Brownout

        Dome MakeDome()
        {
            var d = new Dome { Mat = NewNeon("hl brownout") };
            d.Ground = Line("brownout ground", d.Mat, 0.7f, true); d.Ground.positionCount = Seg;
            d.Rim = Line("brownout rim", d.Mat, 0.5f, true); d.Rim.positionCount = Seg;
            d.Statics = Line("brownout static", d.Mat, 0.3f, false);
            d.Ground.startColor = d.Ground.endColor = Cyan; d.Rim.startColor = d.Rim.endColor = new Color(0.62f, 0.5f, 1f);
            d.Statics.startColor = d.Statics.endColor = Cyan;
            return d;
        }

        void TickBrownouts(float t)
        {
            var raid = runner.Raid; int n = raid.Blackouts.Count; ActiveDomes = n;
            while (domes.Count < n) domes.Add(MakeDome());
            float radius = HlTune.BlackoutRadius, dt = Time.deltaTime;
            for (int i = 0; i < domes.Count; i++)
            {
                var d = domes[i]; bool on = i < n;
                d.Ground.gameObject.SetActive(on); d.Rim.gameObject.SetActive(on); d.Statics.gameObject.SetActive(on);
                if (!on) { d.PrevT = -1; continue; }
                var b = raid.Blackouts[i];
                float a = PowerFx.BrownoutAlpha(b.T, HlTune.BlackoutTime);
                float y = raid.FloorAt(b.X, b.Z, 1, 40) + 0.7f, top = y + 11f;
                float wob = FeelSettings.Reduced ? 0f : 0.35f * Mathf.Sin(t * 3f);
                for (int s = 0; s < Seg; s++)
                {
                    float ang = s * Mathf.PI * 2 / Seg, r = radius + wob * Mathf.Sin(ang * 5f + t * 2f);
                    float cx = Mathf.Cos(ang), cz = Mathf.Sin(ang);
                    d.Ground.SetPosition(s, new Vector3(b.X + cx * r, y, b.Z + cz * r));
                    d.Rim.SetPosition(s, new Vector3(b.X + cx * radius * 0.96f, top + Mathf.Sin(ang * 3f + t) * 0.8f, b.Z + cz * radius * 0.96f));
                }
                // static columns: each flickers on its own 0.15 s cell (steady with reduced effects, never a whole-screen flash)
                d.Statics.positionCount = Columns * 3;
                for (int c = 0; c < Columns; c++)
                {
                    float ang = c * Mathf.PI * 2 / Columns + 0.2f;
                    var bot = new Vector3(b.X + Mathf.Cos(ang) * radius, y, b.Z + Mathf.Sin(ang) * radius);
                    bool lit = FeelSettings.Reduced || Hash(c, (int)(t / 0.15f)) > 0.35f;
                    var tip = bot + Vector3.up * (lit ? 11f : 3f);
                    d.Statics.SetPosition(c * 3, bot); d.Statics.SetPosition(c * 3 + 1, tip); d.Statics.SetPosition(c * 3 + 2, bot);
                }
                float pulse = 0.85f + 0.15f * Mathf.Sin(t * 5f);
                d.Mat.SetFloat("_Intensity", 2.6f * a * pulse);
                d.Ground.widthMultiplier = 1.5f * a; d.Rim.widthMultiplier = 0.9f * a; d.Statics.widthMultiplier = 0.4f * a;
                // ink bleeding up the edge
                d.Puff -= dt;
                if (d.Puff <= 0 && a > 0.05f)
                {
                    d.Puff = 0.1f;
                    float ang = R() * Mathf.PI * 2;
                    feel.Bursts.Emit(Burst.Dust, new Vector3(b.X + Mathf.Cos(ang) * radius, y, b.Z + Mathf.Sin(ang) * radius), 2, Vector3.up, 3.2f * a, InkDark);
                }
                // the countdown tick, last three seconds
                if (d.PrevT >= 0 && PowerFx.TickDue(d.PrevT, b.T))
                    feel.Audio.Play(Sfx.Ping, 0.35f, 0.7f + 0.15f * Mathf.Ceil(b.T), new Vector3(b.X, y, b.Z));
                d.PrevT = b.T;
            }
        }

        static float Hash(int a, int b) { float h = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return h - Mathf.Floor(h); }

        // ---- per frame

        void Update()
        {
            if (runner == null || runner.Raid == null || feel.Audio == null) return;
            float t = Time.unscaledTime;
            TickBrownouts(t);
            TickCracks(t); HandTick(t, Time.deltaTime);
            float bw = LocalBw();
            if (prevBw >= 0 && PowerFx.Gained(prevBw, bw) && t - lastTick > 0.07f)
            {
                lastTick = t;
                feel.Audio.Play(Sfx.BwTick, 0.28f, 0.8f + bw / HlTune.BandwidthMax * 0.8f, null);
            }
            prevBw = bw;
            bool open = runner.Net != null && runner.Net.Open;
            if (open != wasOpen)
            {
                wasOpen = open;
                feel.Audio.Play(open ? Sfx.NetIn : Sfx.NetOut, 0.6f, 1f, null);
                feel.Audio.SetBreath(open);
            }
        }
    }
}
