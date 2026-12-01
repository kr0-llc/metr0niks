using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // Plays the FRAME pack's split clips by Animator state name: X_Start, then X_loop, and X_End on the way out.
    // The state names come from FrameMech's FmMech.controller (one state per clip; the pack's spellings normalised there).
    public class SoDrive
    {
        readonly Animator anim;
        readonly HashSet<string> states = new HashSet<string>();
        readonly Dictionary<string, float> lengths = new Dictionary<string, float>();
        public string Gait { get; private set; }
        public string Current { get; private set; }
        string next; float nextIn, busy;

        public SoDrive(Animator anim)
        {
            this.anim = anim;
            if (!anim || !anim.runtimeAnimatorController) return;   // a body without clips (the Breaker animates by code): every Play is a no-op
            foreach (var c in anim.runtimeAnimatorController.animationClips)
            {
                var n = c.name.Replace("Armature|", "").Replace("_Loop", "_loop").Replace("_start", "_Start").Replace("_Strat", "_Start");
                states.Add(n); lengths[n] = c.length;
            }
        }

        public bool Has(string s) => states.Contains(s);
        public bool Busy => busy > 0f;
        public bool Interruptible { get; private set; }   // a one-shot the pilot may cancel by moving (a weapon pose)

        // Drops a cancelable one-shot so the gait can take over.
        public void Cancel() { busy = 0f; next = null; Interruptible = false; Gait = null; }

        // Jumps straight into a gait's loop (after a dash), skipping its _Start.
        public void Snap(string gait, float fade = 0.1f)
        {
            Interruptible = false; Gait = gait;
            Play(Has(gait + "_loop") ? gait + "_loop" : gait, fade);
        }

        public void Play(string s, float fade = 0.2f, float at = 0f)
        {
            if (!Has(s)) return;
            Interruptible = false;
            Current = s; next = null; busy = 0f;
            anim.CrossFadeInFixedTime(s, fade, 0, at);
        }

        // A one-shot clip (jump start, melee), then the given state.
        public void Once(string s, string then, float fade = 0.15f, bool interruptible = false)
        {
            if (!Has(s)) { if (then != null) Play(then); return; }
            Gait = null; Play(s, fade); Interruptible = interruptible;
            next = then; nextIn = busy = lengths[s] - 0.1f;
        }

        // Walks a gait such as "Walk_F": its _Start, then its _loop; null ends it through _End into idle.
        public void Go(string gait, string idle)
        {
            if (gait == Gait) return;
            string old = Gait; Gait = gait;
            if (gait == null)
            {
                if (old != null && Has(old + "_End")) Once(old + "_End", idle, 0.2f, true);
                else Play(idle, 0.3f);
                return;
            }
            if (old == null && Has(gait + "_Start"))
            {
                Play(gait + "_Start", 0.15f);
                next = gait + "_loop"; nextIn = lengths[gait + "_Start"] - 0.1f;
            }
            else if (old != null && Current != null && Current.EndsWith("_loop") && Has(gait + "_loop"))
            {
                // Same point of the stride, so the feet do not pop.
                float phase = Mathf.Repeat(anim.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                Play(gait + "_loop", 0.25f, phase * lengths[gait + "_loop"]);
            }
            else Play(Has(gait + "_loop") ? gait + "_loop" : gait, 0.25f);
        }

        // A one-shot of a long clip cut short: plays s, then moves on to the given state after this many seconds.
        public void Chain(string s, float after, string then, float fade = 0.1f)
        {
            if (!Has(s)) { if (then != null) Play(then); return; }
            Gait = null; Play(s, fade);
            next = then; nextIn = after; busy = 0f;
        }

        public void Tick(float dt)
        {
            busy -= dt;
            if (Current != null && next == null && anim && (Current.EndsWith("_loop") || Current.EndsWith("_Loop") || Current == "Idle_1") && !anim.IsInTransition(0)
                && anim.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
                anim.CrossFadeInFixedTime(Current, 0f, 0, 0f);   // the pack's split loop clips are not set to loop: restart at the seam
            if (next == null) return;
            nextIn -= dt;
            if (nextIn <= 0f) { var n = next; next = null; Play(n, 0.15f); }
        }
    }

    // The clips carry their travel on the Root bone; pinning it keeps the body on the controller.
    public class SoPin : MonoBehaviour
    {
        public Transform Root;
        void LateUpdate() { if (Root) Root.localPosition = Vector3.zero; }
    }
}
