using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.Rendering;
using Metr0niks.Core;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // Netsight (M3, way A; Tab toggles it since the 2026-11-02 redesign): while the overlay is open the district turns into a cyan hologram on black (the same chunk meshes
    // drawn with Hardlight/Netsight), enemies are red heat marks, the crew pink icons, each standing pillar carries amber
    // load lines to the spans it holds, a marked pillar flashes, a Brownout shows as a ring, and the map cursor sits on
    // the ground or a pillar. The hand (three of the five powers) shows at the cursor as one footprint ring per power with its slot
    // key; a Ping lights the enemies it caught and a Decoy shows as a spinning pink hologram. Reads the sim only; the powers go through PilotInput.
    public sealed class NetsightView : MonoBehaviour
    {
        public bool Open { get; private set; }
        public Vector3 Cursor;                       // the map point, world metres (set by HlInput)
        public Chunk CursorPillar;                   // the pillar the cursor would mark, if any

        Raid raid; DistrictView district; InkLook ink;
        Material netMat, red, pink, amber, cyan, white;
        Transform root; LineRenderer loads; LineRenderer cursorRing, blackoutRing;
        readonly LineRenderer[] handRings = new LineRenderer[Loadout.HandSize];
        readonly List<Transform> heat = new List<Transform>(), crew = new List<Transform>(), marks = new List<Transform>(), podsM = new List<Transform>(), pinged = new List<Transform>(), decoyM = new List<Transform>();
        public static readonly Color PingColour = new Color(1f, 0.76f, 0.28f), DecoyColour = new Color(1f, 0.31f, 0.6f);
        readonly int[] inside = new int[Loadout.HandSize];       // enemies inside each hand footprint at the cursor (the preview's count)
        HlRunner runner; Material pingMat, decoyMat;
        Mesh sphere, cube;
        Color bgWas; bool fogWas;
        float reveal;                                // the hologram eases in over RevealTime instead of popping
        public const float RevealTime = 0.25f;

        public void Init(Raid r, DistrictView d)
        {
            raid = r; district = d;
            if (netMat == null)
            {
                runner = GetComponentInParent<HlRunner>();
                netMat = new Material(HlShaderRefs.Find("Hardlight/Netsight")) { name = "hardlight netsight" };
                var unlit = HlShaderRefs.Find("Hardlight/NetMark");
                Material M(Color c) { var m = new Material(unlit) { name = "netmark" }; m.SetColor("_BaseColor", c); return m; }
                red = M(new Color(1f, 0.2f, 0.18f)); pink = M(PInk.Pink); amber = M(new Color(1f, 0.76f, 0.28f)); cyan = M(new Color(0.27f, 0.88f, 1f)); white = M(Color.white);
                var t = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere = t.GetComponent<MeshFilter>().sharedMesh; Destroy(t);
                t = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = t.GetComponent<MeshFilter>().sharedMesh; Destroy(t);
                ink = FindAnyObjectByType<InkLook>();
                root = new GameObject("netsight marks").transform; root.SetParent(transform, false);
                loads = Line("load lines", amber, 0.5f); cursorRing = Line("cursor", white, 0.6f); blackoutRing = Line("brownout", cyan, 0.8f);
                for (int i = 0; i < handRings.Length; i++) handRings[i] = Line("hand " + (i + 1), white, 0.35f);
                pingMat = M(PingColour); decoyMat = M(DecoyColour);
            }
            BuildLoadLines();
            SetOpen(false, true);
        }

        LineRenderer Line(string name, Material m, float width)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(root, false); lr.sharedMaterial = m; lr.widthMultiplier = width; lr.shadowCastingMode = ShadowCastingMode.Off;
            return lr;
        }

        // Amber load lines from every standing pillar's cap to the centre of the spans it holds (RaidLab's Netsight view).
        void BuildLoadLines()
        {
            var pts = new List<Vector3>();
            var d = raid.District;
            foreach (var cap in d.Chunks)
            {
                if (cap.Kind != ChunkKind.Cap || cap.State != ChunkState.Standing) continue;
                foreach (var sp in d.Chunks)
                {
                    if (sp.Kind != ChunkKind.Span || sp.State != ChunkState.Standing || !sp.Holds.Contains(cap.Id)) continue;
                    foreach (int p in cap.Holds)
                    {
                        var pil = d.Chunks[p]; if (pil.State != ChunkState.Standing) continue;
                        var a = new Vector3(pil.CentreX, pil.MaxY + 1, pil.CentreZ); var b = new Vector3(sp.CentreX, sp.MaxY + 1.5f, sp.CentreZ);
                        pts.Add(a); pts.Add(b); pts.Add(a);
                    }
                }
            }
            loads.positionCount = pts.Count; loads.SetPositions(pts.ToArray());
        }

        public void OnEvent(in HlEvent e)
        {
            if (e.Type == HlEv.ChunkBroken || e.Type == HlEv.ChunkFall || e.Type == HlEv.ChunkLanded) BuildLoadLines();
        }

        public void SetOpen(bool open, bool force = false)
        {
            if (open == Open && !force) return;
            Open = open;
            root.gameObject.SetActive(open);
            var cam = GetComponentInParent<HlRunner>()?.Cam;
            if (open)
            {
                reveal = 0f; netMat.SetFloat("_Reveal", 0f);
                district.Override = netMat;
                if (cam != null) { bgWas = cam.backgroundColor; cam.backgroundColor = new Color(0.01f, 0.02f, 0.05f); }
                fogWas = RenderSettings.fog; RenderSettings.fog = false;
                if (ink != null) ink.netsight = 1f;
            }
            else
            {
                district.Override = null;
                if (cam != null && bgWas.a > 0) cam.backgroundColor = bgWas;
                if (fogWas) RenderSettings.fog = true;
                if (ink != null) ink.netsight = 0f;
            }
            district.ApplyOverride();
        }

        void Sync(List<Transform> pool, int n, Material m, Mesh mesh, float size)
        {
            while (pool.Count < n)
            {
                var go = new GameObject("mark");
                go.transform.SetParent(root, false); go.transform.localScale = Vector3.one * size;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
                pool.Add(go.transform);
            }
            for (int i = 0; i < pool.Count; i++) pool[i].gameObject.SetActive(i < n);
        }

        public void Render()
        {
            if (!Open || raid == null) return;
            float t = Time.unscaledTime;
            reveal = Mathf.MoveTowards(reveal, 1f, Time.unscaledDeltaTime / RevealTime);
            netMat.SetFloat("_Reveal", reveal * reveal * (3f - 2f * reveal));
            Shader.SetGlobalFloat("_HlCalm", Hardlight.Runtime.Feel.FeelSettings.Reduced ? 1f : 0f);
            int n = 0; foreach (var e in raid.Enemies) if (e.Alive) n++;
            Sync(heat, n, red, sphere, 5f); int k = 0;
            foreach (var e in raid.Enemies) { if (!e.Alive) continue; heat[k].position = new Vector3(e.X, e.CentreY + 2, e.Z); heat[k].localScale = Vector3.one * (e.Kind == EnemyKind.Walker ? 7f : 5f) * (e.Marked ? 1f + 0.15f * Mathf.Sin(t * 10) : 1f); k++; }
            Sync(crew, raid.Mechs.Count, pink, cube, 6f); k = 0;
            foreach (var m in raid.Mechs) { crew[k].position = new Vector3(m.X, m.Y + 14, m.Z); crew[k].rotation = Quaternion.Euler(45, t * 60, 45); k++; }
            int pm = 0; foreach (var c in raid.District.Chunks) if (c.Marked && c.State == ChunkState.Standing) pm++;
            Sync(marks, pm, amber, cube, 1f); k = 0;
            foreach (var c in raid.District.Chunks)
            {
                if (!c.Marked || c.State != ChunkState.Standing) continue;
                float f = 0.6f + 0.4f * Mathf.Sin(t * 12);
                marks[k].position = new Vector3(c.CentreX, c.CentreY, c.CentreZ); marks[k].localScale = new Vector3(3.2f, c.MaxY - c.MinY + 1.5f, 3.2f) * f; k++;
            }
            Sync(podsM, raid.Pods.Count, cyan, cube, 3f); k = 0;
            foreach (var o in raid.Pods) { podsM[k].position = new Vector3(o.X, o.Y + 2, o.Z); podsM[k].rotation = Quaternion.Euler(0, t * 90, 0); k++; }
            // the cursor: a ring on the ground, snapped to a pillar in mark range (white ring tight round it)
            CursorPillar = raid.District.NearestPillar(Cursor.x, Cursor.y, Cursor.z, HlTune.MarkRange);
            Ring(cursorRing, CursorPillar != null ? new Vector3(CursorPillar.CentreX, CursorPillar.MaxY + 1.5f, CursorPillar.CentreZ) : Cursor + Vector3.up * 0.8f, CursorPillar != null ? 3f : 5f);
            // the hand's footprints at the cursor, one ring per power, and what the cursor would catch
            DrawHand();
            // enemies a Ping caught glow amber on top of their heat mark; a Decoy is a spinning pink hologram
            int np = 0; foreach (var e in raid.Enemies) if (e.Alive && e.Ping > 0) np++;
            Sync(pinged, np, pingMat, sphere, 8f); k = 0;
            foreach (var e in raid.Enemies) { if (!e.Alive || e.Ping <= 0) continue; pinged[k].position = new Vector3(e.X, e.CentreY + 2, e.Z); pinged[k].localScale = Vector3.one * (e.Kind == EnemyKind.Walker ? 10f : 8f) * (0.9f + 0.1f * Mathf.Sin(t * 8)); k++; }
            Sync(decoyM, raid.Decoys.Count, decoyMat, cube, 7f); k = 0;
            foreach (var d in raid.Decoys) { decoyM[k].position = new Vector3(d.X, d.Y + 10, d.Z); decoyM[k].rotation = Quaternion.Euler(45, -t * 90, 45); k++; }
            // the newest Brownout as a ring
            if (raid.Blackouts.Count > 0) { var b = raid.Blackouts[raid.Blackouts.Count - 1]; blackoutRing.enabled = true; Ring(blackoutRing, new Vector3(b.X, raid.FloorAt(b.X, b.Z, 1, 40) + 1f, b.Z), HlTune.BlackoutRadius); }
            else blackoutRing.enabled = false;
        }

        // The hand's footprints: Blackout and Ping are circles of their radius, Decoy is the radius enemies stop at, Supply a small square for the pod,
        // Structural mark the pillar ring already drawn. Each ring takes its power's colour; the labels (slot key, name, cost) are drawn in OnGUI.
        public Power HandPower(int slot)
        {
            if (runner == null) runner = GetComponentInParent<HlRunner>();
            if (runner == null || raid == null || runner.LocalIdx >= raid.Mechs.Count) return (Power)Loadout.DefaultHand()[slot];
            var h = raid.Mechs[runner.LocalIdx].Loadout.Hand; if (!Loadout.HandValid(h)) h = Loadout.DefaultHand();
            return (Power)h[slot];
        }

        public static Color ColourOf(Power p) => p == Power.Blackout ? new Color(0.27f, 0.88f, 1f) : p == Power.StructuralMark ? new Color(1f, 0.76f, 0.28f) : p == Power.Ping ? Color.white : p == Power.Decoy ? DecoyColour : new Color(0.55f, 1f, 0.6f);
        public static float RadiusOf(Power p) => p == Power.Blackout ? HlTune.BlackoutRadius : p == Power.Ping ? HlTune.PingRadius : p == Power.Decoy ? HlTune.DecoyStop : p == Power.Supply ? 3f : 0f;

        void DrawHand()
        {
            var c = Cursor + Vector3.up * 0.6f;
            for (int i = 0; i < handRings.Length; i++)
            {
                var p = HandPower(i); float rad = RadiusOf(p);
                handRings[i].enabled = rad > 0f;
                inside[i] = 0;
                if (rad <= 0f) continue;
                handRings[i].startColor = handRings[i].endColor = ColourOf(p);
                if (p == Power.Supply) Square(handRings[i], c, rad); else Ring(handRings[i], c, rad);
                if (p == Power.Blackout || p == Power.Ping)
                    foreach (var e in raid.Enemies) if (e.Alive) { float dx = e.X - Cursor.x, dz = e.Z - Cursor.z; if (dx * dx + dz * dz <= rad * rad) inside[i]++; }
            }
        }

        static void Square(LineRenderer lr, Vector3 c, float h)
        {
            lr.loop = true; lr.positionCount = 4;
            lr.SetPosition(0, c + new Vector3(-h, 0, -h)); lr.SetPosition(1, c + new Vector3(-h, 0, h)); lr.SetPosition(2, c + new Vector3(h, 0, h)); lr.SetPosition(3, c + new Vector3(h, 0, -h));
        }

        // Slot labels next to the cursor: "1  BLACKOUT 40  (3 inside)", dim when the meter is short.
        void OnGUI()
        {
            if (!Open || raid == null || reveal < 0.6f) return;
            var cam = runner != null && runner.Cam != null ? runner.Cam : Camera.main; if (cam == null) return;
            var sp = cam.WorldToScreenPoint(Cursor);
            if (sp.z <= 0) return;
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float x = sp.x / scale + 36f, y = (Screen.height - sp.y) / scale - 30f;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var p = HandPower(i); float cost = Bandwidth.Cost(p);
                bool can = raid.Bandwidth.Value + 1e-4f >= cost;
                string text = $"{i + 1}  {Name(p)}  {cost:0}" + (inside[i] > 0 ? $"   ({inside[i]} inside)" : "");
                var col = ColourOf(p); col.a = can ? 1f : 0.45f;
                style.normal.textColor = Color.black; GUI.Label(new Rect(x + 1, y + i * 20 + 1, 420, 22), text, style);
                style.normal.textColor = col; GUI.Label(new Rect(x, y + i * 20, 420, 22), text, style);
            }
        }

        public static string Name(Power p) => p == Power.Blackout ? "BLACKOUT" : p == Power.StructuralMark ? "STRUCTURAL MARK" : p == Power.Ping ? "PING" : p == Power.Decoy ? "DECOY" : p == Power.Supply ? "SUPPLY" : "";
        public static string Verb(Power p) => p == Power.Blackout ? "blind a circle" : p == Power.StructuralMark ? "weaken a pillar" : p == Power.Ping ? "reveal and mark" : p == Power.Decoy ? "lure enemies" : p == Power.Supply ? "drop a pod" : "";

        static void Ring(LineRenderer lr, Vector3 c, float r)
        {
            lr.loop = true; lr.positionCount = 40;
            for (int i = 0; i < 40; i++) { float a = i * Mathf.PI * 2 / 40; lr.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
        }
    }
}
