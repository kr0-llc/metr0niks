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

        // Kr0 2026-11-23 ("google login should allow us to save state"): a player signed in on the page (state 2) gets disk saves for the
        // session (PersistCampaign on) and the cloud decides local against account. Guests and pages without HlAccount stay as before: the
        // 2026-11-18 choice (resume code only, PersistCampaign untouched) stands for everyone else.
        void CloudTick()
        {
            var st = Store;
            if (st == null || st.Cloud == null || cloudSkipped) return;
            if (!cloudStarted) { cloudStarted = true; st.Cloud.GameStarted(); }
            if (st.CloudDecided) return;
            if (Phase != Phase.Title) { cloudSkipped = true; Debug.Log("[Hardlight] cloud save: the game left the title before the page was ready; the next load decides"); return; }
            if (st.Cloud.State() == 0) return;
            if (st.Cloud.State() == 2 && Campaign != null) { cloudSkipped = true; Debug.Log("[Hardlight] cloud save: a campaign is already in memory; not replacing it this session"); return; }
            if (st.Cloud.State() == 2) PersistCampaign = true;
            var s = st.TryAdoptCloud();
            if (s != null) { if (st.AdoptedOverLocal) Toast = "Loaded your cloud save."; }
            else if (st.CloudBad != null) Debug.LogWarning("[Hardlight] " + st.CloudBad);
            string cloudErr = s == null ? st.LastError : null;   // the cloud's own error (bad JSON, adopt write), kept when Load runs next
            if (s == null && PersistCampaign)   // the local file, when the cloud did not take over
            {
                s = st.Load();
                string was = LoadError;
                LoadError = s == null ? (st.LastError ?? cloudErr) : cloudErr;
                if (s == null && LoadError != was) ShowTitle();
            }
            else if (s == null && cloudErr != null && cloudErr != LoadError) { LoadError = cloudErr; ShowTitle(); }
            if (s == null) return;
            ReplacingCampaign();
            Campaign = new Campaign(s);
            if (Campaign.ResolveInterrupted()) { Save(s); Toast = "Your last mission was left mid-way: it counts as a death."; }
            ShowTitle();
        }
    }
}
