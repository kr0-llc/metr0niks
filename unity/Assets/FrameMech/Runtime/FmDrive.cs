using System.Collections.Generic;
using UnityEngine;

namespace FrameMech
{
    // Plays the pack's split clips: X_Start, then X_loop, then X_End. FmPin holds the clips' root motion in place, so the pilot does the moving.
    public class FmDrive
    {
        public readonly Dictionary<string, float> Lengths = new Dictionary<string, float>();
        public Animator Anim;
        public string Current { get; private set; }
        public string Gait { get; private set; }

        string next;
        float nextIn, busy;

        // The pack spells these three ways: _Loop, _start, _Strat. Animator states also cannot hold a pipe.
        public static string State(string clip) =>
            clip.Replace("Armature|", "").Replace("_Loop", "_loop").Replace("_start", "_Start").Replace("_Strat", "_Start");

        public static bool Loops(string state) => state.EndsWith("_loop") || state == "Idle_1" || state == "Slide_Idle_1";

        public FmDrive(RuntimeAnimatorController controller)
        {
            foreach (var c in controller.animationClips) Lengths[State(c.name)] = c.length;
        }

        public bool Has(string state) => Lengths.ContainsKey(state);

        public void Play(string state, float fade = 0.2f)
        {
            Current = state; next = null; busy = 0f;
            Anim.CrossFadeInFixedTime(state, fade, 0, 0f);
        }

        // One clip, then the next one; with no next it holds its last frame.
        public void Once(string state, float fade = 0.15f, string then = null)
        {
            Gait = null;
            Play(state, fade);
            next = then; nextIn = busy = Lengths[state] - 0.1f;
        }

        // Ends a held pose: once nothing is playing out, drop into idle.
        public void Settle(string idle)
        {
            if (Gait == null && next == null && busy <= 0f && Current != idle) Play(idle, 0.3f);
        }

        // Swaps one loop for another at the same point of the stride, so the feet do not pop.
        void Blend(string state)
        {
            float phase = Mathf.Repeat(Anim.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
            Current = state; next = null; busy = 0f;
            Anim.CrossFadeInFixedTime(state, 0.25f, 0, phase * Lengths[state]);
        }

        // Walks a gait: null stops it, through its _End clip, into idle.
        public void Go(string gait, string idle)
        {
            if (gait == Gait) return;
            string old = Gait;
            if (gait == null)
            {
                if (Has(old + "_End")) Once(old + "_End", 0.2f, idle);
                else { Gait = null; if (idle != null) Play(idle); }
                return;
            }
            Gait = gait;
            if (old == null && Has(gait + "_Start"))
            {
                Play(gait + "_Start", 0.15f);
                next = gait + "_loop"; nextIn = Lengths[gait + "_Start"] - 0.1f;
            }
            else if (old != null && Current.EndsWith("_loop")) Blend(gait + "_loop");
            else Play(gait + "_loop", 0.25f);
        }

        public void Tick(float dt)
        {
            busy -= dt;
            if (next == null) return;
            nextIn -= dt;
            if (nextIn <= 0f) Play(next, 0.15f);
        }

        public void Hold(string state)
        {
            Gait = null; Current = state; next = null; busy = 0f;
            Anim.Play(state, 0, 1f);
        }

        public void Clear() { Gait = null; next = null; busy = 0f; }
    }
}
