using System;
using System.Collections.Generic;

namespace Hardlight.Runtime.Ui
{
    /// <summary>What wants the centre of the screen: the heavy's grade (PERFECT, GOOD, MISS), a Tandem stamp, a toast line, a call (a wave's
    /// arrival or end, an Elite inbound), the ADDED TO BESTIARY or ADDED TO COLLECTION card.</summary>
    public enum LaneKind : byte { Grade, Tandem, Toast, Call, Bestiary, Collection }

    // P2 (DP-14, GF-3, GF-8; polish round 2026-11-30): one centre lane. Every centre message asks the lane and shows only while it holds it, so
    // a new pilot reads one thing at a time: never PERFECT, a toast and the bestiary card in one frame. The lane does not draw: each piece keeps
    // its own widget and the lane calls it to show (true) or to go (false).
    //   - A grade or a Tandem is the answer to the pilot's own timing: it cuts in at once (Urgent). A card it cuts goes back to the queue's
    //     head; a toast or a call it cuts is dropped (a refusal said late is noise; a wave call is said again by the strip and the arc).
    //   - A call (GDD Interface, GDD-D211 (4): "Wave n incoming", "Wave n · Elite incoming", "Elite walker inbound", "Wave n held") cuts a card
    //     the same way, waits at the queue's head behind a grade or a toast, is never dropped for waiting and is not held by a prompt.
    //   - One at a time from the queue, in order. A toast waits at most ToastWait, then is dropped.
    //   - A prompt (any HOLD E on screen, a First Light beat line that just changed) holds the queue: nothing new starts under it but a grade or
    //     a call.
    //   - Training (First Light's beats) holds the cards (Bestiary, Collection) until TutDone; toasts still pass (the refusals teach too).
    // Engine-free state the tests drive directly; HlHud owns one and ticks it with unscaled time. Items are pooled: a push allocates nothing
    // once the pool is warm (callers pass cached delegates; the words ride as the item's Key, read back through CurrentKey and CurrentTag).
    public sealed class ToastLane
    {
        public const float GradeTime = 0.8f, TandemTime = 1.0f, ToastTime = 2.2f, CardTime = 2.2f;   // CardTime: PropagandaFeel.MonsterLife
        public const float ToastWait = 1.5f;   // a toast older than this in the queue is dropped
        public const float BeatHold = 1.2f;    // a First Light beat line holds the queue this long after it changes (GF-3: its read)

        sealed class Item { public LaneKind Kind; public float Time, Waited; public Action<bool> Show; public string Key; public int Tag; }

        readonly List<Item> queue = new List<Item>(8);
        readonly Stack<Item> pool = new Stack<Item>(8);
        Item current; float left;

        /// A prompt is up (the HUD sets it each frame): nothing from the queue starts while it holds but a grade or a call.
        public bool Prompt;
        /// First Light's beats run (the HUD sets it each frame): the cards wait.
        public bool Training;

        /// What holds the centre now (null when it is free), its words and its tag (the caller's own number, e.g. a cleared-wave toast).
        public LaneKind? Current => current?.Kind;
        public string CurrentKey => current?.Key;
        public int CurrentTag => current != null ? current.Tag : 0;
        public int Waiting => queue.Count;
        public bool Free => current == null;
        /// An item of this kind is up or waiting.
        public bool Has(LaneKind k) { if (current != null && current.Kind == k) return true; foreach (var q in queue) if (q.Kind == k) return true; return false; }

        public static bool Urgent(LaneKind k) => k == LaneKind.Grade || k == LaneKind.Tandem;
        public static bool Card(LaneKind k) => k == LaneKind.Bestiary || k == LaneKind.Collection;
        public static float TimeFor(LaneKind k) => k == LaneKind.Grade ? GradeTime : k == LaneKind.Tandem ? TandemTime : k == LaneKind.Toast || k == LaneKind.Call ? ToastTime : CardTime;

        /// Ask for the centre. show(true) when it is granted (now or later), show(false) when it ends or is cut. key: the toast's words (a toast
        /// already up or waiting with the same words is not queued twice). tag: the caller's own number, read back as CurrentTag.
        public void Push(LaneKind kind, Action<bool> show, string key = null, float time = -1f, int tag = 0)
        {
            if (show == null) return;
            if (key != null && !Urgent(kind))
            {
                if (current != null && current.Key == key) { left = Math.Max(left, time > 0f ? time : TimeFor(kind)); return; }   // the same words again: keep it up
                foreach (var q in queue) if (q.Key == key) { q.Waited = 0f; return; }
            }
            var it = pool.Count > 0 ? pool.Pop() : new Item();
            it.Kind = kind; it.Show = show; it.Key = key; it.Tag = tag; it.Waited = 0f; it.Time = time > 0f ? time : TimeFor(kind);
            if (Urgent(kind) || (kind == LaneKind.Call && current != null && Card(current.Kind)))
            {
                if (current != null)
                {
                    var cut = current; current = null; cut.Show(false);
                    if (Card(cut.Kind)) queue.Insert(0, cut);          // a card comes back whole after the grade or the call
                    else Recycle(cut);
                }
                Start(it); return;
            }
            if (kind == LaneKind.Call) { int at = 0; while (at < queue.Count && queue[at].Kind == LaneKind.Call) at++; queue.Insert(at, it); }   // calls in order, ahead of the rest
            else queue.Add(it);
            Next();
        }

        /// Seconds of unscaled time.
        public void Tick(float dt)
        {
            if (current != null) { left -= dt; if (left <= 0f) { var done = current; current = null; done.Show(false); Recycle(done); } }
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                var q = queue[i];
                if (q.Kind != LaneKind.Toast) continue;                // calls and cards never age out
                if (Held(q) || current != null) q.Waited += dt;
                if (q.Waited > ToastWait) { queue.RemoveAt(i); Recycle(q); }
            }
            Next();
        }

        /// The raid changed or the HUD reset: everything goes; what was up is told to go.
        public void Clear()
        {
            if (current != null) { var c = current; current = null; c.Show(false); Recycle(c); }
            foreach (var q in queue) Recycle(q);
            queue.Clear();
        }

        bool Held(Item q) => (Prompt && q.Kind != LaneKind.Call) || (Training && Card(q.Kind));

        void Next()
        {
            if (current != null) return;
            for (int i = 0; i < queue.Count; i++)
            {
                if (Held(queue[i])) continue;
                var it = queue[i]; queue.RemoveAt(i); Start(it); return;
            }
        }

        void Start(Item it) { current = it; left = it.Time; it.Show(true); }

        void Recycle(Item it) { it.Show = null; it.Key = null; pool.Push(it); }
    }
}
