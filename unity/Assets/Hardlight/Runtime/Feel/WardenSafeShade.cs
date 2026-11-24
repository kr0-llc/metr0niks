using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The Warden's safe spot (GF-2, game-feel re-audit 2026-11-23): while a rider rides and the hull is above half health, a mech under the hull is
    // blind to the riders (RaidWarden.riderTarget), under the barrage's 18 m floor and short of the claws; the stomp waits for half hull. A soft cyan
    // shade on that ground footprint says so. View only: reads the Warden's Enemy and WardenState, writes nothing back. Hidden in photo mode.
    public static class WardenSafeSpot
    {
        public const float Lift = 0.12f;                            // under the tells (WardenFeel.Lift), so a red ring still reads over it
        public static readonly Color Cyan = PInk.Hex("38e1ff");   // the crew cyan
        public const float FillAlpha = 0.16f, RimAlpha = 0.55f;     // low alpha: a shade, not a wall

        /// True while the hull's footprint is the safe spot: standing, a rider still rides, hull above half health (the sim's own Phase2 test).
        public static bool Show(Enemy w)
        {
            if (w == null || w.W == null || !w.Alive || w.W.Down != 0) return false;
            return w.W.RidersUp > 0 && w.Hp > HlWarden.Phase2 * w.MaxHp;
        }
    }

    /// Owns the cyan shade. Created by HlFeel; runner may be null in tests (Tick takes the raid).
    public sealed class WardenSafeShade : MonoBehaviour
    {
        HlRunner runner; GroundShape shape; readonly Vector3[] corners = new Vector3[4];
        public bool Shown { get; private set; }
        public GroundShape Shape => shape;

        public void Init(HlRunner r) { runner = r; }
        public void Clear() { Hide(); }

        void Update() { Tick(runner != null ? runner.Raid : null); }

        public void Tick(Raid raid)
        {
            Enemy war = null;
            if (raid != null && !HlPhoto.On) foreach (var e in raid.Enemies) if (e.W != null && e.Alive) { war = e; break; }   // List: no allocation
            if (!WardenSafeSpot.Show(war)) { Hide(); return; }
            if (shape == null)
            {
                shape = GroundShape.Make(transform, "warden safe shade");
                shape.Line.widthMultiplier = 0.35f;
            }
            WardenFeel.HullCorners(war.X, war.Y + WardenSafeSpot.Lift, war.Z, war.Head, HlWarden.HullHalfW, HlWarden.HullHalfD, corners);
            shape.SetQuad(corners);
            var c = WardenSafeSpot.Cyan;
            var line = c; line.a = WardenSafeSpot.RimAlpha; var fill = c; fill.a = WardenSafeSpot.FillAlpha;
            shape.Colour(line, fill);
            if (!shape.Go.activeSelf) shape.Go.SetActive(true);
            Shown = true;
        }

        void Hide() { Shown = false; if (shape != null && shape.Go.activeSelf) shape.Go.SetActive(false); }
        void OnDestroy() { if (shape != null) shape.Destroy(); }
    }
}
