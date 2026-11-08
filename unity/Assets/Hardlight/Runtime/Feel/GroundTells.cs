using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Ground telegraphs for the two hits QA found were not seen coming (run 2, QA-4): the boss's slam and a street span about to fall. Views only; no rule changes.
    //   Boss slam: a red ring on the ground where the stomp lands (its hit radius, HlRoster.BossStompR) and an amber ring under the pillar it grips, for the 1.3 s tell.
    //   Collapse:  a dark dust shadow on the ground under a creaking piece's footprint, with a dust-coloured outline, for its whole creak
    //              (a span 1.2 s, any other piece 0.9 s; kr0 2026-11-07). At most MaxCreakShades at once, so a building letting go
    //              cannot push the boss's slam ring out of the pool.
    public sealed class GroundTells : MonoBehaviour
    {
        public const int MaxTells = 12, RingSegments = 48, MaxCreakShades = 6;
        public static readonly Color SlamRed = new Color(1f, 0.28f, 0.24f), PillarAmber = new Color(1f, 0.76f, 0.28f), Dust = new Color(0.82f, 0.74f, 0.6f);

        sealed class Tell
        {
            public GameObject Go; public LineRenderer Line; public MeshRenderer Shade; public Material Mat;
            public float Age, Life; public Color Colour; public float Fill; public bool Creak;
        }
        HlRunner runner; Shader sprite;
        readonly List<Tell> live = new List<Tell>();
        readonly Stack<Tell> free = new Stack<Tell>();
        Mesh quad;
        public int Active => live.Count;
        public int CreakShades { get { int n = 0; foreach (var t in live) if (t.Creak) n++; return n; } }

        public void Init(HlRunner r) { runner = r; }

        public void OnSim(in HlEvent e)
        {
            var raid = runner != null ? runner.Raid : null;
            if (raid == null) return;
            if (e.Type == HlEv.BossTell && e.B == 2)
            {
                AddRing(new Vector3(e.X, raid.FloorAt(e.X, e.Z, 1f, e.Y + 1f) + 0.2f, e.Z), HlRoster.BossStompR, SlamRed, Mathf.Max(0.3f, e.V), 0.9f);
                AddRing(new Vector3(e.X2, raid.FloorAt(e.X2, e.Z2, 1f, e.Y2) + 0.2f, e.Z2), 3.2f, PillarAmber, Mathf.Max(0.3f, e.V), 0f);
            }
            else if (e.Type == HlEv.ChunkCreak && e.A >= 0 && e.A < raid.District.Chunks.Count && CreakShades < MaxCreakShades)
            {
                var c = raid.District.Chunks[e.A];
                if (c.Kind != ChunkKind.Ground) AddShade(raid, c, CreakFeel.Total(c.Kind));
            }
        }

        Tell Take()
        {
            if (live.Count >= MaxTells) { Release(live[0]); live.RemoveAt(0); }
            Tell t;
            if (free.Count > 0) t = free.Pop();
            else
            {
                if (sprite == null) sprite = HlShaderRefs.Find("Sprites/Default");
                t = new Tell { Go = new GameObject("ground tell"), Mat = new Material(sprite) { name = "ground tell" } };
                t.Go.transform.SetParent(transform, false);
                t.Line = t.Go.AddComponent<LineRenderer>(); t.Line.sharedMaterial = new Material(sprite) { name = "ground tell line" }; t.Line.useWorldSpace = true; t.Line.loop = true; t.Line.shadowCastingMode = ShadowCastingMode.Off;
                var shade = new GameObject("shade"); shade.transform.SetParent(t.Go.transform, false);
                shade.AddComponent<MeshFilter>().sharedMesh = Quad();
                t.Shade = shade.AddComponent<MeshRenderer>(); t.Shade.sharedMaterial = t.Mat; t.Shade.shadowCastingMode = ShadowCastingMode.Off;
            }
            t.Go.SetActive(true); t.Age = 0; live.Add(t);
            return t;
        }

        Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "ground tell quad" };
            quad.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quad.RecalculateBounds();
            return quad;
        }

        void AddRing(Vector3 c, float radius, Color col, float life, float fill)
        {
            var t = Take(); t.Life = life; t.Colour = col; t.Fill = fill; t.Creak = false;
            t.Shade.gameObject.SetActive(fill > 0f);
            t.Shade.transform.position = c; t.Shade.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            t.Line.enabled = true; t.Line.positionCount = RingSegments; t.Line.widthMultiplier = 0.45f;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegments;
                t.Line.SetPosition(i, c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
            }
        }

        void AddShade(Raid raid, Chunk c, float life)
        {
            float w = c.MaxX + 1f - c.MinX, d = c.MaxZ + 1f - c.MinZ, cx = (c.MinX + c.MaxX + 1f) * 0.5f, cz = (c.MinZ + c.MaxZ + 1f) * 0.5f;
            float y = raid.FloorAt(cx, cz, Mathf.Min(w, d) * 0.25f, c.MinY - 0.5f) + 0.15f;
            var t = Take(); t.Life = life; t.Colour = Dust; t.Fill = 0.55f; t.Creak = true;
            t.Shade.gameObject.SetActive(true);
            t.Shade.transform.position = new Vector3(cx, y, cz); t.Shade.transform.localScale = new Vector3(w, 1f, d);
            t.Line.enabled = true; t.Line.positionCount = 4; t.Line.widthMultiplier = 0.35f;
            t.Line.SetPosition(0, new Vector3(cx - w / 2, y, cz - d / 2)); t.Line.SetPosition(1, new Vector3(cx - w / 2, y, cz + d / 2));
            t.Line.SetPosition(2, new Vector3(cx + w / 2, y, cz + d / 2)); t.Line.SetPosition(3, new Vector3(cx + w / 2, y, cz - d / 2));
        }

        void Release(Tell t) { t.Go.SetActive(false); free.Push(t); }

        void Update()
        {
            bool calm = FeelSettings.Reduced;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var t = live[i]; t.Age += Time.deltaTime;
                if (t.Age >= t.Life) { Release(t); live.RemoveAt(i); continue; }
                float p = t.Age / t.Life;                                         // 0..1 through the tell
                float pulse = calm ? 1f : 0.65f + 0.35f * Mathf.Sin(t.Age * (8f + 14f * p));    // it flickers faster as the hit nears
                float a = Mathf.Clamp01(p * 4f) * pulse;
                var lc = t.Colour; lc.a = Mathf.Clamp01(0.55f + 0.45f * a);
                t.Line.startColor = t.Line.endColor = lc;
                if (t.Shade.gameObject.activeSelf) { var sc = t.Colour; sc.a = t.Fill * (0.35f + 0.65f * p) * pulse; if (t.Colour == Dust) sc = new Color(0.12f, 0.1f, 0.08f, t.Fill * (0.3f + 0.7f * p)); t.Mat.color = sc; }
            }
        }
    }
}
