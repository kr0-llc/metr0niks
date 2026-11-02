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
        public bool NetsightHeld { get; private set; }       // M3: Tab
        public NetsightView Net;                             // the overlay (for the cursor)
        byte power;                                          // a power pressed since the last tick
        Raid raidForCursor;

        public void Poll()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (m != null)
            {
                // a click in the raid view takes the mouse (never over a UI element)
                if (m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked
                    && (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                    Cursor.lockState = CursorLockMode.Locked;
                NetsightHeld = k != null && k.tabKey.isPressed;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    if (NetsightHeld && Net != null)
                    {
                        // in the map the mouse moves the cursor over the ground, relative to the camera's heading
                        var d = m.delta.ReadValue() * 0.12f;
                        var (cx, cz) = HlControls.MoveFromCamera(Chase.Yaw, d.x, d.y);
                        var c = Net.Cursor + new Vector3(cx, 0, cz);
                        c.x = Mathf.Clamp(c.x, 1, 190); c.z = Mathf.Clamp(c.z, 1, 190);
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
                // the Extract or Overtime prompt (M2): Enter extracts, F takes Overtime (not R: M1 players learned R as Restart)
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) latched |= PilotInput.Extract;
                if (k.fKey.wasPressedThisFrame) latched |= PilotInput.Overtime;
                // the powers (M3): 1 Blackout, 2 Structural mark, on the map point
                if (k.digit1Key.wasPressedThisFrame) power = (byte)Power.Blackout;
                if (k.digit2Key.wasPressedThisFrame) power = (byte)Power.StructuralMark;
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
            if (NetsightHeld) b |= PilotInput.Netsight;
            AimPoint = Aim(raid, raid.Mechs[idx]);
            var inp = PilotInput.Make(mx, mz, AimPoint.x, AimPoint.y, AimPoint.z, b);
            if (power != 0 && Net != null) { inp = inp.WithPower((Power)power, Net.Cursor.x, Net.Cursor.y, Net.Cursor.z); }
            power = 0;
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
