using UnityEngine;

namespace SailOut
{
    // J-4: the feel of Bell-E's rocket lock, in the view only. Listens to SoBellE's lock events: a lock-on tone when the ring starts, a tone that
    // rises as it closes (steps up inside Good, brightest in Perfect), a grade stamp tick and hit-stop at the release, camera punch, and a ring
    // shockwave where a homed Perfect rocket lands. Reduced effects (SoDroneFx.Reduced) drops hit-stop, shake and the shockwave; the tones stay.
    public class SoLockFx : MonoBehaviour
    {
        public SoBellE Bell;
        public float Gain = 0.5f;
        public static Gradient RocketTrail, PerfectTrail;

        AudioSource src, loop;
        AudioClip lockOn, tick, chime, thunk, hum;
        sealed class Wave { public Transform T; public Material M; public float Age = 9f; public float Size; }
        readonly Wave[] waves = new Wave[4];
        int waveAt; float lastHit = -9f, lastPunch = -9f;
        Mesh quad;

        static Gradient Grad(Color c0, Color c1)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(c0, 0.25f), new GradientColorKey(c1, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static SoLockFx() { RocketTrail = Grad(new Color(1f, 0.55f, 0.2f), new Color(1f, 0.55f, 0.2f) * 0.4f); PerfectTrail = Grad(new Color(0.36f, 0.95f, 1f), new Color(0.2f, 0.5f, 1f) * 0.5f); }

        void Start()
        {
            if (!Bell) Bell = GetComponent<SoBellE>();
            src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.playOnAwake = false;
            loop = gameObject.AddComponent<AudioSource>(); loop.spatialBlend = 0f; loop.playOnAwake = false; loop.loop = true;
            lockOn = Tone(0.18f, 880f, 1320f, 0.35f, 14f); tick = Tone(0.07f, 1500f, 1500f, 0.2f, 40f); chime = Tone(0.5f, 1320f, 1980f, 0.5f, 5f); thunk = Tone(0.16f, 110f, 55f, 0.6f, 14f);
            hum = Tone(0.5f, 440f, 440f, 0.12f, 0f, true);
            loop.clip = hum;
            if (Bell) { Bell.OnLockStart += OnStart; Bell.OnRelease += OnRelease; Bell.OnRocketHit += OnHit; }
            for (int i = 0; i < waves.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(go.GetComponent<Collider>()); go.layer = 2; go.name = "lock shockwave";
                go.SetActive(false);   // unparented: the mech root is scaled
                var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoLockView.RingTexture };
                go.GetComponent<Renderer>().sharedMaterial = m; go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                waves[i] = new Wave { T = go.transform, M = m };
            }
        }

        void OnDestroy()
        {
            if (Bell) { Bell.OnLockStart -= OnStart; Bell.OnRelease -= OnRelease; Bell.OnRocketHit -= OnHit; }
            foreach (var w in waves) if (w != null && w.T) Destroy(w.T.gameObject);
        }

        // A short sine sweep a to b Hz with a soft attack; loop = a seamless hum.
        static AudioClip Tone(float len, float a, float b, float vol, float decay, bool loopable = false)
        {
            int n = (int)(44100 * len); var d = new float[n]; float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, hz = Mathf.Lerp(a, b, t);
                ph += hz * 6.2832f / 44100f;
                float e = loopable ? 1f : Mathf.Exp(-t * len * decay) * Mathf.Clamp01(i / 120f);
                d[i] = (Mathf.Sin(ph) + 0.3f * Mathf.Sin(ph * 2f)) * vol * e;
            }
            if (loopable) { float hz0 = a; int period = Mathf.Max(1, Mathf.RoundToInt(44100f / hz0)); n -= n % period; System.Array.Resize(ref d, n); }
            var c = AudioClip.Create("lockfx", n, 1, 44100, false); c.SetData(d, 0); return c;
        }

        void Play(AudioClip c, float vol, float pitch = 1f) { if (!src || !c) return; src.pitch = pitch; src.PlayOneShot(c, vol * Gain); }
        SoChaseCam Cam => Bell && Bell.View ? Bell.View.GetComponent<SoChaseCam>() : null;

        void OnStart(SoMob m) { Play(lockOn, 0.9f); if (!SoDroneFx.Reduced) { var c = Cam; if (c) c.Punch(0.25f, 0f); } }

        void OnRelease(SoGrade g, SoMob m)
        {
            loop.Stop();
            if (g == SoGrade.Perfect) { Play(chime, 1f); Play(tick, 0.8f, 1.4f); }
            else if (g == SoGrade.Good) Play(tick, 0.9f, 1f);
            else Play(thunk, 0.9f);
            if (SoDroneFx.Reduced) return;
            var c = Cam;
            if (g == SoGrade.Perfect) { SoDroneFx.HitStop(0.05f); if (c) { c.Punch(1.4f, 0f); c.Shake(0.25f, 0.2f); c.Fov(4f, 0.25f); } }
            else if (g == SoGrade.Good && c) c.Punch(0.5f, 0f);
        }

        void OnHit(Vector3 at, bool perfect)
        {
            if (!perfect || Time.time - lastHit < 0.12f) return;
            lastHit = Time.time;
            Play(thunk, 0.6f, 1.6f);
            if (SoDroneFx.Reduced) return;
            var w = waves[waveAt++ % waves.Length]; w.Age = 0f; w.Size = 16f;
            w.T.position = at + Vector3.up * 0.3f; w.T.gameObject.SetActive(true);
            if (Time.time - lastPunch > 0.25f) { lastPunch = Time.time; var c = Cam; if (c) { c.Punch(1.1f, 0f); c.Shake(0.35f, 0.25f); } }
        }

        void Update()
        {
            if (!Bell) return;
            // the rising tone while the ring closes
            if (Bell.Locking)
            {
                float t = Bell.LockT;
                if (!loop.isPlaying) loop.Play();
                var g = SoLockRules.Grade(t);
                loop.pitch = Mathf.Lerp(0.8f, 2.0f, Mathf.Clamp01(t / SoLockRules.Window)) * (g == SoGrade.Perfect ? 1.25f : 1f);
                loop.volume = Mathf.Clamp01(0.15f + t * 0.35f) * Gain * (g == SoGrade.Perfect ? 1.4f : 1f);
            }
            else if (loop.isPlaying) loop.Stop();
            var cam = Camera.main;
            foreach (var w in waves)
            {
                if (w == null || w.Age >= 9f) continue;
                w.Age += Time.deltaTime;
                float k = w.Age / 0.35f;
                if (k >= 1f) { w.T.gameObject.SetActive(false); w.Age = 9f; continue; }
                float sz = w.Size * (1f - (1f - k) * (1f - k));
                w.T.localScale = Vector3.one * sz;
                if (cam) w.T.rotation = Quaternion.LookRotation(w.T.position - cam.transform.position);
                w.M.color = new Color(0.5f, 0.95f, 1f, (1f - k) * 0.9f);
            }
        }
    }
}
