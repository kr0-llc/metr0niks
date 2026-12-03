using Hardlight.Sim;
using Hardlight.Runtime.Feel;
using UnityEngine;

namespace Hardlight.Runtime
{
    // GDD-D267 (kr0 2026-12-03): Netsight vision (Tab). The street view stays (the pilot keeps moving), the district turns to the Netsight hologram,
    // and the grid's signals are drawn over walls in colours that are easy to tell apart: State camera scan paths (yellow sweep fans), the
    // cameras (amber), vaults (green), mobs (red), crew hazards (violet) and pods (white). Mobs, cameras, vaults and pods show while Trace has
    // them revealed (TraceIntel, fading out); hazards and mobs within VisionSense always show. The vision cursor (Cursor, set from HlInput's
    // VisionCursor) carries the hand's footprints, where 1 to 3 cast.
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
        public int VisionMarks { get; private set; }   // signal marks drawn this frame (tests and the dev readout)

        /// <summary>Turns Netsight vision's look on or off. The map (SetOpen) wins: never both.</summary>
        public void SetVision(bool on)
        {
            if (on == VisionOpen) return;
            VisionOpen = on;
            if (Open) return;   // the map owns the hologram while it is open
            ApplyVisionLook(on);
        }

        void ApplyVisionLook(bool on)
        {
            if (root == null) return;
            root.gameObject.SetActive(on);
            if (on)
            {
                reveal = 0f;
                if (netMat != null) netMat.SetFloat("_Reveal", 0f);
                swap.Begin(district.transform, netMat);
                fogWas = RenderSettings.fog; RenderSettings.fog = false;
                if (ink != null) ink.netsight = 1f;
            }
            else
            {
                swap.End();
                if (fogWas) RenderSettings.fog = true;
                if (ink != null) ink.netsight = 0f;
                HideDashes(0);
            }
        }

        /// <summary>Alpha quantised so the NetMark material cache stays small.</summary>
        static Color Fa(Color c, float a) { c.a = Mathf.Round(Mathf.Clamp01(a) * 5f) / 5f; return c; }

        void RenderVision()
        {
            if (!VisionOpen || Open || raid == null) return;
            float t = Time.unscaledTime;
            bool calm = FeelSettings.Reduced;
            reveal = Mathf.MoveTowards(reveal, 1f, Time.unscaledDeltaTime / RevealTime);
            if (netMat != null) netMat.SetFloat("_Reveal", reveal * reveal * (3f - 2f * reveal));
            Shader.SetGlobalFloat("_HlCalm", calm ? 1f : 0f);
            float phase = calm ? 0f : t * 1.6f;
            dashUsed = 0; VisionMarks = 0;
            for (int i = 0; i < Metr0niks.Core.Loadout.HandSize; i++) handNow[i] = HandPower(i);
            if (!raid.FlPowersHidden) DrawHandFootprints(phase);
            // the vision cursor: a grid cell
            float g = HlTune.VisionGrid * 0.5f;
            Dash(VisionCursorColour).Rect(Cursor.x - g, Cursor.z - g, Cursor.x + g, Cursor.z + g, Cursor.y + 0.5f, DashWidth, 0.8f, 0.2f, 0f);
            var me = LocalMech;
            // mobs
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive) continue;
                float a = TraceIntel.Alpha(TraceIntel.Kind.Enemy, e.Id);
                if (a <= 0f && (e.X - me.X) * (e.X - me.X) + (e.Z - me.Z) * (e.Z - me.Z) <= VisionSense * VisionSense) a = 1f;
                if (a <= 0f) continue;
                var d = Dash(Fa(VisionMob, a));
                d.Ring(new Vector3(e.X, e.Y + 0.4f, e.Z), e.R + 1f, DashWidth, DashLen * 0.6f, DashGap * 0.4f, phase);
                VisionMarks++;
            }
            // cameras and their scan paths
            DrawVisionCams(raid.Cameras, TraceIntel.Kind.Camera, false, t, calm, phase);
            if (raid.LibCamsShown || raid.FlFirstLook) DrawVisionCams(raid.LibCameras, TraceIntel.Kind.LibCamera, true, t, calm, phase);
            // vaults
            var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++)
            {
                if (vs[i].Cracked) continue;
                float a = TraceIntel.Alpha(TraceIntel.Kind.Vault, i); if (a <= 0f) continue;
                Dash(Fa(VisionVault, a)).Square(new Vector3(vs[i].X, vs[i].Floor + 0.5f, vs[i].Z), 3f, DashWidth * 1.2f, 1.2f, 0.6f, phase);
                VisionMarks++;
            }
            // pods
            foreach (var o in raid.Pods)
            {
                float a = !o.Landed && o.T > 0f ? 1f : TraceIntel.Alpha(TraceIntel.Kind.Pod, o.Id); if (a <= 0f) continue;
                Dash(Fa(VisionPod, a)).Square(new Vector3(o.X, o.Y + 0.4f, o.Z), 1.6f, DashWidth, 0.8f, 0.5f, phase);
                VisionMarks++;
            }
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
                Dash(Fa(VisionCamera, a)).Square(lens, 1.2f, DashWidth * 1.4f, 0.6f, 0.2f, 0f);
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
