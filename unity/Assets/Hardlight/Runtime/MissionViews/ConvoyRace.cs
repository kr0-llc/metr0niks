using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    /// The race's words and view rules (Convoy fun rounds 1 and 1b, plan design/plans/2026-11-23-convoy-fun-rounds.md, Views): the clock's pops and
    /// states, the first-roll subtitle, the truck ring chip, checkpoint 2's chip, the dropped partner, the card hold, the clamp and gate pointers (GDD-D182: no bail).
    /// Pure: it reads the raid and writes nothing (TDD-D16); the EditMode tests call it directly.
    public static class ConvoyRaceText
    {
        public const string Subtitle = "AT 0:00 THE STATE FIRES ITS KILL SWITCH · CLEAR STOPS FOR TIME";
        public const string Standby = "STANDBY", Delivered = "DELIVERED";
        public const string CheckpointChip = "HOLD THE CHECKPOINT · 2 OF 3";   // GDD-D183: the furnace gate, checkpoint 2, the dock
        public const float PopLife = 1.8f, PopRise = 22f;                    // a pop by the clock: seconds up, canvas units it rises
        public const float SubtitleLife = 8f;                                // the first roll's subtitle (long enough to share a capture with Dz33's line)
        public const float PulseAt = 30f, PulseHz = 2f, PulseScale = 0.14f;  // the clock pulses at 0:30 and under (under 3 Hz: never a strobe)
        public const float ChevronRange = 120f;                             // a clamper this near wears a chevron; farther, a HUD arrow with metres
        public const float GateApproach = 70f;                              // metres outside a dock gate the gate arrow counts enemies in

        public enum ClockMode : byte { Standby, Running, Overtime, Delivered }

        /// What the clock shows: STANDBY before the depot rolls, DELIVERED after the dock, else the race or OVERTIME.
        public static ClockMode Mode(bool raceOn, bool overtime, bool delivered)
            => delivered ? ClockMode.Delivered : overtime ? ClockMode.Overtime : raceOn ? ClockMode.Running : ClockMode.Standby;

        public static string Clock(ClockMode m, float seconds)
        {
            switch (m)
            {
                case ClockMode.Standby: return Standby;
                case ClockMode.Delivered: return Delivered;
                case ClockMode.Overtime: return "OVERTIME";
                default: return Mmss(seconds);
            }
        }

        /// "m:ss", whole seconds rounded up.
        public static string Mmss(float seconds) { int s = Mathf.Max(0, Mathf.CeilToInt(seconds - 0.001f)); return (s / 60) + ":" + (s % 60).ToString("D2"); }

        /// The pop for the seconds an add gave ("+1:30"); null when the cap took it all.
        public static string AddPop(int got) => got > 0 ? "+" + Mmss(got) : null;

        /// The grey pop for seconds lost to the cap ("MAX -0:22"); null under half a second.
        public static string MaxPop(float lost) => lost >= 0.5f ? "MAX -" + Mmss(lost) : null;

        /// The pop's alpha and rise at age: in fast, holds, fades out over the last third. Never flashes.
        public static float PopAlpha(float age) => age < 0f || age >= PopLife ? 0f : age < 0.12f ? age / 0.12f : age > PopLife * 0.66f ? 1f - (age - PopLife * 0.66f) / (PopLife * 0.34f) : 1f;

        /// The clock pulses while it runs at 0:30 or under (not in overtime: OVERTIME is red and steady).
        public static bool PulseDue(ClockMode m, float seconds) => m == ClockMode.Running && seconds <= PulseAt && seconds > 0f;

        /// The clock's scale at time t (steady under reduced effects).
        public static float PulseScaleAt(float t, bool due, bool reduced) => !due || reduced ? 1f : 1f + PulseScale * Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f * PulseHz));

        /// True while no living, connected pilot holds the truck's 12 m ring (or the dock's crane deck).
        public static bool RingEmpty(Raid r)
        {
            if (r == null || r.Truck == null) return false;
            float r2 = r.Tune.ConvoyNearR * r.Tune.ConvoyNearR;
            foreach (var m in r.Mechs)
            {
                if (m.Dead || r.IsAway(m.Idx)) continue;
                float dx = m.X - r.Truck.X, dz = m.Z - r.Truck.Z;
                if (dx * dx + dz * dz <= r2 || r.OnDeck(m)) return false;
            }
            return true;
        }

        /// The chip that sends the pilot back: "GET BACK TO THE TRUCK · 34 M".
        public static string BackChip(float metres) => "GET BACK TO THE TRUCK · " + Mathf.RoundToInt(Mathf.Max(0f, metres)) + " M";

        /// A partner whose connection dropped (Away) or who left (the pilot card greys them).
        public static bool PartnerGone(Raid r, int local)
        {
            if (r == null) return false;
            for (int i = 0; i < r.Mechs.Count; i++) if (i != local && (r.IsAway(i) || r.HasLeft(i))) return true;
            return false;
        }

        /// First-sight and collection cards wait while a stop is worked, a clamper carries or a clamp holds the truck, or the last load is on
        /// (playtest finding 14: a card over the objective mid-fight).
        public static bool CardsHold(Raid r)
            => r != null && r.Truck != null && r.State == RaidState.Playing && !r.Delivered
               && ((r.CurStop >= 1 && !r.Truck.Rolling) || r.ClamperId != 0 || r.ClampOn || r.LastLoadOn);

        /// The clamper's pointer past chevron range: "CLAMP · 140 M".
        public static string Clamp(float metres) => "CLAMP · " + Mathf.RoundToInt(Mathf.Max(0f, metres)) + " M";

        /// Within ChevronRange the clamper wears a chevron; past it the HUD points with metres.
        public static bool ChevronDue(float metres) => metres <= ChevronRange;

        /// Which side of the dock bay a point is on: 0 west (x < the bay's west wall), 1 east (x at or past its east wall), -1 inside or between.
        public static int GateOf(float x, Rect2 dock) => x < dock.X0 ? 0 : x >= dock.X1 ? 1 : -1;
        public static int GateOf(float x) => GateOf(x, DistrictProfile.Foundry.Dock);

        /// The living enemies outside a gate, within GateApproach of its mouth.
        public static int GateCount(Raid r, int gate)
        {
            var f = r != null && r.Level != null ? r.Level.Foundry : null;
            if (f == null || f.DockGates == null || gate < 0 || gate >= f.DockGates.Length) return 0;
            var g = f.DockGates[gate]; float cx = (g.X0 + g.X1) * 0.5f, cz = (g.Z0 + g.Z1) * 0.5f, a2 = GateApproach * GateApproach;
            int n = 0;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || GateOf(e.X) != gate) continue;
                float dx = e.X - cx, dz = e.Z - cz; if (dx * dx + dz * dz <= a2) n++;
            }
            return n;
        }

        /// The gate the HUD names: the one with more enemies outside it, else the sim's next surge gate. Ties go to the next gate.
        public static int GateCall(int west, int east, int next) => west > east ? 0 : east > west ? 1 : Mathf.Clamp(next, 0, 1);

        /// "EAST GATE · 3", or "WEST GATE · NEXT" before the group lands.
        public static string Gate(int gate, int count) => (gate == 0 ? "WEST GATE" : "EAST GATE") + " · " + (count > 0 ? count.ToString() : "NEXT");

        /// The gate arrow shows from the last load until the delivery.
        public static bool GateDue(Raid r) => r != null && r.Truck != null && r.LastLoadOn && !r.Delivered && r.Level?.Foundry?.DockGates != null;

        // ---- web feedback 2026-11-23 (da200013, 53156027): where to press E, and where the clamp is

        public const string ClampOnText = "SHOOT THE CLAMP";
        public const float UseMarkUp = 5.5f, UseCabUp = 7f, UseBob = 0.3f;   // the E keycap over a console's foot, over the truck's floor at the cab; its bob

        /// The E prompt in reach, with the bound Use key: "HOLD E · OPEN GATE" at a gate's console, "HOLD E · LOAD UP" at the depot's cab.
        public static string UsePrompt(string key, StopKind kind) => "HOLD " + key + " · " + (kind == StopKind.Depot ? "LOAD UP" : "OPEN GATE");

        /// Where the stop being worked wants E held, and whether `m` is in the sim's reach of it: the depot's cab (RaidConvoyStops.depot: ConvoyTruck.UseGap
        /// from the truck's box) or a crane or quay gate's console (ConsoleR) once its guards are down. False: no E spot now.
        public static bool UseSpot(Raid r, Mech m, out Vector3 at, out bool inReach, out StopKind kind)
        {
            at = default; inReach = false; kind = StopKind.Depot;
            if (r == null || r.Truck == null || r.CurStop < 0 || r.Level?.Mission?.Stops == null || r.CurStop >= r.Level.Mission.Stops.Length) return false;
            var st = r.Level.Mission.Stops[r.CurStop]; kind = st.Kind; var t = r.Truck;
            bool alive = m != null && !m.Dead;
            switch (st.Kind)
            {
                case StopKind.Depot:
                    at = new Vector3(t.X + t.Dx * ConvoyTruck.HalfL * 0.55f, t.Y + UseCabUp, t.Z + t.Dz * ConvoyTruck.HalfL * 0.55f);
                    inReach = alive && r.TruckGap(m.X, m.Z) <= ConvoyTruck.UseGap;
                    return true;
                case StopKind.CraneGate: case StopKind.QuayGate:
                    if (r.StopWhy == 5 || st.Controls == null || st.Controls.Length == 0) return false;   // shut: the guards first (the chip says so)
                    var c = st.Controls[0];
                    at = new Vector3(c[0], r.FloorAt(c[0], c[2], 2f, c[1] + 4f) + UseMarkUp, c[2]);
                    inReach = alive && (m.X - c[0]) * (m.X - c[0]) + (m.Z - c[2]) * (m.Z - c[2]) <= r.Tune.ConsoleR * r.Tune.ConsoleR;
                    return true;
            }
            return false;
        }

        // ---- round 2 views (deep playtest 2026-11-23, observer r2): the barricade target, the stop's repair pod, the gate camera

        public const string ShootText = "SHOOT";
        public const float ShootRange = 120f, ShootUp = 5.5f;                // the barricade's pointer within this of my mech (or whenever it holds the truck)

        /// The barricade's SHOOT pointer: while it stands and my mech is within ShootRange of it or it holds the truck (BLOCKED). `share` its armour left.
        public static bool ShootDue(Raid r, Mech m, out Vector3 at, out float share)
        {
            at = default; share = 0f;
            var b = r?.Level?.Mission?.Barricade;
            if (b == null || r.Truck == null || !r.BarOn || r.Delivered) return false;
            at = new Vector3(b[0], r.FloorAt(b[0], b[2], 2f, b[1] + 4f) + ShootUp, b[2]);
            share = Mathf.Clamp01(r.BarHp / Mathf.Max(1f, r.BarricadeMax));
            bool blocked = !r.Truck.Rolling && r.Truck.Why == 2;
            if (m == null || m.Dead) return false;
            float dx = m.X - b[0], dz = m.Z - b[2];
            return blocked || dx * dx + dz * dz <= ShootRange * ShootRange;
        }

        public const int PodTells = 3;
        public const string PodWord = "FIELD REPAIR";                        // the pod's name (GDD: Field repair)
        public const float PodTellR = 90f, PodRingR = 3.5f, PodLabelUp = 6.5f, PodGlowHz = 0.8f;

        /// A landed Field repair pod within PodTellR of my mech wears the glow and the label (a stop's pod or the dock's).
        public static bool PodTellDue(Pod o, Mech m)
        {
            if (o == null || o.Type != Metr0niks.Core.PodType.Repair || !(o.Landed || o.T <= 0f) || m == null || m.Dead) return false;
            float dx = o.X - m.X, dz = o.Z - m.Z;
            return dx * dx + dz * dz <= PodTellR * PodTellR;
        }

        public const float GateCamR = 70f;                                  // the lens at a gate (ChaseCamera.GateK): my mech within this of the truck

        /// The chase lens pulls back and up while a stop past the depot is worked and my mech is within GateCamR of the truck.
        public static bool GateCam(Raid r, Mech m)
        {
            if (r == null || r.Truck == null || r.Delivered || r.CurStop < 1 || m == null || m.Dead) return false;
            float dx = m.X - r.Truck.X, dz = m.Z - r.Truck.Z;
            return dx * dx + dz * dz <= GateCamR * GateCamR;
        }

        /// The checkpoint stop being worked (GDD-D183: checkpoint 2), for its chip.
        public static bool AtCheckpoint(Raid r) => r != null && r.Truck != null && r.CurStop >= 0 && r.Level?.Mission?.Stops != null && r.Level.Mission.Stops[r.CurStop].Kind == StopKind.Checkpoint;
    }

    /// The race's HUD pieces over MissionHud's canvas (Convoy fun round 1): the add and MAX pops by the clock, the first roll's subtitle, and three
    /// pointers (the far clamper in red, the dock gate in red with a count). Built once; per frame it moves and fades what it has.
    public sealed class ConvoyRaceHud
    {
        sealed class Pointer
        {
            public RectTransform Rt, Arrow; public Image Img; public Text Label; public int Key = int.MinValue;
            public Image BarTrack, BarFill;
        }

        readonly Text addPop, maxPop, subtitle;
        readonly Pointer clamp, gate, clampOn, shoot;
        readonly Text usePrompt; UnityEngine.InputSystem.Key useKey = UnityEngine.InputSystem.Key.None; StopKind useKind = (StopKind)255;
        float addAge = -1f, maxAge = -1f, subAge = -1f; bool subDone; Vector2 canvasSize = new Vector2(1920f, 1080f);
        readonly float clockY;

        public string AddShown => addAge >= 0f && addAge < ConvoyRaceText.PopLife ? addPop.text : "";
        public string MaxShown => maxAge >= 0f && maxAge < ConvoyRaceText.PopLife ? maxPop.text : "";
        public bool SubtitleShown => subtitle.gameObject.activeSelf;
        public string ClampText => clamp.Rt.gameObject.activeSelf ? clamp.Label.text : "";
        public string GateText => gate.Rt.gameObject.activeSelf ? gate.Label.text : "";
        public string ClampOnPointerText => clampOn.Rt.gameObject.activeSelf ? clampOn.Label.text : "";
        public string ShootText => shoot.Rt.gameObject.activeSelf ? shoot.Label.text : "";
        public float ShootBar => shoot.Rt.gameObject.activeSelf ? shoot.BarFill.rectTransform.sizeDelta.x / ShootBarW : 0f;
        public const float ShootBarW = 120f;
        public string UsePromptText => usePrompt.gameObject.activeSelf ? usePrompt.text : "";

        public ConvoyRaceHud(Transform canvas, float clockTop)
        {
            clockY = clockTop;
            addPop = HlUi.Label(canvas, "", 34, ConvoyLook.Cyan, Vector2.zero, new Vector2(220f, 44f), TextAnchor.MiddleLeft, true, 2f);
            Place(addPop.rectTransform, 170f, clockTop); addPop.gameObject.SetActive(false);
            maxPop = HlUi.Label(canvas, "", 24, StatePalette.Grey, Vector2.zero, new Vector2(220f, 32f), TextAnchor.MiddleLeft, true, 1.5f);
            Place(maxPop.rectTransform, 170f, clockTop + 32f); maxPop.gameObject.SetActive(false);
            subtitle = HlUi.Label(canvas, ConvoyRaceText.Subtitle, 22, StatePalette.Bone, Vector2.zero, new Vector2(900f, 30f), TextAnchor.MiddleCenter, true, 1.5f);
            Place(subtitle.rectTransform, 0f, clockTop + 36f); subtitle.gameObject.SetActive(false);
            clamp = MakePointer(canvas, "clamp pointer", HlPalette.GovGlow);
            gate = MakePointer(canvas, "gate pointer", HlPalette.GovGlow);
            clampOn = MakePointer(canvas, "clamp on truck pointer", PInk.Pink); clampOn.Label.text = ConvoyRaceText.ClampOnText; clampOn.Label.fontSize = 26;   // web feedback 53156027
            // the barricade's target (deep playtest: "BLOCKED · SHOOT THE BARRICADE" with nothing marking it): a red SHOOT pointer with the wall's armour bar
            shoot = MakePointer(canvas, "barricade pointer", HlPalette.GovGlow); shoot.Label.text = ConvoyRaceText.ShootText; shoot.Label.fontSize = 28;
            shoot.BarTrack = HlUi.Img(shoot.Rt, "armour track", HlUi.Fill, StatePalette.GunmetalDark, new Vector2(0f, 58f), new Vector2(ShootBarW + 6f, 12f), new Vector2(0.5f, 0.5f));
            shoot.BarFill = HlUi.Img(shoot.Rt, "armour fill", HlUi.Fill, HlPalette.GovGlow, new Vector2(-ShootBarW * 0.5f + 5f, 58f), new Vector2(ShootBarW, 8f), new Vector2(0f, 0.5f));
            usePrompt = HlUi.Label(canvas, "", 40, StatePalette.SodiumAmber, new Vector2(0f, 150f), new Vector2(720f, 56f), TextAnchor.MiddleCenter, true, 3f);   // as the vault's hold prompt (da200013)
            usePrompt.horizontalOverflow = HorizontalWrapMode.Overflow; usePrompt.gameObject.SetActive(false);
        }

        static void Place(RectTransform rt, float x, float y) { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(x == 0f ? 0.5f : 0f, 0.5f); rt.anchoredPosition = new Vector2(x, -y); }

        static Pointer MakePointer(Transform canvas, string name, Color c)
        {
            var p = new Pointer();
            p.Rt = HlUi.Node(canvas, name); p.Rt.anchorMin = p.Rt.anchorMax = p.Rt.pivot = new Vector2(0.5f, 0.5f); p.Rt.sizeDelta = new Vector2(10f, 10f);
            p.Img = HlUi.Img(p.Rt, "arrow", HlUi.Down, c, Vector2.zero, new Vector2(40f, 34f), new Vector2(0.5f, 0.5f)); p.Arrow = p.Img.rectTransform;
            p.Label = HlUi.Label(p.Rt, "", 22, c, new Vector2(0f, 34f), new Vector2(320f, 30f), TextAnchor.MiddleCenter, true, 2f);
            p.Rt.gameObject.SetActive(false);
            return p;
        }

        public void Reset() { addAge = maxAge = subAge = -1f; subDone = false; addPop.gameObject.SetActive(false); maxPop.gameObject.SetActive(false); subtitle.gameObject.SetActive(false); clamp.Rt.gameObject.SetActive(false); gate.Rt.gameObject.SetActive(false); clampOn.Rt.gameObject.SetActive(false); shoot.Rt.gameObject.SetActive(false); usePrompt.gameObject.SetActive(false); }

        /// A RaceAdd: the add pops cyan, a cap loss pops grey under it.
        public void OnAdd(int got, float lost)
        {
            var a = ConvoyRaceText.AddPop(got); if (a != null) { addPop.text = a; addAge = 0f; addPop.gameObject.SetActive(true); }
            var m = ConvoyRaceText.MaxPop(lost); if (m != null) { maxPop.text = m; maxAge = 0f; maxPop.gameObject.SetActive(true); }
        }

        /// One frame. `sub` places the subtitle (the FIREWALL line under the clock hides while it shows).
        public void Tick(float dt, Raid r, Mech lm, Camera cam, Vector2 canvas, bool reduced)
        {
            canvasSize = canvas;
            Fade(addPop, ref addAge, dt, reduced, 170f, clockY);
            Fade(maxPop, ref maxAge, dt, reduced, 170f, clockY + 32f);
            // the first roll's subtitle, once a raid
            if (!subDone && r.RaceOn && !r.Delivered) { subDone = true; subAge = 0f; subtitle.gameObject.SetActive(true); }
            if (subAge >= 0f) { subAge += dt; if (subAge >= ConvoyRaceText.SubtitleLife || r.Overtime) { subAge = -1f; subtitle.gameObject.SetActive(false); } }

            // the clamper past chevron range
            bool cOn = false;
            if (r.ClamperId != 0 && lm != null && !lm.Dead && cam != null)
            {
                Enemy c = null; foreach (var e in r.Enemies) if (e.Id == r.ClamperId && e.Alive) { c = e; break; }
                if (c != null) { var at = new Vector3(c.X, c.Y + 6f, c.Z); float d = Flat(lm, at); if (!ConvoyRaceText.ChevronDue(d)) { cOn = Point(clamp, cam, at); int k = Mathf.RoundToInt(d); if (cOn && k != clamp.Key) { clamp.Key = k; clamp.Label.text = ConvoyRaceText.Clamp(d); } } }
            }
            Show(clamp, cOn);

            // the dock gate the surge comes through, with the count outside it
            bool gOn = false;
            if (ConvoyRaceText.GateDue(r) && cam != null)
            {
                int w = ConvoyRaceText.GateCount(r, 0), e = ConvoyRaceText.GateCount(r, 1);
                int g = ConvoyRaceText.GateCall(w, e, r.DockGateNext);
                var gr = r.Level.Foundry.DockGates[g];
                var at = new Vector3((gr.X0 + gr.X1) * 0.5f, r.Truck.Y + 7f, (gr.Z0 + gr.Z1) * 0.5f);
                int n = g == 0 ? w : e; gOn = Point(gate, cam, at);
                int k = g * 1000 + n; if (gOn && k != gate.Key) { gate.Key = k; gate.Label.text = ConvoyRaceText.Gate(g, n); }
            }
            Show(gate, gOn);

            // the clamp bolted on the truck: a pink pointer over it, at the screen's edge when it is off screen (web feedback 53156027)
            bool kOn = r.ClampOn && r.Truck.Alive && lm != null && !lm.Dead && cam != null && Point(clampOn, cam, new Vector3(r.Truck.X, r.Truck.Y + ConvoyTruck.ClampY + 2.5f, r.Truck.Z));
            Show(clampOn, kOn);

            // the barricade: SHOOT over it with its armour bar, at the screen's edge when it is off screen
            bool sOn = ConvoyRaceText.ShootDue(r, lm, out var wallAt, out float wallShare) && cam != null && Point(shoot, cam, wallAt);
            Show(shoot, sOn);
            if (sOn) { var sz = shoot.BarFill.rectTransform.sizeDelta; sz.x = ShootBarW * wallShare; shoot.BarFill.rectTransform.sizeDelta = sz; }

            // HOLD E over the crosshair in the sim's reach of the stop's E spot (web feedback da200013)
            bool uOn = ConvoyRaceText.UseSpot(r, lm, out _, out bool reach, out var kind) && reach;
            if (uOn)
            {
                var key = KeyMap.Current.Get(Act.Use);
                if (key != useKey || kind != useKind) { useKey = key; useKind = kind; usePrompt.text = ConvoyRaceText.UsePrompt(KeyMap.KeyLabel(key).ToUpperInvariant(), kind); }
            }
            if (usePrompt.gameObject.activeSelf != uOn) usePrompt.gameObject.SetActive(uOn);
        }

        static float Flat(Mech m, Vector3 p) { float dx = p.x - m.X, dz = p.z - m.Z; return Mathf.Sqrt(dx * dx + dz * dz); }

        static void Show(Pointer p, bool on) { if (p.Rt.gameObject.activeSelf != on) p.Rt.gameObject.SetActive(on); }

        static void Fade(Text t, ref float age, float dt, bool reduced, float x, float y)
        {
            if (age < 0f) return;
            age += dt;
            if (age >= ConvoyRaceText.PopLife) { age = -1f; t.gameObject.SetActive(false); return; }
            var c = t.color; c.a = ConvoyRaceText.PopAlpha(age); t.color = c;
            float rise = reduced ? 0f : ConvoyRaceText.PopRise * Mathf.Clamp01(age / ConvoyRaceText.PopLife);
            t.rectTransform.anchoredPosition = new Vector2(x, -y + rise);
        }

        // On screen: the pointer stands over the point, arrow down. Off screen: at the edge, arrow toward it.
        bool Point(Pointer p, Camera cam, Vector3 at)
        {
            var sp = cam.WorldToScreenPoint(at);
            bool behind = sp.z < 0f;
            var size = new Vector2(Mathf.Max(1, cam.pixelWidth), Mathf.Max(1, cam.pixelHeight));
            bool inside = !behind && sp.x > 0 && sp.x < size.x && sp.y > 0 && sp.y < size.y;
            if (inside)
            {
                var k = new Vector2(canvasSize.x / size.x, canvasSize.y / size.y);
                p.Rt.anchoredPosition = new Vector2((sp.x - size.x * 0.5f) * k.x, (sp.y - size.y * 0.5f) * k.y + 30f);
                p.Arrow.localEulerAngles = Vector3.zero;
            }
            else
            {
                var c = size * 0.5f; var d = new Vector2(sp.x, sp.y) - c; if (behind) d = -d;
                p.Rt.anchoredPosition = MissionHudText.EdgePoint(d, canvasSize * 0.5f, 90f);
                p.Arrow.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
            }
            return true;
        }
    }
}
