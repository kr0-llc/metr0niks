using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    // Possess (Lab redesign L3, TDD-D47): P on the aimed enemy (or the nearest one in front of the mech) hands kr0 its controls; P again, or its
    // death, gives the mech back. Meanwhile the mech runs on HlAutopilot so the puppet has someone to fight (god mode stays as the sidebar sets it),
    // and the chase camera follows the puppet (runner.CameraFree: the runner stands its own camera down). The rules stay in the sim: this view
    // only writes Raid.PuppetIn (move, aim point, LMB, RMB) between ticks; Raid.puppetTick moves the body and starts the kind's own attacks.
    [DefaultExecutionOrder(-90)]
    public sealed class LabPossess : MonoBehaviour
    {
        public const float PickRange = 90f, PickCone = 0.82f;   // nearest in front: within 90 m and about 35 degrees of the mech's aim

        public LabPanel Panel;
        /// Another owner of a text field (the Sandbox's) says it has focus: P is a letter then, not possess.
        public System.Func<bool> TextBlocked;
        // P is typed text while the feedback card is open or a panel text field has focus
        bool KeysBlocked => Metr0niks.Feedback.FeedbackModal.OwnsKeys || (Panel != null && Panel.TextFocused) || (TextBlocked != null && TextBlocked());
        HlRunner runner;
        Raid raid;                              // the raid the puppet lives in; a rebuilt raid drops it
        bool autopilotWas;
        float yaw, pitch;
        Vector3 feet; bool feetSet;
        public string Status { get; private set; } = "";
        public bool Active => raid != null && raid == (runner != null ? runner.Raid : null) && raid.Puppet != 0;
        public Enemy Body => Active ? raid.PuppetBody() : null;

        void Start() { runner = HlRunner.Instance != null ? HlRunner.Instance : FindAnyObjectByType<HlRunner>(); }

        void Update()
        {
            if (runner == null || runner.Raid == null) return;
            if (raid != null && raid != runner.Raid) { Drop(); }                     // the panel rebuilt the raid: the puppet went with it
            var k = Keyboard.current;
            if (k != null && !KeysBlocked && k[LabKeys.Possess].wasPressedThisFrame && runner.Raid.State == RaidState.Playing)
            {
                if (Active) End("Back in your mech");
                else TryPossess();
            }
            if (!Active) return;
            var b = raid.PuppetBody();
            if (b == null) { End("The puppet died: back in your mech"); return; }
            if (raid.State != RaidState.Playing) { End(!raid.Dev.God ? "God is off and your mech went down: puppet released (R restarts)" : "The raid ended: puppet released (R restarts)"); return; }
            runner.Autopilot = true; runner.ScriptedInput = null; runner.CameraFree = true;
            raid.PuppetIn = ReadInput(b);
        }

        void LateUpdate()
        {
            if (!Active) return;
            var b = raid.PuppetBody(); if (b == null) return;
            var ch = runner.Chase;
            ch.Yaw = yaw; ch.Pitch = pitch;
            var m = Mouse.current;
            if (m != null && Cursor.lockState == CursorLockMode.Locked && !SidebarOpen) ch.Look(m.delta.ReadValue());
            yaw = ch.Yaw; pitch = ch.Pitch;
            var at = new Vector3(b.X, b.Y, b.Z);
            feet = feetSet ? Vector3.Lerp(feet, at, 1f - Mathf.Exp(-20f * Time.deltaTime)) : at; feetSet = true;
            ch.Follow(feet, raid.District, Time.deltaTime);
        }

        bool SidebarOpen => Panel != null && Panel.SidebarOpen;

        // Move from the leg keys relative to the camera, the aim point from the camera's centre ray, LMB and RMB held. With the sidebar up the
        // mouse is free: the puppet holds still and keeps its aim.
        PuppetInput ReadInput(Enemy b)
        {
            var was = raid.PuppetIn;
            if (SidebarOpen) return new PuppetInput { Ax = was.Ax, Ay = was.Ay, Az = was.Az };
            var k = Keyboard.current; var m = Mouse.current; var map = KeyMap.Current;
            float right = 0, fwd = 0;
            if (k != null)
            {
                right = (k[map.Get(Act.Right)].isPressed ? 1 : 0) - (k[map.Get(Act.Left)].isPressed ? 1 : 0);
                fwd = (k[map.Get(Act.Forward)].isPressed ? 1 : 0) - (k[map.Get(Act.Back)].isPressed ? 1 : 0);
            }
            var (mx, mz) = HlControls.MoveFromCamera(yaw, right, fwd);
            var cam = runner.Chase.Cam.transform;
            var p = HlAim.Point(cam.position, cam.forward, runner.Chase.Pivot, new Vector3(b.X, b.Y, b.Z), raid, out _);
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            return new PuppetInput
            {
                Mx = mx, Mz = mz, Ax = p.x, Ay = p.y, Az = p.z,
                Fire = locked && m != null && m.leftButton.isPressed, Alt = locked && m != null && m.rightButton.isPressed,
            };
        }

        public void TryPossess()
        {
            var r = runner.Raid; var me = r.Mechs[0];
            int aimed = 0;
            var cam = runner.Chase.Cam.transform;
            HlAim.Point(cam.position, cam.forward, runner.Chase.Pivot, new Vector3(me.X, me.Y, me.Z), r, out _, out aimed);
            var e = Pick(r, aimed, me.X, me.Z, me.Aim);
            if (e == null) { Status = "Nothing to possess: aim at an enemy (or face one within 90 m)"; return; }
            if (!Raid.CanPossess(e)) { Status = e.W != null ? "Can't possess the Warden yet" : "Can't possess that"; return; }
            Begin(e);
        }

        /// <summary>Takes enemy e (the Lab's own call; tests use it too).</summary>
        public bool Begin(Enemy e)
        {
            if (runner == null) runner = HlRunner.Instance != null ? HlRunner.Instance : FindAnyObjectByType<HlRunner>();
            var r = runner.Raid;
            if (!r.Possess(e.Id)) { Status = "Can't possess that"; return false; }
            if (raid != r || !Active) autopilotWas = runner.Autopilot;
            raid = r; feetSet = false;
            yaw = e.Head * Mathf.Rad2Deg; pitch = 12f;
            runner.Autopilot = true; runner.ScriptedInput = null; runner.CameraFree = true;
            if (!SidebarOpen) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            string note = "";
            if (Panel != null && !Panel.CombatOn) { Panel.SetCombat(true); note = " (combat was stopped: turned on, F5 stops it)"; }
            if (!r.Dev.God) note += " · God is off: your mech can die and release you";
            Status = "Possessing " + KindName(e) + ": P to go back" + note;
            return true;
        }

        /// <summary>Gives the mech back: the enemy returns to its AI, the camera to the mech, the autopilot to what it was.</summary>
        public void End(string why)
        {
            if (raid != null) raid.Release();
            Drop();
            Status = why;
        }

        void Drop()
        {
            if (raid != null && runner != null)
            {
                runner.Autopilot = autopilotWas; runner.CameraFree = false;
                if (runner.Raid != null) runner.Chase.Yaw = runner.Raid.Mechs[0].Aim * Mathf.Rad2Deg;
            }
            raid = null; feetSet = false;
        }

        void OnDisable() { if (Active) End(""); }

        /// <summary>The enemy P takes: the one under the crosshair (aimedId), else the living enemy nearest the mech within PickRange and
        /// PickCone of its aim. Warden parts are never picked; a Warden itself is (the caller says it can't be possessed yet). Null: none.</summary>
        public static Enemy Pick(Raid r, int aimedId, float x, float z, float aimYaw)
        {
            if (aimedId != 0)
                foreach (var e in r.Enemies) if (e.Id == aimedId && e.Alive && e.Kind != EnemyKind.Part) return e;
            float fx = Mathf.Sin(aimYaw), fz = Mathf.Cos(aimYaw);
            Enemy best = null; float bd = PickRange * PickRange;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Kind == EnemyKind.Part) continue;
                float dx = e.X - x, dz = e.Z - z, d2 = dx * dx + dz * dz;
                if (d2 >= bd || d2 < 1e-4f) continue;
                if ((dx * fx + dz * fz) / Mathf.Sqrt(d2) < PickCone) continue;
                bd = d2; best = e;
            }
            return best;
        }

        public static string KindName(Enemy e)
        {
            switch (e.Kind)
            {
                case EnemyKind.Drone: return "DRONE";
                case EnemyKind.Sniper: return "SNIPER";
                case EnemyKind.Tick: return "TICK";
                case EnemyKind.Bulwark: return "BULWARK";
                case EnemyKind.Boss: return e.W != null ? "WARDEN" : "JUGGERNAUT";
                case EnemyKind.Walker: return e.Elite ? "ELITE WALKER" : "WALKER";
                default: return e.Kind.ToString().ToUpperInvariant();
            }
        }

        /// <summary>The puppet's controls for the key strip, in order. Move keys come from the player's KeyMap.</summary>
        public static List<string> Controls(Enemy e, KeyMap map)
        {
            string move = $"{map.Label(Act.Forward)}{map.Label(Act.Left)}{map.Label(Act.Back)}{map.Label(Act.Right)}";
            var l = new List<string>();
            switch (e.Kind)
            {
                case EnemyKind.Drone: l.Add(move + " fly"); l.Add("mouse aim"); l.Add("LMB orb (wind-up, then fire)"); break;
                case EnemyKind.Sniper: l.Add("no walking"); l.Add("mouse aim"); l.Add("LMB laser shot (locks 0.5 s before)"); l.Add("RMB leap to the aim"); break;
                case EnemyKind.Tick: l.Add(move + " run (climbs walls)"); l.Add("LMB latch onto a mech within 4 m"); break;
                case EnemyKind.Bulwark: l.Add(move + " walk"); l.Add("mouse turns the shield (slowly)"); l.Add("LMB shield bash"); break;
                case EnemyKind.Boss: l.Add(move + " walk"); l.Add("mouse aim"); l.Add("LMB charge"); l.Add("RMB ground smash"); break;
                default: l.Add(move + " walk"); l.Add("mouse aim"); l.Add("LMB charge (tell, then ram)"); break;
            }
            l.Add("P back to your mech");
            return l;
        }
    }
}
