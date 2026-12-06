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
        Raid lastRaid; float previewT0 = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void InitGlobals() { Off(); }   // "not yet" (-1) before any view runs, never a time of 0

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

        // The decoded room state is cached by the MapBytes reference: a guest decodes once per new array, not once a frame.
        static byte[] heldKey; static bool heldRoom; static readonly CityMapState heldMap = new CityMapState { UseRoom = true };

        /// Krew-held: op 1 (First Light's Undercity op) is done. Solo and host read their campaign; a guest reads the room's map state, so both peers agree (no room state yet: not held).
        public static bool Held(HlRunner runner)
        {
            var g = runner.Game; if (g == null) return false;
            var guest = g.Link != null && g.Link.Client != null;
            return HeldFrom(guest, guest ? g.Link.Client.MapBytes : null, g.Campaign != null ? g.Campaign.Progress : null);
        }

        /// The pure read behind Held: a guest's room bytes (cached by reference, no allocation after the first decode) or a solo or host campaign's progress.
        public static bool HeldFrom(bool guest, byte[] mapBytes, OpProgress progress)
        {
            if (guest)
            {
                if (mapBytes == null) return false;
                if (!ReferenceEquals(mapBytes, heldKey)) { heldKey = mapBytes; heldRoom = heldMap.Decode(mapBytes) == null && heldMap.State(Ops.FirstLight) == DistrictState.Done; }
                return heldRoom;
            }
            return progress != null && progress.IsDone(Ops.FirstLight);
        }

        /// One frame: reads the raid, fills the frame, sets the globals and the per-screen mix. Public for a test.
        public void Step(Raid r, bool held, bool reduced, bool preview)
        {
            if (!ReferenceEquals(r, lastRaid)) { lastRaid = r; previewT0 = -1f; }
            Fill(frame, r, held, reduced);
            if (preview && !held && frame.Activated < 0f)   // `look adpirate`: a fake activation at the focus (the first mech), the front leaving it now
            {
                if (previewT0 < 0f) previewT0 = frame.Now;
                if (r.Mechs.Count > 0) { frame.UpX = r.Mechs[0].X; frame.UpZ = r.Mechs[0].Z; }
                frame.Activated = previewT0;
            }
            else if (!preview) previewT0 = -1f;
            Publish();
        }

        /// The raid's numbers into the frame (a test calls this on a built raid). The activation, the front, the hold and the taken beat belong to the Uplink raid alone (the one whose
        /// extract takes the node); a Krew-held revisit shows the faces on any Undercity raid, and the splice teases show wherever relays exist. Taken is the phase's own tick, the same on every peer.
        public static void Fill(KrewTakeover.Frame f, Raid r, bool held, bool reduced)
        {
            const float dt = FixedClock.Dt;
            bool uplink = r.Spec.Kind == RaidKind.Uplink;
            f.Now = r.Tick * dt; f.Held = held; f.Reduced = reduced; f.Share = uplink ? Mathf.Clamp01(r.Charge) : 0f;
            var ex = r.Level != null ? r.Level.Extract : null;
            if (ex != null && ex.Length >= 3) { f.UpX = ex[0]; f.UpZ = ex[2]; }
            f.Activated = uplink && r.ActivatedAt >= 0 ? r.ActivatedAt * dt : -1f;
            f.Taken = uplink && r.Phase >= ExtractPhase.Choose ? r.PhaseTick * dt : -1f;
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
            Shader.SetGlobalVector(LampId, new Vector4(f.UpX, f.UpZ, f.Reduced || f.Held ? -1f : f.Activated, f.Now));   // no stutter when reduced or on a Krew-held revisit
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
