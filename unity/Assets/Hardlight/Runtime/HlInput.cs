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
        bool wasLocked;
        int lastPollFrame = -2;
        public Vector3 AimPoint { get; private set; }
        public bool AimOnEnemy { get; private set; }
        public bool NetsightOpen { get; private set; }       // Tab toggles it (kr0, 2026-11-02: no hold)
        public bool NetsightHeld => NetsightOpen;            // the older name
        public void CloseNetsight() { NetsightOpen = false; }
        public void OpenNetsight() { NetsightOpen = true; }   // dev tools: the same as Tab
        /// Button presses and the hand slot waiting for the next Read (tests).
        public byte Pending => latched; public byte PendingSlot => slot;
        /// Drops every press waiting for the next tick, the armed hand slot and the open map: the dev console closing in a co-op raid
        /// (keys typed into it must not fire as Extract, Ping or a jet on the first input after).
        public void ClearLatched() { latched = 0; slot = 0; NetsightOpen = false; flag = default; echoReady = false; wasLocked = false; lastPollFrame = -2; }
        /// True when Unity and the WebGL host page agree pointer lock is engaged (off WebGL, Cursor.lockState alone).
        public static bool IsPointerLocked() => Cursor.lockState == CursorLockMode.Locked && Hardlight.Web.HlWeb.PointerLocked;
        // The crew Flag (GDD-D91, middle mouse; not Ping): resolved on the press (Poll) so it can show at once, sent with the next Read.
        PilotInput flag; bool echoReady; int lastIdx, pressCount;
        /// The flag press waiting for the next Read (tests): Flag 0 when none.
        public PilotInput PendingFlag => flag;
        /// The press just made, once, for the runner's local echo (FlagBoard.Echo); false when there is none.
        public bool TakeFlagEcho(out PilotInput p) { p = flag; bool r = echoReady; echoReady = false; return r && p.Flag != 0; }
        /// The sender is authoritative (review R1-2): a press whose echo was refused (gap, autopilot, scripted input, a dead or muted mech)
        /// is never sent.
        public void DropFlag() { flag = default; echoReady = false; }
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

        // Every remappable key is read through KeyMap.Current; the arrows and the second Shift/Enter keys stay fixed.
        static bool Hit(Keyboard k, Act a) => k[KeyMap.Current.Get(a)].wasPressedThisFrame;
        static bool Held(Keyboard k, Act a) => k[KeyMap.Current.Get(a)].isPressed;
        static float Axis(Keyboard k, Act pos, Act neg, UnityEngine.InputSystem.Controls.KeyControl posArrow, UnityEngine.InputSystem.Controls.KeyControl negArrow)
            => ((Held(k, pos) || posArrow.isPressed) ? 1 : 0) - ((Held(k, neg) || negArrow.isPressed) ? 1 : 0);

        public void Poll()
        {
            bool continuous = Time.frameCount - lastPollFrame <= 1;
            lastPollFrame = Time.frameCount;
            if (!continuous) wasLocked = false;
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && Hit(k, Act.Netsight)) { NetsightOpen = !NetsightOpen; if (NetsightOpen && Chase != null) Chase.NetsightView_Reset(); }
            if (NetsightOpen && Chase != null)
            {
                // the leg keys pan the map camera (the mech is braced anyway), the wheel zooms: view only
                if (k != null)
                {
                    float px = Axis(k, Act.Right, Act.Left, k.rightArrowKey, k.leftArrowKey), pz = Axis(k, Act.Forward, Act.Back, k.upArrowKey, k.downArrowKey);
                    if (px != 0 || pz != 0)
                    {
                        var (wx, wz) = HlControls.MoveFromCamera(0f, px, pz);
                        var before = Chase.NetPan;
                        var pan = before + new Vector2(wx, wz) * (110f * Chase.NetZoom * Time.unscaledDeltaTime);
                        Chase.NetPan = ClampPan(pan, Chase.MechFeetXZ, raidForCursor);
                        // the map cursor rides along with the pan, so it stays where the player put it on the screen (kr0 web feedback d491c8da: it was left behind off screen)
                        if (Net != null)
                        {
                            var moved = Chase.NetPan - before;
                            var c = ClampCursor(Net.Cursor + new Vector3(moved.x, 0, moved.y), raidForCursor);
                            c.y = raidForCursor != null ? NetsightBlend.CursorFloor(raidForCursor, c.x, c.z) : c.y;
                            Net.Cursor = c;
                        }
                    }
                }
                if (m != null)
                {
                    float wheel = m.scroll.ReadValue().y;
                    if (wheel != 0) Chase.NetZoom = Mathf.Clamp(Chase.NetZoom * (wheel > 0 ? 0.88f : 1.14f), ChaseCamera.NetZoomMin, ChaseCamera.NetZoomMax);
                }
                if (k != null && k.equalsKey.wasPressedThisFrame) Chase.NetZoom = Mathf.Clamp(Chase.NetZoom * 1.2f, ChaseCamera.NetZoomMin, ChaseCamera.NetZoomMax);
                if (k != null && k.minusKey.wasPressedThisFrame) Chase.NetZoom = Mathf.Clamp(Chase.NetZoom / 1.2f, ChaseCamera.NetZoomMin, ChaseCamera.NetZoomMax);
            }   // Tab toggles the overlay: press to open, press to close. Tab is the only close (kr0 2026-11-03, UI build S3): Esc pauses
                // through HlGame as in the street, and the map is still open on resume (Poll does not run while paused).
            if (m != null)
            {
                bool locked = IsPointerLocked();
                // a click in the raid view takes the mouse (never over a UI element)
                if (m.leftButton.wasPressedThisFrame && !locked
                    && (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                {
                    if (Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None;
                    Cursor.lockState = CursorLockMode.Locked;
                    locked = false;
                }
                if (locked && wasLocked)
                {
                    var delta = ChaseCamera.FilterDelta(m.delta.ReadValue(), Chase != null ? Chase.Sensitivity : ChaseCamera.DefaultSensitivity);
                    if (NetsightOpen && Net != null)
                    {
                        // In fixed North-up Netsight, mouse moves the selector over the ground and pans the camera when pushed near the edges.
                        float zoom = Chase != null ? Mathf.Max(0.8f, Chase.NetZoom) : 1f;
                        var d = delta * (0.22f * zoom);
                        var (cx, cz) = HlControls.MoveFromCamera(0f, d.x, d.y);
                        var c = Net.Cursor + new Vector3(cx, 0, cz);
                        c = ClampCursor(c, raidForCursor);
                        c.y = raidForCursor != null ? NetsightBlend.CursorFloor(raidForCursor, c.x, c.z) : c.y;
                        Net.Cursor = c;
                        if (Chase != null)
                        {
                            var center = Chase.MechFeetXZ + Chase.NetPan;
                            var off = new Vector2(c.x - center.x, c.z - center.y);
                            float dead = 32f * zoom;
                            if (off.magnitude > dead)
                            {
                                var shift = off - off.normalized * dead;
                                Chase.NetPan = ClampPan(Chase.NetPan + shift, Chase.MechFeetXZ, raidForCursor);
                            }
                        }
                    }
                    else Chase.Look(delta);
                }
                wasLocked = locked;
            }
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
                if (Hit(k, Act.Dash) || k.rightShiftKey.wasPressedThisFrame) latched |= PilotInput.Dash;
                if (Hit(k, Act.Jet)) latched |= PilotInput.Jet;
                if (Hit(k, Act.Ping)) slot = HlTune.PingSlot;   // R: Ping, in the map or out of it
                if (Hit(k, Act.Ability)) latched |= PilotInput.Ability;   // the shoulder active (siege mortar, Cryo flash-vent): nothing read Q before QA fix round 1
                // the Extract prompt at 100%: Enter extracts (GDD-D102: F no longer does anything here; Overtime is gone)
                if (Hit(k, Act.Extract) || k.numpadEnterKey.wasPressedThisFrame) latched |= PilotInput.Extract;
                // the hand: with the overlay open, keys 1 to 3 cast the power in that slot at the map cursor
                if (NetsightOpen)
                {
                    if (Hit(k, Act.Slot1)) slot = 1;
                    if (Hit(k, Act.Slot2)) slot = 2;
                    if (Hit(k, Act.Slot3)) slot = 3;
                }
            }
            if (m != null && m.rightButton.wasPressedThisFrame) latched |= PilotInput.Heavy;
            if (m != null && m.middleButton.wasPressedThisFrame && raidForCursor != null
                && (Cursor.lockState == CursorLockMode.Locked || UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                PressFlag(raidForCursor, lastIdx);
        }

        /// Middle mouse: flag what the crosshair is on, or with the map open what the map cursor is on (FlagBoard.Resolve).
        public void PressFlag(Raid raid, int idx)
        {
            if (raid == null || idx < 0 || idx >= raid.Mechs.Count) return;
            if (flag.Flag != 0 || raid.State != RaidState.Playing || raid.Mechs[idx].Dead) return;   // one press in flight at a time; none from a dead mech
            int count = pressCount; pressCount = (pressCount + 1) & 7;
            PilotInput f;
            if (NetsightOpen && Net != null) f = FlagBoard.Stamp(default, raid, Net.Cursor.x, Net.Cursor.y, Net.Cursor.z, 0, true, count);
            else
            {
                var mech = raid.Mechs[idx]; var feet = new Vector3(mech.X, mech.Y, mech.Z);
                AimRay(feet, out var o, out var d);
                var p = HlAim.Point(o, d, Chase.Pivot, feet, raid, out _, out int enemyId);
                f = FlagBoard.Stamp(PilotInput.Make(0, 0, p.x, p.y, p.z, 0), raid, p.x, p.y, p.z, enemyId, false, count);
            }
            flag = f; echoReady = true;
        }

        public PilotInput Read(Raid raid, int idx)
        {
            var k = Keyboard.current; var mo = Mouse.current;
            float right = 0, fwd = 0; byte b = latched;
            latched = 0;
            if (k != null)
            {
                right = Axis(k, Act.Right, Act.Left, k.rightArrowKey, k.leftArrowKey);
                fwd = Axis(k, Act.Forward, Act.Back, k.upArrowKey, k.downArrowKey);
                if (Held(k, Act.Dash) || k.rightShiftKey.isPressed) b |= PilotInput.Dash;
                if (Held(k, Act.Jet)) b |= PilotInput.Jet;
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
            if (k != null && Held(k, Act.Use)) inp.Ext |= PilotInput.Use;   // E held: start the boss at the extraction point (GDD-D101; a hold, read every tick)
            if (slot != 0 && Net != null) { inp = inp.WithSlot(slot, Net.Cursor.x, Net.Cursor.y, Net.Cursor.z); }
            slot = 0; lastIdx = idx;
            if (flag.Flag != 0)
            {
                // the press point rides Px..Pz (review R1-3: the frame lands where the echo did, whatever the mouse did since); with a hand
                // cast this tick Px..Pz hold the cast: a map flag's point is that same cursor, a crosshair flag falls back to the aim point
                inp.Flag = flag.Flag; inp.FlagId = flag.FlagId;
                if (inp.Power == 0) { inp.Px = flag.Px; inp.Py = flag.Py; inp.Pz = flag.Pz; }
                else if ((flag.Flag & PilotInput.FlagFromMap) == 0) inp.Flag = (byte)(inp.Flag & ~PilotInput.FlagAtP);
                flag = default; echoReady = false;
            }
            return inp;
        }

        // The crosshair ray: from the camera through the screen centre (HlAim.Point: enemies, the grid, the floor under the mech).
        public Vector3 Aim(Raid raid, Mech mech)
        {
            var feet = new Vector3(mech.X, mech.Y, mech.Z);
            AimRay(feet, out var o, out var d);
            var p = HlAim.Point(o, d, Chase.Pivot, feet, raid, out bool onEnemy);
            AimOnEnemy = onEnemy;
            return p;
        }

        // The camera's own ray, except in the top-down street view, whose centre ray lands on the mech (HlAim.TopDownRay; kr0 playtest 2026-11-22).
        void AimRay(Vector3 feet, out Vector3 o, out Vector3 d)
        {
            if (Chase.View == CameraView.TopDown && Chase.Netsight <= 0f)
            {
                var vp = Chase.Params();
                HlAim.TopDownRay(Chase.Pivot, feet, Chase.Yaw, Chase.Pitch, vp.PitchMin, vp.PitchMax, out o, out d);
                return;
            }
            var cam = Chase.Cam.transform; o = cam.position; d = cam.forward;
        }
    }
}
