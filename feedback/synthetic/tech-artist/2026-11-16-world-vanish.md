# World vanishes ~30 s into the raid (autopilot, Xephyr software GL/Vulkan)

Mode: review plus small build. Reproduced in Unity: no (code read only; the spring was checked numerically in Python). Real-GPU run: not done.

## Most likely cause
`HlCameraFx.Update` (unity/Assets/Hardlight/Runtime/Feel/HlCameraFx.cs) integrated the FOV-punch spring (k 260, c 22) with one semi-implicit Euler step per frame using `Time.unscaledDeltaTime`. That is stable only while c*dt < 2, so about dt < 0.09 s (under 11 fps). Software rendering in nested Xephyr is far slower at wave 2, and unscaledDeltaTime is not capped. The first kill calls `CameraFx.Punch(cue.Punch)` (HlFeel.cs:141), which makes `punch` nonzero. The spring then grows each frame: dt 0.1 reaches 1e151 in 300 steps and dt 0.2 reaches NaN. `punch` was never bounded in Update (only in `Punch()`).
`Mathf.Clamp(NaN, 30, 90)` is NaN, so `cam.fieldOfView = NaN`. The projection matrix is NaN and nothing in the scene draws. The HUD, markers, reticle and boss bar are UI Toolkit/overlay and do not use that camera matrix, so they still draw.
It is permanent because `punch` stays NaN forever. Worse, `Begin` saved `cam.fieldOfView` (already NaN) as `savedFov` and `End` restored it. `cam far|topdown|chase`, `look quality low` and `look night off` do not touch the Camera component's FOV or the spring, so they cannot recover it. Pale sky by day and black after uplink matches the clear colour and the post/sky pass with a degenerate camera. No exception is logged, since NaN does not throw.

## Evidence
- Trigger order matches: first kill (Punch) then first scrap pickups, about 30 s in, when frame time has dropped.
- Reproduces on both GL and Vulkan, at several resolutions and seeds: it is a CPU-side numeric failure, not a backend one.
- Numeric check of the old integrator: dt 1/60 settles to 3e-31; dt 0.1 reaches 1.4e151; dt 0.2 reaches NaN.
- ChaseCamera (MoveTowards, dt-scaled) and the shader globals (HlLook, HlDayNight, InkLook: all derived from sim tick or palette values) have no feedback loop that can run away. I found no NaN source in the kill or pickup effects, and no new view code from git log 7d25120d..HEAD touches the camera.
- Not ruled out: another NaN source I did not find. If the bug survives this fix, log `cam.projectionMatrix` and `cam.fieldOfView` once per second from HlCameraFx.

## Smallest fix (implemented on fix/world-vanish)
- `PunchSpring.Step`: sub-steps at 1/120 s, caps one frame at 0.25 s, clamps |punch| to 12, and resets a non-finite state. It uses the same k and c, so the feel at normal frame rates is unchanged.
- `Begin`: replaces a non-finite saved FOV with the last good one; refuses a non-finite pose or FOV.
- Cost: zero GPU; at most about 30 trivial sub-steps per frame on the CPU at 0.25 s frames.
- Guard test: unity/Assets/Hardlight/Tests/HardlightCameraFxFiniteTests.cs (dt 1/60 to 5 s stays finite, bounded and settles; NaN state resets). I could not run it in Unity here.

## Whole-world check
An EditMode test that drives HlFeel with a kill event needs a full runner; the spring test above covers the failure directly. Needs kr0's PC: rerun the autopilot in Xephyr and confirm the world stays up past 60 s.
