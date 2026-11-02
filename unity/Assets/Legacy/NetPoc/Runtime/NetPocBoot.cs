using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace NetPoc
{
    /// Builds the two-player yard on Play (lights, camera, ground, cover, pylons), follows the local mech, reads the
    /// launch flags and, for test runs, saves a screenshot and quits. The NetworkManager and Match live in the scene.
    public class NetPocBoot : MonoBehaviour
    {
        public static NetPocBoot I { get; private set; }
        public Material Gunmetal, Paint, Ground, Glow;
        public NetworkObject MatchPrefab;
        public Camera Cam;
        public NetConnect Net;
        public NetHud Hud;
        public bool Autopilot;
        public LaunchArgs Args;
        public const float CamYaw = 45f, CamPitch = 35f, PylonHalf = 3.5f;
        readonly List<(Transform root, Renderer core, Renderer ring)> pylons = new List<(Transform, Renderer, Renderer)>();
        float started;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            Args = NetPocRules.ParseQuery(Application.absoluteURL);
#else
            Args = NetPocRules.Parse(Environment.GetCommandLineArgs());
#endif
            Autopilot = Args.Autopilot;
            Net = gameObject.AddComponent<NetConnect>();
            Net.SetProfile(Args.Profile);
            Hud = gameObject.AddComponent<NetHud>();
            BuildWorld();
        }

        void Update()
        {
            // The host spawns the shared match once it is listening; it goes away with the network on shutdown.
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer && nm.IsListening && NetMatch.I == null) Instantiate(MatchPrefab).Spawn(true);
        }

        IEnumerator Start()
        {
            started = Time.realtimeSinceStartup;
            yield return null;
            switch (Args.Mode)
            {
                case StartMode.HostRelay: _ = Net.HostOnline(); break;
                case StartMode.JoinRelay: _ = Net.JoinOnline(Args.Code); break;
                case StartMode.HostDirect: _ = Net.HostLan(Args.Port); break;
                case StartMode.JoinDirect: _ = Net.JoinLan(Args.Ip, Args.Port); break;
            }
            if (Args.Mode == StartMode.HostRelay) StartCoroutine(WriteCodeFile());
            if (!string.IsNullOrEmpty(Args.ShotPath)) StartCoroutine(TestShot());
            if (!string.IsNullOrEmpty(Args.RecordDir)) StartCoroutine(Record());
            StartCoroutine(LogState());
        }

        /// A scripted host writes its join code next to the screenshot so a scripted guest can read it.
        IEnumerator WriteCodeFile()
        {
            while (string.IsNullOrEmpty(Net.Code) && string.IsNullOrEmpty(Net.Error)) yield return null;
            if (string.IsNullOrEmpty(Net.Code) || string.IsNullOrEmpty(Args.ShotPath)) yield break;
            File.WriteAllText(Path.ChangeExtension(Args.ShotPath, ".code.txt"), Net.Code);
        }

        IEnumerator TestShot()
        {
            while (Time.realtimeSinceStartup - started < Args.ShotAfter) yield return null;
            yield return new WaitForEndOfFrame();
            var dir = Path.GetDirectoryName(Path.GetFullPath(Args.ShotPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Args.ShotPath);
            Debug.Log("NETPOC shot " + Args.ShotPath);
            if (Args.QuitAfter <= 0f) yield break;
            while (Time.realtimeSinceStartup - started < Args.QuitAfter) yield return null;
            Application.Quit();
        }

        /// Saves frames at 10 a second, named by wall-clock milliseconds, so a host's and a guest's recordings can be
        /// lined up afterwards (NetPocVideo in the Editor turns two folders into one MP4).
        IEnumerator Record()
        {
            Directory.CreateDirectory(Args.RecordDir);
            while (Time.realtimeSinceStartup - started < Args.RecordFrom) yield return null;
            var end = Time.realtimeSinceStartup + Args.RecordFor;
            var next = 0f;
            while (Time.realtimeSinceStartup < end)
            {
                yield return new WaitForEndOfFrame();
                if (Time.realtimeSinceStartup < next) continue;
                next = Time.realtimeSinceStartup + 0.1f;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                var ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                File.WriteAllBytes(Path.Combine(Args.RecordDir, ms + ".jpg"), tex.EncodeToJPG(85));
                Destroy(tex);
            }
            Debug.Log("NETPOC recorded " + Args.RecordDir);
        }

        /// One line every two seconds in the player log: proof for scripted runs that both mechs are seen.
        IEnumerator LogState()
        {
            var wait = new WaitForSecondsRealtime(2f);
            while (true)
            {
                yield return wait;
                var nm = NetworkManager.Singleton;
                if (nm == null || !nm.IsListening) continue;
                var role = nm.IsHost ? "host" : "guest";
                var mechs = string.Join(" ", NetMech.All.ConvertAll(m =>
                    $"slot{m.Slot}@{m.transform.position.x:F1},{m.transform.position.z:F1}"));
                var score = NetMatch.I != null && NetMatch.I.IsSpawned ? NetMatch.I.Score.Value : -1;
                Debug.Log($"NETPOC state role={role} mechs={NetMech.All.Count} score={score} rtt={Hud.RttMs}ms {mechs}");
            }
        }

        void BuildWorld()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.52f, 0.62f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.12f, 0.13f, 0.18f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 120f;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
            sun.color = new Color(1f, 0.86f, 0.7f);
            sun.intensity = 1.6f;
#if UNITY_WEBGL && !UNITY_EDITOR
            // URP's shadow sampler trips "texture format and sampler type" errors on some browser GPUs and the lit
            // objects vanish; the browser build goes without shadows.
            sun.shadows = LightShadows.None;
#else
            sun.shadows = LightShadows.Soft;
#endif

            Cam = new GameObject("NetCamera").AddComponent<Camera>();
            Cam.transform.SetParent(transform, false);
            Cam.tag = "MainCamera";
            Cam.orthographic = true;
            Cam.orthographicSize = 13f;
            Cam.nearClipPlane = 0.3f;
            Cam.farClipPlane = 250f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = RenderSettings.fogColor;
            Cam.gameObject.AddComponent<AudioListener>();
            PlaceCamera(Vector3.zero, true);

            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(90f, 1f, 90f), Ground);
            // Low cover and a few taller blocks, so shots can be blocked and the two screens are easy to compare.
            Box("WallW", new Vector3(-12f, 0.8f, 2f), new Vector3(1.2f, 1.6f, 9f), Gunmetal);
            Box("WallE", new Vector3(12f, 0.8f, 2f), new Vector3(1.2f, 1.6f, 9f), Gunmetal);
            Box("CrateA", new Vector3(-5f, 1.2f, 6f), new Vector3(2.4f, 2.4f, 2.4f), Gunmetal);
            Box("CrateB", new Vector3(6f, 1.2f, -3f), new Vector3(2.4f, 2.4f, 2.4f), Gunmetal);
            Box("BlockN", new Vector3(-20f, 4f, 24f), new Vector3(8f, 8f, 6f), Gunmetal);
            Box("BlockNE", new Vector3(22f, 6f, 22f), new Vector3(7f, 12f, 7f), Gunmetal);
            Box("BlockS", new Vector3(24f, 3f, -20f), new Vector3(6f, 6f, 10f), Gunmetal);
            for (var i = -4; i <= 4; i++)
            {
                Box("LineX" + i, new Vector3(i * 10f, 0.01f, 0f), new Vector3(0.08f, 0.02f, 90f), Glow, false);
                Box("LineZ" + i, new Vector3(0f, 0.01f, i * 10f), new Vector3(90f, 0.02f, 0.08f), Glow, false);
            }

            for (var i = 0; i < NetPocRules.PylonCount; i++)
            {
                var (x, z) = NetPocRules.PylonPoint(i);
                var root = new GameObject("Pylon" + i).transform;
                root.SetParent(transform, false);
                root.position = new Vector3(x, 0f, z);
                root.gameObject.AddComponent<PylonTag>().Index = i;
                var col = root.gameObject.AddComponent<CapsuleCollider>();
                col.height = 2f * PylonHalf + 2f;
                col.radius = 1f;
                col.center = new Vector3(0f, PylonHalf, 0f);
                var core = Prim(PrimitiveType.Cylinder, root, new Vector3(0f, PylonHalf, 0f), new Vector3(1.4f, PylonHalf, 1.4f), Paint);
                var ring = Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.08f, 0f), new Vector3(3f, 0.08f, 3f), Glow);
                core.material.color = new Color(1f, 0.31f, 0.6f);
                pylons.Add((root, core, ring));
            }
        }

        void Box(string n, Vector3 pos, Vector3 size, Material m, bool collide = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Destroy(go.GetComponent<Collider>());
        }

        Renderer Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            return r;
        }

        /// Turns a stick or WASD vector into a world direction on the ground, relative to the camera's yaw.
        public Vector3 CamRelative(Vector2 v) => Quaternion.Euler(0f, CamYaw, 0f) * new Vector3(v.x, 0f, v.y);

        public Vector3? NearestPylon(Vector3 from)
        {
            Vector3? best = null;
            var bestD = float.MaxValue;
            for (var i = 0; i < pylons.Count; i++)
            {
                if (NetMatch.I == null || NetMatch.I.Hp(i) <= 0) continue;
                var d = (pylons[i].root.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = pylons[i].root.position + Vector3.up * PylonHalf; }
            }
            return best;
        }

        void PlaceCamera(Vector3 focus, bool snap)
        {
            var rot = Quaternion.Euler(CamPitch, CamYaw, 0f);
            var want = focus + Vector3.up * 1.5f - rot * Vector3.forward * 80f;
            Cam.transform.rotation = rot;
            Cam.transform.position = snap ? want : Vector3.Lerp(Cam.transform.position, want, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        void LateUpdate()
        {
            var local = NetMech.Local;
            PlaceCamera(local != null ? local.transform.position : Vector3.zero, false);
            for (var i = 0; i < pylons.Count; i++)
            {
                var hp = NetMatch.I != null ? NetMatch.I.Hp(i) : NetPocRules.PylonHp;
                var alive = hp > 0;
                var p = pylons[i];
                p.core.enabled = alive;
                var k = hp / (float)NetPocRules.PylonHp;
                p.core.transform.localScale = new Vector3(1.4f, PylonHalf * Mathf.Lerp(0.35f, 1f, k), 1.4f);
                p.core.transform.localPosition = new Vector3(0f, PylonHalf * Mathf.Lerp(0.35f, 1f, k), 0f);
                p.root.GetComponent<Collider>().enabled = alive;
            }
        }

        public void Tracer(Vector3 from, Vector3 to, Color c, bool hit) => StartCoroutine(TracerFx(from, to, c, hit));

        IEnumerator TracerFx(Vector3 from, Vector3 to, Color c, bool hit)
        {
            var go = new GameObject("Tracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Glow;
            lr.positionCount = 2;
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.widthMultiplier = hit ? 0.35f : 0.22f;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            Transform spark = null;
            if (hit)
            {
                spark = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
                Destroy(spark.GetComponent<Collider>());
                spark.position = to;
                spark.GetComponent<Renderer>().sharedMaterial = Glow;
            }
            for (var t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                var a = 1f - t / 0.12f;
                block.SetColor("_BaseColor", c * (1.5f * a + 0.2f));
                lr.SetPropertyBlock(block);
                if (spark != null)
                {
                    spark.localScale = Vector3.one * (0.6f + 1.4f * (1f - a));
                    spark.GetComponent<Renderer>().SetPropertyBlock(block);
                }
                yield return null;
            }
            Destroy(go);
            if (spark != null) Destroy(spark.gameObject);
        }
    }
}
