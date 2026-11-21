using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // The Foundry hazards (slice 8, GDD-D131; BOARD.md "Foundry hazards" Juicer brief). Views only (TDD-D16): it reads Raid.Pools, Raid.Vents,
    // Raid.InSteam, Raid.InPool, Raid.ChimneyCracked and District.ToppleStep/ToppleT/ToppleStack/ToppleFall, and the six hazard events, and never writes
    // a rule. FeelCues is silent for those events and for MechHit B 8 (HazardCues.Owns): this view plays them.
    //   pool     a white-hot rim drawn exactly on the pool's square (its hit test), an orange glow quad and a point light; it pulses slowly (steady with
    //            reduced effects) and dims to a dark crust over the last CoolAt s; a hiss, steam and sparks on the spill (GF-6)
    //   burning  an enemy in a pool (Raid.InPool) gets white-hot sparks at its feet and smoke (GF-6); a kill inside a live pool counts on a world
    //            "CRUSHED x N" chip over the pool, open while it burns, with a pink scrap burst at the body (GF-7)
    //   my slag  the first slag hit after a gap: one damage flash and a sizzle; then an orange burn edge and a hiss every BurnHissEvery s while it
    //            burns, no flash per pulse (GF-8)
    //   vent     cue: an ink ground ring at VentJetR, a growing white plume and a hiss (GF-12); jet: a steam column VentJetH tall, the blast, a hiss on
    //            the nearest jet; its last EndWarn s thin the column and drop the hiss's pitch (GF-4); dithered to Dither near my mech, on the camera
    //            line and over the Convoy truck
    //   steam    my mech hidden: a soft white edge and an "IN STEAM" tag whose bar drains with the jet and fades in its last second (GF-4)
    //   block    SteamBlock: a red scatter at the column's edge toward the sniper and a crackle (GF-5)
    //   chimney  a faint dashed lane on the fall rect from ChimneyCracked (GF-10); footprint and lane red through the creak and the swing; a ghost of
    //            the stack swings onto the lane over ChimneySwing and is gone on the sim's lay-down (B 2), which plays the boom, the dust run and the shake
    // Pooled: at most MaxPools pool views and MaxVents vent views, built once a raid; no allocation per frame. Never strobes.

    /// The events this view owns: the generic table (FeelCues) says nothing for them.
    public static class HazardCues
    {
        public const int SlagHit = 8;   // MechHit B: a slag pool's pulse

        public static bool Owns(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.PoolStart: case HlEv.PoolEnd: case HlEv.VentPhase: case HlEv.SteamHide: case HlEv.ChimneyTopple: case HlEv.SteamBlock: return true;
                case HlEv.MechHit: return e.B == SlagHit;
                default: return false;
            }
        }
    }

    /// Pure numbers behind the hazard view; the EditMode tests read them.
    public static class HazardFeel
    {
        public const int MaxPools = 6, MaxVents = 16, RingPoints = 40, MaxBurning = 8;
        public const float StreetY = 1f, RimLift = 0.08f, RimWidth = 0.4f, PulseHz = 1.2f, CoolAt = 1.5f, PoolFade = 0.6f, FillAlpha = 0.5f;
        public const float LampRange = 14f, LampIntensity = 2.6f, LampLift = 2.5f;
        public const float SlagGap = 0.5f, EntryFlash = 0.45f, BurnEdge = 0.3f, BurnHissEvery = 0.45f;
        public const float EndWarn = 1f, ThinFloor = 0.3f, ColumnAlpha = 0.38f, Dither = 0.3f, CueHeight = 0.35f, SteamEdge = 0.28f, TagBar = 220f;
        public const float HearR = 45f, VentShowR = 110f, JetHissEvery = 0.45f, PlumeEvery = 0.14f, RingWidth = 0.5f;
        public const float SmokeEvery = 0.25f, SmokeR = 90f, ScatterUp = 4f;
        public const float CrushRise = 5f, CrushHold = 1.5f, CrushHeight = 1.3f;
        public const float LaneDashed = 0.5f, LaneRed = 0.85f, LaneFill = 0.22f, FootFill = 0.4f, LaneHz = 1.5f, LaneLift = 0.1f, DustEvery = 6f;
        public const string SteamTag = "IN STEAM", CrushText = "CRUSHED x";
        public static readonly Vector2 TagAt = new Vector2(0, -170);   // under the crosshair on the 1920 x 1080 canvas
        public static readonly Color SlagHot = new Color(1f, 0.95f, 0.78f), Slag = new Color(1f, 0.48f, 0.1f), SlagCool = new Color(0.45f, 0.16f, 0.1f);
        public static readonly Color SteamWhite = new Color(0.94f, 0.95f, 1f), InkDark = new Color(0.10f, 0.086f, 0.15f);

        public static int Count(int n, bool reduced) => reduced ? Mathf.Max(1, n / 2) : n;

        /// 1 while the slag is hot, falling to 0.25 over the last CoolAt seconds (the pool cooling reads before it ends).
        public static float Cooling(float left) => Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(left / CoolAt));

        /// The rim's alpha: a slow pulse (PulseHz, never faster; steady with reduced effects) times the cooling.
        public static float RimAlpha(float time, float left, bool reduced) => (reduced ? 0.9f : 0.8f + 0.2f * Mathf.Sin(time * PulseHz * 2f * Mathf.PI)) * Cooling(left);

        public static Color RimColour(float left) => Color.Lerp(SlagCool, SlagHot, Mathf.Clamp01(left / CoolAt));

        /// The rim's four corners: exactly the pool's square (its hit test, GF-6), on its floor.
        public static void Rim(SlagPool p, Vector3[] four)
        {
            float y = p.Y + RimLift;
            four[0] = new Vector3(p.X0, y, p.Z0); four[1] = new Vector3(p.X0, y, p.Z1); four[2] = new Vector3(p.X1, y, p.Z1); four[3] = new Vector3(p.X1, y, p.Z0);
        }

        /// A kill at (x, y, z) (EnemyKilled's point: the body's centre) counts for the pool when it lies over the square and near its floor.
        public static bool KilledIn(SlagPool p, float x, float y, float z, float reachY) => p != null && p.Contains(x, z) && y >= p.Y - 1f && y <= p.Y + reachY + 6f;

        /// The jet's last EndWarn seconds (GF-4): 1 until then, thinning to ThinFloor as it ends.
        public static float JetThin(float left) => left >= EndWarn ? 1f : Mathf.Lerp(ThinFloor, 1f, Mathf.Clamp01(left / EndWarn));
        /// The jet's hiss: drops in pitch through its last second.
        public static float HissPitch(float left) => left >= EndWarn ? 1.1f : Mathf.Lerp(0.6f, 1.1f, Mathf.Clamp01(left / EndWarn));
        /// The column's alpha: thinning at the end, dithered near my mech, on the camera line or over the truck (GF-12).
        public static float ColumnAlphaFor(float left, bool dither) => ColumnAlpha * JetThin(left) * (dither ? Dither : 1f);
        /// How far through the cue: the plume grows from 0 to 1.
        public static float CueGrow(float left, float cue) => cue <= 0f ? 1f : Mathf.Clamp01(1f - left / cue);
        /// The IN STEAM bar: the share of the jet left (it drains), and the tag's alpha (fades over the last second).
        public static float TagFill(float left, float jet) => jet <= 0f ? 0f : Mathf.Clamp01(left / jet);
        public static float TagAlpha(float left) => left >= EndWarn ? 1f : Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(left / EndWarn));

        /// True when the ground point (px, pz) is within r of the segment a..b on the ground (the line from the lens to my mech).
        public static bool NearSegment(float px, float pz, Vector3 a, Vector3 b, float r)
        {
            float dx = b.x - a.x, dz = b.z - a.z, l2 = dx * dx + dz * dz;
            float t = l2 > 1e-6f ? Mathf.Clamp01(((px - a.x) * dx + (pz - a.z) * dz) / l2) : 0f;
            float qx = a.x + dx * t - px, qz = a.z + dz * t - pz;
            return qx * qx + qz * qz <= r * r;
        }

        /// What the chimney's lane shows: nothing, a faint dash once it is cracked (GF-10), red through the creak and the swing, nothing once it is down.
        public enum Lane : byte { None, Dashed, Red, Down }
        public static Lane LaneFor(int step, bool cracked) => step >= 2 ? Lane.Down : step >= 0 ? Lane.Red : cracked ? Lane.Dashed : Lane.None;
        public static float LaneAlpha(float time, bool reduced) => reduced ? LaneFill : LaneFill * (0.75f + 0.25f * Mathf.Sin(time * LaneHz * 2f * Mathf.PI));

        /// The ghost's swing: progress from the seconds left, and its angle from upright (0) to lying on the lane (90), easing in like a fall.
        public static float SwingProgress(float left, float swing) => swing <= 0f ? 1f : Mathf.Clamp01(1f - left / swing);
        public static float SwingAngle(float k) { k = Mathf.Clamp01(k); return 90f * k * k; }
        /// The ghost's length: from the stack's east face (its hinge) to the fall rect's far end, so its tip lands where the sim's tip lands.
        public static float ProxyLength(Hardlight.Gen.Rect2 stack, Hardlight.Gen.Rect2 fall) => Mathf.Max(1f, fall.X1 - stack.X1);

        /// True while the mech stands in a live pool (the same test the sim burns by).
        public static bool MechInPool(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead) return false;
            float reach = raid.Tune.PoolReachY;
            foreach (var p in raid.Pools) if (p.Contains(m.X, m.Z) && m.Y >= p.Y - 0.5f && m.Y - p.Y <= reach) return true;
            return false;
        }

        /// The heat bar's edge for the local pilot (GF-8, GF-9; the HlHud hook reads it): slag orange while it burns, steam white while it vents.
        public static bool HeatBarEdge(Raid raid, int local, out Color colour)
        {
            colour = default;
            if (raid == null || local < 0 || local >= raid.Mechs.Count) return false;
            var m = raid.Mechs[local];
            if (MechInPool(raid, m)) { colour = Slag; return true; }
            if (raid.InSteam(m)) { colour = SteamWhite; return true; }
            return false;
        }
    }

    /// The local pilot's slag burn, from MechHit B 8: the first hit after SlagGap is the entry (one flash, one sizzle); the rest only keep it burning.
    public sealed class SlagBurn
    {
        float last = -99f;
        public bool Note(float now) { bool entry = now - last > HazardFeel.SlagGap; last = now; return entry; }
        public bool Burning(float now) => now - last <= HazardFeel.SlagGap;
        public void Clear() => last = -99f;
    }

    /// Draws the hazards. Created by HlFeel; clears itself when the raid changes.
    public sealed class HazardFx : MonoBehaviour
    {
        sealed class PoolView { public SlagPool Pool; public GameObject Go; public LineRenderer Rim; public Material FillMat; public Transform Fill; public Light Lamp; public TextMesh Chip; public Vector3 ChipBase; public int Crushed; public float Fade = -1f, Extra, Born; public bool On, Seen; }
        sealed class VentView { public GameObject Go; public LineRenderer Ring; public Transform Column; public Material ColumnMat; public float PlumeT; }

        HlRunner runner; HlFeel feel; Raid seen;
        readonly PoolView[] pools = new PoolView[HazardFeel.MaxPools];
        readonly List<VentView> vents = new List<VentView>();
        readonly Vector3[] four = new Vector3[4];
        readonly SlagBurn burn = new SlagBurn();
        readonly float[] ventGap = new float[3];
        Material lineMat, dashMat, chipMat; Texture2D dashes; Font font;
        bool ventsBuilt, laneBuilt, groaned;
        float jetHissT, burnHissT, smokeT, creakDustT;
        LineRenderer laneDash, laneSolid; Transform laneFill, footFill; Material laneMat, footMat;
        Transform proxyPivot; Material proxyMat;
        RectTransform steamTag; CanvasGroup tagGroup; Image tagFill;
        uint rng = 0x51A6u;
        public int PoolsShown { get { int n = 0; foreach (var v in pools) if (v != null && v.On) n++; return n; } }
        public bool TagShown => steamTag != null && steamTag.gameObject.activeSelf;

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        void OnEnable() { if (runner != null) runner.SimEvent += OnSim; }
        void Start() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        public void Clear()
        {
            foreach (var v in pools) if (v != null) { v.On = false; v.Pool = null; v.Go.SetActive(false); }
            foreach (var v in vents) v.Go.SetActive(false);
            ShowLane(HazardFeel.Lane.None);
            ventsBuilt = false; laneBuilt = false; groaned = false;
            if (proxyPivot != null) proxyPivot.gameObject.SetActive(false);
            if (steamTag != null) steamTag.gameObject.SetActive(false);
            burn.Clear(); jetHissT = burnHissT = smokeT = creakDustT = 0f;
            for (int i = 0; i < ventGap.Length; i++) ventGap[i] = -99f;
        }

        int LocalOf(Raid raid) => Mathf.Clamp(runner.LocalIdx, 0, Mathf.Max(0, raid.Mechs.Count - 1));
        Vector3 Focus(Vector3 fallback) => runner.Chase != null ? runner.Chase.Pivot : runner.Cam != null ? runner.Cam.transform.position : fallback;
        float Fall(Vector3 at) => FeelCues.Falloff(Vector3.Distance(at, Focus(at)));
        void Play(Sfx s, float volume, float pitch, Vector3 at) => feel.Audio.Play(s, volume * Mathf.Lerp(0.35f, 1f, Fall(at)), pitch, at);
        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffff) / 65535f; }

        // ---- events: the one-shots (sound, bursts, shake); the standing pieces follow sim state in LateUpdate

        void OnSim(HlEvent e)
        {
            if (runner == null || feel == null || runner.Raid == null) return;
            var raid = runner.Raid;
            if (!ReferenceEquals(seen, raid)) { Clear(); seen = raid; }
            bool reduced = FeelSettings.Reduced;
            int local = LocalOf(raid);
            var at = new Vector3(e.X, e.Y, e.Z);
            switch (e.Type)
            {
                case HlEv.PoolStart:
                    EnsurePool(raid, e.A);
                    feel.Bursts.Emit(Burst.Steam, at + Vector3.up * 0.5f, HazardFeel.Count(18, reduced), Vector3.up, 2f);
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 0.3f, HazardFeel.Count(14, reduced), Vector3.down);
                    Play(Sfx.Overheat, 0.9f, 0.7f, at);                     // the hiss of the spill
                    feel.CameraFx.Shake.Add(0.08f * Fall(at));
                    break;
                case HlEv.PoolEnd:
                    feel.Bursts.Emit(Burst.Steam, at + Vector3.up * 0.4f, HazardFeel.Count(8, reduced), Vector3.up, 1.5f);
                    Play(Sfx.Whoosh, 0.25f, 1.5f, at);
                    break;
                case HlEv.VentPhase: VentBeat(e, at, reduced); break;
                case HlEv.SteamHide:
                    if (e.A != local) break;                                  // a partner's steam is the column in the street, not my screen
                    if (e.B == 1) { feel.Audio.Play(Sfx.Cooled, 0.35f, 0.7f, null); feel.Hud.Tint(HazardFeel.SteamWhite, HazardFeel.SteamEdge * 1.6f); }
                    else feel.Audio.Play(Sfx.Whoosh, 0.2f, 1.7f, null);
                    break;
                case HlEv.SteamBlock: Scatter(raid, e, at, local, reduced); break;
                case HlEv.ChimneyTopple: ToppleBeat(raid, e, at, reduced); break;
                case HlEv.MechHit:
                    if (e.B != HazardCues.SlagHit || e.A != local) break;
                    if (burn.Note(Time.unscaledTime)) { feel.Hud.Hurt(HazardFeel.EntryFlash); feel.Audio.Play(Sfx.Overheat, 0.75f, 1.35f, null); burnHissT = HazardFeel.BurnHissEvery; }
                    break;
                case HlEv.EnemyKilled: CountKill(raid, e, at, reduced); break;
            }
        }

        void VentBeat(in HlEvent e, Vector3 at, bool reduced)
        {
            int ph = Mathf.Clamp(e.B, 0, 2);
            feel.Bursts.Emit(Burst.Steam, at + Vector3.up * 0.6f, HazardFeel.Count(ph == 2 ? 16 : ph == 1 ? 6 : 3, reduced), Vector3.up, ph == 2 ? 2f : 1f);
            if (Time.unscaledTime - ventGap[ph] < 0.1f) return;           // a group of vents changing together is one voice
            ventGap[ph] = Time.unscaledTime;
            switch (ph)
            {
                case 1: Play(Sfx.GripHiss, 0.8f, 1.3f, at); break;          // the cue: a sharp hiss a second ahead
                case 2: Play(Sfx.VentBlast, 0.85f, 0.75f, at); break;       // the jet
                default: Play(Sfx.Whoosh, 0.22f, 1.4f, at); break;          // the calm
            }
        }

        void Scatter(Raid raid, in HlEvent e, Vector3 mech, int local, bool reduced)
        {
            var toward = Vector3.forward;
            foreach (var en in raid.Enemies) if (en.Id == e.A) { var d = new Vector3(en.X - e.X, 0f, en.Z - e.Z); if (d.sqrMagnitude > 1e-4f) toward = d.normalized; break; }
            var centre = mech;
            var jet = JetOver(raid, e.X, e.Y, e.Z);
            if (jet != null) centre = new Vector3(jet.X, mech.y, jet.Z);
            var at = centre + toward * raid.Tune.VentJetR + Vector3.up * HazardFeel.ScatterUp;   // the column's edge facing the sniper
            feel.Bursts.Emit(Burst.RedFlare, at, 1, Vector3.zero);
            feel.Bursts.Emit(Burst.Sparks, at, HazardFeel.Count(10, reduced), -toward);           // sparks fly back toward the sniper: the beam scatters
            feel.Bursts.Emit(Burst.Steam, at, HazardFeel.Count(4, reduced), Vector3.up, 0.8f);
            Play(Sfx.BlackoutZap, e.B == local ? 0.6f : 0.4f, 1.25f, at);                         // a crackle under the hiss
        }

        void ToppleBeat(Raid raid, in HlEvent e, Vector3 at, bool reduced)
        {
            feel.Bursts.Floor(at.y - 1f);
            switch (e.B)
            {
                case 0:
                    groaned = false; creakDustT = 0f;
                    Play(Sfx.Creak, 1f, 0.45f, at); Play(Sfx.Crack, 0.7f, 0.6f, at);
                    feel.Bursts.Emit(Burst.Dust, at, HazardFeel.Count(14, reduced), Vector3.down * 0.5f, 3f);
                    feel.CameraFx.Shake.Add(0.1f * Fall(at));
                    break;
                case 1:
                    Play(Sfx.Crack, 0.95f, 0.5f, at); Play(Sfx.Whoosh, 0.9f, 0.35f, at);
                    feel.Bursts.Emit(Burst.Shards, at + Vector3.up * 2f, HazardFeel.Count(20, reduced), Vector3.zero, 2f);
                    feel.CameraFx.Shake.Add(0.15f * Fall(at));
                    break;
                default:
                    {
                        if (proxyPivot != null) proxyPivot.gameObject.SetActive(false);   // the real rubble is there now
                        var f = raid.District.ToppleFall;
                        float cz = (f.Z0 + f.Z1) * 0.5f, y = HazardFeel.StreetY;
                        var mid = new Vector3((f.X0 + f.X1) * 0.5f, y, cz);
                        Play(Sfx.Boom, 1f, 0.55f, mid); Play(Sfx.Crumble, 0.9f, 0.8f, mid);
                        feel.Bursts.Floor(y - 1f);
                        for (float x = f.X0 + 3f; x < f.X1; x += HazardFeel.DustEvery)
                            feel.Bursts.Emit(Burst.DustRing, new Vector3(x, y, cz), HazardFeel.Count(10, reduced), Vector3.zero, 3f);
                        feel.Bursts.Emit(Burst.Shards, mid + Vector3.up * 2f, HazardFeel.Count(36, reduced), Vector3.zero, 4f);
                        feel.CameraFx.Shake.Add(0.55f * Fall(mid));
                        break;
                    }
            }
        }

        void CountKill(Raid raid, in HlEvent e, Vector3 at, bool reduced)
        {
            float reach = raid.Tune.PoolReachY;
            foreach (var v in pools)
            {
                if (v == null || !v.On || v.Fade >= 0f || !HazardFeel.KilledIn(v.Pool, e.X, e.Y, e.Z, reach)) continue;
                v.Crushed++;
                if (v.Chip == null) v.Chip = MakeChip(v.Go.transform);
                v.Chip.text = HazardFeel.CrushText + v.Crushed; v.Chip.gameObject.SetActive(true);
                feel.Bursts.Emit(Burst.Kill, at, HazardFeel.Count(8, reduced), Vector3.zero, 0.6f, Hardlight.InkKit.Ink.Pink);   // the demolition scrap at the body
                Play(Sfx.Scrap, 0.45f, 1.25f, at);
                break;
            }
        }

        // ---- the standing pieces, from sim state each frame

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            if (raid != seen) { Clear(); seen = raid; }
            if (raid == null || feel == null || raid.Mechs.Count == 0) return;
            float dt = Time.deltaTime; bool reduced = FeelSettings.Reduced;
            var me = raid.Mechs[LocalOf(raid)];
            bool live = !runner.Paused && raid.State == RaidState.Playing && !me.Dead;
            var focus = Focus(new Vector3(me.X, me.Y, me.Z));
            TickPools(raid, dt, reduced);
            TickBurning(raid, focus, dt, reduced);
            TickVents(raid, me, focus, dt, reduced);
            TickMine(raid, me, live, dt);
            TickChimney(raid, dt, reduced);
        }

        void TickPools(Raid raid, float dt, bool reduced)
        {
            foreach (var v in pools) if (v != null) v.Seen = false;
            foreach (var p in raid.Pools) { var v = EnsurePool(raid, p.Id); if (v != null) v.Seen = true; }
            float now = Time.unscaledTime;
            var cam = runner.Cam != null ? runner.Cam.transform : null;
            foreach (var v in pools)
            {
                if (v == null || !v.On) continue;
                if (!v.Seen && v.Fade < 0f) { v.Extra = v.Crushed > 0 ? HazardFeel.CrushHold : 0f; v.Fade = HazardFeel.PoolFade + v.Extra; }
                float k = 1f, left = v.Pool.Left;
                if (v.Fade >= 0f)
                {
                    v.Fade -= dt; left = 0f;
                    k = Mathf.Clamp01((v.Fade - v.Extra) / HazardFeel.PoolFade);
                    if (v.Fade <= 0f) { v.On = false; v.Pool = null; v.Go.SetActive(false); continue; }
                }
                float a = HazardFeel.RimAlpha(now, left, reduced) * k;
                var rc = HazardFeel.RimColour(left); rc.a = a; v.Rim.startColor = v.Rim.endColor = rc;
                var fc = Color.Lerp(HazardFeel.SlagCool, HazardFeel.Slag, Mathf.Clamp01(left / HazardFeel.CoolAt)); fc.a = HazardFeel.FillAlpha * a; v.FillMat.color = fc;
                v.Lamp.intensity = HazardFeel.LampIntensity * a; v.Lamp.color = fc;
                if (v.Chip != null && v.Chip.gameObject.activeSelf)
                {
                    var t = v.Chip.transform; t.position = v.ChipBase;
                    if (cam != null) t.rotation = cam.rotation;
                    var cc = (Color)Hardlight.InkKit.Ink.Pink; cc.a = v.Fade >= 0f ? Mathf.Clamp01(v.Fade / Mathf.Max(0.01f, v.Extra + HazardFeel.PoolFade)) : 1f; v.Chip.color = cc;
                }
            }
        }

        PoolView EnsurePool(Raid raid, int id)
        {
            SlagPool p = null;
            foreach (var q in raid.Pools) if (q.Id == id) { p = q; break; }
            if (p == null) return null;
            foreach (var v in pools) if (v != null && v.On && v.Pool == p) return v;
            int slot = 0; float oldest = float.MaxValue;
            for (int i = 0; i < pools.Length; i++)
            {
                if (pools[i] == null || !pools[i].On) { slot = i; break; }
                if (pools[i].Born < oldest) { oldest = pools[i].Born; slot = i; }   // all up: the oldest is reused
            }
            var pv = pools[slot] ?? (pools[slot] = MakePool());
            pv.Pool = p; pv.On = true; pv.Fade = -1f; pv.Extra = 0f; pv.Crushed = 0; pv.Born = Time.unscaledTime;
            pv.Go.SetActive(true);
            if (pv.Chip != null) pv.Chip.gameObject.SetActive(false);
            HazardFeel.Rim(p, four);
            for (int i = 0; i < 4; i++) pv.Rim.SetPosition(i, four[i]);
            pv.Fill.position = new Vector3(p.CX, p.Y + HazardFeel.RimLift - 0.02f, p.CZ);
            pv.Fill.localScale = new Vector3(p.X1 - p.X0, 1f, p.Z1 - p.Z0);
            pv.Lamp.transform.position = new Vector3(p.CX, p.Y + HazardFeel.LampLift, p.CZ);
            pv.ChipBase = new Vector3(p.CX, p.Y + HazardFeel.CrushRise, p.CZ);
            return pv;
        }

        PoolView MakePool()
        {
            EnsureMats();
            var go = new GameObject("slag pool"); go.transform.SetParent(transform, false);
            var rim = go.AddComponent<LineRenderer>();
            rim.sharedMaterial = lineMat; rim.useWorldSpace = true; rim.loop = true; rim.positionCount = 4; rim.numCornerVertices = 2;
            rim.widthMultiplier = HazardFeel.RimWidth; rim.shadowCastingMode = ShadowCastingMode.Off; rim.receiveShadows = false;
            var fill = new GameObject("glow"); fill.transform.SetParent(go.transform, false);
            fill.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.GroundQuad();
            var mat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "slag glow" };
            var mr = fill.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            var lampGo = new GameObject("slag light"); lampGo.transform.SetParent(go.transform, false);
            var lamp = lampGo.AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = HazardFeel.LampRange; lamp.intensity = 0f; lamp.shadows = LightShadows.None; lamp.color = HazardFeel.Slag;
            return new PoolView { Go = go, Rim = rim, Fill = fill.transform, FillMat = mat, Lamp = lamp };
        }

        TextMesh MakeChip(Transform parent)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("crushed chip"); go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.fontStyle = FontStyle.Bold; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = 1f; tm.text = "Ag";
            var mr = go.GetComponent<MeshRenderer>();
            if (chipMat == null) { var sh = Shader.Find("GUI/Text Shader"); chipMat = sh != null ? new Material(sh) { name = "crushed chip" } : font.material; if (sh != null) chipMat.mainTexture = font.material.mainTexture; }
            mr.sharedMaterial = chipMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            float lineH = Mathf.Max(0.0001f, mr.bounds.size.y);       // sized by measurement, as the propaganda chips are
            go.transform.localScale = Vector3.one * (HazardFeel.CrushHeight * 1.15f / lineH);
            return tm;
        }

        // White-hot feet and smoke on every enemy burning in a pool, near the lens, a few at a time (GF-6: there is no hit event per pulse).
        void TickBurning(Raid raid, Vector3 focus, float dt, bool reduced)
        {
            if (raid.Pools.Count == 0) return;
            smokeT -= dt;
            if (smokeT > 0f) return;
            smokeT = HazardFeel.SmokeEvery * (reduced ? 2f : 1f);
            int n = 0; float r2 = HazardFeel.SmokeR * HazardFeel.SmokeR;
            foreach (var en in raid.Enemies)
            {
                if (n >= HazardFeel.MaxBurning) break;
                float dx = en.X - focus.x, dz = en.Z - focus.z;
                if (dx * dx + dz * dz > r2 || !raid.InPool(en)) continue;
                n++;
                var feet = new Vector3(en.X, en.Y + 0.3f, en.Z);
                feel.Bursts.Emit(Burst.Sparks, feet, 3, Vector3.down);
                feel.Bursts.Emit(Burst.Dust, feet + Vector3.up * 1.5f, 1, Vector3.up * 0.5f, 0.6f);
            }
        }

        // ---- vents

        void BuildVents(Raid raid)
        {
            ventsBuilt = true;
            EnsureMats();
            float r = raid.Tune.VentJetR;
            int n = Mathf.Min(raid.Vents.Count, HazardFeel.MaxVents);
            for (int i = 0; i < n; i++)
            {
                var s = raid.Vents[i];
                VentView v;
                if (i < vents.Count) v = vents[i];
                else
                {
                    var go = new GameObject("steam vent"); go.transform.SetParent(transform, false);
                    var ring = go.AddComponent<LineRenderer>();
                    ring.sharedMaterial = lineMat; ring.useWorldSpace = true; ring.loop = true; ring.positionCount = HazardFeel.RingPoints;
                    ring.widthMultiplier = HazardFeel.RingWidth; ring.shadowCastingMode = ShadowCastingMode.Off; ring.receiveShadows = false;
                    var col = new GameObject("steam column"); col.transform.SetParent(go.transform, false);
                    col.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(PrimitiveType.Cylinder);
                    var mat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "steam column" };
                    var mr = col.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                    v = new VentView { Go = go, Ring = ring, Column = col.transform, ColumnMat = mat };
                    vents.Add(v);
                }
                for (int k = 0; k < HazardFeel.RingPoints; k++)
                {
                    float a = k * Mathf.PI * 2f / HazardFeel.RingPoints;
                    v.Ring.SetPosition(k, new Vector3(s.X + Mathf.Cos(a) * r, s.Y + 0.1f, s.Z + Mathf.Sin(a) * r));
                }
                v.PlumeT = 0f;
                v.Go.SetActive(false);
            }
            for (int i = n; i < vents.Count; i++) vents[i].Go.SetActive(false);
        }

        void TickVents(Raid raid, Mech me, Vector3 focus, float dt, bool reduced)
        {
            if (raid.Vents.Count == 0) return;
            if (!ventsBuilt) BuildVents(raid);
            var T = raid.Tune;
            float r = T.VentJetR, h = T.VentJetH;
            var cam = runner.Cam != null ? runner.Cam.transform.position : focus;
            var mine = new Vector3(me.X, me.Y, me.Z);
            SteamVent hiss = null; float hissD = HazardFeel.HearR * HazardFeel.HearR, show2 = HazardFeel.VentShowR * HazardFeel.VentShowR;
            int n = Mathf.Min(vents.Count, raid.Vents.Count);
            for (int i = 0; i < n; i++)
            {
                var s = raid.Vents[i]; var v = vents[i];
                float dx = s.X - focus.x, dz = s.Z - focus.z, d2 = dx * dx + dz * dz;
                if ((s.Phase != 1 && s.Phase != 2) || d2 > show2) { if (v.Go.activeSelf) v.Go.SetActive(false); continue; }
                if (!v.Go.activeSelf) v.Go.SetActive(true);
                float mx = me.X - s.X, mz = me.Z - s.Z;
                bool dither = (!me.Dead && (mx * mx + mz * mz <= (r + 3f) * (r + 3f) || HazardFeel.NearSegment(s.X, s.Z, cam, mine, r)))
                              || (raid.Truck != null && raid.Truck.Alive && Sq(raid.Truck.X - s.X, raid.Truck.Z - s.Z) <= (r + 4f) * (r + 4f));   // never over the truck or its lamp
                float height, alpha, width, ringA;
                if (s.Phase == 1)
                {
                    float g = HazardFeel.CueGrow(s.Left, T.VentCue);
                    height = h * Mathf.Lerp(0.1f, HazardFeel.CueHeight, g); width = 0.6f;
                    alpha = HazardFeel.ColumnAlpha * 0.6f * g * (dither ? HazardFeel.Dither : 1f);
                    ringA = Mathf.Lerp(0.45f, 0.9f, g);
                }
                else
                {
                    float thin = HazardFeel.JetThin(s.Left);
                    height = h; width = Mathf.Lerp(0.55f, 1f, thin);
                    alpha = HazardFeel.ColumnAlphaFor(s.Left, dither);
                    ringA = 0.9f * thin;
                }
                v.Column.position = new Vector3(s.X, s.Y + height * 0.5f, s.Z);
                v.Column.localScale = new Vector3(2f * r * width, height * 0.5f, 2f * r * width);   // the unit cylinder is 2 m tall and 1 m across
                var c = HazardFeel.SteamWhite; c.a = alpha; v.ColumnMat.color = c;
                var rc = HazardFeel.InkDark; rc.a = ringA; v.Ring.startColor = v.Ring.endColor = rc;
                v.PlumeT -= dt;
                if (v.PlumeT <= 0f)
                {
                    v.PlumeT = HazardFeel.PlumeEvery * (reduced ? 2f : 1f) * (s.Phase == 1 ? 1.5f : 1f);
                    feel.Bursts.Emit(Burst.Steam, new Vector3(s.X, s.Y + 0.6f, s.Z), s.Phase == 2 ? 3 : 2, Vector3.up, 1f);
                }
                if (s.Phase == 2 && d2 < hissD) { hissD = d2; hiss = s; }
            }
            if (hiss == null) { jetHissT = 0f; return; }
            jetHissT -= dt;
            if (jetHissT > 0f) return;
            jetHissT = HazardFeel.JetHissEvery;
            Play(Sfx.GripHiss, 0.38f, HazardFeel.HissPitch(hiss.Left), new Vector3(hiss.X, hiss.Y + 2f, hiss.Z));   // drops in pitch through the jet's last second (GF-4)
        }

        static float Sq(float x, float z) => x * x + z * z;

        // The jetting vent whose steam holds the point (VentJetR across, under VentJetH), nearest first; null when none.
        static SteamVent JetOver(Raid raid, float x, float y, float z)
        {
            float r2 = raid.Tune.VentJetR * raid.Tune.VentJetR, best = float.MaxValue; SteamVent hit = null;
            foreach (var v in raid.Vents)
            {
                if (!v.Jetting || y < v.Y - 1f || y >= v.Y + raid.Tune.VentJetH) continue;
                float d = Sq(x - v.X, z - v.Z);
                if (d <= r2 && d < best) { best = d; hit = v; }
            }
            return hit;
        }

        // ---- my mech: the IN STEAM tag and white edge, the slag burn edge and hiss

        void TickMine(Raid raid, Mech me, bool live, float dt)
        {
            bool inSteam = live && raid.InSteam(me);
            if (inSteam)
            {
                var jet = JetOver(raid, me.X, me.Y, me.Z);
                float left = jet != null ? jet.Left : raid.Tune.VentJet;
                EnsureTag();
                if (!steamTag.gameObject.activeSelf) steamTag.gameObject.SetActive(true);
                var sz = tagFill.rectTransform.sizeDelta; sz.x = HazardFeel.TagBar * HazardFeel.TagFill(left, raid.Tune.VentJet); tagFill.rectTransform.sizeDelta = sz;
                tagGroup.alpha = HazardFeel.TagAlpha(left);
                feel.Hud.Tint(HazardFeel.SteamWhite, HazardFeel.SteamEdge * HazardFeel.TagAlpha(left));
            }
            else if (steamTag != null && steamTag.gameObject.activeSelf) steamTag.gameObject.SetActive(false);

            float now = Time.unscaledTime;
            if (!live || !burn.Burning(now)) { burnHissT = 0f; return; }
            feel.Hud.Tint(HazardFeel.Slag, HazardFeel.BurnEdge);        // after the steam edge: the burn wins the edge
            burnHissT -= dt;
            if (burnHissT > 0f) return;
            burnHissT = HazardFeel.BurnHissEvery;
            feel.Audio.Play(Sfx.GripHiss, 0.3f, 0.7f, null);
        }

        void EnsureTag()
        {
            if (steamTag != null) return;
            var c = HlUi.Canvas("HlSteamTag", 26); c.transform.SetParent(transform, false);
            var bg = HlUi.Dark; bg.a = 0.88f;
            var panel = HlUi.Img(c.transform, "SteamTag", HlUi.Panel, bg, HazardFeel.TagAt, new Vector2(HazardFeel.TagBar + 40f, 70f), new Vector2(0.5f, 0.5f));
            steamTag = panel.rectTransform;
            tagGroup = panel.gameObject.AddComponent<CanvasGroup>(); tagGroup.blocksRaycasts = false; tagGroup.interactable = false;
            HlUi.Label(steamTag, HazardFeel.SteamTag, 36, HazardFeel.SteamWhite, new Vector2(0, 9), new Vector2(HazardFeel.TagBar, 44), TextAnchor.MiddleCenter, true, 2f);
            tagFill = HlUi.Img(steamTag, "SteamBar", HlUi.Fill, HazardFeel.SteamWhite, new Vector2(20f, -22f), new Vector2(HazardFeel.TagBar, 8f), new Vector2(0f, 0.5f));
            steamTag.gameObject.SetActive(false);
        }

        // ---- the chimney

        void TickChimney(Raid raid, float dt, bool reduced)
        {
            var d = raid.District;
            if (!d.HasTopple) { ShowLane(HazardFeel.Lane.None); return; }
            int step = d.ToppleStep;
            var lane = HazardFeel.LaneFor(step, step < 0 && raid.ChimneyCracked);
            if (lane != HazardFeel.Lane.None && !laneBuilt) BuildLane(d);
            ShowLane(lane);
            if (lane == HazardFeel.Lane.Dashed) { var c = HlPalette.GovRed; c.a = HazardFeel.LaneDashed; laneDash.startColor = laneDash.endColor = c; }
            else if (lane == HazardFeel.Lane.Red)
            {
                var c = HlPalette.GovRed; c.a = HazardFeel.LaneRed; laneSolid.startColor = laneSolid.endColor = c;
                c.a = HazardFeel.LaneAlpha(Time.unscaledTime, reduced); laneMat.color = c;
                c.a = HazardFeel.FootFill; footMat.color = c;
            }

            if (step == 0)   // the creak: dust down the stack's base, a second groan halfway
            {
                var s = d.ToppleStack;
                creakDustT -= dt;
                if (creakDustT <= 0f)
                {
                    creakDustT = reduced ? 0.4f : 0.2f;
                    feel.Bursts.Emit(Burst.Dust, new Vector3(Mathf.Lerp(s.X0, s.X1, R()), HazardFeel.StreetY + 3f, Mathf.Lerp(s.Z0, s.Z1, R())), 1, Vector3.down * 0.6f, 1f);
                }
                if (!groaned && d.ToppleT <= raid.Tune.ChimneyCreak * 0.5f) { groaned = true; Play(Sfx.Creak, 0.9f, 0.38f, new Vector3(s.X1, HazardFeel.StreetY + 8f, (s.Z0 + s.Z1) * 0.5f)); }
            }

            bool swing = step == 1 && laneBuilt;
            if (proxyPivot != null && proxyPivot.gameObject.activeSelf != swing) proxyPivot.gameObject.SetActive(swing);
            if (!swing) return;
            float k = HazardFeel.SwingProgress(d.ToppleT - runner.Alpha * FixedClock.Dt, raid.Tune.ChimneySwing);   // eased between ticks
            proxyPivot.rotation = Quaternion.Euler(0f, 0f, -HazardFeel.SwingAngle(k));                           // -z: the stack's top swings east, onto the lane
            var pc = HazardFeel.InkDark; pc.a = Mathf.Lerp(0.15f, 0.55f, k); proxyMat.color = pc;
        }

        void ShowLane(HazardFeel.Lane lane)
        {
            if (!laneBuilt) return;
            bool dash = lane == HazardFeel.Lane.Dashed, red = lane == HazardFeel.Lane.Red;
            if (laneDash.gameObject.activeSelf != dash) laneDash.gameObject.SetActive(dash);
            if (laneSolid.gameObject.activeSelf != red) laneSolid.gameObject.SetActive(red);
            if (laneFill.gameObject.activeSelf != red) laneFill.gameObject.SetActive(red);
            if (footFill.gameObject.activeSelf != red) footFill.gameObject.SetActive(red);
        }

        void BuildLane(District d)
        {
            EnsureMats();
            if (laneDash == null)
            {
                laneDash = NewLine("chimney lane dashed", dashMat, 0.45f);
                laneDash.textureMode = LineTextureMode.Tile; laneDash.textureScale = new Vector2(0.5f, 1f);
                laneSolid = NewLine("chimney lane", lineMat, 0.55f);
                laneMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "chimney lane fill" };
                footMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "chimney footprint" };
                laneFill = NewQuad("chimney lane fill", laneMat);
                footFill = NewQuad("chimney footprint", footMat);
                var pivot = new GameObject("chimney ghost"); pivot.transform.SetParent(transform, false);
                var body = new GameObject("body"); body.transform.SetParent(pivot.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(PrimitiveType.Cube);
                proxyMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "chimney ghost" };
                var mr = body.AddComponent<MeshRenderer>(); mr.sharedMaterial = proxyMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                proxyPivot = pivot.transform;
            }
            var f = d.ToppleFall; var s = d.ToppleStack;
            float y = HazardFeel.StreetY + HazardFeel.LaneLift;
            SetRect(laneDash, f, y); SetRect(laneSolid, f, y + 0.02f);
            laneFill.position = new Vector3((f.X0 + f.X1) * 0.5f, y - 0.04f, (f.Z0 + f.Z1) * 0.5f); laneFill.localScale = new Vector3(f.X1 - f.X0, 1f, f.Z1 - f.Z0);
            footFill.position = new Vector3((s.X0 + s.X1) * 0.5f, y - 0.02f, (s.Z0 + s.Z1) * 0.5f); footFill.localScale = new Vector3(s.X1 - s.X0, 1f, s.Z1 - s.Z0);
            // the ghost hinges on the stack's east face at street level; upright it fills the footprint, laid down it reaches the fall rect's far end
            float w = s.X1 - s.X0, depth = s.Z1 - s.Z0, len = HazardFeel.ProxyLength(s, f);
            proxyPivot.position = new Vector3(s.X1, HazardFeel.StreetY, (s.Z0 + s.Z1) * 0.5f); proxyPivot.rotation = Quaternion.identity;
            var b = proxyPivot.GetChild(0); b.localPosition = new Vector3(-w * 0.5f, len * 0.5f, 0f); b.localScale = new Vector3(w, len, depth);
            proxyPivot.gameObject.SetActive(false);
            laneBuilt = true;
        }

        void SetRect(LineRenderer lr, Hardlight.Gen.Rect2 r, float y)
        {
            lr.SetPosition(0, new Vector3(r.X0, y, r.Z0)); lr.SetPosition(1, new Vector3(r.X0, y, r.Z1));
            lr.SetPosition(2, new Vector3(r.X1, y, r.Z1)); lr.SetPosition(3, new Vector3(r.X1, y, r.Z0));
        }

        LineRenderer NewLine(string name, Material mat, float width)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
            lr.sharedMaterial = mat; lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 4; lr.numCornerVertices = 2;
            lr.widthMultiplier = width; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.gameObject.SetActive(false);
            return lr;
        }

        Transform NewQuad(string name, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.GroundQuad();
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            go.SetActive(false);
            return go.transform;
        }

        void EnsureMats()
        {
            if (lineMat != null) return;
            var sprite = HlShaderRefs.Find("Sprites/Default");
            lineMat = new Material(sprite) { name = "hazard line" };
            dashes = new Texture2D(8, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "hazard dashes" };
            for (int i = 0; i < 8; i++) dashes.SetPixel(i, 0, i < 5 ? Color.white : new Color(1, 1, 1, 0));
            dashes.Apply();
            dashMat = new Material(sprite) { name = "hazard dashed line", mainTexture = dashes };
        }

        void OnDestroy()
        {
            foreach (var v in pools) if (v != null && v.FillMat != null) Destroy(v.FillMat);
            foreach (var v in vents) if (v.ColumnMat != null) Destroy(v.ColumnMat);
            foreach (var m in new[] { lineMat, dashMat, laneMat, footMat, proxyMat }) if (m != null) Destroy(m);
            if (chipMat != null && (font == null || chipMat != font.material)) Destroy(chipMat);
            if (dashes != null) Destroy(dashes);
        }
    }
}
