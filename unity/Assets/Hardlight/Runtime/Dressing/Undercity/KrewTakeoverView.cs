using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Krew's takeover, seen (GDD-D269, Undercity ads takeover slice 1). Reads the raid each frame and hands the timeline's inputs to the shaders as globals; the
    // timeline itself runs per pixel (Shaders/Holo/HlKrew.hlsl, the CPU twin KrewTakeover.cs). View only: it reads relays, the activation, the charge and the phase,
    // and changes nothing. Time is Raid.Tick x Dt, so a pause, a catch-up and every co-op peer agree. Zero allocation per frame: the arrays and ids are made once.
    //
    // Globals: _KrewNow, _KrewRelay[4] (x, z, spliced at s), _KrewUplink (x, z, activated s, taken s), _KrewShare, _KrewHeld, _KrewCalm, _KrewFrontT0, and _HlKrewLamp (x, z,
    // activated s or -1, now: HlInkLit's road lamps stutter once as the front passes). The per-screen mix (KrewTakeover.ScreenMix) is filled here for the wet-street spill.
    // `look adpirate` is a dev preview: a fake activation at the focus, when no real one is running.
    public sealed class KrewTakeoverView : MonoBehaviour
    {
        static readonly int NowId = Shader.PropertyToID("_KrewNow"), RelayId = Shader.PropertyToID("_KrewRelay"), UplinkId = Shader.PropertyToID("_KrewUplink"), ShareId = Shader.PropertyToID("_KrewShare"),
            HeldId = Shader.PropertyToID("_KrewHeld"), CalmId = Shader.PropertyToID("_KrewCalm"), FrontId = Shader.PropertyToID("_KrewFrontT0"), LampId = Shader.PropertyToID("_HlKrewLamp");

        readonly KrewTakeover.Frame frame = new KrewTakeover.Frame();
        readonly Vector4[] relayV = new Vector4[KrewTakeover.MaxRelays];
        List<UndercityLandmark.Screen> plan; uint[] seeds; float[] cx, cz;
        Raid lastRaid; float takenAt = -1f; bool wasChoose, seenFirst; float previewT0 = -1f;

        public void Init(List<UndercityLandmark.Screen> screens)
        {
            plan = screens; int n = Mathf.Min(screens.Count, KrewTakeover.MaxScreens);
            seeds = new uint[n]; cx = new float[n]; cz = new float[n];
            for (int k = 0; k < n; k++)
            {
                var s = screens[k]; UndercityLandmark.Basis(s, out _, out _, out _, out var ctr);
                seeds[k] = KrewTakeover.Seed(s.Look); cx[k] = ctr.x; cz[k] = ctr.z;
            }
            Off();
            gameObject.AddComponent<KrewTakeoverFeel>().Init(screens);   // the juicer's sound for it (view only)
        }

        void OnEnable() { Off(); }
        void OnDisable() { Off(); }

        void LateUpdate()
        {
            var runner = HlRunner.Instance; var raid = runner != null ? runner.Raid : null;
            if (raid == null) { Off(); return; }
            Step(raid, Held(runner), FeelSettings.Reduced, LookProfile.AdPirate);
        }

        /// Krew-held: op 1 (First Light's Undercity op) is done. Solo and host read their campaign; a guest reads the room's map state, so both peers agree.
        static bool Held(HlRunner runner)
        {
            var g = runner.Game; if (g == null) return false;
            if (g.Link != null && g.Link.Client != null && g.Link.Client.MapBytes != null)
            {
                var m = new CityMapState(); if (m.Decode(g.Link.Client.MapBytes) == null) { m.UseRoom = true; return m.State(Ops.FirstLight) == DistrictState.Done; }
            }
            var p = g.Campaign != null ? g.Campaign.Progress : null;
            return p != null && p.IsDone(Ops.FirstLight);
        }

        /// One frame: reads the raid, fills the frame, sets the globals and the per-screen mix. Public for a test.
        public void Step(Raid r, bool held, bool reduced, bool preview)
        {
            if (!ReferenceEquals(r, lastRaid)) { lastRaid = r; takenAt = -1f; wasChoose = false; seenFirst = false; previewT0 = -1f; }
            Fill(frame, r, held, reduced, ref takenAt, ref wasChoose, ref seenFirst);
            if (preview && !held && frame.Activated < 0f)   // `look adpirate`: a fake activation at the focus (the first mech), the front leaving it now
            {
                if (previewT0 < 0f) previewT0 = frame.Now;
                if (r.Mechs.Count > 0) { frame.UpX = r.Mechs[0].X; frame.UpZ = r.Mechs[0].Z; }
                frame.Activated = previewT0;
            }
            else if (!preview) previewT0 = -1f;
            Publish();
        }

        /// The raid's numbers into the frame (a test calls this on a built raid). takenAt, wasChoose and seenFirst are the view's memory of the Choose phase.
        public static void Fill(KrewTakeover.Frame f, Raid r, bool held, bool reduced, ref float takenAt, ref bool wasChoose, ref bool seenFirst)
        {
            const float dt = FixedClock.Dt;
            f.Now = r.Tick * dt; f.Held = held; f.Reduced = reduced; f.Share = Mathf.Clamp01(r.Charge);
            var ex = r.Level != null ? r.Level.Extract : null;
            if (ex != null && ex.Length >= 3) { f.UpX = ex[0]; f.UpZ = ex[2]; }
            f.Activated = r.ActivatedAt >= 0 ? r.ActivatedAt * dt : -1f;
            bool choose = r.Phase >= ExtractPhase.Choose;
            if (choose && !wasChoose) takenAt = seenFirst ? f.Now : f.Now - 1000f;   // taken just now, or already when this view first looked: no replay
            if (!choose) takenAt = -1f;
            wasChoose = choose; seenFirst = true; f.Taken = takenAt;
            var rel = r.Relays; int n = rel.Count;
            for (int i = 0; i < KrewTakeover.MaxRelays; i++)
            {
                if (i < n) { var q = rel[i]; f.Relay(i, q.X, q.Z, q.SplicedTick >= 0 ? q.SplicedTick * dt : -1f); }
                else f.Relay(i, 0f, 0f, -1f);
            }
        }

        void Publish()
        {
            var f = frame;
            for (int i = 0; i < KrewTakeover.MaxRelays; i++) relayV[i] = new Vector4(f.Relays[i * 4], f.Relays[i * 4 + 1], f.Relays[i * 4 + 2], 0f);
            Shader.SetGlobalVectorArray(RelayId, relayV);
            Shader.SetGlobalVector(UplinkId, new Vector4(f.UpX, f.UpZ, f.Activated, f.Taken));
            Shader.SetGlobalFloat(NowId, f.Now); Shader.SetGlobalFloat(ShareId, f.Share); Shader.SetGlobalFloat(HeldId, f.Held ? 1f : 0f);
            Shader.SetGlobalFloat(CalmId, f.Reduced ? 1f : 0f); Shader.SetGlobalFloat(FrontId, f.Activated);
            Shader.SetGlobalVector(LampId, new Vector4(f.UpX, f.UpZ, f.Reduced ? -1f : f.Activated, f.Now));
            for (int k = 0; k < seeds.Length; k++)
            {
                var res = KrewTakeover.Eval(f, cx[k], cz[k], seeds[k]); int look = plan[k].Look;
                if (look >= 0 && look < KrewTakeover.MaxScreens) { KrewTakeover.ScreenMix[look] = KrewTakeover.KrewMix(res); KrewTakeover.ScreenRestored[look] = res.Face == KrewTakeover.Face.Restored; }
            }
        }

        /// Everything off: the globals say "no takeover" (a time of -1 sorts before everything), the spill goes back to the faces' own light.
        static readonly Vector4[] offRelay = { new Vector4(0, 0, -1, 0), new Vector4(0, 0, -1, 0), new Vector4(0, 0, -1, 0), new Vector4(0, 0, -1, 0) };
        static void Off()
        {
            Shader.SetGlobalVectorArray(RelayId, offRelay); Shader.SetGlobalVector(UplinkId, new Vector4(0f, 0f, -1f, -1f));
            Shader.SetGlobalFloat(NowId, 0f); Shader.SetGlobalFloat(ShareId, 0f); Shader.SetGlobalFloat(HeldId, 0f); Shader.SetGlobalFloat(CalmId, 0f); Shader.SetGlobalFloat(FrontId, -1f);
            Shader.SetGlobalVector(LampId, new Vector4(0f, 0f, -1f, 0f));
            KrewTakeover.ClearMix();
        }
    }
}
