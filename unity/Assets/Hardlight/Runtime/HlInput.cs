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
        public bool NetsightOpen { get; private set; }       // the Netsight map: M toggles it (GDD-D267; was Tab, kr0 2026-11-02: no hold)
        public bool NetsightHeld => NetsightOpen;            // the older name
        public void CloseNetsight() { NetsightOpen = false; VisionOn = false; Armed = 0; }
        public void OpenNetsight() { NetsightOpen = true; VisionOn = false; Armed = 0; }   // dev tools: the same as M
        /// GDD-D267: Netsight vision, Tab toggles it (a key 1 to 3 or R also turns it on, QuickSlot). The mouse looks around as in the street (kr0 2026-12-05) until a key 1 to 3 arms that hand
        /// slot: then the crosshair becomes a free placement cursor whose ground point (VisionCursor, on a HlTune.VisionGrid grid, VisionNear to
        /// VisionFar from the mech) is where the power lands. A left click or the same key again casts it, the right button or Tab cancels, and the
        /// mouse looks again. The map and vision never show together: opening one shuts the other.
        public bool VisionOn { get; private set; }
        public void OpenVision() { VisionOn = true; NetsightOpen = false; Armed = 0; ResetVisionCursor(); }
        /// The hand slot (1 to 3) being placed in vision; 0 when the mouse looks.
        public byte Armed { get; private set; }
        /// Vision is on and a power is being placed: the mouse moves the placement cursor, not the camera.
        public bool Placing => VisionOn && Armed != 0;
        /// A key 1 to 3 in vision: arms that slot (the cursor starts mid-screen), or casts it when it is already armed.
        public void PressSlot(byte s)
        {
            if (!VisionOn || s == 0) return;
            if (Armed == s) { slot = s; Armed = 0; return; }
            if (Armed == 0) ResetVisionCursor();
            Armed = s;
        }
        /// kr0 report aad459ca (2026-12-07): "when a power like 1 or 2 or R are pressed, activate netsight vision so players can quickly cast".
        /// A key 1 to 3 outside vision turns vision on and arms that slot (the same key again casts it, as in vision). Not with the map open,
        /// and not while a script hides the powers (First Light's scout).
        public void QuickSlot(byte s, bool powersHidden = false)
        {
            if (s == 0 || NetsightOpen) return;
            if (!VisionOn) { if (powersHidden) return; OpenVision(); }
            PressSlot(s);
        }
        /// R: Trace, any time; outside vision it also turns vision on so what Trace reveals shows at once (kr0 report aad459ca). The map stays the map.
        public void QuickTrace(bool powersHidden = false)
        {
            slot = HlTune.PingSlot;
            if (!VisionOn && !NetsightOpen && !powersHidden) OpenVision();
        }
        /// A left click while placing casts the armed power at the cursor; the right button drops it. Both give the mouse back to the look.
        public void PlaceArmed() { if (Placing) slot = Armed; Armed = 0; }
        /// kr0 report 775ea897 (2026-12-09): "after netsight power is activated close netsight vision". A hand power (1 to 3) this pilot cast closes
        /// vision once the sim says it went off (PowerCast); a denied cast (too little Bandwidth) leaves it open to try again. Trace (R) keeps it: R opens
        /// vision so what Trace reveals shows (kr0 report aad459ca), and First Light's scout waits for the pilot to close it. True when it closed.
        public bool CloseVisionOnCast(in HlEvent e, int localIdx)
        {
            if (e.Type != HlEv.PowerCast || e.A != localIdx || e.B == (int)Power.Trace || !VisionOn) return false;
            VisionOn = false; Armed = 0; return true;
        }
        public void CancelArmed() { Armed = 0; }
        public Vector3 VisionCursor { get; private set; }
        Vector2 visScreen; bool visSet;
        public Vector2 VisionScreen => visScreen;
        /// A fire or heavy press while a Netsight view is open (the weapons are off): counts up, the HUD plays the refusal juice (HlHud.NetDenyFx).
        public int DeniedShots { get; private set; }
        public void ResetVisionCursor() { visScreen = new Vector2(Screen.width * 0.5f, Screen.height * 0.45f); visSet = true; }
        /// Snaps a ground point to the vision grid and keeps it VisionNear to VisionFar (plan) from the mech's feet.
        public static Vector3 SnapVision(Vector3 p, Vector3 feet)
        {
            var off = new Vector2(p.x - feet.x, p.z - feet.z); float d = off.magnitude;
            if (d < 1e-3f) off = new Vector2(0f, 1f) * HlTune.VisionNear;
            else if (d < HlTune.VisionNear || d > HlTune.VisionFar) off *= Mathf.Clamp(d, HlTune.VisionNear, HlTune.VisionFar) / d;
            float g = HlTune.VisionGrid;
            return new Vector3(Mathf.Round((feet.x + off.x) / g) * g, p.y, Mathf.Round((feet.z + off.y) / g) * g);
        }
        /// Button presses and the hand slot waiting for the next Read (tests).
        public byte Pending => latched; public byte PendingSlot => slot;
        /// Drops every press waiting for the next tick, the armed hand slot and the open map: the dev console closing in a co-op raid
        /// (keys typed into it must not fire as Extract, Ping or a jet on the first input after).
        public void ClearLatched() { latched = 0; slot = 0; Armed = 0; NetsightOpen = false; VisionOn = false; flag = default; echoReady = false; wasLocked = false; lastPollFrame = -2; }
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
        Vector2 netScreen;   // the map selector's screen pixel (origin bottom-left)

        // The Top-down view's free cursor (kr0 2026-11-30: "we should be able to move the mouse around and shoot things, it shouldn't be stuck
        // to the character"): the mouse moves a screen pixel, the camera holds its heading, and the aim is the lens's ray through that pixel,
        // so whatever the crosshair covers (a hovering drone too) is what the mech shoots. Its height starts TopCursorUp of the screen over the centre.
        Vector2 topScreen; bool topSet;
        public const float TopCursorUp = 0.18f, TopEdgeTurn = 120f, TopPitch = 58f;
        /// The Top-down cursor's pixel (origin bottom-left); tests and the HUD.
        public Vector2 TopCursor => topScreen;
        public bool TopDownCursor => Chase != null && Chase.View == CameraView.TopDown && !NetsightOpen && !Placing && Chase.Netsight <= 0f;
        /// Puts the Top-down cursor back over the mech's heading (a new raid, the view switched on).
        public void ResetTopCursor() { topScreen = new Vector2(Screen.width * 0.5f, Screen.height * (0.5f + TopCursorUp)); topSet = true; }
        /// Moves the Top-down cursor by a pointer delta (pixels, scaled by the mouse setting) and keeps it on screen.
        public static Vector2 MoveTopCursor(Vector2 px, Vector2 delta, float sensitivity, Vector2 screen)
        {
            var d = FilterDelta1To1(delta) * Mathf.Clamp(sensitivity / ChaseCamera.DefaultSensitivity, 0.3f, 3f);
            px += d; ClampScreen(ref px, screen); return px;
        }

        /// Raw pointer motion for the selector: only NaN, infinities and single-frame warp spikes are dropped (the same guard as the look).
        public static Vector2 FilterDelta1To1(Vector2 d) => ChaseCamera.FilterDelta(d, 0f);

        /// The edge band (fraction of the screen) where the selector pushes the map camera, and its pan speed in metres per second at zoom 1.
        public const float EdgeBand = 0.04f, EdgePanSpeed = 110f;
        /// Keeps the selector on screen and returns the pan push (-1..1 on each axis) from how deep it sits in the edge band.
        public static Vector2 ClampScreen(ref Vector2 px, Vector2 screen)
        {
            px.x = Mathf.Clamp(px.x, 0f, screen.x); px.y = Mathf.Clamp(px.y, 0f, screen.y);
            float bx = Mathf.Max(1f, screen.x * EdgeBand), by = Mathf.Max(1f, screen.y * EdgeBand);
            float ex = px.x < bx ? -(bx - px.x) / bx : px.x > screen.x - bx ? (px.x - (screen.x - bx)) / bx : 0f;
            float ey = px.y < by ? -(by - px.y) / by : px.y > screen.y - by ? (px.y - (screen.y - by)) / by : 0f;
            return new Vector2(ex, ey);
        }

        void UpdateNetCursor(Mouse m, bool locked)
        {
            var screen = new Vector2(Screen.width, Screen.height);
            if (!locked) netScreen = m.position.ReadValue();   // a free pointer (editor, unlocked web): its own position, raw
            var push = ClampScreen(ref netScreen, screen);
            if (push != Vector2.zero)
            {
                // north-up: screen up is +z on the ground, screen right +x; the pan is view only
                float s = EdgePanSpeed * Chase.NetZoom * Time.unscaledDeltaTime;
                Chase.NetPan = ClampPan(Chase.NetPan + new Vector2(push.x, push.y) * s, Chase.MechFeetXZ, raidForCursor);
            }
            WorldCursorFromScreen();
        }

        /// The map point under the selector's pixel, clamped to the district (the district edge is the map's, not a tether to the mech).
        void WorldCursorFromScreen()
        {
            var feet = new Vector3(Chase.MechFeetXZ.x, Chase.Pivot.y, Chase.MechFeetXZ.y);
            if (raidForCursor != null && raidForCursor.Mechs.Count > 0) { var mk = raidForCursor.Mechs[Mathf.Clamp(lastIdx, 0, raidForCursor.Mechs.Count - 1)]; feet = new Vector3(mk.X, mk.Y, mk.Z); }
            var c = NetsightBlend.CursorFromScreen(raidForCursor, feet, Chase.NetPan, Chase.NetZoom, netScreen, new Vector2(Screen.width, Screen.height));
            Net.Cursor = ClampCursor(c, raidForCursor);
            if (raidForCursor != null) { var cc = Net.Cursor; cc.y = NetsightBlend.CursorFloor(raidForCursor, cc.x, cc.z); Net.Cursor = cc; }
        }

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
            if (k != null && Hit(k, Act.Netsight)) { NetsightOpen = !NetsightOpen; if (NetsightOpen) { VisionOn = false; Armed = 0; if (Chase != null) { Chase.NetsightView_Reset(); netScreen = new Vector2(Screen.width, Screen.height) * 0.5f; } } }
            if (k != null && Hit(k, Act.Vision)) { if (VisionOn) { VisionOn = false; Armed = 0; } else OpenVision(); }
            bool placeClick = false;
            if (m != null && Placing)
            {   // placing a power: the left click casts it at the cursor, the right button drops it (neither is a refused shot)
                if (m.leftButton.wasPressedThisFrame) { PlaceArmed(); placeClick = true; }
                else if (m.rightButton.wasPressedThisFrame) { CancelArmed(); placeClick = true; }
            }
            else if (m != null && (NetsightOpen || VisionOn) && IsPointerLocked() && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) DeniedShots++;   // GDD-D267: no weapons in Netsight
            if (NetsightOpen && Chase != null)
            {
                // GDD-D267: the leg keys move the mech (the map follows it, north-up), the wheel zooms: view only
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
                        // the selector is a screen pixel moved 1:1 by the raw pointer (no sensitivity, no smoothing), mapped to the ground below
                        netScreen += FilterDelta1To1(m.delta.ReadValue());
                    }
                    else if (Placing)
                    {   // GDD-D267: the placement cursor is a screen pixel moved 1:1 by the pointer; held at the left or right edge it turns the view
                        if (!visSet) ResetVisionCursor();
                        visScreen = MoveTopCursor(visScreen, m.delta.ReadValue(), Chase.Sensitivity, new Vector2(Screen.width, Screen.height));
                        var edge = visScreen; var push = ClampScreen(ref edge, new Vector2(Screen.width, Screen.height));
                        if (push.x != 0) Chase.Yaw += push.x * TopEdgeTurn * Time.unscaledDeltaTime;
                    }
                    else if (TopDownCursor)
                    {
                        if (!topSet) ResetTopCursor();
                        topScreen = MoveTopCursor(topScreen, m.delta.ReadValue(), Chase.Sensitivity, new Vector2(Screen.width, Screen.height));
                    }
                    else Chase.Look(delta);
                }
                else if (!locked && TopDownCursor && m.delta.ReadValue().sqrMagnitude > 0f)
                {   // 63bdc5cb: with the pointer not yet taken (before the first click, the Editor, an unlocked browser) the Top-down crosshair follows the pointer itself
                    topScreen = m.position.ReadValue(); ClampScreen(ref topScreen, new Vector2(Screen.width, Screen.height)); topSet = true;
                }
                wasLocked = locked;
                if (TopDownCursor && locked)
                {   // Top-down: the cursor held against the left or right edge turns the view (TopEdgeTurn degrees a second at the edge)
                    var edge = topScreen; var push = ClampScreen(ref edge, new Vector2(Screen.width, Screen.height));
                    if (push.x != 0) Chase.Yaw += push.x * TopEdgeTurn * Time.unscaledDeltaTime;
                }
                if (TopDownCursor)
                {   // Top-down: the wheel tilts the view (the mouse no longer orbits it): up steeper, down flatter
                    float wheel = m.scroll.ReadValue().y;
                    if (wheel != 0) { var vp = Chase.Params(); Chase.Pitch = Mathf.Clamp(Chase.Pitch + (wheel > 0 ? 3f : -3f), vp.PitchMin, vp.PitchMax); }
                }
                if (NetsightOpen && Net != null && Chase != null) UpdateNetCursor(m, locked);
                if (Placing && !locked && m.delta.ReadValue().sqrMagnitude > 0f) { visScreen = m.position.ReadValue(); ClampScreen(ref visScreen, new Vector2(Screen.width, Screen.height)); visSet = true; }
            }
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
                if (Hit(k, Act.Dash) || k.rightShiftKey.wasPressedThisFrame) latched |= PilotInput.Dash;
                if (Hit(k, Act.Jet)) latched |= PilotInput.Jet;
                bool hidden = raidForCursor != null && raidForCursor.FlPowersHidden;
                if (Hit(k, Act.Ping)) QuickTrace(hidden);   // R: Trace, any time (and vision on, kr0 report aad459ca)
                if (Hit(k, Act.Ability)) latched |= PilotInput.Ability;   // the shoulder active (siege mortar, Cryo flash-vent): nothing read Q before QA fix round 1
                // the Extract prompt at 100%: Enter extracts (GDD-D102: F no longer does anything here; Overtime is gone)
                if (Hit(k, Act.Extract) || k.numpadEnterKey.wasPressedThisFrame) latched |= PilotInput.Extract;
                // the hand: 1 to 3 arm a power for placement (the mouse becomes the cursor), turning vision on first if it is off; the same key again casts it
                if (Hit(k, Act.Slot1)) QuickSlot(1, hidden);
                if (Hit(k, Act.Slot2)) QuickSlot(2, hidden);
                if (Hit(k, Act.Slot3)) QuickSlot(3, hidden);
            }
            if (m != null && m.rightButton.wasPressedThisFrame && !placeClick) latched |= PilotInput.Heavy;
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
                var p = HlAim.Point(o, d, Chase.Pivot, feet, raid, TopDownCursor, out _, out int enemyId);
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
            if (raid.Mechs[idx].NetOut || raid.Mechs[idx].Dead) { NetsightOpen = false; VisionOn = false; Armed = 0; }   // GDD-D267: Bandwidth ran dry, both views shut
            var (mx, mz) = HlControls.MoveFromCamera(NetsightOpen ? 0f : Chase.Yaw, right, fwd);   // the map is north-up
            raidForCursor = raid;
            if (NetsightOpen) b |= PilotInput.Netsight;
            AimPoint = Aim(raid, raid.Mechs[idx]);
            var inp = PilotInput.Make(mx, mz, AimPoint.x, AimPoint.y, AimPoint.z, b);
            if (k != null && Held(k, Act.Use)) inp.Ext |= PilotInput.Use;   // E held: start the boss at the extraction point (GDD-D101; a hold, read every tick)
            if (VisionOn) { inp = inp.WithVision(true); VisionCursor = VisionPoint(raid, raid.Mechs[idx]); }
            if (slot == HlTune.PingSlot) inp = inp.WithSlot(slot, raid.Mechs[idx].X, raid.Mechs[idx].Y, raid.Mechs[idx].Z);
            else if (slot != 0) inp = inp.WithSlot(slot, VisionCursor.x, VisionCursor.y, VisionCursor.z);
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

        /// GDD-D267: the ground point under the vision cursor, snapped to the vision grid and kept in range of the mech (no side effects).
        public Vector3 VisionPoint(Raid raid, Mech mech)
        {
            var feet = new Vector3(mech.X, mech.Y, mech.Z);
            if (Chase == null || Chase.Cam == null) return feet;
            if (!visSet) ResetVisionCursor();
            var px = visScreen; ClampScreen(ref px, new Vector2(Screen.width, Screen.height));
            var ray = Chase.Cam.ScreenPointToRay(new Vector3(px.x, px.y, 0f));
            var p = HlAim.Point(ray.origin, ray.direction, Chase.Pivot, feet, raid, true, out _, out _);
            p = SnapVision(p, feet);
            p.y = NetsightBlend.CursorFloor(raid, p.x, p.z);
            return p;
        }

        // The crosshair ray: from the camera through the screen centre (HlAim.Point: enemies, the grid, the floor under the mech).
        public Vector3 Aim(Raid raid, Mech mech)
        {
            var feet = new Vector3(mech.X, mech.Y, mech.Z);
            AimRay(feet, out var o, out var d);
            var p = HlAim.Point(o, d, Chase.Pivot, feet, raid, TopDownCursor, out bool onEnemy, out _);
            AimOnEnemy = onEnemy;
            return p;
        }

        // The camera's own ray, except in the top-down street view, whose centre ray lands on the mech (HlAim.TopDownRay; kr0 playtest 2026-11-22).
        void AimRay(Vector3 feet, out Vector3 o, out Vector3 d)
        {
            if (Chase.View == CameraView.TopDown && Chase.Netsight <= 0f && Chase.Cam != null)
            {
                // the free cursor: the lens's own ray through the cursor's pixel (what you see is what you shoot)
                if (!topSet) ResetTopCursor();
                var px = topScreen; ClampScreen(ref px, new Vector2(Screen.width, Screen.height));
                var ray = Chase.Cam.ScreenPointToRay(new Vector3(px.x, px.y, 0f)); o = ray.origin; d = ray.direction;
                return;
            }
            if (Chase.Lifted && Chase.Netsight <= 0f) { o = Chase.AimPos; d = Chase.AimRot * Vector3.forward; return; }   // the lens lifted over a big body: aim from the unlifted lens
            var cam = Chase.Cam.transform; o = cam.position; d = cam.forward;
        }

        /// The crosshair sits on the screen centre except where the aim ray is not the camera's own: the Top-down view and a lifted lens.
        public bool AimOffCentre => Chase != null && Chase.Netsight <= 0f && (Chase.View == CameraView.TopDown || Chase.Lifted);

        /// The aim point this frame (no tick latch, no side effects): the HUD draws the crosshair on it when AimOffCentre.
        public Vector3 FrameAim(Raid raid, int idx)
        {
            if (raid == null || idx < 0 || idx >= raid.Mechs.Count) return AimPoint;
            var mech = raid.Mechs[idx]; var feet = new Vector3(mech.X, mech.Y, mech.Z);
            AimRay(feet, out var o, out var d);
            return HlAim.Point(o, d, Chase.Pivot, feet, raid, TopDownCursor, out _, out _);
        }
    }
}
