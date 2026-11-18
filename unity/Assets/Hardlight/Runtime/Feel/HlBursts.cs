using System.Collections.Generic;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.Rendering;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // Every burst in the feel layer, from four pooled particle systems (no per-event allocation):
    //   shards: opaque inked chunks (Hardlight/Shard; the ink pass outlines them), tumbling under gravity, shrinking out
    //   puffs:  Hardlight.Ink's ink blobs for dust and steam, eaten in from the ragged edge as they fade
    //   streaks: stretched hot strokes for sparks and muzzle flashes
    //   glows:  one-frame neon flares (drone shots, jets)
    // plus inked crack edges: jagged ink strokes drawn round a broken chunk's hole on what still stands.
    public sealed class HlBursts : MonoBehaviour
    {
        public const int MaxShards = 900, MaxPuffs = 700, MaxStreaks = 400, MaxEdges = 48;
        ParticleSystem shards, puffs, streaks, glows, charges;
        uint rng = 0xA5A5A5u;
        public float Scale = 1f;          // 0.6 with reduced effects (fewer particles, never bigger)

        static readonly Color Slate = HlPalette.Hex("5d6080"), SlateLight = HlPalette.Hex("9a9cb8"), Ink = HlPalette.Hex("1a1626"),
            Dust = HlPalette.Hex("8a86a6"), DustDark = HlPalette.Hex("5a5678"), Spark = HlPalette.Hex("fff1d8"), Pink = Brand.Pink,
            Cyan = HlPalette.Hex("44e0ff");

        public void Init()
        {
            var cube = PrimitiveMeshes.Get(PrimitiveType.Cube);
            var shardMat = new Material(HlPalette.Shard) { name = "hl shard", enableInstancing = true };
            shards = Make("shards", MaxShards, shardMat, ParticleSystemRenderMode.Mesh, cube, 1f);
            var main = shards.main; main.gravityModifier = 1.6f;
            var sol = shards.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.7f, 0.9f), new Keyframe(1, 0)));
            var rot = shards.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f); rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f); rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var col = shards.collision; col.enabled = true; col.type = ParticleSystemCollisionType.Planes; col.dampen = 0.5f; col.bounce = 0.25f; col.lifetimeLoss = 0f;
            col.AddPlane(new GameObject("shard floor").transform); col.GetPlane(0).SetParent(transform, false);

            puffs = Make("puffs", MaxPuffs, InkVolumeFactory.Blob(Color.white, 0f, 0.1f), ParticleSystemRenderMode.Billboard, null, 0f);
            var pm = puffs.main; pm.gravityModifier = -0.05f;
            var psol = puffs.sizeOverLifetime; psol.enabled = true; psol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1, 1.25f)));
            var pcol = puffs.colorOverLifetime; pcol.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0, 1) });
            pcol.color = g;
            var vel = puffs.limitVelocityOverLifetime; vel.enabled = true; vel.limit = 1.5f; vel.dampen = 0.12f;

            streaks = Make("streaks", MaxStreaks, InkVolumeFactory.Blob(Color.white * 2.4f, 1f, 0.1f), ParticleSystemRenderMode.Stretch, null, 0f);
            var sr = streaks.GetComponent<ParticleSystemRenderer>(); sr.velocityScale = 0.035f; sr.lengthScale = 1.5f;
            var sm = streaks.main; sm.gravityModifier = 0.8f;
            var ssol = streaks.sizeOverLifetime; ssol.enabled = true; ssol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));

            glows = Make("glows", 200, InkVolumeFactory.Blob(Color.white * 3f, 0f, 0.08f), ParticleSystemRenderMode.Billboard, null, 0f);
            // a drone's wind-up: a red glow that swells for the tell's length, then blinks out as the orb leaves
            charges = Make("charges", 64, InkVolumeFactory.Blob(Color.white * 3.5f, 0f, 0.12f), ParticleSystemRenderMode.Billboard, null, 0f);
            var csol = charges.sizeOverLifetime; csol.enabled = true; csol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.25f), new Keyframe(0.85f, 1f), new Keyframe(1, 1.3f)));
            var gsol = glows.sizeOverLifetime; gsol.enabled = true; gsol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1.3f), new Keyframe(1, 0)));
        }

        ParticleSystem Make(string name, int max, Material mat, ParticleSystemRenderMode mode, Mesh mesh, float shadow)
        {
            var go = new GameObject("fx " + name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.startLifetime = 1f; main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = mode;
            if (mesh != null) { r.mesh = mesh; r.alignment = ParticleSystemRenderSpace.World; }
            r.shadowCastingMode = shadow > 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffff) / 65535f; }
        float S() => R() * 2f - 1f;
        Vector3 Sphere() { var v = new Vector3(S(), S(), S()); return v.sqrMagnitude < 1e-4f ? Vector3.up : v.normalized; }

        int N(int count) => Mathf.Max(1, Mathf.RoundToInt(count * Scale));

        // Floor height for the shard bounce plane: the caller passes the ground under the burst.
        public void Floor(float y) { var c = shards.collision; c.GetPlane(0).position = new Vector3(0, y + 0.1f, 0); }

        public void Emit(Burst kind, Vector3 at, int count, Vector3 dir, float size = 1f, Color? tint = null)
        {
            if (shards == null) return;
            var p = new ParticleSystem.EmitParams();
            switch (kind)
            {
                case Burst.Chips:
                    for (int i = 0, n = N(count); i < n; i++)
                    {
                        p.position = at + Sphere() * 0.3f; p.velocity = (dir * -6f + Sphere() * 6f + Vector3.up * 4f);
                        p.startSize = 0.25f + R() * 0.35f; p.startLifetime = 0.6f + R() * 0.4f; p.startColor = R() < 0.5f ? Slate : Ink;
                        p.rotation3D = Sphere() * 180f; shards.Emit(p, 1);
                    }
                    p = default; p.position = at; p.velocity = Vector3.up * 0.8f + dir * -1f; p.startSize = 1.1f; p.startLifetime = 0.45f; p.startColor = Dust; puffs.Emit(p, 1);
                    break;
                case Burst.Sparks:
                    for (int i = 0, n = N(count); i < n; i++)
                    {
                        p.position = at; p.velocity = (dir * -14f + Sphere() * 12f); p.startSize = 0.28f; p.startLifetime = 0.12f + R() * 0.12f;
                        p.startColor = R() < 0.35f ? HlPalette.GovGlow : Spark; streaks.Emit(p, 1);
                    }
                    break;
                case Burst.Kill:
                    {
                        var c = tint ?? HlPalette.GovRed;
                        for (int i = 0, n = N(count); i < n; i++)
                        {
                            p.position = at + Sphere() * size * 0.8f; p.velocity = Sphere() * (8f + R() * 10f) + Vector3.up * 8f;
                            p.startSize = (0.4f + R() * 0.9f) * size; p.startLifetime = 1.1f + R() * 0.8f; p.startColor = R() < 0.55f ? c : (R() < 0.5f ? HlPalette.GovDark : Ink);
                            p.rotation3D = Sphere() * 180f; shards.Emit(p, 1);
                        }
                        p = default;
                        for (int i = 0; i < N(8); i++) { p.position = at + Sphere() * size; p.velocity = Sphere() * 3f + Vector3.up * 2f; p.startSize = (3f + R() * 3f) * size; p.startLifetime = 0.9f + R() * 0.6f; p.startColor = R() < 0.5f ? Dust : DustDark; puffs.Emit(p, 1); }
                        p = default; p.position = at; p.startSize = 7f * size; p.startLifetime = 0.16f; p.startColor = HlPalette.GovGlow; glows.Emit(p, 1);
                        for (int i = 0; i < N(14); i++) { p.position = at; p.velocity = Sphere() * 26f; p.startSize = 0.4f; p.startLifetime = 0.2f + R() * 0.15f; p.startColor = Spark; streaks.Emit(p, 1); }
                    }
                    break;
                case Burst.Shards:
                    for (int i = 0, n = N(count); i < n; i++)
                    {
                        p.position = at + Sphere() * size; p.velocity = Sphere() * (5f + R() * 9f) + Vector3.up * 5f + dir * 6f;
                        p.startSize = (0.35f + R() * 1.1f) * Mathf.Min(1.6f, 0.6f + size * 0.25f); p.startLifetime = 1.0f + R() * 1.0f;
                        p.startColor = R() < 0.4f ? SlateLight : R() < 0.6f ? Slate : Ink; p.rotation3D = Sphere() * 180f; shards.Emit(p, 1);
                    }
                    p = default;
                    for (int i = 0; i < N(count / 3 + 2); i++) { p.position = at + Sphere() * size; p.velocity = Sphere() * 2.5f + Vector3.up; p.startSize = 2.5f + R() * 3f; p.startLifetime = 0.8f + R() * 0.8f; p.startColor = R() < 0.6f ? Dust : DustDark; puffs.Emit(p, 1); }
                    break;
                case Burst.Dust:
                    for (int i = 0, n = N(count); i < n; i++)
                    {
                        p.position = at + new Vector3(S() * size, R() * 0.5f, S() * size); p.velocity = new Vector3(S(), 0.6f + R(), S()) * 1.6f + dir * 3f;
                        p.startSize = 1.6f + R() * 2.2f; p.startLifetime = 0.8f + R() * 0.9f; p.startColor = R() < 0.6f ? Dust : DustDark; puffs.Emit(p, 1);
                    }
                    break;
                case Burst.DustRing:
                    for (int i = 0, n = N(count); i < n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n + R() * 0.3f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        p.position = at + d * size * 0.6f + Vector3.up * 0.4f; p.velocity = d * (7f + R() * 6f) * Mathf.Max(0.7f, size * 0.3f) + Vector3.up * R() * 1.5f;
                        p.startSize = 2.2f + R() * 2.5f; p.startLifetime = 0.9f + R() * 0.7f; p.startColor = R() < 0.6f ? Dust : DustDark; puffs.Emit(p, 1);
                    }
                    for (int i = 0; i < N(count / 4); i++)
                    {
                        p.position = at + Sphere() * size * 0.5f + Vector3.up; p.velocity = Sphere() * 6f + Vector3.up * 6f; p.startSize = 0.3f + R() * 0.5f;
                        p.startLifetime = 0.8f + R() * 0.5f; p.startColor = R() < 0.5f ? Slate : Ink; p.rotation3D = Sphere() * 180f; shards.Emit(p, 1);
                    }
                    break;
                case Burst.Muzzle:
                    p.position = at; p.startSize = 1.3f; p.startLifetime = 0.05f; p.startColor = Spark; glows.Emit(p, 1);
                    break;
                case Burst.RedCharge:
                    p.position = at; p.startSize = 4.2f; p.startLifetime = size; p.startColor = HlPalette.GovGlow; charges.Emit(p, 1);
                    for (int i = 0; i < N(8); i++)
                    {
                        var o = Sphere() * 4f; p.position = at + o; p.velocity = -o / Mathf.Max(0.15f, size * 0.8f);
                        p.startSize = 0.3f; p.startLifetime = size * 0.8f; p.startColor = HlPalette.GovGlow; streaks.Emit(p, 1);
                    }
                    break;
                case Burst.RedFlare:
                    p.position = at; p.startSize = 2.2f; p.startLifetime = 0.09f; p.startColor = HlPalette.GovGlow; glows.Emit(p, 1);
                    break;
                case Burst.Steam:
                    for (int i = 0, n = N(count); i < n; i++)
                    {
                        p.position = at + Sphere() * 1.2f; p.velocity = Vector3.up * (3f + R() * 3f) + Sphere() * 1.5f; p.startSize = 1.2f + R() * 1.6f;
                        p.startLifetime = 0.7f + R() * 0.6f; p.startColor = new Color(0.9f, 0.9f, 0.97f); puffs.Emit(p, 1);
                    }
                    break;
                case Burst.Jet:
                    for (int i = 0, n = N(count); i < n; i++)
                    {
                        p.position = at + Sphere() * 0.6f; p.velocity = Vector3.down * (10f + R() * 6f) + Sphere() * 2f; p.startSize = 1.4f + R() * 1.4f;
                        p.startLifetime = 0.35f + R() * 0.3f; p.startColor = (R() < 0.5f ? Pink : Cyan) * 1.6f; puffs.Emit(p, 1);
                    }
                    break;
            }
        }

        // ---- inked crack edges round a broken chunk: jagged ink strokes on the faces of what still stands next to it

        readonly List<(LineRenderer lr, float t)> edges = new List<(LineRenderer, float)>();
        readonly Stack<LineRenderer> freeEdges = new Stack<LineRenderer>();
        Material edgeMat;
        readonly List<Vector3> pts = new List<Vector3>(64);
        public const float EdgeLife = 9f;

        public void CrackEdge(Hardlight.Sim.District d, Hardlight.Sim.Chunk c)
        {
            if (edgeMat == null) { edgeMat = new Material(HlPalette.Neon) { name = "hl crack edge" }; edgeMat.SetColor("_Back", Ink); edgeMat.SetFloat("_Intensity", 1f); edgeMat.SetFloat("_Hum", 0f); }
            // the four vertical edges and the top and bottom rims of the hole, kept where a solid voxel borders it
            int x0 = c.MinX - 1, x1 = c.MaxX + 1, y0 = c.MinY, y1 = c.MaxY + 1, z0 = c.MinZ - 1, z1 = c.MaxZ + 1;
            for (int side = 0; side < 4; side++)
            {
                for (int level = 0; level < 2; level++)
                {
                    pts.Clear();
                    int y = level == 0 ? y0 : y1;
                    int len = side < 2 ? (x1 - x0) : (z1 - z0);
                    for (int s = 0; s <= len; s++)
                    {
                        int x = side < 2 ? x0 + s : (side == 2 ? x0 : x1), z = side < 2 ? (side == 0 ? z0 : z1) : z0 + s;
                        int sy = level == 0 ? y - 1 : y;
                        bool solid = d.Solid(x, sy, z) || d.Solid(x, sy, side < 2 ? (side == 0 ? z0 + 1 : z1 - 1) : z) || d.Solid(side >= 2 ? (side == 2 ? x0 + 1 : x1 - 1) : x, sy, z);
                        if (solid) pts.Add(new Vector3(x + 0.5f + S() * 0.35f, y + S() * 0.45f, z + 0.5f + S() * 0.35f));
                        else Flush();
                    }
                    Flush();
                }
            }
        }

        void Flush()
        {
            if (pts.Count >= 3)
            {
                if (edges.Count >= MaxEdges) { var (old, _) = edges[0]; edges.RemoveAt(0); freeEdges.Push(old); }
                var lr = freeEdges.Count > 0 ? freeEdges.Pop() : NewEdge();
                lr.gameObject.SetActive(true);
                lr.positionCount = pts.Count;
                for (int i = 0; i < pts.Count; i++) lr.SetPosition(i, pts[i]);
                lr.widthMultiplier = 0.42f;
                edges.Add((lr, EdgeLife));
            }
            pts.Clear();
        }

        LineRenderer NewEdge()
        {
            var lr = new GameObject("crack edge").AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false);
            lr.sharedMaterial = edgeMat; lr.useWorldSpace = true; lr.generateLightingData = true;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.numCapVertices = 2;
            lr.widthCurve = new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(0.6f, 0.6f), new Keyframe(1, 0.3f));
            lr.startColor = lr.endColor = Ink;
            return lr;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = edges.Count - 1; i >= 0; i--)
            {
                var (lr, t) = edges[i]; t -= dt;
                if (t <= 0) { lr.gameObject.SetActive(false); edges.RemoveAt(i); freeEdges.Push(lr); continue; }
                lr.widthMultiplier = 0.42f * Mathf.Clamp01(t / 1.5f);
                edges[i] = (lr, t);
            }
        }

        public void Clear()
        {
            if (shards == null) return;
            shards.Clear(); puffs.Clear(); streaks.Clear(); glows.Clear(); charges.Clear();
            foreach (var (lr, _) in edges) { lr.gameObject.SetActive(false); freeEdges.Push(lr); }
            edges.Clear();
        }

        // ---- the lens path (release pass 2026-11-18, playtester finding 3): at the boss's leap or a collapse the chase camera ended up inside a
        // cloud of debris cubes at the moment of death, with no read on what hit the mech. Debris and dust between the lens and the pilot's mech
        // are dropped each frame, so the mech and the threat stay in sight. View only: the particles are cosmetic.
        public const float LensClear = 2.2f;   // metres round the lens-to-mech line (plus the particle's own half size)
        ParticleSystem.Particle[] lensBuf;

        /// True when a particle of this size at p sits on the line from the lens to the focus (the mech), between the two.
        public static bool InLensPath(Vector3 p, float size, Vector3 cam, Vector3 focus)
        {
            var d = focus - cam; float len2 = d.sqrMagnitude;
            if (len2 < 1e-4f) return false;
            float t = Vector3.Dot(p - cam, d) / len2;
            if (t < 0f || t > 1f) return false;
            float r = LensClear + size * 0.5f;
            return (cam + d * t - p).sqrMagnitude <= r * r;
        }

        /// Drops the shards and dust puffs on the lens path; the count dropped (tests). No allocation after the first call.
        public int ClearLens(Vector3 cam, Vector3 focus)
        {
            if (shards == null) return 0;
            return ClearLens(shards, cam, focus) + ClearLens(puffs, cam, focus);
        }

        int ClearLens(ParticleSystem ps, Vector3 cam, Vector3 focus)
        {
            int n = ps.particleCount; if (n == 0) return 0;
            if (lensBuf == null || lensBuf.Length < MaxShards || lensBuf.Length < MaxPuffs) lensBuf = new ParticleSystem.Particle[Mathf.Max(MaxShards, MaxPuffs)];
            n = ps.GetParticles(lensBuf);
            int dropped = 0;
            for (int i = 0; i < n; i++)
                if (lensBuf[i].remainingLifetime > 0f && InLensPath(lensBuf[i].position, lensBuf[i].GetCurrentSize(ps), cam, focus)) { lensBuf[i].remainingLifetime = 0f; dropped++; }
            if (dropped > 0) ps.SetParticles(lensBuf, n);
            return dropped;
        }

        public int LiveParticles => shards == null ? 0 : shards.particleCount + puffs.particleCount + streaks.particleCount + glows.particleCount + charges.particleCount;
    }
}
