using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The salvage crate on the carrier Elite's back (GDD-D88): a gold-banded case with a lit seam, strapped behind the shell, shown
    // while Raid.CarrierId is this enemy. A view of sim state only; when the Elite falls it vanishes and the sim's CrateDropped
    // puts the crate on the ground (ItemFx).
    public sealed partial class EnemyView
    {
        Transform crateOnBack;

        public void SetCarrier(Enemy e, bool carrying)
        {
            if (!carrying) { if (crateOnBack != null && crateOnBack.gameObject.activeSelf) crateOnBack.gameObject.SetActive(false); return; }
            if (crateOnBack == null) BuildCrateOnBack(e);
            if (!crateOnBack.gameObject.activeSelf) crateOnBack.gameObject.SetActive(true);
            crateOnBack.localScale = Vector3.one * (1f + (Feel.FeelSettings.Reduced ? 0f : 0.04f * Mathf.Sin(Time.time * 4f)));   // a slow throb: the lure
        }

        void BuildCrateOnBack(Enemy e)
        {
            float h = Mathf.Max(e.H, 2f), r = Mathf.Max(e.R, 1f);
            var root = PInk.Pivot(transform, "carried crate", new Vector3(0, h * 0.62f, -r * 0.95f));
            crateOnBack = root;
            var gold = M(PInk.Hex("ffd34d"), true); var dark = M(Feel.HlPalette.GovDark);
            float s = h * 0.34f;
            PInk.Box(root, Vector3.zero, new Vector3(s, s * 0.8f, s * 0.8f), dark);
            foreach (var x in new[] { -0.3f, 0.3f }) PInk.Box(root, new Vector3(x * s, 0, 0), new Vector3(s * 0.12f, s * 0.86f, s * 0.86f), gold);   // gold bands
            PInk.Box(root, new Vector3(0, s * 0.42f, 0), new Vector3(s * 0.7f, s * 0.05f, s * 0.2f), gold);                                      // the lit seam
            foreach (var rr in root.GetComponentsInChildren<MeshRenderer>(true)) rr.renderingLayerMask = (rr.renderingLayerMask & ~Feel.HlLook.ActorLayer) | Feel.HlLook.EnemyLayer; rendsDirty = true;   // enemy mask only
            if (eliteView != null)
            {
                // the Riot Captain carries it on the base's back, behind the torso, and it rides the gait
                root.SetParent(eliteView.Rig.Base, false);
                root.localPosition = EliteRigData.CrateSeat * eliteView.Rig.Mpu;
            }
            root.gameObject.SetActive(false);
        }
    }
}
