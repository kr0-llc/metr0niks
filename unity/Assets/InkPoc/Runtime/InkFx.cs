using System.Collections.Generic;
using InkPoc.Render;
using UnityEngine;

namespace InkPoc
{
    /// Inked effects: jump-jet fumes, impact and muzzle blobs, and tracer strokes. Every particle is an InkBlob,
    /// a flat colour disc with a ragged dark rim that shrinks as it fades, so effects read as drawn, not glowing.
    public class InkFx : MonoBehaviour
    {
        public static InkFx I { get; private set; }
        ParticleSystem bursts;
        readonly List<(LineRenderer line, float t)> tracers = new List<(LineRenderer, float)>();
        Material strokeMat;

        public static InkFx Create(Transform parent)
        {
            var go = new GameObject("InkFx");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<InkFx>();
            I.bursts = NewSystem(go.transform, "Bursts", InkVolumeFactory.Blob(Color.white * 1.4f), 0f);
            var main = I.bursts.main;
            main.gravityModifier = 0.6f;
            I.strokeMat = InkVolumeFactory.Blob(Color.white * 1.8f, 1f, 0.3f);
            return I;
        }

        public static ParticleSystem NewSystem(Transform parent, string name, Material m, float rate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.maxParticles = 600;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = rate > 0;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.08f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0.85f, 0.4f), new GradientAlphaKey(0f, 1) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            ps.Play();
            return ps;
        }

        /// Pink-hot fumes from a jump-jet nozzle; the nozzle points down, so the cone points down too.
        public static ParticleSystem Fumes(Transform nozzle)
        {
            var ps = NewSystem(nozzle, "Fumes", InkVolumeFactory.Blob(Color.white * 2.2f), 0f);
            ps.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var main = ps.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            var shape = ps.shape;
            shape.enabled = true;
            shape.angle = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startColor = new ParticleSystem.MinMaxGradient(Ink.Pink, Ink.Hex("ff9ccc"));
            main.gravityModifier = -0.3f;
            var col = ps.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Ink.Hex("c8f7ff"), 0.5f), new GradientColorKey(Ink.Hex("e2c3e6"), 1) },
                      new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1) });
            col.color = g;
            return ps;
        }

        public void Burst(Vector3 pos, Vector3 normal, Color color, int count, float size, float speed)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = pos + Random.insideUnitSphere * size * 0.3f;
                p.velocity = (normal + Random.insideUnitSphere * 0.9f).normalized * speed * Random.Range(0.4f, 1f);
                p.startSize = size * Random.Range(0.5f, 1.2f);
                p.startLifetime = Random.Range(0.25f, 0.55f);
                p.startColor = color;
                bursts.Emit(p, 1);
            }
        }

        public void Tracer(Vector3 from, Vector3 to, Color color)
        {
            LineRenderer line = null;
            for (int i = 0; i < tracers.Count; i++)
                if (tracers[i].t <= 0) { line = tracers[i].line; tracers.RemoveAt(i); break; }
            if (line == null)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(transform, false);
                line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = strokeMat;
                line.textureMode = LineTextureMode.Stretch;
                line.numCapVertices = 2;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.widthCurve = AnimationCurve.Linear(0, 0.05f, 1, 0.16f);
            line.startColor = line.endColor = color;
            line.enabled = true;
            tracers.Add((line, 0.07f));
        }

        void Update()
        {
            for (int i = 0; i < tracers.Count; i++)
            {
                var (line, t) = tracers[i];
                if (t <= 0) continue;
                t -= Time.deltaTime;
                var c = line.startColor;
                c.a = Mathf.Clamp01(t / 0.07f);
                line.startColor = line.endColor = c;
                if (t <= 0) line.enabled = false;
                tracers[i] = (line, t);
            }
        }
    }
}
