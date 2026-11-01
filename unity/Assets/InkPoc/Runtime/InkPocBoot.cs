using System.Collections.Generic;
using InkPoc.Render;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InkPoc
{
    /// Builds the whole ink proof of concept on Play: lights, camera, the ink look and Volume, the street block,
    /// the Breaker and its pilot, dummies, the HUD, and the Netsight markers. The scene file holds only this.
    public class InkPocBoot : MonoBehaviour
    {
        public static InkPocBoot I { get; private set; }
        public InkLook Look;
        public MechPilot Pilot;
        public StreetBlock Block;
        public InkHud Hud;
        public Camera Cam;
        public Light Moon;
        public bool ScenarioMeshLoaded;
        readonly List<(LineRenderer ring, Transform follow)> netRings = new List<(LineRenderer, Transform)>();

        void Awake()
        {
            I = this;
            Dummy.All.Clear();
            var world = transform;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.27f, 0.26f, 0.44f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 280f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.3f, 0.45f);

            var moonGo = new GameObject("Moon");
            moonGo.transform.SetParent(world, false);
            moonGo.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            Moon = moonGo.AddComponent<Light>();
            Moon.type = LightType.Directional;
            Moon.color = new Color(0.86f, 0.86f, 1f);
            Moon.intensity = 1.1f;
            Moon.shadows = LightShadows.Soft;
            Moon.shadowStrength = 1f;

            var camGo = new GameObject("InkCamera");
            camGo.transform.SetParent(world, false);
            camGo.tag = "MainCamera";
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.2f, 0.2f, 0.35f);
            Cam.nearClipPlane = 0.2f;
            Cam.farClipPlane = 400f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();

            Look = new GameObject("InkLook").AddComponent<InkLook>();
            Look.transform.SetParent(world, false);
            var vol = new GameObject("InkVolume").AddComponent<Volume>();
            vol.transform.SetParent(world, false);
            vol.isGlobal = true;
            vol.priority = 10;
            vol.sharedProfile = InkVolumeFactory.CreateProfile();

            InkFx.Create(world);
            Block = new StreetBlock(world);

            var mech = Breaker.Build(world);
            Pilot = MechPilot.Create(mech, Cam);
            ScenarioMeshLoaded = mech.AttachScenarioMesh();
            mech.SetScenarioMesh(ScenarioMeshLoaded); // the Scenario mesh reads closer to the board; F1 swaps to the procedural one
            Pilot.Teleport(new Vector3(-1.5f, 0.3f, -16f), 0f);
            // the crew light: a warm stepped key that rides with the mech, like the streetlight on the board's hero
            var key = new GameObject("CrewLight").AddComponent<Light>();
            key.transform.SetParent(mech.transform, false);
            key.transform.localPosition = new Vector3(2.5f, 5f, -2.5f);
            key.type = LightType.Point;
            key.color = new Color(1f, 0.86f, 0.74f);
            key.range = 9f;
            key.intensity = 4f;
            key.shadows = LightShadows.None;

            Dummy.Walker(world, new Vector3(-3f, 0, 3f), mech.transform);
            Dummy.Walker(world, new Vector3(3f, 0, 7f), mech.transform);
            Dummy.Drone(world, new Vector3(0.5f, 5f, 9f), mech.transform);
            Dummy.Walker(world, new Vector3(-7f, 0, 36f), mech.transform);

            Hud = InkHud.Create(Pilot, Block);
            Hud.transform.SetParent(world, false);

            // Netsight rings under every unit: pink for the crew, orange for enemy signatures
            NetRing(mech.transform, Ink.Pink, 2.6f);
            foreach (var d in Dummy.All) NetRing(d.transform, Ink.Orange, d.IsDrone ? 1.5f : 2.2f);

            gameObject.AddComponent<InkDemo>();
        }

        void NetRing(Transform follow, Color c, float radius)
        {
            var go = new GameObject("NetRing");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = InkVolumeFactory.Blob(c * 2.5f, 1f, 0f);
            lr.loop = true;
            lr.useWorldSpace = false;
            lr.positionCount = 32;
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI * 2f / 32f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius * 2.2f, 0.15f, Mathf.Sin(a) * radius * 2.2f)); // sized to read from the overview
            }
            lr.widthMultiplier = 0.9f;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            netRings.Add((lr, follow));
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.pKey.wasPressedThisFrame) Look.panelFrame = Look.panelFrame > 0 ? 0 : 36;
                if (k.f1Key.wasPressedThisFrame) Pilot.Mech.SetScenarioMesh(!Pilot.Mech.UseScenarioMesh);
                if (k.hKey.wasPressedThisFrame) Hud.gameObject.SetActive(!Hud.gameObject.activeSelf);
            }
            Look.netsight = Mathf.SmoothStep(0, 1, Pilot.Netsight);
            Block.SkylineRoot.gameObject.SetActive(Pilot.Netsight < 0.5f);
            foreach (var (ring, follow) in netRings)
            {
                ring.enabled = Pilot.Netsight > 0.3f;
                var p = follow.position;
                ring.transform.position = new Vector3(p.x, follow.GetComponent<Dummy>()?.IsDrone == true ? 0.2f : p.y, p.z);
            }
        }
    }
}
