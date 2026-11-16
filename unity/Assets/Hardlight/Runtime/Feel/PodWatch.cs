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
        public const float BeaconHeight = 70f, SeenMargin = 24f;   // a pod within 24 px of the edge still counts as seen
        // px at 1080 p. The top-left stack (UI build S2): the vitals, the effects chips and the comms card end at y 438 (Ui.CommsCard.At, Height)
        // and the comms card is the widest piece (x 40 + 640); an arrow there drops below it with half an arrow of room (S2 review S7).
        public const float HudBottom = 240f, HudTopLeftW = 700f, HudTopLeftH = 470f;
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
            r.State == RaidState.Playing && r.Wave == RulesProfile.Default.Waves.Length && !r.Choosing && !r.Done && r.Breather <= 0;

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
            int left = EnemiesLeft(r);
            return $"{head} — expire at wave clear ({left} {(left == 1 ? "enemy" : "enemies")} left)";
        }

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

        // A column wide enough to read across the district: 0.9 m up close, never more than 4 m.
        public static float ColumnWidth(float distance) => Mathf.Clamp(0.9f + distance * 0.015f, 0.9f, 4f);

        // Where an off-screen pod's arrow sits: on the screen edge (inside margin) along the line from the centre to the
        // pod, and the arrow's angle in degrees (0 = right). A pod behind the camera is mirrored so the arrow points the
        // way to turn. Returns false when the pod is on screen (no arrow).
        public static bool EdgeArrow(Vector3 screen, float w, float h, float margin, out Vector2 pos, out float angle)
        {
            bool onScreen = screen.z > 0f && screen.x >= SeenMargin && screen.x <= w - SeenMargin && screen.y >= SeenMargin && screen.y <= h - SeenMargin;
            var c = new Vector2(w * 0.5f, h * 0.5f);
            var d = new Vector2(screen.x, screen.y) - c;
            if (screen.z <= 0f) d = -d;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.down;
            float k = h / 1080f, my = d.y < 0 ? Mathf.Max(margin, HudBottom * k + 40f * k) : margin;   // an arrow low on the screen stays above the hand cards
            float s = Mathf.Min((w * 0.5f - margin) / Mathf.Max(Mathf.Abs(d.x), 1e-4f), (h * 0.5f - my) / Mathf.Max(Mathf.Abs(d.y), 1e-4f));
            pos = onScreen ? new Vector2(screen.x, screen.y) : c + d * s;
            if (!onScreen && pos.x < HudTopLeftW * k && pos.y > h - HudTopLeftH * k) pos.y = h - HudTopLeftH * k;   // and below the top-left stack
            angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            return !onScreen;
        }
    }
}
