using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Droids
{
    // GDD-D278: the field repair droids, plain and readable (the juicer's DroidFeel adds sparks, sound and glow). Views only (TDD-D16): it polls
    // Raid.Droids and writes nothing back. Each droid (pooled by index):
    //   broken    on its side on the floor, the Death pose held; the reach ring on the floor fills with the kept fix progress (the relay's ring, plain)
    //   working   rises over RiseTime, then hovers at its spot with a cosmetic bob and a 2 m wander round the sim point (Idle, FlyNormal)
    //   bound     flies to its pilot's chest over the first part of WorkTime and works there (UseWeldingDevice or UseElectronicHackingDevice)
    //   spent     sinks and shrinks away over SpentTime (Death), then hides
    // and a screen tag over it (DroidTag: the kind in the pod colour, the state within 20 m, the key prompt on the local pilot's pick with the
    // pilot's own Use key, and the relay's notched hold ring filling with the kept fix progress), shown within 60 m of the camera. A repair droid's refusal (DroidRefused for the local pilot) shows DroidTag.WaitLine in the HUD's toast lane.
    public sealed class DroidView : MonoBehaviour
    {
        public const float Lift = 0.15f, Bob = 0.25f, Wander = 2f, TagLift = 2.6f, SpentTime = 1.2f, FlyShare = 0.4f, WorkOff = 3f, WorkUp = 1.5f, RingSize = 96f;

        sealed class Entry
        {
            public int Index = -1; public PodType Type; public bool Plain; public string Kind;
            public GameObject Root; public Transform Body; public Animator Anim; public string Playing;
            public GroundShape Ring;
            public RectTransform Tag; public Text KindText, StateText, PromptText;
            public RectTransform Hold; public Image HoldFill;           // the relay's notched hold ring, under the words
            public string PromptRaw; public Key PromptKey = Key.None;  // the prompt last drawn and the key it was drawn with (no per-frame string)
            public Vector3 Pos;
        }

        HlRunner runner;
        Raid bound;
        Transform world;
        Canvas canvas;
        readonly List<Entry> live = new List<Entry>();

        /// <summary>Tests: the entries made for the bound raid.</summary>
        public int Count => live.Count;
        /// <summary>Tests: droid i's body uses the plain orb (no baked kit).</summary>
        public bool IsPlain(int i) => i >= 0 && i < live.Count && live[i].Plain;
        /// <summary>Tests: droid i's tag lines now (null when hidden).</summary>
        public string KindShown(int i) => i >= 0 && i < live.Count && live[i].Tag.gameObject.activeSelf ? live[i].KindText.text : null;
        public string StateShown(int i) => i >= 0 && i < live.Count && live[i].Tag.gameObject.activeSelf && live[i].StateText.gameObject.activeSelf ? live[i].StateText.text : null;
        /// <summary>Tests: droid i's hold ring fill (-1 when hidden).</summary>
        public float RingFill(int i) => i >= 0 && i < live.Count && live[i].Tag.gameObject.activeSelf && live[i].Hold.gameObject.activeSelf ? live[i].HoldFill.fillAmount : -1f;
        /// <summary>Tests: droid i's body position in the world now.</summary>
        public Vector3 BodyAt(int i) => i >= 0 && i < live.Count ? live[i].Pos : Vector3.zero;

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r;
            if (runner != null) runner.SimEvent += OnRunnerEvent;
        }

        void OnDestroy()
        {
            if (runner != null) runner.SimEvent -= OnRunnerEvent;
            Clear();
        }

        void OnRunnerEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        /// <summary>A refusal for the local pilot shows the wait line once in the toast lane (GDD-D278 (4), as GDD-D270's pod).</summary>
        public void OnSim(in HlEvent e, Raid raid)
        {
            if (e.Type != HlEv.DroidRefused || runner == null || e.B != runner.LocalIdx) return;
            if (runner.Hud != null) runner.Hud.PodToast(DroidTag.WaitLine);   // the pod's toast lane line (GDD-D270)
        }

        void Update() { if (runner != null) Tick(runner.Raid, runner.Cam, runner.LocalIdx, Time.time); }

        public void Bind(Raid raid)
        {
            Clear(); bound = raid;
            if (raid == null) return;
            world = new GameObject("field repair droids").transform; world.SetParent(transform, false);
            canvas = HlUi.Canvas("droid tags", 10); canvas.transform.SetParent(transform, false);
            var gr = canvas.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;   // tags never take a click
        }

        void Clear()
        {
            foreach (var e in live) if (e.Ring != null) e.Ring.Destroy();
            live.Clear();
            if (world != null) { Kill(world.gameObject); world = null; }
            if (canvas != null) { Kill(canvas.gameObject); canvas = null; }
            bound = null;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        Entry Make(Droid d)
        {
            var e = new Entry { Index = d.Index, Type = d.Type, Kind = DroidTag.Kind(d.Type, bound.Rules) };   // the kind's words once (no per-frame string)
            e.Root = new GameObject("droid " + d.Index); e.Root.transform.SetParent(world, false);
            var body = DroidKit.Make(d.Type, e.Root.transform, out e.Plain);
            e.Body = body.transform; e.Anim = body.GetComponentInChildren<Animator>();
            e.Ring = GroundShape.Make(e.Root.transform, "droid reach");
            e.Ring.Line.widthMultiplier = 0.35f;
            var c = DroidTag.Colour(d.Type);
            e.Ring.Colour(new Color(c.r, c.g, c.b, 0.8f), new Color(c.r, c.g, c.b, 0.22f));
            var top = (RectTransform)canvas.transform;
            e.Tag = HlUi.Node(top, "droid tag " + d.Index); e.Tag.anchorMin = e.Tag.anchorMax = Vector2.zero; e.Tag.sizeDelta = Vector2.zero;
            e.KindText = HlUi.Label(e.Tag, "", 24, c, new Vector2(0f, 30f), new Vector2(420f, 30f), TextAnchor.MiddleCenter, false, 2f);
            e.StateText = HlUi.Label(e.Tag, "", 20, HlUi.Paper, new Vector2(0f, 4f), new Vector2(420f, 26f), TextAnchor.MiddleCenter, false, 2f);
            e.PromptText = HlUi.Label(e.Tag, "", 22, HlUi.Paper, new Vector2(0f, -22f), new Vector2(420f, 28f), TextAnchor.MiddleCenter, true, 2f);
            e.KindText.horizontalOverflow = e.StateText.horizontalOverflow = e.PromptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            // the hold ring: the relay's (RelayFx.Hud: a track, a radial fill from the top, 12 ink notches a pilot can count), smaller, in the pod colour
            e.Hold = HlUi.Node(e.Tag, "hold ring"); e.Hold.anchoredPosition = new Vector2(0f, -76f);
            var ringSprite = HlUi.Ring;   // cached: one sprite for every droid
            HlUi.Img(e.Hold, "track", ringSprite, new Color(0.08f, 0.07f, 0.12f, 0.45f), Vector2.zero, new Vector2(RingSize, RingSize), new Vector2(0.5f, 0.5f));
            e.HoldFill = HlUi.Img(e.Hold, "fill", ringSprite, c, Vector2.zero, new Vector2(RingSize, RingSize), new Vector2(0.5f, 0.5f));
            e.HoldFill.type = Image.Type.Filled; e.HoldFill.fillMethod = Image.FillMethod.Radial360; e.HoldFill.fillOrigin = (int)Image.Origin360.Top; e.HoldFill.fillClockwise = true;
            for (int k = 0; k < RelayFeel.NotchCount; k++)
            {
                float a = k * 360f / RelayFeel.NotchCount;
                var n = HlUi.Img(e.Hold, "notch " + k, null, HlUi.Ink0, Vector2.zero, new Vector2(4f, 12f), new Vector2(0.5f, 0.5f));
                n.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -a);
                n.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * (RingSize * 0.48f);
            }
            e.Hold.gameObject.SetActive(false);
            return e;
        }

        /// <summary>One frame: sync the pool to the droids, place each body, ring and tag. now is view time (bob and wander only).</summary>
        public void Tick(Raid raid, Camera cam, int localIdx, float now)
        {
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (world == null) return;
            var droids = raid.Droids;
            while (live.Count < droids.Count) live.Add(Make(droids[live.Count]));
            bool playing = raid.State == RaidState.Playing;
            world.gameObject.SetActive(playing); canvas.enabled = playing;
            if (!playing) return;
            var me = raid.Mechs.Count > 0 ? raid.Mechs[Mathf.Clamp(localIdx, 0, raid.Mechs.Count - 1)] : null;
            float tickT = raid.Tick * FixedClock.Dt;
            var size = ((RectTransform)canvas.transform).rect.size;
            float sx = Screen.width > 0 ? size.x / Screen.width : 1f, sy = Screen.height > 0 ? size.y / Screen.height : 1f;
            for (int i = 0; i < droids.Count; i++)
            {
                var d = droids[i]; var e = live[i];
                bool shown = Place(raid, d, e, tickT, now);
                if (e.Root.activeSelf != shown) e.Root.SetActive(shown);
                // the reach ring: a broken droid's, filling with the kept fix progress
                bool ring = shown && d.State == DroidState.Broken;
                if (e.Ring.Go.activeSelf != ring) e.Ring.Go.SetActive(ring);
                if (ring) e.Ring.SetRing(new Vector3(d.X, d.Floor + Lift, d.Z), DroidTune.Reach, DroidTune.Reach * Mathf.Sqrt(d.Hold));
                TagOf(raid, d, e, me, cam, shown, sx, sy);
            }
        }

        // The body's place, pose and clip for the droid's state; false once it is gone.
        bool Place(Raid raid, Droid d, Entry e, float tickT, float now)
        {
            var home = new Vector3(d.X, d.Floor, d.Z);
            float phase = d.Index * 1.7f;
            switch (d.State)
            {
                case DroidState.Broken:
                    e.Pos = home + Vector3.up * 0.5f;
                    e.Body.SetPositionAndRotation(e.Pos, Quaternion.Euler(0f, d.Index * 47f, 70f));
                    Pose(e, DroidKit.Death);
                    return true;
                case DroidState.Working:
                {
                    var hover = home + Vector3.up * DroidTune.Hover + new Vector3(Mathf.Sin(now * 0.37f + phase), Mathf.Sin(now * 1.7f + phase) * Bob / Wander, Mathf.Cos(now * 0.29f + phase)) * Wander;
                    if (raid.DroidRising(d))
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (tickT - d.FixedTick * FixedClock.Dt) / DroidTune.RiseTime);
                        e.Pos = Vector3.Lerp(home + Vector3.up * 0.5f, hover, k);
                        e.Body.SetPositionAndRotation(e.Pos, Quaternion.Slerp(Quaternion.Euler(0f, d.Index * 47f, 70f), Quaternion.Euler(0f, d.Index * 47f, 0f), k));
                        Play(e, DroidKit.Fly);
                    }
                    else
                    {
                        e.Pos = hover;
                        e.Body.SetPositionAndRotation(e.Pos, Quaternion.Euler(0f, now * 12f + d.Index * 47f, 0f));
                        Play(e, DroidKit.Idle);
                    }
                    return true;
                }
                case DroidState.Bound:
                {
                    var q = d.BoundTo >= 0 && d.BoundTo < raid.Mechs.Count ? raid.Mechs[d.BoundTo] : null;
                    var start = home + Vector3.up * DroidTune.Hover;
                    var goal = q != null ? new Vector3(q.X + Mathf.Sin(q.Aim) * WorkOff, q.Y + raid.Move.ChestY + WorkUp, q.Z + Mathf.Cos(q.Aim) * WorkOff) : start;
                    float w = raid.DroidWork(d), k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(w / FlyShare));
                    e.Pos = Vector3.Lerp(start, goal, k);
                    var look = q != null ? new Vector3(q.X, 0f, q.Z) - new Vector3(e.Pos.x, 0f, e.Pos.z) : Vector3.forward;
                    e.Body.SetPositionAndRotation(e.Pos, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : e.Body.rotation);
                    Play(e, k < 1f ? DroidKit.Fly : d.Type == PodType.Repair ? DroidKit.Weld : DroidKit.Hack);
                    return true;
                }
                default:
                {
                    if (d.SpentTick < 0) return false;
                    float t = tickT - d.SpentTick * FixedClock.Dt;
                    if (t >= SpentTime) return false;
                    float k = Mathf.Clamp01(t / SpentTime);
                    e.Pos += Vector3.down * 1.2f * k * Time.deltaTime;
                    e.Body.position = e.Pos;
                    e.Body.localScale = Vector3.one * (e.Plain ? 1f : DroidKit.Scale) * (1f - k);
                    Play(e, DroidKit.Death);
                    return true;
                }
            }
        }

        static void Play(Entry e, string clip)
        {
            if (e.Anim == null || e.Playing == clip) return;
            e.Playing = clip; e.Anim.speed = 1f; e.Anim.CrossFadeInFixedTime(clip, 0.2f, 0, 0f);
        }

        // Death's last frame, held (a broken droid lying where it died, as SailOut's).
        static void Pose(Entry e, string clip)
        {
            if (e.Anim == null || e.Playing == clip + "#pose") return;
            e.Playing = clip + "#pose"; e.Anim.speed = 0f; e.Anim.Play(clip, 0, 0.99f); e.Anim.Update(0f);
        }

        void TagOf(Raid raid, Droid d, Entry e, Mech me, Camera cam, bool shown, float sx, float sy)
        {
            string state = shown ? DroidTag.State(raid, d, me) : null;
            bool on = cam != null && state != null;
            float metres = 0f; Vector3 sp = default;
            if (on)
            {
                var at = (d.State == DroidState.Broken ? new Vector3(d.X, d.Floor, d.Z) : e.Pos) + Vector3.up * TagLift;
                // from the pilot's mech, not the lens: the top-down camera sits 40 m up, so a lens distance never showed the state line or the hold ring
                var from = me != null && !me.Dead ? new Vector3(me.X, me.Y, me.Z) + Vector3.up * TagLift : cam.transform.position;
                metres = Vector3.Distance(from, at);
                sp = cam.WorldToScreenPoint(at);
                on = metres <= DroidTag.ShowWithin && sp.z > 0f;
            }
            if (e.Tag.gameObject.activeSelf != on) e.Tag.gameObject.SetActive(on);
            if (!on) return;
            e.Tag.anchoredPosition = new Vector2(sp.x * sx, sp.y * sy);
            float a = DroidTag.Fade(metres);
            var c = DroidTag.Colour(d.Type); c.a = a; e.KindText.color = c;
            if (!ReferenceEquals(e.KindText.text, e.Kind)) e.KindText.text = e.Kind;
            bool near = DroidTag.ShowsState(metres);
            if (e.StateText.gameObject.activeSelf != near) e.StateText.gameObject.SetActive(near);
            if (near)
            {
                if (e.StateText.text != state) e.StateText.text = state;
                var sc = state == DroidTag.Broken || state.StartsWith(DroidTag.Broken) ? PInk.Pink : state == DroidTag.ArmourFull ? HlUi.Paper * 0.8f : HlUi.Paper;
                sc.a = a; e.StateText.color = sc;
            }
            string prompt = DroidTag.Prompt(raid, d, me);
            bool p = prompt != null;
            if (e.PromptText.gameObject.activeSelf != p) e.PromptText.gameObject.SetActive(p);
            if (p)
            {
                var key = KeyMap.Current.Get(Act.Use);
                if (!ReferenceEquals(prompt, e.PromptRaw) || key != e.PromptKey)
                {
                    e.PromptRaw = prompt; e.PromptKey = key;
                    e.PromptText.text = DroidTag.Keyed(prompt, KeyMap.KeyLabel(key).ToUpperInvariant());
                }
            }
            // the notched hold ring: the kept fix progress, while the droid is the pilot's pick or anyone holds it (near enough to read)
            bool ring = near && DroidTag.RingShown(d, p);
            if (e.Hold.gameObject.activeSelf != ring) e.Hold.gameObject.SetActive(ring);
            if (ring) { e.HoldFill.fillAmount = d.Hold; var rc = DroidTag.Colour(d.Type); rc.a = a; e.HoldFill.color = rc; }
        }
    }
}
