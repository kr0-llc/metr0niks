using Hardlight.Sim;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using UnityEngine;

namespace Hardlight.Runtime
{
    // GDD-D267 (kr0 2026-12-03): Netsight vision (Tab). The street view stays (the pilot keeps moving), the district turns to the Netsight hologram,
    // and the grid's signals are drawn over walls in colours that are easy to tell apart: State camera scan paths (yellow sweep fans), the
    // cameras (amber), vaults (green), mobs (red), crew hazards (violet) and pods (white). Mobs, cameras, vaults and pods show while Trace has
    // them revealed (TraceIntel, fading out); hazards and mobs within VisionSense always show. Whatever Trace revealed also gets a ring and a beacon drawn over walls
    // (DrawTraced, kr0 feedback 303d30fc). The mouse looks around; while a key 1 to 3 has a
    // power armed (VisionPlacing), the vision cursor (Cursor, set from HlInput's VisionCursor) carries the hand's footprints, where a click casts.
    //
    // STAND-IN: the Flat Kit look thread owns the Wire full-world render and will ship a reusable, toggleable component; when it lands, SetVision
    // switches that component instead of the ColumnSwap hologram, and the signal marks below stay (or move into it). Views only.
    public sealed partial class NetsightView
    {
        public bool VisionOpen { get; private set; }
        public const float VisionSense = 30f;     // mobs this close show in vision without a Trace
        public const float VisionHazardRange = 90f;
        // The signal colours come from ColorVision (Settings > Display > Colour vision), so they stay apart under each colour-vision mode
        public static Color VisionMob => ColorVision.Mob;
        public static Color VisionCamera => ColorVision.Camera;
        public static Color VisionScan => ColorVision.ScanPath;
        public static Color VisionVault => ColorVision.Vault;
        public static Color VisionHazard => ColorVision.Hazard;
        public static Color VisionPod => ColorVision.Pod;
        public static readonly Color VisionCursorColour = new Color(0.55f, 0.95f, 1f);
        /// A hand power is armed in vision (the runner sets it): the cursor and the hand's footprints draw only then; otherwise the mouse looks.
        public bool VisionPlacing;
        public int VisionMarks { get; private set; }   // signal marks drawn this frame (tests and the dev readout)

        /// <summary>Turns Netsight vision's look on or off. The map (SetOpen) wins: never both.</summary>
        public void SetVision(bool on)
        {
            if (on == VisionOpen) return;
            VisionOpen = on;
            if (on && Open) return;   // the map owns the screen while it is open (vision's look goes off when the map opens: the runner clears it first)
            ApplyVisionLook(on);
        }

        // The Wire look is the Flat Kit thread's HlNetsightVision (the whole world as navy wire; mechs, vaults, hazards and pods in their own colours; State mobs
        // and cameras keep their red State look, kr0 report 3450d579). This view adds what it cannot know: the vision cursor, the hand's footprints, hazard areas and the camera scan fans, the last
        // two shown only for what Trace has revealed.
        void ApplyVisionLook(bool on)
        {
            if (root == null) return;
            root.gameObject.SetActive(on);
            if (on) HlNetsightVision.Palette = ColorVision.Mode == ColorVision.Kind.Off ? NsPalette.Default : NsPalette.ColourBlind;
            HlNetsightVision.Set(on);
            if (!on) HideDashes(0);
        }

        /// <summary>Alpha quantised so the NetMark material cache stays small.</summary>
        static Color Fa(Color c, float a) { c.a = Mathf.Round(Mathf.Clamp01(a) * 5f) / 5f; return c; }

        void RenderVision()
        {
            if (!VisionOpen || Open || raid == null) return;
            float t = Time.unscaledTime;
            bool calm = FeelSettings.Reduced;
            float phase = calm ? 0f : t * 1.6f;
            dashUsed = 0; VisionMarks = 0;
            for (int i = 0; i < Metr0niks.Core.Loadout.HandSize; i++) handNow[i] = HandPower(i);
            if (VisionPlacing && !raid.FlPowersHidden) DrawHandFootprints(phase);
            // the vision cursor: a grid cell, while a power is armed
            float g = HlTune.VisionGrid * 0.5f;
            if (VisionPlacing) Dash(VisionCursorColour).Rect(Cursor.x - g, Cursor.z - g, Cursor.x + g, Cursor.z + g, Cursor.y + 0.5f, DashWidth, 0.8f, 0.2f, 0f);
            var me = LocalMech;
            // cameras and their scan paths
            DrawVisionCams(raid.Cameras, TraceIntel.Kind.Camera, false, t, calm, phase);
            if (raid.LibCamsShown || raid.FlFirstLook) DrawVisionCams(raid.LibCameras, TraceIntel.Kind.LibCamera, true, t, calm, phase);
            DrawTraced(phase);
            // crew hazards
            for (int i = 0; i < raid.Hazards.Count; i++)
            {
                var hz = raid.Hazards[i]; var rec = hz.Rec;
                if (hz.State == HazardState.Spent) continue;
                var c = CrewHazardFeel.Centre(rec);
                if ((c.x - me.X) * (c.x - me.X) + (c.z - me.Z) * (c.z - me.Z) > VisionHazardRange * VisionHazardRange) continue;
                if (CrewHazardFeel.IsDisc(rec)) Dash(VisionHazard).Ring(new Vector3(rec.DX, CrewHazardFeel.Floor(rec) + HazardLift, rec.DZ), CrewHazardFeel.DiscR(raid, rec), DashWidth, DashLen, DashGap, phase);
                else foreach (var r in rec.Rects) Dash(VisionHazard).Rect(r.X0, r.Z0, r.X1, r.Z1, r.Y + HazardLift, DashWidth, DashLen, DashGap, phase);
                VisionMarks++;
            }
            HideDashes(dashUsed);
        }

        // kr0 2026-12-06 (feedback 303d30fc): "after doing trace, the cameras and vaults and enemies should be more visible on netsight vision". The wire
        // colours alone get lost behind buildings, so every thing Trace revealed also gets a mark drawn over walls: a ring at its feet and a tall beacon
        // (a mob red, a vault green with a square at its door, a camera amber with a square at its lens), fading with the reveal (TraceIntel).
        public const float TraceBeacon = 14f;       // m a vault or camera beacon rises
        public const float TraceMobBeacon = 8f;     // m a mob's beacon rises above its head
        public const int TraceMobMarks = 40;        // the most mobs marked in one frame (pool bound)
        void DrawTraced(float phase)
        {
            float w = DashWidth * 1.2f;
            int mobs = 0;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive || mobs >= TraceMobMarks) continue;
                float a = TraceIntel.Alpha(TraceIntel.Kind.Enemy, e.Id); if (a <= 0f) continue;
                var col = Fa(VisionMob, a);
                float top = e.Y + Mathf.Max(e.H, 2f);
                Dash(col).Ring(new Vector3(e.X, e.Y + 0.3f, e.Z), Mathf.Max(e.R, 1f) + 1.2f, w, 1.4f, 0.9f, phase);
                Dash(col).Line(new Vector3(e.X, top + 1f, e.Z), new Vector3(e.X, top + TraceMobBeacon, e.Z), w, 1.2f, 0.6f, -phase * 2f);
                mobs++; VisionMarks++;
            }
            var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++)
            {
                var v = vs[i]; if (v.Cracked) continue;
                float a = TraceIntel.Alpha(TraceIntel.Kind.Vault, i); if (a <= 0f) continue;
                var col = Fa(VisionVault, a);
                Dash(col).Square(new Vector3(v.X, v.Floor + 0.3f, v.Z), 3f, w, 1.5f, 1f, phase);
                Dash(col).Line(new Vector3(v.X, v.Floor + 1f, v.Z), new Vector3(v.X, v.Floor + TraceBeacon, v.Z), w * 1.2f, 1.6f, 0.6f, -phase * 2f);
                VisionMarks++;
            }
            TracedCams(raid.Cameras, TraceIntel.Kind.Camera, w, phase);
            if (raid.LibCamsShown || raid.FlFirstLook) TracedCams(raid.LibCameras, TraceIntel.Kind.LibCamera, w, phase);
        }

        void TracedCams(System.Collections.Generic.IReadOnlyList<VaultCamera> cs, TraceIntel.Kind kind, float w, float phase)
        {
            if (cs == null) return;
            for (int i = 0; i < cs.Count; i++)
            {
                var c = cs[i]; if (c.Broken) continue;
                float a = TraceIntel.Alpha(kind, i); if (a <= 0f) continue;
                var col = Fa(VisionCamera, a);
                Dash(col).Square(new Vector3(c.X, c.Y, c.Z), 1.6f, w, 0.8f, 0.5f, phase);
                Dash(col).Line(new Vector3(c.X, c.Y + 1.5f, c.Z), new Vector3(c.X, c.Y + TraceBeacon, c.Z), w * 1.2f, 1.6f, 0.6f, -phase * 2f);
            }
        }

        // A camera: an amber square at the lens and its scan path, a yellow fan on the ground (the sweep's two edges, the arc at its reach and the beam now).
        void DrawVisionCams(System.Collections.Generic.IReadOnlyList<VaultCamera> cs, TraceIntel.Kind kind, bool lib, float t, bool calm, float phase)
        {
            if (cs == null) return;
            var vs = raid.Vaults;
            for (int i = 0; i < cs.Count; i++)
            {
                var c = cs[i]; if (c.Broken) continue;
                float a = TraceIntel.Alpha(kind, i); if (a <= 0f) continue;
                float tx, tz;
                if (lib) { tx = raid.LibX; tz = raid.LibZ; }
                else if (c.Vault >= 0 && c.Vault < vs.Count) { tx = vs[c.Vault].X; tz = vs[c.Vault].Z; }
                else continue;
                var lens = new Vector3(c.X, c.Y, c.Z);
                float yaw = Mathf.Atan2(tx - c.X, tz - c.Z) * Mathf.Rad2Deg, reach = VaultFeel.LibBeamReach, half = VaultFeel.LibSweepDeg;
                float floor = NetsightBlend.CursorFloor(raid, c.X, c.Z) + 0.3f;
                Vector3 At(float deg) { float r = (yaw + deg) * Mathf.Deg2Rad; return new Vector3(c.X + Mathf.Sin(r) * reach, floor, c.Z + Mathf.Cos(r) * reach); }
                var foot = new Vector3(c.X, floor, c.Z);
                var scan = Fa(VisionScan, a * 0.85f);
                Dash(scan).Line(foot, At(-half), DashWidth * 0.6f, 1.2f, 0.8f, -phase);
                Dash(scan).Line(foot, At(half), DashWidth * 0.6f, 1.2f, 0.8f, -phase);
                var arc = Dash(scan);
                for (int s = 0; s < 6; s++) arc.Line(At(-half + s * half / 3f), At(-half + (s + 1) * half / 3f), DashWidth * 0.6f, 1f, 0.5f, phase);
                Dash(Fa(VisionScan, a)).Line(lens, At(VaultFeel.LibSweep(t, i, calm)), DashWidth * 0.9f, 2f, 0.4f, -phase * 2f);
                VisionMarks++;
            }
        }
    }
}
