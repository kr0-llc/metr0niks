using Hardlight.Sim;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // The pure numbers and words behind the drop-pod markers (kr0, 2026-11-02), so the EditMode tests read them.
    // Reads sim state only (TDD-D16). The rule it reports (Sim/RaidPods.cs): pods on the floor despawn when the
    // Extract prompt opens, which is when wave 5's last enemy dies; after waves 1 to 4 they stay for
    // the next wave. A pod due after the wave clears never drops.
    public static class PodWatch
    {
        public const float CalmRate = 0.7f, WarnRate = 2.4f;      // flashes per second; the warning stays under 3 Hz
        public const float FizzleTime = 0.7f, LostLineTime = 6f;
        public const float BeaconHeight = 24f, SeenMargin = 24f;   // quiet beacons (rec 4): 70 -> 24 m
        public const float NearFrom = 22f, NearFull = 28f, MergePx = 80f;  // the near pass fades in past 22 to 28 m; pointers closer than 80 px (at 1080 p) merge
          // a pod within 24 px of the edge still counts as seen
        // px at 1080 p. The top-left keep-outs come from the cards' own rects, so a layout move cannot drift from them (juice review S2):
        // the stack (bars, cast list, effects chips, comms card; the comms card is the widest and the lowest piece: CommsCard.At is its lowest place, UI S4) and, right of the vitals, the
        // co-op partner card. An arrow inside one drops below it with ArrowRoom to spare (about half an arrow).
        public const float HudBottom = 240f, ArrowRoom = 32f;
        public static readonly float HudTopLeftW = Ui.CommsCard.At.x + Ui.CommsCard.Width + 20f;
        public static readonly float HudTopLeftH = -Ui.CommsCard.At.y + Ui.CommsCard.Height + ArrowRoom;
        public static readonly float PartnerL = Ui.PartnerCard.At.x - 14f, PartnerR = Ui.PartnerCard.At.x + Ui.PartnerCard.Size.x + 14f;
        public static readonly float PartnerH = -Ui.PartnerCard.At.y + Ui.PartnerCard.Size.y + ArrowRoom;
        // GDD-D253: the vitals and cast strip bottom left, the minimap radar bottom right: an arrow low on the screen beside them rises over them
        public static readonly float BottomLeftW = HlHud.VitalsX + HlHud.VitalsW + 14f, BottomLeftH = Mathf.Max(HlHud.VitalsBottom + HlHud.VitalsH, Ui.EffectChips.RectOf(Ui.EffectChips.Capacity - 1).yMax) + ArrowRoom;   // GDD-D272: the effect chips over the bars
        public static readonly float RadarW = Ui.MinimapRadar.Margin + Ui.MinimapRadar.Size + 14f, RadarH = Ui.MinimapRadar.Margin + Ui.MinimapRadar.Size + ArrowRoom;
        // the right column (GDD-D272: the Alert Level panel over the OBJECTIVES box): an arrow on the right edge inside its band drops under it,
        // ArrowRoom clear (the names keep their Scrap prefix: the column was the scrap count's before HUD layout A)
        public static readonly float ScrapL = Ui.CrackdownStrip.W + 40f + 14f;                                         // px in from the right edge
        public static readonly float ScrapTopY = Ui.CrackdownStrip.Top - ArrowRoom, ScrapFootY = HlHud.RightColumnFoot + ArrowRoom;   // px down from the top
        public const float MechZoneTop = 0.5f, MechZoneHalf = 0.22f;   // the screen band the mech stands in: lower half, 22% of the width either side of the middle
        public const float LabelDrop = 72f;                      // px at 1080 p: a top arrow's label sits 52 px under it, 40 px tall
        public const float ArrowMargin = 190f;                   // px at 1080 p: inside the Loop HUD's own pod label on the screen edge

        // Enemies the wave still has to kill: the ones alive plus the ones not yet dropped.
        public static int EnemiesLeft(Raid r)
        {
            int n = r.Queue.Count;
            foreach (var e in r.Enemies) if (e.Alive) n++;
            return n;
        }

        // True while clearing the wave would despawn the pods on the floor (the final wave).
        public static bool Expiring(Raid r) =>
            r.State == RaidState.Playing && r.Row == r.Rules.Waves.Length && !r.Choosing && !r.Done && r.Breather <= 0;

        // The last HlTune.MarkLast enemies: the same count the sim marks them at.
        public static bool Warning(bool expiring, int pods, int enemiesLeft) =>
            expiring && pods > 0 && enemiesLeft > 0 && enemiesLeft <= HlTune.MarkLast;

        public static bool Warning(Raid r) => Warning(Expiring(r), r.Pods.Count, EnemiesLeft(r));

        public static string Line(Raid r)
        {
            int pods = r.Pods.Count;
            if (pods == 0) return "";
            string head = pods == 1 ? "POD 1" : $"PODS {pods}";
            if (!Expiring(r)) return head;
            if (r.Responses) return head + " — expire when the Uplink charges";   // GDD-D228: the Uplink's boss stage: the floor's pods go when the zone is full and the Extract prompt opens (beginChoose)
            int left = EnemiesLeft(r);
            return $"{head} — expire at wave clear ({left} {(left == 1 ? "enemy" : "enemies")} left)";
        }

        /// The arrow's distance (verifier pass 3: "5103 M" at a pod 14 m away): along the ground from my mech to the pod's pad. A pod still
        /// falling sits high above its pad, so the 3D distance counted its altitude.
        public static float GroundMetres(Vector3 mech, Vector3 pod) { float dx = pod.x - mech.x, dz = pod.z - mech.z; return Mathf.Sqrt(dx * dx + dz * dz); }

        public static string LostLine(int n) => n == 1 ? "1 pod lost" : $"{n} pods lost";

        // Flashes a second. Reduced effects keep the calm rate, so nothing flashes faster.
        public static float Rate(bool warning, bool reduced) => warning && !reduced ? WarnRate : CalmRate;

        // 0..1 brightness from a phase (one unit a flash). Calm: a slow breath between 0.75 and 1. Warning: a hard
        // swing between 0.25 and 1. Reduced effects hold a warning steady at 0.9 instead of flashing.
        public static float Pulse(float phase, bool warning, bool reduced)
        {
            float s = 0.5f + 0.5f * Mathf.Sin(phase * 6.2831853f);
            if (!warning) return 0.75f + 0.25f * s;
            return reduced ? 0.9f : 0.25f + 0.75f * s;
        }

        // The tick keeps time with the warning flash, faster for the very last enemy.
        public static float TickPitch(int enemiesLeft) => enemiesLeft <= 1 ? 1.25f : 1f;

        // A column wide enough to read across the district: 0.9 m up close, never more than 2 m (rec 4).
        public static float ColumnWidth(float distance) => Mathf.Clamp(0.9f + distance * 0.015f, 0.9f, 2f);

        /// The column's near pass (not the ghost through walls) fades in past 22 to 28 m: a pod right by me is its floor ring.
        public static float NearFade(float metres) => Mathf.InverseLerp(NearFrom, NearFull, metres);

        /// The one on-screen test for a pod (rec 2): LoopHud tags it while true, HlPodFx gives it an edge arrow while false, never both.
        public static bool OnScreen(Vector3 screen, float w, float h) =>
            screen.z > 0f && screen.x >= SeenMargin && screen.x <= w - SeenMargin && screen.y >= SeenMargin && screen.y <= h - SeenMargin;

        /// Pointers closer than MergePx (scaled by h/1080) share one: groupOf[i] gets the index of the first pointer of i's group (greedy, in
        /// order, so the caller puts the nearer pod first). Returns the number of groups.
        public static int Group(System.Collections.Generic.IList<Vector2> at, float h, int[] groupOf)
        {
            float lim = MergePx * h / 1080f, lim2 = lim * lim; int groups = 0;
            for (int i = 0; i < at.Count; i++)
            {
                groupOf[i] = i;
                for (int j = 0; j < i; j++) if (groupOf[j] == j && (at[i] - at[j]).sqrMagnitude < lim2) { groupOf[i] = j; break; }
                if (groupOf[i] == i) groups++;
            }
            return groups;
        }

        public static string Kind(PodType t) => t == PodType.Repair ? "REPAIR" : "OVERCLOCK";

        /// GDD-D270 (ported from SailOut): a landed pod's tag says what it gives: FIELD REPAIR +40%, OVERCLOCK 15 S (the rules' numbers).
        public static string Landed(PodType t, float heal, float overclockSeconds) =>
            t == PodType.Repair ? "FIELD REPAIR +" + Mathf.RoundToInt(heal * 100f) + "%" : "OVERCLOCK " + Mathf.RoundToInt(overclockSeconds) + " S";

        /// GDD-D270 (SailOut's drop): the pod is out of sight until the marker's last DropTime seconds, then falls from DropFrom metres,
        /// easing in (30 x (1 - k^2)). Infinity while hidden.
        public const float DropTime = 0.8f, DropFrom = 30f;
        public static float DropHeight(float secondsToLanding)
        {
            if (secondsToLanding > DropTime) return float.PositiveInfinity;
            float k = Mathf.Clamp01(1f - Mathf.Max(0f, secondsToLanding) / DropTime);
            return DropFrom * (1f - k * k);
        }

        /// GDD-D270: SailOut's toast when a pod is called in.
        public const string InboundLine = "POD INBOUND";

        /// GDD-D270: the toast when a repair pod waits for a mech at full armour (SailOut's line).
        public const string WaitLine = "Armour is full: the repair pod waits for you.";

        /// The id of a landed pod within reach that waits for this mech (a repair at full armour, Raid.RepairWaits), or -1.
        public static int Waiting(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead) return -1;
            foreach (var o in raid.Pods)
            {
                if (!o.Landed || !raid.RepairWaits(o, m) || System.Math.Abs(m.Y - o.Y) > 6) continue;
                float dx = o.X - m.X, dz = o.Z - m.Z;
                if (dx * dx + dz * dz <= HlTune.PodTake * HlTune.PodTake) return o.Id;
            }
            return -1;
        }

        /// The off-screen arrow's words: REPAIR 70 M, or 2 PODS · 70 M for a merged pair (the nearer pod's metres); the kind only past 999 m.
        public static string ArrowText(PodType kind, int count, float metres)
        {
            string head = count > 1 ? count + " PODS" : Kind(kind);
            if (metres > HlPodHud.MaxMetres || float.IsNaN(metres)) return head;
            return head + (count > 1 ? " · " : " ") + Mathf.RoundToInt(metres) + " M";
        }

        /// A pointer's colour: the pod colour for one pod or a same-type group, else paper white.
        public static Color GroupColour(bool mixed, PodType kind) => mixed ? Paper : HlPodFx.Tint(kind);
        public static readonly Color Paper = new Color(0.98f, 0.96f, 0.92f);

        /// A canvas rect (bottom-left origin, canvas units) in screen pixels.
        public static Rect ToScreen(Rect r, Vector2 canvas, float w, float h)
        {
            if (r.width <= 0f || canvas.x <= 0f || canvas.y <= 0f) return default;
            float sx = w / canvas.x, sy = h / canvas.y;
            return new Rect(r.x * sx, r.y * sy, r.width * sx, r.height * sy);
        }

        // Where an off-screen pod's arrow sits: on the screen edge (inside margin) along the line from the centre to the
        // pod, and the arrow's angle in degrees (0 = right). A pod behind the camera is mirrored so the arrow points the
        // way to turn. Returns false when the pod is on screen (no arrow).
        static readonly System.Collections.Generic.List<Rect> panels = new System.Collections.Generic.List<Rect>(4);
        /// A pod edge arrow (screen pixels) moved out of the HUD's panels (HlPodHud.SetArrow calls it; EdgeArrow itself does not, so another
        /// layer's arrow, the sniper's, keeps its true bearing) (HudKeepOut, canvas units at h / 1080), ArrowRoom to spare.
        public static Vector2 KeepOut(Vector2 pos, float w, float h)
        {
            float k = h / 1080f; if (k <= 0f) return pos;
            var canvas = new Vector2(w / k, 1080f);
            Ui.HudKeepOut.Rects(canvas, panels);
            return Ui.HudKeepOut.PushPoint(pos / k, canvas, panels, ArrowRoom) * k;
        }

        /// An edge marker's box (screen pixels, half sizes halfW x halfH round pos, canvas units at h / 1080) pushed out of the HUD's panels
        /// (QA 2026-11-30: CAMERA markers on the Alert Level panel and the scrap plate). Returns the moved centre in screen pixels.
        public static Vector2 KeepOutBox(Vector2 pos, float w, float h, float halfW, float halfH)
        {
            float k = h / 1080f; if (k <= 0f) return pos;
            var canvas = new Vector2(w / k, 1080f);
            Ui.HudKeepOut.Rects(canvas, panels);
            var c = pos / k;
            var box = Ui.HudKeepOut.Push(new Rect(c.x - halfW, c.y - halfH, halfW * 2f, halfH * 2f), canvas, panels);
            return box.center * k;
        }

        public static bool EdgeArrow(Vector3 screen, float w, float h, float margin, out Vector2 pos, out float angle) => EdgeArrow(screen, w, h, margin, default, out pos, out angle);

        /// keepOut: the HUD's beat band in screen pixels (HlHud.BeatBand: the boss bar and beat, else the Uplink strip card); an arrow in it drops
        /// below it with ArrowRoom to spare. A zero rect keeps nothing out.
        public static bool EdgeArrow(Vector3 screen, float w, float h, float margin, Rect keepOut, out Vector2 pos, out float angle)
        {
            bool onScreen = OnScreen(screen, w, h);
            var c = new Vector2(w * 0.5f, h * 0.5f);
            var d = new Vector2(screen.x, screen.y) - c;
            if (screen.z <= 0f) d = -d;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.down;
            float k = h / 1080f, my = d.y < 0 ? Mathf.Max(margin, HudBottom * k + 40f * k) : margin;   // an arrow low on the screen stays above the hand cards
            float s = Mathf.Min((w * 0.5f - margin) / Mathf.Max(Mathf.Abs(d.x), 1e-4f), (h * 0.5f - my) / Mathf.Max(Mathf.Abs(d.y), 1e-4f));
            pos = onScreen ? new Vector2(screen.x, screen.y) : c + d * s;
            // kr0 2026-11-23 (1fd59c3a): the mech stands low and near the middle; a pointer for a pod behind or below slides out to the side of it
            if (!onScreen && pos.y < h * MechZoneTop && Mathf.Abs(pos.x - c.x) < w * MechZoneHalf) pos.x = c.x + (d.x < 0f ? -1f : 1f) * w * MechZoneHalf;
            if (!onScreen && pos.x < HudTopLeftW * k && pos.y > h - HudTopLeftH * k) pos.y = h - HudTopLeftH * k;   // and below the top-left stack
            if (!onScreen && pos.x > PartnerL * k && pos.x < PartnerR * k && pos.y > h - PartnerH * k) pos.y = h - PartnerH * k;   // and below the partner card (co-op; harmless solo)
            if (!onScreen && pos.x > w - ScrapL * k && pos.y < h - ScrapTopY * k && pos.y > h - ScrapFootY * k) pos.y = h - ScrapFootY * k;   // and off the scrap count
            if (!onScreen && pos.x < BottomLeftW * k && pos.y < BottomLeftH * k) pos.y = BottomLeftH * k;     // and over the vitals (GDD-D253)
            if (!onScreen && pos.x > w - RadarW * k && pos.y < RadarH * k) pos.y = RadarH * k;               // and over the minimap radar (GDD-D253)
            if (!onScreen && keepOut.width > 0f && pos.x > keepOut.xMin - ArrowRoom * k && pos.x < keepOut.xMax + ArrowRoom * k
                && pos.y > keepOut.yMin - ArrowRoom * k && pos.y < keepOut.yMax + (ArrowRoom + LabelDrop) * k)
                pos.y = keepOut.yMin - ArrowRoom * k;   // and out of the beat band: below it (an arrow just above it would hang its label in it)
            angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            return !onScreen;
        }
    }
}
