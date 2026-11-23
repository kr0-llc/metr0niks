using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Cloud save (TDD-D53): on WebGL, a signed-in player's campaign follows the account. The game does not wait: Start loads the local
    // save, and while the title is up this polls until the page says who is signed in, then takes a newer cloud save over the local one.
    // Left the title first: skipped for the session (no adoption, no pushes); the next load decides. Store.Cloud is null off WebGL.
    public sealed partial class HlGame
    {
        bool cloudStarted, cloudSkipped;

        void CloudTick()
        {
            var st = Store;
            if (st == null || st.Cloud == null || cloudSkipped) return;
            if (!cloudStarted) { cloudStarted = true; st.Cloud.GameStarted(); }
            if (st.CloudDecided) return;
            if (Phase != Phase.Title || !PersistCampaign)
            {
                if (Phase != Phase.Title) { cloudSkipped = true; Debug.Log("[Hardlight] cloud save: the game left the title before the page was ready; the next load decides"); }
                return;
            }
            var s = st.TryAdoptCloud();
            if (s == null) { if (st.CloudBad != null) Debug.LogWarning("[Hardlight] " + st.CloudBad); return; }
            ReplacingCampaign();
            Campaign = new Campaign(s); LoadError = null;
            if (Campaign.ResolveInterrupted()) { Save(s); Toast = "Your last mission was left mid-way: it counts as a death."; }
            ShowTitle();
        }
    }
}
