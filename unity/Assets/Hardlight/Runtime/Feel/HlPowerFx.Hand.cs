using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The street-side cues of the hand's three new powers (Netsight redesign), views only, reading the raid every frame:
    //   Trace:  a sonar ring sweeps out over the street; every enemy it caught wears a lock-on (TraceMark: corner brackets and a diamond tag,
    //           over walls, in the Trace colour) that snaps on as the ring reaches it and blinks out at the end (kr0 report e6da3e19).
    //   Decoy:  a pink hologram of a mech spins above a flickering ring; when it ends it bursts into pink sparks.
    //   Supply: a call-in column of light and a dust ring where the pod will land (the pod marker and landing are HlPodFx).
    public sealed partial class HlPowerFx
    {
        sealed class Sweep { public LineRenderer Ring; public Vector3 C; public float T, Radius; }
        readonly List<Sweep> sweeps = new List<Sweep>();
        readonly List<Transform> pingMarks = new List<Transform>(), decoyHolos = new List<Transform>();
        readonly List<LineRenderer> decoyRings = new List<LineRenderer>(), supplyColumns = new List<LineRenderer>();
        readonly List<float> supplyT = new List<float>();
        Material pingMarkMat, decoyMarkMat, sweepMat, decoyRingMat, supplyMat;
        Mesh holo;
        readonly Dictionary<int, float> markSince = new Dictionary<int, float>();   // enemy id -> when its lock-on first showed (the snap)
        public int ActivePingMarks { get; private set; }
        public int ActiveDecoys { get; private set; }
        static Color TraceCol => ColorVision.ScanPath;   // was amber (kr0 report e6da3e19): the Trace signal colour, apart from State red in every mode
        static readonly Color Mint = new Color(0.55f, 1f, 0.6f);
        const int HandSeg = 48;

        Material Mark(Color c)
        {
            var m = new Material(HlShaderRefs.Find("Hardlight/NetMark")) { name = "hl hand mark" };   // ZTest Always: it shows through walls
            m.SetColor("_BaseColor", c); return m;
        }

        float waveR;
        // A pinged enemy shows once the wave front has reached it (no wave running: at once)
        bool Revealed(Enemy e, Vector3 c) { if (sweeps.Count == 0) return true; float dx = e.X - c.x, dz = e.Z - c.z; return dx * dx + dz * dz <= waveR * waveR; }

        void HandInit()
        {
            if (pingMarkMat != null) return;
            pingMarkMat = Mark(TraceCol); decoyMarkMat = Mark(Hot);
            sweepMat = NewNeon("hl ping sweep"); decoyRingMat = NewNeon("hl decoy ring"); supplyMat = NewNeon("hl supply column");
            holo = PrimitiveMeshes.Get(PrimitiveType.Cube);
        }

        void HandOnSim(in HlEvent e)
        {
            if (runner == null || runner.Raid == null) return;
            HandInit();
            switch (e.Type)
            {
                case HlEv.PingStart:
                {
                    var lr = Line("ping sweep", sweepMat, 0.9f, true); lr.positionCount = HandSeg; lr.startColor = lr.endColor = TraceCol;
                    sweeps.Add(new Sweep { Ring = lr, C = new Vector3(e.X, runner.Raid.FloorAt(e.X, e.Z, 1, 40) + 0.8f, e.Z), Radius = Mathf.Min(e.V, HlTune.PingWaveRadius) });   // the sim marks the whole district at once; the ring runs out to the wave radius and each mark shows as the front reaches it
                    break;
                }
                case HlEv.DecoyEnd:
                    if (feel != null && feel.Bursts != null) feel.Bursts.Emit(Burst.Sparks, new Vector3(e.X, e.Y + 4f, e.Z), 24, Vector3.up, 1.6f, Hot);
                    break;
                case HlEv.SupplyDropped:
                {
                    var lr = Line("supply column", supplyMat, 1.1f, false); lr.positionCount = 2; lr.startColor = lr.endColor = Mint;
                    supplyColumns.Add(lr); supplyT.Add(0.7f);
                    lr.SetPosition(0, new Vector3(e.X, e.Y, e.Z)); lr.SetPosition(1, new Vector3(e.X, e.Y + 90f, e.Z));
                    if (feel != null && feel.Bursts != null) feel.Bursts.Emit(Burst.DustRing, new Vector3(e.X, e.Y + 0.4f, e.Z), 28, Vector3.up, 1.4f, Mint);
                    break;
                }
            }
        }

        void HandClear()
        {
            foreach (var s in sweeps) if (s.Ring != null) Destroy(s.Ring.gameObject);
            sweeps.Clear();
            foreach (var t in pingMarks) if (t != null) Destroy(t.gameObject);
            pingMarks.Clear(); markSince.Clear();
            foreach (var t in decoyHolos) if (t != null) Destroy(t.gameObject);
            decoyHolos.Clear();
            foreach (var l in decoyRings) if (l != null) Destroy(l.gameObject);
            decoyRings.Clear();
            foreach (var l in supplyColumns) if (l != null) Destroy(l.gameObject);
            supplyColumns.Clear(); supplyT.Clear();
        }

        void Pool(List<Transform> pool, int n, Material m, Mesh mesh, string name)
        {
            while (pool.Count < n)
            {
                var go = new GameObject(name); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                pool.Add(go.transform);
            }
            for (int i = 0; i < pool.Count; i++) pool[i].gameObject.SetActive(i < n);
        }

        void HandTick(float t, float dt)
        {
            var raid = runner.Raid; HandInit();
            // Ping: the ink ring wave runs out from the mech (PingWaveTime), and each mark shows as the front reaches its enemy
            waveR = 0f; Vector3 waveC = sweeps.Count > 0 ? sweeps[sweeps.Count - 1].C : Vector3.zero;
            for (int i = sweeps.Count - 1; i >= 0; i--)
            {
                var s = sweeps[i]; s.T += dt; float u = Mathf.Clamp01(s.T / HlTune.PingWaveTime);
                if (u >= 1f) { Destroy(s.Ring.gameObject); sweeps.RemoveAt(i); continue; }
                float r = s.Radius * u;
                waveR = Mathf.Max(waveR, r);
                for (int k = 0; k < HandSeg; k++) { float a = k * Mathf.PI * 2 / HandSeg; s.Ring.SetPosition(k, s.C + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
                sweepMat.SetFloat("_Intensity", 2.8f * (1f - u)); s.Ring.widthMultiplier = 1.2f * (1f - u * 0.6f);
            }
            int n = 0; foreach (var e in raid.Enemies) if (e.Alive && e.Ping > 0 && Revealed(e, waveC)) n++;
            ActivePingMarks = n; Pool(pingMarks, n, pingMarkMat, TraceMark.Shape, "trace mark");
            pingMarkMat.SetColor("_BaseColor", TraceCol);   // follows Settings > Display > Colour vision
            var cam = runner.Cam; var face = cam != null ? cam.transform.rotation : Quaternion.identity;
            bool reduced = FeelSettings.Reduced;
            int k2 = 0;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive || e.Ping <= 0 || !Revealed(e, waveC)) { markSince.Remove(e.Id); continue; }
                if (!markSince.TryGetValue(e.Id, out float since)) { since = t; markSince[e.Id] = t; }
                float left = e.Ping, life = Mathf.Clamp01(e.Ping / Mathf.Max(0.01f, raid.Move.PingTime));   // the raid's tune (Sandbox 8a)
                var tr = pingMarks[k2++];
                tr.gameObject.SetActive(TraceMark.Shown(left, t, reduced));
                tr.SetPositionAndRotation(new Vector3(e.X, e.CentreY, e.Z), face);
                tr.localScale = Vector3.one * (TraceMark.Side(e.R, e.H) * TraceMark.Scale(t - since, life, reduced));
            }
            if (markSince.Count > n * 2 + 16) markSince.Clear();   // dead or untraced ids pile up only if enemies vanish mid-mark; a clear just replays a snap
            // Decoy: a spinning pink hologram over a flickering ring
            int nd = raid.Decoys.Count; ActiveDecoys = nd;
            Pool(decoyHolos, nd, decoyMarkMat, holo, "decoy hologram");
            while (decoyRings.Count < nd) { var lr = Line("decoy ring", decoyRingMat, 0.5f, true); lr.positionCount = HandSeg; lr.startColor = lr.endColor = Hot; decoyRings.Add(lr); }
            for (int i = 0; i < decoyRings.Count; i++) decoyRings[i].gameObject.SetActive(i < nd);
            for (int i = 0; i < nd; i++)
            {
                var d = raid.Decoys[i];
                float fl = FeelSettings.Reduced || Mathf.Sin(t * 37f + i) > -0.55f ? 1f : 0.35f;     // a hologram flickers; reduced effects hold it steady
                float fade = Mathf.Clamp01(d.T / 1.5f);
                float y = raid.FloorAt(d.X, d.Z, 1, 40);
                var h = decoyHolos[i];
                h.position = new Vector3(d.X, y + 5.5f + 0.4f * Mathf.Sin(t * 2f), d.Z);
                h.localScale = new Vector3(2.6f, 5f, 2.6f) * fl * (0.4f + 0.6f * fade); h.rotation = Quaternion.Euler(0, t * 70f, 0);
                var ring = decoyRings[i];
                for (int k = 0; k < HandSeg; k++) { float a = k * Mathf.PI * 2 / HandSeg; ring.SetPosition(k, new Vector3(d.X + Mathf.Cos(a) * 3.6f, y + 0.6f, d.Z + Mathf.Sin(a) * 3.6f)); }
                ring.widthMultiplier = 0.5f * fl * fade;
            }
            decoyRingMat.SetFloat("_Intensity", 2.4f);
            // Supply: the call-in column fades over 0.7 s
            for (int i = supplyColumns.Count - 1; i >= 0; i--)
            {
                supplyT[i] -= dt;
                if (supplyT[i] <= 0) { Destroy(supplyColumns[i].gameObject); supplyColumns.RemoveAt(i); supplyT.RemoveAt(i); continue; }
                supplyColumns[i].widthMultiplier = 1.4f * (supplyT[i] / 0.7f);
            }
            supplyMat.SetFloat("_Intensity", 3f);
        }
    }
}
