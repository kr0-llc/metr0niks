using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Garage
{
    // The garage bay's ambient motion (Garage finish slice b, audit G2): the spare crane trolley creeps along the gantry with its hook
    // swaying behind it; the neon tubes hum and one has a bad ballast; the holo screens' lines scroll; the welder throws real sparks;
    // steam puffs from the pipes and the mech's vents; drips fall from the header pipe and the roof edge; dust drifts in the work light;
    // rain falls past the cut-away. GarageStage builds the props and registers them here. Unscaled time; pooled particles (a few
    // systems, Emit with a struct, no allocation per frame); MaterialPropertyBlocks for the tubes. Reduced effects: everything holds
    // still and the particles stop (GarageMotion). View only; nothing here is read by the sim.
    public sealed class GarageAmbient : MonoBehaviour
    {
        /// Holo groups: the back-wall screens, and Dz33's rig (her screens rush when POWERS opens).
        public const int WallScreens = 0, RigScreens = 1;

        sealed class Neon { public Renderer R; public Color C; public float Glow, Phase; public bool Bad; public Light Pool; public float PoolBase; }
        sealed class Line { public Transform T; public float Top, Bottom; public int Group; }
        sealed class Vent { public Vector3 At, Dir; public float Every, Next; public int Count; public float Size; }
        sealed class Drip { public Vector3 At; public float Fall, Every, Next; }

        readonly List<Neon> neons = new List<Neon>();
        readonly List<Line> lines = new List<Line>();
        readonly List<Vent> vents = new List<Vent>();
        readonly List<Drip> drips = new List<Drip>();
        readonly float[] rush = new float[2];
        Transform trolley, hook; Vector3 trolleyA, trolleyB; float trolleyY, speedNow, lastX;
        ParticleSystem sparks, puffs, dropsPs, dust, rainSide, rainTop;
        MaterialPropertyBlock block; static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        bool wasReduced; float lastT = -1f;
        uint rng = 0x9A7A6Eu;

        /// 0..1, how hard the crane works right now (GarageFx's motor hum follows it).
        public float CraneMotion { get; private set; }
        public int Particles => (sparks != null ? 1 : 0) + (puffs != null ? 1 : 0) + (dropsPs != null ? 1 : 0) + (dust != null ? 1 : 0) + (rainSide != null ? 1 : 0) + (rainTop != null ? 1 : 0);
        public int Moving => neons.Count + lines.Count + vents.Count + drips.Count + (trolley != null ? 1 : 0);

        // ---- registration (GarageStage)

        public void SetTrolley(Transform t, Transform hookPivot, Vector3 a, Vector3 b) { trolley = t; hook = hookPivot; trolleyA = a; trolleyB = b; trolleyY = t.localPosition.y; lastX = t.localPosition.x; }
        public void AddNeon(Renderer r, Color c, float glow, bool bad, Light pool) => neons.Add(new Neon { R = r, C = c, Glow = glow, Phase = neons.Count * 3.7f, Bad = bad, Pool = pool, PoolBase = pool != null ? pool.intensity : 0f });
        public void AddLine(Transform t, float top, float bottom, int group) => lines.Add(new Line { T = t, Top = top, Bottom = bottom, Group = group });
        public void AddVent(Vector3 local, Vector3 dir, float every, int count, float size) => vents.Add(new Vent { At = local, Dir = dir, Every = every, Next = every * 0.5f + vents.Count, Count = count, Size = size });
        public void AddDrip(Vector3 local, float floorY, float every) => drips.Add(new Drip { At = local, Fall = Mathf.Max(0.2f, local.y - floorY), Every = every, Next = every * 0.3f * (drips.Count + 1) });

        /// Builds the pooled particle systems: the welder's sparks at weldAt (local), puffs, drips, dust round the work light, and rain on
        /// the right cut-away and over the back wall. With no particle shader (a bare batch run) there are none and the bay still stands.
        public void Init(Vector3 weldAt, Vector3 dustCentre, Vector3 dustSize, Vector3 rainSideCentre, Vector3 rainSideSize, Vector3 rainTopCentre, Vector3 rainTopSize)
        {
            if (Shader.Find("Hardlight/Kit/InkBlob") == null) return;
            sparks = Make("sparks", 220, Hardlight.InkKit.InkVolumeFactory.Blob(Color.white * 2.4f, 1f, 0.1f), ParticleSystemRenderMode.Stretch);
            sparks.transform.localPosition = weldAt;
            var sm = sparks.main; sm.gravityModifier = 1.6f; sm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); sm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f); sm.startColor = new ParticleSystem.MinMaxGradient(Hex("fff1d8"), Hex("7fe9ff"));
            var sh = sparks.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 55f; sh.radius = 0.05f; sh.rotation = new Vector3(-60f, 0f, 0f);
            var sr = sparks.GetComponent<ParticleSystemRenderer>(); sr.velocityScale = 0.04f; sr.lengthScale = 1.2f;
            var col = sparks.collision; col.enabled = true; col.type = ParticleSystemCollisionType.Planes; col.dampen = 0.5f; col.bounce = 0.3f; col.lifetimeLoss = 0.25f;
            var floor = new GameObject("spark floor").transform; floor.SetParent(transform, false); floor.localPosition = Vector3.up * 0.05f; col.AddPlane(floor);
            var ssol = sparks.sizeOverLifetime; ssol.enabled = true; ssol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));

            puffs = Make("puffs", 90, Hardlight.InkKit.InkVolumeFactory.Blob(Color.white, 0f, 0f), ParticleSystemRenderMode.Billboard);   // round 3: no ink rim, a soft wash (the rimmed blobs read as speech bubbles)
            var pm = puffs.main; pm.gravityModifier = -0.04f;
            var psol = puffs.sizeOverLifetime; psol.enabled = true; psol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1, 1.4f)));
            var pcol = puffs.colorOverLifetime; pcol.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.32f, 0.15f), new GradientAlphaKey(0.18f, 0.55f), new GradientAlphaKey(0, 1) });
            pcol.color = g;

            dropsPs = Make("drips", 32, Hardlight.InkKit.InkVolumeFactory.Blob(Color.white * 1.2f, 1f, 0.1f), ParticleSystemRenderMode.Stretch);
            var dm = dropsPs.main; dm.gravityModifier = 1f;
            var dr = dropsPs.GetComponent<ParticleSystemRenderer>(); dr.velocityScale = 0.05f; dr.lengthScale = 1f;

            dust = Make("dust", 60, Hardlight.InkKit.InkVolumeFactory.Blob(Color.white * 1.3f, 0f, 0.05f), ParticleSystemRenderMode.Billboard);
            dust.transform.localPosition = dustCentre;
            var um = dust.main; um.loop = true; um.startLifetime = 7f; um.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f); um.startColor = new Color(0.96f, 0.92f, 0.82f, 0.45f);
            var ue = dust.emission; ue.enabled = true; ue.rateOverTime = 6f;
            var us = dust.shape; us.enabled = true; us.shapeType = ParticleSystemShapeType.Box; us.scale = dustSize;
            var uv = dust.velocityOverLifetime; uv.enabled = true; uv.space = ParticleSystemSimulationSpace.Local;
            uv.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f); uv.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.1f); uv.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var ucol = dust.colorOverLifetime; ucol.enabled = true;
            var dg = new Gradient(); dg.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            ucol.color = dg;

            // no rain behind the bay (kr0 web report b720394b: stop the rain, improve performance); the Rain builder stays for a later toggle
            rainSide = rainTop = null;
            Play(true);
        }

        ParticleSystem Rain(string name, Vector3 centre, Vector3 size, float rate)
        {
            var ps = Make(name, 220, Hardlight.InkKit.InkVolumeFactory.Blob(Color.white, 1f, 0.05f), ParticleSystemRenderMode.Stretch);
            ps.transform.localPosition = centre;
            var m = ps.main; m.loop = true; m.startLifetime = 0.9f; m.startSize = 0.06f; m.startColor = new Color(0.54f, 0.58f, 0.64f, 0.55f);   // the slate detail wash
            var e = ps.emission; e.enabled = true; e.rateOverTime = rate;
            var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = size;
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(-2f, -1.5f); v.y = new ParticleSystem.MinMaxCurve(-26f, -22f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.velocityScale = 0.04f; r.lengthScale = 1f;
            return ps;
        }

        ParticleSystem Make(string name, int max, Material mat, ParticleSystemRenderMode mode)
        {
            var go = new GameObject("fx " + name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.maxParticles = max; main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.startLifetime = 1f; main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.enabled = false; em.rateOverTime = 0f;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = mode; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        static Color Hex(string h) => GarageKit.Hex(h);
        static readonly Color32 PinkSpark = Brand.Pink, HotSpark = new Color32(255, 241, 216, 255), Steam = new Color(0.86f, 0.88f, 0.93f, 1f), Water = new Color(0.75f, 0.85f, 0.95f, 0.8f);
        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffff) / 65535f; }
        float S() => R() * 2f - 1f;

        void Play(bool on)
        {
            foreach (var ps in new[] { sparks, puffs, dropsPs, dust, rainSide, rainTop })
            {
                if (ps == null) continue;
                if (on) ps.Play(); else ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // ---- beats other views call

        /// The welder's arc: sparks stream from the bench while it burns.
        public void Weld(bool on)
        {
            if (sparks == null) return;
            var e = sparks.emission; e.enabled = on && !FeelSettings.Reduced; e.rateOverTime = 70f;
        }

        /// A spray of sparks at a world point (a part clamping on), thrown outward along dir.
        public void Sparks(Vector3 at, int count, Vector3 dir)
        {
            if (sparks == null || FeelSettings.Reduced) return;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = at; p.velocity = dir * 6f + new Vector3(S(), S() * 0.5f + 0.6f, S()) * 7f;
                p.startSize = 0.16f + R() * 0.1f; p.startLifetime = 0.3f + R() * 0.35f; p.startColor = R() < 0.3f ? PinkSpark : HotSpark;
                sparks.Emit(p, 1);
            }
        }

        /// A puff of steam at a world point, drifting along vel.
        public void Puff(Vector3 at, Vector3 vel, int count, float size)
        {
            if (puffs == null || FeelSettings.Reduced) return;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = at + new Vector3(S(), S(), S()) * 0.2f * size; p.velocity = vel + new Vector3(S(), R(), S()) * 0.4f;
                p.startSize = size * (0.8f + R() * 0.6f); p.startLifetime = 1.4f + R() * 0.8f; p.startColor = Steam;
                puffs.Emit(p, 1);
            }
        }

        /// A holo group's lines run fast for a moment (Dz33 answering her tab).
        public void Rush(int group) { if (group >= 0 && group < rush.Length) rush[group] = 0.9f; }

        // ---- every frame

        void Update()
        {
            float t = Time.unscaledTime, dt = lastT < 0f ? 0f : Mathf.Min(t - lastT, 1f / 20f); lastT = t;
            bool reduced = FeelSettings.Reduced;
            if (reduced != wasReduced) { wasReduced = reduced; Play(!reduced); if (reduced) Still(); }
            if (reduced) { CraneMotion = Mathf.MoveTowards(CraneMotion, 0f, dt * 2f); return; }

            // the spare trolley: there and back along the gantry beam, its hook swinging behind it
            if (trolley != null)
            {
                var p = GarageCrew.WalkAt(trolleyA, trolleyB, 0.45f, 3.5f, t, out _, out bool moving);
                p.y = trolleyY; trolley.localPosition = p;
                float v = dt > 0f ? (p.x - lastX) / dt : 0f; lastX = p.x;
                speedNow = Mathf.Lerp(speedNow, v, 1f - Mathf.Exp(-2.5f * dt));
                if (hook != null) hook.localRotation = Quaternion.Euler(0f, 0f, GarageMotion.Sway(speedNow, t, false));
                CraneMotion = Mathf.MoveTowards(CraneMotion, moving ? 1f : 0f, dt * 3f);
            }
            // neon: hum and the bad ballast
            block ??= new MaterialPropertyBlock();
            foreach (var n in neons)
            {
                if (n.R == null) continue;
                float f = GarageMotion.Neon(t, n.Phase, n.Bad, false);
                block.SetColor(EmissionId, n.C * (n.Glow * f));
                n.R.SetPropertyBlock(block);
                if (n.Pool != null) n.Pool.intensity = n.PoolBase * (0.4f + 0.6f * f);
            }
            // holo lines scroll up and wrap
            for (int i = 0; i < rush.Length; i++) rush[i] = Mathf.Max(0f, rush[i] - dt);
            float speed = GarageMotion.Scroll(false);
            foreach (var l in lines)
            {
                if (l.T == null) continue;
                var lp = l.T.localPosition;
                lp.y += speed * dt * (1f + 5f * rush[l.Group]);
                if (lp.y > l.Top) lp.y = l.Bottom + (lp.y - l.Top);
                l.T.localPosition = lp;
            }
            // steam and drips
            foreach (var v in vents)
            {
                if ((v.Next -= dt) > 0f) continue;
                v.Next = v.Every * (0.7f + 0.6f * R());
                Puff(transform.TransformPoint(v.At), transform.TransformDirection(v.Dir), v.Count, v.Size);
            }
            if (dropsPs != null)
            {
                var ep = new ParticleSystem.EmitParams();
                foreach (var d in drips)
                {
                    if ((d.Next -= dt) > 0f) continue;
                    d.Next = d.Every * (0.6f + 0.8f * R());
                    ep.position = transform.TransformPoint(d.At); ep.velocity = Vector3.down * 0.5f; ep.startSize = 0.09f;
                    ep.startLifetime = Mathf.Sqrt(2f * d.Fall * transform.lossyScale.y / 9.81f); ep.startColor = Water;
                    dropsPs.Emit(ep, 1);
                }
            }
        }

        // reduced effects: the tubes steady, the hook hanging plumb, the lines where they are
        void Still()
        {
            block ??= new MaterialPropertyBlock();
            foreach (var n in neons) { if (n.R == null) continue; block.SetColor(EmissionId, n.C * n.Glow); n.R.SetPropertyBlock(block); if (n.Pool != null) n.Pool.intensity = n.PoolBase; }
            if (hook != null) hook.localRotation = Quaternion.identity;
        }
    }
}
