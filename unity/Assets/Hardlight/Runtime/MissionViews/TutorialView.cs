using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    /// <summary>First Light's training views (GDD-D213, S6, plain): the words, colours and sizes the EditMode tests and the juicer read.</summary>
    public static class TutorialLook
    {
        public static readonly Color Mark = PInk.Cyan, Target = HlPalette.GovGlow, Box = PInk.Cyan, BoxOurs = PInk.Pink;
        public const float Lift = 0.15f, LineWidth = 0.5f, MarkerLift = 3f, ArrowMargin = 120f;
        public const float BoxW = 1.4f, BoxH = 1.6f, MastH = 6f, MastW = 0.35f;   // the junction box: a cabinet on a short mast (the relay's look, plain)

        /// <summary>The marker's text for the beat now: just the metres, no label word over an object (kr0 2026-12-02, desk 935bdb64: the usual
        /// markers; the card at the top names the objective). Null: no marker.</summary>
        public static string Text(TutStep s, int metres) => s == TutStep.Off || s == TutStep.Done ? null : metres >= 0 ? metres + " M" : "";

        /// <summary>P2: the beat lines that wait for their beat to be ready (TutorialView.TickPending): HEAVY's for the walker's landing, HOLD E's
        /// for ObjectiveStrip.BoxDelay.</summary>
        public static bool Holds(CommsBeat b) => b == CommsBeat.TutHeavy || b == CommsBeat.TutBox;

        /// <summary>The Krew line a beat event asks for: the beat's line at its start only (no help lines, nothing at the ease).</summary>
        public static CommsBeat Line(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.TutBeat:
                {
                    if (e.B >= 3) return CommsBeat.None;
                    bool help = e.B == 2;
                    if (help) return CommsBeat.None;   // kr0 2026-12-02 (7dede434, d33b4700): the 30 s help line repeated the card; the small icon hint is the nudge
                    switch ((TutStep)e.A)
                    {
                        case TutStep.Move: return help ? CommsBeat.TutMoveHelp : CommsBeat.TutMove;
                        case TutStep.JetDash: return help ? CommsBeat.TutJetDashHelp : CommsBeat.TutJetDash;
                        case TutStep.Shoot: return help ? CommsBeat.TutShootHelp : CommsBeat.TutShoot;
                        case TutStep.Heavy: return help ? CommsBeat.TutHeavyHelp : CommsBeat.TutHeavy;
                        case TutStep.Box: return help ? CommsBeat.TutBoxHelp : CommsBeat.TutBox;
                    }
                    return CommsBeat.None;
                }
                case HlEv.TutTick: return e.A == (int)TutStep.Heavy && e.B == 0 ? CommsBeat.TutHeavyMiss : CommsBeat.None;
                case HlEv.TutDone: return e.A == 0 ? CommsBeat.TutDone : CommsBeat.None;
                default: return CommsBeat.None;
            }
        }
    }

    // GDD-D213 (S6): First Light's beats in the world, plain. A ring on the move mark (MOVE), the heavy's reach ring under the walker (HEAVY), the
    // Krew junction box (a cabinet on a mast, its lamp cyan, Krew pink once spliced) with its reach ring while it is the beat, and one marker with
    // the beat's word and metres over the target (an edge arrow when off screen). Dz33's line for each beat (Ui.Comms). Views only (TDD-D16): it
    // reads the Raid and its events and writes nothing back. Polish (the juicer): the lamps on the street turning pink, the box's hold ring, the
    // Miss count, the beat's punch.
    public sealed class TutorialView : MonoBehaviour
    {
        HlRunner runner;
        Raid bound;
        Transform world;
        GroundShape ring;
        GameObject box; Renderer lamp; Material boxMat, lampMat;
        Canvas canvas; RectTransform marker; Image arrow; Text label; int metres = -2; TutStep labelFor;

        public static bool Active(Raid r) => r != null && r.TutOn;
        /// <summary>The marker's text now (tests), null when hidden.</summary>
        public string MarkerShown => marker != null && marker.gameObject.activeSelf ? label.text : null;
        public bool BoxShown => box != null && box.activeSelf;
        public bool RingShown => ring != null && ring.Go.activeSelf;
        public Color LampColour => lampMat != null ? lampMat.color : Color.clear;

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r;
            if (runner != null) runner.SimEvent += OnRunnerEvent;
        }

        void OnRunnerEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        void OnDestroy()
        {
            if (runner != null) runner.SimEvent -= OnRunnerEvent;
            Clear();
        }

        void Update() { if (runner != null) Tick(runner.Raid); }

        public void Bind(Raid raid)
        {
            Clear(); bound = raid;
            if (!Active(raid)) return;
            world = new GameObject("first light training").transform; world.SetParent(transform, false);
            ring = GroundShape.Make(world, "training ring"); ring.Line.widthMultiplier = TutorialLook.LineWidth;
            box = new GameObject("junction box"); box.transform.SetParent(world, false);
            box.transform.position = new Vector3(raid.TutBoxX, raid.TutBoxY, raid.TutBoxZ);
            boxMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "junction box", color = new Color(0.2f, 0.22f, 0.26f, 1f) };
            lampMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "junction lamp", color = TutorialLook.Box };
            Part(box.transform, PrimitiveType.Cube, new Vector3(0f, TutorialLook.MastH * 0.5f, 0f), new Vector3(TutorialLook.MastW, TutorialLook.MastH, TutorialLook.MastW), boxMat);
            Part(box.transform, PrimitiveType.Cube, new Vector3(0f, RelaySitesMid, 0f), new Vector3(TutorialLook.BoxW, TutorialLook.BoxH, TutorialLook.BoxW * 0.6f), boxMat);
            lamp = Part(box.transform, PrimitiveType.Sphere, new Vector3(0f, TutorialLook.MastH + 0.3f, 0f), Vector3.one * 0.7f, lampMat);
            canvas = HlUi.Canvas("training marker", 11); canvas.transform.SetParent(transform, false);
            var top = (RectTransform)canvas.transform;
            marker = HlUi.Node(top, "training marker"); marker.anchorMin = marker.anchorMax = Vector2.zero; marker.sizeDelta = Vector2.zero;
            arrow = HlUi.Img(marker, "arrow", HlUi.Down, TutorialLook.Mark, Vector2.zero, new Vector2(30, 22), new Vector2(0.5f, 0.5f));
            arrow.gameObject.AddComponent<Outline>().effectColor = Color.black;
            label = HlUi.Label(marker, "", 22, TutorialLook.Mark, new Vector2(0, 26), new Vector2(240, 28), TextAnchor.MiddleCenter, false, 2f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            marker.gameObject.SetActive(false);
        }

        const float RelaySitesMid = Hardlight.Gen.RelaySites.RelayMid;

        static Renderer Part(Transform parent, PrimitiveType t, Vector3 at, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(t); g.name = t.ToString().ToLowerInvariant();
            var c = g.GetComponent<Collider>(); if (c != null) Kill(c);
            g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localScale = size;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        void Clear()
        {
            if (world != null) { Kill(world.gameObject); world = null; }
            if (canvas != null) { Kill(canvas.gameObject); canvas = null; }
            if (ring != null) { Kill(ring.LineMat); Kill(ring.FillMat); Kill(ring.Mesh); ring = null; }
            if (boxMat != null) { Kill(boxMat); boxMat = null; }
            if (lampMat != null) { Kill(lampMat); lampMat = null; }
            box = null; lamp = null; marker = null; arrow = null; label = null; metres = -2; pending = CommsBeat.None;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        /// <summary>Dz33's line for a beat event (the comms card), and the box's lamp once spliced.</summary>
        public void OnSim(in HlEvent e, Raid raid)
        {
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (world == null) return;
            var b = TutorialLook.Line(e);
            if (b == CommsBeat.None) return;
            // P2 (GF-1, GF-3): HEAVY's line waits for the walker's landing, HOLD E's for BoxDelay after the pass; a later beat drops a held one
            if (TutorialLook.Holds(b)) { pending = b; return; }
            pending = CommsBeat.None;
            Say(b);
        }

        CommsBeat pending;
        /// The Dz33 line held back until its beat is ready (tests), None when nothing waits.
        public CommsBeat Pending => pending;

        void Say(CommsBeat b)
        {
            var comms = runner != null && runner.Hud != null ? runner.Hud.Comms : null;
            if (comms != null && comms.Queue.Lines(b) != null) comms.Queue.Push(b, FeelSettings.Reduced);
        }

        /// The held line speaks once its beat is ready: the walker down (HEAVY), the box's delay over (HOLD E); any other beat now drops it.
        public void TickPending(Raid raid)
        {
            if (pending == CommsBeat.None || raid == null) return;
            bool heavy = pending == CommsBeat.TutHeavy, box = pending == CommsBeat.TutBox;
            if ((heavy && raid.TutStage != TutStep.Heavy) || (box && raid.TutStage != TutStep.Box) || !raid.TutActive) { pending = CommsBeat.None; return; }
            if (heavy && ObjectiveStrip.WalkerDropping(raid)) return;
            if (box && ObjectiveStrip.BoxWaits(raid)) return;
            var b = pending; pending = CommsBeat.None; Say(b);
        }

        public void Tick(Raid raid)
        {
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (world == null) return;
            TickPending(raid);
            bool live = raid.State == RaidState.Playing;
            world.gameObject.SetActive(live); canvas.enabled = live;
            if (!live) return;
            lampMat.color = raid.TutBoxSpliced ? TutorialLook.BoxOurs : TutorialLook.Box;
            // the ring: the move mark, the heavy's reach round the walker, the box's reach
            bool has = raid.TutTarget(out float tx, out float ty, out float tz);
            bool pileRing = raid.TutStage == TutStep.Heavy && !raid.TutCutter && raid.Mechs[0].Stats.Heavy == Metr0niks.Core.HeavyKind.Pile;   // review minor 7: the 7.3 m ring is the pile's reach
            bool on = raid.TutActive && has && (raid.TutStage == TutStep.Move || pileRing || raid.TutStage == TutStep.Box);
            if (ring.Go.activeSelf != on) ring.Go.SetActive(on);
            if (on)
            {
                float r = raid.TutStage == TutStep.Move ? TutTune.MoveR : raid.TutStage == TutStep.Heavy ? TutTune.RingR : raid.TutBoxReach;
                float y = raid.TutStage == TutStep.Heavy ? ty : raid.TutStage == TutStep.Box ? raid.TutBoxY : raid.TutMoveY;
                ring.SetRing(new Vector3(tx, y + TutorialLook.Lift, tz), r, raid.TutStage == TutStep.Box ? r * Mathf.Sqrt(raid.TutBoxHold) : 0f);
                var c = raid.TutStage == TutStep.Heavy ? TutorialLook.Target : TutorialLook.Mark;
                ring.Colour(c, new Color(c.r, c.g, c.b, 0.16f));
            }
            Marker(raid);
        }

        // One marker over the beat's target with its word and ground metres; at the screen's edge an arrow points the way (PodWatch.EdgeArrow).
        void Marker(Raid raid)
        {
            var cam = runner != null ? runner.Cam : null;
            bool has = raid.TutTarget(out float x, out float y, out float z);
            bool show = cam != null && raid.TutActive && has;
            if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) return;
            var sp = cam.WorldToScreenPoint(new Vector3(x, y + TutorialLook.MarkerLift, z));
            bool edge = PodWatch.EdgeArrow(sp, Screen.width, Screen.height, TutorialLook.ArrowMargin * Screen.height / 1080f, out var pos, out float ang);
            if (!edge) pos = new Vector2(sp.x, sp.y);
            var meK = raid.Mechs.Count > 0 ? raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)] : null;
            if (edge && meK != null)
            {
                // QA 2026-12-02: in Shoulder view the mech stands left of centre and its body hid the pointer: lift the marker clear above the mech's screen box
                var ms = cam.WorldToScreenPoint(new Vector3(meK.X, meK.Y, meK.Z));
                float hh = Screen.height;
                if (ms.z > 0f && Mathf.Abs(pos.x - ms.x) < hh * 0.3f && pos.y > ms.y - hh * 0.1f && pos.y < ms.y + hh * 0.5f)
                    pos.y = Mathf.Min(ms.y + hh * 0.55f, hh - TutorialLook.ArrowMargin * hh / 1080f);
            }
            var size = ((RectTransform)canvas.transform).rect.size;
            float sx = Screen.width > 0 ? size.x / Screen.width : 1f, sy = Screen.height > 0 ? size.y / Screen.height : 1f;
            marker.anchoredPosition = new Vector2(pos.x * sx, pos.y * sy);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, edge ? ang + 90f : 0f);
            var c = raid.TutStage == TutStep.Shoot || raid.TutStage == TutStep.Heavy ? TutorialLook.Target : TutorialLook.Mark;
            arrow.color = c; label.color = c;
            var me = raid.Mechs.Count > 0 ? raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)] : null;
            int m = me != null ? Mathf.RoundToInt(Mathf.Sqrt((me.X - x) * (me.X - x) + (me.Z - z) * (me.Z - z))) : -1;
            if (m != metres || raid.TutStage != labelFor) { metres = m; labelFor = raid.TutStage; label.text = TutorialLook.Text(raid.TutStage, m); }
        }
    }
}
