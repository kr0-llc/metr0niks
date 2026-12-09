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
    // and pictogram markers over it. Each standing pillar carries slate load lines to the spans it holds, a marked pillar flashes amber, and the hand's footprints
    // (Blackout, Ping, Decoy, Supply, Mark) are ink dashes on the ground that follow the cursor and stay where a power was cast. The map cursor sits on the ground
    // or a pillar; a range line runs from the casting mech to it. Reads the sim only; the powers go through PilotInput.
    public sealed partial class NetsightView : MonoBehaviour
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
        public const float RevealTime = 0.06f;       // kr0 2026-11-07: "it should open and close fast"; 2026-11-11 "faster": done with the 0.06 s blend
        // The hologram goes on the district's columns through ColumnSwap, not DistrictView.Override: closing with Override = null re-meshed
        // every column (about 0.8 s for one frame in the Editor). The swap puts the kept street materials back, and a column the district
        // re-meshes while the map is open (a chunk broke, fell or landed) is re-kept and re-holo'd in LateUpdate, so the close never re-meshes.
        readonly ColumnSwap swap = new ColumnSwap();
        public static double LastSetOpenMs { get; private set; }     // the Stopwatch on SetOpen (dev readout; a warning in the Editor past SlowSetOpenMs)
        public const double SlowSetOpenMs = 4.0;
        public const float DashLen = 3f, DashGap = 2f, DashWidth = 0.55f;
        long titleKey = long.MinValue; string title = "NETSIGHT";

        public void Init(Raid r, DistrictView d)
        {
            raid = r; district = d;
            footprints.Clear(); TraceIntel.Reset();
            if (netMat == null)
            {
                runner = GetComponentInParent<HlRunner>();
                netMat = HlShaderRefs.NewMaterial("Hardlight/Netsight", "hardlight netsight");   // null when the shader is missing: no hologram, no crash
                if (netMat != null) { netMat.SetColor("_Base", new Color(0.02f, 0.06f, 0.08f)); netMat.SetColor("_Ground", new Color(0.03f, 0.1f, 0.12f)); }
                var t = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = t.GetComponent<MeshFilter>().sharedMesh; Destroy(t);
                ink = FindAnyObjectByType<InkLook>();
                root = new GameObject("netsight marks").transform; root.SetParent(transform, false);
                amber = DashMat(new Color(1f, 0.76f, 0.28f));
                loads = new GameObject("load lines").AddComponent<LineRenderer>();
                loads.transform.SetParent(root, false); loads.sharedMaterial = DashMat(LoadColour); loads.widthMultiplier = 0.5f; loads.shadowCastingMode = ShadowCastingMode.Off;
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
            m = HlShaderRefs.NewMaterial("Hardlight/NetMark", "netmark"); if (m != null) m.SetColor("_BaseColor", c);   // null: the dash draws nothing
            return dashMats[c] = m;
        }

        /// The load lines' colour: slate (art palette detail wash #8a93a3), not amber: on this map amber means a State vault or an Elite (game-feel r2 GF-3).
        public static readonly Color LoadColour = new Color(0.541f, 0.576f, 0.639f);

        // Slate load lines from every standing pillar's cap to the centre of the spans it holds (RaidLab's Netsight view).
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
            if (raid == null || Map == null) return;
            if (e.Type == HlEv.PowerCast)
            {
                var p = (Power)e.B; var at = new Vector3(e.X, raid.FloorAt(e.X, e.Z, 1, 40) + 0.8f, e.Z);
                float rad = Mathf.Max(3f, RadiusOf(p, raid.Move));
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
                reveal = 0f;
                if (netMat != null) netMat.SetFloat("_Reveal", 0f);
                swap.Begin(district.transform, netMat);   // ColumnSwap refuses a material it cannot draw (HlShaderRefs.Drawable)
                if (cam != null) { bgWas = cam.backgroundColor; cam.backgroundColor = new Color(0.025f, 0.07f, 0.09f); }
                fogWas = RenderSettings.fog; RenderSettings.fog = false;
                if (ink != null) ink.netsight = 1f;
            }
            else
            {
                swap.End();
                if (cam != null && bgWas.a > 0) cam.backgroundColor = bgWas;
                if (fogWas) RenderSettings.fog = true;
                if (ink != null) ink.netsight = 0f;
                HideDashes(0);
                if (VisionOpen) ApplyVisionLook(true);   // GDD-D267: back to vision, if it is still on
            }
            LastSetOpenMs = watch.Elapsed.TotalMilliseconds;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!force && LastSetOpenMs > SlowSetOpenMs) Debug.LogWarning($"Netsight {(open ? "open" : "close")} took {LastSetOpenMs:0.0} ms (budget {SlowSetOpenMs} ms)");
#endif
        }

        // A column the district re-meshed this frame came back with its street materials: keep those, put the hologram on again (before the frame draws).
        void LateUpdate() { if (Open || VisionOpen) swap.Sync(); }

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
            if (!Open) { RenderVision(); return; }   // GDD-D267: Netsight vision draws in the street view (NetsightView.Vision.cs)
            if (raid == null) return;
            float t = Time.unscaledTime;
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            reveal = Mathf.MoveTowards(reveal, 1f, Time.unscaledDeltaTime / RevealTime);
            if (netMat != null) netMat.SetFloat("_Reveal", reveal * reveal * (3f - 2f * reveal));
            Shader.SetGlobalFloat("_HlCalm", calm ? 1f : 0f);
            var cam = runner != null && runner.Cam != null ? runner.Cam : Camera.main; if (cam == null) return;
            for (int i = 0; i < Loadout.HandSize; i++) handNow[i] = HandPower(i);
            dashUsed = 0;
            float phase = calm ? 0f : t * 1.6f;
            Map.Begin(cam, TitleFor());
            { var kb = UnityEngine.InputSystem.Keyboard.current; if (kb != null && kb[KeyMap.Current.Get(Act.Legend)].wasPressedThisFrame && !Metr0niks.Feedback.FeedbackModal.OwnsKeys && !(HlGame.DevConsoleOpen != null && HlGame.DevConsoleOpen())) Map.ToggleLegend(); }   // P3-2: letters typed into the dev console never fold the legend   // L folds the legend out and back (UI S4)
            Map.SetCastSlots(Ui.PlayerWords.CastSlots(LocalMech != null ? LocalMech.Loadout : null));
            DrawHandFootprints(phase);
            DrawLivePowers(phase, t);
            if (!raid.FlFirstLook) DrawHazards(phase);   // GDD-D206 GF-4: the crew hazards and the Decoy / Blackout overlap note (NetsightView.Hazards.cs)
            DrawExtract(cam, phase);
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
            Map.DrawCursor(Cursor + Vector3.up * 0.8f, CursorPillar != null, handNow, inside, LocalMech, raid.Move);
            Map.End();
        }

        string titleLine;
        string TitleFor()
        {
            if (Ui.ObjectiveStrip.Owns(raid))
            {   // GDD-D211 (S4 review M1): the map's title is the objective strip's line (kept strings: rebuilt only when the line changes)
                var line = Ui.ObjectiveStrip.Line(raid);
                if (!ReferenceEquals(line, titleLine) || titleKey != -7) { titleLine = line; titleKey = -7; title = Title(raid); }
                return title;
            }
            int left = raid.Phase == ExtractPhase.Waves ? HudText.Left(raid) : 0;
            long key = raid.Wave * 1000L + left + (int)raid.Phase * 1000000L + (raid.Choosing ? 10000000L : 0);
            if (key != titleKey) { titleKey = key; title = Title(raid); }
            return title;
        }

        /// The map's title tab: the HUD's own wave line in waves 1 to 4 (HudText.WaveLine, one source: WAVE n/4 · k LEFT, never the old n/5,
        /// S2 review M3; the HUD hides its line while the map is open, so the map carries it, S3 review M1), GET READY before the first wave,
        /// then the Uplink beat. Pure.
        public static string Title(Raid raid)
        {
            if (raid == null) return "NETSIGHT";
            if (Ui.ObjectiveStrip.Owns(raid)) { var line = Ui.ObjectiveStrip.Line(raid); return line != null ? "NETSIGHT  ·  " + ExtractHud.Printable(line) : "NETSIGHT"; }   // GDD-D211: the strip's one line
            if (raid.Choosing) return "NETSIGHT  ·  " + ExtractHud.Ready;
            if (raid.Phase == ExtractPhase.Approach) return "NETSIGHT  ·  " + ExtractHud.GetTo;
            if (raid.Phase == ExtractPhase.Charge) return "NETSIGHT  ·  " + ExtractHud.HoldZone;
            var wave = HudText.WaveLine(raid);
            return wave != null ? "NETSIGHT  ·  " + wave : "NETSIGHT";
        }

        // The hand at the cursor: Blackout and Ping are circles of their radius, Decoy the radius enemies stop at, Supply a small square for the pod, Mark the pillar ring
        // (or the range in which a pillar would snap). Each dash takes its power's colour; the chips beside the reticle carry the key, name, cost and count.
        void DrawHandFootprints(float phase)
        {
            var c = Cursor + Vector3.up * 0.6f;
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var p = handNow[i]; float rad = RadiusOf(p, raid.Move);
                inside[i] = 0;
                if (rad <= 0f) continue;
                var d = Dash(ColourOf(p));
                if (p == Power.Supply) d.Square(c, rad, DashWidth, 1.5f, 1f, phase); else d.Ring(c, rad, DashWidth, DashLen, DashGap, phase);
                inside[i] = CatchCount(raid, p, Cursor);
            }
        }

        // The powers still in effect: every Blackout circle, every Decoy's stop ring, each Ping and Supply for its time, each labelled with the seconds left.
        void DrawLivePowers(float phase, float now)
        {
            foreach (var b in raid.Blackouts)
            {
                float y = raid.FloorAt(b.X, b.Z, 1, 40) + 0.9f;
                Dash(ColourOf(Power.Blackout)).Ring(new Vector3(b.X, y, b.Z), raid.Move.BlackoutRadius, DashWidth * 1.3f, DashLen, DashGap, -phase);
                Map.Label(new Vector3(b.X, y, b.Z + raid.Move.BlackoutRadius), "BLACKOUT  " + Mathf.CeilToInt(b.T) + "s", ColourOf(Power.Blackout));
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

        // ---- the extraction point on the map (GDD-D101, D103): the uplink terminal as a small dashed square (its reach) while it waits, then the
        // zone as a cyan dashed ring growing with Raid.ZoneR; the Route from my mech to it as a dashed line, the beacon pictogram standing over
        // it and a label with the distance (or the charge). From the point lighting to the end.
        public static readonly Color ExtractColour = new Color(0.27f, 0.88f, 1f);
        public const float PictoHeight = 18f, PictoSize = 12f;
        SpriteRenderer picto; int extractKey = int.MinValue; string extractLabel = "";
        public bool ExtractDrawn { get; private set; }
        /// The zone ring's radius as last drawn (0: the terminal's square, no zone yet).
        public float ZoneRingDrawn { get; private set; }

        /// The map's label over the point, in the HUD's words (one name, Uplink): the distance while it waits, HACKED under the boss, the charge
        /// while it runs, UPLINK READY at the prompt.
        public static string ExtractLabel(Raid r, Mech m)
        {
            if (r.Choosing || r.Phase >= ExtractPhase.Choose) return ExtractHud.Ready;
            if (r.ChargedHold) return ExtractHud.BossStrip(r) == ExtractHud.DropElite ? ExtractHud.ChargedElite : ExtractHud.ChargedText;   // GDD-D112: full, the boss lives
            if (r.Charging) return $"{ExtractHud.HoldZone}  ·  {ExtractHud.Percent(r.Charge)}%";
            if (r.Phase == ExtractPhase.Boss) return "UPLINK  ·  HACKED";
            return $"UPLINK  ·  {ExtractHud.Metres(r, m):0} m";
        }

        void DrawExtract(Camera cam, float phase)
        {
            ExtractDrawn = !raid.FlFirstLook && (raid.Phase != ExtractPhase.Waves || (raid.Spec != null && raid.Spec.Kind == RaidKind.Uplink));   // kr0 2026-12-02: First Light's first Netsight look shows the cameras alone. QA 2026-12-02: an Uplink raid shows its terminal and the distance from the drop
            if (picto != null && picto.gameObject.activeSelf != ExtractDrawn) picto.gameObject.SetActive(ExtractDrawn);
            if (!ExtractDrawn) return;
            var p = new Vector3(raid.ExtractX, raid.ExtractY + 0.9f, raid.ExtractZ);
            ZoneRingDrawn = raid.ZoneR;
            if (ZoneRingDrawn > 0.01f) Dash(ExtractColour).Ring(p, ZoneRingDrawn, DashWidth * 1.4f, DashLen, DashGap, phase);
            else Dash(ExtractColour).Square(p, HlTune.TerminalReach, DashWidth * 1.4f, 1.5f, 1f, phase);   // the terminal: its reach, no zone yet
            var m = LocalMech;
            if (!m.Dead && (raid.Phase == ExtractPhase.Approach ? !raid.InReach(m) : !raid.InZone(m))) DrawRoute(m, phase);
            if (picto == null)
            {
                picto = new GameObject("extract pictogram").AddComponent<SpriteRenderer>();
                picto.transform.SetParent(root, false); picto.sprite = NetsightArt.Beacon(); picto.color = ExtractColour;
            }
            var at = p + Vector3.up * PictoHeight;
            picto.transform.position = at; picto.transform.rotation = cam.transform.rotation;
            picto.transform.localScale = Vector3.one * (PictoSize / Mathf.Max(0.01f, picto.sprite.bounds.size.x));
            int key = raid.Charging ? 100000 + ExtractHud.Percent(raid.Charge) + (raid.ChargedHold ? 1000 : 0) : raid.Phase >= ExtractPhase.Choose ? 200000 : raid.Phase == ExtractPhase.Boss ? 300000 : Mathf.RoundToInt(ExtractHud.Metres(raid, m));
            if (key != extractKey) { extractKey = key; extractLabel = ExtractLabel(raid, m); }
            Map.Label(at + Vector3.up * (PictoSize * 0.6f), extractLabel, ExtractColour);
        }

        // The Route from where my mech projects on it to its end (the point), one dashed line per leg.
        void DrawRoute(Mech m, float phase)
        {
            var route = raid.Level.Route;
            if (route == null || route.Length < 2) return;
            raid.routeProject(m.X, m.Z, out float sm, out _, out _);
            var from = new Vector3(m.X, raid.FloorAt(m.X, m.Z, 1, 40) + 0.9f, m.Z);
            float arc = 0;
            for (int i = 1; i < route.Length; i++)
            {
                arc += Mathf.Sqrt((route[i][0] - route[i - 1][0]) * (route[i][0] - route[i - 1][0]) + (route[i][2] - route[i - 1][2]) * (route[i][2] - route[i - 1][2]));
                if (arc <= sm) continue;
                var to = new Vector3(route[i][0], route[i][1] + 0.9f, route[i][2]);
                Dash(ExtractColour).Line(from, to, 0.45f, 2.5f, 1.8f, -phase * 2f);
                from = to;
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

        public static Color ColourOf(Power p) => p == Power.Blackout ? new Color(0.27f, 0.88f, 1f) : p == Power.Trace ? Color.white : p == Power.Decoy ? DecoyColour : SupplyColour;
        /// What a power cast at `cursor` would catch now (UI S4, the card's "n INSIDE"; GDD Netsight table): Blackout every landed enemy within
        /// its radius (24 m); Decoy the drones, walkers, Bulwarks and ticks within its lure range (60 m; snipers and the Juggernaut ignore it);
        /// 0 for Supply and Trace. Pure.
        public static int CatchCount(Raid raid, Power p, Vector3 cursor)
        {
            if (raid == null) return 0;
            float r = p == Power.Blackout ? raid.Move.BlackoutRadius : p == Power.Decoy ? raid.Move.DecoyRange : 0f;   // the raid's tune (Sandbox 8a), as the sim reads it
            if (r <= 0f) return 0;
            int n = 0;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                if (p == Power.Decoy && !DecoyLures(e.Kind)) continue;
                float dx = e.X - cursor.x, dz = e.Z - cursor.z;
                if (dx * dx + dz * dz <= r * r) n++;
            }
            return n;
        }

        /// A Decoy pulls drones, walkers, Bulwarks and ticks; snipers and the Juggernaut ignore it (GDD Netsight).
        public static bool DecoyLures(EnemyKind k) => k != EnemyKind.Sniper && k != EnemyKind.Boss;

        /// The ring the hand draws at the cursor: the raid's Blackout radius (`tune`, Sandbox 8a; the defaults when null), the Decoy's stop ring, the Supply pad.
        public static float RadiusOf(Power p, HlMoveTune tune = null) => p == Power.Blackout ? (tune ?? HlMoveTune.Default).BlackoutRadius : p == Power.Decoy ? HlTune.DecoyStop : p == Power.Supply ? 3f : 0f;

        public static string Name(Power p) => p == Power.Blackout ? "BLACKOUT" : p == Power.Trace ? "TRACE" : p == Power.Decoy ? "DECOY" : p == Power.Supply ? "SUPPLY" : "";
        public static string Verb(Power p) => p == Power.Blackout ? "blind a circle" : p == Power.Trace ? "reveal and mark" : p == Power.Decoy ? "lure enemies" : p == Power.Supply ? "drop a pod" : "";
    }

    // Netsight's hologram on the district: every column renderer (DistrictView names them "column x,z") draws with one material while the map
    // is open, and gets its own street materials back on close. Swapping material arrays costs about a millisecond; no mesh is rebuilt.
    // Sync, once a frame while open, catches columns the district re-meshed or added (they come back with fresh street materials): those
    // arrays are kept instead, so the close restores what the street looks like now. View-only: reads renderers, never the sim.
    public sealed class ColumnSwap
    {
        readonly List<MeshRenderer> cols = new List<MeshRenderer>();
        readonly List<Material[]> street = new List<Material[]>();
        readonly HashSet<MeshRenderer> known = new HashSet<MeshRenderer>();
        readonly Dictionary<int, Material[]> holo = new Dictionary<int, Material[]>();
        Transform root; Material mat; int seenChildren = -1;
        public bool On { get; private set; }
        public int Columns => cols.Count;

        public static bool IsColumn(Transform t) => t.name.StartsWith("column ", System.StringComparison.Ordinal);

        public void Begin(Transform districtRoot, Material hologram)
        {
            End();
            if (districtRoot == null || !HlShaderRefs.Drawable(hologram)) return;   // never put a material with no shader on the street: the SRP Batcher crashes on it
            root = districtRoot; mat = hologram; On = true; seenChildren = -1;
            Sync();
        }

        // Returns how many columns were (re)kept this call.
        public int Sync()
        {
            if (!On || root == null) return 0;
            if (!HlShaderRefs.Drawable(mat)) { End(); return 0; }                     // the hologram was destroyed under us: give the street back
            if (root.childCount != seenChildren)
            {
                seenChildren = root.childCount;
                for (int i = 0; i < root.childCount; i++)
                {
                    var c = root.GetChild(i);
                    if (!IsColumn(c) || !c.TryGetComponent<MeshRenderer>(out var mr) || !known.Add(mr)) continue;
                    cols.Add(mr); street.Add(null);
                }
            }
            int n = 0;
            for (int i = 0; i < cols.Count; i++)
            {
                var mr = cols[i]; if (mr == null) continue;
                var first = mr.sharedMaterial;
                if (street[i] != null && (first == mat || first == null)) continue;   // still the hologram (or nothing to draw)
                street[i] = mr.sharedMaterials;                                      // fresh street materials: keep them
                mr.sharedMaterials = Holo(street[i].Length);
                n++;
            }
            return n;
        }

        // Put the street back. A column re-meshed since the last Sync already shows its street materials and is left alone.
        public void End()
        {
            if (On)
                for (int i = 0; i < cols.Count; i++)
                {
                    var mr = cols[i];
                    if (mr != null && street[i] != null && (mr.sharedMaterial == mat || mr.sharedMaterial == null) && AllDrawable(street[i])) mr.sharedMaterials = street[i];
                }
            cols.Clear(); street.Clear(); known.Clear(); On = false; root = null; seenChildren = -1;
        }

        static bool AllDrawable(Material[] mats) { foreach (var m in mats) if (!HlShaderRefs.Drawable(m)) return false; return true; }

        Material[] Holo(int len)
        {
            if (holo.TryGetValue(len, out var a) && (len == 0 || a[0] == mat)) return a;
            a = new Material[len]; for (int i = 0; i < len; i++) a[i] = mat;
            return holo[len] = a;
        }
    }
}
