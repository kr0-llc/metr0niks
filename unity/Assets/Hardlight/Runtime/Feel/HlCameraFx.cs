using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Shake, FOV punch, a push toward a strike and the hit-stop hold, applied only while the camera renders and put
    // back afterwards: the crosshair ray (HlInput.Aim) always reads the steady chase pose, so no effect can move
    // the player's aim or reach the sim.
    public sealed class HlCameraFx : MonoBehaviour
    {
        public readonly ShakeBudget Shake = new ShakeBudget();
        Camera cam;
        float punch, punchV;                 // FOV offset (degrees), spring
        Vector3 push; float pushT;           // a short shove of the lens toward the strike
        float holdT; Vector3 holdPos; Quaternion holdRot; float holdFov; bool holding;
        float easeT;                         // after a hold the lens eases back to the chase pose (HlFeel.HoldEaseOut)
        Vector3 savedPos; Quaternion savedRot; float savedFov; bool saved;
        float seedT;

        public void Init(Camera c)
        {
            cam = c;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
        }

        /// N1 (verifier pass 2: the garage after a raid showed only sky): true while a menu camera is up (title, garage, splash, report, lobby;
        /// HlFeel wires it to HlRunner.CameraFree). HlGame poses those cameras alone: no hold, ease, shake, push or punch reaches them.
        public System.Func<bool> MenuCamera;
        bool Menu => MenuCamera != null && MenuCamera();

        public void Punch(float degrees) { punch += degrees; punch = Mathf.Clamp(punch, -9f, 6f); }
        public void PushToward(Vector3 worldDir, float metres) { push = worldDir.normalized * Mathf.Min(metres, 2f); pushT = 0.16f; }

        // Hold the lens still for s seconds (the struck views hold too; HlFeel does those).
        public void Hold(float s)
        {
            if (s <= 0 || cam == null || Menu) return;
            if (!holding) { holdPos = cam.transform.position; holdRot = cam.transform.rotation; holdFov = cam.fieldOfView; }
            holding = true; holdT = Mathf.Max(holdT, s);
        }

        public void Clear() { Shake.Add(-1f); punch = punchV = 0; pushT = 0; holdT = 0; holding = false; easeT = 0; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Shake.Scale = FeelSettings.ShakeScale;
            Shake.Tick(dt);
            // under-damped spring back to 0: the punch overshoots a little, then settles in about 0.25 s
            float k = 260f, c = 22f;
            punchV += (-k * punch - c * punchV) * dt; punch += punchV * dt;
            pushT = Mathf.Max(0, pushT - dt);
            if (holding) { holdT -= dt; if (holdT <= 0) { holding = false; easeT = HlFeel.HoldEaseOut; } }
            else if (easeT > 0) easeT -= dt;
            seedT += dt;
        }

        void Begin(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam) return;
            if (Menu) { if (holding || easeT > 0f) Clear(); saved = false; return; }   // the menu pose renders as HlGame set it
            var t = cam.transform;
            savedPos = t.position; savedRot = t.rotation; savedFov = cam.fieldOfView; saved = true;
            Vector3 pos = holding ? holdPos : savedPos; Quaternion rot = holding ? holdRot : savedRot; float fov = holding ? holdFov : savedFov;
            if (!holding && easeT > 0)
            {
                float k = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(easeT / HlFeel.HoldEaseOut));
                pos = Vector3.Lerp(holdPos, savedPos, k); rot = Quaternion.Slerp(holdRot, savedRot, k); fov = Mathf.Lerp(holdFov, savedFov, k);
            }
            float a = Shake.Amount;
            if (a > 0.0001f)
            {
                float f = 22f;
                float nx = Mathf.PerlinNoise(seedT * f, 1.3f) * 2 - 1, ny = Mathf.PerlinNoise(4.1f, seedT * f) * 2 - 1, nr = Mathf.PerlinNoise(seedT * f, 9.7f) * 2 - 1;
                pos += rot * new Vector3(Shake.Offset(nx), Shake.Offset(ny), 0);
                rot = rot * Quaternion.Euler(0, 0, Shake.Roll(nr));
            }
            if (pushT > 0) pos += push * Mathf.Sin(pushT / 0.16f * Mathf.PI);
            t.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = Mathf.Clamp(fov + FeelSettings.Punch(punch), 30f, 90f);
        }

        void End(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam || !saved) return;
            cam.transform.SetPositionAndRotation(savedPos, savedRot);
            cam.fieldOfView = savedFov; saved = false;
        }

        public bool Holding => holding;

        /// Tests: one render's lens pass on this camera, as the pipeline runs it (Begin, then End).
        public void RenderForTest(bool end) { if (end) End(default, cam); else Begin(default, cam); }
    }
}
