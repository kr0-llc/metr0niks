using System.Collections.Generic;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // GDD-D206 views (plan design/plans/2026-11-25-shootable-hazards.md section 6), the crew hazards in every raid kind. ConvoyHazardTells draws the
    // trigger, the area and the tell for every record (CrewHazardView builds it for an Uplink or a Sabotage, ConvoyView for the Convoy); this half adds:
    //   burst    the area is the disc: an amber ring (red with a closing ring in the tell, lamps at its four points); on the fire a fireball ring that
    //            blooms to the disc's r, a white shock ring thrown past it, shards, sparks and dust, Boom 0.6 with a mortar boom under it, a shake and
    //            a lens punch by distance, 600 ms; two or more kills hold the frame a beat (HazardEnd's V)
    //   live     the footprint goes white-cyan, three arcs crawl across the rects at ArcHz (2 Hz, a new zigzag each step; never over 2.5 Hz), a
    //            crackle on each step while it lives, a fizz on HazardEnd; every live pulse on an enemy (EnemyHit B LiveHitB) flashes cyan at its
    //            feet; on my mech (MechHit B LiveMechB) one hurt flash and zap at the entry, then a cyan edge while it stands there
    //   kills    "xN" over the area from HazardEnd's V for every kind (a drop keeps CRUSHED xN), in the tripper's colour (GF-7)
    //   warning  while my mech stands in a tripped hazard's area during its tell: a red edge, a toast and a sting on this client only (GF-8)
    //   alarm    a trip at a still-quiet Sabotage site tags the trigger "TRIPS SITE n ALARM" (EX-6), so a partner sees the bonus is going
    // Views only (TDD-D16). Pooled per hazard at build; no allocation per frame. Reduced effects: halved bursts, no arc crawl, no pulse.
    public sealed partial class ConvoyHazardTells
    {
        Material arcMat;
        readonly SlagBurn liveBurn = new SlagBurn();
        readonly Vector3[] arcPts = new Vector3[CrewHazardFeel.ArcPoints];

        // ---- what the tests read
        public bool DiscShown(int i) => hazards[i].Disc != null && hazards[i].Disc.Go.activeSelf;
        public bool DiscCountdownShown(int i) => hazards[i].DiscClose != null && hazards[i].DiscClose.Go.activeSelf;
        public bool FireballShown(int i) => hazards[i].Fireball != null && hazards[i].Fireball.Go.activeSelf;
        public bool ShockShown(int i) => hazards[i].Shock != null && hazards[i].Shock.Go.activeSelf;
        public int ArcsShown(int i) { int n = 0; var a = hazards[i].Arc; if (a != null) foreach (var l in a) if (l.gameObject.activeSelf) n++; return n; }
        public float DiamondSize(int i) => hazards[i].Diamond.localScale.x;
        public bool Warning { get; private set; }
        public int Warnings { get; private set; }
        public int LiveFlashes { get; private set; }
        public int LiveEntries { get; private set; }
        public int Crackles { get; private set; }
        public int BurstsFired { get; private set; }
        public int LivesFired { get; private set; }
        public int PropBlasts { get; private set; }
        public string LastKillTag { get; private set; }
        public string LastSiteTag { get; private set; }
        public Color TagColour(string text) { foreach (var t in tags) if (t != null && t.Age >= 0f && t.Text.text == text) return t.Colour; return Color.clear; }
        /// The local pilot when no runner is bound (tests); the runner's LocalIdx otherwise.
        public int Local = 0;
        int LocalIdx => runner != null ? runner.LocalIdx : Local;

        // ---- build

        void MakeDisc(Raid r, HazView v, List<Transform> lamps, Material red)
        {
            var rec = v.Hz.Rec;
            v.DiscR = CrewHazardFeel.DiscR(r, rec);
            v.AreaC = CrewHazardFeel.Centre(rec); v.AreaY = v.AreaC.y;
            v.Disc = GroundShape.Make(v.Root, "burst disc"); v.Disc.Line.widthMultiplier = 0.45f;
            v.Disc.SetRing(v.AreaC + Vector3.up * ConvoyHazardFeel.FootLift, v.DiscR, v.DiscR);
            v.DiscClose = GroundShape.Make(v.Root, "burst countdown"); v.DiscClose.Line.widthMultiplier = 0.35f; v.DiscClose.Go.SetActive(false);
            for (int k = 0; k < 4; k++)
            {
                var d = k == 0 ? Vector3.right : k == 1 ? Vector3.forward : k == 2 ? Vector3.left : Vector3.back;
                lamps.Add(Part(v.Root, "warning lamp", v.AreaC + d * v.DiscR + Vector3.up * 0.6f, new Vector3(0.7f, 1.2f, 0.7f), red));
            }
            v.Fireball = GroundShape.Make(v.Root, "burst fireball"); v.Fireball.Line.widthMultiplier = 1.2f; v.Fireball.Go.SetActive(false);
            v.Shock = GroundShape.Make(v.Root, "burst shock"); v.Shock.Line.widthMultiplier = 0.6f; v.Shock.Go.SetActive(false);
            v.Disc.Go.SetActive(false);
        }

        void MakeCrew(Raid r, HazView v)
        {
            if (v.Hz.Rec.Kind != HazardKind.Live || v.Hz.Rec.Rects.Length == 0) return;
            if (arcMat == null) arcMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "live arcs" };
            v.Arc = new LineRenderer[CrewHazardFeel.Arcs];
            for (int i = 0; i < v.Arc.Length; i++)
            {
                var l = new GameObject("live arc " + i).AddComponent<LineRenderer>(); l.transform.SetParent(v.Root, false);
                l.sharedMaterial = arcMat; l.useWorldSpace = true; l.positionCount = CrewHazardFeel.ArcPoints; l.widthMultiplier = 0.28f;
                l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false; l.startColor = CrewHazardFeel.LiveWhite; l.endColor = CrewHazardFeel.LiveCyan;
                l.gameObject.SetActive(false); v.Arc[i] = l;
            }
        }

        void DestroyCrew(HazView v)
        {
            foreach (var g in new[] { v.Disc, v.DiscClose, v.Fireball, v.Shock }) if (g != null) g.Destroy();
        }

        // ---- events

        void TrippedCrew(in HlEvent e, Raid r)
        {
            var v = Find(e.A); if (v == null || r == null) return;
            var text = CrewHazardFeel.SiteText(CrewHazardFeel.SiteFor(r, v.Hz.Rec));
            if (text == null) return;
            LastSiteTag = text;
            ShowTag(text, v.Centre + Vector3.up * (v.Hz.Rec.TH * 0.5f + 4.5f), ConvoyLook.Red);
        }

        void FireBurst(HazView v, bool reduced)
        {
            BurstsFired++;
            v.BurstT = 0f;
            if (v.Fireball != null) v.Fireball.Go.SetActive(true);
            if (v.Shock != null) v.Shock.Go.SetActive(true);
            if (feel == null) return;
            var c = v.AreaC + Vector3.up * 1.5f;
            feel.Bursts.Floor(v.AreaY - 1f);
            feel.Bursts.Emit(Burst.Shards, c, HazardFeel.Count(28, reduced), Vector3.up, 3.5f);
            feel.Bursts.Emit(Burst.Sparks, c, HazardFeel.Count(30, reduced), Vector3.up, 2.5f, HazardFeel.Slag);
            feel.Bursts.Emit(Burst.DustRing, v.AreaC, HazardFeel.Count(18, reduced), Vector3.zero, v.DiscR * 0.5f);
            feel.Bursts.Emit(Burst.Dust, c + Vector3.up * 2f, HazardFeel.Count(10, reduced), Vector3.up * 0.6f, 3f);
            float m = Metres(v.AreaC);
            feel.CameraFx.Shake.Add(CrewHazardFeel.BurstShake(m));
            feel.CameraFx.Punch(CrewHazardFeel.BurstPunch(m));
        }

        // kr0 2026-12-07 (bb87ab33): the prop's charge goes up on the fire: a white flash at the screen's edge by distance, debris chunks in the
        // charge's orange and sparks from the trigger, a lens punch for a drop or a live floor (a burst's own is FireBurst's). Reduced: halved counts,
        // the flash through FeelSettings.
        void FireProp(HazView v, bool reduced)
        {
            if (v.Prop == null) return;
            PropBlasts++;
            if (feel == null) return;
            float m = Metres(v.Centre);
            feel.Bursts.Emit(Burst.Shards, v.Centre, HazardFeel.Count(CrewHazardFeel.PropChunks, reduced), Vector3.up, 2.6f, ConvoyHazardPropFeel.Shell());
            feel.Bursts.Emit(Burst.Sparks, v.Centre, HazardFeel.Count(18, reduced), Vector3.up, 2f, HazardFeel.SlagHot);
            float flash = CrewHazardFeel.PropFlash(m); if (flash > 0f) feel.Hud.Tint(Color.white, flash);
            if (v.Hz.Rec.Kind != HazardKind.Burst) feel.CameraFx.Punch(CrewHazardFeel.PropPunch(m));
        }

        void FireLive(HazView v)
        {
            LivesFired++;
            v.LiveT = 0f; v.ArcShown = -1;
        }

        void EndLive(HazView v)
        {
            v.LiveT = -1f; v.ArcShown = -1;
            if (v.Arc != null) foreach (var l in v.Arc) if (l.gameObject.activeSelf) l.gameObject.SetActive(false);
            if (feel != null) feel.Audio.Play(Sfx.PodLost, 0.6f * Mathf.Lerp(0.35f, 1f, FeelCues.Falloff(Metres(v.AreaC))), 0.8f, v.AreaC);   // the fizz
        }

        void LiveFeet(in HlEvent e, Raid r, bool reduced)
        {
            LiveFlashes++;
            if (feel == null || r == null) return;
            float y = e.Y - 1.5f;
            foreach (var en in r.Enemies) if (en.Id == e.A) { y = en.Y; break; }
            feel.Bursts.Emit(Burst.Sparks, new Vector3(e.X, y + 0.3f, e.Z), HazardFeel.Count(4, reduced), Vector3.up, 0.8f, CrewHazardFeel.LiveCyan);
        }

        void LiveMine(in HlEvent e)
        {
            if (e.A != LocalIdx) return;   // my mech only: a partner's pulse is theirs
            bool entry = liveBurn.Note(Time.unscaledTime);
            if (entry) LiveEntries++;
            if (feel == null) return;
            if (entry) { feel.Hud.Hurt(0.35f); feel.Audio.Play(Sfx.BlackoutZap, 0.6f, 1.3f, null); }
            feel.Hud.Tint(CrewHazardFeel.LiveCyan, 0.25f);
        }

        // ---- per frame

        void TickDisc(HazView v, float dt, Raid r, float metres, HazardState s, float tellLeft, bool liveFloor, bool reduced)
        {
            if (v.Disc != null)
            {
                bool foot = ConvoyHazardFeel.ZoneShown(s, v.Hz.Rec.Kind, v.CoolT >= 0f && v.CoolT < ConvoyHazardFeel.CoolLife);   // kr0 2026-12-07: the tell only
                if (v.Disc.Go.activeSelf != foot) v.Disc.Go.SetActive(foot);
                if (foot)
                {
                    Color line, fill;
                    if (s == HazardState.Armed) { line = ConvoyLook.Sodium; line.a = ConvoyHazardFeel.LineAlpha * (reduced ? 1f : 0.75f + 0.25f * Mathf.Sin(clock * ConvoyHazardFeel.ArmedHz * 2f * Mathf.PI)); fill = ConvoyLook.Sodium; fill.a = ConvoyHazardFeel.FootAlpha; }
                    else if (s == HazardState.Tell) { line = ConvoyLook.Red; fill = ConvoyLook.Red; fill.a = Mathf.Lerp(ConvoyHazardFeel.TellFill, ConvoyHazardFeel.FootAlpha, tellLeft); }
                    else { float k = 1f - Mathf.Clamp01(v.CoolT / ConvoyHazardFeel.CoolLife); line = HazardFeel.SlagCool; line.a = 0.8f * k; fill = HazardFeel.InkDark; fill.a = 0.35f * k; }
                    v.Disc.Colour(line, fill);
                }
                bool closing = s == HazardState.Tell;
                if (v.DiscClose.Go.activeSelf != closing) v.DiscClose.Go.SetActive(closing);
                if (closing) { v.DiscClose.SetRing(v.AreaC + Vector3.up * (ConvoyHazardFeel.FootLift + 0.04f), v.DiscR * Mathf.Max(0.04f, tellLeft), 0f); v.DiscClose.Colour(ConvoyLook.Red, Color.clear); }
            }
            if (v.BurstT >= 0f)
            {
                v.BurstT += dt; float t = v.BurstT;
                var c = v.AreaC + Vector3.up * CrewHazardFeel.BurstLift;
                if (t < CrewHazardFeel.BurstLife)
                {
                    float k = 1f - t / CrewHazardFeel.BurstLife, fr = Mathf.Max(0.3f, CrewHazardFeel.FireballR(t, v.DiscR));
                    v.Fireball.SetRing(c, fr, fr * 0.92f);
                    var hot = Color.Lerp(HazardFeel.Slag, HazardFeel.SlagHot, k); hot.a = k; var core = HazardFeel.Slag; core.a = 0.55f * k;
                    v.Fireball.Colour(hot, core);
                }
                else if (v.Fireball.Go.activeSelf) v.Fireball.Go.SetActive(false);
                if (t < CrewHazardFeel.ShockLife)
                {
                    float k = t / CrewHazardFeel.ShockLife;
                    v.Shock.SetRing(c + Vector3.up * 0.05f, Mathf.Max(0.3f, v.DiscR * CrewHazardFeel.ShockGrow * Mathf.Sqrt(k)), 0f);
                    var w = Color.white; w.a = 1f - k; v.Shock.Colour(w, Color.clear);
                }
                else if (v.Shock.Go.activeSelf) v.Shock.Go.SetActive(false);
                if (t >= Mathf.Max(CrewHazardFeel.BurstLife, CrewHazardFeel.ShockLife)) v.BurstT = -1f;
            }
            if (v.Arc != null)
            {
                bool on = liveFloor;
                if (!on) { if (v.ArcShown >= 0) { v.ArcShown = -1; foreach (var l in v.Arc) l.gameObject.SetActive(false); } return; }
                if (v.LiveT < 0f) v.LiveT = 0f;   // a view bound mid-burn (no HazardFire seen)
                v.LiveT += dt;
                int step = CrewHazardFeel.ArcStep(v.LiveT, reduced);
                if (step == v.ArcShown) return;
                v.ArcShown = step;
                for (int i = 0; i < v.Arc.Length; i++) { LayArc(v, i, step); if (!v.Arc[i].gameObject.activeSelf) v.Arc[i].gameObject.SetActive(true); }
                Crackles++;
                if (feel != null) feel.Audio.Play(Sfx.BlackoutZap, CrewHazardFeel.CrackleVol * Mathf.Lerp(0.35f, 1f, FeelCues.Falloff(metres)), 1.6f + 0.1f * (step % 3), v.AreaC);
            }
        }

        // One zigzag across a rect: a hash of the hazard, the step and the arc picks the rect, the two edges it runs between and the jags (views only).
        void LayArc(HazView v, int i, int step)
        {
            var rects = v.Hz.Rec.Rects;
            uint h = (uint)(v.Hz.Rec.Id * 73856093) ^ (uint)(step * 19349663) ^ (uint)(i * 83492791);
            var a = rects[(int)(Next(ref h) % (uint)rects.Length)];
            bool alongX = (Next(ref h) & 1u) == 0u;
            float w = a.X1 - a.X0, d = a.Z1 - a.Z0, y = a.Y + 0.25f;
            int n = arcPts.Length;
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)(n - 1), j = (Next(ref h) % 1000u) / 1000f;
                arcPts[k] = alongX ? new Vector3(a.X0 + w * t, y + 0.4f * j, a.Z0 + d * (0.15f + 0.7f * j)) : new Vector3(a.X0 + w * (0.15f + 0.7f * j), y + 0.4f * j, a.Z0 + d * t);
            }
            v.Arc[i].SetPositions(arcPts);
        }

        static uint Next(ref uint h) { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return h; }

        // GF-8: my mech in a tripped hazard's area during its tell. One sting, toast and red edge per trip; the latch clears when the tell ends.
        void TickWarn(Raid r, Mech lm)
        {
            bool any = false;
            foreach (var v in hazards)
            {
                bool tell = v.Hz.State == HazardState.Tell;
                if (!tell) { v.Warned = false; continue; }
                bool inside = lm != null && !lm.Dead && CrewHazardFeel.MechIn(r, v.Hz.Rec, lm.X, lm.Y, lm.Z);
                if (!inside) continue;
                any = true;
                if (v.Warned) continue;
                v.Warned = true; Warnings++;
                if (feel != null)
                {
                    feel.Audio.Play(Sfx.PodWarn, 0.8f, 1.2f, null);
                    feel.Hud.Toast(CrewHazardFeel.WarnText);
                    feel.Hud.Tint(CrewHazardFeel.WarnRed, CrewHazardFeel.WarnTint);
                }
            }
            Warning = any;
            if (any && feel != null) feel.Hud.Tint(CrewHazardFeel.WarnRed, CrewHazardFeel.WarnTint * 0.5f);   // held while I stand in it (a fade, never a blink)
        }
    }
}
