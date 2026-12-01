using UnityEngine;

namespace SailOut
{
    // J-1: the Orb_01 drone's feedback, view only. Reads nothing from the rules and changes none: SoDrone and SoDrones call in with where and how hard.
    // One pooled set (sparks particle system, 8 point lights, 8 tracer lines, 24 debris cubes), built once, no per-frame allocation.
    // Hit-stop is a 50 ms Time.timeScale dip in real time that never stacks (0.3 s cooldown). Reduced = true drops hit-stop, shake and debris.
    public class SoDroneFx : MonoBehaviour
    {
        public static bool Reduced;   // set from PlayerPrefs "so.reducedfx" when the pool is built
        static SoDroneFx inst;
        public static SoDroneFx Get()
        {
            if (!inst) { inst = FindFirstObjectByType<SoDroneFx>(); if (!inst) inst = new GameObject("Drone fx").AddComponent<SoDroneFx>(); inst.Build(); }
            return inst;
        }

        // Audio hook: a soft hum that rises with the tell (k 0..1) and a whine on a hit. A no-op until the audio slice; automated runs stay muted.
        public static System.Action<SoDrone, float> HumHook;
        public static void Hum(SoDrone d, float k) { HumHook?.Invoke(d, k); }

        static readonly Color Pink = new Color(1f, 0.25f, 0.6f), Hot = new Color(1f, 0.75f, 0.9f);

        bool built;
        ParticleSystem sparks;
        Material fxMat, debrisMat;

        class Lamp { public Light L; public float T, Life, Peak; }
        Lamp[] lamps; int lampAt;
        class Line { public LineRenderer R; public float T; }
        Line[] lines; int lineAt;
        class Chunk { public Transform T; public Renderer R; public Material M; public Vector3 Vel, Spin; public float Age, Life, Size; public bool Live; }
        Chunk[] chunks; int chunkAt;
        readonly RaycastHit[] none = new RaycastHit[1];

        // hit-stop
        float stopEnd = -1f, stopCool, savedScale = 1f;
        const float StopScale = 0.03f;

        void Build()
        {
            if (built) return;
            built = true; Reduced = PlayerPrefs.GetInt("so.reducedfx", 0) == 1;
            var sh = Shader.Find("Sprites/Default");
            fxMat = new Material(sh) { mainTexture = SoBellE.SoftDot() };
            debrisMat = new Material(sh);

            var go = new GameObject("sparks"); go.transform.SetParent(transform, false);
            sparks = go.AddComponent<ParticleSystem>();
            var main = sparks.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.3f; main.startSpeed = 0f; main.startSize = 0.3f; main.gravityModifier = 0.6f; main.maxParticles = 300;
            var em = sparks.emission; em.enabled = false;
            var shape = sparks.shape; shape.enabled = false;
            var col = sparks.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Pink, 0.45f), new GradientColorKey(new Color(0.4f, 0.05f, 0.25f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = fxMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 2.5f;

            lamps = new Lamp[8];
            for (int i = 0; i < lamps.Length; i++)
            {
                var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(transform, false);
                l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false;
                lamps[i] = new Lamp { L = l };
            }
            lines = new Line[8];
            for (int i = 0; i < lines.Length; i++)
            {
                var lg = new GameObject("tracer"); lg.transform.SetParent(transform, false);
                var lr = lg.AddComponent<LineRenderer>();
                lr.positionCount = 2; lr.material = fxMat; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.widthMultiplier = 0.35f; lr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.1f); lr.numCapVertices = 2; lr.enabled = false;
                lines[i] = new Line { R = lr };
            }
            chunks = new Chunk[24];
            for (int i = 0; i < chunks.Length; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(c.GetComponent<Collider>());
                c.name = "debris"; c.transform.SetParent(transform, false); c.layer = 2;
                var rr = c.GetComponent<Renderer>(); rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = new Material(debrisMat); rr.sharedMaterial = m;
                c.SetActive(false);
                chunks[i] = new Chunk { T = c.transform, R = rr, M = m };
            }
        }

        // ---------------------------------------------------------------- effects

        // A hit: a few sparks thrown back along the hit side and a small light. dir = where the hit pushed (world).
        public void Hit(Vector3 at, Vector3 dir, float dmg)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(dmg * 0.3f), 3, 9);
            Burst(at, dir, n, 8f, 0.35f, 0.25f);
            Glow(at, Hot, 5f, 2.5f, 0.12f);
        }

        // The 0.45 s tell: call every frame with k = 0..1; emits a few sparks that fly in to the muzzle and a faint glow. dt-paced.
        float chargeAcc;
        public void Charge(Vector3 muzzle, float k, float dt)
        {
            chargeAcc += dt * (18f + 30f * k);
            while (chargeAcc >= 1f)
            {
                chargeAcc -= 1f;
                var d = Random.onUnitSphere;
                var ep = new ParticleSystem.EmitParams
                {
                    position = muzzle + d * Mathf.Lerp(1.1f, 0.5f, k), velocity = -d * Mathf.Lerp(5f, 9f, k),
                    startLifetime = 0.12f, startSize = Mathf.Lerp(0.12f, 0.28f, k), startColor = Color.Lerp(Pink, Color.white, k)
                };
                sparks.Emit(ep, 1);
            }
        }

        // One orb shot: a flash, a burst down the barrel and a short pink tracer.
        public void Muzzle(Vector3 at, Vector3 dir)
        {
            Burst(at, dir, 8, 14f, 0.5f, 0.18f);
            Glow(at + dir * 0.5f, Pink, 9f, 4f, 0.1f);
            var ln = lines[lineAt++ % lines.Length];
            ln.T = 0.09f; ln.R.enabled = true;
            ln.R.SetPosition(0, at); ln.R.SetPosition(1, at + dir * 7f);
            ln.R.startColor = Color.white; ln.R.endColor = Pink;
        }

        // An orb hits the level (normal = surface) or Bell-E (normal = back toward the shooter).
        public void Impact(Vector3 at, Vector3 normal, bool mech)
        {
            Burst(at, normal, mech ? 12 : 8, mech ? 10f : 12f, 0.4f, 0.22f);
            Glow(at + normal * 0.3f, mech ? Hot : Pink, mech ? 9f : 6f, mech ? 4f : 3f, 0.14f);
        }

        // The pop: a big flash, a burst of sparks and chunks of the drone falling and fading in 1.5 s. vel = its fall speed at the end.
        public void Death(Vector3 at, Vector3 vel)
        {
            Burst(at, Vector3.up, 30, 14f, 0.8f, 0.5f);
            Glow(at, Hot, 16f, 8f, 0.35f);
            int n = Reduced ? 6 : 14;
            for (int i = 0; i < n; i++)
            {
                var c = chunks[chunkAt++ % chunks.Length];
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.8f + 0.2f;
                c.Size = Random.Range(0.2f, 0.55f);
                c.T.position = at + d * 0.4f; c.T.rotation = Random.rotation; c.T.localScale = new Vector3(c.Size, c.Size * Random.Range(0.5f, 1f), c.Size * Random.Range(0.6f, 1.2f));
                c.Vel = d * Random.Range(5f, 12f) + vel * 0.4f; c.Spin = Random.insideUnitSphere * 540f;
                c.Age = 0f; c.Life = Random.Range(1.2f, 1.5f); c.Live = true; c.T.gameObject.SetActive(true);
            }
        }

        // Bell-E is hit: the chase camera kicks, scaled by the damage and capped.
        public static void CameraKick(SoChaseCam ch, float amount)
        {
            if (!ch) return;
            float k = Mathf.Clamp01(amount / 25f);
            ch.Punch(Mathf.Min(0.3f + 1.5f * k, 2f), Random.Range(-0.3f, 0.3f) * (0.4f + k));
            if (!Reduced) ch.Shake(Mathf.Min(0.08f + 0.2f * k, 0.3f), 0.15f);
        }

        public static void HitStop(float seconds)
        {
            if (Reduced) return;
            var f = Get();
            if (f.stopEnd > 0f || Time.unscaledTime < f.stopCool || Time.timeScale < 0.99f) return;
            f.savedScale = Time.timeScale; Time.timeScale = StopScale;
            f.stopEnd = Time.unscaledTime + Mathf.Clamp(seconds, 0.02f, 0.06f);
        }

        void EndStop()
        {
            if (stopEnd < 0f) return;
            if (Mathf.Approximately(Time.timeScale, StopScale)) Time.timeScale = savedScale;
            stopEnd = -1f; stopCool = Time.unscaledTime + 0.3f;
        }

        void OnDisable() { EndStop(); }

        // ---------------------------------------------------------------- pool plumbing

        void Burst(Vector3 at, Vector3 dir, int n, float speed, float size, float life)
        {
            if (Reduced) n = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                var v = (dir.normalized * 0.7f + Random.onUnitSphere * 0.6f).normalized * speed * Random.Range(0.5f, 1f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = at, velocity = v, startLifetime = life * Random.Range(0.6f, 1f), startSize = size * Random.Range(0.5f, 1f),
                    startColor = Color.Lerp(Pink, Color.white, Random.value * 0.6f)
                };
                sparks.Emit(ep, 1);
            }
        }

        void Glow(Vector3 at, Color c, float peak, float range, float life)
        {
            var l = lamps[lampAt++ % lamps.Length];
            l.L.transform.position = at; l.L.color = c; l.L.range = range * 1.6f; l.Peak = peak; l.Life = life; l.T = 0f; l.L.intensity = peak; l.L.enabled = true;
        }

        [Unity.Pipeline.MethodReload.MethodReload] void Update()
        {
            if (!built) return;
            float dt = Time.deltaTime;
            if (stopEnd > 0f && Time.unscaledTime >= stopEnd) EndStop();
            foreach (var l in lamps)
            {
                if (!l.L.enabled) continue;
                l.T += dt;
                float k = 1f - l.T / l.Life;
                if (k <= 0f) l.L.enabled = false; else l.L.intensity = l.Peak * k * k;
            }
            foreach (var ln in lines)
            {
                if (!ln.R.enabled) continue;
                ln.T -= dt;
                if (ln.T <= 0f) { ln.R.enabled = false; continue; }
                float a = ln.T / 0.09f;
                ln.R.startColor = new Color(1f, 1f, 1f, a); ln.R.endColor = new Color(1f, 0.25f, 0.6f, 0f);
            }
            foreach (var c in chunks)
            {
                if (!c.Live) continue;
                c.Age += dt;
                if (c.Age >= c.Life) { c.Live = false; c.T.gameObject.SetActive(false); continue; }
                c.Vel.y -= 24f * dt;
                var p = c.T.position; var step = c.Vel * dt; float len = step.magnitude;
                if (len > 0f && Physics.RaycastNonAlloc(p, step / len, none, len + c.Size * 0.4f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore) > 0)
                {
                    var h = none[0];
                    c.Vel = Vector3.Reflect(c.Vel, h.normal) * 0.35f; c.Spin *= 0.5f; p = h.point + h.normal * c.Size * 0.4f;
                }
                else p += step;
                c.T.position = p; c.T.Rotate(c.Spin * dt, Space.Self);
                float k = c.Age / c.Life;
                var col = Color.Lerp(Hot, new Color(0.22f, 0.18f, 0.22f), Mathf.Clamp01(k * 3f)); col.a = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
                c.M.color = col;
            }
        }
    }
}
