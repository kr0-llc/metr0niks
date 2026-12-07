using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Juggernaut V5's arm shield (kr0 report a418c332, "put the shield on the bosses arm"; kr0 2026-12-06 "make it look good"): a riot tower
    // shield built in code from InkKit boxes, ours until the modeler delivers plates. View only: it reads the sim's Enemy (State, T, Guard,
    // Ricochet) and never writes a rule; GDD "Shield block" (0.5 s tell, 3 s hold, every second block a ricochet block whose plates glow red).
    //
    // Folded (every clip but the block): a graphite rail on top of the guard forearm with the five staves stacked flat on it, short (telescoped),
    // like a vambrace. Deploy over the tell (Deploy 0 to 1, a pure function of the sim's tell timer): the stack swings forward over the claw on two
    // struts and stands up into the boss's front, the centre stave telescopes to full height, then the inner pair and the outer pair slide out
    // sideways one after another (left a beat before right) with an overshoot, and the whole wall snaps (a small scale kick and a flash of the
    // State red edge trim) as the hold starts. Hold: a curved wall about 8.4 m wide and 7.2 m tall in front of the claw, at chest and head height.
    // Drop (or a break): everything folds back into the rail in FoldTime, outer staves first, so the chest lens reads right after.
    //
    // Everything hangs from JuggernautV5View.ShieldMount (a child of the guard forearm's part bone, metres, fitted in the Block clip's guard pose
    // with +Z the boss's front and +Y up), so it rides the forearm through every clip.
    public sealed class JuggernautV5Shield
    {
        public const int Staves = 5;
        // Tuning (statics, live by eval). Sizes in metres for the 16.25 m boss.
        public static float StaveW = 2.3f, StaveH = 8.4f, StaveT = 0.5f, Pitch = 1.85f, CurveYaw = 9f, CurveBack = 0.22f, Tilt = 6f;
        public static float FoldedH = 0.5f;           // a stave's height share while stacked on the rail (telescoped)
        public static float RailOut = 1.45f;          // the rail out from the forearm's axis on its outer side (the forearm's armour reaches about 1.2 m that way)
        public static float ClawReach = 3.4f;         // the claw's front past the palm joint at the guard: the wall stands this far ahead of the palm, plus Clear
        public static float Clear = 0.6f;
        public static float Inward = 0.95f;           // the wall's centre from the forearm (0) toward the chest's middle (1)
        public static float Angle = 28f;              // the wall turned this many degrees about up: the claw's side forward, the far side back toward the chest (a shield held across the body)
        public static float PullBack = 1.6f;          // metres the turned wall comes back toward the body (the claw's side moved forward by about this much)
        public static float Drop = -1.2f;             // the wall's centre below the forearm's axis (negative: above; the guard forearm rides at about 9 m, the wall's middle at 12 to 13 m)
        public static float FoldTime = 0.2f;          // seconds to fold back after the block drops or breaks
        public static float SnapKick = 0.06f;         // the wall's scale kick as the last stave locks
        public static float Level = 0.8f;             // how much the open wall keeps the boss's own facing against the forearm's roll and pitch through the Block clip (0 rides the forearm rigidly)
        public static float SwingEnd = 0.38f;         // Deploy share for the swing up (the centre stave is the carriage)

        public Transform Root { get; private set; }   // the shield's own root under the mount (KeepDrawn by BossView)
        public Transform Carriage { get; private set; }
        public Transform Rail { get; private set; }
        readonly Transform[] staves = new Transform[Staves];
        readonly Vector3[] staveOpen = new Vector3[Staves]; readonly Quaternion[] staveOpenRot = new Quaternion[Staves];
        readonly GameObject[] facePlain = new GameObject[Staves], faceHot = new GameObject[Staves], edges = new GameObject[Staves];
        readonly Transform[] struts = new Transform[2]; readonly Vector3[] strutAnchor = new Vector3[2];
        Material edgeMat, hotMat; Transform holder; float side = 1f;
        Vector3 foldPos, openPos, railPos; Quaternion foldRot, openRot; Vector3 liftDir;
        float shown; bool rising, ricochet; int shownGlowState = -1;

        public float Deploy => shown;                  // 0 folded, 1 open (what is drawn)
        public bool RicochetShown => ricochet && shown > 0.01f;
        public Transform Stave(int i) => staves[i];
        public float Snap { get; private set; }
        public float EdgeGlowNow { get; private set; }
        public float FaceGlowNow { get; private set; }

        /// The deploy the sim's state asks for (pure; tests call it): the tell's share as it runs, 1 through the hold, 0 otherwise (the view folds back over FoldTime).
        public static float DeployTarget(Enemy e)
        {
            if (e == null || e.State != EState.Block || e.Off > 0f || e.Stag > 0f) return 0f;
            return e.Guard ? 1f : Mathf.Clamp01(1f - e.T / HlRoster.BlockTell);
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static float Back(float x) { x = Mathf.Clamp01(x); const float c1 = 1.5f, c3 = c1 + 1f; float t = x - 1f; return 1f + c3 * t * t * t + c1 * t * t; }   // ease out with an overshoot (peak about 1.1)
        /// The beat a side stave starts on: the inner pair after the swing, the outer pair after them, the left one of each pair a little ahead.
        public static float StaveStart(int i) { int s = i - Staves / 2, k = Mathf.Abs(s); return k == 0 ? 0f : 0.24f + 0.16f * (k - 1) + (s > 0 ? 0.04f : 0f); }
        public const float StaveRun = 0.30f;

        /// edge and hot: the shield's own glow materials (the caller tracks and frees them): the State red trim and the ricochet face.
        public static JuggernautV5Shield Build(JuggernautV5View v, Material armour, Material inset, Material graphite, Material hazard, Material black, Material piston, Material edge, Material hot)
        {
            if (v == null || v.ShieldMount == null || v.ShieldArm == null) return null;
            var s = new JuggernautV5Shield();
            s.Root = new GameObject("v5 arm shield").transform; s.Root.SetParent(v.ShieldMount, false);
            s.edgeMat = edge; s.hotMat = hot; s.holder = v.Root;
            s.Fit(v);
            s.BuildRail(graphite, black, hazard);
            s.Carriage = PInk.Pivot(s.Root, "carriage", s.foldPos);
            for (int i = 0; i < Staves; i++) s.BuildStave(i, armour, inset, graphite, hazard, black);
            // the mount block where the struts leave the rail, and a grip bar across the wall's back on the claw's side (the claw reads as holding it)
            for (int k = 0; k < 2; k++) PInk.Box(s.Root, s.strutAnchor[k], new Vector3(1.6f, 1.6f, 1.6f), graphite, Quaternion.LookRotation(s.liftDir).eulerAngles);
            PInk.Box(s.Carriage, new Vector3(-Pitch * 1.2f * s.side, -0.6f, -StaveT * 0.5f - 0.35f), new Vector3(Pitch * 1.6f, 0.45f, 0.45f), graphite);
            // the hub on the centre stave's back, where the struts meet it
            PInk.Cyl(s.Carriage, new Vector3(0f, 0f, -StaveT * 0.5f - 0.35f), 1.6f, 0.7f, graphite, new Vector3(90f, 0f, 0f));
            for (int k = 0; k < 2; k++)
            {
                var st = new GameObject("strut " + k).transform; st.SetParent(s.Root, false);
                float th = k == 0 ? 1.3f : 1.05f;
                PInk.Box(st, new Vector3(0f, 0f, -0.2f), new Vector3(th, th, 0.6f), graphite);                 // the cylinder (the rail's half)
                PInk.Box(st, new Vector3(0f, 0f, 0.3f), new Vector3(th * 0.55f, th * 0.55f, 0.4f), piston);      // the piston rod (the shield's half)
                PInk.Box(st, new Vector3(0f, 0f, 0.1f), new Vector3(th * 1.12f, th * 1.12f, 0.06f), hazard);     // a yellow collar where it slides out
                s.struts[k] = st;
            }
            s.Apply(0f, 0f);
            return s;
        }

        // The guard pose's numbers (JuggernautV5View measured them in the mount's frame): where the rail sits, where the wall stands.
        void Fit(JuggernautV5View v)
        {
            Vector3 elbow = v.GuardElbow, hand = v.GuardHand, chest = v.GuardChest;
            var axis = (hand - elbow).sqrMagnitude > 1e-6f ? (hand - elbow).normalized : Vector3.forward;
            side = chest.x >= 0f ? 1f : -1f;   // the chest's side of the forearm in the mount's frame (+X for the left arm)
            // the forearm's outer side as the boss stands (Build runs in the Idle pose, where the arm hangs at its side): away from the body's middle line,
            // across the forearm. The guard pose turns the forearm a long way, so its outside there is the inside here.
            var m = v.ShieldMount; var mid0 = m.position; var line = v.Root.position + Vector3.Project(mid0 - v.Root.position, v.Root.up);
            var o = m.InverseTransformDirection(mid0 - line); if (o.sqrMagnitude < 1e-6f) o = Vector3.right * -side;
            var outDir = o - axis * Vector3.Dot(o, axis); outDir = outDir.sqrMagnitude > 1e-4f ? outDir.normalized : (Vector3.right * -side);
            liftDir = outDir;
            // folded: a vambrace on the forearm's outer side, the staves' faces outward, their tops toward the elbow, telescoped to FoldedH of their height
            railPos = outDir * RailOut + axis * 0.6f;
            foldPos = railPos + outDir * 0.8f;   // on the rail, the stack's back staves just clear of it
            foldRot = Quaternion.LookRotation(outDir, -axis);
            // open: the wall's middle in front of the chest's middle, at chest and head height, ahead of the claw, turned across the body
            var mid = Vector3.Lerp(Vector3.zero, new Vector3(chest.x, 0f, 0f), Inward);
            openPos = new Vector3(mid.x, -Drop, hand.z + ClawReach + Clear + StaveT * 0.5f + CurveBack * 4f - PullBack);
            openRot = Quaternion.Euler(-Tilt, Angle * side, 0f);
            for (int i = 0; i < Staves; i++)
            {
                int k = i - Staves / 2;
                staveOpen[i] = new Vector3(k * Pitch, 0f, -Mathf.Abs(k) * 0.12f - CurveBack * k * k);   // the outer staves behind the inner ones (they slid out from behind) and curved back
                staveOpenRot[i] = Quaternion.Euler(0f, -k * CurveYaw, 0f);
            }
            // the struts: from the rail, one toward the wrist, one toward the elbow
            strutAnchor[0] = outDir * RailOut + axis * 1.6f;
            strutAnchor[1] = outDir * RailOut - axis * 0.6f;
        }

        void BuildRail(Material graphite, Material black, Material hazard)
        {
            Rail = new GameObject("rail").transform; Rail.SetParent(Root, false);
            Rail.localPosition = railPos; Rail.localRotation = foldRot;   // its Y along the forearm (toward the elbow), its Z out off the forearm
            PInk.Box(Rail, Vector3.zero, new Vector3(1.5f, StaveH * FoldedH + 0.7f, 0.5f), graphite);
            foreach (var x in new[] { -1, 1 }) PInk.Box(Rail, new Vector3(x * 0.82f, 0f, 0.14f), new Vector3(0.2f, StaveH * FoldedH + 0.4f, 0.55f), black);   // the channel's lips
            // yellow and black hazard bands across both ends of the rail, so the stowed shield reads on the forearm
            foreach (var y in new[] { -1, 1 })
            {
                float yy = y * (StaveH * FoldedH * 0.5f + 0.05f);
                PInk.Box(Rail, new Vector3(0f, yy, 0.05f), new Vector3(1.62f, 0.55f, 0.6f), hazard);
                PInk.Box(Rail, new Vector3(0f, yy, 0.12f), new Vector3(0.22f, 0.62f, 0.58f), black, new Vector3(0f, 0f, 40f));
            }
            // two State red pips on the rail's wrist end (lit with the edge trim)
            foreach (var x in new[] { -1, 1 }) PInk.Box(Rail, new Vector3(x * 0.38f, -(StaveH * FoldedH) * 0.5f - 0.2f, 0.26f), new Vector3(0.32f, 0.32f, 0.2f), edgeMat);
        }

        void BuildStave(int i, Material armour, Material inset, Material graphite, Material hazard, Material black)
        {
            int k = i - Staves / 2;
            var pv = new GameObject("stave " + i).transform; pv.SetParent(Carriage, false);
            staves[i] = pv;
            float w = StaveW, h = StaveH, t = StaveT, f = t * 0.5f;
            PInk.Box(pv, Vector3.zero, new Vector3(w, h, t), armour);                                                   // the plate
            PInk.Box(pv, new Vector3(0f, h * 0.5f - 0.18f, 0.06f), new Vector3(w * 1.04f, 0.42f, t * 1.2f), graphite);     // the top cap
            PInk.Box(pv, new Vector3(0f, -h * 0.5f + 0.18f, 0.06f), new Vector3(w * 1.04f, 0.42f, t * 1.2f), graphite);    // the foot cap
            foreach (var x in new[] { -1, 1 }) PInk.Box(pv, new Vector3(x * (w * 0.5f - 0.1f), 0f, 0.04f), new Vector3(0.3f, h * 0.96f, t * 1.15f), graphite);   // the graphite side frames: the slab's edge and thickness read from the side
            // the face panel: a recessed graphite inset on a plain block, the ricochet glow on a ricochet block (critic 2026-12-07: tell them apart at 40 m)
            var panelPos = new Vector3(0f, 0.55f, f + 0.04f); var panelSize = new Vector3(w * 0.62f, h * 0.5f, 0.1f);
            facePlain[i] = PInk.Box(pv, panelPos, panelSize, inset);
            faceHot[i] = PInk.Box(pv, panelPos, panelSize, hotMat); faceHot[i].SetActive(false);
            // a riot slot near the top of the centre stave, a rivet line on the others
            if (k == 0) PInk.Box(pv, new Vector3(0f, h * 0.5f - 1.0f, f + 0.06f), new Vector3(w * 0.55f, 0.22f, 0.1f), black);
            else for (int r = -1; r <= 1; r += 2) PInk.Box(pv, new Vector3(r * w * 0.36f, h * 0.5f - 0.75f, f + 0.04f), new Vector3(0.18f, 0.18f, 0.1f), graphite);
            // the hazard band near the foot: yellow with two black diagonal bars (the model's yellow and black bands)
            float by = -h * 0.5f + 1.05f;
            PInk.Box(pv, new Vector3(0f, by, f + 0.03f), new Vector3(w * 0.98f, 0.72f, 0.08f), hazard);
            for (int b = -1; b <= 1; b += 2) PInk.Box(pv, new Vector3(b * w * 0.22f, by, f + 0.08f), new Vector3(0.26f, 0.74f, 0.06f), black, new Vector3(0f, 0f, 40f));
            // the State red edge: along the top, and down the free side of each outer stave
            var e = new GameObject("edge").transform; e.SetParent(pv, false); edges[i] = e.gameObject;
            PInk.Box(e, new Vector3(0f, h * 0.5f + 0.05f, f + 0.1f), new Vector3(w * 0.92f, 0.16f, 0.16f), edgeMat);
            if (k != 0) PInk.Box(e, new Vector3(Mathf.Sign(k) * (w * 0.5f + 0.02f), 0f, f + 0.1f), new Vector3(0.16f, h * 0.9f, 0.16f), edgeMat);
            e.gameObject.SetActive(false);
        }

        /// One frame: the deploy target from the sim (rises at once with the tell, folds over FoldTime), then the pose. ricochetPulse 0..1 (BossView's pose, a bolt just left).
        public void Animate(Enemy e, float dt, float ricochetPulse)
        {
            float target = DeployTarget(e);
            rising = target > shown + 1e-4f || (target >= 1f && shown >= 1f && rising);
            if (target >= shown) shown = target;
            else { rising = false; shown = Mathf.MoveTowards(shown, target, dt / Mathf.Max(1e-3f, FoldTime)); }
            ricochet = e != null && e.Ricochet && e.State == EState.Block;
            Apply(shown, ricochetPulse);
        }

        void Apply(float d, float pulse)
        {
            bool on = d > 0.001f;
            // the swing: the stack slides forward over the claw and stands up into the wall (an arc lifting it clear of the claw)
            float sw = Smooth(d / SwingEnd), swR = rising ? Back(d / SwingEnd) : sw;
            Carriage.localPosition = Vector3.Lerp(foldPos, openPos, sw) + (Vector3.up + liftDir).normalized * Mathf.Sin(Mathf.PI * sw) * 1.6f;   // an arc up and out, clear of the claw
            Carriage.localRotation = Quaternion.SlerpUnclamped(foldRot, openRot, swR);
            // the open wall faces the way the boss faces: the mount was fitted with the holder's rotation, so the holder's rotation times openRot is the wall as fitted
            if (holder != null && Level > 0f && sw > 0f) Carriage.rotation = Quaternion.Slerp(Carriage.rotation, holder.rotation * openRot, Level * sw);
            // the snap as the outer pair locks (deploying only)
            float snapAt = StaveStart(Staves - 1) + StaveRun * 0.8f;
            Snap = rising && d > snapAt ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((d - snapAt) / (1f - snapAt))) : 0f;
            Carriage.localScale = Vector3.one * (1f + SnapKick * Snap);
            for (int i = 0; i < Staves; i++)
            {
                int k = i - Staves / 2;
                float tStave = k == 0 ? Smooth((d - 0.15f) / 0.3f) : (d - StaveStart(i)) / StaveRun;
                float fan = k == 0 ? tStave : rising ? Back(tStave) : Smooth(tStave);
                var pv = staves[i];
                var stackPos = new Vector3(0f, 0f, -0.12f * Mathf.Abs(k) - 0.02f * k);   // stacked behind the centre one
                pv.localPosition = Vector3.LerpUnclamped(stackPos, staveOpen[i], fan);
                pv.localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, staveOpenRot[i], fan);
                float hs = Mathf.Lerp(FoldedH, 1f, k == 0 ? tStave : Smooth(tStave));
                pv.localScale = new Vector3(1f, hs, 1f);
                bool edge = on && (k == 0 ? tStave : Mathf.Clamp01(tStave)) > 0.6f;
                if (edges[i].activeSelf != edge) edges[i].SetActive(edge);
            }
            // the struts: from the forearm's top to the hub's back corners, hidden while the stack lies on the rail
            for (int k = 0; k < 2; k++)
            {
                var a = strutAnchor[k]; var b = Root.InverseTransformPoint(Carriage.TransformPoint(new Vector3(k == 0 ? 0f : 0f, k == 0 ? 1.4f : -1.6f, -StaveT * 0.5f - 0.3f)));
                var dv = b - a; float len = dv.magnitude;
                bool show = on && len > 1.2f && d > 0.05f;
                if (struts[k].gameObject.activeSelf != show) struts[k].gameObject.SetActive(show);
                if (!show) continue;
                struts[k].localPosition = (a + b) * 0.5f;
                struts[k].localRotation = Quaternion.LookRotation(dv / len, Vector3.up);
                struts[k].localScale = new Vector3(1f, 1f, len);
            }
            // glows: the edge trim flashes on the snap; the ricochet face glows State red through the block and pulses on a bolt (Reduced: steady)
            bool reduced = Feel.FeelSettings.Reduced;
            EdgeGlowNow = BossView.EdgeGlow * (1f + (reduced ? 0f : 1.4f * Snap));
            FaceGlowNow = ricochet ? Mathf.Lerp(BossView.V5RicochetFace, BossView.V5RicochetFacePulse, reduced ? 0f : pulse) : 0f;
            edgeMat.SetColor(EmissionId, BossView.GlowRed * EdgeGlowNow);
            hotMat.SetColor(EmissionId, BossView.GlowRed * Mathf.Max(FaceGlowNow, BossView.V5RicochetFace));
            int gs = ricochet ? 1 : 0;
            if (gs != shownGlowState) { shownGlowState = gs; for (int i = 0; i < Staves; i++) { facePlain[i].SetActive(!ricochet); faceHot[i].SetActive(ricochet); } }
        }
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        /// The open wall's world box (the chase lens keeps out of it, tests measure it).
        public Bounds WorldBounds()
        {
            var b = new Bounds(Carriage.position, Vector3.zero);
            foreach (var r in Carriage.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
