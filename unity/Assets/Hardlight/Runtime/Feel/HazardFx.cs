using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The Foundry hazards (slice 8, GDD-D131 as changed by D163 no steam, D164 supports fall only to a charge, D165 6 m pools; BOARD.md "Foundry hazards"
    // Juicer brief and its Delta). Views only (TDD-D16): it reads Raid.Pools, Raid.InPool, Raid.Strikes (a planted charge) and District.ToppleStep/ToppleT/
    // ToppleStack/ToppleFall/ToppleGroup, and the hazard events, and never writes a rule. FeelCues is silent for PoolStart, PoolEnd, ChimneyTopple and
    // MechHit B 8 and a slag pulse's EnemyHit (B Raid.SlagHitB) (HazardCues.Owns), and, with the raid in hand, for the lay-down's ChunkFalls
    // (HazardCues.OwnsIn): this view plays them, so a burning enemy never clicks at 5 Hz and the lay-down is one boom.
    //   pool     a white-hot rim drawn exactly on the pool's square (its hit test), an orange glow quad and a point light; it pulses slowly (steady with
    //            reduced effects) and dims to a dark crust over the last CoolAt s; a hiss, steam and sparks on the spill (GF-6)
    //   burning  an enemy in a pool (Raid.InPool) gets white-hot sparks at its feet and smoke (GF-6); a kill inside a live pool counts on a world
    //            "CRUSHED x N" chip over the pool, open while it burns, with a pink scrap burst at the body (GF-7)
    //   my slag  the first slag hit after a gap: one damage flash and a sizzle; then an orange burn edge and a hiss every BurnHissEvery s while it
    //            burns, no flash per pulse (GF-8)
    //   chimney  a faint dashed lane on the fall rect from the charge planted at the stack's site (GF-10, D164); footprint and lane red through the creak
    //            and the swing; a ghost of the stack swings onto the lane over ChimneySwing and is gone on the sim's lay-down (B 2), which plays the boom,
    //            the dust run and the shake, and clears the stack's riding dressing, kit skin and cracks (review S1)
    // Pooled: at most MaxPools pool views, built once a raid; no allocation per frame. Never strobes.

    /// The events this view owns: the generic table (FeelCues) says nothing for them.
    public static class HazardCues
    {
        public const int SlagHit = 8;   // MechHit B: a slag pool's pulse

        public static bool Owns(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.PoolStart: case HlEv.PoolEnd: case HlEv.ChimneyTopple: return true;
                case HlEv.MechHit: return e.B == SlagHit || e.B == Raid.LiveMechB;             // GDD-D206: a live floor's pulse on a mech is ConvoyHazardTells' (no clang per pulse)
                case HlEv.EnemyHit: return IsSlagPulse(e) || e.B == Raid.LiveHitB;           // and on an enemy (cyan feet, no click)
                default: return false;
            }
        }

        /// Owns, plus what needs the raid to tell apart: the chimney lay-down's ChunkFalls (FeelCues' raid overload asks).
        public static bool OwnsIn(in HlEvent e, Raid raid) => Owns(e) || (raid != null && IsToppleFall(e, raid));

        /// A slag pulse's EnemyHit (review S2): the sim tags it B = Raid.SlagHitB and keeps the enemy's white flash off. No click, no hit marker;
        /// the burning feet and smoke are its feedback.
        public static bool IsSlagPulse(in HlEvent e) => e.Type == HlEv.EnemyHit && e.B == Raid.SlagHitB;

        /// A ChunkFall from the chimney's lay-down (LayDown emits one per cleared group chunk with ToppleStep already 2): silent, the boom is HazardFx's.
        public static bool IsToppleFall(in HlEvent e, Raid raid) =>
            e.Type == HlEv.ChunkFall && raid.District.HasTopple && raid.District.ToppleStep >= 2 && raid.District.InTopple(e.A);
    }

    /// Pure numbers behind the hazard view; the EditMode tests read them.
    public static class HazardFeel
    {
        public const int MaxPools = 6, MaxBurning = 8;
        public const float StreetY = 1f, RimLift = 0.08f, RimWidth = 0.4f, PulseHz = 1.2f, CoolAt = 1.5f, PoolFade = 0.6f, FillAlpha = 0.5f;
        public const float LampRange = 14f, LampIntensity = 2.6f, LampLift = 2.5f;
        public const float SlagGap = 0.5f, EntryFlash = 0.45f, BurnEdge = 0.3f, BurnHissEvery = 0.45f;
        public const float SmokeEvery = 0.25f, SmokeR = 90f;
        public const float CrushRise = 5f, CrushHold = 1.5f, CrushHeight = 1.3f;
        public const float LaneDashed = 0.5f, LaneRed = 0.85f, LaneFill = 0.22f, FootFill = 0.4f, LaneHz = 1.5f, LaneLift = 0.1f, DustEvery = 6f;
        public const string CrushText = "CRUSHED x";
        public static readonly Color SlagHot = new Color(1f, 0.95f, 0.78f), Slag = new Color(1f, 0.48f, 0.1f), SlagCool = new Color(0.45f, 0.16f, 0.1f);
        public static readonly Color InkDark = new Color(0.10f, 0.086f, 0.15f);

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

        /// What the chimney's lane shows: nothing, a faint dash once the charge is planted at the stack's site (GF-10, D164), red through the creak and the swing, nothing once it is down.
        public enum Lane : byte { None, Dashed, Red, Down }
        public static Lane LaneFor(int step, bool planted) => step >= 2 ? Lane.Down : step >= 0 ? Lane.Red : planted ? Lane.Dashed : Lane.None;
        public static float LaneAlpha(float time, bool reduced) => reduced ? LaneFill : LaneFill * (0.75f + 0.25f * Mathf.Sin(time * LaneHz * 2f * Mathf.PI));

        /// The ghost's swing: progress from the seconds left, and its angle from upright (0) to lying on the lane (90), easing in like a fall.
        public static float SwingProgress(float left, float swing) => swing <= 0f ? 1f : Mathf.Clamp01(1f - left / swing);
        public static float SwingAngle(float k) { k = Mathf.Clamp01(k); return 90f * k * k; }
        /// The ghost's length: from the stack's east face (its hinge) to the fall rect's far end, so its tip lands where the sim's tip lands.
        public static float ProxyLength(Hardlight.Gen.Rect2 stack, Hardlight.Gen.Rect2 fall) => Mathf.Max(1f, fall.X1 - stack.X1);

        /// True while a Strike charge is planted on a chunk of the chimney's group (site 2): since D164 the only way the stack can fall (the dashed lane).
        public static bool StackPlanted(Raid raid)
        {
            if (raid == null || !raid.District.HasTopple || raid.District.ToppleStep >= 0) return false;
            foreach (var s in raid.Strikes)
            {
                if (s.State != StrikeSite.Planted) continue;
                if (PlantedOnStack(s, raid.District.ToppleStack, raid.District)) return true;
            }
            return false;
        }

        /// The site's planted leg is the stack's: its chunk is in the topple group, or the leg stands on (or within 2 m of) the stack's footprint.
        public static bool PlantedOnStack(StrikeSite s, Hardlight.Gen.Rect2 stack, District d)
        {
            if (s == null || s.State != StrikeSite.Planted || s.Leg < 0 || s.Leg >= s.Legs.Count) return false;
            if (s.Leg < s.Chunks.Count && s.Chunks[s.Leg] >= 0 && d != null && d.InTopple(s.Chunks[s.Leg])) return true;
            var leg = s.Legs[s.Leg];
            return leg.Length >= 3 && stack.Grow(2).Contains(leg[0], leg[2]);
        }

        /// True while the mech stands in a live pool (the same test the sim burns by).
        public static bool MechInPool(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead) return false;
            float reach = raid.Tune.PoolReachY;
            foreach (var p in raid.Pools) if (p.Contains(m.X, m.Z) && m.Y >= p.Y - 0.5f && m.Y - p.Y <= reach) return true;
            return false;
        }

        /// The heat bar's edge for the local pilot (GF-8; the HlHud hook reads it): slag orange while it stands in a pool (D163: no steam tint).
        public static bool HeatBarEdge(Raid raid, int local, out Color colour)
        {
            colour = default;
            if (raid == null || local < 0 || local >= raid.Mechs.Count) return false;
            var m = raid.Mechs[local];
            if (MechInPool(raid, m)) { colour = Slag; return true; }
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

        HlRunner runner; HlFeel feel; Raid seen;
        readonly PoolView[] pools = new PoolView[HazardFeel.MaxPools];
        readonly Vector3[] four = new Vector3[4];
        readonly SlagBurn burn = new SlagBurn();
        Material lineMat, dashMat, chipMat; Texture2D dashes; Font font;
        bool laneBuilt, groaned;
        float burnHissT, smokeT, creakDustT, clock;                        // clock: view time that stands still while the raid is paused
        int lastHitId = -1; bool lastHitSlag;                                // the latest EnemyHit: a kill right after a slag pulse on it is a slag kill (CRUSHED)
        LineRenderer laneDash, laneSolid; Transform laneFill, footFill; Material laneMat, footMat;
        Transform proxyPivot; Material proxyMat;
        uint rng = 0x51A6u;
        public int PoolsShown { get { int n = 0; foreach (var v in pools) if (v != null && v.On) n++; return n; } }

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; }

        void OnEnable() { if (runner != null) runner.SimEvent += OnSim; }
        void Start() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        public void Clear()
        {
            foreach (var v in pools) if (v != null) { v.On = false; v.Pool = null; v.Go.SetActive(false); }
            ShowLane(HazardFeel.Lane.None);
            laneBuilt = false; groaned = false;
            if (proxyPivot != null) proxyPivot.gameObject.SetActive(false);
            burn.Clear(); burnHissT = smokeT = creakDustT = 0f; lastHitId = -1; lastHitSlag = false;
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
                case HlEv.ChimneyTopple: ToppleBeat(raid, e, at, reduced); break;
                case HlEv.MechHit:
                    if (e.B != HazardCues.SlagHit || e.A != local) break;
                    if (burn.Note(Time.unscaledTime)) { feel.Hud.Hurt(HazardFeel.EntryFlash); feel.Audio.Play(Sfx.Overheat, 0.75f, 1.35f, null); burnHissT = HazardFeel.BurnHissEvery; }
                    break;
                case HlEv.EnemyHit: lastHitId = e.A; lastHitSlag = HazardCues.IsSlagPulse(e); break;
                case HlEv.EnemyKilled: CountKill(raid, e, at, reduced); break;
            }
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
                        ClearStack(raid);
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

        // S1: the lay-down's ChunkFalls moved each cleared chunk's dressing onto a falling root that no ChunkLanded will ever take away, and nothing
        // dropped its cracks. For every group chunk the lay-down emptied: the dressing goes (OnChunkGone ends a falling root as a landing does) and the
        // district view hears a ChunkBroken (kit skin, plaza meshes and cracks; each is a no-op when already done). A mixed smelter chunk that kept
        // cells keeps its dressing and skin (hand-over).
        void ClearStack(Raid raid)
        {
            var d = raid.District;
            if (!d.HasTopple || d.ToppleGroup == null) return;
            foreach (int id in d.ToppleGroup)
            {
                if (id < 0 || id >= d.Chunks.Count || d.Chunks[id].State != ChunkState.Gone) continue;
                if (feel.Dressing != null) feel.Dressing.OnChunkGone(id);
                if (runner.DistrictView != null) runner.DistrictView.OnEvent(new HlEvent { Type = HlEv.ChunkBroken, A = id });
            }
        }

        // Nit 7: a kill counts for CRUSHED only when the hit that killed it was a slag pulse (the sim emits the hit, then the kill, in one go),
        // never a gun's kill over a pool.
        void CountKill(Raid raid, in HlEvent e, Vector3 at, bool reduced)
        {
            bool slag = lastHitSlag && lastHitId == e.A;
            lastHitId = -1; lastHitSlag = false;
            if (!slag) return;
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
            bool paused = runner.Paused;
            if (!paused) clock += dt; else dt = 0f;                           // nit 6: pulses, dust and smoke stand still while paused
            TickPools(raid, dt, reduced);
            TickBurning(raid, focus, dt, reduced);
            TickMine(raid, me, live, dt);
            TickChimney(raid, dt, reduced);
        }

        void TickPools(Raid raid, float dt, bool reduced)
        {
            foreach (var v in pools) if (v != null) v.Seen = false;
            foreach (var p in raid.Pools) { var v = EnsurePool(raid, p.Id); if (v != null) v.Seen = true; }
            float now = clock;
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

        // White-hot feet and smoke on every enemy burning in a pool, near the lens, a few at a time (GF-6). Each pulse does emit an EnemyHit, but the
        // sim tags it (B Raid.SlagHitB, no white flash) and HazardCues.Owns keeps it silent in the cue table, so this is the burn's only feedback.
        void TickBurning(Raid raid, Vector3 focus, float dt, bool reduced)
        {
            if (raid.Pools.Count == 0 || dt <= 0f) return;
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
                feel.Bursts.Emit(Burst.Sparks, feet, HazardFeel.Count(3, reduced), Vector3.down);
                feel.Bursts.Emit(Burst.Dust, feet + Vector3.up * 1.5f, 1, Vector3.up * 0.5f, 0.6f);
            }
        }

        // ---- my mech: the slag burn edge and hiss

        void TickMine(Raid raid, Mech me, bool live, float dt)
        {
            float now = Time.unscaledTime;
            if (!live || !burn.Burning(now)) { burnHissT = 0f; return; }
            feel.Hud.Tint(HazardFeel.Slag, HazardFeel.BurnEdge);
            burnHissT -= dt;
            if (burnHissT > 0f) return;
            burnHissT = HazardFeel.BurnHissEvery;
            feel.Audio.Play(Sfx.GripHiss, 0.3f, 0.7f, null);
        }

        // ---- the chimney

        void TickChimney(Raid raid, float dt, bool reduced)
        {
            var d = raid.District;
            if (!d.HasTopple) { ShowLane(HazardFeel.Lane.None); return; }
            int step = d.ToppleStep;
            var lane = HazardFeel.LaneFor(step, step < 0 && HazardFeel.StackPlanted(raid));
            if (lane != HazardFeel.Lane.None && !laneBuilt) BuildLane(d);
            ShowLane(lane);
            if (lane == HazardFeel.Lane.Dashed) { var c = HlPalette.GovRed; c.a = HazardFeel.LaneDashed; laneDash.startColor = laneDash.endColor = c; }
            else if (lane == HazardFeel.Lane.Red)
            {
                var c = HlPalette.GovRed; c.a = HazardFeel.LaneRed; laneSolid.startColor = laneSolid.endColor = c;
                c.a = HazardFeel.LaneAlpha(clock, reduced); laneMat.color = c;
                c.a = HazardFeel.FootFill; footMat.color = c;
            }

            if (step == 0)   // the creak: dust down the stack's base, a second groan halfway
            {
                var s = d.ToppleStack;
                creakDustT -= dt;
                if (dt > 0f && creakDustT <= 0f)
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
            foreach (var m in new[] { lineMat, dashMat, laneMat, footMat, proxyMat }) if (m != null) Destroy(m);
            if (chipMat != null && (font == null || chipMat != font.material)) Destroy(chipMat);
            if (dashes != null) Destroy(dashes);
        }
    }
}
