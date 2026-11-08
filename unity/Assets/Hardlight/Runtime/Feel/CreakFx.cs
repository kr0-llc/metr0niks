using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The collapse warning, played across a chunk's creak (numbers in CreakFeel). Views only (TDD-D16): it reads the
    // sim's chunk Timer and the mech's position, and never writes either. Per creaking chunk, while it creaks:
    //   rumble   the camera holds a trauma floor, the strongest of all creaks (max, never a sum): big on or under it, small near it
    //   cracks   ink cracks spread over its top and down its faces as the timer runs out (nearest MaxShown chunks)
    //   dust     dust sifts from its underside, faster towards the drop (nearest MaxShown, within 60 m); chips drop on the groan and the snap
    //   sound    the creak plays on ChunkCreak (FeelCues); on or under it, a groan at GroanAt and a snap at SnapAt
    //   outline  on it: its top edge glows amber to red and pulses faster (steady with reduced effects); under it: the same on the street
    public sealed class CreakFx : MonoBehaviour
    {
        public const int TopLines = 4, SideLines = 4, LinesPer = TopLines + SideLines, Points = 7, MaxWarn = 2;
        public const float DustRange = 60f;
        static readonly Color Ink = HlPalette.Hex("1a1626");

        sealed class Track
        {
            public int Id; public float Prev; public float DustT; public bool Shown, Warned;
            public LineRenderer[] Lines; public Vector3[][] Path;
        }
        sealed class Warn { public GameObject Go; public LineRenderer Line; public MeshRenderer Fill; public Material Mat; public float Phase; }

        HlRunner runner; HlFeel feel; Raid seen;
        readonly List<Track> tracks = new List<Track>();
        readonly Stack<Track> freeTracks = new Stack<Track>();
        readonly Stack<LineRenderer> freeLines = new Stack<LineRenderer>();
        readonly List<(int id, float metres)> dist = new List<(int, float)>();
        readonly List<int> shown = new List<int>();
        readonly Warn[] warns = new Warn[MaxWarn];
        Material lineMat; Mesh quad; uint rng = 0x5EEDu;
        public float Rumble { get; private set; }         // the trauma floor held this frame (tests and the verifier read it)
        public int Tracked => tracks.Count;
        public int DangerCount { get; private set; }

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        public void OnSim(in HlEvent e)
        {
            if (e.Type != HlEv.ChunkCreak) return;
            var raid = runner != null ? runner.Raid : null;
            if (raid != seen) { Clear(); seen = raid; }
            if (raid == null || e.A < 0 || e.A >= raid.District.Chunks.Count) return;
            foreach (var t in tracks) if (t.Id == e.A) return;
            var tr = freeTracks.Count > 0 ? freeTracks.Pop() : new Track();
            tr.Id = e.A; tr.Prev = 0f; tr.DustT = 0.05f; tr.Shown = false; tr.Warned = false;
            tracks.Add(tr);
        }

        public void Clear()
        {
            for (int i = tracks.Count - 1; i >= 0; i--) Drop(i);
            for (int i = 0; i < MaxWarn; i++) if (warns[i] != null) warns[i].Go.SetActive(false);
            Rumble = 0f; DangerCount = 0;
        }

        void Drop(int i)
        {
            var t = tracks[i]; Hide(t); tracks.RemoveAt(i); freeTracks.Push(t);
        }

        void Hide(Track t)
        {
            if (t.Lines != null) for (int k = 0; k < t.Lines.Length; k++) if (t.Lines[k] != null) { t.Lines[k].gameObject.SetActive(false); freeLines.Push(t.Lines[k]); t.Lines[k] = null; }
            t.Shown = false;
        }

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            if (raid != seen) { Clear(); seen = raid; }          // a new raid: the old ids mean nothing in the new district
            Rumble = 0f; DangerCount = 0;
            int warnUsed = 0;
            if (raid == null || tracks.Count == 0) { HideWarns(0); return; }
            var d = raid.District;
            int me = Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1);
            var m = raid.Mechs[me];
            var feet = new Vector3(m.X, m.Y, m.Z);
            bool live = !runner.Paused && raid.State == RaidState.Playing && !m.Dead;   // a dead pilot feels no rumble and hears no warning
            bool reduced = FeelSettings.Reduced;
            float dt = Time.deltaTime;

            dist.Clear();
            for (int i = tracks.Count - 1; i >= 0; i--)
            {
                int id = tracks[i].Id;
                if (id < 0 || id >= d.Chunks.Count || d.Chunks[id].State != ChunkState.Creaking) { Drop(i); continue; }
                var c = d.Chunks[id];
                dist.Add((c.Id, CreakFeel.BoxDistance(c, feet)));
            }
            CreakFeel.Nearest(dist, CreakFeel.MaxShown, shown);

            float footR = raid.Move != null ? raid.Move.MechRadius : HlTune.MechRadius;
            for (int i = 0; i < tracks.Count; i++)
            {
                var t = tracks[i]; var c = d.Chunks[t.Id];
                float p = CreakFeel.Progress(c);
                float metres = CreakFeel.BoxDistance(c, feet);
                bool on = CreakFeel.IsOn(d, m, c.Id, footR);
                bool under = !on && CreakFeel.IsUnder(c, m);
                bool danger = on || under;
                if (danger) DangerCount++;
                if (live) Rumble = Mathf.Max(Rumble, CreakFeel.Rumble(danger, CreakFeel.Proximity(metres), p));

                if (live && danger)
                {
                    var at = new Vector3(c.CentreX, c.CentreY, c.CentreZ);
                    switch (CreakFeel.Crossed(t.Prev, p))
                    {
                        // chips only on the two beats: the shared shard floor moves twice per creak at most, to the street under the piece
                        case CreakFeel.Beat.Groan: feel.Audio.Play(Sfx.Creak, 0.9f, c.Kind == ChunkKind.Span ? 0.55f : 0.65f, at); Chips(raid, c, 2); break;
                        case CreakFeel.Beat.Snap: feel.Audio.Play(Sfx.Crack, 0.85f, 0.7f, at); Chips(raid, c, 4); break;
                    }
                }
                t.Prev = p;
                if (live && danger && !t.Warned) { t.Warned = true; if (runner.Hud != null) runner.Hud.CollapseWarning(CreakFeel.WarningLine(c.Kind, on)); }   // once per creak
                if (danger && warnUsed < MaxWarn) ShowWarn(warnUsed++, c, on ? c.MaxY + 1.08f : m.Y + 0.12f, p, reduced, dt, on);

                bool show = shown.Contains(t.Id);
                if (!show) { if (t.Shown) Hide(t); continue; }
                if (!t.Shown) Show(t, c);
                Reveal(t, CreakFeel.CrackReach(p), p);

                if (live && metres < DustRange)
                {
                    t.DustT -= dt;
                    if (t.DustT <= 0f)
                    {
                        t.DustT = CreakFeel.DustGap(p);
                        float size = Mathf.Max(c.MaxX - c.MinX, c.MaxZ - c.MinZ) * 0.5f + 1f;
                        var under0 = new Vector3(Mathf.Lerp(c.MinX, c.MaxX + 1, R()), c.MinY - 0.2f, Mathf.Lerp(c.MinZ, c.MaxZ + 1, R()));
                        feel.Bursts.Emit(Burst.Dust, under0, 1, Vector3.down * 0.8f, Mathf.Min(1.2f, size * 0.1f));
                    }
                }

            }
            HideWarns(warnUsed);
            if (Rumble > 0f && feel.CameraFx.Shake.Trauma < Rumble) feel.CameraFx.Shake.Add(Rumble - feel.CameraFx.Shake.Trauma);
        }

        // ---- cracks

        void Show(Track t, Chunk c)
        {
            if (t.Lines == null) { t.Lines = new LineRenderer[LinesPer]; t.Path = new Vector3[LinesPer][]; for (int k = 0; k < LinesPer; k++) t.Path[k] = new Vector3[Points]; }
            uint seed = (uint)(c.Id * 2654435761u) | 1u; uint s = seed;
            float Rs() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffff) / 65535f; }
            float x0 = c.MinX, x1 = c.MaxX + 1, z0 = c.MinZ, z1 = c.MaxZ + 1, top = c.MaxY + 1.06f, bottom = c.MinY;
            float cx = (x0 + x1) * 0.5f + (Rs() - 0.5f) * (x1 - x0) * 0.25f, cz = (z0 + z1) * 0.5f + (Rs() - 0.5f) * (z1 - z0) * 0.25f;
            // the top: four splits from one point near the middle out to the edges
            for (int k = 0; k < TopLines; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f + (Rs() - 0.5f) * 1.0f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float tx = dir.x > 0 ? (x1 - cx) / dir.x : dir.x < 0 ? (x0 - cx) / dir.x : 1e6f;
                float tz = dir.y > 0 ? (z1 - cz) / dir.y : dir.y < 0 ? (z0 - cz) / dir.y : 1e6f;
                float len = Mathf.Min(tx, tz) * 0.95f;
                for (int j = 0; j < Points; j++)
                {
                    float f = j / (float)(Points - 1), wob = j == 0 || j == Points - 1 ? 0f : (Rs() - 0.5f) * Mathf.Min(1.4f, len * 0.18f);
                    float px = cx + dir.x * len * f - dir.y * wob, pz = cz + dir.y * len * f + dir.x * wob;
                    t.Path[k][j] = new Vector3(Mathf.Clamp(px, x0 + 0.1f, x1 - 0.1f), top, Mathf.Clamp(pz, z0 + 0.1f, z1 - 0.1f));
                }
            }
            // the faces: one crack down each side, from the top edge, so a deck's lip and a block's wall show it too
            float h = Mathf.Max(0.8f, (c.MaxY + 1 - bottom) * (0.5f + 0.4f * Rs()));
            for (int k = 0; k < SideLines; k++)
            {
                var path = t.Path[TopLines + k];
                float along = 0.2f + 0.6f * Rs();
                for (int j = 0; j < Points; j++)
                {
                    float f = j / (float)(Points - 1), wob = j == 0 ? 0f : (Rs() - 0.5f) * 0.9f, y = c.MaxY + 1f - h * f;
                    switch (k)
                    {
                        case 0: path[j] = new Vector3(Mathf.Lerp(x0, x1, along) + wob, y, z0 - 0.06f); break;
                        case 1: path[j] = new Vector3(Mathf.Lerp(x0, x1, along) + wob, y, z1 + 0.06f); break;
                        case 2: path[j] = new Vector3(x0 - 0.06f, y, Mathf.Lerp(z0, z1, along) + wob); break;
                        default: path[j] = new Vector3(x1 + 0.06f, y, Mathf.Lerp(z0, z1, along) + wob); break;
                    }
                }
            }
            for (int k = 0; k < LinesPer; k++)
            {
                var lr = freeLines.Count > 0 ? freeLines.Pop() : NewLine();
                lr.gameObject.SetActive(true);
                lr.widthMultiplier = k < TopLines ? 0.24f : 0.18f;
                t.Lines[k] = lr;
            }
            t.Shown = true;
        }

        // Shows each crack up to `reach` of its length (the last point slides along its segment, so it grows smoothly).
        static void Reveal(Track t, float reach, float progress)
        {
            float span = reach * (Points - 1);
            int whole = Mathf.Clamp(Mathf.FloorToInt(span), 0, Points - 2);
            float frac = Mathf.Clamp01(span - whole);
            for (int k = 0; k < LinesPer; k++)
            {
                var lr = t.Lines[k]; var path = t.Path[k];
                lr.positionCount = whole + 2;
                for (int j = 0; j <= whole; j++) lr.SetPosition(j, path[j]);
                lr.SetPosition(whole + 1, Vector3.Lerp(path[whole], path[whole + 1], frac));
                lr.widthMultiplier = (k < TopLines ? 0.2f : 0.15f) * (1f + 0.5f * progress);   // the splits widen as it goes
            }
        }

        LineRenderer NewLine()
        {
            if (lineMat == null) lineMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "creak crack" };
            var lr = new GameObject("creak crack").AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false);
            lr.sharedMaterial = lineMat; lr.useWorldSpace = true; lr.numCapVertices = 1; lr.numCornerVertices = 1;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.widthCurve = new AnimationCurve(new Keyframe(0, 1f), new Keyframe(0.6f, 0.75f), new Keyframe(1, 0.25f));
            lr.startColor = lr.endColor = Ink;
            return lr;
        }

        // ---- the warning outline (and a faint fill) on the piece the mech is on, or on the street under the piece above it

        void ShowWarn(int i, Chunk c, float y, float progress, bool reduced, float dt, bool on)
        {
            var w = warns[i] ??= NewWarn();
            if (!w.Go.activeSelf) { w.Go.SetActive(true); w.Phase = 0f; }
            float x0 = c.MinX + 0.15f, x1 = c.MaxX + 0.85f, z0 = c.MinZ + 0.15f, z1 = c.MaxZ + 0.85f;
            w.Line.SetPosition(0, new Vector3(x0, y, z0)); w.Line.SetPosition(1, new Vector3(x0, y, z1));
            w.Line.SetPosition(2, new Vector3(x1, y, z1)); w.Line.SetPosition(3, new Vector3(x1, y, z0));
            // the phase advances at the current pulse rate, so the pulse quickens smoothly and never runs above PulseHzEnd
            w.Phase = CreakFeel.Advance(w.Phase, CreakFeel.PulseHz(progress, reduced), dt);
            float a = CreakFeel.WarnAlpha(w.Phase, progress, reduced);
            var col = CreakFeel.WarnColour(progress);
            var lc = col; lc.a = a;
            w.Line.startColor = w.Line.endColor = lc;
            w.Line.widthMultiplier = 0.45f + 0.2f * progress;
            w.Fill.transform.position = new Vector3((x0 + x1) * 0.5f, y - 0.02f, (z0 + z1) * 0.5f);
            w.Fill.transform.localScale = new Vector3(x1 - x0, 1f, z1 - z0);
            var fc = col; fc.a = CreakFeel.FillAlpha(progress, a, on); w.Mat.color = fc;
        }

        void HideWarns(int from) { for (int i = from; i < MaxWarn; i++) if (warns[i] != null && warns[i].Go.activeSelf) warns[i].Go.SetActive(false); }

        Warn NewWarn()
        {
            var sprite = HlShaderRefs.Find("Sprites/Default");
            var w = new Warn { Go = new GameObject("creak warning") };
            w.Go.transform.SetParent(transform, false);
            w.Line = w.Go.AddComponent<LineRenderer>(); w.Line.sharedMaterial = new Material(sprite) { name = "creak warning line" };
            w.Line.useWorldSpace = true; w.Line.loop = true; w.Line.positionCount = 4; w.Line.numCornerVertices = 2;
            w.Line.shadowCastingMode = ShadowCastingMode.Off; w.Line.receiveShadows = false;
            var fill = new GameObject("fill"); fill.transform.SetParent(w.Go.transform, false);
            fill.AddComponent<MeshFilter>().sharedMesh = Quad();
            w.Mat = new Material(sprite) { name = "creak warning fill" };
            w.Fill = fill.AddComponent<MeshRenderer>(); w.Fill.sharedMaterial = w.Mat; w.Fill.shadowCastingMode = ShadowCastingMode.Off; w.Fill.receiveShadows = false;
            return w;
        }

        Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "creak warning quad" };
            quad.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quad.RecalculateBounds();
            return quad;
        }

        // Chips off the bottom rim, landing on the street below (raid.FloorAt, as GroundTells shades it), never mid-air under a deck.
        void Chips(Raid raid, Chunk c, int n)
        {
            float cx = (c.MinX + c.MaxX + 1) * 0.5f, cz = (c.MinZ + c.MaxZ + 1) * 0.5f;
            float w = Mathf.Min(c.MaxX + 1 - c.MinX, c.MaxZ + 1 - c.MinZ);
            feel.Bursts.Floor(raid.FloorAt(cx, cz, w * 0.25f, c.MinY - 0.5f));
            feel.Bursts.Emit(Burst.Chips, Edge(c), n, Vector3.up);
        }

        void OnDestroy()
        {
            if (lineMat != null) Destroy(lineMat);
            foreach (var w in warns) if (w != null) { if (w.Line != null && w.Line.sharedMaterial != null) Destroy(w.Line.sharedMaterial); if (w.Mat != null) Destroy(w.Mat); }
            if (quad != null) Destroy(quad);
        }

        // a point on the piece's bottom rim, for the chips
        Vector3 Edge(Chunk c)
        {
            float u = R(); int side = (int)(R() * 4f) & 3;
            float x = side < 2 ? Mathf.Lerp(c.MinX, c.MaxX + 1, u) : (side == 2 ? c.MinX : c.MaxX + 1);
            float z = side < 2 ? (side == 0 ? c.MinZ : c.MaxZ + 1) : Mathf.Lerp(c.MinZ, c.MaxZ + 1, u);
            return new Vector3(x, c.MinY + 0.2f, z);
        }

        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffff) / 65535f; }
    }
}
