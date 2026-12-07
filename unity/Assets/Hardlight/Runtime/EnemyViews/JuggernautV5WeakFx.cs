using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Juggernaut V5's open weak point, made unmistakable (kr0 report d748db60, 2026-12-07: "the weakpoint juice isn't showing"). View only: it reads
    // the sim's Enemy (Weak, Hp) and never writes a rule. What the V5 lacked against the r12 body, and what this adds on both lenses (the back skull
    // and the chest twin):
    //  - the BossWeak cue's sparks burst at the boss's centre (RosterCues), deep inside the V5's 16 m body: a burst of sparks at each lens as the window opens;
    //  - an orange ball with a 0.6..0.9 glow read as a flat salmon disc: a white-hot core inside each lens, and a weak-point yellow iris ring round it that
    //    pulses at the lens's 2 Hz while the window is open, with a shockwave ring thrown out as it opens;
    //  - nothing answered a hit on the open weak point: each hit (the boss's Hp falling while it is open) flashes the lens white, kicks its size and throws a few sparks.
    // Reduced effects: no shockwave, no pulse, no flash; the iris and the core stay steady.
    public sealed class JuggernautV5WeakFx
    {
        public static float IrisM = 1.4f, IrisPulseM = 0.5f, IrisWidth = 0.45f, ShockFromM = 2f, ShockToM = 9f, ShockTime = 0.4f, HitTime = 0.14f, HitKick = 0.3f;
        public static float CoreShare = 0.45f;   // the white-hot core's size against the lens
        public static readonly Color Yellow = PInk.Hex("ffc229");   // the weak-point yellow (HlHud.Hazard, WEAK POINT!)
        public static readonly Color Hot = PInk.Hex("fff3c4");

        readonly JuggernautV5View v;
        readonly Transform[] lens = new Transform[2], core = new Transform[2];
        readonly LineRenderer[] iris = new LineRenderer[2], shock = new LineRenderer[2];
        readonly Material irisMat, shockMat, coreMat;
        float lastWeak, lastHp = -1f;
        public float OpenAge { get; private set; } = -1f;   // seconds since the window opened (-1 shut)
        public float HitAge { get; private set; } = -1f;    // seconds since the last weak-point hit (-1 none)
        public int Opens { get; private set; }
        public int Hits { get; private set; }
        public bool IrisShown => iris[0] != null && iris[0].gameObject.activeSelf;
        public float Kick { get; private set; }              // the lens's size kick from the last hit (0..HitKick)

        public JuggernautV5WeakFx(JuggernautV5View view, System.Action<Material> track)
        {
            v = view;
            lens[0] = v.Skull; lens[1] = v.FrontLens;
            irisMat = PInk.Glow(Yellow, 0.9f, Yellow); shockMat = PInk.Glow(Hot, 0.8f, Yellow); coreMat = PInk.Glow(Hot, 1.1f, Yellow);
            track?.Invoke(irisMat); track?.Invoke(shockMat); track?.Invoke(coreMat);
            for (int i = 0; i < 2; i++)
            {
                if (lens[i] == null) continue;
                core[i] = PInk.Ball(lens[i], Vector3.zero, Vector3.one * CoreShare, coreMat).transform; core[i].name = "hot core";
                core[i].gameObject.SetActive(false);
                iris[i] = RosterLook.Line(v.Root, i == 0 ? "skull iris" : "chest iris", IrisWidth, 40, true); iris[i].sharedMaterial = irisMat;
                shock[i] = RosterLook.Line(v.Root, i == 0 ? "skull shock" : "chest shock", 0.6f, 40, true); shock[i].sharedMaterial = irisMat;   // weak-point yellow (critic 2026-12-07: the white one read faint)
            }
        }

        /// Draws the rings, the core and the hit kick for this frame; bursts go through the Feel layer's capped pool (none in tests).
        public void Tick(Enemy e, float dt, float open, float pulse, HlBursts bursts)
        {
            bool weak = e.Weak > 0f, reduced = FeelSettings.Reduced;
            if (weak && lastWeak <= 0f)
            {
                OpenAge = 0f; Opens++;
                if (bursts != null) for (int i = 0; i < 2; i++) if (lens[i] != null) bursts.Emit(Burst.Sparks, lens[i].position, reduced ? 8 : 22, Vector3.zero, 1.6f);
            }
            else if (weak) OpenAge += dt;
            else OpenAge = -1f;
            if (weak && lastHp >= 0f && e.Hp < lastHp - 1e-3f)
            {
                HitAge = 0f; Hits++;
                var at = Facing(); if (bursts != null && at != null) bursts.Emit(Burst.Sparks, at.position, reduced ? 3 : 8, Vector3.zero, 1.1f);
            }
            else if (HitAge >= 0f) { HitAge += dt; if (HitAge > HitTime) HitAge = -1f; }
            lastWeak = e.Weak; lastHp = e.Hp;
            float hit = HitAge >= 0f && !reduced ? 1f - HitAge / HitTime : 0f;
            Kick = HitKick * hit;
            for (int i = 0; i < 2; i++)
            {
                if (lens[i] == null) continue;
                bool on = open > 0.05f;
                if (core[i].gameObject.activeSelf != on) core[i].gameObject.SetActive(on);
                if (iris[i].gameObject.activeSelf != on) iris[i].gameObject.SetActive(on);
                lens[i].localScale *= 1f + Kick;
                if (on)
                {
                    float lensR = lens[i].lossyScale.x * 0.5f;
                    core[i].position = lens[i].position + (i == 0 ? -v.Root.forward : v.Root.forward) * lensR * 0.75f;   // proud of the lens on its outer face (the skull faces back, the chest twin forward)
                    float r = lensR + IrisM * open + (reduced ? 0f : IrisPulseM * pulse * open);
                    Circle(iris[i], lens[i], r);
                    iris[i].widthMultiplier = IrisWidth * (1f + (reduced ? 0f : 0.6f * hit));
                }
                bool sh = !reduced && OpenAge >= 0f && OpenAge < ShockTime;
                if (shock[i].gameObject.activeSelf != sh) shock[i].gameObject.SetActive(sh);
                if (sh)
                {
                    float u = OpenAge / ShockTime;
                    Circle(shock[i], lens[i], Mathf.Lerp(ShockFromM, ShockToM, 1f - (1f - u) * (1f - u)));
                    shock[i].widthMultiplier = Mathf.Lerp(2.2f, 0.2f, u);
                }
            }
            coreMat.SetColor(EmissionId, Hot * (1.1f + (reduced ? 0f : 0.5f * pulse * open + 1.2f * hit)));
        }
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Transform Facing()
        {
            var bv = BossView.Live; var t = bv != null && bv.V5View == v ? bv.V5LensFacing() : null;
            return t != null ? t : lens[0];
        }

        // A ring round the lens in the plane it faces (the boss's front and back), pushed a little out of the body.
        void Circle(LineRenderer lr, Transform at, float r)
        {
            var c = at.position; var fwd = v.Root.forward; var right = v.Root.right; var up = Vector3.Cross(fwd, right);
            c += (at == lens[0] ? -fwd : fwd) * 0.4f;
            int n = lr.positionCount;
            for (int k = 0; k < n; k++) { float a = k * Mathf.PI * 2f / n; lr.SetPosition(k, c + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * r); }
        }
    }
}
