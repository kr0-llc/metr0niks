using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // The movement feel layer, ported and adapted from Hardlight's feel code (HlDashFx's twin hot/cool jet-flare streaks and plume,
    // the Dash/AirDash/Jet/Landed cues: dust, plume and ring bursts with a lens kick, trauma shake scaled by the fall,
    // the FOV spring in SoChaseCam, hit-stop) into SailOut's own code. Views only: it reads SoMech's events and state and moves nothing.
    //   dash: ground dust plume + twin trails; air dash: jet plume, hot/cool streaks, speed lines; jump: dust ring, squash and stretch;
    //   jet: plume downward; landing: dust ring, thump, shake and squash by fall speed, a short hold on a hard landing;
    //   footsteps: a small puff, a thud and a nudge on each foot-down, in step with the stride clip.
    public class SoMoveFx : MonoBehaviour
    {
        public SoMech Mech;
        public bool Sound = true;          // procedural thuds and whooshes; automated runs set AudioListener.volume to 0
        public float Gain = 0.5f;

        ParticleSystem dust, plume, sparks;
        TrailRenderer trailA, trailB;
        Material mat;
        SoChaseCam chase;
        Transform body;
        AudioSource src;
        AudioClip thud, step, whoosh, jet;
        float squash, trailT, speedLines, lastPhase;
        bool airDash;
        static readonly Color Hot = new Color(1f, 0.55f, 0.78f), Cool = new Color(0.27f, 0.88f, 1f);

        void Start()
        {
            if (!Mech) Mech = GetComponent<SoMech>();
            if (Mech.View) chase = Mech.View.GetComponent<SoChaseCam>();
            body = Mech.Anim ? Mech.Anim.transform.parent : null;
            mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoBellE.SoftDot() };
            dust = MakePs("dust", 0.7f, 1.1f, new Color(0.62f, 0.58f, 0.55f, 0.55f), 0.05f, false);
            plume = MakePs("plume", 0.25f, 0.5f, new Color(1f, 0.7f, 0.4f, 0.9f), -0.1f, true);
            sparks = MakePs("sparks", 0.2f, 0.5f, new Color(1f, 0.85f, 0.5f, 1f), 1.2f, true);
            var sm = sparks.main; sm.startSize = 0.12f;
            trailA = MakeTrail("dash trail a", Hot, Cool); trailB = MakeTrail("dash trail b", Hot, Cool);
            src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.playOnAwake = false;
            thud = Synth(0.22f, 70f, 0.15f, 6f); step = Synth(0.09f, 95f, 0.2f, 14f); whoosh = Synth(0.4f, 0f, 1f, 3.5f, true); jet = Synth(0.45f, 0f, 1f, 4f, true);
            Mech.OnDash += OnDash; Mech.OnJump += OnJump; Mech.OnLand += OnLand; Mech.OnTurn += OnTurn;
        }

        void OnDestroy()
        {
            if (Mech) { Mech.OnDash -= OnDash; Mech.OnJump -= OnJump; Mech.OnLand -= OnLand; Mech.OnTurn -= OnTurn; }
            if (dust) Destroy(dust.gameObject); if (plume) Destroy(plume.gameObject); if (sparks) Destroy(sparks.gameObject);
            if (trailA) Destroy(trailA.gameObject); if (trailB) Destroy(trailB.gameObject);
        }

        ParticleSystem MakePs(string name, float lifeMin, float lifeMax, Color c, float gravity, bool additive)
        {
            var go = new GameObject("Bell-E " + name);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.playOnAwake = false; main.loop = true; main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax); main.startColor = c; main.gravityModifier = gravity; main.startSize = 1f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(additive ? new Color(1f, 0.4f, 0.15f) : Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (!additive) { var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.5f))); }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (name == "sparks") { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 2f; }
            ps.Play();
            return ps;
        }

        TrailRenderer MakeTrail(string name, Color hot, Color cool)
        {
            var go = new GameObject("Bell-E " + name);
            var tr = go.AddComponent<TrailRenderer>();
            var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoBellE.SoftDot(), color = new Color(3f, 3f, 3f, 1f) };   // HDR tint so the streaks bloom
            tr.sharedMaterial = m; tr.time = 0.5f; tr.widthMultiplier = 0.45f; tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.numCapVertices = 3; tr.emitting = false; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(hot, 0f), new GradientColorKey(cool, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            return tr;
        }

        // ---- procedural sounds (a thump, a footfall, a hiss): no assets needed
        static AudioClip Synth(float len, float hz, float noise, float decay, bool rising = false)
        {
            int n = (int)(44100 * len); var d = new float[n]; uint seed = 12345; float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / 44100f, e = Mathf.Exp(-t * decay) * (rising ? Mathf.Clamp01(t * 12f) : 1f);
                seed = seed * 1664525u + 1013904223u; float nz = ((seed >> 8) / 8388608f - 1f);
                lp += (nz - lp) * (rising ? 0.35f : 0.12f);
                d[i] = ((hz > 0f ? Mathf.Sin(t * hz * 6.2832f * (1f - t)) * (1f - noise) : 0f) + lp * noise) * e;
            }
            var c = AudioClip.Create("bellefx", n, 1, 44100, false); c.SetData(d, 0); return c;
        }
        void Play(AudioClip c, float vol, float pitch = 1f) { if (!Sound || !src || !c) return; src.pitch = pitch; src.PlayOneShot(c, vol * Gain); }

        // ---- bursts
        void Puff(Vector3 at, int n, Vector3 vel, float size, float spread)
        {
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * 0.25f,
                    velocity = vel + Random.insideUnitSphere * spread + Vector3.up * Random.Range(0.2f, 1f),
                    startSize = size * Random.Range(0.7f, 1.4f), startLifetime = Random.Range(0.5f, 1.0f),
                };
                dust.Emit(ep, 1);
            }
        }

        void Ring(Vector3 at, int n, float speed, float size)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 6.2832f + Random.value * 0.4f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                dust.Emit(new ParticleSystem.EmitParams { position = at + dir * 0.7f, velocity = dir * speed * Random.Range(0.6f, 1.1f) + Vector3.up * 0.6f, startSize = size * Random.Range(0.7f, 1.3f), startLifetime = Random.Range(0.5f, 0.9f) }, 1);
            }
        }

        void Jet(Vector3 at, int n, Vector3 dir, float speed, Color c)
        {
            for (int i = 0; i < n; i++)
                plume.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.2f, velocity = dir * speed * Random.Range(0.5f, 1.2f) + Random.insideUnitSphere * 1.2f, startSize = Random.Range(0.5f, 1.1f), startColor = c, startLifetime = Random.Range(0.2f, 0.45f) }, 1);
        }

        void Spark(Vector3 at, int n, Vector3 dir, float speed)
        {
            for (int i = 0; i < n; i++)
                sparks.Emit(new ParticleSystem.EmitParams { position = at, velocity = dir * speed * Random.Range(0.4f, 1f) + Random.insideUnitSphere * speed * 0.35f, startSize = 0.13f, startLifetime = Random.Range(0.2f, 0.5f) }, 1);
        }

        Vector3 Feet => Mech.transform.position + Vector3.up * 0.15f;
        Vector3 Back(Vector3 dir) => Mech.transform.position + Vector3.up * 1.7f - dir * 0.9f;

        // ---- mech events
        void OnDash(Vector3 dir, bool air)
        {
            airDash = air; trailT = 0.9f; speedLines = 1f;
            if (air)
            {
                Jet(Back(dir), 18, -dir, 7f, Hot);
                Spark(Back(dir), 12, -dir, 12f);
                Play(whoosh, 0.7f, 1.25f);
            }
            else
            {
                Puff(Feet - dir * 0.6f, 16, -dir * 3f, 1.7f, 1.6f);
                Ring(Feet, 8, 3f, 1.2f);
                Spark(Feet, 6, -dir + Vector3.up * 0.3f, 8f);
                Play(whoosh, 0.6f, 0.9f); Play(thud, 0.35f, 1.3f);
            }
            trailA.Clear(); trailB.Clear(); trailA.emitting = trailB.emitting = true;
        }

        void OnJump(bool jetBurst)
        {
            if (jetBurst)
            {
                Jet(Mech.transform.position + Vector3.up * 1.3f, 24, Vector3.down, 9f, new Color(1f, 0.65f, 0.3f, 1f));
                Spark(Mech.transform.position + Vector3.up * 1.2f, 12, Vector3.down, 10f);
                Ring(Mech.transform.position, 8, 3f, 1.1f);   // the blast scuffs whatever is below
                Play(jet, 0.6f, 1f);
                squash = -0.1f;
            }
            else
            {
                Ring(Feet, 10, 3.2f, 1.2f);
                Play(thud, 0.4f, 1.4f);
                squash = 0.12f;   // the crouch; the stretch follows as the spring rebounds
            }
        }

        void OnLand(float impact)
        {
            float k = Mathf.Clamp01(impact / 25f);
            Ring(Feet, 10 + (int)(k * 16f), 3f + k * 4f, 1.2f + k * 1.2f);
            if (k > 0.3f) Spark(Feet, 6, Vector3.up, 6f);
            squash = 0.05f + k * 0.2f;
            if (chase) { chase.Shake(0.1f + k * 0.45f, 0.12f + k * 0.15f); chase.Punch(-0.6f - k * 2f, 0f); chase.Fov(-2f * k, 0.2f); if (k > 0.65f) chase.Hold(0.05f); }
            Play(thud, 0.35f + k * 0.6f, 1f - k * 0.2f);
        }

        void OnTurn(bool right) { Puff(Feet, 3, Vector3.zero, 1f, 0.6f); }

        // ---- per frame
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // squash and stretch of the whole body, springing back
            squash = Mathf.Lerp(squash, 0f, 1f - Mathf.Exp(-11f * dt));
            if (body) body.localScale = new Vector3(1f + squash * 0.45f, 1f - squash, 1f + squash * 0.45f);

            // dash trails ride the mech's back for the dash and a fade after
            if (trailT > 0f)
            {
                trailT -= dt;
                var back = -transform.forward;
                var up = Vector3.up * 1.7f; var side = transform.right * 0.55f;
                trailA.transform.position = transform.position + up + side; trailB.transform.position = transform.position + up - side;
                if (trailT <= 0.5f) trailA.emitting = trailB.emitting = false;
                trailA.widthMultiplier = trailB.widthMultiplier = airDash ? 0.5f : 0.3f;
            }
            speedLines = Mathf.MoveTowards(speedLines, 0f, dt * 2.8f);

            // footfalls from the stride clip's own phase: two feet per loop
            if (Mech.Move == SoMove.Ground && !Mech.Dashing && Mech.SpeedNow > 1.5f && Mech.Anim)
            {
                var cur = Mech.Drive != null ? Mech.Drive.Current : null;
                if (cur != null && (cur.Contains("Walk") || cur.Contains("Run")) && cur.EndsWith("loop") || cur != null && cur.Contains("_Loop"))
                {
                    var si = Mech.Anim.GetCurrentAnimatorStateInfo(0);
                    float ph = Mathf.Repeat(si.normalizedTime * 2f, 1f);
                    if (ph < lastPhase && !Mech.Anim.IsInTransition(0))
                    {
                        float run = Mathf.InverseLerp(2f, 8f, Mech.SpeedNow);
                        var side = (Mathf.FloorToInt(si.normalizedTime * 2f) % 2 == 0 ? 1f : -1f) * Mech.transform.right * 0.5f;
                        Puff(Feet + side, 2 + (int)(run * 3f), -Mech.Velocity * 0.1f, 0.9f + run * 0.5f, 0.5f);
                        if (chase) chase.Shake(0.03f + run * 0.05f, 0.07f);
                        Play(step, 0.12f + run * 0.18f, Random.Range(0.9f, 1.1f));
                    }
                    lastPhase = ph;
                }
                else lastPhase = 0f;
            }
        }

        // dash streaks at the edges of the screen
        void OnGUI()
        {
            if (speedLines <= 0.01f || Event.current.type != EventType.Repaint) return;
            var old = GUI.color; var matrix = GUI.matrix;
            var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            float r0 = Screen.height * 0.34f, r1 = Screen.height * 0.62f;
            var rng = new System.Random(7);
            System.Func<float> rnd = () => (float)rng.NextDouble();
            for (int i = 0; i < 26; i++)
            {
                float a = rnd() * 360f, len = (0.25f + 0.75f * rnd()) * (r1 - r0) * 0.7f, off = r0 + rnd() * (r1 - r0);
                GUI.matrix = matrix; GUIUtility.RotateAroundPivot(a, c);
                GUI.color = Color.Lerp(Cool, Hot, rnd()) * new Color(1f, 1f, 1f, speedLines * 0.55f);
                GUI.DrawTexture(new Rect(c.x + off, c.y - 1f, len, 2f), Texture2D.whiteTexture);
            }
            GUI.matrix = matrix; GUI.color = old;
        }
    }
}
