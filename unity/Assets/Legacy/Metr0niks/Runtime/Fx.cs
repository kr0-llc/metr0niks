using Metr0niks.Micro;
using Metr0niks.Sim;
using UnityEngine;

namespace Metr0niks
{
    // Particles for sim events: sparks, smoke and debris cubes. Presentation only.
    public sealed class Fx : MonoBehaviour
    {
        ParticleSystem sparks, smoke, debris;
        public float Amount = 1;   // looks can thin or thicken the particles
        public MicroDebris Micro;  // Grime Micro: breakup as pooled micro cubes instead of the debris particles
        public bool MicroOn;

        public void Init(Material cubeMat)
        {
            var unlit = ParticleMat(true);
            var alpha = ParticleMat(false);

            sparks = Make("sparks", unlit, null, .35f, 0);
            var r = sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .05f; r.lengthScale = 1.5f;
            smoke = Make("smoke", alpha, null, 1.2f, -.4f);
            var sizeOverLife = smoke.sizeOverLifetime; sizeOverLife.enabled = true; sizeOverLife.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 2.2f));
            var col = smoke.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(.55f, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            debris = Make("debris", cubeMat, MeshKit.Cube, 1.6f, 1);
            var c = debris.collision; c.enabled = true; c.type = ParticleSystemCollisionType.Planes; c.AddPlane(transform); c.dampen = .5f; c.bounce = .3f; c.lifetimeLoss = 0;
            var rot = debris.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = new ParticleSystem.MinMaxCurve(-6, 6); rot.y = new ParticleSystem.MinMaxCurve(-6, 6);
            debris.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Local;
        }

        ParticleSystem Make(string name, Material m, Mesh mesh, float life, float gravity)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.maxParticles = 4000; main.startLifetime = life; main.gravityModifier = gravity; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0; main.startSize3D = mesh != null;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m;
            if (mesh != null) { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = mesh; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            ps.Play();
            return ps;
        }

        public static Material ParticleMat(bool additive, float soft = 1)
        {
            var m = new Material(Shader.Find("Metr0niks/Particle"));
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_Soft", soft);
            return m;
        }

        static Texture2D SoftDot()
        {
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(16, 16)) / 16f;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d)));
            }
            t.Apply(); return t;
        }

        public void Sparks(Vector3 p, int n, Color c)
        {
            n = Mathf.CeilToInt(n * Amount);
            var e = new ParticleSystem.EmitParams { position = p, startColor = c * 1.6f, applyShapeToPosition = false };
            for (int i = 0; i < n; i++) { e.velocity = Random.insideUnitSphere * 6 + Vector3.up * 2; e.startSize = Random.Range(.05f, .12f); e.startLifetime = Random.Range(.15f, .4f); sparks.Emit(e, 1); }
        }

        public void Smoke(Vector3 p, int n, Color c)
        {
            n = Mathf.CeilToInt(n * Amount);
            var e = new ParticleSystem.EmitParams { startColor = c };
            for (int i = 0; i < n; i++) { e.position = p + Random.insideUnitSphere * .3f; e.velocity = Random.insideUnitSphere * .6f + Vector3.up * .5f; e.startSize = Random.Range(.4f, .8f); e.startLifetime = Random.Range(.8f, 1.6f); smoke.Emit(e, 1); }
        }

        void LateUpdate() { if (MicroOn && Micro != null) Micro.Draw(Time.time); }

        // A destroyed cell: up to 24 micro cubes from the cell's own hash
        public void CellBreak(Vector3 unityPos, int n, Color c)
        {
            if (!MicroOn) { Debris(unityPos, n, c); return; }
            var s = Coords.Sim(unityPos);
            Micro.Spawn(Mathf.FloorToInt(s.x), Mathf.FloorToInt(s.y), Mathf.FloorToInt(Mathf.Max(0, s.z)), c, Mathf.Min(24, n * 6), Time.time);
        }

        // A collapse landing: about 200 micro cubes around the touchdown
        public void CollapseLand(Vector3 unityPos, Color c)
        {
            if (!MicroOn) return;
            var s = Coords.Sim(unityPos); int cx = Mathf.FloorToInt(s.x), cy = Mathf.FloorToInt(s.y), left = 200;
            for (int k = 0; left > 0; k++)
            {
                uint h = MicroGrid.Hash(cx + k, cy - k, 9);
                int n = Mathf.Min(24, left); left -= n;
                Micro.Spawn(cx + (int)(h & 3) - 1, cy + (int)((h >> 2) & 3) - 1, 0, c, n, Time.time);
            }
        }

        public void Debris(Vector3 p, int n, Color c)
        {
            var e = new ParticleSystem.EmitParams { startColor = c };
            for (int i = 0; i < n; i++)
            {
                e.position = p + Random.insideUnitSphere * .3f;
                e.velocity = new Vector3(Random.Range(-3f, 3f), Random.Range(2f, 6f), Random.Range(-3f, 3f));
                float s = Random.Range(.12f, .3f); e.startSize3D = new Vector3(s, s, s); e.startLifetime = Random.Range(1f, 2.2f);
                e.rotation3D = Random.insideUnitSphere * 180;
                debris.Emit(e, 1);
            }
        }
    }
}
