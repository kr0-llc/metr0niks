using System;
using System.Collections.Generic;

namespace Hardlight.Runtime.Ui
{
    /// <summary>What wants the centre of the screen: the heavy's grade (PERFECT, GOOD, MISS), a Tandem stamp, a toast line, the ADDED TO
    /// BESTIARY or ADDED TO COLLECTION card.</summary>
    public enum LaneKind : byte { Grade, Tandem, Toast, Bestiary, Collection }

    // P2 (DP-14, GF-3, GF-8; polish round 2026-11-30): one centre lane. Every centre message asks the lane and shows only while it holds it, so
    // a new pilot reads one thing at a time: never PERFECT, a toast and the bestiary card in one frame. The lane does not draw: each piece keeps
    // its own widget and the lane calls it to show (true) or to go (false).
    //   - A grade or a Tandem is the answer to the pilot's own timing: it cuts in at once (Urgent). A card it cuts goes back to the queue's
    //     head; a toast it cuts is dropped (a refusal said late is noise).
    //   - One at a time from the queue, in order. A toast waits at most ToastWait, then is dropped.
    //   - A prompt (HOLD E's ring, a First Light beat line that just changed) holds the queue: nothing new starts under it, an urgent grade aside.
    //   - Training (First Light's beats) holds the cards (Bestiary, Collection) until TutDone; toasts still pass (the refusals teach too).
    // Engine-free state the tests drive directly; HlHud owns one and ticks it with unscaled time.
    public sealed class ToastLane
    {
        public const float GradeTime = 0.8f, TandemTime = 1.0f, ToastTime = 2.2f, CardTime = 2.2f;   // CardTime: PropagandaFeel.MonsterLife
        public const float ToastWait = 1.5f;   // a toast older than this in the queue is dropped
        public const float BeatHold = 1.2f;    // a First Light beat line holds the queue this long after it changes (GF-3: its read)

        sealed class Item { public LaneKind Kind; public float Time, Waited; public Action<bool> Show; public string Key; }

        readonly List<Item> queue = new List<Item>(8);
        Item current; float left;

        /// A prompt is up (the HUD sets it each frame): nothing from the queue starts while it holds.
        public bool Prompt;
        /// First Light's beats run (the HUD sets it each frame): the cards wait.
        public bool Training;

        /// What holds the centre now (null when it is free).
        public LaneKind? Current => current?.Kind;
        public string CurrentKey => current?.Key;
        public int Waiting => queue.Count;
        public bool Free => current == null;

        public static bool Urgent(LaneKind k) => k == LaneKind.Grade || k == LaneKind.Tandem;
        public static bool Card(LaneKind k) => k == LaneKind.Bestiary || k == LaneKind.Collection;
        public static float TimeFor(LaneKind k) => k == LaneKind.Grade ? GradeTime : k == LaneKind.Tandem ? TandemTime : k == LaneKind.Toast ? ToastTime : CardTime;

        /// Ask for the centre. show(true) when it is granted (now or later), show(false) when it ends or is cut. key: the toast's words (a toast
        /// already up or waiting with the same words is not queued twice).
        public void Push(LaneKind kind, Action<bool> show, string key = null, float time = -1f)
        {
            if (show == null) return;
            var it = new Item { Kind = kind, Show = show, Key = key, Time = time > 0f ? time : TimeFor(kind) };
            if (Urgent(kind))
            {
                if (current != null)
                {
                    var cut = current; current = null; cut.Show(false);
                    if (Card(cut.Kind)) queue.Insert(0, cut);          // a card comes back whole after the grade
                }
                Start(it); return;
            }
            if (key != null)
            {
                if (current != null && current.Key == key) { left = Math.Max(left, it.Time); return; }   // the same words again: keep it up
                foreach (var q in queue) if (q.Key == key) { q.Waited = 0f; return; }
            }
            queue.Add(it);
            Next();
        }

        /// Seconds of unscaled time.
        public void Tick(float dt)
        {
            if (current != null) { left -= dt; if (left <= 0f) { var done = current; current = null; done.Show(false); } }
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                var q = queue[i];
                if (Held(q)) { if (q.Kind == LaneKind.Toast) q.Waited += dt; }
                else if (current != null && q.Kind == LaneKind.Toast) q.Waited += dt;
                if (q.Kind == LaneKind.Toast && q.Waited > ToastWait) queue.RemoveAt(i);
            }
            Next();
        }

        /// The raid changed or the HUD reset: everything goes.
        public void Clear()
        {
            if (current != null) { var c = current; current = null; c.Show(false); }
            queue.Clear();
        }

        bool Held(Item q) => Prompt || (Training && Card(q.Kind));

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
    }
}
