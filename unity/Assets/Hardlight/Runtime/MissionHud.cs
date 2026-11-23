using System;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    /// Pure words, numbers and rects behind the Convoy's objective strip (Foundry op 2, hand-off A). Reads the raid; the EditMode tests call it directly.
    /// Colours follow the plan's Look item: cyan = ours, moving, progress; State red = contested, blocked; sodium = waiting on a pilot; bone = neutral; grey = done.
    public static class MissionHudText
    {
        /// The box is the Strike's objective panel (StrikeHud.W, H, Top: one source for both strips, and for K25's play-frame tests).
        public const float BoxW = StrikeHud.W, BoxH = StrikeHud.H, BoxTop = StrikeHud.Top;   // canvas units (1920 x 1080 base); between y 16 and 150 from the top
        public const float BarkTop = 156f;                                         // the "TRUCK UNDER FIRE" bark sits just under the box
        public const float HitWindow = 2f, FarMetres = 30f, BarkEvery = 6f;        // a hit this recent, every living mech this far, at most this often
        public const float ToastSeconds = 2f, FlashSeconds = 0.25f, LowArmour = 0.3f;
        public const float PulseHz = 1.5f;                                         // the current stamp pulses (under 2 Hz)
        public const int Stamps = 10;

        /// The box in canvas units, bottom-left origin (the HlHud.VitalsRect convention). `coop` steps it right of the partner card.
        public static Rect BoxRect(Vector2 canvas, bool coop)
        {
            float cx = canvas.x * 0.5f + (coop ? HudText.CoopWaveShift : 0f), w = BoxW;
            if (coop)
            {
                // clear of the partner card on the left and the scrap and Crackdown stack on the right (HUD declutter 04ac7b98): at 16:9 and 16:10 the
                // 760 wide box no longer fits between them, so it shrinks to the gap (MissionHud scales the strip by BoxScale)
                float left = PartnerCard.At.x + PartnerCard.Size.x + 16f;
                float right = canvas.x - 40f - Mathf.Max(HlHud.ScrapW, Ui.CrackdownStrip.W) - 16f;
                w = Mathf.Clamp(right - left, BoxW * 0.6f, BoxW);
                cx = Mathf.Max(cx, left + w * 0.5f);
                if (cx + w * 0.5f > right) cx = Mathf.Max(left + w * 0.5f, right - w * 0.5f);
            }
            return new Rect(cx - w * 0.5f, canvas.y - BoxTop - BoxH * (w / BoxW), w, BoxH * (w / BoxW));
        }

        /// The strip's scale: 1 unless the co-op gap squeezes it (BoxRect).
        public static float BoxScale(Vector2 canvas, bool coop) => BoxRect(canvas, coop).width / BoxW;

        /// The objective line: the stop's name in capitals, "ESCORT THE TRUCK" between stops. Never says overtime.
        public static string Title(Raid r)
        {
            if (r == null || r.Level == null || r.Level.Mission == null || r.Level.Mission.Stops == null) return "";
            if (r.Delivered) return "DELIVERED · GET TO THE EXIT";
            if (r.LastLoadOn) return "LAST LOAD";
            var stops = r.Level.Mission.Stops;
            if (r.CurStop >= 0 && r.CurStop < stops.Length) return (stops[r.CurStop].Name ?? "STOP").ToUpperInvariant();
            return "ESCORT THE TRUCK";
        }

        /// Why the truck is held, in the words of what to do about it. `valvesLeft` only matters for why 4 (the spill): valves first, then the crust.
        public static string Chip(bool rolling, int why, StopKind kind, bool garrisonAlive, int valvesLeft = 1)
        {
            if (rolling) return "ROLLING · STAY WITH THE TRUCK";
            switch (why)
            {
                case 0: return "NO PILOT NEAR · GET IN THE RING";   // the local pilot's own chip says GET BACK TO THE TRUCK with metres (Chip(r, m))
                case 2: return "BLOCKED · SHOOT THE BARRICADE";
                case 3: return "CONTESTED · CLEAR THE RING";
                case 4: return valvesLeft > 0 ? "SLAG · SHOOT THE VALVES" : "CRUST FORMING";
                case 5: return garrisonAlive ? "GATE SHUT · CLEAR THE GUARDS" : "HOLD E AT THE CONSOLE";
                case 6: return "CLAMPED · SHOOT IT OFF";   // GDD-D161
                default: return ForKind(kind);
            }
        }

        /// Why 1, work at the stop, by what the stop asks.
        public static string ForKind(StopKind kind)
        {
            switch (kind)
            {
                case StopKind.Depot: return "HOLD E AT THE CAB";
                case StopKind.Capture: return "HOLD THE RING";
                case StopKind.CraneGate: case StopKind.QuayGate: return "HOLD E AT THE CONSOLE";
                case StopKind.RailCrossing: return "HOLD THE SIGNAL BOX";
                case StopKind.Checkpoint: return ConvoyRaceText.CheckpointChip;   // GDD-D181: checkpoint 2 (the fork is gone, no lane chip)
                case StopKind.PlateStore: return "DEFEND THE LIFT";
                case StopKind.Refuel: return "REFUELLING";
                case StopKind.SlagSpill: return "CLEAR THE SLAG";
                case StopKind.Dock: return "UNLOADING";
                default: return "HOLD";
            }
        }

        /// The chip for the raid's own state (a stop's kind when one is being worked).
        public static string Chip(Raid r)
        {
            if (r == null || r.Truck == null) return "";
            var stops = r.Level.Mission.Stops;
            var kind = r.CurStop >= 0 ? stops[r.CurStop].Kind : StopKind.Depot;
            int valves = 0; if (r.ValveHp != null) for (int i = 0; i < r.ValveHp.Length; i++) if (r.ValveHp[i] > 0f) valves++;
            bool garr = r.StopWhy == 5;
            return Chip(r.Truck.Rolling, r.Truck.Why, kind, garr, valves);
        }

        /// The stamp's colour state: 0 done, 1 current, 2 ahead. The current stamp is the stop being worked, else the next one to reach.
        public static int StampState(Raid r, int i)
        {
            int cur = r.CurStop >= 0 ? r.CurStop : r.NextStop;
            if (r.Delivered) return 0;
            if (i == cur) return 1;
            return i < cur ? 0 : 2;
        }

        /// A stamp's place on the strip, 0 to 1 (the stop's arc over the dock's; branch B's own arcs after the fork).
        public static float StampFrac(Raid r, int i)
        {
            var stops = r.Level.Mission.Stops; if (i < 0 || i >= stops.Length) return 0f;
            float dock = r.DockArc; if (dock <= 0.01f) return 0f;
            var s = stops[i]; float a = (r.Branch == 2 && i > 4) ? s.ArcB : s.Arc;
            return Mathf.Clamp01(a / dock);
        }

        /// The truck's place on the strip, 0 to 1.
        public static float TruckFrac(Raid r) => r.DockArc > 0.01f ? Mathf.Clamp01(r.Truck.Arc / r.DockArc) : 0f;

        /// The bark: a hit in the last HitWindow s, every living mech more than FarMetres away, and none in the last BarkEvery s.
        public static bool BarkDue(float sinceHit, bool allFar, float sinceBark) => sinceHit <= HitWindow && allFar && sinceBark >= BarkEvery;

        /// The edge arrow to the truck: while it barks (red), and whenever every living pilot is far from it before the delivery (cyan).
        public static bool ArrowDue(bool barking, bool allFar, bool delivered) => barking || (allFar && !delivered);

        /// Where the local pilot must stand or shoot for the stop to move, when that is away from the truck (playtest 2026-11-21: "HOLD THE RING"
        /// and "HOLD E AT THE CONSOLE" read as the truck's own ring, 35 to 45 m short of the real one). The exit after the delivery, the stop's
        /// ring, console, signal box or lane A while the stop waits on it, or the nearest of the plate store's lift wave. False: nothing to point at,
        /// or the pilot already stands in it. `word` names it for the chip.
        public static bool Goal(Raid r, Mech m, out Vector3 at, out string word)
        {
            at = default; word = null;
            if (r == null || m == null || m.Dead || r.Truck == null || r.Level?.Mission?.Stops == null) return false;
            if (r.Delivered)
            {
                if (!r.ExitLit) return false;
                at = new Vector3(r.ExitX, r.Truck.Y, r.ExitZ); word = "EXIT"; return Flat(m, at) > 6f;
            }
            if (r.CurStop < 0) return false;
            var st = r.Level.Mission.Stops[r.CurStop];
            if (st.Kind == StopKind.PlateStore)
            {
                if (r.LiftWaveLeft(m.X, m.Z, out var e) <= 0 || e == null) return false;
                at = new Vector3(e.X, e.Y + 2f, e.Z); word = "LIFT WAVE"; return true;
            }
            if (st.Controls == null || st.Controls.Length == 0 || r.Truck.Rolling) return false;
            float reach;
            switch (st.Kind)
            {
                case StopKind.Capture: word = "RING"; reach = r.Tune.CaptureR; break;
                case StopKind.CraneGate: case StopKind.QuayGate: word = "CONSOLE"; reach = r.Tune.ConsoleR; break;
                case StopKind.RailCrossing: word = "SIGNAL BOX"; reach = r.Tune.ControlR; break;
                case StopKind.Checkpoint: word = "RING"; reach = st.ControlR != null && st.ControlR.Length > 0 && st.ControlR[0] > 0 ? st.ControlR[0] : r.Tune.ControlR; break;
                default: return false;
            }
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < st.Controls.Length; i++) { var c = st.Controls[i]; float d = Flat(m, new Vector3(c[0], 0f, c[2])); if (d < bd) { bd = d; best = i; } }
            var cc = st.Controls[best];
            at = new Vector3(cc[0], r.Truck.Y + 2f, cc[2]);
            return bd > reach;
        }

        static float Flat(Mech m, Vector3 p) { float dx = p.x - m.X, dz = p.z - m.Z; return Mathf.Sqrt(dx * dx + dz * dz); }

        /// The chip with the local pilot's own errand: the metres to the goal, or the lift wave's count. Falls back to Chip(r).
        public static string Chip(Raid r, Mech m)
        {
            if (r != null && r.Truck != null && r.Delivered) return Goal(r, m, out var ex, out _) ? "GET TO THE EXIT · " + Mathf.RoundToInt(Flat(m, ex)) + " M" : "GET TO THE EXIT";
            if (m != null && r != null && r.Truck != null)
            {
                // fun round 1 (co-op M5): nobody holds the truck's ring and the local pilot is out of it: the chip sends them back, in metres
                if (!m.Dead && !r.Delivered && !r.Truck.Rolling && r.Truck.Why == 0 && ConvoyRaceText.RingEmpty(r)) return ConvoyRaceText.BackChip(Flat(m, new Vector3(r.Truck.X, 0f, r.Truck.Z)));
                int left = r.LiftWaveLeft(m.X, m.Z, out _);
                if (left > 0) return "CLEAR THE LIFT WAVE · " + left + " LEFT";
                if (Goal(r, m, out var at, out var word) && word != "LIFT WAVE") return Chip(r) + " · " + word + " " + Mathf.RoundToInt(Flat(m, at)) + " M";
            }
            return Chip(r);
        }

        /// True when every living mech is more than FarMetres from the truck.
        public static bool AllFar(Raid r)
        {
            float f2 = FarMetres * FarMetres;
            foreach (var m in r.Mechs) { if (m.Dead) continue; float dx = m.X - r.Truck.X, dz = m.Z - r.Truck.Z; if (dx * dx + dz * dz <= f2) return false; }
            return true;
        }

        /// The edge arrow's place: where the ray from the centre along `dir` meets the rectangle `half` (half sizes) shrunk by `margin`.
        public static Vector2 EdgePoint(Vector2 dir, Vector2 half, float margin)
        {
            if (dir.sqrMagnitude < 1e-6f) dir = Vector2.up;
            dir.Normalize();
            float hx = Mathf.Max(1f, half.x - margin), hy = Mathf.Max(1f, half.y - margin);
            float t = Mathf.Min(Mathf.Abs(dir.x) > 1e-4f ? hx / Mathf.Abs(dir.x) : float.MaxValue, Mathf.Abs(dir.y) > 1e-4f ? hy / Mathf.Abs(dir.y) : float.MaxValue);
            return dir * t;
        }

        /// The armour bar's colour: bone on gunmetal, red under 30%, white for the flash after a hit.
        public static Color ArmourColour(float share, float flash) => flash > 0f ? Color.white : share < LowArmour ? Feel.HlPalette.GovGlow : StatePalette.Bone;

        // ---- the Convoy race (GDD-D161, Slice A): a minimal functional read-out; the juicer's ConvoyRaceHud replaces it

        public const float RaceTop = 196f;   // the clock line sits under the bark

        /// The clock: "m:ss" (whole seconds, rounded up so 0:00 is overtime), or OVERTIME.
        public static string RaceClock(bool overtime, float seconds)
        {
            if (overtime) return "OVERTIME";
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("D2");
        }

        /// The line under the clock: IMPOUND, or in overtime the budget and the fuse, and HOLDING while the local pilot holds.
        public static string RaceSub(bool overtime, float budget, float fuse, bool holding)
        {
            if (!overtime) return "IMPOUND";
            return "BUDGET " + Mathf.CeilToInt(Mathf.Max(0f, budget)) + " · FUSE " + Mathf.Max(0f, fuse).ToString("0.0") + (holding ? " · HOLDING" : "");
        }

        /// The bail card while the pickup is lit ("" when dark).
        public static string BailCard(bool lit, float secondsLeft, int inRing, int alive, bool partnerGone = false)
        {
            if (!lit) return "";
            return "BAIL OUT · HALF PAY · ALL HOLD E  " + Mathf.CeilToInt(Mathf.Max(0f, secondsLeft)) + "s  (" + inRing + "/" + alive + ")\n"
                 + (partnerGone ? ConvoyRaceText.PartnerDropped : "PUSH ON · FULL PAY + TIME LEFT");
        }

        /// The current stamp's pulse, steady with reduced effects.
        public static float Pulse(float t, bool reduced) => reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f * PulseHz);
    }

    /// The Convoy's objective strip (Foundry op 2, hand-off A): one plate top centre with the stop's name, the held-reason chip, the stop's progress, the truck's armour and
    /// the ten-stop route strip; under it the "TRUCK UNDER FIRE" bark with an edge arrow. A view: it reads the raid and the events and writes nothing back.
    public sealed class MissionHud : MonoBehaviour
    {
        Canvas canvas; RectTransform root, strip, barkRoot, arrow;
        Text title, chipText, barkText, toast, stopWord, truckWord, raceClock, raceSub, bailCard;
        int raceKey = int.MinValue, bailKey = int.MinValue;
        ConvoyRaceHud race;
        Image plate, chip, progTrack, progFill, armTrack, armFill, track, marker, arrowImg;
        readonly Image[] stamp = new Image[MissionHudText.Stamps];
        readonly int[] stampShown = new int[MissionHudText.Stamps];
        float prog, shownProg = -1f, shownArm = -1f, clock, hitAt = -99f, barkAt = -99f, toastT, flashT, sinceHit = 99f;
        string shownTitle, shownChip; bool coop, shown;
        Vector2 canvasSize = new Vector2(1920f, 1080f);

        public static MissionHud Create(Transform parent)
        {
            var c = HlUi.Canvas("mission hud", 11);
            c.transform.SetParent(parent, false);
            var h = c.gameObject.AddComponent<MissionHud>(); h.canvas = c; h.Build();
            h.SetShown(false);
            return h;
        }

        // ---- what the tests read
        public bool Shown => shown;
        public string TitleText => title != null ? title.text : "";
        public string ChipText => chipText != null ? chipText.text : "";
        public Color ChipColour => chip != null ? chip.color : default;
        public float ProgressFill => progFill != null ? progFill.rectTransform.sizeDelta.x / ProgW : 0f;
        public float ArmourFill => armFill != null ? armFill.rectTransform.sizeDelta.x / ProgW : 0f;
        public bool BarkShown => barkRoot != null && barkRoot.gameObject.activeSelf;
        public bool ArrowShown => arrow != null && arrow.gameObject.activeSelf;
        public string ToastText => toast != null && toast.gameObject.activeSelf ? toast.text : "";
        public int StampShown(int i) => stampShown[i];
        public RectTransform Root => root;
        public Rect Box => MissionHudText.BoxRect(canvasSize, coop);
        public float PlateTop => -MissionHudText.BoxTop;
        public ConvoyRaceHud Race => race;
        public string ClockText => raceClock != null ? raceClock.text : "";
        public string ClockSubText => raceSub != null && raceSub.gameObject.activeSelf ? raceSub.text : "";
        public string BailCardText => bailCard != null ? bailCard.text : "";

        const float ProgW = 520f;

        void Build()
        {
            root = HlUi.Node(canvas.transform, "mission strip");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(MissionHudText.BoxW, MissionHudText.BoxH); root.anchoredPosition = new Vector2(0f, -MissionHudText.BoxTop);
            var mid = new Vector2(0.5f, 0.5f);
            var dark = StatePalette.GunmetalDark; dark.a = 0.9f;
            plate = HlUi.Img(root, "plate", HlUi.Panel, dark, Vector2.zero, root.sizeDelta, new Vector2(0.5f, 1f));
            title = HlUi.Label(root, "", 32, StatePalette.Bone, Vector2.zero, new Vector2(730f, 40f), TextAnchor.MiddleCenter, true, 2f); Top(title.rectTransform, 0f, 20f);
            chip = HlUi.Img(root, "chip", HlUi.Panel, StatePalette.Bone, Vector2.zero, new Vector2(560f, 30f), new Vector2(0.5f, 1f)); Top(chip.rectTransform, 0f, 44f, 1f);
            chipText = HlUi.Label(chip.rectTransform, "", 20, StatePalette.Ink, Vector2.zero, new Vector2(540f, 28f), TextAnchor.MiddleCenter, true);
            toast = HlUi.Label(root, "CHECKPOINT", 16, StatePalette.Bone, Vector2.zero, new Vector2(110f, 24f), TextAnchor.MiddleCenter, true, 1.5f); Top(toast.rectTransform, 325f, 59f); toast.gameObject.SetActive(false);
            stopWord = HlUi.Label(root, "STOP", 14, StatePalette.Grey, Vector2.zero, new Vector2(80f, 16f), TextAnchor.MiddleRight); Top(stopWord.rectTransform, -300f, 84f);
            truckWord = HlUi.Label(root, "TRUCK", 14, StatePalette.Grey, Vector2.zero, new Vector2(80f, 16f), TextAnchor.MiddleRight); Top(truckWord.rectTransform, -300f, 98f);
            progTrack = Bar(root, "progress track", StatePalette.GunmetalLight, ProgW, 10f, 84f);
            progFill = Bar(root, "progress fill", ConvoyLook.Cyan, 0f, 10f, 84f);
            armTrack = Bar(root, "armour track", StatePalette.GunmetalLight, ProgW, 7f, 98f);
            armFill = Bar(root, "armour fill", StatePalette.Bone, ProgW, 7f, 98f);
            strip = HlUi.Node(root, "route strip"); strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0.5f, 1f); strip.sizeDelta = new Vector2(680f, 20f); strip.anchoredPosition = new Vector2(0f, -110f);
            track = HlUi.Img(strip, "track", HlUi.Fill, StatePalette.GunmetalLight, Vector2.zero, new Vector2(680f, 3f), mid);
            for (int i = 0; i < stamp.Length; i++)
            {
                stamp[i] = HlUi.Img(strip, "stamp " + i, HlUi.Fill, StatePalette.Grey, Vector2.zero, new Vector2(14f, 14f), mid); stampShown[i] = -1;
            }
            marker = HlUi.Img(strip, "truck marker", HlUi.Fill, ConvoyLook.Cyan, Vector2.zero, new Vector2(6f, 24f), mid);
            barkRoot = HlUi.Node(canvas.transform, "bark"); barkRoot.anchorMin = barkRoot.anchorMax = barkRoot.pivot = new Vector2(0.5f, 1f); barkRoot.sizeDelta = new Vector2(500f, 44f);
            barkRoot.anchoredPosition = new Vector2(0f, -MissionHudText.BarkTop);
            barkText = HlUi.Label(barkRoot, "TRUCK UNDER FIRE", 34, Feel.HlPalette.GovGlow, Vector2.zero, new Vector2(500f, 44f), TextAnchor.MiddleCenter, true, 2.5f);
            barkRoot.gameObject.SetActive(false);
            // GDD-D161: the IMPOUND clock, overtime and the bail card (minimal; the juicer's pass replaces it)
            raceClock = HlUi.Label(canvas.transform, "", 44, Color.white, Vector2.zero, new Vector2(300f, 52f), TextAnchor.MiddleCenter, true, 2.5f); Top(raceClock.rectTransform, 0f, MissionHudText.RaceTop);
            raceSub = HlUi.Label(canvas.transform, "", 18, StatePalette.Bone, Vector2.zero, new Vector2(520f, 24f), TextAnchor.MiddleCenter, true, 1.5f); Top(raceSub.rectTransform, 0f, MissionHudText.RaceTop + 36f);
            bailCard = HlUi.Label(canvas.transform, "", 20, Brand.Pink, Vector2.zero, new Vector2(700f, 52f), TextAnchor.MiddleCenter, true, 1.5f); Top(bailCard.rectTransform, 0f, MissionHudText.RaceTop + 70f);
            race = new ConvoyRaceHud(canvas.transform, MissionHudText.RaceTop);   // fun round 1: the pops, the subtitle and the pickup, clamp and gate pointers
            var a = HlUi.Img(canvas.transform, "truck arrow", HlUi.Down, Feel.HlPalette.GovGlow, Vector2.zero, new Vector2(46f, 40f), mid);
            arrow = a.rectTransform; arrowImg = a; arrow.gameObject.SetActive(false);
        }

        static Image Bar(RectTransform parent, string name, Color c, float w, float h, float top)
        {
            var i = HlUi.Img(parent, name, HlUi.Fill, c, Vector2.zero, new Vector2(w, h), new Vector2(0f, 1f));
            i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(0.5f, 1f); i.rectTransform.pivot = new Vector2(0f, 1f);
            i.rectTransform.anchoredPosition = new Vector2(-ProgW * 0.5f + 10f, -top);
            return i;
        }

        // A label or image at x from the strip's centre and y from the box's top (centre-pivot, top-anchored).
        static void Top(RectTransform rt, float x, float y, float pivotY = 0.5f)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, pivotY); rt.anchoredPosition = new Vector2(x, -y);
        }

        public void SetShown(bool on)
        {
            shown = on;
            if (canvas != null && canvas.enabled != on) canvas.enabled = on;
        }

        /// A sim event, for what only an event says (a progress share, a hit, a checkpoint). No "CHECKPOINT" toast once a wipe cannot go back there (GDD-D156).
        public void OnSim(in HlEvent e, Raid r)
        {
            switch (e.Type)
            {
                case HlEv.StopStart: case HlEv.StopDone: prog = 0f; break;
                case HlEv.StopProgress: if (r == null || e.A == r.CurStop) prog = e.V; break;
                case HlEv.DockProgress: prog = e.V; break;
                case HlEv.RaceAdd: race?.OnAdd(e.A, e.V); break;   // "+1:30" by the clock, "MAX -0:22" in grey for time lost to the cap
                case HlEv.TruckHit: hitAt = clock; flashT = MissionHudText.FlashSeconds; sinceHit = 0f; break;
                case HlEv.Checkpoint: if (e.V < 0.5f) { if (r != null && r.ResumesLeft == 0) break; toastT = MissionHudText.ToastSeconds; toast.text = "CHECKPOINT"; } else { toastT = MissionHudText.ToastSeconds; toast.text = "RESUMED"; } break;
            }
        }

        /// Drops the progress and timers (a new raid).
        public void Reset() { race?.Reset(); raceKey = bailKey = int.MinValue; prog = 0f; shownProg = shownArm = -1f; hitAt = barkAt = -99f; sinceHit = 99f; toastT = flashT = 0f; shownTitle = shownChip = null; for (int i = 0; i < stampShown.Length; i++) stampShown[i] = -1; }

        /// One frame. `show` is the caller's hide rules (raid playing, not an Uplink, no free camera, the street shown); `cam` may be null.
        public void Tick(float dt, Raid r, int local, bool show, Camera cam)
        {
            clock += dt; sinceHit += dt;
            bool on = show && r != null && r.Truck != null && r.Spec.Kind == RaidKind.Convoy;
            if (on != shown) SetShown(on);
            if (!on) return;
            var rt = canvas.transform as RectTransform; if (rt != null && rt.rect.width > 1f) canvasSize = rt.rect.size;
            bool co = r.Mechs.Count > 1;
            if (co != coop) coop = co;
            root.anchoredPosition = new Vector2(Box.center.x - canvasSize.x * 0.5f, -MissionHudText.BoxTop);
            { float bs = MissionHudText.BoxScale(canvasSize, coop); if (!Mathf.Approximately(root.localScale.x, bs)) root.localScale = new Vector3(bs, bs, 1f); }
            bool reduced = FeelSettings.Reduced;
            var t = r.Truck;

            // the objective line and the held-reason chip
            var lm = local >= 0 && local < r.Mechs.Count ? r.Mechs[local] : null;
            string ti = MissionHudText.Title(r), ch = MissionHudText.Chip(r, lm);
            if (ti != shownTitle) { shownTitle = ti; title.text = ti; }
            if (ch != shownChip) { shownChip = ch; chipText.text = ch; }
            var tone = ConvoyLook.Lamp(t.Rolling, t.Why);
            chip.color = tone;
            chipText.color = tone == Feel.HlPalette.GovGlow ? Color.white : StatePalette.Ink;

            // the stop's progress, the truck's armour
            float p = r.CurStop >= 0 && r.Level.Mission.Stops[r.CurStop].Kind == StopKind.Dock ? r.DockFill : prog;
            if (r.Delivered) p = 1f;
            if (!Mathf.Approximately(p, shownProg)) { shownProg = p; progFill.rectTransform.sizeDelta = new Vector2(ProgW * Mathf.Clamp01(p), 10f); }
            progFill.color = r.StopWhy == 3 && !t.Rolling ? ConvoyLook.Red : ConvoyLook.Cyan;
            float share = t.MaxArmor > 0f ? Mathf.Clamp01(t.Armor / t.MaxArmor) : 0f;
            if (!Mathf.Approximately(share, shownArm)) { shownArm = share; armFill.rectTransform.sizeDelta = new Vector2(ProgW * share, 7f); }
            flashT = Mathf.Max(0f, flashT - dt);
            armFill.color = MissionHudText.ArmourColour(share, reduced ? 0f : flashT);

            // the route strip
            for (int i = 0; i < stamp.Length; i++)
            {
                int s = MissionHudText.StampState(r, i);
                stamp[i].rectTransform.anchoredPosition = new Vector2((MissionHudText.StampFrac(r, i) - 0.5f) * 680f, 0f);
                var c = s == 0 ? ConvoyLook.Cyan : s == 1 ? ConvoyLook.Bone : ConvoyLook.Grey;
                if (s == 1) c.a = MissionHudText.Pulse(clock, reduced);
                stamp[i].color = c; stampShown[i] = s;
                stamp[i].rectTransform.sizeDelta = s == 1 ? new Vector2(18f, 18f) : new Vector2(14f, 14f);
            }
            marker.rectTransform.anchoredPosition = new Vector2((MissionHudText.TruckFrac(r) - 0.5f) * 680f, 0f);
            marker.color = ConvoyLook.Lamp(t.Rolling, t.Why);

            // the race (GDD-D161): rebuilt only when a shown number changes (no per-frame strings)
            bool holding = local >= 0 && local < r.Mechs.Count && r.Overtime && r.Holds(r.Mechs[local]);
            // fun round 1: STANDBY before the depot rolls and DELIVERED after the dock instead of a frozen number; a pulse at 0:30 and under
            var mode = ConvoyRaceText.Mode(r.RaceOn, r.Overtime, r.Delivered);
            int key = mode == ConvoyRaceText.ClockMode.Overtime ? -1 - (Mathf.CeilToInt(r.OtBudget) * 1000 + Mathf.CeilToInt(r.OtFuse * 10f) * 2 + (holding ? 1 : 0))
                    : mode == ConvoyRaceText.ClockMode.Running ? Mathf.CeilToInt(r.RaceT) : -2000000000 - (int)mode;
            if (key != raceKey)
            {
                raceKey = key;
                raceClock.text = ConvoyRaceText.Clock(mode, r.RaceT);
                raceSub.text = mode == ConvoyRaceText.ClockMode.Running || mode == ConvoyRaceText.ClockMode.Overtime ? MissionHudText.RaceSub(r.Overtime, r.OtBudget, r.OtFuse, holding) : "";
                raceClock.color = mode == ConvoyRaceText.ClockMode.Delivered ? ConvoyLook.Cyan : mode == ConvoyRaceText.ClockMode.Standby ? StatePalette.Bone
                                : r.Overtime || r.RaceT < 30f ? Feel.HlPalette.GovGlow : Color.white;
            }
            { float ps = ConvoyRaceText.PulseScaleAt(clock, ConvoyRaceText.PulseDue(mode, r.RaceT), reduced); raceClock.rectTransform.localScale = new Vector3(ps, ps, 1f); }
            race.Tick(dt, r, lm, cam, canvasSize, reduced);
            { bool subUp = !race.SubtitleShown; if (raceSub.gameObject.activeSelf != subUp) raceSub.gameObject.SetActive(subUp); }   // the subtitle takes the IMPOUND line's place while it shows
            int alive = 0, inRing = 0; for (int i = 0; i < r.Mechs.Count; i++) { if (r.Mechs[i].Dead) continue; alive++; if (r.InBail(i)) inRing++; }
            bool gone = ConvoyRaceText.PartnerGone(r, local);
            int bk = r.BailLit ? Mathf.CeilToInt(r.BailT) * 1000 + inRing * 100 + alive * 10 + (gone ? 1 : 0) : -1;
            if (bk != bailKey) { bailKey = bk; bailCard.text = MissionHudText.BailCard(r.BailLit, r.BailT, inRing, alive, gone); }

            // the checkpoint toast
            if (toastT > 0f) { toastT -= dt; if (toastT <= 0f) toast.gameObject.SetActive(false); else if (!toast.gameObject.activeSelf) toast.gameObject.SetActive(true); }

            // the bark and its edge arrow
            bool far = MissionHudText.AllFar(r);
            if (MissionHudText.BarkDue(sinceHit, far, clock - barkAt)) { barkAt = clock; }
            bool barking = clock - barkAt < MissionHudText.HitWindow + 0.5f && barkAt > -50f && far;
            if (barkRoot.gameObject.activeSelf != barking) barkRoot.gameObject.SetActive(barking);
            // playtest 2026-11-21: the arrow also leads a pilot who has wandered off back to a quiet truck (cyan), red only while it is under fire
            // the arrow: the truck under fire (red), else the pilot's own goal (bone: the stop's ring or console, the lift wave, the exit), else a quiet
            // truck everyone has left (cyan). The goal wins over the quiet truck: a pilot holding a ring 40 m out must not be sent back
            bool showArrow = false; bool hasGoal = MissionHudText.Goal(r, lm, out var goal, out _);
            if (cam != null)
            {
                if (barking) { showArrow = PlaceArrow(cam, new Vector3(t.X, t.Y + 2f, t.Z)); if (showArrow) arrowImg.color = Feel.HlPalette.GovGlow; }
                else if (hasGoal) { showArrow = PlaceArrow(cam, goal); if (showArrow) arrowImg.color = ConvoyLook.Bone; }
                else if (MissionHudText.ArrowDue(false, far, r.Delivered)) { showArrow = PlaceArrow(cam, new Vector3(t.X, t.Y + 2f, t.Z)); if (showArrow) arrowImg.color = ConvoyLook.Cyan; }
            }
            if (arrow.gameObject.activeSelf != showArrow) arrow.gameObject.SetActive(showArrow);
        }

        // The arrow at the screen edge toward the truck when the truck is off screen.
        bool PlaceArrow(Camera cam, Vector3 at)
        {
            var sp = cam.WorldToScreenPoint(at);
            bool behind = sp.z < 0f;
            var size = new Vector2(Mathf.Max(1, cam.pixelWidth), Mathf.Max(1, cam.pixelHeight));
            var c = size * 0.5f; var d = new Vector2(sp.x, sp.y) - c; if (behind) d = -d;
            if (!behind && sp.x > 0 && sp.x < size.x && sp.y > 0 && sp.y < size.y) return false;
            var e = MissionHudText.EdgePoint(d, canvasSize * 0.5f, 70f);
            arrow.anchoredPosition = e;
            arrow.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
            return true;
        }
    }
}
