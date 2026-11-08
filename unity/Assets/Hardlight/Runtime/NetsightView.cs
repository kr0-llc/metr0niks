using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.InkKit;
using Hardlight.Runtime.Ui;
using UnityEngine;
using UnityEngine.Rendering;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Netsight (M3, way A; Tab toggles it since the 2026-11-02 redesign; the paper-map pass is the juicer's): while the overlay is open the district turns into a
    // cyan hologram over a dark teal ground grid (the same chunk meshes drawn with Hardlight/Netsight) and NetsightScreen puts the board's cream frame, legend
    // and pictogram markers over it. Each standing pillar carries amber load lines to the spans it holds, a marked pillar flashes amber, and the hand's footprints
    // (Blackout, Ping, Decoy, Supply, Mark) are ink dashes on the ground that follow the cursor and stay where a power was cast. The map cursor sits on the ground
    // or a pillar; a range line runs from the casting mech to it. Reads the sim only; the powers go through PilotInput.
    public sealed class NetsightView : MonoBehaviour
    {
        public bool Open { get; private set; }
        public Vector3 Cursor;                       // the map point, world metres (set by HlInput)
        public Chunk CursorPillar => null;           // Structural mark was removed (kr0, QA fix round 1): nothing snaps
        public NetsightScreen Map { get; private set; }   // the paper-map layer (null until Init)

        Raid raid; DistrictView district; InkLook ink;
        Material netMat, amber;
        Transform root; LineRenderer loads;
        readonly List<Transform> marks = new List<Transform>();
        readonly Dictionary<Color, Material> dashMats = new Dictionary<Color, Material>();
        sealed class DashSlot { public NetsightDash D; public Color C; }
        readonly List<DashSlot> dashes = new List<DashSlot>(); int dashUsed;
        struct Footprint { public float X, Z, End; public Power P; }
        readonly List<Footprint> footprints = new List<Footprint>();          // Ping and Supply casts, kept for their time (the sim keeps only their effects)
        public static readonly Color PingColour = new Color(1f, 0.76f, 0.28f), DecoyColour = new Color(1f, 0.31f, 0.6f), SupplyColour = new Color(0.55f, 1f, 0.6f);
        readonly int[] inside = new int[Loadout.HandSize];       // enemies inside each hand footprint at the cursor (the preview's count)
        readonly Power[] handNow = new Power[Loadout.HandSize];
        HlRunner runner;
        Mesh cube;
        Color bgWas; bool fogWas;
        float reveal;                                // the hologram eases in over RevealTime instead of popping
        public const float RevealTime = 0.1f;        // kr0 2026-11-07: "it should open and close fast"; with the 0.12 s camera blend it reads as one snap
        // The street materials of every district column, kept on open and put back on close. Closing used to set Override = null and call
        // ApplyOverride, which re-meshes every column (about 0.8 s for one frame in the Editor). Restoring the kept arrays is a pointer swap.
        // A chunk that breaks, falls or lands while the map is open re-meshes its columns, so the kept arrays may be stale: then close the old way.
        readonly List<MeshRenderer> keptCols = new List<MeshRenderer>();
        readonly List<Material[]> keptMats = new List<Material[]>();
        bool gridMoved;
        public static double LastSetOpenMs { get; private set; }     // the Stopwatch on SetOpen (dev readout; a warning in the Editor past SlowSetOpenMs)
        public const double SlowSetOpenMs = 4.0;
        public const float DashLen = 3f, DashGap = 2f, DashWidth = 0.55f;
        int titleKey = int.MinValue; string title = "NETSIGHT";

        public void Init(Raid r, DistrictView d)
        {
            raid = r; district = d;
            footprints.Clear();
            if (netMat == null)
            {
                runner = GetComponentInParent<HlRunner>();
                netMat = new Material(HlShaderRefs.Find("Hardlight/Netsight")) { name = "hardlight netsight" };
                netMat.SetColor("_Base", new Color(0.02f, 0.06f, 0.08f)); netMat.SetColor("_Ground", new Color(0.03f, 0.1f, 0.12f));
                var t = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = t.GetComponent<MeshFilter>().sharedMesh; Destroy(t);
                ink = FindAnyObjectByType<InkLook>();
                root = new GameObject("netsight marks").transform; root.SetParent(transform, false);
                amber = DashMat(new Color(1f, 0.76f, 0.28f));
                loads = new GameObject("load lines").AddComponent<LineRenderer>();
                loads.transform.SetParent(root, false); loads.sharedMaterial = amber; loads.widthMultiplier = 0.5f; loads.shadowCastingMode = ShadowCastingMode.Off;
                var hud = runner != null ? runner.Hud : null;
                Map = NetsightScreen.Create(transform, hud != null ? hud.Letter : null, hud != null ? hud.Shout : null);
            }
            BuildLoadLines();
            SetOpen(false, true);
        }

        // one NetMark material per colour (flat, drawn over walls)
        Material DashMat(Color c)
        {
            if (dashMats.TryGetValue(c, out var m)) return m;
            m = new Material(HlShaderRefs.Find("Hardlight/NetMark")) { name = "netmark" }; m.SetColor("_BaseColor", c);
            return dashMats[c] = m;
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
            if (e.Type == HlEv.ChunkBroken || e.Type == HlEv.ChunkFall || e.Type == HlEv.ChunkLanded) { BuildLoadLines(); if (Open) gridMoved = true; }
            if (raid == null || Map == null) return;
            if (e.Type == HlEv.PowerCast)
            {
                var p = (Power)e.B; var at = new Vector3(e.X, raid.FloorAt(e.X, e.Z, 1, 40) + 0.8f, e.Z);
                float rad = Mathf.Max(3f, RadiusOf(p));
                Map.Cast(p, at, rad);
                if (p == Power.Supply) footprints.Add(new Footprint { X = e.X, Z = e.Z, End = Time.unscaledTime + 4f, P = p });
            }
            else if (e.Type == HlEv.PowerDenied && runner != null && e.A == runner.LocalIdx)
                Map.Denied(e.B, false);
        }

        public void SetOpen(bool open, bool force = false)
        {
            if (open == Open && !force) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Open = open;
            root.gameObject.SetActive(open);
            Map.SetOpen(open, force);
            var cam = runner != null ? runner.Cam : GetComponentInParent<HlRunner>()?.Cam;
            if (open)
            {
                reveal = 0f; netMat.SetFloat("_Reveal", 0f);
                KeepStreetMaterials();
                district.Override = netMat;
                district.ApplyOverride();                                    // with an Override set this only swaps material arrays
                if (cam != null) { bgWas = cam.backgroundColor; cam.backgroundColor = new Color(0.025f, 0.07f, 0.09f); }
                fogWas = RenderSettings.fog; RenderSettings.fog = false;
                if (ink != null) ink.netsight = 1f;
            }
            else
            {
                if (district.Override != null)
                {
                    district.Override = null;
                    if (!RestoreStreetMaterials()) district.ApplyOverride();   // stale or missing: re-mesh, the old slow path
                }
                keptCols.Clear(); keptMats.Clear(); gridMoved = false;
                if (cam != null && bgWas.a > 0) cam.backgroundColor = bgWas;
                if (fogWas) RenderSettings.fog = true;
                if (ink != null) ink.netsight = 0f;
                HideDashes(0);
            }
            LastSetOpenMs = watch.Elapsed.TotalMilliseconds;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!force && LastSetOpenMs > SlowSetOpenMs) Debug.LogWarning($"Netsight {(open ? "open" : "close")} took {LastSetOpenMs:0.0} ms (budget {SlowSetOpenMs} ms)");
#endif
        }

        // The district's column renderers (DistrictView names them "column x,z") and their street materials, before the hologram replaces them.
        void KeepStreetMaterials()
        {
            keptCols.Clear(); keptMats.Clear(); gridMoved = false;
            if (district.Override != null) return;                           // already overridden: nothing true to keep
            var t = district.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                var c = t.GetChild(i);
                if (!c.name.StartsWith("column ", System.StringComparison.Ordinal) || !c.TryGetComponent<MeshRenderer>(out var mr)) continue;
                keptCols.Add(mr); keptMats.Add(mr.sharedMaterials);
            }
        }

        bool RestoreStreetMaterials()
        {
            if (gridMoved || keptCols.Count == 0) return false;
            int cols = 0; var t = district.transform;
            for (int i = 0; i < t.childCount; i++) if (t.GetChild(i).name.StartsWith("column ", System.StringComparison.Ordinal)) cols++;
            if (cols != keptCols.Count) return false;                         // a column was made or removed while open
            for (int i = 0; i < keptCols.Count; i++) if (keptCols[i] == null || keptCols[i].sharedMaterials.Length != keptMats[i].Length) return false;
            for (int i = 0; i < keptCols.Count; i++) keptCols[i].sharedMaterials = keptMats[i];
            return true;
        }

        void SyncMarks(int n)
        {
            while (marks.Count < n)
            {
                var go = new GameObject("mark");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = cube;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = amber; mr.shadowCastingMode = ShadowCastingMode.Off;
                marks.Add(go.transform);
            }
            for (int i = 0; i < marks.Count; i++) marks[i].gameObject.SetActive(i < n);
        }

        // ---- the ground dashes

        NetsightDash Dash(Color c)
        {
            if (dashUsed >= dashes.Count) dashes.Add(new DashSlot { D = new NetsightDash(root, DashMat(c), "dash"), C = c });
            var s = dashes[dashUsed++];
            if (s.C != c) { s.C = c; s.D.Go.GetComponent<MeshRenderer>().sharedMaterial = DashMat(c); }
            return s.D;
        }
        void HideDashes(int from) { for (int i = from; i < dashes.Count; i++) dashes[i].D.Hide(); }

        public void Render()
        {
            if (!Open || raid == null) return;
            float t = Time.unscaledTime;
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            reveal = Mathf.MoveTowards(reveal, 1f, Time.unscaledDeltaTime / RevealTime);
            netMat.SetFloat("_Reveal", reveal * reveal * (3f - 2f * reveal));
            Shader.SetGlobalFloat("_HlCalm", calm ? 1f : 0f);
            var cam = runner != null && runner.Cam != null ? runner.Cam : Camera.main; if (cam == null) return;
            for (int i = 0; i < Loadout.HandSize; i++) handNow[i] = HandPower(i);
            dashUsed = 0;
            float phase = calm ? 0f : t * 1.6f;
            Map.Begin(cam, TitleFor());
            DrawHandFootprints(phase);
            DrawLivePowers(phase, t);
            // the range line from the casting mech to the cursor
            if (runner != null && runner.LocalIdx < raid.Mechs.Count && !raid.Mechs[runner.LocalIdx].Dead)
            {
                var m = raid.Mechs[runner.LocalIdx];
                var a = new Vector3(m.X, raid.FloorAt(m.X, m.Z, 1, 40) + 0.9f, m.Z); var b = new Vector3(Cursor.x, Cursor.y + 0.9f, Cursor.z);
                var cream = new Color(0.98f, 0.96f, 0.9f);
                Dash(cream).Line(a, b, 0.4f, 2.5f, 1.8f, -phase * 2f);
                float dist = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
                Map.Label((a + b) * 0.5f, dist.ToString("0") + " m", cream, 16f);
            }
            HideDashes(dashUsed);
            Map.DrawMarkers(raid, runner != null ? runner.LocalIdx : 0);
            Map.DrawStamps();
            Map.DrawCursor(Cursor + Vector3.up * 0.8f, CursorPillar != null, handNow, inside, LocalMech);
            Map.End();
        }

        string TitleFor()
        {
            int alive = 0; foreach (var e in raid.Enemies) if (e.Alive) alive++;
            int left = alive + raid.Queue.Count, key = raid.Wave * 1000 + left;
            if (key != titleKey)
            {
                titleKey = key;
                title = raid.Wave == 0 ? "NETSIGHT  ·  GET READY" : $"NETSIGHT  ·  WAVE {raid.Wave}/{RulesProfile.Default.Waves.Length}  ·  {left} LEFT";
            }
            return title;
        }

        // The hand at the cursor: Blackout and Ping are circles of their radius, Decoy the radius enemies stop at, Supply a small square for the pod, Mark the pillar ring
        // (or the range in which a pillar would snap). Each dash takes its power's colour; the chips beside the reticle carry the key, name, cost and count.
        void DrawHandFootprints(float phase)
        {
            var c = Cursor + Vector3.up * 0.6f;
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var p = handNow[i]; float rad = RadiusOf(p);
                inside[i] = 0;
                if (rad <= 0f) continue;
                var d = Dash(ColourOf(p));
                if (p == Power.Supply) d.Square(c, rad, DashWidth, 1.5f, 1f, phase); else d.Ring(c, rad, DashWidth, DashLen, DashGap, phase);
                if (p == Power.Blackout)
                    foreach (var e in raid.Enemies) if (e.Alive) { float dx = e.X - Cursor.x, dz = e.Z - Cursor.z; if (dx * dx + dz * dz <= rad * rad) inside[i]++; }
            }
        }

        // The powers still in effect: every Blackout circle, every Decoy's stop ring, each Ping and Supply for its time, each labelled with the seconds left.
        void DrawLivePowers(float phase, float now)
        {
            foreach (var b in raid.Blackouts)
            {
                float y = raid.FloorAt(b.X, b.Z, 1, 40) + 0.9f;
                Dash(ColourOf(Power.Blackout)).Ring(new Vector3(b.X, y, b.Z), HlTune.BlackoutRadius, DashWidth * 1.3f, DashLen, DashGap, -phase);
                Map.Label(new Vector3(b.X, y, b.Z + HlTune.BlackoutRadius), "BLACKOUT  " + Mathf.CeilToInt(b.T) + "s", ColourOf(Power.Blackout));
            }
            foreach (var d in raid.Decoys)
            {
                float y = raid.FloorAt(d.X, d.Z, 1, 40) + 0.9f;
                Dash(DecoyColour).Ring(new Vector3(d.X, y, d.Z), HlTune.DecoyStop, DashWidth, 1.4f, 1f, phase);
            }
            for (int i = footprints.Count - 1; i >= 0; i--)
            {
                var f = footprints[i];
                if (now >= f.End) { footprints.RemoveAt(i); continue; }
                float y = raid.FloorAt(f.X, f.Z, 1, 40) + 0.9f; var c = new Vector3(f.X, y, f.Z);
                Dash(SupplyColour).Square(c, 3f, DashWidth, 1.5f, 1f, phase);
                Map.Label(c + new Vector3(0, 0, 3f), "SUPPLY DROP", SupplyColour);
            }
        }

        // The local pilot's mech: the one whose own meter, hand and levels the map and HUD show (GDD-D79).
        public Mech LocalMech => raid.Mechs[Mathf.Clamp(runner != null ? runner.LocalIdx : 0, 0, raid.Mechs.Count - 1)];

        public Power HandPower(int slot)
        {
            if (runner == null) runner = GetComponentInParent<HlRunner>();
            if (runner == null || raid == null || runner.LocalIdx >= raid.Mechs.Count) return (Power)Loadout.DefaultHand()[slot];
            var h = raid.Mechs[runner.LocalIdx].Loadout.Hand; if (!Loadout.HandValid(h)) h = Loadout.DefaultHand();
            return (Power)h[slot];
        }

        public static Color ColourOf(Power p) => p == Power.Blackout ? new Color(0.27f, 0.88f, 1f) : p == Power.Ping ? Color.white : p == Power.Decoy ? DecoyColour : SupplyColour;
        public static float RadiusOf(Power p) => p == Power.Blackout ? HlTune.BlackoutRadius : p == Power.Decoy ? HlTune.DecoyStop : p == Power.Supply ? 3f : 0f;

        public static string Name(Power p) => p == Power.Blackout ? "BLACKOUT" : p == Power.Ping ? "PING" : p == Power.Decoy ? "DECOY" : p == Power.Supply ? "SUPPLY" : "";
        public static string Verb(Power p) => p == Power.Blackout ? "blind a circle" : p == Power.Ping ? "reveal and mark" : p == Power.Decoy ? "lure enemies" : p == Power.Supply ? "drop a pod" : "";
    }
}
