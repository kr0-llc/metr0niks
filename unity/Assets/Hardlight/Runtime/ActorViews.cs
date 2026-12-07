using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // The mechs (InkPoc's Breaker, scaled to 10 m and driven by sim state), inked drones and walkers, drone orbs,
    // scrap cubes, minigun tracers and the marks over the last enemies. Positions are smoothed between ticks.
    // Plain views: the juicer adds hit-stop, shake and bursts in Runtime/Feel.
    public sealed class ActorViews : MonoBehaviour
    {
        public const float BreakerHeight = 4.05f;             // the Breaker's built height in rig units: the kept r5 Tripo assembly (ASSET-051, 2.013 torso units; the PoC primitives stood 3.7)
        public static float MechScale => ScaleFor(HlMoveTune.Default);   // the default tune: the garage and the lab clips
        public static float ScaleFor(HlMoveTune t) => t.MechHeight / BreakerHeight;   // a raid's mech follows its tune's MechHeight (TDD-D28)
        float mechScale = ScaleFor(HlMoveTune.Default);

        // The drone orb is government red (QA UX-1): at HDR x3 bloom washed the emission to pastel pink (#fec5d3, the crew colour). Now a dark red core
        // under an emission of only x1.3, so the bloom keeps it red; the net colour stays the red too.
        public const float OrbHdr = 1.3f;
        // Properties, not static readonly fields (2026-12-03): the colour-vision mapping reads PlayerPrefs, which Unity refuses inside this MonoBehaviour's static initializer (it ran in AddComponent and read Off for the whole session), so the palette is read when the colour is used.
        public static Color OrbCore => Feel.HlPalette.GovRedDeep;
        public static Color OrbEmission => Feel.HlPalette.GovGlow * OrbHdr;
        // DP-19 (deep playtest 2026-11-30: sampled #fd83aa at night): x1.3 still met the night bloom (threshold 1.1, knee from 0.55, tint d8d0ff), and
        // the lavender bloom on a clipped red read crew pink. `look orbred`: the canon State red (e0283c) at OrbGain, its linear peak under OrbPeakMax,
        // a darker core, and a hard red fresnel rim (HlInkLit _SkinRim in _SkinTag) for the ink edge; so the orb never feeds the bloom and stays red.
        // The glow leans a few degrees warm of e0283c (green a touch over blue): the night haze and grade add a lavender lift after the material
        // (capture 2026-11-30: e0283c read #ff5875, hue 350), so a warm source lands nearer the State red than the canon hex itself.
        public static readonly Color OrbInk = Feel.HlPalette.Hex("e0283c"), OrbGlow = Feel.HlPalette.Hex("f0281e");
        public static Color OrbCoreRed => Feel.HlPalette.GovRedDeep * 0.5f;
        public const float OrbGain = 0.92f, OrbRim = 0.3f, OrbPeakMax = 0.8f;
        /// The orb's emission (gamma-space colour, as SetColor takes it): State red under the bloom knee with `look orbred`, else the old x1.3 glow.
        public static Color OrbEmissionFor(bool red) { if (!red) return OrbEmission; var c = OrbGlow * OrbGain; c.a = 1f; return c; }
        public static Material OrbMaterial() => OrbMaterial(Dressing.LookProfile.OrbRed);
        public static Material OrbMaterial(bool red)
        {
            if (!red) return InkVolumeFactory.Lit(OrbCore, OrbEmission, Feel.HlPalette.GovGlow);
            if (orbRedMat != null) return orbRedMat;   // one copy for the session: a `look orbred` flip builds nothing new
            orbRedMat = new Material(InkVolumeFactory.Lit(OrbCoreRed, OrbEmissionFor(true), Feel.HlPalette.GovGlow)) { name = "orb State red" };   // a copy: the rim is this material's own
            orbRedMat.SetColor("_SkinTag", OrbInk); orbRedMat.SetFloat("_SkinRim", OrbRim);
            return orbRedMat;
        }
        bool orbRedNow;
        static Material orbRedMat;

        Raid raid;
        public readonly List<MechView> Mechs = new List<MechView>();
        readonly Dictionary<int, EnemyView> enemies = new Dictionary<int, EnemyView>();
        readonly EnemyViewPool pool = new EnemyViewPool();
        readonly HashSet<int> liveIds = new HashSet<int>(); readonly List<int> goneIds = new List<int>();
        public EnemyViewPool Pool => pool;
        public const int BuildsPerCapture = 6;   // views built from scratch per sim tick: 200 landing at once spread over ~0.5 s instead of one hitch
        public static int CaptureScansForTests;     // views checked against the live-id set by Capture (a test reads it: one per view, never one per enemy)
        readonly List<Transform> orbs = new List<Transform>(), scraps = new List<Transform>(), podCrates = new List<Transform>(), podBeams = new List<Transform>();
        Material podRepairMat, podClockMat, podBeamMat, podBeamClockMat; Mesh cyl;
        readonly List<(LineRenderer lr, float t)> tracers = new List<(LineRenderer, float)>();
        Material orbMat, scrapMat, tracerMat, markMat, eliteTracerMat;
        readonly HashSet<int> eliteIds = new HashSet<int>();   // kr0 2026-11-22: the Elites' ids this frame, so their bolts draw as minigun tracers
        Mesh cube, sphere;

        public sealed class MechView
        {
            public Hardlight.InkKit.Breaker Breaker; public Vector3 Prev, Cur; public float PrevAim, CurAim;
            public Vector3 PrevVel, CurVel;   // sim velocity at the last two ticks: Render interpolates it
            public readonly Diag.TickLag Lag = new Diag.TickLag();   // every tick's velocity change, integrated per frame for the Breaker's body lag (review M1)
        }

        public void Init(Raid r)
        {
            var hf = GetComponent<Feel.HeldFollow>(); if (hf == null) hf = gameObject.AddComponent<Feel.HeldFollow>(); hf.Actors = this;   // GDD-D111: the held drone follows the palm after BossView
            raid = r; mechScale = ScaleFor(r.Move);
            if (orbMat == null)
            {
                TripoKit.Prewarm();
                orbMat = OrbMaterial(orbRedNow = Dressing.LookProfile.OrbRed);   // government shots are red, never pink
                scrapMat = PInk.Glow(PInk.Hex("7ff0ff"), 1.6f, PInk.Cyan);
                var pr = Feel.HlPodFx.Tint(PodType.Repair); var pc = Feel.HlPodFx.Tint(PodType.Overclock);   // GDD-D270: SailOut's pod colours
                podRepairMat = PInk.Glow(pr, 1.4f, pr); podClockMat = PInk.Glow(pc, 1.4f, pc);
                podBeamMat = InkVolumeFactory.Blob(pr * 2f, 0f, 0f); podBeamClockMat = InkVolumeFactory.Blob(pc * 2f, 0f, 0f);
                var tc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cyl = tc.GetComponent<MeshFilter>().sharedMesh; Kill(tc);
                tracerMat = InkVolumeFactory.Blob(PInk.Hex("ffd9a8") * 2f, 1f, 0f);
                eliteTracerMat = InkVolumeFactory.Blob(EliteTracerColor * 2f, 1f, 0f);   // the player's tracer, in sodium orange
                markMat = PInk.Glow(PInk.Orange, 2.5f, PInk.Orange);
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = tmp.GetComponent<MeshFilter>().sharedMesh; Kill(tmp);
                tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere = tmp.GetComponent<MeshFilter>().sharedMesh; Kill(tmp);
            }
            foreach (var m in Mechs) if (m.Breaker) Kill(m.Breaker.gameObject);
            Mechs.Clear();
            foreach (var e in enemies.Values) if (e) Kill(e.gameObject);
            enemies.Clear(); pool.Clear();   // a raid start drops every view, parked ones too: their Tripo materials belong to the old grade
            TripoKit.ResetGrade();     // the old raid's graded materials are gone; the shared enemy materials below are made again and re-registered
            EnemyView.ResetShared();   // a new raid: the shared Tripo materials are re-made (and re-graded by whoever grades them)
            pool.Prewarm(transform);   // walkers, drones and snipers are built hidden here, inside the raid-build budget, so a wave landing builds nothing
            foreach (var m in r.Mechs)
            {
                var b = Hardlight.InkKit.Breaker.Build(transform);
                b.transform.localScale = Vector3.one * mechScale;
                Decorate(b);
                foreach (var rend in b.GetComponentsInChildren<Renderer>()) rend.shadowCastingMode = ShadowCastingMode.On;
                TripoRig.Attach(b, m.Idx);                // the Tripo ink meshes on the same rig (skin neon by pilot, MechSkins); F1 flips back to the primitives
                ItemViews.Mount(b, m.Loadout, r, m.Idx);  // Pack A parts on the rig (after Tripo, so F1 does not hide them): rail, cutter, winch, mortar, vent, Nanite core, Mk2
                var p = new Vector3(m.X, m.Y, m.Z);
                Mechs.Add(new MechView { Breaker = b, Prev = p, Cur = p, PrevAim = m.Aim, CurAim = m.Aim });
                b.transform.position = p;
            }
        }

        // Ink detail on the PoC Breaker (rounder shoulders, hydraulic pistons, knee pads, antennae, cyan lamps, a pink stripe),
        // all parented to its own pivots so it moves with the rig and the footprint and pivots are the same.
        static void Decorate(Hardlight.InkKit.Breaker b)
        {
            var pinkDeep = PInk.Mat(PInk.MechPinkDeep, PInk.Pink); var dark = PInk.Mat(PInk.Hex("3b3d52"), PInk.Pink);
            var cream = PInk.Mat(PInk.Cream, PInk.Pink); var grey = PInk.Mat(PInk.MechGrey, PInk.Pink);
            var lampC = PInk.Glow(PInk.Cyan, 2.4f, PInk.Cyan); var lampP = PInk.Glow(PInk.Pink, 2.4f, PInk.Pink);
            var body = b.TorsoPitch.Find("Body");
            if (body != null)
            {
                foreach (var s in new[] { -1, 1 })
                {
                    PInk.Ball(body, new Vector3(s * 1.0f, 0.55f, 0), new Vector3(0.95f, 0.75f, 1.1f), pinkDeep);   // round pauldron over the box
                    PInk.Cyl(body, new Vector3(s * 1.0f, 0.95f, 0.1f), 0.1f, 0.5f, dark, new Vector3(0, 0, s * 8));   // shoulder piston
                    PInk.Ball(body, new Vector3(s * 0.98f, 0.95f, 0.4f), Vector3.one * 0.14f, s < 0 ? lampP : lampC);
                    PInk.Box(body, new Vector3(s * 0.3f, 0.82f, 0.55f), new Vector3(0.38f, 0.1f, 0.4f), dark, new Vector3(-12, 0, 0));   // brow plate
                    PInk.Cyl(body, new Vector3(s * 0.38f, 0.95f, -0.85f), 0.2f, 0.4f, grey);                      // exhaust stack
                }
                PInk.Cyl(body, new Vector3(0.62f, 1.25f, -0.5f), 0.04f, 1.1f, dark, new Vector3(8, 0, -6));     // whip antenna
                PInk.Ball(body, new Vector3(0.66f, 1.8f, -0.55f), Vector3.one * 0.1f, lampP);
                PInk.Cyl(body, new Vector3(-0.5f, 1.05f, -0.45f), 0.03f, 0.7f, dark, new Vector3(-6, 0, 8));    // short mast
                PInk.Box(body, new Vector3(0, -0.1f, 0.8f), new Vector3(1.1f, 0.07f, 0.04f), lampC);            // chest strip
                PInk.Box(body, new Vector3(-0.2f, 0.42f, 0.78f), new Vector3(0.7f, 0.05f, 0.04f), cream, new Vector3(0, 0, -10));   // hand-painted stripe
            }
            foreach (var th in new[] { b.Hips.Find("ThighL"), b.Hips.Find("ThighR") })
            {
                if (th == null) continue;
                float s = th.localPosition.x < 0 ? -1 : 1;
                PInk.Cyl(th, new Vector3(s * 0.04f, -0.42f, 0.3f), 0.1f, 0.85f, dark);                        // hydraulic piston
                PInk.Cyl(th, new Vector3(s * 0.04f, -0.2f, 0.3f), 0.16f, 0.3f, grey);
                var shin = th.Find("Shin");
                if (shin != null)
                {
                    PInk.Ball(shin, new Vector3(0, 0.0f, 0.2f), new Vector3(0.52f, 0.46f, 0.38f), pinkDeep);   // knee pad
                    PInk.Cyl(shin, new Vector3(0, -0.4f, -0.33f), 0.09f, 0.7f, dark);                         // rear piston
                }
            }
        }

        // After every tick: shift current to previous and read the new state.
        public void Capture()
        {
            for (int i = 0; i < Mechs.Count; i++)
            {
                var m = raid.Mechs[i]; var v = Mechs[i];
                v.Prev = v.Cur; v.Cur = new Vector3(m.X, m.Y, m.Z); v.PrevAim = v.CurAim; v.CurAim = m.Aim;
                v.PrevVel = v.CurVel; v.CurVel = new Vector3(m.Vx, m.Vy, m.Vz); v.Lag.Tick(v.CurVel / mechScale * 2f);
            }
            liveIds.Clear(); int built = 0;
            foreach (var e in raid.Enemies)
            {
                liveIds.Add(e.Id);
                if (!enemies.TryGetValue(e.Id, out var ev) || !ev)
                {
                    // a view built from scratch counts against the tick's budget; an enemy still dropping in waits for the next tick, but one that is
                    // alive and landed always gets its view now (it can be shot at, and a sniper's beam and ring live on it)
                    if (!pool.Has(e) && e.Dropping && built >= BuildsPerCapture) continue;
                    if (!pool.Has(e)) built++;
                    ev = pool.Take(transform, e); enemies[e.Id] = ev;
                }
                ev.Capture(e); ev.SetCarrier(e, raid.CarrierId > 0 && e.Id == raid.CarrierId && e.Alive);
            }
            // views of enemies the sim has removed: one pass over the views against the set of live ids (it was one pass over the enemies per view)
            goneIds.Clear();
            foreach (var kv in enemies) { CaptureScansForTests++; if (!liveIds.Contains(kv.Key)) goneIds.Add(kv.Key); }
            foreach (int id in goneIds) { var v = enemies[id]; enemies.Remove(id); if (v && v.Last != null && v.Last.Hp <= 0f && Application.isPlaying) v.SpawnWreck(); if (v && !pool.Park(v)) Kill(v.gameObject); }
        }

        static void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }   // EditMode tests run Capture too

        // GDD-D111 (the drone grab, juicer): a held drone rides the boss's palm. The palm moves in BossView.LateUpdate, so this runs after it (execution order)
        // and the drone never trails the hand by a frame. heldNow is filled by Render and reused (no per-frame allocation).
        readonly List<EnemyView> heldNow = new List<EnemyView>(4);
        public int HeldCount => heldNow.Count;
        public void FollowHeld()
        {
            for (int i = 0; i < heldNow.Count; i++)
            {
                var d = heldNow[i]; if (!d || d.Last == null) continue;
                if (!enemies.TryGetValue(d.Last.HeldBy, out var bv) || !bv || bv.Last == null) { d.HoldAnchor = null; continue; }
                float age = Feel.ThrowFeel.GripAge(bv.Last.State, bv.Last.T);
                d.HoldInHand(Feel.ThrowFeel.HandWorld(bv.BossKit, out var hand) ? (Vector3?)hand : null, age);
            }
        }

        void Update()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.f1Key.wasPressedThisFrame)
            {
                TripoKit.Toggle();
                var hud = HlRunner.Instance != null && HlRunner.Instance.FeelLayer != null ? HlRunner.Instance.FeelLayer.Hud : null;
                if (hud != null) hud.Toast(TripoKit.Enabled ? "Tripo ink meshes (F1)" : "Primitive rigs (F1)");
            }
        }

        public void OnEvent(in HlEvent e)
        {
            if (e.Type == HlEv.Shot) Tracer(new Vector3(e.X, e.Y, e.Z), new Vector3(e.X2, e.Y2, e.Z2));
            else if (e.Type == HlEv.Ricochet)
            {   // GDD-D105 placeholder: a red spark off the shield toward the shooter (the bolt itself is the stretched red orb below)
                var a = new Vector3(e.X, e.Y, e.Z); var dir = (new Vector3(e.X2, e.Y2, e.Z2) - a).normalized;
                Tracer(a, a + dir * RicochetSpark, orbMat);
            }
            else if (e.Type == HlEv.MechHit && e.A < Mechs.Count && Mechs[e.A].Breaker && (e.V >= 6f || e.B != 0) && e.B != Feel.HazardCues.SlagHit && e.B != Raid.LiveMechB) Mechs[e.A].Breaker.GetComponent<TripoRig>()?.Flinch();   // a slag pulse (B 8) never flinches: HazardFx plays the entry
            else if (e.Type == HlEv.MechDead && e.A < Mechs.Count && Mechs[e.A].Breaker)
            {
                var t = Mechs[e.A].Breaker.transform; t.localRotation = Quaternion.Euler(0, t.eulerAngles.y, 70); // knocked over; the juicer owns the wreck
            }
            else if (e.Type == HlEv.Revived && e.A < Mechs.Count && Mechs[e.A].Breaker) Stand(e.A, new Vector3(e.X, e.Y, e.Z));
        }

        // Co-op revive (G): the wreck stands up where the sim put it, beside its payer. Upright (the 70 degree tilt undone), no slide from
        // the wreck (Prev and Cur both at the new spot) and the Breaker animating again (Render switched it off while the mech was dead).
        public void Stand(int idx, Vector3 at)
        {
            var v = Mechs[idx]; var b = v.Breaker;
            var m = raid != null && idx < raid.Mechs.Count ? raid.Mechs[idx] : null;
            v.Prev = v.Cur = at;
            if (m != null) v.PrevAim = v.CurAim = m.Aim;
            b.transform.SetPositionAndRotation(at, Quaternion.Euler(0, b.transform.eulerAngles.y, 0));
            b.enabled = true;
        }

        /// Interpolates aim or head angles stored in radians without wrapping the long way around South (+/-pi).
        public static float LerpAimDeg(float prevRad, float curRad, float alpha) => Mathf.LerpAngle(prevRad * Mathf.Rad2Deg, curRad * Mathf.Rad2Deg, alpha);

        public void Render(float alpha)
        {
            if (raid == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var m = raid.Mechs[i]; var v = Mechs[i]; var b = v.Breaker;
                if (m.Dead) { b.enabled = false; v.Lag.Impulse(alpha, 0f); continue; }   // the lag clock keeps up, so a revive does not replay old ticks
                b.transform.position = Vector3.Lerp(v.Prev, v.Cur, alpha);
                // the Breaker animates in its own (unscaled) units: twice the local velocity with twice the stride length
                // gives a full 30 degree swing at 8 m/s and a step of about 4 m, so the feet stay locked to the ground
                // the velocity is interpolated like the position, and the lag gets every tick's acceleration over the visual time this frame
                // covers, so a one-tick dash or jet tilts the body the same at 30 or 144 fps and the lean settles while no tick runs (Mac plan, S3)
                b.velocity = Vector3.Lerp(v.PrevVel, v.CurVel, alpha) / mechScale * 2f;
                b.ExternalLagImpulse = v.Lag.Impulse(alpha, b.LegYaw);
                b.StrideLength = 3f;
                b.aimYaw = LerpAimDeg(v.PrevAim, v.CurAim, alpha);
                b.aimPitch = -m.AimPitch * Mathf.Rad2Deg;
                b.firing = m.Firing;
                b.grounded = m.Grounded;
                b.jetting = m.JetT > 0;
                b.charge = m.Ring >= 0 ? Mathf.Clamp01(m.Ring / RulesProfile.Default.RingTarget) : Mathf.MoveTowards(b.charge, 0, 6 * dt);
                b.strike = Mathf.Clamp01(m.PileT / 0.4f);
            }
            heldNow.Clear();
            foreach (var ev in enemies.Values) { ev.Render(alpha); if (ev.Last != null && ev.Last.HeldBy != 0) heldNow.Add(ev); }   // GDD-D111: the drones in the Juggernaut's fist
            if (orbRedNow != Dressing.LookProfile.OrbRed) orbMat = OrbMaterial(orbRedNow = Dressing.LookProfile.OrbRed);   // `look orbred` A/B: the next Sync swaps it in
            Sync(orbs, raid.Orbs.Count, orbMat, sphere, 1.1f);
            eliteIds.Clear(); foreach (var en in raid.Enemies) if (en.K != null) eliteIds.Add(en.Id);
            for (int i = 0; i < raid.Orbs.Count; i++)
            {
                var o = raid.Orbs[i]; var tr = orbs[i];
                tr.position = new Vector3(o.X + o.Vx * FixedClock.Dt * alpha, o.Y + o.Vy * FixedClock.Dt * alpha, o.Z + o.Vz * FixedClock.Dt * alpha);
                bool tracer = o.Red && eliteIds.Contains(o.From);
                var mr = tr.GetComponent<MeshRenderer>(); var want = tracer ? eliteTracerMat : orbMat;
                if (mr.sharedMaterial != want) mr.sharedMaterial = want;
                // `look orbred`: the orb is an enemy part to the ink (actor and enemy bits): the world-only light terms (wet street, wall pools, the
                // hologram's red wash) stop tinting it pink, and the enemy silhouette line inks its edge; off the default and spill light layers, so no
                // street lamp or neon spill light lifts it toward pink either
                uint lm = orbRedNow && !tracer ? Feel.HlLook.ActorLayer | Feel.HlLook.EnemyLayer : 1u;   // an Elite tracer keeps the default mask
                if (mr.renderingLayerMask != lm) mr.renderingLayerMask = lm;
                if (tracer)
                {   // kr0 2026-11-22 ("its bullets look dumb"): an Elite's minigun bolt is a tracer streak like the player's, its head on the bolt (the sim's bolt is unchanged)
                    var dir = new Vector3(o.Vx, o.Vy, o.Vz).normalized;
                    tr.rotation = Quaternion.LookRotation(dir); tr.localScale = TracerScale; tr.position -= dir * TracerScale.z * 0.45f;
                }
                else if (o.Red) { tr.rotation = Quaternion.LookRotation(new Vector3(o.Vx, o.Vy, o.Vz)); tr.localScale = BoltScale; }   // GDD-D105: a ricochet bolt is a streak
                else { tr.rotation = Quaternion.identity; tr.localScale = Vector3.one * (1.1f * (1f - 0.8f * Raid.OrbFade(o))); }   // kr0 2026-12-01 (543ed50c): a drone orb shrinks away over the end of its range
            }
            // drop pods (M2): a beam marks where one lands; GDD-D270 (ported from SailOut): the pod is a drum with a dome cap that drops from
            // 30 m over the marker's last 0.8 s (PodDrop) and spins on the floor
            SyncPods(raid.Pods.Count);
            Sync(podBeams, raid.Pods.Count, podBeamMat, cyl, 1f);
            for (int i = 0; i < raid.Pods.Count; i++)
            {
                var o = raid.Pods[i];
                float fall = o.Landed ? 0f : Feel.PodWatch.DropHeight(o.T);
                podCrates[i].gameObject.SetActive(!float.IsInfinity(fall));
                if (!float.IsInfinity(fall)) podCrates[i].position = new Vector3(o.X, o.Y + fall, o.Z);
                podCrates[i].rotation = Quaternion.Euler(0, Time.time * 40f, 0);
                var pm = o.Type == PodType.Repair ? podRepairMat : podClockMat;
                for (int c = 0; c < podCrates[i].childCount; c++) podCrates[i].GetChild(c).GetComponent<MeshRenderer>().sharedMaterial = pm;
                podBeams[i].gameObject.SetActive(!o.Landed);
                podBeams[i].GetComponent<MeshRenderer>().sharedMaterial = o.Type == PodType.Repair ? podBeamMat : podBeamClockMat;
                podBeams[i].position = new Vector3(o.X, o.Y + 20f, o.Z); podBeams[i].localScale = new Vector3(0.4f, 20f, 0.4f);
            }
            Sync(scraps, raid.Scraps.Count, scrapMat, cube, 0.7f);
            for (int i = 0; i < raid.Scraps.Count; i++)
            {
                var s = raid.Scraps[i]; var t = scraps[i];
                t.position = new Vector3(s.X, s.Y + 0.35f + (s.Settled ? Mathf.Sin(Time.time * 3 + i) * 0.15f : 0), s.Z);
                t.rotation = Quaternion.Euler(30, Time.time * 90 + i * 37, 15);
            }
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                var (lr, t) = tracers[i]; t -= dt;
                if (t <= 0) { lr.gameObject.SetActive(false); tracers.RemoveAt(i); free.Push(lr); continue; }
                lr.widthMultiplier = 0.35f * t / 0.07f; tracers[i] = (lr, t);
            }
        }

        // GDD-D270: SailOut's pod, a 1.6 m drum 1.8 m tall with a 1.1 m dome on top (SoVault.DropPod's proportions)
        void SyncPods(int n)
        {
            while (podCrates.Count < n)
            {
                var root = new GameObject("pod");
                root.transform.SetParent(transform, false);
                Bit(root.transform, cyl, new Vector3(0f, 0.9f, 0f), new Vector3(1.6f, 0.9f, 1.6f));
                Bit(root.transform, sphere, new Vector3(0f, 1.9f, 0f), Vector3.one * 1.1f);
                podCrates.Add(root.transform);
            }
            for (int i = 0; i < podCrates.Count; i++) if (i >= n) podCrates[i].gameObject.SetActive(false);
        }

        void Bit(Transform parent, Mesh mesh, Vector3 at, Vector3 scale)
        {
            var go = new GameObject("bit");
            go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = podRepairMat; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Sync(List<Transform> pool, int n, Material m, Mesh mesh, float size)
        {
            while (pool.Count < n)
            {
                var go = new GameObject("bit");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * size;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
                pool.Add(go.transform);
            }
            for (int i = 0; i < pool.Count; i++) pool[i].gameObject.SetActive(i < n);
        }

        readonly Stack<LineRenderer> free = new Stack<LineRenderer>();

        const float RicochetSpark = 4f;                                     // metres of red spark off the Juggernaut's shield on a ricochet
        static readonly Vector3 BoltScale = new Vector3(0.6f, 0.6f, 2.8f);
        /// An Elite's minigun bolt drawn as a tracer: thin and long (metres), sodium orange (kr0's palette), the player's tracer material.
        public static readonly Vector3 TracerScale = new Vector3(0.28f, 0.28f, 6f);
        public static readonly Color EliteTracerColor = PInk.Hex("ffa64a");   // a ricochet bolt: a red streak along its flight

        void Tracer(Vector3 a, Vector3 b, Material m = null)
        {
            var lr = free.Count > 0 ? free.Pop() : null;
            if (lr == null)
            {
                lr = new GameObject("tracer").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false);
                lr.sharedMaterial = tracerMat; lr.positionCount = 2; lr.shadowCastingMode = ShadowCastingMode.Off;
            }
            lr.sharedMaterial = m != null ? m : tracerMat;
            lr.gameObject.SetActive(true);
            lr.SetPosition(0, a); lr.SetPosition(1, b);
            tracers.Add((lr, 0.07f));
        }

        public IEnumerable<EnemyView> EnemyViews => enemies.Values;
        public Material MarkMat => markMat;
    }

    // Parked enemy views, keyed by (kind, elite, H, R): a removed walker, drone or sniper goes back here instead of being destroyed, and the
    // next spawn of that kind takes one (Rebind resets every per-life field), so a wave landing builds and allocates nothing. Init pre-warms
    // the common kinds, hidden, during the raid build. Ticks, Bulwarks and the boss are built and destroyed as before.
    public sealed class EnemyViewPool
    {
        public const int WarmWalkers = 12, WarmDrones = 10, WarmSnipers = 4, MaxParked = 64, MaxBins = 12;   // bins keyed by (kind, elite, H, R); a new key past MaxBins is not parked
        readonly Dictionary<(EnemyKind, bool, float, float), Stack<EnemyView>> free = new Dictionary<(EnemyKind, bool, float, float), Stack<EnemyView>>();
        public int Parked { get { int n = 0; foreach (var s in free.Values) n += s.Count; return n; } }
        public int ParkedOf(EnemyKind kind, bool elite, float h, float r) => free.TryGetValue((kind, elite, h, r), out var s) ? s.Count : 0;

        public static bool Poolable(EnemyKind k) => k == EnemyKind.Walker || k == EnemyKind.Drone || k == EnemyKind.Sniper;
        static (EnemyKind, bool, float, float) Key(Enemy e) => (e.Kind, e.Elite, e.H, e.R);

        public void Clear() { foreach (var s in free.Values) foreach (var v in s) if (v) { if (Application.isPlaying) Object.Destroy(v.gameObject); else Object.DestroyImmediate(v.gameObject); } free.Clear(); }

        public bool Has(Enemy e) => Poolable(e.Kind) && free.TryGetValue(Key(e), out var s) && s.Count > 0;

        public EnemyView Take(Transform parent, Enemy e)
        {
            if (Poolable(e.Kind) && free.TryGetValue(Key(e), out var s))
                while (s.Count > 0)
                {
                    var v = s.Pop();
                    if (!v) continue;
                    v.Rebind(e); v.gameObject.SetActive(true);
                    return v;
                }
            return EnemyView.Make(parent, e);
        }

        /// False when the view is not poolable or its bin is full: the caller destroys it.
        public bool Park(EnemyView v)
        {
            if (!v || !Poolable(v.Kind) || v.Last == null) return false;
            var key = (v.Kind, v.Elite, v.Last.H, v.Last.R);
            if (!free.TryGetValue(key, out var s)) { if (free.Count >= MaxBins) return false; free[key] = s = new Stack<EnemyView>(); }
            if (s.Count >= MaxParked) return false;
            v.gameObject.SetActive(false);
            s.Push(v);
            return true;
        }

        // Builds views until the bin of a kind holds n (hidden).
        public void Warm(Transform parent, Enemy template, int n)
        {
            var key = Key(template);
            if (!free.TryGetValue(key, out var s)) free[key] = s = new Stack<EnemyView>();
            while (s.Count < n)
            {
                var v = EnemyView.Make(parent, template);
                v.Capture(template);       // Park keys on the enemy the view last saw
                v.gameObject.SetActive(false);
                s.Push(v);
            }
        }

        public void Prewarm(Transform parent)
        {
            Warm(parent, new Enemy { Kind = EnemyKind.Walker, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight }, WarmWalkers);
            Warm(parent, new Enemy { Kind = EnemyKind.Drone, R = HlTune.DroneRadius, H = 2f }, WarmDrones);
            Warm(parent, new Enemy { Kind = EnemyKind.Sniper, R = HlRoster.SniperRadius, H = HlRoster.SniperHeight }, WarmSnipers);
        }
    }

    // An inked enemy: the police walker (white and blue, cyan visor) or the riot drone (white disc, orange lamp),
    // after the PoC's dummies, sized to the sim. Flashes on hits, tilts in a stagger, a mark ring when it is one of the last.
    public sealed partial class EnemyView : MonoBehaviour, ITripoView
    {
        public int Id; public EnemyKind Kind; public bool Elite;
        Vector3 prev, cur; float prevHead, curHead;
        public Enemy Last;
        Transform body, head, legL, legR, mark, tell, primRoot;
        readonly List<Material> mats = new List<Material>();   // the materials this view uses (shared, cached by colour); a test reads them
        float phase;
        float primH, primR;                                    // the sim's size, kept so the primitive twin can be built on first use

        // Flash and lights-out ride on one MaterialPropertyBlock per view, applied to the renderers of the visible look only when the
        // quantised value changes (cleared to null at rest, so the SRP Batcher keeps batching idle enemies).
        readonly List<Renderer> rends = new List<Renderer>();
        // Contract: any renderer added to a view after its first Render (a lazy part, the carrier crate, the F1 twin) must set rendsDirty, or flash
        // and lights-out skip it. ApplyBlock rebuilds the list and rewrites the block when it is set.
        bool rendsDirty = true; MaterialPropertyBlock block; int appliedKey = int.MinValue;
        public static int BlockAppliesForTests;                        // batches of SetPropertyBlock calls made (a test reads it)
        public const int FlashSteps = 64;
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static int lookEpoch;                                   // bumped when F1 flips the looks: the visible renderers change, so the block is applied again
        public static void LooksChanged() => lookEpoch++;
        public const float ShadowMinSize = 0.6f;               // an enemy part whose largest world extent is under this casts no shadow

        // The enemy's materials are the cached InkLit ones (one per colour set), not a copy each: flash is in the block, not on the material.
        Material M(Color c, bool glow = false)
        {
            var m = glow ? PInk.Glow(c, 2.2f, PInk.Orange) : PInk.Mat(c, PInk.Orange);
            if (!mats.Contains(m)) mats.Add(m);
            return m;
        }

        public static EnemyView Make(Transform parent, Enemy e)
        {
            var go = new GameObject(e.Kind == EnemyKind.Drone ? "drone" : e.Elite ? "elite walker" : "walker");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<EnemyView>();
            v.Id = e.Id; v.Kind = e.Kind; v.Elite = e.Elite; v.primH = e.H; v.primR = e.R;
            if (e.Kind <= EnemyKind.Walker)
            {
                // the primitive body is the F1 twin: built now only when it is what shows (Tripo off, or its mesh missing); otherwise on the first F1
                bool twinNow = !TripoKit.Enabled || !TripoKit.Available(e.Kind == EnemyKind.Drone ? TripoPart.Drone : TripoPart.Walker);
                if (twinNow) v.BuildPrimitive(); else v.Mark(e.Kind == EnemyKind.Drone ? e.R * 2.2f : e.H + 2f);
                v.TripoInit(e);
            }
            else v.BuildRoster(e);   // the rest of the roster: Runtime/EnemyViews
            if (e.Kind <= EnemyKind.Walker || e.Kind == EnemyKind.Tick) v.ShareTripoMaterials();
            v.MarkActorParts();
            v.TrimShadows();
            v.cur = v.prev = new Vector3(e.X, e.Y, e.Z); v.curHead = v.prevHead = e.Head;
            return v;
        }

        // Every view of a kind used to make its own Tripo materials (3 for a walker, 2 for a tick); they only differ by mesh and the Elite grade,
        // and a view never changes them (flash is in the block). The first view's become the shared ones, the later views' are swapped for them and freed.
        // (EnemyView.Tripo.cs and TickView make the materials; this runs after them.)
        static readonly Dictionary<(string, bool), Material> sharedTripo = new Dictionary<(string, bool), Material>();
        public static void ResetShared() => sharedTripo.Clear();   // views already built keep their material; the next raid's first view makes the canon again
        void ShareTripoMaterials()
        {
            for (int i = mats.Count - 1; i >= 0; i--)
            {
                var m = mats[i];
                if (!m || !m.name.StartsWith("tripo ")) continue;
                var key = (m.name, Elite);
                if (!sharedTripo.TryGetValue(key, out var canon) || !canon) { sharedTripo[key] = m; TripoKit.RegisterShared(m, Elite); continue; }
                if (canon != m) TripoKit.RegisterShared(canon, Elite);   // the canon is in the grade sets again after a reset, and current
                if (canon == m) continue;
                foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial == m) r.sharedMaterial = canon;
                mats[i] = canon;
                if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
            }
        }

        void BuildPrimitive() { if (primRoot != null) return; if (Kind == EnemyKind.Drone) BuildDrone(primR); else BuildWalker(primH); }

        /// F1 to the primitives: builds the twin the first time (its parts are marked and trimmed like the rest). TripoKit.Set calls it before ApplyTripo(false).
        public void EnsurePrimitive()
        {
            if (!this || primRoot != null || Kind > EnemyKind.Walker) return;   // !this: a view Unity already destroyed (EditMode tests leave them registered)
            BuildPrimitive();
            MarkActorParts(); TrimShadows(); rendsDirty = true;
        }

        // Ink look v2: every enemy mesh joins the actor mask as an enemy: EnemyLayer only, never ActorLayer. The mask pass draws the ActorLayer
        // list and then the EnemyLayer list over it, so a part on both was drawn twice and only the second showed (the thinner enemy line,
        // 0.6 in the mask); on EnemyLayer alone it is drawn once and the line is the same. Hidden parts too (the primitives under a Tripo
        // enemy have it when F1 shows them), and lamps and cores: the line inks any unmarked pixel next to the mask. Mesh and skinned renderers
        // only (no mark or laser lines), and nothing under the mark or tell. Runs last in Make, so it also corrects the Tripo mounts.
        void MarkActorParts()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if ((r is MeshRenderer || r is SkinnedMeshRenderer) && !Under(r.transform, mark) && !Under(r.transform, tell) && !Under(r.transform, tTell))
                    r.renderingLayerMask = Kind == EnemyKind.Boss
                        ? (r.renderingLayerMask & ~Feel.HlLook.EnemyLayer) | Feel.HlLook.ActorLayer   // the Juggernaut boss takes the mechs' 6 px line (plan H3, item 7)
                        : (r.renderingLayerMask & ~Feel.HlLook.ActorLayer) | Feel.HlLook.EnemyLayer;
            rendsDirty = true;
        }

        // Shadows (view data): a drone or tick casts none, and no part smaller than ShadowMinSize does; the walker body, legs and sniper keep theirs.
        // The size is the mesh's largest local extent times the part's world scale, so a hidden part (Renderer.bounds is empty when inactive) is judged too.
        void TrimShadows()
        {
            bool none = Kind == EnemyKind.Drone || Kind == EnemyKind.Tick;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || mf.sharedMesh == null) continue;
                var ext = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                if (none || Mathf.Max(Mathf.Abs(ext.x), Mathf.Max(Mathf.Abs(ext.y), Mathf.Abs(ext.z))) < ShadowMinSize) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (none) foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static bool Under(Transform t, Transform root) => root != null && t.IsChildOf(root);

        void BuildWalker(float h)
        {
            // juicer hook: government units are red (kr0, 2026-11-02); an Elite keeps an amber trim.
            // Ink pass: a rounded shell with chamfered plates, rounded shoulders, hydraulic pistons, twin eye lamps, antennae.
            var white = M(Elite ? EliteSkin.Plate : Feel.HlPalette.GovRed); var blue = M(Elite ? Feel.HlPalette.EliteTrim : Feel.HlPalette.GovRedDeep); var dark = M(Feel.HlPalette.GovDark);
            var pale = M(Elite ? EliteSkin.Trim : Feel.HlPalette.GovPale); var visor = M(Elite ? EliteSkin.Core : Feel.HlPalette.GovGlow, true);   // Elite: State-red plates, gold (white-gold under the family) edges, a white-gold visor
            bool lensSwap = Kind == EnemyKind.Bulwark && Dressing.LookProfile.Fleet >= 2;
            if (lensSwap)
            {
                // the State family's Bulwark (K): a gunmetal body with red joints and white (bone) trim, its eyes amber until it commits
                white = M(StatePalette.Gunmetal); dark = M(StatePalette.GunmetalDark); pale = M(StatePalette.Bone); visor = M(StatePalette.SodiumAmber, true);
            }
            var root = PInk.Pivot(transform, "scale", Vector3.zero); primRoot = root;
            root.localScale = Vector3.one * (h / 3.2f);
            body = PInk.Pivot(root, "Body", new Vector3(0, 1.9f, 0));
            PInk.Ball(body, Vector3.zero, new Vector3(2.0f, 1.55f, 1.5f), white);                         // rounded shell
            PInk.Cyl(body, new Vector3(0, -0.5f, 0), 1.6f, 0.3f, blue);                                   // waist band
            PInk.Box(body, new Vector3(0, 0.12f, 0.68f), new Vector3(1.25f, 0.7f, 0.14f), dark, new Vector3(-8, 0, 0));   // chest plate
            for (int i = 0; i < 3; i++) PInk.Box(body, new Vector3(0, 0.0f - i * 0.14f, 0.77f), new Vector3(0.9f - i * 0.15f, 0.04f, 0.04f), pale);   // vents
            PInk.Box(body, new Vector3(-0.55f, 0.55f, 0.55f), new Vector3(0.45f, 0.35f, 0.2f), blue, new Vector3(-20, 20, 0));   // riveted panel
            PInk.Box(body, new Vector3(0, -0.2f, 0.95f), new Vector3(1.7f, 0.5f, 0.3f), dark);            // ram plow
            PInk.Box(body, new Vector3(0, -0.02f, 1.1f), new Vector3(1.55f, 0.12f, 0.1f), pale);          // plow edge
            foreach (var s in new[] { -1, 1 }) PInk.Cyl(body, new Vector3(s * 0.6f, -0.2f, 0.55f), 0.1f, 0.6f, dark, new Vector3(90, 0, 0));   // plow pistons
            PInk.Cyl(body, new Vector3(0.45f, 0.1f, -0.85f), 0.45f, 1.0f, dark);                          // back tank
            PInk.Cyl(body, new Vector3(-0.45f, 0.1f, -0.85f), 0.45f, 1.0f, blue);
            head = PInk.Pivot(body, "Head", new Vector3(0, 0.95f, 0.1f));
            PInk.Ball(head, Vector3.zero, new Vector3(1.1f, 0.75f, 0.95f), white);                        // dome head
            PInk.Cyl(head, new Vector3(0, -0.3f, 0), 0.7f, 0.18f, dark);                                  // neck ring
            PInk.Box(head, new Vector3(0, 0.02f, 0.4f), new Vector3(0.82f, 0.18f, 0.08f), dark);          // visor slot
            foreach (var s in new[] { -1, 1 }) { var eyeGo = PInk.Ball(head, new Vector3(s * 0.26f, 0.02f, 0.44f), new Vector3(0.22f, 0.16f, 0.1f), visor); if (lensSwap) AddLensRenderer(eyeGo.GetComponent<Renderer>()); }   // twin eyes
            PInk.Cyl(head, new Vector3(0.3f, 0.65f, -0.1f), 0.04f, 0.9f, dark, new Vector3(0, 0, -8));    // antennae
            PInk.Ball(head, new Vector3(0.36f, 1.1f, -0.1f), Vector3.one * 0.12f, visor);
            PInk.Cyl(head, new Vector3(-0.28f, 0.55f, -0.1f), 0.03f, 0.55f, dark, new Vector3(0, 0, 10));
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Ball(body, new Vector3(s * 1.2f, 0.4f, 0), new Vector3(0.8f, 0.75f, 0.85f), white);      // round pauldron
                PInk.Cyl(body, new Vector3(s * 1.2f, 0.85f, 0), 0.12f, 0.3f, dark);
                PInk.Cyl(body, new Vector3(s * 1.2f, -0.25f, 0.1f), 0.32f, 0.7f, blue);                       // upper arm
                PInk.Cyl(body, new Vector3(s * 1.34f, -0.3f, 0.12f), 0.1f, 0.6f, dark);                       // arm piston
                PInk.Ball(body, new Vector3(s * 1.25f, -0.62f, 0.2f), Vector3.one * 0.4f, dark);              // elbow
                PInk.Box(body, new Vector3(s * 1.25f, -0.95f, 0.3f), new Vector3(0.45f, 0.6f, 0.5f), white, new Vector3(-8, 0, 0));
                PInk.Ball(body, new Vector3(s * 1.25f, -1.3f, 0.45f), Vector3.one * 0.36f, blue);             // fist
            }
            legL = Leg(root, -1, white, blue, dark); legR = Leg(root, 1, white, blue, dark);
            if (Elite) BuildEliteParts(body, new Bounds(new Vector3(0, 0.1f, 0), new Vector3(2.8f, 1.8f, 1.7f)));
            tell = PInk.Pivot(body, "tell", new Vector3(0, 1.6f, 0));
            PInk.Ball(tell, Vector3.zero, Vector3.one * 0.5f, M(Feel.HlPalette.GovGlow, true));
            tell.gameObject.SetActive(false);
            Mark(h + 2f);
        }

        Transform Leg(Transform root, int s, Material white, Material blue, Material dark)
        {
            var hip = PInk.Pivot(root, "Leg", new Vector3(s * 0.55f, 1.25f, 0));
            PInk.Ball(hip, Vector3.zero, Vector3.one * 0.5f, blue);
            PInk.Cyl(hip, new Vector3(0, -0.42f, 0), 0.38f, 0.75f, dark);                                 // thigh
            PInk.Cyl(hip, new Vector3(s * 0.2f, -0.45f, 0.22f), 0.09f, 0.75f, blue);                      // piston
            PInk.Ball(hip, new Vector3(0, -0.8f, 0.08f), new Vector3(0.5f, 0.45f, 0.5f), blue);           // knee
            PInk.Box(hip, new Vector3(0, -1.0f, 0.05f), new Vector3(0.52f, 0.5f, 0.55f), white, new Vector3(-6, 0, 0));
            PInk.Box(hip, new Vector3(0, -1.2f, 0.18f), new Vector3(0.68f, 0.14f, 0.9f), blue);
            PInk.Ball(hip, new Vector3(0, -1.18f, 0.6f), new Vector3(0.5f, 0.2f, 0.3f), dark);            // toe cap
            return hip;
        }

        void BuildDrone(float r)
        {
            var white = M(Feel.HlPalette.GovRed); var blue = M(Feel.HlPalette.GovDark); var lamp = M(Feel.HlPalette.GovGlow, true);   // juicer hook: red
            var deep = M(Feel.HlPalette.GovRedDeep); var pale = M(Feel.HlPalette.GovPale);
            var root = PInk.Pivot(transform, "scale", Vector3.zero); primRoot = root;
            root.localScale = Vector3.one * (r * 1.4f);   // drawn at the sim's hit radius (Raid.HitRadius) so it reads at range
            body = PInk.Pivot(root, "Body", Vector3.zero);
            PInk.Ball(body, new Vector3(0, 0.05f, 0), new Vector3(1.3f, 0.85f, 1.3f), white);           // dome shell
            PInk.Cyl(body, new Vector3(0, -0.12f, 0), 1.45f, 0.2f, blue);                                  // skirt
            PInk.Cyl(body, new Vector3(0, -0.02f, 0), 1.2f, 0.06f, pale);                                  // pale seam
            PInk.Ball(body, new Vector3(0, -0.05f, 0.58f), new Vector3(0.38f, 0.3f, 0.3f), lamp);          // lens
            PInk.Cyl(body, new Vector3(0, -0.05f, 0.5f), 0.5f, 0.1f, blue, new Vector3(90, 0, 0));          // lens collar
            PInk.Cyl(body, new Vector3(0.2f, 0.55f, -0.1f), 0.03f, 0.7f, blue, new Vector3(0, 0, -10));     // antennae
            PInk.Ball(body, new Vector3(0.25f, 0.9f, -0.1f), Vector3.one * 0.08f, lamp);
            PInk.Cyl(body, new Vector3(-0.25f, 0.5f, -0.1f), 0.025f, 0.45f, blue, new Vector3(0, 0, 12));
            for (int i = 0; i < 4; i++)
            {
                var arm = PInk.Pivot(body, "Arm", Vector3.zero, new Vector3(0, 45 + i * 90, 0));
                PInk.Box(arm, new Vector3(0, 0.1f, 0.95f), new Vector3(0.18f, 0.14f, 1.0f), blue);
                PInk.Cyl(arm, new Vector3(0, 0.0f, 0.8f), 0.07f, 0.28f, deep, new Vector3(0, 0, 90));      // strut
                PInk.Cyl(arm, new Vector3(0, 0.12f, 1.5f), 0.22f, 0.16f, deep);                            // motor
                PInk.Cyl(arm, new Vector3(0, 0.22f, 1.5f), 0.85f, 0.04f, deep);                            // rotor disc
            }
            for (int i = 0; i < 3; i++)                                                                     // landing legs
                PInk.Cyl(body, new Vector3(Mathf.Cos(i * 2.09f) * 0.35f, -0.5f, Mathf.Sin(i * 2.09f) * 0.35f), 0.04f, 0.5f, blue, new Vector3(Mathf.Sin(i * 2.09f) * 14f, 0, -Mathf.Cos(i * 2.09f) * 14f));
            PInk.Cyl(body, new Vector3(0, -0.55f, 0.2f), 0.18f, 0.5f, M(PInk.Hex("3a4058")), new Vector3(70, 0, 0));   // gun
            Mark(r * 2.2f);
        }

        void Mark(float y)
        {
            if (mark != null) return;
            mark = new GameObject("mark").transform;
            mark.SetParent(transform, false);
            mark.localPosition = new Vector3(0, y, 0);
            var lr = mark.gameObject.AddComponent<LineRenderer>();
            lr.sharedMaterial = PInk.Glow(PInk.Orange, 2.6f, PInk.Orange);
            lr.loop = true; lr.useWorldSpace = false; lr.positionCount = 3; lr.widthMultiplier = 0.35f;
            lr.SetPosition(0, new Vector3(-1.4f, 1.6f, 0)); lr.SetPosition(1, new Vector3(1.4f, 1.6f, 0)); lr.SetPosition(2, new Vector3(0, 0, 0));
            lr.shadowCastingMode = ShadowCastingMode.Off;
            mark.gameObject.SetActive(false);
        }

        public void Capture(Enemy e)
        {
            Last = e; prev = cur; prevHead = curHead;
            cur = new Vector3(e.X, e.Y, e.Z); curHead = e.Head;
        }

        public float ExtraFlash;     // a one-shot flash a kit view asks for (the boss's Blackout resist); 0 when none
        bool shownOff;
        public Vector3? HoldAnchor; Vector3 holdHand; public BossView BossKit => rosterView as BossView;   // GDD-D111: the palm this drone rides this frame (null when free)
        float rebootT, spin, spinRate = 720f;     // Blackout: a flash when it comes back on; a shut-off drone's rotors spin down (a slow turn of the whole body)

        // The block for this frame's flash (in 1/FlashSteps) and lights-out (no emission and a desaturated map while the sim says the enemy
        // is shut off, EnemyOff to EnemyOn): applied only when it changes, and only to renderers that are showing (the hidden F1 twin gets none;
        // F1 bumps lookEpoch, which applies it again to whichever look is now visible). Line renderers (mark, tell line) keep their own look.
        // The chase lens inside an enemy's mesh (a drone or a walker at the lens, ship check QA-2): the body parts whose box holds the lens skip
        // drawing (shadows kept), so the screen shows out, never the mesh's inside. One owner for every enemy, the boss included (round 2).
        // Never hidden: tells (the walker's tell, the mark), and anything a roster view keeps drawn (the boss's chest core and shield, the
        // Bulwark's shield), and parts too small to wrap a lens. Mesh and skinned renderers only (the block's filter). The runner sets LensAt.
        public static Vector3 LensAt = new Vector3(0f, -1e6f, 0f);
        public static void ResetLens() => LensAt = new Vector3(0f, -1e6f, 0f);
        /// The district's grid while the street lens is on (null in Netsight, the free camera and photo mode): an enemy behind a block is not drawn (EnemyCover).
        public static Hardlight.Gen.VoxelGrid CoverGrid;
        /// The cover rule is on (the dev console's `cover off` shows enemies through cover: a switch to tell a cover-hide from other vanishing, kr0 report 905b9c98).
        public static bool CoverOn = true;
        bool coverHid;
        /// kr0 2026-12-01 (cae739d3, again 2026-12-02 03:23Z: "the elite still disappears"): an Elite or a boss is a threat the pilot must always see, so
        /// the cover rule (an enemy behind a block is not drawn) never hides them; the drones, walkers and the rest still hide.
        public static bool CoverMayHide(bool elite, EnemyKind kind) => !elite && kind != EnemyKind.Boss;
        void HideBehindCover(Enemy e)
        {
            bool hide = CoverGrid != null && CoverMayHide(e.Elite, e.Kind) && EnemyCover.Hidden(CoverGrid, LensAt, e.X, e.CentreY, e.Z, e.R, e.H * 0.5f, e.Ping > 0f);
            if (!hide && !coverHid) return;
            coverHid = hide;
            foreach (var r in rends)
            {
                if (!r || Kept(r)) continue;
                if (hide) { if (!r.forceRenderingOff) r.forceRenderingOff = true; }
                else if (!lensHid && r.forceRenderingOff) r.forceRenderingOff = false;
            }
        }
        public const float LensHidePad = 0.4f, LensHideMinSize = 3f;
        /// kr0 2026-12-01 (cae739d3, "the elite sometimes becomes invisible while fighting it"): a wide body's world box (the Elite's arms and guns,
        /// one skinned mesh) held the close Shoulder lens beside it, so the whole body stopped drawing. Only a lens inside the box's inner share hides a part.
        public const float LensInnerShare = 0.7f;
        bool lensHid;
        public bool LensHidden => lensHid;
        readonly List<Transform> keepDrawn = new List<Transform>(4);
        /// A roster view's tell, shield or core: never hidden round the lens.
        public void KeepDrawn(Transform t) { if (t != null && !keepDrawn.Contains(t)) keepDrawn.Add(t); }
        /// A roster view built a body after Make (the Juggernaut's v5 on a later switch): mark its parts and refresh the flash, lights-out and lens lists.
        public void RenderersChanged() { MarkActorParts(); TrimShadows(); rendsDirty = true; }
        bool Kept(Renderer r)
        {
            var t = r.transform;
            if ((tell != null && t.IsChildOf(tell)) || (tTell != null && t.IsChildOf(tTell)) || (mark != null && t.IsChildOf(mark))) return true;
            foreach (var k in keepDrawn) if (k != null && t.IsChildOf(k)) return true;
            return false;
        }
        void HideAroundLens()
        {
            float reach = primH + primR + 8f;
            bool near = (transform.position - LensAt).sqrMagnitude < reach * reach;
            if (!near && !lensHid) return;
            lensHid = false;
            foreach (var r in rends)
            {
                if (!r) continue;
                var b = r.bounds;
                bool hide = near && r.enabled && r.gameObject.activeInHierarchy && b.size.x + b.size.y + b.size.z > LensHideMinSize;
                if (hide) { b = new Bounds(b.center, b.size * LensInnerShare); b.Expand(LensHidePad); hide = b.Contains(LensAt) && !Kept(r); }   // cae739d3: the box's inner share, not its whole box
                if (r.forceRenderingOff != hide) r.forceRenderingOff = hide;
                if (hide) lensHid = true;
            }
        }

        void ApplyBlock(int q, bool off, bool lensRedBlock = false)
        {
            if (rendsDirty)
            {
                rends.Clear();
                foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer || r is SkinnedMeshRenderer) rends.Add(r);
                rendsDirty = false; appliedKey = int.MinValue;
            }
            int key = q | (off ? 1 << 8 : 0) | (lensRedBlock ? 1 << 9 : 0) | (lookEpoch << 10);
            if (key == appliedKey) return;
            appliedKey = key;
            MaterialPropertyBlock b = null;
            if (q > 0 || off || lensRedBlock)
            {
                b = block ??= new MaterialPropertyBlock();
                b.Clear();
                b.SetFloat("_Flash", q * (0.8f / FlashSteps));
                b.SetColor(FlashColorId, Feel.HlPalette.GovFlash);   // never the shader's default crew pink (ship check QA-3)
                if (lensRedBlock) b.SetColor(SkinLightId, Feel.HlPalette.GovGlow);   // the State lens turns red while the unit commits (StatePalette.LensIsRed); amber is the material's
                if (off) { b.SetColor("_EmissionColor", Color.black); b.SetFloat("_MapSaturation", 0.1f); }
            }
            BlockAppliesForTests++;
            foreach (var r in rends) if (r && r.gameObject.activeInHierarchy) r.SetPropertyBlock(b);
        }

        /// A parked view goes back into play for enemy e: every per-life field starts clean (the pool keys on kind, elite, H and R, so the build is right).
        public void Rebind(Enemy e)
        {
            Id = e.Id; Last = null; Kind = e.Kind; Elite = e.Elite;
            cur = prev = new Vector3(e.X, e.Y, e.Z); curHead = prevHead = e.Head;
            ExtraFlash = 0f; rebootT = 0f; spin = 0f; spinRate = 720f; phase = 0f; shownOff = false; HoldAnchor = null; heldFlash = false; transform.localScale = Vector3.one;
            nextTick = 0f; heldPhase = 0f; heldPos = Vector3.zero; heldRot = Quaternion.identity;
            appliedKey = int.MinValue;                               // the next Render writes the block (or clears it) from scratch
            if (mark != null) mark.gameObject.SetActive(false);
            if (tell != null) tell.gameObject.SetActive(false);
            if (tTell != null) tTell.gameObject.SetActive(false);
            if (crateOnBack != null) crateOnBack.gameObject.SetActive(false);
            if (rosterView is SniperView sv) sv.ResetState();
            eliteView?.Reset();
        }

        bool heldFlash;

        /// GDD-D111: puts this held drone in the boss's hand. hand is the palm in world space (null when the boss has no hand to show: the sim position stands).
        /// Before the grab's first 0.3 s are over it eases from the sim position; after, the view is exactly at the hand. Never allocates.
        public void HoldInHand(Vector3? hand, float age)
        {
            HoldAnchor = hand;
            if (!hand.HasValue || age < 0f) return;
            holdHand = hand.Value;
            transform.position = Feel.ThrowFeel.HeldAt(transform.position, holdHand, age);
            transform.localScale = Vector3.one * Feel.ThrowFeel.HeldScaleAt(age);   // a readable silhouette in a 20 m fist (view only)
        }

        public void Render(float alpha)
        {
            if (Last == null) return;
            var e = Last;
            if (Kind == EnemyKind.Drone && e.HeldBy == 0 && transform.localScale.x != 1f) transform.localScale = Vector3.one;   // released or dropped: its own size again
            transform.position = Vector3.Lerp(prev, cur, alpha);
            transform.rotation = Quaternion.Euler(0, ActorViews.LerpAimDeg(prevHead, curHead, alpha), 0);
            float flash = Mathf.Clamp01(e.Flash / 0.12f);
            if (rebootT > 0f) { rebootT -= Time.deltaTime; flash = Mathf.Max(flash, Mathf.Clamp01(rebootT / 0.3f)); }
            if (Kind == EnemyKind.Drone && e.HeldBy != 0) ExtraFlash = Feel.ThrowFeel.Flicker(Time.time, Id, Feel.FeelSettings.Reduced);   // GDD-D111: a drone in a fist, lamps stuttering
            else if (Kind == EnemyKind.Drone && heldFlash) ExtraFlash = 0f;
            heldFlash = Kind == EnemyKind.Drone && e.HeldBy != 0;
            flash = Mathf.Max(flash, ExtraFlash);
            int flashQ = Mathf.RoundToInt(Mathf.Clamp01(flash) * FlashSteps);
            float t = Time.time + Id;
            float stag = e.Stag > 0 ? 1 : 0;
            if (tripoOn) RenderTripo(e, t, stag);
            else if (Kind == EnemyKind.Drone)
                body.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6f + stag * 25f + (e.KnockT > 0 ? 30 : 0), 0, Mathf.Cos(t * 1.1f) * 6f);
            else
            {
                float speed = new Vector2(e.Vx, e.Vz).magnitude;
                if (e.State == EState.Charge) speed = HlTune.WalkerChargeSpeed;
                phase += speed * Time.deltaTime * 0.9f;
                float sw = Mathf.Sin(phase) * Mathf.Clamp01(speed / 2f) * 28f;
                legL.localRotation = Quaternion.Euler(sw, 0, 0); legR.localRotation = Quaternion.Euler(-sw, 0, 0);
                float lean = e.State == EState.Tell ? -12f : e.State == EState.Charge ? 18f : 0f;
                body.localRotation = Quaternion.Euler(lean - stag * 22f + Mathf.Sin(t * 9f) * stag * 6f, 0, 0);
                tell.gameObject.SetActive(e.State == EState.Tell || e.State == EState.Charge);
            }
            if (shownOff && e.Off <= 0f) rebootT = 0.3f;          // it came back on: one cream flash
            if (Kind == EnemyKind.Drone && e.Off > 0f)
            {
                spinRate = Mathf.MoveTowards(spinRate, 0f, 260f * Time.deltaTime); spin += spinRate * Time.deltaTime;   // spin down, sag nose-first
                transform.rotation = transform.rotation * Quaternion.Euler(Mathf.Min(1f, e.Off) * 16f, spin, 0f);
            }
            else if (Kind == EnemyKind.Drone && e.HeldBy != 0)
            {
                spinRate = Feel.ThrowFeel.HeldSpinRate(spinRate, Time.deltaTime); spin += spinRate * Time.deltaTime;         // rotors wind down in the fist
                transform.rotation = transform.rotation * Quaternion.Euler(Mathf.Sin(Time.time * 9f + Id) * 7f, spin, Mathf.Cos(Time.time * 7f + Id) * 7f);
            }
            else if (Kind == EnemyKind.Drone) { spinRate = 720f; spin = 0f; }
            shownOff = e.Off > 0;   // Blackout (GDD-D74): a shut-off enemy reads as lights out
            int lens = UpdateLens(e);
            ApplyBlock(flashQ, shownOff, LensBlockKind && lens == 2);
            HideAroundLens();
            HideBehindCover(e);
            mark.gameObject.SetActive(e.Marked);
            if (e.Marked) mark.localRotation = Quaternion.Euler(0, Time.time * 120f, 0);
        }
    }
}
