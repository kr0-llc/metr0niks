using System.Reflection;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Lab
{
    // Puts a lab-built Raid into the running HlRunner. HlRunner.Restart builds its Raid with RulesProfile.Default and waves on and
    // has no parameter for either (read-only file, so the lab cannot add one). So: Restart (the public path: views, HUD, camera,
    // log and pilot are reset), then swap in the Raid that carries the lab's rules and re-point the three views at it.
    // Asked of the lead: Restart(..., RulesProfile rules, bool waves); then this class shrinks to one call.
    public static class LabRunnerLink
    {
        static readonly FieldInfo RaidField = typeof(HlRunner).GetField("<Raid>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);

        public static bool Available => RaidField != null;

        public static bool Rebuild(HlRunner r, LabSession s)
        {
            if (!Available) { Debug.LogError("Lab: HlRunner.Raid has no settable backing field; the lab cannot rebuild with its rules."); return false; }
            r.Spec = s.Spec();                 // the throwaway raid Restart builds is the small arena (or the Undercity), never a wrong district
            r.Restart(null, s.Level, null);
            var raid = s.Build(r.Seed);
            RaidField.SetValue(r, raid);
            r.DistrictView.Init(raid.District); r.Actors.Init(raid); r.Net.Init(raid, r.DistrictView);
            var m = raid.Mechs[0];
            r.Net.Cursor = new Vector3(m.X + 20, m.Y, m.Z);
            r.Chase.Yaw = m.Aim * Mathf.Rad2Deg; r.Chase.Pitch = 12f;
            return true;
        }
    }
}
