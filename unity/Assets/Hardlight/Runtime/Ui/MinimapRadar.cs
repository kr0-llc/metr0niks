using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    /// <summary>GDD-D253: the Settings row (Display page): the minimap radar on or off, kept on this device. Default on.</summary>
    public static class RadarSettings
    {
        public const string Key = "hl.radar";
        static int cached = -1;
        public static bool On
        {
            get { if (cached < 0) cached = PlayerPrefs.GetInt(Key, 1) != 0 ? 1 : 0; return cached == 1; }
            set { cached = value ? 1 : 0; PlayerPrefs.SetInt(Key, cached); PlayerPrefs.Save(); }
        }
        /// <summary>Tests: forget the cached value so the next read comes from PlayerPrefs.</summary>
        public static void Reload() => cached = -1;
    }

    /// <summary>
    /// GDD-D253, option B "Krew Ears": the minimap radar, bottom right of the mission HUD. A round scope on a cream bezel, camera-up, 60 m, with
    /// faint building outlines (one texture a mission from the district grid). A pulse leaves the centre every RadarRules.Period and paints what the
    /// Krew knows (RadarRules.Judge): seen enemies solid by shape, heard ones as a hollow dashed ring at the spot heard, traced ones solid with a cyan
    /// ring (past 60 m on the rim). Pips: relays (numbered pink, filled once spliced), the Uplink terminal, the Liberation zone, State cameras once a
    /// mech has seen them, the partner, Trace casts, the boss. A patrol landing flashes a chevron on the rim; a level-up ripples; from Alert Level 5
    /// the rim is State red. Never scrap, pods, the crate or labels. View only: reads the Raid and its events, never writes a rule. Pooled: 48 blips,
    /// no per-frame garbage. The feel numbers are Feel.RadarFeel's.
    /// </summary>
    public sealed class MinimapRadar
    {
        /// The scope's diameter in canvas units at 1080 p (kr0's sketch: about 285; the first proposal was 176). The one size constant.
        public const float Size = 285f;
        public const float Margin = 46f, Bezel = 14f, RimPad = 8f;   // QA 2026-12-02 (21:9): 30 touched the screen edge
        public const float FaceR = Size * 0.5f - Bezel;      // the dark face's radius
        public const float ScopeR = FaceR - RimPad;          // where 60 m lands (a blip pinned to the rim sits here, inside the face)
        public const int MaxPips = 8, MaxCams = 12, MaxPartners = 3, MaxChevrons = 4;
        /// HlGame sets it while a pause, the end of the raid or a room pause is over the HUD (the report and the splash hide the whole HUD).
        public static bool Blocked;
        /// The scope's box in canvas units (bottom-left origin) for a canvas of this size: bottom right, Margin in.
        public static Rect RectIn(Vector2 canvas) => new Rect(canvas.x - Margin - Size, Margin, Size, Size);

        public static Color Red => Feel.HlPalette.GovRed;
        public static readonly Color Paper = PInk.Hex("f3ead6"), FaceTint = new Color(10f / 255f, 13f / 255f, 20f / 255f, 0.94f);
        public static Color TraceCyan => ColorVision.Map(PInk.Hex("38e1ff"));
        /// Trace's wave: the street wave's amber (HlPowerFx's sweep), so it never reads as the scope's own cyan pulse (kr0 report f12b97b1).
        public static Color TraceWave => ColorVision.Map(new Color(1f, 0.76f, 0.28f));

        public RectTransform Root { get; private set; }
        public bool Shown => Root.gameObject.activeSelf;
        /// Tests: blips on the scope now, outline textures built so far, the outline texture.
        public int BlipsShown { get; private set; }
        public int OutlineBuilds { get; private set; }
        public Texture2D Outline => outline;
        public bool RimIsRed => rimRed.gameObject.activeSelf;

        struct Blip { public bool On; public int Id; public float X, Z, T; public byte Shape; public RadarMark Mark; }
        readonly Blip[] blips = new Blip[RadarRules.MaxBlips];
        readonly Image[] body = new Image[RadarRules.MaxBlips], halo = new Image[RadarRules.MaxBlips];
        readonly Image[] pipFill = new Image[MaxPips], pipRing = new Image[MaxPips]; readonly Text[] pipText = new Text[MaxPips];
        readonly Image[] cams = new Image[MaxCams], partners = new Image[MaxPartners], chevrons = new Image[MaxChevrons];
        readonly float[] chevT = new float[MaxChevrons], chevX = new float[MaxChevrons], chevZ = new float[MaxChevrons];
        readonly NoiseLog noise = new NoiseLog();
        RectTransform face, mapHolder, over, ticks;
        RawImage map; Image pulse, glow, ripple, ping, pingGlow, zone, zonePip, boss, meArrow, term, rimRed, faceRed;
        Texture2D outline; VoxelGrid outlineGrid; float mapHalf;
        Raid raid; float prevT, lastNow, rippleT = -99f, pingT = -99f, pingX, pingZ, pingR; bool[] camSeen = new bool[0];
        int shownRelays = -1;

        public static MinimapRadar Build(RectTransform parent, Font letter)
        {
            var r = new MinimapRadar(); r.Make(parent, letter); return r;
        }

        void Make(RectTransform parent, Font letter)
        {
            Root = Node(parent, "MinimapRadar");
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(1f, 0f);
            Root.anchoredPosition = new Vector2(-Margin, Margin); Root.sizeDelta = new Vector2(Size, Size);
            Root.gameObject.AddComponent<Canvas>();   // its own nested canvas: the scope changes every frame, so the combat HUD is not re-batched with it (no raycaster: nothing here is clickable)
            Img(Root, "Bezel", RadarArt.Bezel, Paper, Size);
            rimRed = Img(Root, "RimRed", RadarArt.RimRing, Red, Size); rimRed.gameObject.SetActive(false);
            ticks = Img(Root, "Ticks", RadarArt.Ticks, Color.white, Size).rectTransform;
            var faceImg = Img(Root, "Face", RadarArt.PlainDisc, FaceTint, FaceR * 2f); face = faceImg.rectTransform;
            face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            faceRed = Img(face, "FaceRed", RadarArt.PlainDisc, new Color(Red.r, Red.g, Red.b, 0.07f), FaceR * 2f); faceRed.gameObject.SetActive(false);
            mapHolder = Node(face, "Map"); mapHolder.sizeDelta = Vector2.zero;
            {
                var go = new GameObject("Outline", typeof(RectTransform), typeof(RawImage)); go.transform.SetParent(mapHolder, false);
                map = go.GetComponent<RawImage>(); map.raycastTarget = false; map.color = new Color(Paper.r, Paper.g, Paper.b, Feel.RadarFeel.MapAlpha);
                float s = FaceR * 2f * 1.45f; map.rectTransform.sizeDelta = new Vector2(s, s); mapHalf = s * 0.5f / (ScopeR / RadarRules.Range);
                map.enabled = false;
            }
            Img(face, "RangeRings", RadarArt.RangeRings, new Color(TraceCyan.r, TraceCyan.g, TraceCyan.b, 0.16f), FaceR * 2f);
            zone = Img(face, "Zone", RadarArt.PipRing, PInk.Cyan, 10f); zone.gameObject.SetActive(false);
            glow = Img(face, "PulseGlow", RadarArt.GlowRing, TraceCyan, 1f);
            pulse = Img(face, "Pulse", RadarArt.ThinRing, TraceCyan, 1f);
            ripple = Img(face, "Ripple", RadarArt.RippleRing, PInk.Pink, 1f); ripple.gameObject.SetActive(false);
            pingGlow = Img(face, "TraceWaveGlow", RadarArt.GlowRing, TraceWave, 1f); pingGlow.gameObject.SetActive(false);
            ping = Img(face, "TraceWave", RadarArt.RippleRing, TraceWave, 1f); ping.gameObject.SetActive(false);
            for (int i = 0; i < RadarRules.MaxBlips; i++)
            {
                body[i] = Img(face, "Blip", RadarArt.Disc, Red, 11f); body[i].gameObject.SetActive(false);
                halo[i] = Img(body[i].rectTransform, "Halo", RadarArt.PipRing, Red, 26f);
            }
            over = Node(Root, "Over"); over.sizeDelta = Vector2.zero;
            term = Img(over, "Terminal", RadarArt.TermFill, Paper, 13f); Img(term.rectTransform, "Ring", RadarArt.TermRing, PInk.Pink, 13f); term.gameObject.SetActive(false);
            zonePip = Img(over, "ZonePip", RadarArt.PipRing, PInk.Cyan, 14f); zonePip.gameObject.SetActive(false);
            for (int i = 0; i < MaxCams; i++) { cams[i] = Img(over, "Camera", RadarArt.Eye, Red, 14f); cams[i].gameObject.SetActive(false); }
            for (int i = 0; i < MaxPips; i++)
            {
                pipFill[i] = Img(over, "Relay", RadarArt.Disc, PInk.Ink0, 15f); pipFill[i].gameObject.SetActive(false);
                pipRing[i] = Img(pipFill[i].rectTransform, "Ring", RadarArt.PipRing, PInk.Pink, 15f);
                var tgo = new GameObject("N", typeof(RectTransform), typeof(Text)); tgo.transform.SetParent(pipFill[i].rectTransform, false);
                var t = tgo.GetComponent<Text>(); t.font = letter; t.fontSize = 12; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.color = PInk.Pink;
                t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.rectTransform.sizeDelta = new Vector2(16f, 16f);
                pipText[i] = t;
            }
            boss = Img(over, "Boss", RadarArt.Disc, Red, 22f); boss.gameObject.SetActive(false);
            for (int i = 0; i < MaxPartners; i++) { partners[i] = Img(over, "Partner", RadarArt.Partner, PartnerCard.SlotColour(1), 14f); partners[i].gameObject.SetActive(false); }
            meArrow = Img(over, "Me", RadarArt.Me, PInk.Pink, 18f);
            for (int i = 0; i < MaxChevrons; i++) { chevrons[i] = Img(over, "Chevron", RadarArt.Chevron, Red, 20f); chevrons[i].gameObject.SetActive(false); chevT[i] = -99f; }
        }

        /// Every sim event, before the HUD's partner filter (enemy noise is the whole Krew's): noise, patrol chevrons, level-up ripples, Trace casts.
        public void Feed(in HlEvent e, Raid r)
        {
            if (r != null && !ReferenceEquals(r, raid)) Reset(r);   // a new mission's first events land before its first frame
            float now = r != null ? RadarRules.Now(r) : lastNow;
            noise.Note(e, r, now);
            if (RadarRules.Chevron(e, out float cx, out float cz))
            {
                int k = 0; for (int i = 1; i < MaxChevrons; i++) if (chevT[i] < chevT[k]) k = i;   // the oldest slot
                chevT[k] = now; chevX[k] = cx; chevZ[k] = cz;
            }
            else if (RadarRules.Ripple(e)) rippleT = now;
            else if (e.Type == HlEv.PingStart) { pingT = now; pingX = e.X; pingZ = e.Z; pingR = e.V; }
        }

        /// Called each frame by the HUD. show: RadarRules.Shown for this frame (reveal, setting, street view, playing, not blocked).
        public void Tick(Raid r, int idx, Camera cam, bool show, float udt)
        {
            if (r == null) return;
            if (!ReferenceEquals(r, raid)) Reset(r);
            float now = RadarRules.Now(r); lastNow = now;
            if (Root.gameObject.activeSelf != show) Root.gameObject.SetActive(show);
            if (!show || idx < 0 || idx >= r.Mechs.Count) { prevT = now; return; }
            var me = r.Mechs[idx];
            bool reduced = Feel.FeelSettings.Reduced;
            float yaw = cam != null ? cam.transform.eulerAngles.y * Mathf.Deg2Rad : me.Aim;
            float yawDeg = yaw * Mathf.Rad2Deg;
            var grid = r.District != null ? r.District.Grid : null;

            Paint(r, me, grid, now, reduced);
            prevT = now;

            // the map and the ticks turn with the camera (camera-up); the outline window follows my mech
            mapHolder.localEulerAngles = new Vector3(0f, 0f, yawDeg); ticks.localEulerAngles = new Vector3(0f, 0f, yawDeg);
            if (outline != null)
                map.uvRect = new Rect((me.X - mapHalf) / outline.width, (me.Z - mapHalf) / outline.height, 2f * mapHalf / outline.width, 2f * mapHalf / outline.height);

            // the pulse: a thin ring from the centre to the rim each period (none with reduced effects)
            float ph = RadarRules.Phase(now);
            bool pulseOn = !reduced;
            SetOn(pulse, pulseOn); SetOn(glow, pulseOn);
            if (pulseOn)
            {
                float d = ScopeR * 2f * ph;
                pulse.rectTransform.sizeDelta = new Vector2(d, d); pulse.color = A(TraceCyan, Feel.RadarFeel.RingAlphaAt(ph));
                glow.rectTransform.sizeDelta = new Vector2(d, d); glow.color = A(TraceCyan, Feel.RadarFeel.GlowAlphaAt(ph));
            }

            // Alert Level: the ripple on a level-up, the red rim from level 5
            int level = AlertLevelPanel.LevelOf(r);
            bool red = RadarRules.RimRed(level);
            SetOn(rimRed, red); SetOn(faceRed, red);
            float ra = Feel.RadarFeel.RippleAlpha(now - rippleT);
            SetOn(ripple, ra > 0f);
            if (ra > 0f)
            {
                float d = FaceR * 2f * Feel.RadarFeel.RippleRadius(now - rippleT, reduced);
                ripple.rectTransform.sizeDelta = new Vector2(d, d); ripple.color = A(red ? Red : PInk.Pink, ra);
            }

            // a Trace cast (kr0 report f12b97b1): the wave runs out from the cast point with the street's, to the wave's reach (past the rim: the face clips it)
            float pa = Feel.RadarFeel.PingAlphaAt(now - pingT);
            SetOn(ping, pa > 0f); SetOn(pingGlow, pa > 0f && !reduced);
            if (pa > 0f)
            {
                // the cast point's true spot (RadarRules.ToScope's turn without its rim pin): a partner's far cast sweeps in over the rim
                float pc = Mathf.Cos(yaw), ps = Mathf.Sin(yaw), pdx = pingX - me.X, pdz = pingZ - me.Z, pk = ScopeR / RadarRules.Range;
                float u = (pdx * pc - pdz * ps) * pk, v = (pdx * ps + pdz * pc) * pk;
                float reach = Mathf.Min(pingR, HlTune.PingWaveRadius) * ScopeR / RadarRules.Range;
                float d = 2f * reach * Feel.RadarFeel.PingGrow(now - pingT, reduced);
                ping.rectTransform.anchoredPosition = new Vector2(u, v); ping.rectTransform.sizeDelta = new Vector2(d, d); ping.color = A(TraceWave, pa);
                pingGlow.rectTransform.anchoredPosition = new Vector2(u, v); pingGlow.rectTransform.sizeDelta = new Vector2(d, d); pingGlow.color = A(TraceWave, pa * Feel.RadarFeel.PingGlowAlpha / Feel.RadarFeel.PingAlpha);
            }

            DrawBlips(me, now, yaw, reduced);
            DrawPips(r, me, yaw, yawDeg);
            DrawChevrons(me, now, yaw, reduced);
        }

        // Each enemy the pulse crosses this frame is judged and painted where the Krew knows it is; the boss is a live pip instead.
        void Paint(Raid r, Mech me, VoxelGrid grid, float now, bool reduced)
        {
            var list = r.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (!e.Alive || e.Kind == EnemyKind.Part || e.Kind == EnemyKind.Boss || e.Dropping) continue;
                float dx = e.X - me.X, dz = e.Z - me.Z, live = Mathf.Sqrt(dx * dx + dz * dz), heardD = float.MaxValue;
                bool heard = noise.Heard(e.Id, now, out float hx, out float hz);
                if (heard) { float ax = hx - me.X, az = hz - me.Z; heardD = Mathf.Sqrt(ax * ax + az * az); }
                // only judge (the rays) when the pulse crosses where it stands or where it was heard
                if (!RadarRules.Swept(prevT, now, live, reduced) && !(heard && RadarRules.Swept(prevT, now, heardD, reduced))) continue;
                var mark = RadarRules.Judge(grid, r.Mechs, e, noise, now);
                if (!RadarRules.PaintsNow(mark, prevT, now, live, heardD, reduced)) continue;
                if (mark == RadarMark.Heard) Put(e.Id, hx, hz, now, ShapeOf(e), mark);
                else Put(e.Id, e.X, e.Z, now, ShapeOf(e), mark);
            }
            // State cameras: latched once any living mech has seen one (checked as the pulse crosses it)
            int nc = CamCount(r); if (nc > camSeen.Length) System.Array.Resize(ref camSeen, nc);   // the lists fill lazily (Raid.initVaults)
            LatchCams(r.Cameras, 0, r, me, grid, now, reduced);
            if (r.Spec != null && r.Spec.Kind == RaidKind.Liberation && r.LibCamsShown) LatchCams(r.LibCameras, r.Cameras != null ? r.Cameras.Count : 0, r, me, grid, now, reduced);
        }

        void LatchCams(System.Collections.Generic.IReadOnlyList<VaultCamera> cs, int from, Raid r, Mech me, VoxelGrid grid, float now, bool reduced)
        {
            if (cs == null) return;
            for (int i = 0; i < cs.Count && from + i < camSeen.Length; i++)
            {
                if (camSeen[from + i] || cs[i].Broken) continue;
                var c = cs[i]; float dx = c.X - me.X, dz = c.Z - me.Z;
                if (!RadarRules.Swept(prevT, now, Mathf.Sqrt(dx * dx + dz * dz), reduced)) continue;
                for (int k = 0; k < r.Mechs.Count; k++)
                {
                    var m = r.Mechs[k]; if (m.Dead) continue;
                    if (RadarRules.Sees(grid, m.X, m.Y + HlTune.ChestY, m.Z, c.X, c.Y, c.Z, 0.5f, 0.5f)) { camSeen[from + i] = true; break; }
                }
            }
        }

        /// The blip shape for an enemy: 0 drone, 1 tick, 2 walker, 3 Bulwark, 4 sniper, 5 an Elite.
        public static byte ShapeOf(Enemy e) => e.Elite ? (byte)5 : e.Kind == EnemyKind.Drone ? (byte)0 : e.Kind == EnemyKind.Tick ? (byte)1
            : e.Kind == EnemyKind.Bulwark ? (byte)3 : e.Kind == EnemyKind.Sniper ? (byte)4 : (byte)2;
        static readonly float[] ShapePx = { 11f, 9f, 13f, 15f, 14f, 19f };

        // The enemy's slot (one blip each), else a free one, else the oldest.
        void Put(int id, float x, float z, float now, byte shape, RadarMark mark)
        {
            int slot = -1, free = -1, oldest = 0;
            for (int i = 0; i < blips.Length; i++)
            {
                if (blips[i].On && blips[i].Id == id) { slot = i; break; }
                if (!blips[i].On) { if (free < 0) free = i; }
                else if (blips[i].T < blips[oldest].T || !blips[oldest].On) oldest = i;
            }
            if (slot < 0) slot = free >= 0 ? free : oldest;
            bool same = blips[slot].On && blips[slot].Shape == shape && blips[slot].Mark == mark;
            blips[slot] = new Blip { On = true, Id = id, X = x, Z = z, T = now, Shape = shape, Mark = mark };
            if (same) return;
            var b = body[slot]; float s = ShapePx[shape];
            if (mark == RadarMark.Heard) { b.sprite = RadarArt.DashRing; s += 2f; }
            else b.sprite = shape == 2 || shape == 3 ? RadarArt.Square : shape == 4 ? RadarArt.Diamond : RadarArt.Disc;
            b.rectTransform.sizeDelta = new Vector2(s, s);
            var h = halo[slot]; bool haloOn = mark == RadarMark.Traced || shape == 5 && mark != RadarMark.Heard;
            if (h.gameObject.activeSelf != haloOn) h.gameObject.SetActive(haloOn);
            if (haloOn) { float hs = s + (mark == RadarMark.Traced ? 8f : 9f); h.rectTransform.sizeDelta = new Vector2(hs, hs); }
        }

        void DrawBlips(Mech me, float now, float yaw, bool reduced)
        {
            int n = 0;
            for (int i = 0; i < blips.Length; i++)
            {
                var b = body[i];
                if (!blips[i].On) { if (b.gameObject.activeSelf) b.gameObject.SetActive(false); continue; }
                float a = Feel.RadarFeel.BlipAlpha(now - blips[i].T, reduced);
                if (a <= 0f) { blips[i].On = false; b.gameObject.SetActive(false); continue; }
                if (!b.gameObject.activeSelf) b.gameObject.SetActive(true);
                RadarRules.ToScope(blips[i].X - me.X, blips[i].Z - me.Z, yaw, ScopeR, out float u, out float v);
                b.rectTransform.anchoredPosition = new Vector2(u, v);
                b.color = A(Red, a);
                if (halo[i].gameObject.activeSelf) halo[i].color = A(blips[i].Mark == RadarMark.Traced ? TraceCyan : Red, a);
                n++;
            }
            BlipsShown = n;
        }

        void DrawPips(Raid r, Mech me, float yaw, float yawDeg)
        {
            // my mech: the centre arrow, turned by its aim against the camera
            meArrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -(me.Aim * Mathf.Rad2Deg - yawDeg));
            // the boss: a large red pip, always, pinned to the rim out of range
            Enemy bossE = null; foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss && !e.Dropping) { bossE = e; break; }
            SetOn(boss, bossE != null);
            if (bossE != null) Place(boss.rectTransform, bossE.X - me.X, bossE.Z - me.Z, yaw);
            // the partners, in their slot colour
            int p = 0;
            for (int i = 0; i < r.Mechs.Count && p < MaxPartners; i++)
            {
                var m = r.Mechs[i]; if (ReferenceEquals(m, me) || m.Dead) continue;
                var a = partners[p++]; SetOn(a, true); a.color = PartnerCard.SlotColour(m.Idx);
                Place(a.rectTransform, m.X - me.X, m.Z - me.Z, yaw);
                a.rectTransform.localEulerAngles = new Vector3(0f, 0f, -(m.Aim * Mathf.Rad2Deg - yawDeg));
            }
            for (; p < MaxPartners; p++) SetOn(partners[p], false);
            // relays: numbered pink pips, filled once spliced
            var rel = r.Relays; int nr = rel != null ? Mathf.Min(rel.Count, MaxPips) : 0;
            if (nr != shownRelays) { shownRelays = nr; for (int i = 0; i < MaxPips; i++) { SetOn(pipFill[i], i < nr); if (i < nr) pipText[i].text = (i + 1).ToString(); } }
            for (int i = 0; i < nr; i++)
            {
                bool done = rel[i].Spliced || rel[i].Cut;
                pipFill[i].color = done ? PInk.Pink : PInk.Ink0; pipText[i].color = done ? Color.white : PInk.Pink;
                Place(pipFill[i].rectTransform, rel[i].X - me.X, rel[i].Z - me.Z, yaw);
            }
            // the Uplink terminal; a Liberation's zone (a ring to scale, a pip on the rim when out of range)
            bool uplink = r.Spec != null && r.Spec.Kind == RaidKind.Uplink, lib = r.Spec != null && r.Spec.Kind == RaidKind.Liberation;
            SetOn(term, uplink);
            if (uplink) Place(term.rectTransform, r.ExtractX - me.X, r.ExtractZ - me.Z, yaw);
            if (lib)
            {
                bool pinned = RadarRules.ToScope(r.LibX - me.X, r.LibZ - me.Z, yaw, ScopeR, out float u, out float v);
                SetOn(zone, !pinned); SetOn(zonePip, pinned);
                if (pinned) zonePip.rectTransform.anchoredPosition = Rim(u, v);
                else { float d = r.LibR * 2f * ScopeR / RadarRules.Range; zone.rectTransform.anchoredPosition = new Vector2(u, v); zone.rectTransform.sizeDelta = new Vector2(d, d); }
            }
            else { SetOn(zone, false); SetOn(zonePip, false); }
            // State cameras once seen
            int c = 0; DrawCams(r.Cameras, 0, me, yaw, ref c, TraceIntel.Kind.Camera);
            if (lib && r.LibCamsShown) DrawCams(r.LibCameras, r.Cameras != null ? r.Cameras.Count : 0, me, yaw, ref c, TraceIntel.Kind.LibCamera);
            for (; c < MaxCams; c++) SetOn(cams[c], false);
        }

        // GDD-D267: a camera's pip shows while Trace has it revealed (fading out with it); seen-in-sight alone no longer keeps it
        void DrawCams(System.Collections.Generic.IReadOnlyList<VaultCamera> cs, int from, Mech me, float yaw, ref int c, TraceIntel.Kind kind)
        {
            if (cs == null) return;
            for (int i = 0; i < cs.Count && c < MaxCams; i++)
            {
                float seen = TraceIntel.Alpha(kind, i);
                if (seen <= 0f || cs[i].Broken) continue;
                var img = cams[c++]; SetOn(img, true);
                var ic = img.color; ic.a = seen; img.color = ic;
                Place(img.rectTransform, cs[i].X - me.X, cs[i].Z - me.Z, yaw);
            }
        }

        void DrawChevrons(Mech me, float now, float yaw, bool reduced)
        {
            for (int i = 0; i < MaxChevrons; i++)
            {
                float age = now - chevT[i];
                bool on = RadarRules.ChevronUp(age);
                SetOn(chevrons[i], on);
                if (!on) continue;
                RadarRules.ToScope(chevX[i] - me.X, chevZ[i] - me.Z, yaw, ScopeR, out float u, out float v);
                float l = Mathf.Sqrt(u * u + v * v); if (l < 1e-3f) { u = 0f; v = 1f; l = 1f; }
                float rr = FaceR + 7f;
                var rt = chevrons[i].rectTransform; rt.anchoredPosition = new Vector2(u / l * rr, v / l * rr);
                rt.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(u, v) * Mathf.Rad2Deg);
                chevrons[i].color = A(Red, Feel.RadarFeel.ChevronAlpha(age, reduced));
            }
        }

        // A pip at its scope spot; out of range it sits on the rim (a little out, over the bezel's inner edge).
        static void Place(RectTransform rt, float dx, float dz, float yaw)
        {
            bool pinned = RadarRules.ToScope(dx, dz, yaw, ScopeR, out float u, out float v);
            rt.anchoredPosition = pinned ? Rim(u, v) : new Vector2(u, v);
        }
        static Vector2 Rim(float u, float v) { float l = Mathf.Sqrt(u * u + v * v); return l < 1e-3f ? Vector2.zero : new Vector2(u / l * (FaceR + 1f), v / l * (FaceR + 1f)); }

        static int CamCount(Raid r) => (r.Cameras != null ? r.Cameras.Count : 0) + (r.Spec != null && r.Spec.Kind == RaidKind.Liberation ? r.LibCameras.Count : 0);

        // A new mission: forget what was heard and painted, latch no camera, build the outline once for its grid.
        void Reset(Raid r)
        {
            raid = r; noise.Clear(); prevT = lastNow = RadarRules.Now(r); rippleT = pingT = -99f; shownRelays = -1;
            for (int i = 0; i < blips.Length; i++) blips[i].On = false;
            for (int i = 0; i < MaxChevrons; i++) chevT[i] = -99f;
            camSeen = new bool[CamCount(r)];
            var g = r.District != null ? r.District.Grid : null;
            if (!ReferenceEquals(g, outlineGrid)) BuildOutline(g);
        }

        // The building outlines: one pixel a cell, a column counts as a building when it is solid 3 m over the street (y 4) or higher up (y 10);
        // an edge pixel is a building cell with open ground beside it. The texture's own border stays clear (Clamp would smear it).
        void BuildOutline(VoxelGrid g)
        {
            outlineGrid = g;
            if (outline != null) { if (Application.isPlaying) Object.Destroy(outline); else Object.DestroyImmediate(outline); outline = null; }
            map.enabled = false;
            if (g == null) return;
            int w = g.W, d = g.D;
            var solid = new bool[w * d];
            for (int z = 0; z < d; z++) for (int x = 0; x < w; x++) solid[z * w + x] = g.Get(x, 4, z) != 0 || g.Get(x, 10, z) != 0;
            var px = new Color32[w * d];
            var clear = new Color32(255, 255, 255, 0); var line = new Color32(255, 255, 255, 255);
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    bool edge = solid[i] && x > 0 && z > 0 && x < w - 1 && z < d - 1 && (!solid[i - 1] || !solid[i + 1] || !solid[i - w] || !solid[i + w]);
                    px[i] = edge ? line : clear;
                }
            outline = new Texture2D(w, d, TextureFormat.RGBA32, false) { name = "radar outline", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            outline.SetPixels32(px); outline.Apply(false, true);
            map.texture = outline; map.enabled = true;
            OutlineBuilds++;
        }

        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
        static void SetOn(Graphic g, bool on) { if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on); }

        static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite s, Color c, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(size, size);
            return img;
        }
    }
}
