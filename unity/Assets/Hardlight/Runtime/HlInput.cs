using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Runtime
{
    public interface IInputSource { PilotInput Read(Raid raid, int idx); }

    // Keyboard and mouse into a PilotInput: WASD relative to the chase camera, the mouse orbits the camera, the aim
    // point is where the screen centre's ray first meets an enemy or the district (past the mech). LMB minigun,
    // RMB heavy (hold, release on the ring), Shift dash, Space jump-jet. Presses between two ticks are latched.
    public sealed class HlInput : IInputSource
    {
        public ChaseCamera Chase;
        byte latched;
        public Vector3 AimPoint { get; private set; }
        public bool AimOnEnemy { get; private set; }
        public bool NetsightOpen { get; private set; }       // Tab toggles it (kr0, 2026-11-02: no hold)
        public bool NetsightHeld => NetsightOpen;            // the older name
        public void CloseNetsight() { NetsightOpen = false; }
        public void OpenNetsight() { NetsightOpen = true; }   // dev tools: the same as Tab
        public NetsightView Net;                             // the overlay (for the cursor)
        byte slot;                                           // a hand slot (1 to 3) pressed since the last tick
        Raid raidForCursor;

        // The map cursor stays on the district (generated size, not a constant); the pan may go a small margin past its edge.
        public const float PanMargin = 24f;
        public static Vector3 ClampCursor(Vector3 c, Raid raid)
        {
            float w = raid != null ? raid.District.Grid.W : Hardlight.Gen.RaidGen.L, d = raid != null ? raid.District.Grid.D : Hardlight.Gen.RaidGen.D;
            c.x = Mathf.Clamp(c.x, 1, w - 1); c.z = Mathf.Clamp(c.z, 1, d - 1); return c;
        }
        public static Vector2 ClampPan(Vector2 pan, Vector2 mechXZ, Raid raid)
        {
            float w = raid != null ? raid.District.Grid.W : Hardlight.Gen.RaidGen.L, d = raid != null ? raid.District.Grid.D : Hardlight.Gen.RaidGen.D;
            float x = Mathf.Clamp(mechXZ.x + pan.x, -PanMargin, w + PanMargin), z = Mathf.Clamp(mechXZ.y + pan.y, -PanMargin, d + PanMargin);
            return new Vector2(x - mechXZ.x, z - mechXZ.y);
        }

        public void Poll()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && k.tabKey.wasPressedThisFrame) { NetsightOpen = !NetsightOpen; if (NetsightOpen && Chase != null) Chase.NetsightView_Reset(); }
            if (NetsightOpen && Chase != null)
            {
                // WASD pans the map camera (the mech is braced anyway), the wheel zooms: view only
                if (k != null)
                {
                    float px = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), pz = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
                    if (px != 0 || pz != 0)
                    {
                        var (wx, wz) = HlControls.MoveFromCamera(Chase.Yaw, px, pz);
                        var pan = Chase.NetPan + new Vector2(wx, wz) * (110f * Chase.NetZoom * Time.unscaledDeltaTime);
                        Chase.NetPan = ClampPan(pan, Chase.MechFeetXZ, raidForCursor);
                    }
                }
                if (m != null)
                {
                    float wheel = m.scroll.ReadValue().y;
                    if (wheel != 0) Chase.NetZoom = Mathf.Clamp(Chase.NetZoom * (wheel > 0 ? 0.88f : 1.14f), ChaseCamera.NetZoomMin, ChaseCamera.NetZoomMax);
                }
                if (k != null && k.equalsKey.wasPressedThisFrame) Chase.NetZoom = Mathf.Clamp(Chase.NetZoom * 1.2f, ChaseCamera.NetZoomMin, ChaseCamera.NetZoomMax);
                if (k != null && k.minusKey.wasPressedThisFrame) Chase.NetZoom = Mathf.Clamp(Chase.NetZoom / 1.2f, ChaseCamera.NetZoomMin, ChaseCamera.NetZoomMax);
            }   // Tab toggles the overlay: press to open, press to close
            if (k != null && k.escapeKey.wasPressedThisFrame) NetsightOpen = false;
            if (m != null)
            {
                // a click in the raid view takes the mouse (never over a UI element)
                if (m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked
                    && (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                    Cursor.lockState = CursorLockMode.Locked;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    if (NetsightOpen && Net != null)
                    {
                        // in the map the mouse moves the cursor over the ground, relative to the camera's heading
                        var d = m.delta.ReadValue() * 0.12f;
                        var (cx, cz) = HlControls.MoveFromCamera(Chase.Yaw, d.x, d.y);
                        var c = Net.Cursor + new Vector3(cx, 0, cz);
                        c = ClampCursor(c, raidForCursor);
                        c.y = raidForCursor != null ? raidForCursor.FloorAt(c.x, c.z, 1f, 40) : c.y;
                        Net.Cursor = c;
                    }
                    else Chase.Look(m.delta.ReadValue());
                }
            }
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
                if (k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame) latched |= PilotInput.Dash;
                if (k.spaceKey.wasPressedThisFrame) latched |= PilotInput.Jet;
                if (k.rKey.wasPressedThisFrame) slot = HlTune.PingSlot;   // R: Ping, in the map or out of it
                if (k.qKey.wasPressedThisFrame) latched |= PilotInput.Ability;   // the shoulder active (siege mortar, Cryo flash-vent): nothing read Q before QA fix round 1
                // the Extract or Overtime prompt (M2): Enter extracts, F takes Overtime (not R: M1 players learned R as Restart)
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) latched |= PilotInput.Extract;
                if (k.fKey.wasPressedThisFrame) latched |= PilotInput.Overtime;
                // the hand: with the overlay open, keys 1 to 3 cast the power in that slot at the map cursor
                if (NetsightOpen)
                {
                    if (k.digit1Key.wasPressedThisFrame) slot = 1;
                    if (k.digit2Key.wasPressedThisFrame) slot = 2;
                    if (k.digit3Key.wasPressedThisFrame) slot = 3;
                }
            }
            if (m != null && m.rightButton.wasPressedThisFrame) latched |= PilotInput.Heavy;
        }

        public PilotInput Read(Raid raid, int idx)
        {
            var k = Keyboard.current; var mo = Mouse.current;
            float right = 0, fwd = 0; byte b = latched;
            latched = 0;
            if (k != null)
            {
                right = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
                fwd = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
                if (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed) b |= PilotInput.Dash;
                if (k.spaceKey.isPressed) b |= PilotInput.Jet;
            }
            if (mo != null && Cursor.lockState == CursorLockMode.Locked)
            {
                if (mo.leftButton.isPressed) b |= PilotInput.Fire;
                if (mo.rightButton.isPressed) b |= PilotInput.Heavy;
            }
            var (mx, mz) = HlControls.MoveFromCamera(Chase.Yaw, right, fwd);
            raidForCursor = raid;
            if (NetsightOpen) b |= PilotInput.Netsight;
            AimPoint = Aim(raid, raid.Mechs[idx]);
            var inp = PilotInput.Make(mx, mz, AimPoint.x, AimPoint.y, AimPoint.z, b);
            if (slot != 0 && Net != null) { inp = inp.WithSlot(slot, Net.Cursor.x, Net.Cursor.y, Net.Cursor.z); }
            slot = 0;
            return inp;
        }

        // The crosshair ray: from the camera through the screen centre, starting at the mech's depth, against the
        // enemies (ray-sphere) and the grid.
        public Vector3 Aim(Raid raid, Mech mech)
        {
            var cam = Chase.Cam.transform;
            Vector3 o = cam.position, d = cam.forward;
            float skip = Vector3.Dot(Chase.Pivot - o, d);
            float best = 260f; AimOnEnemy = false;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive) continue;
                if (Raid.RaySphere(o.x, o.y, o.z, d.x, d.y, d.z, e.X, e.CentreY, e.Z, Raid.HitRadius(e), out float t) && t > skip && t < best) { best = t; AimOnEnemy = true; }
            }
            var s = o + d * Mathf.Max(0, skip);
            if (raid.District.Ray(s.x, s.y, s.z, d.x, d.y, d.z, best - skip, out _, out _, out _, out float wd) && skip + wd < best) { best = skip + wd; AimOnEnemy = false; }
            return o + d * best;
        }
    }
}
