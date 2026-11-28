using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Feel
{
    // The district's night weather (BOARD.md, District ambience item 3, tech-artist): soft rain streaks and street ripples round the chase camera (Hardlight/Rain), sodium lamp
    // heads on procedural lamp posts every LampSpacing metres on the kerbs (off the walk lane: FreeRun >= LaneWidth), at most MaxLights
    // unshadowed point lights at the heads nearest the camera, and grey concrete police barricades (ASSET-063: canon is grey, not State red) at the civic end of the avenue (ASSET-032;
    // until the ASSET-050 meshes land, item 6). Owned by HlLook. Day to night (lights review 2026-11-14): the posts and barricades are always
    // there (a day street still has its red barricades); the lamp heads and the 4 lights follow the lamp schedule (HlDayNight.Lamps, dark in
    // day, none under blend 0.15, a light that must move fades out, moves and fades in); rain shows only above blend 0.3: in op 2 by default, elsewhere
    // with `look rain on` (HlFogRules.RainShown, Foundry kit step C); the lamps' sodium glow through the fog is GlowMesh (HlLookFog). Look only, nothing here is read
    // by the sim. Placement is pure (PlaceLamps, PlaceBarricades), so the EditMode tests read it on a District.
    public sealed class HlWeather : MonoBehaviour
    {
        public const float LampSpacing = 28f, LampHeight = 7f, LampArm = 1.8f, LightRange = 22f, LightIntensity = 2.6f;
        public const int MaxLights = 4, RainCount = 500, SplashCount = 200, MaxBarricades = 24;
        /// Round 4 (kr0 2026-11-21 "the rain doesn't look great"): world-vertical strokes fanned out under the high chase camera and read
        /// as scattered sticks, the same shape and value as the lane dashes and the debris. The rain now falls in the camera's image plane
        /// (RainFall: down the screen with a RainSlant lean), so every streak is parallel, from a box between the lens and the ground point
        /// ahead (RainBoxSize: across, along the view, along the fall), short-lived so the box stays full; ripples ring on the street under it.
        public const float RainLife = 0.7f, RainSpeed = 18f, RainSlant = 0.25f, RainLength = 0.1f, RainBoxAt = 0.62f, PickEvery = 0.5f;
        public static readonly Vector3 RainBoxSize = new Vector3(44f, 34f, 14f);
        /// Streak width at full (m; the soft additive streak shows about half of it) and the camera-distance fade: none within RainNear,
        /// full from RainFull (round 3: near the lens the strokes read as chunky bars across the mech and the HUD).
        public const float RainWidth = 0.075f, RainNear = 6f, RainFull = 15f, RainGlow = 0.75f;
        /// Ripples: SplashCount rings at most on the street round the ground point ahead, each SplashLife long, growing to SplashSize.
        public const float SplashLife = 0.32f, SplashSize = 0.55f, SplashGlow = 1.0f;
        public static readonly Vector2 SplashArea = new Vector2(40f, 30f);
        /// Down the screen, leaning RainSlant to the right: parallel streaks whatever the camera's pitch (pure, for the tests).
        /// The puddle mask (wet-street term, look swarm S3): 0 to 1 over the street, the twin of HlInkLit's wet mask; ripples ring only where it is 1 (>= PuddleFrom).
        public const float PuddleFrom = 0.78f, PuddleSoft = 0.05f;
        /// The street's puddle field (HlInkLit.HlPuddleMask's twin, uclook fix2): two low-frequency noises (33 m and 14 m) averaged, so patches are large and few; HlNightPools' kerb map adds KerbBias at a street's edge.
        public static float PuddleNoise(float x, float z)
        {
            float c = 0.5f + 0.25f * Mathf.Sin(x * 0.19f + 1.3f * Mathf.Sin(z * 0.13f)) + 0.25f * Mathf.Sin(z * 0.21f + 1.1f * Mathf.Sin(x * 0.17f));
            float m = 0.5f + 0.25f * Mathf.Sin(x * 0.43f + 1.5f * Mathf.Sin(z * 0.31f)) + 0.25f * Mathf.Sin(z * 0.47f + 1.2f * Mathf.Sin(x * 0.37f));
            return 0.5f * c + 0.5f * m;
        }
        public static float PuddleValue(float x, float z) => PuddleNoise(x, z) + HlNightPools.KerbBias * HlNightPools.KerbAt(x, z);
        public static bool InPuddle(float x, float z) => PuddleValue(x, z) > PuddleFrom;
        ParticleSystem.Particle[] splashBuf = new ParticleSystem.Particle[SplashCount];
        /// A ripple that is born outside a puddle is dropped at once: rings only on the wet patches, smaller and denser (kr0 lead 2026-11-23).
        void FilterSplashes()
        {
            if (splash == null || splash.particleCount == 0) return;
            int n = splash.GetParticles(splashBuf), killed = 0;
            for (int i = 0; i < n; i++)
            {
                if (splashBuf[i].startLifetime - splashBuf[i].remainingLifetime > 0.06f) continue;   // only new-born ones
                var p = splashBuf[i].position;
                if (!InPuddle(p.x, p.z)) { splashBuf[i].remainingLifetime = 0f; killed++; }
            }
            if (killed > 0) splash.SetParticles(splashBuf, n);
        }
        public static Vector3 RainFall(Vector3 camUp, Vector3 camRight) => (-camUp + camRight * RainSlant).normalized;
        /// Where the view meets the street at floorY (a level or upward view: 24 m ahead).
        /// Slice C fix pass (tech-artist, 2026-11-21; capture set "a floating speckle cloud over the corridor"): from a high photo or orbit
        /// camera the ground point ahead lay 150 to 250 m off, so the rain box hung far out over the map edge, its hairline streaks read as a
        /// cloud of dots. The reach is capped at RainReach (over the chase camera's own 55 m at rest), so the box stays by the lens.
        public const float RainReach = 60f;
        public static Vector3 GroundAhead(Vector3 eye, Vector3 forward, float floorY) => eye + forward * (forward.y < -0.15f ? Mathf.Min((eye.y - floorY) / -forward.y, RainReach) : 24f);
        public static float RainWidthAt(float distance) { float t = Mathf.Clamp01((distance - RainNear) / (RainFull - RainNear)); return RainWidth * t * t * (3f - 2f * t); }
        public static readonly Color Sodium = HlPalette.Hex("ffb347"), Ink = new Color(0.10f, 0.09f, 0.16f), Post = HlPalette.Hex("1d1b2c");
        /// Rain stroke colour (round 2: pale ink rain in lamp light, a value above the facades, not black hairlines).
        public static readonly Color RainPale = HlPalette.Hex("c9d2ea");
        public static readonly Color BarricadeConcrete = HlPalette.Hex("8e91a3"), BarricadeCream = HlPalette.Hex("cfcabd");

        public struct Lamp { public Vector3 Head; public Vector3 Foot; public int Dir; }    // Dir: the wall side (DX/DZ), the arm reaches the other way
        public struct Barricade { public Vector3 Pos; public float Yaw; }

        HlRunner runner; Raid seenRaid;
        Transform root, rainRoot, splashRoot; ParticleSystem rain, splash; ParticleSystemRenderer rainR;
        Material litMat, headMat, rainMat, splashMat;
        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Barricade> barricades = new List<Barricade>();
        readonly Light[] lights = new Light[MaxLights];
        readonly int[] picked = new int[MaxLights];
        float nextPick; bool on;
        readonly HlDayNight.Fade fade = new HlDayNight.Fade(MaxLights);
        float lampLevel, blendT; bool rainOn; int lampCap;
        public float LampLevel => lampLevel;
        public bool PostsShown => root != null && root.gameObject.activeSelf;
        public bool RainShown => rainRoot != null && rainRoot.gameObject.activeSelf;
        public ParticleSystem RainSystem => rain;
        public ParticleSystem SplashSystem => splash;
        readonly List<Mesh> meshes = new List<Mesh>();      // the lamp post and head meshes of the current build (destroyed on rebuild and on destroy)
        public int MeshCount => meshes.Count;
        /// The sodium glow (Foundry kit step C, HlLookFog): one mesh for every glowing lamp (HlFogRules.PickHalos under the cap), a halo,
        /// a cone and a ground pool each, four corners apiece at the lamp head (Hardlight/StreetFog pass 1 places them). Built in op 2 only
        /// (HlFogRules.GlowBuilt); null with no lamps or in any other district.
        public Mesh GlowMesh { get; private set; }
        public int GlowCount { get; private set; }
        /// The street height the fog sits on: the lowest lamp foot (0 with no lamps).
        public float StreetY { get; private set; }

        public bool On => on;
        public int LampCount => lamps.Count;
        public int BarricadeCount => barricades.Count;
        public IReadOnlyList<Lamp> Lamps => lamps;
        public int LightsLit { get { int n = 0; foreach (var l in lights) if (l != null && l.enabled) n++; return n; } }

        public void Init(HlRunner r)
        {
            runner = r;
            litMat = new Material(HlPalette.Lit) { name = "hl weather lit" };
            litMat.SetColor("_BaseColor", Color.white); litMat.SetFloat("_UseVertexColor", 1f);   // posts stipple out between the lens and the mech, like walls
            headMat = new Material(HlPalette.Lit) { name = "hl lamp head" };
            headMat.SetColor("_BaseColor", Sodium); headMat.SetColor("_EmissionColor", Sodium * 2.4f); headMat.SetFloat("_SeeThrough", 0f);   // over the bloom threshold (1.0): a sodium halo
            rainMat = new Material(HlShaderRefs.Find("Hardlight/Rain")) { name = "hl rain" };     // soft additive streaks: light in the air, no ink line
            rainMat.SetFloat("_Intensity", RainGlow); rainMat.SetFloat("_Ring", 0f);
            splashMat = new Material(rainMat) { name = "hl rain ripple" };
            splashMat.SetFloat("_Intensity", SplashGlow); splashMat.SetFloat("_Ring", 1f);
            for (int i = 0; i < MaxLights; i++)
            {
                var go = new GameObject("sodium " + i); go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = Sodium; l.intensity = LightIntensity; l.range = LightRange; l.shadows = LightShadows.None;
                l.enabled = false; lights[i] = l; picked[i] = -1;
            }
            BuildRain();
            SetBlend(0f, false, 0);
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        /// OnDestroy calls it (EditMode tests do too: OnDestroy does not run there).
        public void FreeMeshes() { foreach (var m in meshes) Kill(m); meshes.Clear(); }

        void OnDestroy()
        {
            FreeMeshes();
            if (litMat != null) Destroy(litMat); if (headMat != null) Destroy(headMat); if (rainMat != null) Destroy(rainMat); if (splashMat != null) Destroy(splashMat);
        }

        /// HlLook, every time the blend moves: lamp heads glow and the lights ramp by the lamp schedule (none under CullBelow), rain shows only when
        /// the switch is on and the blend is past RainFrom. The posts and barricades never hide.
        public void SetBlend(float t, bool rainShown, int lamps)
        {
            blendT = t; lampLevel = lamps > 0 ? HlDayNight.Lamps(t) : 0f; lampCap = lamps; rainOn = rainShown;
            bool was = on; on = lampLevel > 0f;
            if (headMat != null)
            {
                headMat.SetColor("_EmissionColor", Sodium * (2.4f * lampLevel));
                headMat.SetColor("_BaseColor", Color.Lerp(Post, Sodium, lampLevel));
            }
            bool worldShown = runner == null || runner.Game == null || runner.Game.WorldShown;
            if (root != null) root.gameObject.SetActive(worldShown);
            if (rainRoot != null && rainRoot.gameObject.activeSelf != (worldShown && rainShown)) rainRoot.gameObject.SetActive(worldShown && rainShown);
            if (!on) foreach (var l in lights) if (l != null) l.enabled = false;
            if (on && !was) nextPick = 0f;   // re-pick at once on the switch-on edge only, not on every blend step
        }

        void LateUpdate()
        {
            if (runner == null) return;
            bool worldShown = runner.Game == null || runner.Game.WorldShown;
            if (root != null && root.gameObject.activeSelf != worldShown) root.gameObject.SetActive(worldShown);
            if (!worldShown)
            {
                if (rainRoot != null && rainRoot.gameObject.activeSelf) rainRoot.gameObject.SetActive(false);
                return;
            }
            var wantRaid = runner.Raid;
            if (wantRaid != seenRaid) { seenRaid = wantRaid; Build(); }
            if (runner.Cam == null) return;
            var cam = runner.Cam.transform;
            if (rainOn && rainRoot != null)
            {
                var r = runner.Raid; int ti = runner.CameraTarget;
                float floor = r != null && ti >= 0 && ti < r.Mechs.Count ? r.Mechs[ti].Y : StreetY;
                Vector3 ground = GroundAhead(cam.position, cam.forward, floor), fall = RainFall(cam.up, cam.right);
                rainRoot.SetPositionAndRotation(Vector3.Lerp(cam.position, ground, RainBoxAt), Quaternion.LookRotation(fall, cam.forward));
                splashRoot.SetPositionAndRotation(new Vector3(ground.x, floor + 0.06f, ground.z), Quaternion.identity);   // a child of the turned rain root: flat again
                FadeRain(cam.position);
                FilterSplashes();
            }
            if (!on) return;
            if (Time.unscaledTime >= nextPick)
            {
                nextPick = Time.unscaledTime + PickEvery;
                PickLights(cam.position + cam.forward * 20f);
            }
            StepLights(Time.unscaledDeltaTime);
        }

        // Each stroke's width from its distance to the lens (RainWidthAt); one preallocated buffer, no garbage.
        readonly ParticleSystem.Particle[] drops = new ParticleSystem.Particle[RainCount];
        void FadeRain(Vector3 eye)
        {
            if (rain == null || !rain.gameObject.activeInHierarchy) return;
            int n = rain.GetParticles(drops);
            for (int i = 0; i < n; i++) drops[i].startSize = RainWidthAt(Vector3.Distance(drops[i].position, eye));
            rain.SetParticles(drops, n);
        }

        // The MaxLights heads nearest the point ahead of the camera get a light; the rest stay as emissive quads. The picked set only retargets the
        // fade-swap (a light whose head stays picked keeps it); StepLights fades, moves and lights them.
        readonly int[] want = new int[MaxLights];
        void PickLights(Vector3 near)
        {
            for (int i = 0; i < MaxLights; i++) picked[i] = -1;
            for (int k = 0; k < lamps.Count; k++)
            {
                float d = (lamps[k].Head - near).sqrMagnitude;
                if (d > 120f * 120f) continue;
                int slot = -1; float worst = -1f;
                for (int i = 0; i < MaxLights; i++)
                {
                    if (picked[i] < 0) { slot = i; break; }
                    float pd = (lamps[picked[i]].Head - near).sqrMagnitude;
                    if (pd > worst) { worst = pd; slot = i; }
                }
                if (picked[slot] >= 0 && worst <= d) continue;
                picked[slot] = k;
            }
            int n = 0;
            for (int i = 0; i < MaxLights && n < lampCap; i++) if (picked[i] >= 0) want[n++] = picked[i];
            fade.Retarget(want, n);
        }

        void StepLights(float dt)
        {
            int moved = fade.Step(dt);
            for (int i = 0; i < MaxLights; i++)
            {
                var l = lights[i]; if (l == null) continue;
                int c = fade.Cur[i];
                if (((moved >> i) & 1) != 0 && c >= 0 && c < lamps.Count) l.transform.position = lamps[c].Head + Vector3.down * 0.6f;
                float k = c >= 0 && c < lamps.Count ? fade.Level[i] * lampLevel : 0f;
                if (k > 0.01f) { l.intensity = LightIntensity * k; l.enabled = true; } else l.enabled = false;
            }
        }

        // ---- build

        void Build() { if (seenRaid == null) { BuildFor(null); return; } BuildFor(seenRaid.District); }

        /// Builds the posts, heads and barricades for a district (the raid's own on a raid change; a test passes one). The previous
        /// build's root and meshes are destroyed first, so a long session of restarts leaks none.
        public void BuildFor(District d)
        {
            if (root != null) Kill(root.gameObject);
            FreeMeshes();
            lamps.Clear(); barricades.Clear(); GlowMesh = null; GlowCount = 0; StreetY = 0f;
            foreach (var l in lights) if (l != null) l.enabled = false;
            if (d == null) return;
            PlaceLamps(d, lamps);
            PlaceBarricades(d, barricades);
            root = new GameObject("weather").transform; root.SetParent(transform, false);
            var posts = new Mini(); var heads = new Mini();
            foreach (var lp in lamps)
            {
                var toStreet = new Vector3(-DX[lp.Dir], 0, -DZ[lp.Dir]);
                posts.Box(lp.Foot + Vector3.up * LampHeight * 0.5f, new Vector3(0.28f, LampHeight, 0.28f), Post);
                posts.Box(lp.Foot + Vector3.up * (LampHeight - 0.12f) + toStreet * LampArm * 0.5f, new Vector3(0.18f + Mathf.Abs(toStreet.x) * (LampArm - 0.18f), 0.2f, 0.18f + Mathf.Abs(toStreet.z) * (LampArm - 0.18f)), Post);
                posts.Box(lp.Head + Vector3.up * 0.22f, new Vector3(1.0f, 0.22f, 0.6f), Post);   // the hood
                heads.Box(lp.Head, new Vector3(0.8f, 0.24f, 0.44f), Sodium);
            }
            foreach (var b in barricades)
            {
                var rot = Quaternion.Euler(0, b.Yaw, 0);
                posts.Box(b.Pos + Vector3.up * 0.75f, rot, new Vector3(2.4f, 0.5f, 0.12f), BarricadeConcrete);
                for (int k = 0; k < 3; k++) posts.Box(b.Pos + Vector3.up * 0.75f + rot * new Vector3(-0.8f + 0.8f * k, 0, 0.01f), rot, new Vector3(0.3f, 0.5f, 0.14f), BarricadeCream);
                foreach (float sx in new[] { -1f, 1f }) posts.Box(b.Pos + Vector3.up * 0.5f + rot * new Vector3(sx * 1.0f, 0, 0), rot, new Vector3(0.12f, 1.0f, 0.7f), Post);
            }
            posts.Emit(root, "lamp posts and barricades", litMat, true, meshes);
            heads.Emit(root, "lamp heads", headMat, false, meshes);
            float y0 = float.MaxValue; foreach (var lp in lamps) y0 = Mathf.Min(y0, lp.Foot.y);
            StreetY = lamps.Count > 0 ? y0 : 0f;   // the fog's base, every district (the fog itself is op 2 only)
            if (HlFogRules.GlowBuilt(d.Level != null ? d.Level.Profile : (Hardlight.Gen.ProfileId?)null)) BuildGlow(HlFogRules.HaloCap(HlFogRules.Web));
            nextPick = 0f;
            fade.Snap(want, 0);
        }

        // The glow mesh: per glowing lamp a halo (uv1.x 0), a cone (uv1.x 1) and a ground pool (uv1.x 2: long axis along x, 3: along z, the
        // kerb's run, across the lamp's arm), each four corners at the head with uv0 the corner (x -1..1, y 0..1) and uv1.y the lamp's seed;
        // bounds cover the cones and pools down to the street. Owned by meshes (freed on rebuild). 12 vertices a lamp: UInt16 indices.
        readonly List<int> glowPick = new List<int>();
        void BuildGlow(int cap)
        {
            if (lamps.Count == 0) return;
            HlFogRules.PickHalos(lamps.Count, cap, glowPick);
            int n = glowPick.Count; if (n == 0) return;
            var v = new Vector3[n * HlFogRules.VertsPerLamp]; var uv = new Vector2[v.Length]; var uv1 = new Vector2[v.Length];
            var tri = new int[n * HlFogRules.TrisPerLamp * 3];
            var b = new Bounds(lamps[glowPick[0]].Head, Vector3.zero);
            for (int k = 0; k < n; k++)
            {
                var lp = lamps[glowPick[k]]; var head = lp.Head;
                float seed = (glowPick[k] * 0.6180339f) % 1f;
                float poolAxis = DX[lp.Dir] != 0 ? 3f : 2f;   // the arm reaches along x: the kerb runs along z
                for (int q = 0; q < 3; q++)
                {
                    int o = k * 12 + q * 4, t = (k * 3 + q) * 6;
                    for (int c = 0; c < 4; c++) { v[o + c] = head; uv1[o + c] = new Vector2(q < 2 ? q : poolAxis, seed); }
                    uv[o] = new Vector2(-1, 0); uv[o + 1] = new Vector2(1, 0); uv[o + 2] = new Vector2(1, 1); uv[o + 3] = new Vector2(-1, 1);
                    tri[t] = o; tri[t + 1] = o + 1; tri[t + 2] = o + 2; tri[t + 3] = o; tri[t + 4] = o + 2; tri[t + 5] = o + 3;
                }
                b.Encapsulate(head);
            }
            b.Expand(new Vector3(2f * (HlFogRules.ConeBottomR + HlFogRules.HaloSize), 2f * (LampHeight + HlFogRules.HaloSize), 2f * (HlFogRules.ConeBottomR + HlFogRules.HaloSize)));
            var mesh = new Mesh { name = "hl lamp glow", indexFormat = IndexFormat.UInt16 };   // at most 160 x 12 vertices
            mesh.vertices = v; mesh.uv = uv; mesh.uv2 = uv1; mesh.triangles = tri; mesh.bounds = b;
            mesh.UploadMeshData(false);   // kept readable: the tests count it; 12 vertices a lamp
            meshes.Add(mesh); GlowMesh = mesh; GlowCount = n;
        }

        void BuildRain()
        {
            rainRoot = new GameObject("rain").transform; rainRoot.SetParent(transform, false);
            rain = rainRoot.gameObject.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = RainCount; main.playOnAwake = true; main.loop = true;
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); rain.useAutoRandomSeed = false; rain.randomSeed = 4242u;   // seeding needs a stopped system (it plays on AddComponent)
            main.startLifetime = RainLife; main.startSize = RainWidth; main.startColor = RainPale; main.gravityModifier = 0f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(RainSpeed * 0.9f, RainSpeed * 1.1f);   // a little speed spread: the streaks are not all one length
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; main.scalingMode = ParticleSystemScalingMode.Local;
            var em = rain.emission; em.enabled = true; em.rateOverTime = RainCount / RainLife;
            // a box volume emitting along its local z: the root turns so z is the fall (LateUpdate), so the whole box is the rain, not its lid
            var sh = rain.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = RainBoxSize; sh.rotation = Vector3.zero;
            rainR = rainRoot.GetComponent<ParticleSystemRenderer>();
            rainR.renderMode = ParticleSystemRenderMode.Stretch; rainR.lengthScale = 0f; rainR.velocityScale = RainLength;   // 18 m/s: a 1.8 m streak
            rainR.maxParticleSize = 0.006f;   // a streak at the lens stays a hairline
            rainR.sharedMaterial = rainMat; rainR.shadowCastingMode = ShadowCastingMode.Off; rainR.receiveShadows = false; rainR.allowRoll = false;
            rainR.renderingLayerMask = 1u;   // never an actor
            rain.Play();   // stopped above for the seed

            // ripples: flat rings on the street, born small and bright, grown and faded to black (additive) by the end of their life
            splashRoot = new GameObject("rain ripples").transform; splashRoot.SetParent(rainRoot, false);
            splash = splashRoot.gameObject.AddComponent<ParticleSystem>();
            var sm = splash.main;
            sm.simulationSpace = ParticleSystemSimulationSpace.World; sm.maxParticles = SplashCount; sm.loop = true;
            splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); splash.useAutoRandomSeed = false; splash.randomSeed = 977u;
            sm.startLifetime = SplashLife; sm.startSpeed = 0f; sm.startSize = new ParticleSystem.MinMaxCurve(SplashSize * 0.7f, SplashSize * 1.3f); sm.startColor = RainPale;
            sm.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var se = splash.emission; se.enabled = true; se.rateOverTime = SplashCount / SplashLife * 0.85f * 2.4f;   // about half are born off the puddles and dropped (FilterSplashes)
            var ss = splash.shape; ss.enabled = true; ss.shapeType = ParticleSystemShapeType.Box; ss.scale = new Vector3(SplashArea.x, 0f, SplashArea.y);
            var so = splash.sizeOverLifetime; so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f, 0f, 3f), new Keyframe(1f, 1f, 0f, 0f)));
            var co = splash.colorOverLifetime; co.enabled = true;
            var fadeOut = new Gradient();
            fadeOut.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.25f), new GradientColorKey(Color.black, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            co.color = fadeOut;
            var spr = splashRoot.GetComponent<ParticleSystemRenderer>();
            spr.renderMode = ParticleSystemRenderMode.HorizontalBillboard; spr.sharedMaterial = splashMat;
            spr.shadowCastingMode = ShadowCastingMode.Off; spr.receiveShadows = false; spr.renderingLayerMask = 1u;
            splash.Play();
            rainRoot.gameObject.SetActive(false);
        }

        // ---- placement (pure)

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        /// One lamp per LampSpacing cell of street: the first street cell of the cell with a wall foot one metre to its side and the lane
        /// across from it clear for LaneWidth metres (so the post never stands on the walk lane). The head hangs LampHeight up, LampArm out.
        public static void PlaceLamps(District d, List<Lamp> lamps)
        {
            lamps.Clear();
            var g = d.Grid; int cell = (int)LampSpacing;
            var taken = new HashSet<int>();
            int maxY = Mathf.Min(g.H - 12, 60);
            for (int z = 2; z < g.D - 2; z++)
                for (int x = 2; x < g.W - 2; x++)
                {
                    int key = (x / cell) * 4096 + z / cell;
                    if (taken.Contains(key)) continue;
                    for (int y = 0; y < maxY; y++)
                    {
                        if (g.Get(x, y, z) != RInk.Street || g.Get(x, y + 1, z) != 0 || g.Get(x, y + 2, z) != 0) continue;
                        for (int dr = 0; dr < 4; dr++)
                        {
                            int wx = x + DX[dr], wz = z + DZ[dr];
                            bool wall = g.Get(wx, y + 1, wz) != 0 && g.Get(wx, y + 2, wz) != 0 && g.Get(wx, y + 3, wz) != 0;
                            if (!wall) continue;
                            int back = dr ^ 1;
                            if (HlDressing.FreeRun(g, x, y + 1, z, back) < HlDressing.LaneWidth + 2) continue;   // FreeRun reads from the height above the floor
                            var foot = new Vector3(x + 0.5f, y + 1f, z + 0.5f);
                            var head = foot + Vector3.up * LampHeight + new Vector3(DX[back], 0, DZ[back]) * LampArm;
                            lamps.Add(new Lamp { Foot = foot, Head = head, Dir = dr });
                            taken.Add(key);
                            break;
                        }
                        if (taken.Contains(key)) break;
                    }
                }
        }

        /// Red police barricades where the avenue meets the civic strip (x = AvB), at the kerbs only (a wall within 2 m, the lane clear),
        /// one per 6 m of z, at most MaxBarricades. The civic end is the State's side of the street (ASSET-024, ASSET-032).
        public static void PlaceBarricades(District d, List<Barricade> list)
        {
            list.Clear();
            var g = d.Grid; var lv = d.Level; if (lv == null) return;
            int x0 = Mathf.Clamp(lv.AvB + 2, 2, g.W - 3);
            int maxY = Mathf.Min(g.H - 12, 60);
            int lastZ = -100;
            for (int z = 2; z < g.D - 2 && list.Count < MaxBarricades; z++)
            {
                if (z - lastZ < 6) continue;
                for (int y = 0; y < maxY; y++)
                {
                    if (g.Get(x0, y, z) != RInk.Street || g.Get(x0, y + 1, z) != 0 || g.Get(x0, y + 2, z) != 0) continue;
                    // a kerb: a wall within 2 m along z, and the street open along x for the lane
                    int side = g.Get(x0, y + 1, z + 2) != 0 || g.Get(x0, y + 1, z + 1) != 0 ? 1 : g.Get(x0, y + 1, z - 2) != 0 || g.Get(x0, y + 1, z - 1) != 0 ? -1 : 0;
                    if (side == 0) break;
                    if (HlDressing.FreeRun(g, x0, y + 1, z, side > 0 ? 3 : 2) < HlDressing.LaneWidth) break;
                    list.Add(new Barricade { Pos = new Vector3(x0 + 0.5f, y + 1f, z + 0.5f), Yaw = 90f });
                    lastZ = z;
                    break;
                }
            }
        }

        // A small box mesh builder (vertex colours in linear, as the walls' material colour is).
        sealed class Mini
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
            public void Box(Vector3 centre, Vector3 size, Color col) => Box(centre, Quaternion.identity, size, col);
            public void Box(Vector3 centre, Quaternion rot, Vector3 size, Color col)
            {
                var h = size * 0.5f; col = col.linear;
                Face(centre, rot, Vector3.forward, Vector3.right, Vector3.up, h, col);
                Face(centre, rot, Vector3.back, Vector3.left, Vector3.up, h, col);
                Face(centre, rot, Vector3.right, Vector3.back, Vector3.up, h, col);
                Face(centre, rot, Vector3.left, Vector3.forward, Vector3.up, h, col);
                Face(centre, rot, Vector3.up, Vector3.right, Vector3.back, h, col);
                Face(centre, rot, Vector3.down, Vector3.right, Vector3.forward, h, col);
            }
            void Face(Vector3 centre, Quaternion rot, Vector3 nn, Vector3 u, Vector3 w, Vector3 h, Color col)
            {
                var o = Vector3.Scale(nn, h); var du = Vector3.Scale(u, h); var dv = Vector3.Scale(w, h);
                int b = v.Count;
                v.Add(centre + rot * (o - du - dv)); v.Add(centre + rot * (o + du - dv)); v.Add(centre + rot * (o + du + dv)); v.Add(centre + rot * (o - du + dv));
                var wn = rot * nn; for (int i = 0; i < 4; i++) { n.Add(wn); c.Add(col); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            public void Emit(Transform root, string name, Material m, bool shadows, List<Mesh> own)
            {
                if (v.Count == 0) return;
                var go = new GameObject(name); go.transform.SetParent(root, false);
                var mesh = new Mesh { name = "hl " + name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); own.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }
    }
}
