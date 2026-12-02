using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hardlight.Runtime.CityMap
{
    /// How a district marker on the planet moves: the next op calls (amber), a Krew-held one breathes (pink), a State one hums (red).
    public enum MarkMood : byte { Still, Next, Krew, State }

    /// The city map's feel cues (one per moment the player can feel; CityMapFeel.CueFor gives the sound).
    public enum MapCue : byte { Hover, Reveal, Dive, Cut, Orbit, Deploy, Land }

    // The pure numbers behind the city map's feel (GDD-D230, juicer 2026-11-30), so the EditMode tests read them. Times are seconds of
    // unscaled time (the map is a menu). Reduced effects (FeelSettings.Reduced): no drift, no pulse, no pop, no shake; flashes dimmed;
    // every colour and sound stays, so nothing the player reads is lost.
    public static class CityMapFeel
    {
        // ---- the planet's slow turn and hover (the camera swings round the planet; the markers' picks follow the camera, so they stay right)
        public const float TurnDeg = 7f, TurnPeriod = 26f, HoverShare = 0.004f, HoverPeriod = 5.5f, DistrictTurnDeg = 1.5f, DistrictPeriod = 19f, DriftRamp = 1.2f;
        /// The camera's swing round the planet (degrees) at time t, idle for `idle` s. Eases in after a move, so a tween's end never pops.
        public static float Turn(float t, float idle, bool district, bool reduced) =>
            reduced ? 0f : DriftWeight(idle) * (district ? DistrictTurnDeg * Mathf.Sin(t * 2f * Mathf.PI / DistrictPeriod) : TurnDeg * Mathf.Sin(t * 2f * Mathf.PI / TurnPeriod));
        /// The camera's hover, a share of its distance to what it looks at (metres per metre). Reduced: 0.
        public static float Hover(float t, float idle, bool reduced) => reduced ? 0f : DriftWeight(idle) * HoverShare * Mathf.Sin(t * 2f * Mathf.PI / HoverPeriod + 1f);
        public static float DriftWeight(float idle) { float k = Mathf.Clamp01(idle / DriftRamp); return k * k * (3f - 2f * k); }

        // ---- the district markers' pulses (scale on the beacon); never faster than 1.2 Hz and never past MaxPulse, so nothing strobes
        public const float CinemaHz = 1.0f, CinemaAmp = 0.18f, NextHz = 0.65f, NextAmp = 0.16f, KrewHz = 0.25f, KrewAmp = 0.07f, StateHz = 0.4f, StateAmp = 0.06f, MaxPulse = 1.2f, MaxHz = 1.2f;
        public static float MarkerPulse(MarkMood m, float t, bool reduced)
        {
            if (reduced || m == MarkMood.Still) return 1f;
            float hz = m == MarkMood.Next ? NextHz : m == MarkMood.Krew ? KrewHz : StateHz, amp = m == MarkMood.Next ? NextAmp : m == MarkMood.Krew ? KrewAmp : StateAmp;
            float s = 0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI * hz);
            if (m == MarkMood.State) s = s * s * s;   // a slow low hum that leans on its peak: wary, not lively
            return Mathf.Min(MaxPulse, 1f + amp * s);
        }

        /// The selected marker, node or insertion pulses (kr0 desk 9f0eaa5d): a slow swell on its label and its ring, never past MaxHz. Reduced: steady.
        public const float SelectHz = 1.0f, SelectAmp = 0.08f, SelectRingAmp = 0.22f;
        public static float SelectPulse(float t, float amp, bool reduced) => reduced ? 1f : 1f + amp * (0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI * SelectHz));

        /// The sonar ping that leaves the next op's marker every PingEvery s: its size (px) and alpha at age a. Reduced: no ping.
        public const float PingEvery = 1.8f, PingLife = 1.1f, PingFrom = 70f, PingTo = 210f, PingAlpha = 0.8f;
        public static float PingSize(float a) { float k = Mathf.Clamp01(a / PingLife); return Mathf.Lerp(PingFrom, PingTo, 1f - (1f - k) * (1f - k)); }
        public static float PingFade(float a, bool reduced) => reduced || a < 0f || a >= PingLife ? 0f : PingAlpha * (1f - a / PingLife);

        // ---- the step nodes: the current one beats, the "?" breathes on the stop chip's clock (StopFeel), a hovered one grows, a viewed one pops
        public const float CurrentHz = 1.1f, CurrentAmp = 0.14f, UnknownAmp = 0.2f, HoverScale = 1.15f, HoverEase = 0.06f, ViewPopFrom = 1.3f, ViewPop = 0.18f;
        public static float NodePulse(StepRow r, float t, bool reduced)
        {
            if (reduced) return 1f;
            if (r.Unknown) return 1f + UnknownAmp * StopFeel.ChipBreath(t, r.Index, false);
            if (r.Mark == StepMark.Current) return 1f + CurrentAmp * (0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI * CurrentHz));
            return 1f;
        }
        /// A just-viewed node (or a just-picked marker): from ViewPopFrom back to 1 over ViewPop. Reduced: 1.
        public static float ViewPopScale(float since, bool reduced) => UiMotion.Pop(since, ViewPopFrom, ViewPop, reduced);

        // ---- the route lights up after the dive: node i pops from nothing, overshoots, settles; RevealGap apart, a rising tick each
        public const float RevealGap = 0.09f, RevealPop = 0.24f, RevealOver = 1.18f;
        public static float RevealScale(int i, float since, bool reduced)
        {
            if (reduced) return 1f;
            float k = Mathf.Clamp01((since - i * RevealGap) / RevealPop);
            if (k <= 0f) return 0f;
            return k < 0.6f ? Mathf.Lerp(0f, RevealOver, 1f - (1f - k / 0.6f) * (1f - k / 0.6f)) : Mathf.Lerp(RevealOver, 1f, (k - 0.6f) / 0.4f);
        }
        public static float RevealPitch(int i) => 1f + 0.1f * i;

        // ---- flashes: one per event, never two inside MinFlashGap; the dive's cyan cut, the deploy's pink landing
        public const float DiveFlash = 0.85f, DiveFlashTime = 0.35f, LandFlash = 0.4f, LandFlashTime = 0.25f, MaxFlash = 0.9f, MinFlashGap = 0.25f;
        public static float FlashAlpha(float since, float peak, float len, bool reduced)
        {
            if (since < 0f || since >= len) return 0f;
            float k = 1f - since / len;
            return Mathf.Min(MaxFlash, (reduced ? peak * 0.35f : peak) * k * k);
        }

        // ---- DEPLOY: the camera pulls back as the rush throws it in (FOV kick), then a short shake when it lands
        public const float RushKickFov = 7f, RushKickTime = 0.35f, LandShakeDeg = 0.9f, LandShakeTime = 0.28f, LandShakeHz = 22f;
        public static float RushKick(float since, bool reduced)
        {
            if (since < 0f || since >= RushKickTime) return 0f;
            float k = since / RushKickTime, up = Mathf.Clamp01(k / 0.25f), down = 1f - Mathf.Clamp01((k - 0.25f) / 0.75f);
            return FeelSettings.Punch(RushKickFov) * (reduced ? 0.5f : 1f) * up * down * down;
        }
        /// The landing shake (degrees of pitch and yaw) at since: a decaying swing never past LandShakeDeg. Reduced: 0.
        public static Vector2 LandShake(float since, bool reduced)
        {
            if (reduced || since < 0f || since >= LandShakeTime) return Vector2.zero;
            float d = 1f - since / LandShakeTime, a = LandShakeDeg * d * d, w = since * 2f * Mathf.PI * LandShakeHz;
            return new Vector2(a * Mathf.Sin(w), a * 0.6f * Mathf.Cos(w * 1.3f));
        }

        // ---- cards: each pops in from CardFrom and fades up; the step card a beat after the header
        public const float CardFrom = 0.94f, CardPop = 0.16f, CardFade = 0.12f, StepCardDelay = 0.06f, NamePopFrom = 1.12f, NamePop = 0.14f;
        public static float CardScale(float since, bool reduced) => since < 0f ? (reduced ? 1f : CardFrom) : UiMotion.Pop(since, CardFrom, CardPop, reduced);
        public static float CardAlpha(float since, bool reduced) => since < 0f ? 0f : Mathf.Clamp01(since / (reduced ? UiMotion.FadeTime : CardFade));

        /// The sound of each map moment, quietest for the smallest act: a hover is a whisper, the landing is the loudest.
        public static Cue CueFor(MapCue c, int i = 0)
        {
            switch (c)
            {
                case MapCue.Hover: return new Cue { Sound = Sfx.UiHover, Volume = 0.8f, Pitch = 1f };
                case MapCue.Reveal: return new Cue { Sound = Sfx.Ping, Volume = 0.3f, Pitch = RevealPitch(i) };
                case MapCue.Dive: return new Cue { Sound = Sfx.NetIn, Volume = 0.75f, Pitch = 1f };
                case MapCue.Cut: return new Cue { Sound = Sfx.Whoosh, Volume = 0.5f, Pitch = 1.15f };
                case MapCue.Orbit: return new Cue { Sound = Sfx.NetOut, Volume = 0.6f, Pitch = 1f };
                case MapCue.Deploy: return new Cue { Sound = Sfx.Whoosh, Volume = 0.85f, Pitch = 0.8f };
                case MapCue.Land: return new Cue { Sound = Sfx.Land, Volume = 0.9f, Pitch = 1f };
            }
            return default;
        }

        /// A marker's mood from its map state: the garage and taken districts are the Krew's, a playable open one is next, a locked one the State's.
        public static MarkMood MoodOf(int id, DistrictState s, bool soon) =>
            id == CityMapState.Garage || s == DistrictState.Done ? MarkMood.Krew : s == DistrictState.Locked ? MarkMood.State : soon ? MarkMood.Still : MarkMood.Next;
    }

    // The city map's feel layer (GDD-D230, juicer 2026-11-30): it watches CityMapScreen and OrbitWorld read-only and moves only what it owns or
    // what it hands back (a scale or a camera pose it took as a base). The planet's slow turn and hover, the markers' pulses and the next op's
    // ping, hover growth and ticks on markers and nodes, the route lighting up after the dive, the dive's cyan cut flash, the deploy's FOV kick,
    // landing shake and pink flash, the cards popping in, and the map's sounds through UiSfx. It never changes the map's state or a rule.
    public sealed class CityMapFx : MonoBehaviour
    {
        CityMapScreen screen; OrbitWorld world;
        RectTransform rootRt, under, over; Image flash; LineRenderer route; float routeWidth;
        readonly Image[] pings = new Image[2];
        readonly Driven[] beacons = new Driven[Ops.Count + 1], discs = new Driven[Ops.Count + 1];
        readonly Driven[] nodes = new Driven[CityMapScreen.MaxNodes], rings = new Driven[CityMapScreen.MaxNodes];
        readonly float[] nodeHover = new float[CityMapScreen.MaxNodes], markerHover = new float[Ops.Count + 1];
        int nodeCount = -1;
        StepRow[] rows = new StepRow[0]; int rowsSeq = -1, rowsDistrict = -1;
        Transform planetT, districtT; CanvasGroup orbitCard, header, stepCard;

        public static CityMapFx Attach(CityMapScreen s)
        {
            var fx = s.gameObject.AddComponent<CityMapFx>(); fx.screen = s; fx.world = s.World; fx.Build();
            return fx;
        }

        void Build()
        {
            rootRt = (RectTransform)screen.transform.Find("CityMap");
            under = HlUi.Node(rootRt, "FxUnder"); under.SetAsFirstSibling();   // the pings sit under the labels and cards
            over = HlUi.Node(rootRt, "FxOver");
            var black = rootRt.Find("Black"); over.SetSiblingIndex(black != null ? black.GetSiblingIndex() : rootRt.childCount - 1);   // the flash sits under the black
            flash = HlUi.Img(over, "Flash", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < pings.Length; i++) { pings[i] = HlUi.Img(under, "Ping", HlUi.Ring, new Color(0, 0, 0, 0), Vector2.zero, Vector2.one * 40f, new Vector2(0.5f, 0.5f)); pings[i].enabled = false; }
            planetT = world.transform.Find("Planet"); districtT = world.transform.Find("District");
            for (int id = 0; id <= Ops.Count; id++) { beacons[id] = new Driven(planetT.Find("Marker " + id)); discs[id] = new Driven(planetT.Find("Marker ring " + id)); }
            route = districtT.GetComponentInChildren<LineRenderer>(true); if (route != null) routeWidth = route.widthMultiplier;
            orbitCard = Group(screen.OrbitCardRect); header = Group(screen.HeaderRect); stepCard = Group(screen.StepCardRect);
        }

        static CanvasGroup Group(RectTransform card) { var edge = card.parent; var g = edge.GetComponent<CanvasGroup>(); return g != null ? g : edge.gameObject.AddComponent<CanvasGroup>(); }

        // ---- what the last frame saw
        MapPhase prevPhase; bool prevBusy, prevBlack, prevShown, diving, cutFlashed; int prevDistrict = -1, prevViewed = -1, hoverNode = -1, hoverMarker = -1;
        float now, idle, diveT, revealT = 99f, viewT = 99f, pickT = 99f, kickT = 99f, landT = 99f, flashT = 99f, flashPeak, flashLen = 1f, lastFlash = -99f;
        Color flashColour; float pingClock;
        float cardOrbitT = -1f, cardDistrictT = -1f; bool orbitOn, districtOn;

        void LateUpdate()
        {
            if (screen == null || world == null) return;
            bool reduced = FeelSettings.Reduced; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); now += dt;
            var map = screen.Map; var ph = map.Phase; bool busy = screen.Busy, black = screen.BlackAlpha > 0f;
            if (!prevShown) { prevPhase = ph; prevBusy = busy; prevDistrict = map.District; prevViewed = map.Viewed; prevShown = true; }

            Events(map, ph, busy, black, reduced);
            DriveCamera(ph, busy, reduced, dt);
            Markers(map, ph, busy, reduced, dt);
            Nodes(map, ph, busy, reduced, dt);
            TagPulse(map, ph, busy, reduced);
            Cards(reduced, dt);
            Flash(reduced, dt);

            prevPhase = ph; prevBusy = busy; prevBlack = black; prevDistrict = map.District; prevViewed = map.Viewed;
        }

        void OnDisable() { prevShown = false; diving = false; orbitOn = districtOn = false; haveBase = false; SetFlash(0f); foreach (var p in pings) if (p != null) p.enabled = false; }

        void Play(MapCue c, int i = 0) => UiSfx.Play(CityMapFeel.CueFor(c, i));

        void StartFlash(Color c, float peak, float len)
        {
            if (now - lastFlash < CityMapFeel.MinFlashGap) return;   // never two flashes back to back
            lastFlash = now; flashT = 0f; flashColour = c; flashPeak = peak; flashLen = len;
        }

        void Events(CityMapState map, MapPhase ph, bool busy, bool black, bool reduced)
        {
            if (prevPhase == MapPhase.Orbit && ph == MapPhase.District && busy) { diving = true; cutFlashed = false; diveT = 0f; Play(MapCue.Dive); }
            if (diving)
            {
                diveT += Time.unscaledDeltaTime;
                if (!cutFlashed && (diveT >= OrbitWorld.DiveIn || !busy)) { cutFlashed = true; StartFlash(NetsightMesh.Cyan, CityMapFeel.DiveFlash, CityMapFeel.DiveFlashTime); Play(MapCue.Cut); }
                if (!busy) diving = false;
            }
            if (prevPhase == MapPhase.District && ph == MapPhase.Orbit) Play(MapCue.Orbit);
            if (prevPhase == MapPhase.District && ph == MapPhase.Deploying) { kickT = 0f; Play(MapCue.Deploy); }
            if (black && !prevBlack && ph == MapPhase.Deploying) { landT = 0f; StartFlash(NetsightMesh.Pink, CityMapFeel.LandFlash, CityMapFeel.LandFlashTime); Play(MapCue.Land); }
            // the route lights up when the camera settles on the district
            if (ph == MapPhase.District && !busy && (prevBusy || prevPhase != MapPhase.District)) revealT = 0f;
            if (ph == MapPhase.District && map.Viewed != prevViewed) viewT = 0f;
            if (ph == MapPhase.Orbit && map.District != prevDistrict) pickT = 0f;
            if (busy || ph != prevPhase) idle = 0f; else idle += Time.unscaledDeltaTime;
        }

        // ---- the camera: drift when idle, the deploy kick and the landing shake on top. The pose is handed back each frame: what we set
        // last frame is our own, anything else is a new base (the world moved the camera).
        Vector3 basePos, lastPos; Quaternion baseRot, lastRot; float baseFov, lastFov; bool haveBase;

        void DriveCamera(MapPhase ph, bool busy, bool reduced, float dt)
        {
            var cam = world.Cam; var t = cam.transform;
            if (!haveBase || t.position != lastPos || t.rotation != lastRot || !Mathf.Approximately(cam.fieldOfView, lastFov)) { basePos = t.position; baseRot = t.rotation; baseFov = cam.fieldOfView; haveBase = true; }
            kickT += dt; landT += dt;
            Vector3 pos = basePos; Quaternion rot = baseRot; float fov = baseFov;
            if (!busy && ph != MapPhase.Deploying)
            {
                bool dist = ph == MapPhase.District;
                var pivot = dist ? districtT.position + DistrictLayout.Centre : planetT.position;
                var q = Quaternion.AngleAxis(CityMapFeel.Turn(now, idle, dist, reduced), Vector3.up);
                float range = Vector3.Distance(basePos, pivot);
                pos = pivot + q * (basePos - pivot) + Vector3.up * (range * CityMapFeel.Hover(now, idle, reduced));
                rot = q * baseRot;
            }
            fov += CityMapFeel.RushKick(kickT, reduced);
            var sh = CityMapFeel.LandShake(landT, reduced); if (sh != Vector2.zero) rot = rot * Quaternion.Euler(sh.x, sh.y, 0f);
            t.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov;
            lastPos = t.position; lastRot = t.rotation; lastFov = cam.fieldOfView;
        }

        // ---- the markers on the planet
        void Markers(CityMapState map, MapPhase ph, bool busy, bool reduced, float dt)
        {
            pickT += dt;
            bool orbit = ph == MapPhase.Orbit && !busy;
            int hover = orbit ? Pointed(true) : -1;
            if (hover != hoverMarker) { if (hover >= 0) Play(MapCue.Hover); hoverMarker = hover; }
            int next = -1;
            for (int id = 0; id <= Ops.Count; id++)
            {
                var mood = CityMapFeel.MoodOf(id, map.State(id), id != CityMapState.Garage && CityMapScreen.NodeSoon(map.Progress, id));
                if (mood == MarkMood.Next && next < 0) next = id;
                markerHover[id] = Mathf.MoveTowards(markerHover[id], id == hover && !reduced ? 1f : 0f, dt / CityMapFeel.HoverEase);
                float pop = id == map.District ? CityMapFeel.ViewPopScale(pickT, reduced) : 1f;
                float s = CityMapFeel.MarkerPulse(mood, now + id * 0.37f, reduced) * Mathf.Lerp(1f, CityMapFeel.HoverScale, markerHover[id]) * pop;
                if (id == CityMapState.Garage && screen.Cinematic && !reduced) s *= 1f + CityMapFeel.CinemaAmp * (0.5f + 0.5f * Mathf.Sin(now * CityMapFeel.CinemaHz * 2f * Mathf.PI));   // kr0 2026-12-01: the opening's garage pulse, amber on the screen's side
                float ring = pop * (id == map.District && orbit ? CityMapFeel.SelectPulse(now, CityMapFeel.SelectRingAmp, reduced) : 1f);
                beacons[id].Apply(new Vector3(s, s, s)); discs[id].Apply(new Vector3(ring, 1f, ring));
            }
            // the next op's sonar ping, two rings a half cycle apart
            pingClock += dt;
            bool pingOn = orbit && next >= 0 && !reduced;
            Vector2 at = Vector2.zero; bool front = false;
            if (pingOn)   // round the beacon's foot, on the planet's skin
            {
                var foot = planetT.position + (world.MarkerWorld(next) - planetT.position).normalized * (OrbitWorld.R + 0.15f);
                at = screen.CanvasPoint(foot, rootRt.rect.size, out front);
            }
            for (int i = 0; i < pings.Length; i++)
            {
                float a = (pingClock + i * CityMapFeel.PingEvery * 0.5f) % CityMapFeel.PingEvery;
                float alpha = pingOn && front ? CityMapFeel.PingFade(a, false) : 0f;
                pings[i].enabled = alpha > 0f;
                if (!pings[i].enabled) continue;
                var c = NetsightMesh.Amber; c.a = alpha; pings[i].color = c;
                pings[i].rectTransform.anchoredPosition = at; pings[i].rectTransform.sizeDelta = Vector2.one * CityMapFeel.PingSize(a);
            }
        }

        // ---- the selected label pulses: the marker in orbit, the viewed node and the lit insertion in a district
        static void Scale(RectTransform rt, float k) { if (rt != null && rt.localScale.x != k) rt.localScale = Vector3.one * k; }
        void TagPulse(CityMapState map, MapPhase ph, bool busy, bool reduced)
        {
            float k = CityMapFeel.SelectPulse(now, CityMapFeel.SelectAmp, reduced);
            bool orbit = ph == MapPhase.Orbit && !busy, dist = ph == MapPhase.District && !busy;
            for (int id = 0; id <= Ops.Count; id++) Scale(screen.MarkerTag(id), orbit && id == map.District ? k : 1f);
            for (int i = 0; i < CityMapScreen.MaxNodes; i++) Scale(screen.NodeTag(i), dist && i == map.Viewed ? k : 1f);
            Scale(screen.InsertionTag, dist && screen.InsertionLit ? k : 1f);
        }

        // ---- the route's step nodes
        void Nodes(CityMapState map, MapPhase ph, bool busy, bool reduced, float dt)
        {
            revealT += dt; viewT += dt;
            if (ph == MapPhase.Orbit) return;
            if (nodeCount != world.NodeCount || (nodeCount > 0 && nodes[0].Gone))
            {
                nodeCount = world.NodeCount;
                var steps = districtT.Find("Steps");
                for (int i = 0; i < nodes.Length; i++)
                {
                    nodes[i] = new Driven(i < nodeCount && steps != null ? steps.Find("Step " + (i + 1)) : null);
                    rings[i] = new Driven(i < nodeCount && steps != null ? steps.Find("Ring " + (i + 1)) : null);
                }
            }
            if (map.Seq != rowsSeq || map.District != rowsDistrict) { rows = map.Rows(map.District); rowsSeq = map.Seq; rowsDistrict = map.District; }
            bool live = ph == MapPhase.District && !busy;
            int hover = live ? Pointed(false) : -1;
            if (hover != hoverNode) { if (hover >= 0 && hover != map.Viewed) Play(MapCue.Hover); hoverNode = hover; }
            for (int i = 0; i < nodeCount && i < nodes.Length; i++)
            {
                var r = i < rows.Length ? rows[i] : default;
                bool uplink = i == nodeCount - 1;
                nodeHover[i] = Mathf.MoveTowards(nodeHover[i], i == hover && !reduced ? 1f : 0f, dt / CityMapFeel.HoverEase);
                float reveal = CityMapFeel.RevealScale(i, revealT, reduced);
                float prev = revealT - dt, due = i * CityMapFeel.RevealGap;
                if (!reduced && (prev < due || (i == 0 && prev <= 0f)) && revealT >= due && revealT < 2f) Play(MapCue.Reveal, i);
                float view = i == map.Viewed ? CityMapFeel.ViewPopScale(viewT, reduced) : 1f;
                float s = CityMapFeel.NodePulse(r, now, reduced) * Mathf.Lerp(1f, CityMapFeel.HoverScale, nodeHover[i]) * view;
                nodes[i].Apply(uplink ? new Vector3(s * reveal, Mathf.Max(0.05f, reveal), s * reveal) : Vector3.one * (s * reveal));
                rings[i].Apply(new Vector3(view * reveal, 1f, view * reveal));
            }
            if (route != null)   // the route draws in under the nodes: thin, a swell, then its own width
            {
                float k = reduced ? 1f : Mathf.Clamp01(revealT / 0.4f);
                route.widthMultiplier = routeWidth * (k < 1f ? Mathf.Lerp(0.2f, 1.6f, k) : 1f);
            }
            if (ph == MapPhase.District && map.Viewed != prevViewed && !reduced && screen.StepName != null) nameT = 0f;
            nameT += dt;
            if (screen.StepName != null) screen.StepName.rectTransform.localScale = Vector3.one * UiMotion.Pop(nameT, CityMapFeel.NamePopFrom, CityMapFeel.NamePop, reduced);
        }
        float nameT = 99f;

        /// The marker (orbit) or node the pointer is on: its label, or within the pick radius of it on screen. -1 when none or over a card.
        int Pointed(bool orbit)
        {
            var m = Mouse.current; if (m == null) return -1;
            var sp = m.position.ReadValue();
            int n = orbit ? Ops.Count + 1 : world.NodeCount;
            for (int i = 0; i < n; i++)
            {
                var b = orbit ? screen.MarkerButton(i) : i < CityMapScreen.MaxNodes ? screen.NodeButton(i) : null;
                if (b != null && b.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform, sp, null)) return i;
            }
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return -1;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRt, sp, null, out var at)) return -1;
            int best = -1; float bd = CityMapScreen.PickRadius;
            for (int i = 0; i < n; i++)
            {
                var c = screen.CanvasPoint(orbit ? world.MarkerWorld(i) : world.NodeWorld(i), rootRt.rect.size, out bool front);
                float d = Vector2.Distance(c, at); if (front && d < bd) { bd = d; best = i; }
            }
            return best;
        }

        // ---- the cards pop in when they show (the orbit card after the way back, the header then the step card after the dive)
        void Cards(bool reduced, float dt)
        {
            bool o = orbitCard.gameObject.activeInHierarchy, d = header.gameObject.activeInHierarchy;
            if (o && !orbitOn) cardOrbitT = 0f; if (d && !districtOn) cardDistrictT = 0f;
            orbitOn = o; districtOn = d;
            if (o) { cardOrbitT += dt; Pop(orbitCard, cardOrbitT, reduced); }
            if (d) { cardDistrictT += dt; Pop(header, cardDistrictT, reduced); Pop(stepCard, cardDistrictT - CityMapFeel.StepCardDelay, reduced); }
        }

        static void Pop(CanvasGroup g, float since, bool reduced)
        {
            g.alpha = CityMapFeel.CardAlpha(since, reduced);
            g.transform.localScale = Vector3.one * CityMapFeel.CardScale(since, reduced);
        }

        void Flash(bool reduced, float dt)
        {
            flashT += dt;
            SetFlash(CityMapFeel.FlashAlpha(flashT, flashPeak, flashLen, reduced));
        }

        void SetFlash(float a)
        {
            if (flash == null) return;
            var c = flashColour; c.a = a;
            if (flash.color != c) flash.color = c;
            if (flash.enabled != a > 0f) flash.enabled = a > 0f;
        }

        // A transform whose scale someone else sets now and then (OrbitWorld on a refresh): what we did not set is the new base.
        sealed class Driven
        {
            readonly Transform t; Vector3 baseScale, last; bool has;
            public Driven(Transform t) { this.t = t; }
            public bool Gone => t == null;
            public void Apply(Vector3 mult)
            {
                if (t == null) return;
                var s = t.localScale;
                if (!has || s != last) { baseScale = s; has = true; }
                last = Vector3.Scale(baseScale, mult); t.localScale = last;
            }
        }
    }
}
